<p align="center"><img src="docs/icon.png" width="88" alt="Chalkak"></p>
<h1 align="center">Chalkak (찰칵)</h1>
<p align="center">A tiny, zero-setup screenshot tool for Windows — drag an area, click a window or grab a whole monitor. Every shot is copied to the clipboard and saved as a file.</p>

<p align="center">
  <a href="https://shrimpdev.win/en/programs/chalkak/"><img alt="Download on shrimpdev.win" src="https://img.shields.io/badge/Download-shrimpdev.win-0f6cbd"></a>
  <a href="https://github.com/shrimpdev-win/chalkak/actions/workflows/check.yml"><img alt="Checks" src="https://github.com/shrimpdev-win/chalkak/actions/workflows/check.yml/badge.svg"></a>
  <a href="LICENSE"><img alt="GPL-3.0-only" src="https://img.shields.io/badge/License-GPL--3.0-blue"></a>
  <a href="https://shrimpdev.win/en/programs/chalkak/"><img alt="Version v1.1.2" src="https://img.shields.io/badge/Version-v1.1.2-326d54"></a>
  <img alt="C# · WinForms · .NET Framework 4" src="https://img.shields.io/badge/Stack-C%23%20%C2%B7%20WinForms%20%C2%B7%20.NET%20Framework%204-43556c">
  <img alt="Windows 10 · 11" src="https://img.shields.io/badge/Platform-Windows%2010%20%C2%B7%2011-0078d4">
  <img alt="EN · KO · ZH · JA" src="https://img.shields.io/badge/Languages-EN%20%C2%B7%20KO%20%C2%B7%20ZH%20%C2%B7%20JA-654e88">
</p>

<p align="center">
  <strong><a href="https://shrimpdev.win/en/programs/chalkak/">Official Website &amp; Windows Download (shrimpdev.win)</a></strong> · <a href="https://shrimpdev.win/ko/programs/chalkak/">한국어 다운로드 페이지</a>
</p>

**English** | [한국어](README.ko.md)

> *Chalkak* (찰칵) is the Korean sound of a camera shutter — *click!*

<p align="center">
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/screenshots/hero-dark.png">
  <source media="(prefers-color-scheme: light)" srcset="docs/screenshots/hero-light.png">
  <img src="docs/screenshots/hero-light.png" alt="Chalkak window showing 'Copied and saved' above a preview of the last capture, with the Capture, full-monitor and folder buttons" width="420">
</picture>
</p>

## Why Chalkak?

- **One shortcut, one gesture.** Press `Ctrl+Shift+A`, then drag to capture an area or click to capture a window.
- **Ready to paste.** Every capture is copied to the clipboard and saved as PNG (or JPG) at the same time.
- **Out of your way.** Shrink the window into a tiny bar, tuck it into a screen-edge drawer or keep it in the tray.
- **Small and private.** A single ~100 KB program with no account, no telemetry and no internet connection required.
- **Four languages.** English, Korean, Simplified Chinese and Japanese, following your Windows language by default.

## Download and install

