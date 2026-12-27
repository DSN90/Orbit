# Troubleshooting

[English home](../README.en.md) · [简体中文](FAQ.md) · [User guide](USER_GUIDE.en.md) · [Hotkeys](HOTKEYS.en.md)

## Live wallpaper disappears when hiding desktop icons

Version 1.2.1 and later hide the desktop icon list rather than its wallpaper host parents. Exit older instances and use 1.2.3. If the issue remains, report wallpaper software/version, display count, wallpaper-mode state, and reproduction steps. Private wallpaper files or full desktop recordings are not required. Corner sampling is separate and can vary with rendering mode.

## Windows already auto-hides the taskbar

Orbit respects that behavior rather than replacing it. Edge activation remains controlled by Windows. The Orbit taskbar checkbox is for its desktop display actions.

## The ball does not follow the expected chat

The default follows the main monitor selection. Foreground matching requires a unique session-ID or tool/project match; a shared project or generic title can be ambiguous. Pin the session, or select it in the monitor, activate the external window, and bind from the ball menu. Bindings last only for the current process and cannot detect chat changes inside a shared window.

## A completion alert is missing

Completion requires an explicit log event. Silence or unchanged logs are not evidence of completion. Initial/hide-period history is not replayed. Check **Customize ball → Silent session alerts**.

## The session list is empty

Confirm the provider generated local JSONL logs and check **Sources & Capacity**. Environment variables can change defaults. See [Getting started](GETTING_STARTED.en.md). Sources must be ordinary local directories; subagents are excluded, and discovery is limited to recent main sessions. Orbit does not launch a model to generate data.

## History remains loading or totals continue increasing

Large logs load in batches, so early totals are incomplete. File size, storage, and directory count affect progress. Report approximate sizes/counts and errors if loading stalls, not entire private logs.

## Total tokens exceed context capacity

Total tokens count cumulative processing, including resent context and cached input. Context is a recent-request snapshot. Neither total tokens nor their comparison to capacity determines billing.

## Capacity, speed, or compactions are unavailable

Unknown capacity needs a verified manual fallback or a log-provided value. Speed requires reliable timing; turn averages include reasoning and tool waits. Unclassified automatic/manual compaction events leave automatic counts unknown. Incomplete history, failed reads, or stale post-compaction data suppress context judgment.

## Does hiding the monitor stop all updates?

Each hidden monitor pauses its own polling. A visible ball remains independent. Expanding the ball pauses rotation, not data updates.

## Mouse movement pauses while monitoring

1.2.3 separates input hooks from UI updates and updates list rows incrementally. Exit the old instance before launching it. Report the page, session count, log sizes, display scaling, other open monitors/ball, and timing of pauses if they persist. Automated checks are not a universal hardware guarantee.

## Default hotkeys and custom input

New configurations use **Tab + Side 1** for full capture and **Tab + Side 2** for region capture. Existing settings survive updates. Alt-side configurations require unchecking Tab; keyboard-only configurations require clearing all mouse buttons. Ordinary keys support A–Z and top-row 0–9. The recorder tests input but does not assign capture settings. See [Hotkeys](HOTKEYS.en.md).

## Side-button capture does not respond

Check the capture switch, all selected modifiers, ordinary-key text, driver mappings, and active scene. Avoid overlapping full/region combinations. Use **Record and Test** to confirm XButton1/2 delivery. Test a simple combination without other capture tools. Normal testing does not require disabling protection or elevating privileges.

## Where is the screenshot?

By default it is an image in the clipboard, not a disk file. Paste into an image-capable application. Region capture requires left-drag/release; right-click/Esc cancels. With annotation enabled, finish using Done. Clipboard contention can prevent copying. A prior clipboard image can remain after cancellation/failure.

## Screenshot history is empty

History is opt-in and records subsequent successful screenshots only. It cannot recover earlier clipboard-only images. Disabling history does not delete old images; auto-save files are separate copies. Clear removes history after confirmation, not external auto-save copies.

## Which settings require saving?

Ordinary settings and ball customization save automatically. Scenes require **Save Scene**, followed by **Apply** to activate; rules require **Save Rules**. Annotation requires **Done**. Recording does not modify existing capture configuration.

## The application needs .NET or shows an unknown publisher

Install **.NET 10 Desktop Runtime, Windows x64**. The ordinary runtime, another major version, or another architecture is not equivalent. Orbit is currently unsigned and has no independent security certification. Check the source and SHA256, retain warning details, and consult [Security](../SECURITY.en.md).

## Window closure and startup

Closing the main window hides Orbit to the tray; **tray → Exit** ends it. Sign-in startup is intentionally quiet. Ball visibility follows its own preference. After moving the EXE, launch it once to update an enabled startup shortcut.

## Source code, backups, and reporting

The repository includes MIT-licensed source and a runnable EXE. Keep the license/copyright when redistributing. Export or back up under Configuration; remove private paths before sharing. To uninstall, disable startup, exit, and remove the program; settings/images require separate deletion.

Report ordinary issues on [GitHub](https://github.com/DSN90/Orbit/issues) or [Gitee](https://gitee.com/dsn-kg/orbit/issues). Include version and reproducible, redacted details. Do not upload secrets, account files, full conversations, or private images.
