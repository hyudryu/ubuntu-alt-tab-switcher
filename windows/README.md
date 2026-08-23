# Windows Alt-Tab Switcher

A native Windows 10/11 implementation of the predictable, numbered Alt-Tab
switcher. It runs in the notification area and replaces Alt-Tab only while the
application is running.

## Features

- Ten persistent numbered slots: `1 2 3 4 5 6 7 8 9 0`
- Stable application matching based on executable, process, class, and title
- Reserved placeholders when an assigned application is closed
- Periodically refreshed window previews with overflow for additional windows
- Direct number activation and `Ctrl` + number assignment
- Mouse selection and drag-and-drop slot swapping
- Automatic slot assignment, preview refresh, reset, startup, and exit controls
  from the notification-area icon
- A single-instance guard and automatic restoration of native Alt-Tab on exit

## Controls

1. Hold `Alt` and press `Tab` to open and move forward.
2. Use `Alt` + `Shift` + `Tab` to move backward.
3. While holding `Alt`, press `1`–`9` or `0` to activate that slot.
4. Press `Ctrl` + number to assign the selected window to that slot.
5. Use the left/right arrows to navigate, or drag cards to rearrange them.
6. Press `W` or `F4` to request that the selected window close.
7. Release `Alt` to activate the selection, or press `Escape` to cancel.

The number row and numeric keypad are both supported. `Ctrl` + `Alt` + `Tab`,
`Win` + `Tab`, AltGr, and other Windows shortcuts are left to the operating
system.

## Build and run

Install the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0),
then run from PowerShell:

```powershell
dotnet build windows/UbuntuAltTabSwitcher.sln --configuration Release
dotnet run --project windows/src/UbuntuAltTabSwitcher.Windows --configuration Release
```

Right-click the notification-area icon and choose **Exit** to stop the app and
restore the native Windows Alt-Tab switcher.

## Publish a standalone executable

```powershell
dotnet publish windows/src/UbuntuAltTabSwitcher.Windows `
  --configuration Release `
  --runtime win-x64 `
  --self-contained true `
  -p:PublishSingleFile=true `
  --output windows/dist/win-x64
```

Run `windows/dist/win-x64/UbuntuAltTabSwitcher.exe`. Enable **Start with
Windows** from its notification-area menu after placing the executable in its
permanent location.

## Test

```powershell
dotnet run --project windows/tests/UbuntuAltTabSwitcher.Core.Tests `
  --configuration Release
```

## Windows limitations

- A normally launched instance cannot reliably inspect or control elevated
  applications. Running the switcher as administrator changes that trust
  boundary but is not recommended as a default.
- Windows secure-desktop surfaces, including UAC prompts and the lock screen,
  cannot be intercepted.
- Some protected, hardware-accelerated, or minimized windows may provide a
  blank or stale preview; they can still be selected by title.
- The first release lists windows across Windows virtual desktops.

Settings are stored in
`%LOCALAPPDATA%\UbuntuAltTabSwitcher\settings.json`.
