# Feature and menu reference

[English home](../README.en.md) · [简体中文](USER_GUIDE.md) · [Hotkeys](HOTKEYS.en.md) · [Getting started](GETTING_STARTED.en.md) · [FAQ](FAQ.en.md)

Applies to **1.2.3**. Chapters prioritize desktop controls, the floating ball, and session monitoring. Defaults refer to new configurations; upgrades retain saved preferences. Chinese and English UI modes have the same functionality.

## 1. Desktop controls

Open **Feature Center → Desktop Settings**. Ordinary settings apply and save automatically.

![Desktop settings with an example Alt configuration](images/desktop-settings.en.png)

### 1.1 Middle-click, taskbar, and wallpaper mode

| Setting | Default | Behavior |
| --- | --- | --- |
| Middle-click desktop to hide icons | On | Middle-click the desktop to hide icons; repeat to restore. Live-wallpaper parent windows are not hidden. |
| Hide Windows taskbar at the same time | Initialized from Windows auto-hide state | Determines taskbar handling during desktop display; existing auto-hide remains under Windows control. |
| Wallpaper mode: also hide the session ball | Off | Hides a visible ball along with icons and restores its previous visibility when leaving the mode. |
| Middle-button double-click keeps window on top | On | Double-click the middle button on a regular window to toggle topmost. |

Taskbar and wallpaper options are disabled when desktop middle-click is off. While wallpaper mode is active, the tray's ball-visibility command is unavailable; middle-click the desktop again to leave the mode. With Windows auto-hide enabled, the taskbar can still appear at the screen edge.

### 1.2 Behavior and appearance

| Setting | Default / range | Description |
| --- | --- | --- |
| Language | Chinese | Select English or Chinese; user-defined scene, process, and project names are unchanged. |
| Start with Windows | Off | Starts quietly for the current user after sign-in; also available from the tray. |
| Trigger only while pointer is on desktop | On | Used by the classic desktop-menu behavior; does not restrict all screenshot or window controls to the desktop. |
| Open classic desktop menu on right-click | On | Attempts to invoke the classic menu on the desktop, not a permanent system-wide menu replacement. |
| Minimize selected apps after startup | Off | After the configured delay, minimizes matching main windows without terminating processes. |
| Delay | 90 seconds; 1–3600 | Wait before the minimize operation, not how long windows stay minimized. |
| Process names | `QQ` | Comma-separated names, e.g. `QQ,WeChat`, rather than window titles or paths; omit `.exe`. |
| Trim memory working set | Off | Trims only Orbit's working set, not other applications; not a speed guarantee. |
| Trim interval | 10 seconds; 5–600 | Interval for enabled working-set trimming. |
| Enable desktop corner mask | Off | Overlay effect; does not alter hardware or every window's native corners. |
| Corner radius | 32; 1–100 | Larger values increase the masked corner area. |
| Use a fixed mask color | Off | Off uses corresponding screen-region samples; on uses the selected color. |
| Choose color | Black initially | Available when fixed color is enabled; changes apply immediately. |

Minimization is delayed rather than continuously enforced. Reapplying related configuration can restart its timer. Screen sampling is not a wallpaper-provider API; animated or hardware-accelerated backgrounds can affect matching. Use a fixed color when visual stability is more important.

### 1.3 Clicker and screenshot shortcuts

The clicker is off by default, toggled with **F8** once enabled, with a **100 ms** default interval. The UI offers F1–F12 and intervals of 10–5000 ms. It sends left clicks at the current pointer position.

Full capture defaults to **Tab + Side 1** and region capture to **Tab + Side 2**. Both are enabled on a new configuration. Alt combinations require unchecking Tab; keyboard-only combinations require clearing all mouse selections. See [Hotkeys](HOTKEYS.en.md).

### 1.4 Scenes and automatic rules

Scenes combine desktop icons, taskbar handling, corner masks, and screenshot switches. They do not save complete window layouts or start another Orbit instance.

