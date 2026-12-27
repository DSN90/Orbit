<div align="center">

<img src="Orbit/Assets/Orbit.png" width="100" alt="Orbit application icon">

# Orbit

**Windows desktop management and a lightweight floating session display**

Desktop and live-wallpaper controls · Customizable floating ball · Codex / Claude Code session monitoring

`v1.2.3` · `Windows 10 / 11 x64` · `.NET 10 Desktop Runtime` · `MIT`

**[简体中文](README.md) | English**

**[Download Orbit.exe](https://github.com/DSN90/Orbit/raw/refs/heads/main/release/Orbit.exe)**
| [Distribution files](release/)
| [Getting started](docs/GETTING_STARTED.en.md)
| [User guide](docs/USER_GUIDE.en.md)
| [Hotkeys](docs/HOTKEYS.en.md)
| [FAQ](docs/FAQ.en.md)
| [Changelog](CHANGELOG.en.md)

</div>

---

Orbit manages desktop-icon visibility, optional taskbar hiding, desktop corner masks, and a customizable floating ball. The ball rotates selected metrics and expands into a detail panel. Local Codex and Claude Code logs provide session usage data. Screenshot shortcuts, window controls, and application-based scenes are available in the same feature center.

**No Orbit account, API key, or session-data upload is required.** Ordinary settings apply automatically; scene and rule editors have explicit save controls.

## Features

| Module | Capabilities |
| --- | --- |
| Desktop display | Middle-click to hide or restore desktop icons; optional taskbar and floating-ball hiding while preserving live-wallpaper host windows |
| Corner masks | Screen-sampled or fixed mask colors; adjustable radius; optional suspension for fullscreen applications |
| Floating ball | Selectable metrics and order, timed rotation, click-to-expand details, pinned sessions, foreground matching, silent alerts |
| Session monitoring | Local Codex / Claude Code main-session logs; token totals, context snapshots, cache hits, speed, and compaction counts |
| Screenshots | Full virtual desktop or drag-selected region, copied directly to the clipboard; customizable keyboard and side-button combinations |
| Screenshot management | Optional local history, automatic saving, arrows, rectangles, text, mosaic, and opaque redaction |
| Window management | Topmost state, centering, next-display movement, opacity, mouse passthrough, hiding and restoration |
| Scenes | Saved desktop presets, foreground-process rules, and idle desktop display |
| Maintenance | Quiet sign-in startup, Chinese / English UI, input recorder, configuration import / export / backup, local diagnostics |

## Interface previews

These previews were rendered from the **1.2.3 production controls with synthetic data**, not captured from a user's desktop. Session IDs, model names, paths, and figures are examples, not model specifications or performance claims. The ball illustration combines several real controls. These previews use the English UI; both Chinese and English are available from the language control.

### Desktop settings and screenshot shortcuts

The image uses **Alt + Side 1 / Side 2 as an example configuration**. A new installation uses **Tab**, not Alt.

![Desktop, taskbar, corner mask, and screenshot settings](docs/images/desktop-settings.en.png)

### Floating ball and expanded details

The default diameter is 88 logical units. Click to expand selected metrics, drag to move, or right-click for settings.

![Floating ball and session detail panel](docs/images/floating-ball.en.png)

### Floating-ball customization

Select fields, reorder them, and configure size, opacity, rotation, follow mode, and context thresholds.

<img src="docs/images/ball-customization.en.png" width="680" alt="Floating-ball fields and appearance settings">

### Session monitor

Select a session manually or follow the latest updated log. Missing capacity or timing data remains unavailable rather than being inferred.

![Session list, context levels, token counts, and cache metrics](docs/images/session-monitor.en.png)

See [image provenance](docs/images/README.md) for rendering and privacy details.

## Installation

1. Use **Windows 10 or 11, x64**.
2. Install [.NET 10 Desktop Runtime for Windows x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0). The ordinary .NET Runtime alone is insufficient.
3. Download [Orbit.exe](https://github.com/DSN90/Orbit/raw/refs/heads/main/release/Orbit.exe) to a permanent folder and run it. Administrator privileges are not required for normal use.

The EXE is a **framework-dependent single-file distribution**. It does not bundle or install the runtime. Source code and the runnable distribution are both provided.

Double-click the tray icon to open the feature center. Closing the main window hides it to the tray; use **tray menu → Exit** to stop Orbit. **Start with Windows** starts Orbit quietly after sign-in. Floating-ball startup visibility is a separate setting.

For an update, exit the old process through the tray before replacing the EXE. Existing configuration is retained. If startup is enabled, launch the updated EXE once to refresh its shortcut, particularly after moving the program.

### File verification

```powershell
Get-FileHash .\Orbit.exe -Algorithm SHA256
```

Compare the result with [SHA256SUMS.txt](release/SHA256SUMS.txt). A checksum checks consistency with the published file; **it is not a publisher signature or security certification**. The current executable is not Authenticode-signed.

## Desktop controls

Enable **Desktop Settings → Middle-click desktop to hide icons**. Middle-click an empty desktop area to hide icons and repeat to restore them. **Hide Windows taskbar at the same time** controls optional taskbar handling; Orbit respects Windows' existing auto-hide setting.

Enable **Wallpaper mode: also hide the session ball** to hide a visible ball with the desktop display and restore its previous visibility when leaving that mode. Orbit hides the desktop icon list, not the parent windows used by Wallpaper Engine or similar software.

Corner masks use sampled screen pixels unless a fixed color is selected. Sampling is not a wallpaper-engine integration API; rendering modes and rapid animation can affect the result. Fixed color defaults to black, and corner masking is disabled by default.

## Floating ball

Open it from **tray menu → Show session ball** or **Session Monitor → Open Session Ball**.

- **Click:** expand or collapse all checked fields. Expanded details pause rotation, not data updates.
- **Drag:** reposition the ball; its position is saved.
- **Right-click → Customize ball:** select and reorder metrics, adjust appearance and startup behavior.
- **Default rotation:** 5 seconds; configurable from **1 to 30 seconds**.
- **Default diameter:** 88; configurable from **72 to 112**, subject to display scaling.
- **Session source:** main-window selection, a pinned session, or foreground-window matching.
- **Alerts:** silent context-threshold, compaction, and explicitly recorded turn-completion notices. The latest eight notices remain in memory only.

Matching is conservative. Generic window titles and multiple sessions in one project may be ambiguous; pin a session or bind the selected session to the previous foreground window. Bindings last only for the current Orbit process; a window that switches between chats requires reselection.

## Session monitoring

Open **Session Monitor → Sources & Capacity** to set local log directories or a fallback context capacity.

| Source | Default directory |
| --- | --- |
| Codex | `%CODEX_HOME%\sessions`, otherwise `%USERPROFILE%\.codex\sessions` |
| Claude Code | `%CLAUDE_CONFIG_DIR%\projects`, otherwise `%USERPROFILE%\.claude\projects` |

Empty paths restore automatic detection. Capacity **0** trusts the log only. A manually supplied capacity is used only when the log omits it. Ordinary local directories are supported; network paths and reparse-linked sources are rejected.

| Metric | Interpretation |
| --- | --- |
| Total tokens | Session processing volume including repeated context and cached input; not a bill or current context length |
| Context used / capacity | Latest request input + output snapshot, not a live tokenizer count |
| Context colors | Green below 70%, yellow from 70%, red from 90% by default; thresholds are configurable |
| Latest usage | A turn or request, explicitly labeled according to the available log records |
| Cache hit rate | Cache-read tokens divided by all input tokens, including cache reads and writes |
| Output speed | Requires reliable timing; a turn-average figure includes reasoning and tool waits |
| Automatic compactions | Requires an explicit automatic trigger; unclassified compactions leave this count unknown |
| All compactions | Confirmed compaction events recorded in the log |

Visible monitoring refreshes incrementally every **2 seconds**, discovers logs every **10 seconds**, and considers the latest **40 main-session logs per provider**. Subagent directories are excluded. Hidden monitor pages pause their own polling; a visible ball continues independently. Incomplete history, failed reads, and stale post-compaction context are not presented as reliable context percentages.

## Default and custom shortcuts

Defaults apply to a new configuration; upgrades retain existing choices.

| Operation | Default input |
| --- | --- |
| Desktop icons | Middle-click the desktop |
| Floating-ball details | Left-click the ball |
| Window topmost | Middle-button double-click on a regular window |
| Auto clicker | F8, **after enabling the feature**; disabled by default |
| Full screenshot | **Hold Tab, then press Side 1** |
| Region screenshot | **Hold Tab, then press Side 2** |
| Region selection | Left-drag and release to confirm; right-click or Esc to cancel |
| Paste image | Ctrl + V in an application accepting images |

To use **Alt + side buttons**, uncheck Tab, check Alt, leave the ordinary-key field empty, and select only Side 1 for full capture and Side 2 for region capture. Checked modifiers must all be held; checking Alt and Tab requires both.

For a **keyboard-only** example, check Ctrl and Shift, enter `A` for full capture or `S` for region capture, and **uncheck every mouse button**. Ordinary keys support A–Z and top-row 0–9. Full capture takes priority if both configurations match, so avoid identical or overlapping combinations.

Checkbox changes apply automatically. Ordinary-key text applies after about **0.25 seconds** of inactivity. The recorder tests input but **does not assign** screenshot shortcuts. See the [hotkey guide](docs/HOTKEYS.en.md) for matching rules and troubleshooting.

Screenshots go to the clipboard by default. History and automatic saving are **off** until enabled. Region annotations require **Done** before the edited image is copied.

## Documentation

| Topic | English | 简体中文 |
| --- | --- | --- |
| Installation and initial configuration | [Getting started](docs/GETTING_STARTED.en.md) | [快速上手](docs/GETTING_STARTED.md) |
| Features, settings, and every menu | [User guide](docs/USER_GUIDE.en.md) | [功能与菜单手册](docs/USER_GUIDE.md) |
| Defaults, custom combinations, and input testing | [Hotkeys](docs/HOTKEYS.en.md) | [快捷键](docs/HOTKEYS.md) |
| Troubleshooting | [FAQ](docs/FAQ.en.md) | [常见问题](docs/FAQ.md) |
| Changes | [Changelog](CHANGELOG.en.md) | [更新日志](CHANGELOG.md) |
| Security and privacy | [Security](SECURITY.en.md) | [安全与隐私](SECURITY.md) |
| Development | [Contributing](CONTRIBUTING.en.md) | [贡献指南](CONTRIBUTING.md) |

## Privacy and limitations

Orbit does not provide telemetry, cloud sync, account login, remote control, or automatic update downloads. It reads local session logs and uses global input hooks for shortcuts. Screen capture and dynamic corner sampling read screen pixels.

Optional screenshot files are unencrypted. Clipboard images may be accessible to other applications or Windows clipboard history and sync. Disabling retention does not delete existing copies. Use opaque redaction for sensitive image content; mosaic is not a confidentiality guarantee.

No independent security audit, antivirus certification, or universal compatibility claim is provided. Logs, drivers, wallpaper hosts, protected windows, and display scaling vary. Read [Security and privacy](SECURITY.en.md).

| Local data | Location |
| --- | --- |
| Configuration | `%AppData%\Orbit\config.json` |
| Runtime log | `%LocalAppData%\Orbit\Orbit.log` |
| Optional screenshot history | `%LocalAppData%\Orbit\Screenshots` |
| Optional automatic saves | `Orbit` under the Windows Pictures directory, or a configured location |

## Build from source

Use Windows and the [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0).

```powershell
git clone https://github.com/DSN90/Orbit.git
cd Orbit
dotnet build .\Orbit\Orbit.csproj -c Release
dotnet run --project .\SessionMonitor.Checks\SessionMonitor.Checks.csproj -c Release
dotnet run --project .\WindowsSecurity.Checks\WindowsSecurity.Checks.csproj -c Release
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\Publish.ps1
```

The publish script writes `release/Orbit.exe` and its SHA256 file. It does not bundle the runtime. Documentation-only changes do not require rebuilding the executable.

The recorded 1.2.3 validation passed **92 session/configuration/security checks and 109 Windows checks**. Permission-dependent symbolic-link tests were skipped. These results are historical release checks, not a claim that all desktops or wallpaper engines have been tested.

## Repository and contribution

Source and distribution are available on [GitHub](https://github.com/DSN90/Orbit) and [Gitee](https://gitee.com/dsn-kg/orbit). Report ordinary issues on the platform you use. Include version, reproduction steps, expected and actual behavior, and redacted environment details. Do not attach credentials, real conversations, or private screenshots.

See [Contributing](CONTRIBUTING.en.md). The project uses the [MIT license](LICENSE); modification and redistribution require retaining the license and copyright notice.

Floating-display interaction was inspired by [token-monitor](https://github.com/Javis603/token-monitor). Orbit uses its own local log parser and does not integrate that project's cloud, quota, or account features.
