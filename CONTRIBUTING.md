# Contributing to Chalkak

## Build and check

The app and native engine use the C# compiler included with the .NET Framework 4.x in Windows 10 and 11. Run the following commands from the repository root.

```powershell
.\build.ps1
.\tests\Verify-Release.ps1
.\tests\Verify-App.ps1
.\tests\Verify-Clipboard.ps1
.\tests\Verify-Setup.ps1
```

Use `.\build.ps1 -Debug` and `dist\debug.exe --render <folder>` to render every screen to PNG in all four languages and check layout changes. Quit a running `dist\찰칵.exe` before building.

- Keep the app and native engine free of NuGet packages and additional SDKs. The integration tests use temporary folders, private registry keys and an isolated clipboard target.
- Add UI text to `Fill()` in `src/Lang.cs` with all four languages (English, Korean, Simplified Chinese, Japanese).
- Keep both C# assembly versions, both manifests and `installer/Cargo.toml` in sync.

## Installer standard (Modern Custom)

Read [docs/MODERN_INSTALLER.md](docs/MODERN_INSTALLER.md) before changing the installer. The Rust wrapper uses an embedded WebView2 document. It passes explicit options to the verified per-user engine and falls back to the native UI when WebView2 cannot initialize. Keep `installer/src/translations.json` synchronized with `src/Lang.cs`.

Use stable x64 Rust for MSVC, Visual Studio C++ Build Tools, the Windows SDK, Node.js 24 and Edge or Chrome. The wrapper build also builds the native pair. Run it after any native rebuild so all embedded hashes match.

```powershell
.\scripts\build-modern-installer.ps1
.\tests\Verify-Release.ps1 -RequireModern
cargo fmt --manifest-path installer/Cargo.toml -- --check
cargo clippy --manifest-path installer/Cargo.toml --locked -- -D warnings
cargo test --manifest-path installer/Cargo.toml --locked
node installer/tests/wizard.cjs
```

Check the screenshots in `시안/modern-installer-qa/`. The offline browser test uses DevTools pipes, checks geometry and text contrast in both themes, and exercises keyboard controls. Keep generated screenshots and installers out of Git.

## Open a pull request

Keep each pull request focused on one change. Describe the behavior before and after, how to reproduce a bug, and which checks you ran. Include before and after screenshots for visible changes. Report vulnerabilities privately using the [security policy](SECURITY.md).

By submitting a contribution, you agree to license it under the GNU General Public License version 3 only (`GPL-3.0-only`). [Project license](LICENSE)

## 한국어 요약

본체와 설치 엔진은 Windows에서 `.\build.ps1`과 `.\tests\Verify-Release.ps1`로 빌드·검증합니다. [모던커스텀 설치본](docs/MODERN_INSTALLER.md)은 Rust MSVC와 Windows SDK를 사용합니다. Node.js와 Edge 또는 Chrome으로 네 언어의 화면과 키보드 조작을 확인하세요. 새 문구는 `src\Lang.cs`에 네 언어로 함께 넣고, PR에는 변경 이유·재현 방법·검증 결과를 적어 주세요. 기여물에는 프로젝트와 같은 GPL-3.0-only가 적용됩니다.
