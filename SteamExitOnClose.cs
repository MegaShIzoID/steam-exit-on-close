using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyTitle("Steam Exit on Close")]
[assembly: System.Reflection.AssemblyVersion("1.1.0.0")]

internal sealed class SteamExitOnClose : ApplicationContext
{
    const string Name = "SteamExitOnClose";
    const string Title = "Steam Exit on Close";
    const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string Steam = @"HKEY_CURRENT_USER\Software\Valve\Steam";
    const int WH_MOUSE_LL = 14, LeftDown = 0x201, LeftUp = 0x202;
    const int GA_ROOT = 2;
    readonly NotifyIcon tray;
    readonly ToolStripMenuItem enabled, startup;
    readonly Timer scan = new Timer { Interval = 350 };
    readonly Timer check = new Timer { Interval = 50 };
    readonly MouseProc callback;
    readonly Stopwatch elapsed = new Stopwatch();
    IntPtr window, hook;
    int owner, steamPid;
    string steamExe;
    bool pressed;
    Rectangle button;

    static string Localize(string english, string russian)
    {
        return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ru" ? russian : english;
    }

    [STAThread]
    static void Main()
    {
        bool first;
        using (var mutex = new System.Threading.Mutex(true, @"Local\" + Name, out first))
        {
            if (!first) return;
            SetProcessDpiAwarenessContext(new IntPtr(-4)); // Per-monitor V2
            Application.EnableVisualStyles();
            using (var context = new SteamExitOnClose()) Application.Run(context);
        }
    }

    SteamExitOnClose()
    {
        callback = OnMouse;
        var menu = new ContextMenuStrip();
        enabled = new ToolStripMenuItem(Localize("Exit Steam on close", "Выход из Steam по крестику"))
            { Checked = true, CheckOnClick = true };
        enabled.CheckedChanged += delegate {
            tray.Text = enabled.Checked ? Title : Title + Localize(" — paused", " — пауза");
            RefreshTarget();
        };
        startup = new ToolStripMenuItem(Localize("Start with Windows", "Запускать вместе с Windows"));
        menu.Opening += delegate {
            startup.Checked = Registry.GetValue(@"HKEY_CURRENT_USER\" + Run, Name, null) != null;
        };
        startup.Click += delegate {
            try {
                using (var key = Registry.CurrentUser.CreateSubKey(Run)) {
                    if (startup.Checked) key.DeleteValue(Name, false);
                    else key.SetValue(Name, "\"" + Application.ExecutablePath + "\"");
                }
            } catch (Exception ex) {
                Warn(Localize("Could not change the startup setting.", "Не удалось изменить настройку автозапуска."), ex);
            }
        };
        menu.Items.Add(enabled);
        menu.Items.Add(startup);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(Localize("Quit utility", "Завершить утилиту"), null, delegate { ExitThread(); });
        tray = new NotifyIcon {
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath),
            Text = Title, ContextMenuStrip = menu, Visible = true
        };
        scan.Tick += delegate { RefreshTarget(); };
        check.Tick += delegate { CheckClosed(); };
        RefreshTarget();
    }

    void Warn(string message, Exception error)
    {
        var native = error as Win32Exception;
        string code = native == null ? "0x" + error.HResult.ToString("X8") : native.NativeErrorCode.ToString();
        tray.ShowBalloonTip(5000, Title, message + " (" + code + ")", ToolTipIcon.Warning);
    }

    static bool Matches(int pid, string path)
    {
        if (pid <= 0) return false;
        try {
            using (var p = Process.GetProcessById(pid))
                return p.SessionId == Session && string.Equals(p.MainModule.FileName, path, StringComparison.OrdinalIgnoreCase);
        } catch (ArgumentException) { return false; }
          catch (Win32Exception) { return false; }
          catch (InvalidOperationException) { return false; }
    }

    static readonly int Session = Process.GetCurrentProcess().SessionId;

    static int ActivePid()
    {
        return (int)Registry.GetValue(Steam + @"\ActiveProcess", "pid", 0);
    }

    bool Identify(IntPtr hwnd, int pid)
    {
        string exe = Registry.GetValue(Steam, "SteamExe", null) as string;
        if (string.IsNullOrEmpty(exe) || !Path.IsPathRooted(exe)) return false;
        exe = Path.GetFullPath(exe);
        if (!string.Equals(Path.GetFileName(exe), "steam.exe", StringComparison.OrdinalIgnoreCase)) return false;
        string cef = Path.Combine(Path.GetDirectoryName(exe), @"bin\cef");
        if (!Matches(pid, Path.Combine(cef, @"cef.win64\steamwebhelper.exe")) &&
            !Matches(pid, Path.Combine(cef, @"cef.win7x64\steamwebhelper.exe"))) return false;
        int client = ActivePid();
        if (!Matches(client, exe)) return false;
        steamExe = exe;
        steamPid = client;
        owner = pid;
        window = hwnd;
        return true;
    }

    // Attach only while the desktop client is visible. No code is loaded into Steam.
    void RefreshTarget()
    {
        if (!enabled.Checked) {
            scan.Stop();
            check.Stop();
            Detach();
            return;
        }
        scan.Start();
        if (check.Enabled) return;
        IntPtr hwnd = IntPtr.Zero;
        while ((hwnd = FindWindowEx(IntPtr.Zero, hwnd, null, "Steam")) != IntPtr.Zero) {
            if (!IsWindowVisible(hwnd) || IsIconic(hwnd)) continue;
            RECT r;
            if (!GetClientRect(hwnd, out r) || r.right < 620 || r.bottom < 320) continue;
            int pid;
            GetWindowThreadProcessId(hwnd, out pid);
            if (hwnd == window && pid == owner && hook != IntPtr.Zero) return;
            if (!Identify(hwnd, pid)) continue;
            pressed = false;
            if (hook == IntPtr.Zero) {
                hook = SetWindowsHookEx(WH_MOUSE_LL, callback, GetModuleHandle(null), 0);
                if (hook == IntPtr.Zero) {
                    var error = new Win32Exception();
                    enabled.Checked = false;
                    Warn(Localize("Could not monitor the close button.", "Не удалось включить обработку крестика."), error);
                }
            }
            return;
        }
        Detach();
    }

    void Detach()
    {
        if (hook != IntPtr.Zero) UnhookWindowsHookEx(hook);
        hook = window = IntPtr.Zero;
        pressed = false;
    }

    // Steam renders its own 32 CSS pixel controls.
    // A hit only arms the check. A visible or minimized window never triggers shutdown.
    internal static Rectangle CloseArea(int right, int top, int dpi)
    {
        int size = Math.Max(32, (int)Math.Ceiling(32.0 * dpi / 96.0));
        return new Rectangle(right - size, top, size, size);
    }

    IntPtr OnMouse(int code, IntPtr msg, IntPtr data)
    {
        if (code >= 0 && (msg == (IntPtr)LeftDown || msg == (IntPtr)LeftUp) && !check.Enabled) {
            var pt = new Point(Marshal.ReadInt32(data), Marshal.ReadInt32(data, 4));
            if (msg == (IntPtr)LeftDown) {
                pressed = false;
                RECT r;
                var origin = Point.Empty;
                if (GetClientRect(window, out r) && ClientToScreen(window, ref origin)) {
                    button = CloseArea(origin.X + r.right, origin.Y, (int)GetDpiForWindow(window));
                    pressed = button.Contains(pt) && GetAncestor(WindowFromPoint(pt), GA_ROOT) == window;
                }
            } else if (pressed) {
                pressed = false;
                if (button.Contains(pt) && GetAncestor(WindowFromPoint(pt), GA_ROOT) == window) {
                    elapsed.Restart();
                    check.Start();
                }
            }
        }
        return CallNextHookEx(IntPtr.Zero, code, msg, data);
    }

    void CheckClosed()
    {
        int pid;
        GetWindowThreadProcessId(window, out pid);
        bool same = pid == owner;
        bool hidden = !IsWindowVisible(window);
        if (elapsed.ElapsedMilliseconds > 1800 || (same && IsIconic(window)) || (pid != 0 && !same)) {
            check.Stop();
            return;
        }
        if (!hidden || elapsed.ElapsedMilliseconds < 100) return;
        check.Stop();
        Detach();
        if (ActivePid() != steamPid || !Matches(steamPid, steamExe)) return;
        try {
            using (Process.Start(new ProcessStartInfo(steamExe, "-shutdown") {
                WorkingDirectory = Path.GetDirectoryName(steamExe), UseShellExecute = false
            })) {}
        } catch (Win32Exception ex) {
            Warn(Localize("Could not send the exit command to Steam.", "Не удалось передать Steam команду выхода."), ex);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) {
            Detach();
            check.Dispose();
            scan.Dispose();
            tray.Visible = false;
            tray.ContextMenuStrip.Dispose();
            tray.Icon.Dispose();
            tray.Dispose();
        }
        base.Dispose(disposing);
    }

    [StructLayout(LayoutKind.Sequential)]
    struct RECT { public int left, top, right, bottom; }
    delegate IntPtr MouseProc(int code, IntPtr msg, IntPtr data);
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr context);
    [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr hwnd);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string title);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out RECT rect);
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h, ref Point pt);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point pt);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, int flag);
    [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookEx(int id, MouseProc cb, IntPtr module, uint thread);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr msg, IntPtr data);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string module);
}
