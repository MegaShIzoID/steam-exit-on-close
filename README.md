# Steam Exit on Close

[Русский](#русский) · [English](#english) · [Releases](https://github.com/MegaShIzoID/steam-exit-on-close/releases) · [MIT](LICENSE)

## Русский

**Нажмите × в главном окне Steam, чтобы выйти из клиента.** Кнопка «Свернуть» продолжает сворачивать окно. Утилита работает в трее Windows и оставляет файлы Steam без изменений.

[Скачать SteamExitOnClose.exe для Windows x64](https://github.com/MegaShIzoID/steam-exit-on-close/releases/latest/download/SteamExitOnClose.exe)

### Быстрый старт

1. Сохраните EXE в постоянной папке и запустите его. Установщик не нужен. Утилита проверена на Windows 11 x64 с .NET Framework 4.8.
2. Найдите белый крестик в синем круге в области уведомлений. Нажмите правой кнопкой мыши и при желании включите **«Запускать вместе с Windows»**.
3. Откройте Steam и нажмите **×**. Выход может приостановить загрузки. Если запущена игра, следуйте подсказкам Steam.

Утилита выбирает язык при запуске. Для всех вариантов русского языка интерфейса Windows меню и сообщения будут на русском. Для остальных языков используется английский.

Чтобы временно вернуть обычное поведение Steam, снимите галочку **«Выход из Steam по крестику»**. После перезапуска утилиты обработка снова включится. Для удаления отключите автозапуск, выберите **«Завершить утилиту»** и удалите EXE.

### Как это работает

Пока главное окно Steam видно и не свёрнуто, утилита использует обработчик мыши `WH_MOUSE_LL`. Она проверяет расположение клиента и `steamwebhelper.exe`, нажатие и отпускание кнопки мыши в области крестика и скрытие окна в течение 1,8 секунды. Затем она вызывает `steam.exe -shutdown`. Steam сам завершает работу. Программа не записывает клики и не подключается к сети.

Область крестика рассчитывается с учётом DPI окна. При нестандартном масштабе, изменении интерфейса Steam или клике сразу после открытия окна клиент может скрыться в трей. Alt+F4 сохраняет поведение Steam. Режим Big Picture не проверялся.

[Сборка и тесты](#build)

## English

**Click × in the main Steam window to exit the client.** The Minimize button still minimizes the window. This Windows tray utility leaves Steam's files untouched.

[Download SteamExitOnClose.exe for Windows x64](https://github.com/MegaShIzoID/steam-exit-on-close/releases/latest/download/SteamExitOnClose.exe)

### Quick start

1. Save the EXE in a folder you plan to keep and run it. No installer is required. Tested on Windows 11 x64 with .NET Framework 4.8.
2. Look for a white × in a blue circle in the notification area. Right-click it and optionally enable **Start with Windows**.
3. Open Steam and click **×**. Exiting can pause downloads. If a game is running, follow Steam's prompts.

The utility reads the Windows display language at startup. All Russian locales get Russian menus and messages. Every other language gets English.

Uncheck **Exit Steam on close** to pause the utility until you restart it or enable it again. To uninstall, disable startup, select **Quit utility**, and delete the EXE.

### How it works

While Steam’s main window is visible and not minimized, the utility uses a low-level mouse hook (`WH_MOUSE_LL`). It checks the paths of Steam and `steamwebhelper.exe`, verifies that the mouse button was pressed and released over ×, and waits up to 1.8 seconds for the window to hide. It then runs `steam.exe -shutdown` so Steam can exit normally. The utility does not log clicks or make network requests.

The hit area scales with the window DPI. Custom scaling, Steam UI changes, or clicking immediately after opening the window may cause Steam to hide in the tray as usual. Alt+F4 keeps its Steam behavior. Big Picture mode is untested.

<a id="build"></a>
## Сборка и тесты · Build and test

Выполните команды из корня проекта в Windows. Скрипт использует компилятор .NET Framework из Windows. Тесты проверяют меню, подсказку в трее и размеры области крестика без смены языка системы.

Run these commands from the project root on Windows. The build uses the Windows .NET Framework compiler. Tests check the tray menu, tooltip, and close button bounds without changing the system language.

```powershell
powershell.exe -NoProfile -File .\build.ps1
powershell.exe -NoProfile -STA -File .\test.ps1
```

## Лицензия · License

© 2026 MegaShIzoID

[Лицензия MIT](LICENSE) разрешает использовать, изменять и распространять утилиту, в том числе в коммерческих целях. Включайте текст лицензии и уведомление об авторских правах во все копии и существенные части программы.

The [MIT License](LICENSE) allows you to use, modify, and distribute the utility, including commercially. Keep the license text and copyright notice with all copies or substantial portions of the software.
