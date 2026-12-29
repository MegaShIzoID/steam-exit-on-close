$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
Push-Location $PSScriptRoot
try {
    $compiler = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
    $bitmap = [Drawing.Bitmap]::new(64,64)
    $canvas = [Drawing.Graphics]::FromImage($bitmap)
    $canvas.SmoothingMode = 'AntiAlias'
    $canvas.FillEllipse([Drawing.Brushes]::MidnightBlue,1,1,62,62)
    $pen = [Drawing.Pen]::new([Drawing.Color]::DeepSkyBlue,4)
    $canvas.DrawEllipse($pen,4,4,56,56)
    $pen.Color = [Drawing.Color]::White
    $pen.Width = 7
    $pen.StartCap = $pen.EndCap = 'Round'
    $canvas.DrawLine($pen,21,21,43,43)
    $canvas.DrawLine($pen,21,43,43,21)
    $icon = [Drawing.Icon]::FromHandle($bitmap.GetHicon())
    $output = [IO.File]::Create((Join-Path $PSScriptRoot 'app.ico'))
    try { $icon.Save($output) } finally {
        $output.Dispose()
        $icon.Dispose()
        $pen.Dispose()
        $canvas.Dispose()
        $bitmap.Dispose()
    }
    & $compiler /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /win32icon:app.ico /out:SteamExitOnClose.exe SteamExitOnClose.cs
    if ($LASTEXITCODE) { throw 'Compilation failed' }
} finally { Pop-Location }
