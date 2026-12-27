# Security and privacy

[简体中文](SECURITY.md) · [English home](README.en.md)

Applies to Orbit **1.2.3**, Windows x64 / .NET 10. This document describes implementation and recorded checks; it is not a security certification or guarantee of defect-free software.

## Data and permissions

| Area | Behavior and limits |
| --- | --- |
| Network | The application has no HTTP client, listener, telemetry, account login, cloud upload, remote execution, or automatic update download. SDK dependency restoration during builds is separate and can use the network. |
| Session logs | Reads local Codex / Claude Code JSONL files. Parsing processes complete lines in memory, which may include conversation text, but retained state is limited to metrics, project/model/session identifiers, timing, and errors. It does not persist prompts/replies or read account credential files. |
| Paths | Session sources, configuration, and screenshot storage reject UNC/device paths, mapped network drives, and reparse links. A user's explicit export through a file dialog is not an upload service. |
| Input | Global keyboard/mouse hooks match shortcuts and desktop actions. Pressed-key state is in memory only; there is no persistent key log or input upload. The recorder displays user-requested combinations. |
| Screen | Reads pixels for user-triggered screenshots and enabled corner-color sampling; not background video recording or remote viewing. |
| Clipboard | Writes screenshots and explicitly selected history images. Diagnostics do not inspect clipboard content. Other apps and Windows clipboard history/sync may access copied images. |
| Screenshots | History and auto-save are off in new configurations. Enabled files are unencrypted and may contain sensitive data. Turning retention off does not delete existing copies. History clearing confirms first; external auto-save copies are separate. |
| Configuration/logs | Configuration and backups may include local paths and preferences. Runtime logs record diagnostic error types/codes, approximately 1 MB per file with one rotated copy, not conversations, screenshots, or input. |
| Startup | Off by default. Creates a current-user `Orbit.lnk` using the Windows Shell Link API with a fixed `--startup` argument. No temporary VBS, service, scheduled task, or script interpreter is used. Disabling removes the shortcut. |
| Privileges | Manifest uses `asInvoker` and `uiAccess=false`; no automatic elevation. Higher-privilege windows can be inaccessible to normal window actions. |

Configuration is under `%AppData%\Orbit`; runtime logs and history are under `%LocalAppData%\Orbit`. Automatic screenshots default to `Orbit` under Pictures, falling back to `%LocalAppData%\Orbit\Exports`. User-folder permissions are not encryption or isolation from malicious software running as the same user.

## Implemented safeguards

- .NET 10-based distribution; keep the required Desktop Runtime patched according to Microsoft's [support policy](https://dotnet.microsoft.com/platform/support/policy/dotnet-core).
- No third-party NuGet dependencies, runtime plugin loading, dynamic-code loading, or script execution. Native imports resolve from Windows System32.
- Typed JSON configuration, maximum 1 MB and nesting depth 32. Numeric ranges, strings, collections, nulls, and enumeration values are normalized.
- Same-directory temporary configuration and atomic replacement, with fallback to the previous valid configuration. A damaged primary file does not overwrite a valid recovery copy.
- Oversized JSONL lines above 8 MB are skipped; incremental reads have byte budgets. Per-log deduplication is bounded to 100,000 message/compaction identifiers, with incomplete-usage warnings at limits. Overflow is not presented as a trustworthy total.
- Opaque redaction replaces output pixels with black. Mosaic only reduces clarity and is not appropriate protection for secrets, codes, or identity documents. Original material can remain elsewhere.
- New installations do not enable screenshot retention, startup, or automatic minimization of other apps. Existing opt-in preferences are retained.
- Published SHA256 and source/build scripts support verification. A checksum is not a digital signature and cannot detect an attacker replacing both EXE and checksum.

## Recorded validation and untested areas

These are release records, not claims that the tests were rerun for documentation changes.

| Version | Recorded checks |
| --- | --- |
| 1.2.3 | 92 session/configuration/path checks and 109 Windows checks passed. Covered independent input-thread response, asynchronous UI dispatch, lifecycle races, side-button/keyboard matching, settings snapshots, move-event fast paths, and incremental 80-session rendering with selection/scroll/sort preservation. |
| 1.2.2 | 34 Windows checks, including header-layout cases across three widths and four layout scales, repeated language switching, and page rebuilding. Simulated layout scaling is not a real cross-monitor DPI test. |
| 1.2.1 | 92 session/configuration/path checks and 18 Windows checks. Covered icon-list versus wallpaper-host identification, nested WorkerW windows, missing-icon handling, and restoration. |
| 1.2.0 | Added alert deduplication, no initial-history replay, quiet startup, and desktop-restoration regression coverage. |
| 1.1.0 | 80 session/metric/path checks and eight Windows shortcut/library/redaction checks. Junction rejection was checked where symbolic-link creation permission was unavailable. |

The 1.2.3 synthetic UI benchmark updated 80 sessions 100 times in approximately 29 ms without rebuilding rows or rewriting unchanged cells. It excludes log parsing and is **not a measurement of real mouse latency**.

Permission-restricted symbolic-link cases were explicitly skipped. Some real Explorer checks could not access the desktop. Automated input tests do not install production hooks, inject user input, or capture/alter the desktop. Actual wallpaper compatibility, real monitor scaling, and input smoothness require desktop validation.

No independent penetration test, antivirus certification, or comprehensive dynamic network audit has been performed. The EXE has no Authenticode signature and can show an unknown-publisher warning. Local path prechecks do not fully defend against same-user races; malicious or very large logs/images can still consume resources.

## Reporting

For ordinary non-sensitive bugs, use [GitHub Issues](https://github.com/DSN90/Orbit/issues) or [Gitee Issues](https://gitee.com/dsn-kg/orbit/issues). Include version, minimal redacted reproduction, expected result, and actual behavior.

**Do not publish API keys, access tokens, account files, full conversations, private screenshots, or personal configuration.** For exploitable vulnerabilities, use a private reporting option if the platform offers one, or a private contact channel explicitly provided by the maintainer. If neither exists, request a private channel without publishing exploit details. No dedicated security mailbox or response-time commitment is currently specified.
