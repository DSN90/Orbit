# Getting started

[English home](../README.en.md) · [简体中文](GETTING_STARTED.md) · [User guide](USER_GUIDE.en.md) · [Hotkeys](HOTKEYS.en.md) · [FAQ](FAQ.en.md)

## Installation

1. Use Windows 10 / 11 x64.
2. Install [.NET 10 Desktop Runtime for Windows x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0), not just the ordinary .NET Runtime.
3. Download [Orbit.exe](https://github.com/DSN90/Orbit/raw/refs/heads/main/release/Orbit.exe) into a permanent folder and run it.
4. Select **English** in the language control if needed. Normal use does not require administrator privileges.

The current executable is unsigned. Verify its source and [checksum](../release/SHA256SUMS.txt), and review [security limitations](../SECURITY.en.md); do not disable protection merely to run it.

## Desktop display

1. Open **Desktop Settings** and enable **Middle-click desktop to hide icons**.
2. Middle-click the desktop to hide icons; repeat to restore them.
3. Enable **Hide Windows taskbar at the same time** if required. Existing Windows auto-hide behavior is respected.
4. Enable **Wallpaper mode: also hide the session ball** to include a visible ball in the display toggle.
5. Enable corner masks separately. Screen-sampled colors are the default color mode; select a fixed color for stable masking.

Only the desktop icon list is hidden, not live-wallpaper parent windows. A corner mask is an overlay, not a modification to display hardware or every window's native corners.

## Floating ball

1. Open **tray menu → Show session ball** or **Session Monitor → Open Session Ball**.
2. Select a session in the monitor, or use the ball's **Choose and pin session** menu.
3. Right-click → **Customize ball**; check fields and reorder with **Up / Down**.
4. Rotation defaults to **5 seconds**, with a **1–30 second** range. Size defaults to **88**, with a **72–112** range.
5. Click to expand or collapse, drag to move, and right-click to configure. Hiding the main window does not stop a visible ball.

Foreground matching requires reliable window/session evidence. Multiple chats in one project may require pinning or a temporary window binding; see the [user guide](USER_GUIDE.en.md).

![Ball and expanded panel, with synthetic demonstration data](images/floating-ball.en.png)

## Session sources

Use Codex or Claude Code normally so it creates local logs, then open **Session Monitor**. **Sources & Capacity** controls the paths:

| Provider | Environment override | Fallback |
| --- | --- | --- |
| Codex | `%CODEX_HOME%\sessions` | `%USERPROFILE%\.codex\sessions` |
| Claude Code | `%CLAUDE_CONFIG_DIR%\projects` | `%USERPROFILE%\.claude\projects` |

Blank paths restore automatic detection. Use ordinary local directories, not network shares or linked directories. Changes apply after about 0.6 seconds of inactivity.

Capacity **0** uses only the logged value. Set a manual capacity only if its actual value is known; the log takes precedence when it provides one. Large histories load in batches and may initially show incomplete totals.

Click a session to select it and disable automatic following; check **Follow latest updated session** to resume following.

## Screenshots

- Default full capture: **hold Tab, press Side 1**.
- Default region capture: **hold Tab, press Side 2**, left-drag and release to confirm. Right-click or Esc cancels.
- Paste the image with **Ctrl + V** in an application that accepts images.

Configure each capture separately under **Desktop Settings**. To use Alt + side buttons, uncheck Tab and check Alt. Keyboard-only combinations require all mouse buttons to be unchecked. See [Hotkeys](HOTKEYS.en.md).

Checkbox changes apply automatically; ordinary-key text applies after about 0.25 seconds. The input recorder does not assign shortcuts. Upgrades preserve existing combinations.

Screenshot history and automatic saving are disabled by default. Enable them under **Screenshot History** only if local retention is required. If region annotation is enabled under **Configuration**, finish with **Done** to copy the edited image; cancellation produces no new image.

## Startup, updates, and exit

- **Start with Windows:** launches quietly after Windows sign-in. The ball's **Show at startup** preference is separate.
- **Close main window:** hides to the tray and leaves Orbit running.
- **Tray → Exit:** stops Orbit and runs its restoration/cleanup routines.
- **Update:** exit the old process, replace the EXE, and launch it once; configuration is retained.
- **Uninstall:** disable startup, exit, and remove the EXE. Delete configuration, logs, and optional images separately if desired.

## Local data

Configuration: `%AppData%\Orbit\config.json`. Runtime log: `%LocalAppData%\Orbit\Orbit.log`. Optional history: `%LocalAppData%\Orbit\Screenshots`. Automatic saves default to the `Orbit` folder in Windows Pictures.

Disabling retention does not delete earlier files. Windows clipboard history/sync can retain copied images. Redact personal paths and conversation content before sharing diagnostics or screenshots.
