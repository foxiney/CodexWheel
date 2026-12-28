# Contributing

Issues and pull requests are welcome in Chinese or English. Keep screenshots limited to the CodexWheel panel and omit private chats, account names, and local paths.

## Development

Run `.\build.ps1 -Test` on Windows from a clean source checkout. The build targets .NET Framework 4.8 with the C# 5 compiler shipped with Windows. New dependencies should be discussed before adoption.

| Source | Responsibility |
| --- | --- |
| `src/Program.cs`, `src/MainForm.cs` | Single instance, tray, message loop, pause and exit |
| `src/ZoomView.cs` | Localized controls and live shortcut guide |
| `src/Settings.cs` | Preference parsing and atomic file replacement |
| `src/Target.cs`, `src/Native.cs` | Package and window checks, Windows API declarations |
| `src/WheelSteps.cs`, `src/WheelBinding.cs` | Wheel arithmetic, hook lifecycle and key delivery |
| `tests/` | Offline checks for both process architectures |

Keep the low-level hook short. Avoid disk access, network requests, UI work and process enumeration in the mouse callback. Add a regression test for changes to matching, wheel arithmetic or input recovery. Run the [desktop checklist](docs/TESTING.md) for input and tray changes.

## Refreshing artwork

Only run these commands after changing the icon or panel. They regenerate tracked assets from the code and the real controls. The panel renderer uses an example status and never launches a hook.

```powershell
.\build.ps1
$csc = "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
& $csc /nologo /codepage:65001 /out:obj\icon.exe scripts\BuildIcon.cs
.\obj\icon.exe
& $csc /nologo /codepage:65001 /win32manifest:src\app.manifest /main:RenderPanels /out:obj\render.exe src\*.cs scripts\RenderPanels.cs
.\obj\render.exe
```

## Preparing a release

Update the version attributes in `src/Program.cs`, the release notes and both READMEs together. Run `.\build.ps1 -Package`, then follow [release verification](docs/TESTING.md). Attach the Windows ZIP and `SHA256SUMS.txt` from the same successful build to the matching release. The CI workflow only creates build artifacts.
