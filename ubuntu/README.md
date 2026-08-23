# Ubuntu Alt-Tab Switcher

A GNOME Shell window switcher built around predictable positions instead of
most-recently-used reshuffling.

The first ten positions are permanent numbered slots: `1 2 3 4 5 6 7 8 9 0`.
Once a window is assigned, switching to other windows does not move it. Closing
an assigned window leaves its slot reserved, and reopening the application puts
it back in the same place.

## Features

- Persistent numbered window slots that survive GNOME Shell restarts
- Direct activation by pressing `1` through `0` while Alt-Tab is open
- `Ctrl` + number assignment for the currently selected window
- Drag-and-drop slot swapping with immediate persistence
- Static ordering based on application, window class, role, and title
- Live window thumbnails with an application-icon fallback
- Empty placeholders for closed windows with reserved positions
- Overflow support when more than ten windows are open
- Optional current-workspace filtering and automatic assignment

## Controls

1. Press `Alt`+`Tab` and keep holding `Alt`.
2. Press `1`–`9` or `0` to activate that exact slot.
3. Use `Ctrl`+number to assign the highlighted window to a slot.
4. Use the mouse to drag one window onto another slot to swap them.
5. Release `Alt` to activate the highlighted window normally.

`Alt`+`Shift`+`Tab`, the arrow keys, `W`, and `F4` continue to work as expected.

## Compatibility

The initial release targets GNOME Shell 45 and 46, including Ubuntu 24.04 LTS.
Wayland and X11 use the same GNOME Shell window APIs.

## Install from source

```bash
git clone https://github.com/Hyudryu/better-alt-tab-switcher.git
cd better-alt-tab-switcher
cd ubuntu
npm test
npm run pack
gnome-extensions install --force dist/ubuntu-alt-tab-switcher@hyudryu.shell-extension.zip
```

Log out and back in, then enable the extension:

```bash
gnome-extensions enable ubuntu-alt-tab-switcher@hyudryu
```

Disable other extensions that replace Alt-Tab before enabling this one.

## Development

The persistent ordering algorithm lives in `src/slotModel.js` and has no GNOME
runtime dependencies, so it can be tested with Node:

```bash
npm test
```

Package validation and the tests run together with:

```bash
npm run check
```

View runtime logs with:

```bash
journalctl --user -f -o cat /usr/bin/gnome-shell
```

## License

GPL-3.0-or-later.
