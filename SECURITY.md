# Security policy

## Report a vulnerability

Email **shrimpdev001@gmail.com** privately. Include the Chalkak version, Windows version, steps to reproduce and the impact you observed. Remove personal screenshots, file paths and other private data before sharing logs or images. Please coordinate public disclosure with the maintainer.

## Data and permissions

- **No network access.** Chalkak does not connect to the internet and sends no telemetry.
- **Local files.** Captures are saved to the folder you choose (default `Pictures\Chalkak`). Settings are stored in `%AppData%\Chalkak\settings.txt`; unexpected errors are written to `%AppData%\Chalkak\error.log`.
- **Clipboard.** With **Copy right after capture** enabled, each capture is placed on the system clipboard, where other apps can read it.
- **Per-user install.** The installer writes only to `%LocalAppData%\Programs\Chalkak`, your Start menu (and desktop, if chosen) and `HKEY_CURRENT_USER` (uninstall entry and, if enabled, the `Run` key for start with Windows). It needs no administrator rights.

## 한국어 요약

보안 문제는 **shrimpdev001@gmail.com**으로 비공개로 알려 주세요. 찰칵은 인터넷에 연결하지 않으며, 캡처는 선택한 폴더에, 설정은 `%AppData%\Chalkak\settings.txt`에만 저장합니다.
