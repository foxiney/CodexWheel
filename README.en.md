# CodexWheel

**Hold Ctrl and scroll to zoom in the Codex desktop app on Windows.** The shortcut applies only when the Codex window is in front and the pointer is over that same window. Release Ctrl to scroll normally.

[简体中文](README.md) · [Testing](docs/TESTING.md) · [MIT license](LICENSE)

<img src="docs/panel-en.png" alt="CodexWheel panel with zoom direction, notches per step and numpad mode" width="452">

## Quick start

1. Download `CodexWheel-v1.1.0-windows.zip` from **Releases** and extract it. If a release is unavailable, build from source below.
2. Exit any previous version from the tray, then run `CodexWheel.exe`.
3. Click inside a Codex conversation. Keep the pointer in the window and scroll while holding Ctrl.

| Default gesture | Result |
| --- | --- |
| Ctrl + wheel up | Zoom in one step |
| Ctrl + wheel down | Zoom out one step |
| Ctrl + 0 | Reset using the built-in Codex shortcut |

Codex controls the zoom level and which interface elements scale. To change only the code font, use **Settings → Appearance** in Codex.

**Compatibility** requires Windows 10 or 11, .NET Framework 4.8 and the packaged `OpenAI.Codex` desktop app. Both `ChatGPT.exe` and `Codex.exe` in that package are supported. Standalone browsers, the VS Code extension and the CLI are outside the target. Some releases host ChatGPT and Codex in the same desktop window. The shortcut can affect both views.

## Controls

- **Notches per zoom step** defaults to 1. Set it to 2 or 3 for a sensitive wheel. Scroll those notches in sequence. Changing direction or pausing discards any partial step.
- **Reverse wheel direction** makes scrolling up zoom out. The guide on the panel updates immediately.
- **Numpad mode** sends the numeric keypad plus and minus shortcuts for keyboard layouts that do not respond to the default keys. A physical keypad is unnecessary.

Close the window or press Esc to hide it. Click the tray icon or run the executable again to reopen the panel. Right-click the tray icon to pause, resume or exit. Start with `.\CodexWheel.exe --tray` to skip the panel. The app does not register itself to start at login.

The UI follows the Windows display language and supports Chinese and English. Changing an option saves the three preferences in `%LOCALAPPDATA%\CodexWheel\settings.ini`. Pause lasts only for the current session. Exit and delete the settings file to reset preferences. Delete the extracted files to uninstall.

## How it works

Foreground events determine when the mouse hook is active. CodexWheel checks the window class, process path and package family. Only an explicit no-package result permits a narrow WindowsApps path fallback. Switching away from the target or pausing removes the mouse hook.

For eligible vertical wheel events, CodexWheel checks modifier states and sends the zoom key pair while Ctrl is held. It has no keyboard hook, network calls or telemetry. It does not read window titles, chat content or clipboard data, or modify the Codex installation or preferences. The executable is unsigned.

## Troubleshooting

1. Click the conversation and test `Ctrl + =` and `Ctrl + -` directly. A focused embedded browser may receive the shortcut. See the [official shortcut reference](https://learn.chatgpt.com/docs/reference/commands).
2. Check that the panel says **Enabled**, select one notch and temporarily pause any other wheel remapper. The helper ignores additional Shift, Alt or Windows modifiers and wheel events marked as injected.
3. Run both apps as a regular user. Different privilege levels can block input. If detection fails, include the Windows and Codex versions in an issue and omit private chat content.

## Build

Run one of these commands in Windows PowerShell 5.1 or PowerShell 7 from the repository root. The build uses the .NET Framework compiler supplied with Windows and needs no NuGet packages.

```powershell
.\build.ps1           # Build dist\CodexWheel.exe
.\build.ps1 -Test     # Build and run tests
.\build.ps1 -Package  # Build, test, then create a Windows ZIP and SHA256SUMS.txt
```

Check a download with `Get-FileHash .\CodexWheel-v1.1.0-windows.zip -Algorithm SHA256` and compare the output with the checksum on the same release.

CodexWheel is an independent community utility unaffiliated with OpenAI.
