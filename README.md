# OD.Desktop.Clock

A small, always-on-top on-screen clock widget for Windows.

![Clock widget](Clock/desktop-clock.png)

> Note: the widget is transparent and borderless; the screenshot above is illustrative.

## Features

- Frameless, transparent, always-on-top widget that stays out of the taskbar.
- Single instance: launching it again just brings the existing clock to the front.
- Four date/time formats, selectable from the context menu:
  - Full date and time
  - Short weekday/month names (3 letters, no trailing dot)
  - Numeric date with year (`dd/MM/yyyy HH:mm:ss`)
  - Numeric date without year (`dd/MM HH:mm:ss`)
- Customizable font family, size (8–400) and color.
- Optional rounded black background with adjustable opacity (0–100 %); the text stays fully opaque.
- Window position and all preferences are saved automatically.
- "Run at startup" toggle.
- System-tray icon with quick access.
- Standalone single-file executable: the .NET runtime is embedded, no installation required.

## Requirements

- Windows 10/11 (x64).
- To **build**: .NET 10 SDK (pinned via `global.json` to `10.0.100`, `rollForward: latestFeature`).
- To **run** the published build: nothing — `Clock.exe` is self-contained.

## Build

```powershell
dotnet build Clock.sln -c Release
```

## Publish (standalone single-file exe)

The easiest way is to double-click `Publish.bat` in the repository root. It calls `publish.ps1`, which builds in Release, self-contained, single-file mode and places the result in the `Publish/` folder.

```powershell
# or from a terminal
powershell -ExecutionPolicy Bypass -File .\publish.ps1
```

Output: `Publish\Clock.exe` (≈ 70 MB, includes the .NET runtime).

> Close the running clock before republishing: Windows locks `Publish\Clock.exe` while it is running.

## Usage

- Right-click the clock to open the context menu (format, font size/color, background, topmost, startup, quit).
- Left-click and drag to move the widget; the position is saved.
- Settings are stored per-user under `%LOCALAPPDATA%\Clock`.

## Project layout

```
Clock/            WPF application (net10.0-windows, x64)
Clock.sln         Solution
global.json       Pinned .NET SDK
publish.ps1       Build + publish script
Publish.bat       Double-click entry point for publish.ps1
```

## License

Released under the [MIT License](LICENSE.md).
