# Changelog

All notable changes to Chalkak are documented here. Installers are available from the [official website](https://shrimpdev.win/en/programs/chalkak/).

## [1.2.0]

- Extract text from the latest screenshot with the `[T]` button, a dedicated shortcut or the preview’s right-click menu. Recognition runs offline using Windows OCR.
- Optionally save OCR text alongside captures, in a text subfolder or in a custom folder. Create a file for each result or append timestamped entries to a daily file.
- Choose buttons separately for the main window and mini bar with a live preview. Area capture stays visible in both.
- The compact settings panel opens on **Capture · Window**, followed by **Buttons** and **Text (OCR)**.
- Press `Space` to hold a window or area selection. Use the arrow keys to move it one pixel, `Shift`+arrows to resize and `Enter` to confirm.
- Copy the original image again from the preview and open the five most recent captures saved during the current session.
- Generate thumbnails asynchronously and limit pending saves to keep memory use bounded during repeated 4K captures.
- Installer cleanup retries locked temporary files on a later run and preserves the result of a completed update.

## [1.1.2] - 2026-12-09

First public source release under `GPL-3.0-only`.

- Capture an area, a single window, or the whole monitor under the mouse (`Ctrl+Shift+A`, `Ctrl+Shift+D`); every capture is copied to the clipboard and saved as PNG or JPG.
- Resizable window with automatic mini mode (vertical bar or horizontal pill), screen-edge drawer and tray auto-hide.
- Instant-apply settings with full keyboard support, custom shortcuts (including single keys such as `PrtSc`), and start with Windows.
- English, Korean, Simplified Chinese and Japanese UI.
- Per-user installer without administrator rights, with silent install and uninstall switches.
- Installer registers `shrimpdev` as the publisher and links to the official website.
