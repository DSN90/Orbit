# Changelog

[简体中文](CHANGELOG.md) · [English home](README.en.md) · [Current binary](release/Orbit.exe)

Documentation changes do not change the application version. The project file and EXE remain the source of version information.

## GitHub and bilingual documentation

- Added a GitHub publication destination while preserving the Gitee repository.
- Added an English homepage, getting-started guide, complete menu reference, hotkey reference, FAQ, security policy, contribution guide, and changelog.
- Added reciprocal language links and bilingual GitHub issue / pull-request templates.
- Preserved desktop → floating ball → session monitoring presentation order.
- Application remains **1.2.3**; the executable and checksum are unchanged.

## Documentation — 2026-11-27

- Reorganized the homepage and provided four production-control demonstrations using synthetic data.
- Added complete menu/default-setting and hotkey guides, including Alt-side and keyboard-only examples.
- Clarified that recording does not assign shortcuts, scene edits require saving, and screenshot retention is opt-in.
- Added FAQ, contribution guidance, and reusable documentation rendering tooling.

## 1.2.3 — 2026-11-26

- Moved global keyboard/mouse hooks to an independent message thread.
- Passed irrelevant motion events through without allocation; queued screenshot, window, tray, and UI actions asynchronously.
- Applied immutable input-setting snapshots while retaining immediate configuration updates.
- Updated session rows/cells incrementally, preserving selection, sorting, and scroll anchors.
- Avoided rerendering unchanged details and paused polling/rendering for hidden monitor pages while keeping visible balls independent.
- Recorded 92 session/configuration/security checks and 109 Windows checks passed. Permission-restricted symbolic-link cases were skipped.
- A synthetic 80-session/100-update benchmark was about 29 ms, excluding parsing; it is not a real mouse-latency guarantee.

## 1.2.2 — 2026-11-26

- Fixed progressive logo displacement after repeated language switching.
- Constrained header layout and added width/scale/language-switch regression checks.
- Layout scaling checks do not represent real cross-monitor DPI testing.

## 1.2.1 — 2026-11-26

- Preserved live-wallpaper parent windows when hiding the desktop icon list.
- Shared the fix across desktop toggles, wallpaper mode, and scenes.
- Added nested desktop-host, missing-icon, and restoration checks.

## 1.2.0

- Added silent cross-session context/compaction/explicit-completion alerts; eight recent notices are kept in memory.
- Avoided replaying initial or hidden-period history and inferring completion from inactivity.
- Added quiet sign-in startup and reopening of an existing instance.
- Wallpaper mode can hide the floating ball and respects taskbar auto-hide.

## Earlier development

Introduced desktop controls, screenshots/annotations, window management, scenes, local Codex / Claude Code monitoring, customizable floating display, and the dark blue-gray design. Dates not established by release records are not inferred.
