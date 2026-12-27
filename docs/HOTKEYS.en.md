# Hotkey configuration and input reference

[English home](../README.en.md) · [简体中文](HOTKEYS.md) · [User guide](USER_GUIDE.en.md) · [FAQ](FAQ.en.md)

Applies to **1.2.3**. Defaults refer to a new configuration; updates retain existing shortcuts. The Alt combinations in screenshots are examples, not defaults.

## Default inputs

| Function | Input | Requirement |
| --- | --- | --- |
| Desktop icons | Middle-click the desktop | Enabled by default; pointer must be on the desktop |
| Ball details | Left-click the ball | Ball must be visible |
| Window topmost | Middle-button double-click on the target window | Enabled by default |
| Auto clicker | F8 | Feature is disabled by default; enable it first |
| Full screenshot | **Hold Tab, then press Side 1** | Enabled by default |
| Region screenshot | **Hold Tab, then press Side 2** | Enabled by default |
| Region selection | Left-drag and release | Both dimensions must exceed 5 pixels |
| Cancel region selection | Right-click or Esc | Does not produce a new image |
| Paste screenshot | Ctrl + V | Target must accept clipboard images |

Side 1 and Side 2 are Windows **XButton1 / XButton2** events. Their physical order varies by mouse; driver remapping can replace them with other events. Hold selected modifiers before pressing the trigger, then release. Modifier presses may still be processed by the foreground application.

## Configuration and persistence

Open **Desktop Settings → Full-screen Screenshot Hotkey / Region Screenshot Hotkey**. Each capture has an independent enable switch and combination.

| Setting | Meaning |
| --- | --- |
| Enable screenshots | Master switch for that capture type |
| Ctrl, Alt, Shift, Tab, Win | Every checked modifier must be held |
| Ordinary keys | A–Z or top-row 0–9; comma-separated alternatives |
| Mouse buttons | Left, middle, right, Side 1, Side 2; any selected mouse button can trigger |

Checkbox changes apply immediately. Ordinary-key text applies after approximately **0.25 seconds** without typing. No restart or separate save is required. Scene and rule editors have separate save actions.

## Example: Alt + side buttons

1. Keep full capture enabled, **uncheck Tab**, and check only Alt among modifiers.
2. Leave the ordinary-key field empty.
3. Select only Side 1 among mouse buttons.
4. Repeat for region capture, selecting only Side 2.
5. Release all keys, then hold Alt and press the appropriate side button.

Checking Alt and Tab requires **Alt + Tab + side button**, not either modifier.

## Example: keyboard only

For **Ctrl + Shift + A** full capture and **Ctrl + Shift + S** region capture:

1. Check Ctrl and Shift; uncheck Alt, Tab, and Win.
2. Enter only `A` in the full-capture key field, not `Ctrl+Shift+A`.
3. **Uncheck all mouse buttons**, including the default side button.
4. Configure region capture identically but enter `S`.
5. Wait for text changes to apply, then hold Ctrl and Shift before pressing A or S.

These are examples, not guaranteed conflict-free combinations in other software. Modifier-only keyboard configurations do not trigger screenshots.

## Matching rules and supported keys

- Checked modifiers are combined with **AND**. Extra, unchecked modifiers are not strictly excluded, which can create overlapping matches.
- Ordinary keys are **alternatives**: `A,1` means A or 1, not both.
- Without mouse buttons, an ordinary-key press is the trigger. With Side 1 selected, `A,1` requires holding A or 1 and the selected modifiers, then pressing Side 1.
- Multiple selected mouse buttons are alternatives. Checking Side 1 and Side 2 allows either one.
- Selecting any mouse button makes that capture a mouse-triggered configuration; it does not also enable keyboard-only triggering.
- Supported ordinary keys: **A–Z and top-row 0–9**, case-insensitive. Numpad digits are not guaranteed equivalent.
- The ordinary-key field does **not** support F1–F24, PrintScreen, Space, arrows, punctuation, wheel events, or arbitrary macro strings.
- Auto-clicker function keys are a separate setting; their support does not extend screenshot-key support.

## Priority and conflicts

1. **Full capture wins if both screenshot configurations match.** Avoid identical or overlapping combinations.
2. Example overlap: Alt + Side 1 for full capture and Ctrl + Alt + Side 1 for region capture. The second can also match full capture because extra Ctrl is not excluded.
3. Screenshot matching precedes desktop middle-click and middle-double-click topmost handling. An unmodified middle-button screenshot can intercept those operations.
4. Unmodified left/right/side buttons can interfere with ordinary clicking, menus, or browser navigation.
5. **Trigger only while pointer is on desktop** is not a global restriction on screenshot shortcuts.
6. Scenes can disable both screenshot types. Check the active scene and foreground rules if a shortcut stops responding.
7. Other input tools, drivers, protected windows, and application privileges can affect behavior.

## Recorder

Open **Hotkey Recorder → Record and Test**. Press the intended combination to verify that Windows delivers it. The recorder's **Use this combination** result is displayed on that page but **does not assign full/region screenshot settings**. Configure those manually under Desktop Settings.

Recording a key does not mean the screenshot parser supports it. If side buttons are absent, check driver mappings; if input is detected but capture fails, check unwanted modifiers/ordinary keys, mouse selection, and scene switches.

## Capture output

Full capture includes the virtual desktop across displays. Region selection covers the virtual desktop and uses left-drag/release; right-click or Esc cancels. Protected content and secure system desktops are not guaranteed capturable.

Successful images are copied directly to the clipboard. Default operation does not save files. After cancellation, an undersized selection, or copying failure, the clipboard may still contain the previous image; check that the pasted content is new.

Enable **Configuration → Open annotation editor after region capture** for annotations. Finish with **Done** to copy, or Cancel/Esc to discard this capture. This option does not route full screenshots into the editor. History and auto-save are separate opt-ins.

## Desktop, topmost, and clicker settings

- **Middle-click desktop to hide icons:** toggles desktop display. Taskbar and wallpaper-mode options determine additional hiding. There is no separate recorder-based desktop toggle assignment.
- **Middle-button double-click keeps window on top:** toggles topmost for a regular target window.
- **Enable auto clicker:** F8 by default; the UI offers **F1–F12**. The parser recognizes higher function keys internally, but the UI does not offer F13–F24.
- Default click interval: **100 ms**, configurable **10–5000 ms**. Enabling the feature does not start clicking; press its toggle key to start/stop.
- The clicker sends left clicks at the current pointer position, not to a locked target. Stop it before configuration changes or exit; avoid destructive, payment, or send controls.

## Troubleshooting checklist

Confirm Orbit is running, the capture switch is enabled, and the combination reflects the current configuration. Release all keys before testing; hold selected modifiers before the trigger. For keyboard-only mode, clear all mouse selections and enter a supported ordinary key. Check scene rules and overlapping capture combinations. Use the recorder to verify XButton events, then test pasting into an image-capable application.

When reporting an issue, include version, capture type, all checked settings, ordinary-key text, and recorder result. Exclude credentials and private screenshots.
