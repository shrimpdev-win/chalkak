# Contributing to Chalkak

## Build and check

You only need Windows 10 or 11 — the build uses the C# compiler included with the .NET Framework 4.x in Windows. From the repository root:

```powershell
.\build.ps1
.\tests\Verify-Release.ps1
```

Use `.\build.ps1 -Debug` and `dist\debug.exe --render <folder>` to render every screen to PNG in all four languages and check layout changes. Quit a running `dist\찰칵.exe` before building.

- Keep the build dependency-free: no NuGet packages or extra SDKs.
- Add UI text to `Fill()` in `src/Lang.cs` with all four languages (English, Korean, Simplified Chinese, Japanese).
- Keep `AssemblyVersion` in `src/Chalkak.cs` and `src/Setup.cs` identical.

## Open a pull request

Keep each pull request focused on one change. Describe the behavior before and after, how to reproduce a bug, and which checks you ran. Include before and after screenshots for visible changes. Report vulnerabilities privately using the [security policy](SECURITY.md).

By submitting a contribution, you agree to license it under the GNU General Public License version 3 only (`GPL-3.0-only`). [Project license](LICENSE)

## 한국어 요약

Windows만 있으면 `.\build.ps1`과 `.\tests\Verify-Release.ps1`로 빌드·검증할 수 있습니다. 새 문구는 `src\Lang.cs`에 네 언어로 함께 넣고, PR에는 변경 이유·재현 방법·검증 결과(화면 변경 시 전후 캡처)를 적어 주세요. 기여물에는 프로젝트와 같은 GPL-3.0-only가 적용됩니다.