Download the installer from the official website: **[shrimpdev.win/en/programs/chalkak](https://shrimpdev.win/en/programs/chalkak/)** (also in [한국어](https://shrimpdev.win/ko/programs/chalkak/), [中文](https://shrimpdev.win/zh/programs/chalkak/) and [日本語](https://shrimpdev.win/ja/programs/chalkak/)).

- Installs for the current user in `%LocalAppData%\Programs\Chalkak` — no administrator rights needed.
- Open Start, type **Chalkak**, and select **Chalkak (찰칵)**.
- To update, run the new installer. It asks the running app to quit, waits for any capture being saved, then replaces the files.
- To uninstall, choose **Chalkak (찰칵)** in **Settings → Apps → Installed apps**. Your screenshots and settings are kept.
- Silent install: `"찰칵 설치.exe" /silent` (add `/desktop /autostart` for a desktop shortcut and start-with-Windows). Silent uninstall: `uninstall.exe /uninstall /silent`.

## How to use

| To capture | Do this |
| --- | --- |
| An area or a single window | Click **Capture** or press `Ctrl+Shift+A`, then drag an area or click a window |
| One whole monitor | Click the monitor button or press `Ctrl+Shift+D` — the monitor under the mouse is captured at once |

Cancel an area selection with `Esc` or a right-click. Captures are saved to `Pictures\Chalkak` by default (`Pictures\찰칵` in Korean). Click the preview to open the file, or drag it straight into a chat or email.

| Pick an area | Resizes to fit your workflow |
| :--- | :--- |
| <img src="docs/screenshots/area.png" width="420" alt="Dragging over a sample cafe map page with the selection size shown"> | <img src="docs/screenshots/sizes.png" width="420" alt="The same window at several sizes, from a large preview down to vertical and horizontal mini bars"> |

| Hide in a screen-edge drawer | Four languages |
| :--- | :--- |
| <img src="docs/screenshots/drawer.png" width="420" alt="Drawer mode showing the window slid out from the screen edge and the thin strip left when hidden"> | <img src="docs/screenshots/langs.png" width="420" alt="The window in English, Korean, Simplified Chinese and Japanese"> |

### The window

- Drag anywhere to move it, and drag an edge to resize. Make it small and it becomes a button-only mini mode (also toggled from the top-right button).
- Chalkak hides itself for the moment a capture is taken, so it never appears in your screenshots.
- Chalkak lives in the notification area (tray). The ✕ button hides the window; choose **Quit** from the right-click menu to exit.
- If saving or copying fails while the window is hidden, a tray notification tells you.

### Settings

Open settings from the top-right button, or right-click the tray icon or the window and choose **Settings…**. Changes apply and save instantly, and everything works from the keyboard (`Tab`/arrows to move, `Enter`/`Space` to act, `←`/`→` to change values, `Esc` to close).

- **Shortcuts** for area and full-monitor capture (a single key such as `PrtSc` works too). Chalkak warns you at startup if another program already uses one.
- **Save to**, **File format** (PNG / JPG), **Copy right after capture**
- **Mini mode shape**: vertical bar (default) or horizontal pill
- **Auto-hide**: Off (default) · **Drawer** — docks to the left or right screen edge and slides out when you hover · **Tray** — opens from the tray icon and hides when you click elsewhere
- **Always on top**, **Start with Windows**
- **Language**: system language (default), English, 한국어, 简体中文, 日本語

## Build from source

Requirements: Windows 10 or 11. Chalkak is compiled with the C# compiler that ships with the .NET Framework 4.x in Windows (`%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`), so there is nothing to install.

```powershell
.\build.ps1                    # dist\찰칵.exe and dist\찰칵 설치.exe (installer)
.\tests\Verify-Release.ps1     # release checks
```

| File | Purpose |
| --- | --- |
| `src/Chalkak.cs` | The app: capture, windows, tray, settings |
| `src/Setup.cs` | Per-user installer and uninstaller (embeds the built app) |
| `src/Lang.cs` | UI strings. Add a line `Add("key", "English", "한국어", "简体中文", "日本語");` in `Fill()` |
| `tests/Verify-Release.ps1` | Checks the version match, the embedded app and folder validation |

`.\build.ps1 -Debug` builds `dist\debug.exe` and `dist\debug-setup.exe`. Run `dist\debug.exe --render <folder>` to save every screen as PNG in all four languages without opening a window. Quit a running `dist\찰칵.exe` before building.

Settings are stored in `%AppData%\Chalkak\settings.txt`. See [CONTRIBUTING.md](CONTRIBUTING.md) to send a change, [SECURITY.md](SECURITY.md) to report a vulnerability, and [CODE_SIGNING.md](CODE_SIGNING.md) for our Windows code signing policy (SignPath Foundation).

## License

Copyright © 2026 shrimpdev. Licensed under the [GNU General Public License v3.0 only](LICENSE) (`GPL-3.0-only`).
