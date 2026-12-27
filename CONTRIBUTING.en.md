# Contributing

[简体中文](CONTRIBUTING.md) · [English home](README.en.md) · [Security](SECURITY.en.md)

Contributions should preserve a lightweight Windows application, normal-user execution, responsive input, and read-only local session monitoring.

## Bug reports

Use [GitHub Issues](https://github.com/DSN90/Orbit/issues) or [Gitee Issues](https://gitee.com/dsn-kg/orbit/issues). GitHub includes bilingual bug and feature templates.

Include:

- Orbit and Windows versions, architecture, display count, and scaling.
- Affected feature, exact reproduction, expected/actual result, and frequency.
- Input issues: all selected shortcut options, side-button recorder results, driver remapping.
- Wallpaper issues: wallpaper application/version, taskbar auto-hide, wallpaper-mode state.
- Session issues: provider, approximate log size, missing fields, and redacted errors.
- UI issues: window size, language, scaling, and redacted screenshots where useful.

**Exclude credentials, account files, complete conversations, private images, and personal configuration.** For security-sensitive reports, follow [Security](SECURITY.en.md) rather than opening a public exploit report.

## Development

Use Windows x64 and .NET 10 SDK. Git is needed for clone/commit workflows.

```powershell
git clone https://github.com/DSN90/Orbit.git
cd Orbit
dotnet build .\Orbit\Orbit.csproj -c Release
dotnet run --project .\SessionMonitor.Checks\SessionMonitor.Checks.csproj -c Release
dotnet run --project .\WindowsSecurity.Checks\WindowsSecurity.Checks.csproj -c Release
```

Windows checks can construct test forms for layout/message-loop tests. They do not install production global hooks, inject user input, or save user configuration. Report skipped permission-dependent cases accurately.

## Change requirements

1. Keep changes focused and explain cause, solution, and validation.
2. Preserve truthful metrics: do not infer missing costs, capacities, automatic compaction types, or completion events.
3. Keep low-level input hooks short; do not read disk, capture screens, redraw UI, or synchronously wait for UI inside callbacks.
4. Keep screenshot retention opt-in and preserve normal-user permission boundaries.
5. Consider restoration for desktop/taskbar/window actions; avoid unrelated windows.
6. Add regression coverage with synthetic logs and temporary directories, not developer conversations.
7. Update Chinese and English documentation together, including defaults and limitations. Documentation must describe implemented behavior rather than planned capabilities.

## Packaging and screenshots

Exit a running old version before replacing the EXE:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\Publish.ps1
```

The script updates `release/Orbit.exe` and `release/SHA256SUMS.txt`. Distribution is a Windows x64 framework-dependent single file. Documentation-only changes must not rebuild the EXE or change its checksum unnecessarily.

Generate demonstration images with:

```powershell
dotnet run --project .\tools\Documentation.Capture\Documentation.Capture.csproj -c Release -- docs/images
```

The tool renders production controls with synthetic session data. It does not initialize production hooks/startup or capture the desktop. Constructed, undisplayed history/diagnostic controls can still read local metadata; do not publish those pages without fully isolating their data. Inspect every output for personal information and label demonstrations accurately. Chinese-language images may illustrate English documentation if clearly labeled.

## Submission checklist

- [ ] Relevant builds/checks passed; skipped and unverified cases disclosed.
- [ ] No private configuration, logs, screenshot history, backup, or build cache is committed.
- [ ] Both languages, links, defaults, and menu descriptions match implementation.
- [ ] Read-only monitoring, no-background-upload behavior, and opt-in screenshot retention remain intact.
- [ ] For binary releases, version/checksum verified; documentation-only work leaves the EXE unchanged.

Contributions are distributed under the repository's [MIT license](LICENSE).
