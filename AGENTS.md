# Chalkak (찰칵) — Agent & Project Guidelines

Windows 10/11용 경량 오프라인 화면 캡처 및 Windows OCR 도구(`GPL-3.0-only`).
현재 본체와 설치 엔진은 Windows 내장 `.NET Framework 4.x` C# 컴파일러(`csc.exe`) 기반 단일 코드베이스(`src\Chalkak.cs`, `src\Ocr.cs`, `src\Lang.cs`, `src\Setup.cs`)로 유지한다.

## 1. 설치 프로그램 필수 원칙: 모던커스텀 (Modern Custom)

- **찰칵의 Windows 설치본(설치 프로그램)은 반드시 모던커스텀(Modern Custom) 표준으로 진행한다.**
  - `Molliplog`, `Token Usage`, `TailnetMount`, `TailnetDesk`, `Livingscape` 등 `shrimpdev` 계열 프로젝트가 공통으로 적용 중인 모던커스텀 설치 프로그램 기준을 따른다.
  - 기본 WinForms 대화상자나 기본 레거시 NSIS 마법사 UI를 최종 배포 설치본으로 유지·되돌리지 않는다.
- 상세 UX·시각 디자인·보안·무인 CLI·검증 게이트·현재 `src\Setup.cs` 대비 갭 분석 및 구현 경로(WebView2 래퍼 vs 무의존 C# 모던 UI)는 반드시 [`docs/MODERN_INSTALLER.md`](docs/MODERN_INSTALLER.md)를 먼저 읽고 따른다.
- 설치본 개편을 진행하더라도 `src\Setup.cs`에 이미 구현된 **Per-User 무권한 설치(`asInvoker`), Mutex 동시 실행 방지, 실행 중인 앱 정상 종료(`Chalkak.Quit`), 트랜잭션 롤백·임시 파일 정리, 캡처 이미지·설정(`%AppData%\Chalkak\settings.txt`) 보존, 한·영 검색 등록명(`Chalkak (찰칵)`)**은 절대 약화시키지 않는다.
- 설치본 개편 시 본체(`src\Chalkak.cs`)와 설치기(`src\Setup.cs`, 별도 래퍼 도입 시 `installer\Cargo.toml` 포함)의 버전·PE 메타데이터를 항상 일치시키고, `tests\Verify-Release.ps1`·`.github\workflows\check.yml`·`CODE_SIGNING.md`를 함께 갱신한다.

## 2. 빌드 및 검증 명령

Windows PowerShell 5.1 기준(작업 전 실행 중인 `dist\찰칵.exe` 종료):

```powershell
.\build.ps1                    # dist\찰칵.exe, dist\찰칵 설치.exe 빌드
.\tests\Verify-Release.ps1     # 버전·내장 앱 해시·의존성·4개 언어·경로 규칙·OCR 자가 검증
.\build.ps1 -Debug             # dist\debug.exe, dist\debug-setup.exe 빌드
```

- 화면 변경 시 `dist\debug.exe --render <폴더>` 및 `dist\debug-setup.exe /render <출력.png> [언어]`로 4개 언어 레이아웃을 확인한다.

## 3. 다국어·배포·저장소 위생 규칙

- **4개 언어 동기화**: 모든 사용자 노출 문자열은 `src\Lang.cs`의 `Fill()` 표에 `en`, `ko`, `zh`, `ja` 순으로 빠짐없이 추가하고 포맷 자리표시자(`{0}` 등)를 일치시킨다. (모던커스텀 별도 UI를 둘 때도 4개 언어 전 키·명도 대비·오버플로를 자동 검증한다.)
- **공식 배포 및 코드 서명**:
  - 설치 파일 다운로드는 공식 사이트(`https://shrimpdev.win/en/programs/chalkak/`, `https://shrimpdev.win/ko/programs/chalkak/`)로만 안내한다.
  - GitHub Releases에 `.exe`·`.msi`·`.zip`·`.sha256` 바이너리를 첨부하지 않으며, 바이너리 배포용 워크플로(`release.yml`)를 추가하지 않는다.
  - Windows 코드 서명 정책은 [`CODE_SIGNING.md`](CODE_SIGNING.md)(SignPath Foundation)를 따른다.
- **공개 저장소 위생**: 토큰·비밀번호·개인 이메일·개인 로컬 절대 경로·`.vscode/`·`dist/`·내부 디자인 시안(`시안/`)을 커밋하지 않는다.