| Initial scene name | Hide icons | Hide taskbar | Corner mask | Screenshots |
| --- | --- | --- | --- | --- |
| `默认` (Default) | No | No | Off | On |
| `壁纸展示` (Wallpaper display) | Yes | Yes | On | On |
| `游戏` (Game) | No | No | Off | **Off** |
| `工作` (Work) | No | No | Off | On |

Initial scene names are user data and do not change when the UI language changes. A wallpaper scene is distinct from middle-click wallpaper mode; scenes have no dedicated ball-visibility option.

**Create and apply a scene:** select **Add**, assign a unique name, configure icon/taskbar/corner/screenshot options, and optionally enter processes to minimize. Click **Save Scene**, then select the scene and click **Apply**. Merely selecting a row does not activate it.

The scene screenshot switch affects both capture types, not their key combinations. Manual application with a process list configures delayed minimization using the desktop delay; an empty list disables that feature. A Game scene can therefore explain nonresponsive screenshot shortcuts. **Delete** currently has no second confirmation and does not undo the current desktop state. Changes to an already-applied scene can require switching to another scene and back.

Enter automatic rules as one **`process=scene`** per line, then click **Save Rules**. For the built-in Work scene:

```text
Code=工作
notepad=工作
```

Create the referenced scene before saving a rule. Orbit checks the foreground process approximately every **1.5 seconds**. Process matching is case-insensitive, with `.exe` optional; scene names must match the saved name. The first matching rule is used. Window titles, web addresses, and background processes are not rule selectors.

After leaving a matched application, Orbit falls back to the scene named exactly **`默认`**, if present, rather than restoring an arbitrary previous state. Renaming/deleting it affects fallback. To disable rules, clear the rule editor, save, and apply the desired scene.

Automatic application updates icons, taskbar, corner masks, and screenshot switches; do not rely on it to perform the process-minimization action of manual scene application. The same automatic scene is not reapplied on every tick. Manual wallpaper mode suspends idle/scene handling. Automatic rules can override manual preferences.

## 2. Floating ball

Open **tray → Show session ball** or **Session Monitor → Open Session Ball**.

![Ball and expanded details using demonstration data](images/floating-ball.en.png)

### 2.1 Interaction

- Click to expand all selected fields; click again or use **Collapse** to close details. Esc closes focused details.
- Drag to reposition; position is saved.
- Hover for detailed values, the session identifier, and explanations.
- Right-click for the ball menu, distinct from the tray menu.
- Expanded details pause field rotation, not data refresh.
- **Monitor** opens the main monitor; **Customize** opens ball settings.

### 2.2 Right-click menu

| Command | Effect |
| --- | --- |
| Open session monitor | Opens the main monitor page. |
| Customize ball… | Opens fields, order, appearance, and alert settings. |
| Follow mode → Main window selection | Default; follows the main monitor's selected session, including its latest-update following. |
| Follow mode → Foreground window | Matches explicit session IDs or tool/project evidence; ambiguous windows remain unmatched. |
| Follow mode → Pinned session | Keeps the pinned session rather than following the foreground window. |
| Choose and pin session | Selects a discovered main session and switches to pinned mode. |
| Bind selected session to last foreground window | Associates the main selected session with the preceding external window; disabled without both inputs. |
| Always on top | Toggles ball topmost state. |
| Reset position | Moves the ball near the upper-right of the working area on the pointer's display. |
| Hide ball | Hides only the ball; reopen from the tray or monitor. |

For binding: **select a session in the main monitor → activate the target external window → right-click the ball → bind**. Bindings last for the current Orbit process. Pinned session preferences persist. Switching chats inside one window requires reselection or rebinding. Latest-update order is not proof of foreground identity.

### 2.3 Fields and appearance

![Field and appearance configuration, English UI preview](images/ball-customization.en.png)

Check fields and use **Up / Down** to reorder. Ten fields are available: Total, Context, Latest, Cache, Speed, Auto compact, All compacts, Model, Project, and Used / capacity.

Default order: **Total → Context → Cache → Speed → Auto compact**. Unchecking fields only hides them; it does not delete logs.

| Setting | Default | Range / behavior |
| --- | --- | --- |
| Session source | Main selection | Selection, foreground, or pinned |
| Pinned session | None specified | Choose a discovered session |
| Font | 10 | 8–14 |
| Opacity | 95% | 50–100%; lower is more transparent |
| Light theme | Off | Ball appearance, not Windows system theme |
| Topmost | On | Same preference as Always on top |
| Show at startup | Off | Separate from launching Orbit at Windows sign-in |
| Rotation | **5 seconds** | **1–30 seconds** |
| Ball size | **88** | **72–112**, affected by display scaling |
| Silent session alerts | On | Threshold, compaction, and confirmed completion notices |
| Warn / Critical | **70% / 90%** | Warn 1–99; critical greater than warn, at most 100 |
| Field order | Selected order | Preview of rotation order |

Changes apply and save immediately; **Close** is not a discard action. Showing/hiding the ball also updates its startup-visibility preference. To hide it now but show it next launch, review **Show at startup** afterward. Wallpaper-mode hiding is temporary and restores previous visibility.

### 2.4 Value markers and alerts

| Marker | Meaning |
| --- | --- |
| `k`, `M`, `B` | Thousands, millions, billions; expand/hover for detail |
| `*` | Manual capacity fallback |
| `≈` | Turn-average speed including reasoning and tool waits |
| `?` | Unknown automatic/manual compaction classification |
| `…` | History is incomplete or a prior value is retained after a read error; inspect details |
| `—` | Missing, unavailable, or insufficient data; not zero |

Alerts do not play sound, show system popups, or steal focus. The latest eight notices are held in memory. Initial history and activity while hidden are not replayed. Completion requires explicit log evidence; lack of new log records is not a completion signal.

## 3. Session monitoring

![Session monitoring with synthetic examples](images/session-monitor.en.png)

### 3.1 Toolbar and selection

| Control | Function |
| --- | --- |
| Refresh | Requests discovery/reading; does not generate a model request. |
| Sources & Capacity | Shows or hides source-path and fallback-capacity controls. |
| Open Topmost Monitor | Opens a separate non-modal monitor without locking the main window. |
| Open Session Ball | Opens the floating ball. |
| Follow latest updated session | On by default; follows log update order, not verified foreground identity. |
| Session list | Click to select and disable following; recheck following to resume. Column headings support sorting. |

Visible monitors refresh incrementally every **2 seconds**, discover logs every **10 seconds**, and inspect up to **40 recent main-session logs per provider**, excluding subagents. Hidden pages pause their own polling; a visible ball remains active independently.

### 3.2 Paths and capacity

| Provider | Automatic path |
| --- | --- |
| Codex | `%CODEX_HOME%\sessions`, otherwise `%USERPROFILE%\.codex\sessions` |
| Claude Code | `%CLAUDE_CONFIG_DIR%\projects`, otherwise `%USERPROFILE%\.claude\projects` |

Use ordinary local log directories; network shares, mapped network drives, and reparse links are unsupported. Blank paths restore detection. Text/capacity changes apply after about **0.6 seconds**.

Capacity defaults to **0**, meaning only log-provided capacity is trusted. Manual capacity accepts 0–10,000,000 tokens and applies only when the log lacks capacity. Keep it at zero unless the actual capacity is known.

### 3.3 Metrics

| Metric | Definition |
| --- | --- |
| Total tokens | Session processing volume including cached input and resent context; neither current context length nor a bill |
| Context | Most recent request input + output snapshot, not live tokenization of newly typed text |
| Latest turn/request | Labeled according to available log granularity |
| Cache | Cache-read tokens / all input tokens, including cache reads and writes |
| Speed | Reliable logged generation timing, or a labeled turn average that includes reasoning/tool waits |
| Automatic compactions | Confirmed automatic triggers; unknown classifications are not zero |
| All compactions | Confirmed logged compaction events |
| Model / Project / Source | Identifies the selected session; may contain sensitive paths or identifiers |

Defaults are green below 70%, yellow from 70%, red from 90%. Unknown capacity, incomplete history, failed reads, or stale post-compaction context suppress confident percentages/colors. Compaction does not imply cumulative totals reset.

## 4. Screenshots and hotkeys

### 4.1 Capture configuration

Full capture: **Tab + Side 1**. Region: **Tab + Side 2**. Left-drag and release selects; right-click or Esc cancels. Successful images go to the clipboard. Upgrades preserve custom combinations.

Configure under **Desktop Settings**. Alt-side combinations require clearing Tab. Keyboard-only shortcuts require all mouse buttons cleared and a supported ordinary key. Full capture wins overlapping matches. See [Hotkeys](HOTKEYS.en.md).

### 4.2 Recorder

**Hotkey Recorder → Record and Test** verifies incoming keyboard or mouse events. **Use this combination** displays the recording but does not assign screenshot shortcuts. Recorded keys may exceed the screenshot parser's supported range.

### 4.3 History and saving

| Control | Behavior |
| --- | --- |
| Keep screenshot history | Off by default; records future successful screenshots in the history directory. |
| Auto-save to Pictures | Off by default; separately saves future successful captures, PNG by default. |
| Time / Size / File list | Displays retained history; double-click copies an image. |
| Refresh | Reloads history. |
| Copy | Copies the selected image. |
| Open Folder | Opens the history directory, not necessarily the auto-save directory. |
| Clear | Confirms before deleting history PNGs; does not remove external auto-save copies. |

Clipboard output needs neither saving option. History is stored in `%LocalAppData%\Orbit\Screenshots`; limit defaults to 20 and is adjustable from 1–200 under Configuration. Old excess history is trimmed when another history image is recorded, not immediately upon changing the limit.

Auto-save defaults to `Orbit` under Windows Pictures, falling back to `%LocalAppData%\Orbit\Exports` if Pictures is unavailable. Enabling both options produces two copies. Turning an option off stops future writes and does not delete existing files or recover previous clipboard-only images.

There is no save-folder/format picker on this page. Advanced users can export configuration, edit `ScreenshotSaveDirectory` to an ordinary local path and `ScreenshotFormat` to `PNG` or `JPEG`, then import. History remains PNG. Avoid editing a configuration file being written by a running process.

### 4.4 Annotation editor

Enable **Configuration → Open annotation editor after region capture**. The editor applies only to region captures.

| Tool / command | Operation |
| --- | --- |
| Arrow | Drag to add an arrow. |
| Rectangle | Drag to outline a region. |
| Mosaic | Pixelates a region; not a confidentiality guarantee. |
| Text | Click a position and enter text in the prompt. |
| Redact | Covers a region with opaque black pixels. |
| Color | Selects color for applicable tools; does not make redaction transparent. |
| Undo | Removes the latest mark. |
| Done | Copies the edited result and records it according to enabled saving options. |
| Cancel / Esc | Discards this capture without replacing the clipboard image. |

Review coverage before sharing. Unredacted content may remain in the source application or earlier files.

## 5. Window management

Click **Refresh**, select a Process / Title row, then apply a command. Protected, special, or higher-privilege windows may not respond; normal use does not require elevating Orbit.

| Command | Effect |
| --- | --- |
| Toggle Topmost | Toggles the selected window's topmost state. |
| Clear All Topmost | Attempts to clear all enumerated visible topmost windows, including states set by other applications. |
| Center | Centers the selected window in its display's working area. |
| Move to Next Display | Moves to the next monitor; no cross-display target exists on a single monitor. |
| 80% Opacity | Makes the window **80% opaque / 20% transparent**; the Chinese wording can be misleading. |
| Restore Opacity | Restores full opacity. |
| Mouse Passthrough | Enables passthrough behavior; return to the Orbit list to disable it. |
| Disable Passthrough | Removes the selected window's passthrough flag. |
| Hide Window | Hides without ending the process; it leaves the visible-window list. |
| Restore Hidden | Restores windows tracked as hidden by this page in the current Orbit run. |

Confirm effects one at a time. Hidden-window records are in memory; crashes/forced termination can prevent restoration. Explicitly undo opacity, passthrough, or topmost changes when no longer required rather than assuming main-window closure resets them.

## 6. Entry points and menus

Double-clicking the EXE or tray icon opens the existing feature center. Closing it hides to tray. The independent topmost monitor is non-modal. Use **tray → Exit** for complete shutdown.

### 6.1 Application of settings

Ordinary checkboxes, numeric values, and language choices apply automatically. Desktop text changes wait approximately 0.25 seconds; session-source settings wait about 0.6 seconds. Ball settings save immediately. Scenes require **Save Scene**, activation requires **Apply**, and rules require **Save Rules**. Recording does not assign hotkeys; annotation requires **Done**.

### 6.2 Tray menu

| Item | Function / default |
| --- | --- |
| Memory trim | Toggle Orbit working-set trimming; off. |
| Desktop corner mask | Toggle masks; off. |
| Auto clicker | Enable/disable the feature; off. Its toggle key starts/stops actual clicking. |
| Start with Windows | Current-user sign-in startup; off. |
| Session monitor | Opens the main monitor page. |
| Show / Hide session ball | Toggles ball visibility; unavailable during manual wallpaper mode. |
| Show settings | Opens the main feature center. |
| Exit | Stops Orbit and runs cleanup/restoration. |

Startup runs after user sign-in, not as a system service. Ball startup visibility is separate. Keep the EXE in a permanent location and launch it after moving to refresh an enabled startup shortcut.

### 6.3 Actual tab order

The UI order is **Session Monitor, Desktop Settings, Hotkey Recorder, Screenshot History, Scenes and Rules, Window Manager, Diagnostics, Configuration**. This reference prioritizes feature explanations differently without changing the UI.

## 7. Configuration and diagnostics

### 7.1 Feature options

| Option | Default / range | Behavior |
| --- | --- | --- |
| Enter desktop showcase mode when idle | Off | Hides icons after inactivity; restores on input. |
| Idle seconds | 300; 10–86400 | Based on Windows last input; does not lock Windows or launch wallpaper software. |
| Open annotation editor after region capture | Off | Requires Done to output the annotated capture. |
| Pause corner mask for fullscreen apps | On | Attempts to suspend the mask while the foreground window covers its screen. |
| Screenshot history limit | 20; 1–200 | Trims excess history when the next history image is recorded. |

Idle display uses the taskbar preference but is not the manual wallpaper mode. Combining idle handling, rules, and manual hiding can change the same visibility state; test each mechanism separately.

### 7.2 Configuration commands

| Command | Behavior |
| --- | --- |
| Configuration File | Displays `%AppData%\Orbit\config.json` by default. |
| Export Configuration | Saves JSON to a chosen location; suggested name `Orbit-config.json`. |
| Import Configuration | Reads valid ordinary local JSON, maximum 1 MB, attempts an existing-file backup, replaces settings, and applies them. |
| Create Backup | Writes a timestamped `.bak` beside configuration; fails if no valid file can be backed up. |
| Restore Defaults | Requires confirmation, resets feature preferences and hotkeys, but **retains current language**. |
| Open Configuration Folder | Opens the local settings folder. |

Export before importing. Configuration can contain private directories and process names, but export does not include screenshots, model accounts, or conversation contents. Restore Defaults is not uninstall and does not delete screenshots/logs; do not assume it immediately rebuilds deleted scene entries. To import a backup, copy `.bak` to a `.json` file and retain the original backup.

### 7.3 Diagnostics

**Run Diagnostics** displays Orbit, Windows, .NET, architecture, monitors, virtual-screen bounds, taskbar auto-hide state, window count, configuration/log paths, and recent runtime logs. It does not inspect clipboard contents or perform antivirus scanning or automatic repair. Remove private paths, titles, and identifiers before sharing.

## 8. Operational precautions

Exit the old instance before updating. Stop auto clicking and explicitly restore unneeded window modifications. Optional image retention is local and unencrypted, and Windows clipboard features may retain copies. Check exported configuration and diagnostic screenshots for private information. Orbit is neither an account-quota nor billing service. Missing log data is not inferred.

See [FAQ](FAQ.en.md) and [Security](../SECURITY.en.md) for limitations and reporting guidance.
