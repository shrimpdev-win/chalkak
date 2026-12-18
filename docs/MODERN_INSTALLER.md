# 찰칵 (Chalkak) 모던커스텀 (Modern Custom) 설치 프로그램 명세

> **v1.3.0 적용 상태** — 경로 A를 사용합니다. `installer/`의 Rust·WebView2 화면과 `src/Setup.cs`의 사용자별 설치 엔진을 `.\scripts\build-modern-installer.ps1`로 묶습니다. `dist\Chalkak_1.3.0_x64-setup.exe`가 최종 산출물입니다.
> 본 문서는 찰칵(Chalkak)의 Windows 설치 프로그램을 `shrimpdev` 계열 프로젝트가 공통 채택 중인 **모던커스텀(Modern Custom)** 기준으로 통일하기 위한 공식 명세서입니다.

---

## 1. 적용 원칙 (Mandatory Policy)

- **찰칵의 Windows 설치본은 모던커스텀(Modern Custom) 설치 프로그램으로 진행한다.**
- 기본 OS 대화상자 스타일(`FixedDialog` + 기본 WinForms 체크박스)이나 기본 레거시 NSIS 마법사 UI를 최종 설치 경험으로 사용하지 않는다.
- 모든 향후 설치 프로그램 UI·빌드·패키징 변경은 본 문서의 **UX·시각·보안·무인 CLI·검증 계약**을 만족해야 한다.
- 본 문서는 `shrimpdev` 계열 최신 프로젝트(`Molliplog`, `Token Usage`, `TailnetMount`, `TailnetDesk`, `Livingscape`)에서 검증된 공통 모던커스텀 설치 프로그램 패턴을 기준으로 하며, 찰칵 고유의 **무권한 Per-User 설치·트랜잭션 롤백·사용자 데이터 보존·SignPath 코드 서명** 원칙을 그대로 계승한다.

---

## 2. 형제 프로젝트 공통 표준 기준선 (Reference Baseline)

`shrimpdev` 계열 최근 프로젝트(`Molliplog`, `Token Usage`, `TailnetMount`, `TailnetDesk`, `Livingscape`)의 모던커스텀 설치본은 아래 공통 아키텍처와 사용자 경험을 표준으로 삼는다.

| 항목 | 형제 프로젝트 공통 표준 |
| --- | --- |
| **패키지 구조** | 독립 `installer/`(또는 워크스페이스 `crates/installer/`) 크레이트(`Cargo.toml`, `build.rs`, `setup.manifest`, `src/{main.rs, payload.rs, platform.rs, wizard.rs, wizard.html, wizard.css, wizard.js}`, 선택 `translations.json`) + `scripts/build-modern-installer.ps1`(또는 동등한 통합 빌드 스크립트) |
| **창 형태 및 크기** | 프레임 없는 컴팩트 카드 창(`decorations: false`, 비리사이즈) · 목표 논리 크기 세로 카드 `376–424 × 452–518` 또는 가로 카드 `480 × 336` logical px · Windows 11 DWM 둥근 모서리(`DWMWA_WINDOW_CORNER_PREFERENCE = DWMWCP_ROUND`) 및 그림자 |
| **DPI 및 모니터 배치** | `setup.manifest`에 `asInvoker` + `PerMonitorV2` 선언 · 커서 위치 모니터 작업 영역 중앙 배치 · 혼합 DPI / 저해상도 작업 영역 자동 보정(`fitSize` 또는 작업 영역 리플로우·줌) |
| **테마 및 브랜드** | Windows 시스템 라이트/다크 자동 동기화(`AppsUseLightTheme`, `DWMWA_USE_IMMERSIVE_DARK_MODE`) + 상단 브랜드 히어로 스테이지(상태별 반응형 SVG/일러스트, `prefers-reduced-motion` 존중) |
| **언어 지원** | 4개 언어(`EN / 한 / 日 / 中`) 기본 시스템 언어 감지 + 상단 헤더 원클릭 즉시 전환 필 |
| **설치 상태 분기** | 기존 등록 버전 조회로 **신규 설치 / 업데이트 / 재설치** 자동 구분 + **다운그레이드 차단 가드**(더 높은 버전 설치 시 안내 후 차단) |
| **한 화면 옵션** | 토글 필 카드(`role="switch"` / `aria-pressed`)로 **Windows 시작 시 자동 실행** 및 **바탕 화면 바로 가기** 선택(업그레이드 시 기존 상태 자동 보존, 시작 메뉴 바로 가기는 항상 생성) + 읽기 전용 설치 경로 + 인라인 `GPL-3.0-only` 라이선스 뷰어 |
| **진행 및 오류 복구** | 비동기 워커 스레드 기반 **3단계 진행률**(`verify` → `install` → `options`) + 설치 완료 후 옵션 적용만 실패했을 때 본체 재설치 없이 **옵션만 재시도(`retryOptions`)** |
| **보안 및 무결성** | 빌드 타임 페이로드 **SHA-256** 기록 + 런타임 추출 후 재검증·배타적 읽기 잠금(리파스 포인트 차단 임시 폴더) · `WEBVIEW2_*` 환경 변수 전량 제거 · `SetDefaultDllDirectories`/`SetDllDirectoryW("")` DLL 검색 강화 · 엄격한 CSP(`default-src 'none'`) · 타입 제한 IPC(`deny_unknown_fields`) |
| **폴백 및 무인 설치** | WebView2 런타임 미설치/초기화 실패 시 검증된 내장 네이티브 UI로 자동 폴백 · 무인 설치(`/S` 등 허용 목록 스위치만 허용, 임의 경로 주입 차단) |
| **자동화 QA** | 헤드리스 브라우저(Chrome/Edge CDP 또는 Playwright)로 `4개 언어 × 라이트/다크 × 전체 화면 상태`의 오버플로·클리핑·겹침·WCAG AA 명도 대비(`>= 4.5:1`) 자동 검증 |

---

## 3. 찰칵 모던커스텀 UX · 시각 디자인 명세

### 3.1 창 프레임 · 크기 · DPI
- **프레임 없는 컴팩트 카드**: 시스템 타이틀바를 제거(`FormBorderStyle.None` 또는 `decorations: false`)하고 상단 헤더·히어로 영역으로 창 드래그 이동을 제공한다.
- **권장 논리 크기**: 약 `384–420 × 460–510` logical px 범위 내 고정(단일 화면에 스크롤 없이 모든 컨트롤이 수용되어야 함).
- **DWM 스타일**: Windows 11에서 `DWMWA_WINDOW_CORNER_PREFERENCE`(`33`)에 `DWMWCP_ROUND`(`2`)를 적용하고, 다크 모드 시 `DWMWA_USE_IMMERSIVE_DARK_MODE`(`20`)를 동기화한다(본체 `src/Chalkak.cs`와 동일).
- **Per-Monitor V2 DPI**: 프로세스 매니페스트(`setup.manifest`)에 `dpiAwareness = PerMonitorV2`를 선언한다. 커서가 위치한 모니터의 작업 영역(`rcWork`) 중앙에 배치하며, 혼합 DPI 이동(`ScaleFactorChanged` / `WM_DPICHANGED`) 및 작은 화면 작업 영역에서도 잘림 없이 표시되도록 보정한다.

### 3.2 색상 토큰 및 브랜드 히어로 스테이지
찰칵 본체(`src/Chalkak.cs` `Palette`)의 **Warm Paper & Ink** 정체성을 설치 화면에도 일관되게 적용한다.

| 토큰 | 라이트 테마 (`AppsUseLightTheme != 0`) | 다크 테마 (`AppsUseLightTheme == 0`) |
| --- | --- | --- |
| 배경 (`Bg`) | `#F7F6F3` | `#1F1F1D` |
| 보조 표면 (`Surface`) | `#EDEBE6` | `#2A2A27` |
| 구분선 (`Line`) | `#DBD8D1` | `#3B3A36` |
| 주 텍스트·주 CTA (`Ink`) | `#1F1E1C` | `#ECEAE4` |
| 보조 텍스트 (`Muted`) | `#85827A` (명도 대비 >= 4.5:1 만족하도록 필요 시 보정) | `#939088` (명도 대비 >= 4.5:1 만족하도록 필요 시 보정) |
| 호버 (`Hover`) | `#E8E6E0` | `#33322F` |

- **브랜드 히어로 스테이지**: 찰칵 앱 아이콘의 둥근 모서리 뷰파인더(4개 코너 브래킷) · 셔터 모티브를 중심으로 상태별 시각 피드백(`ready` / `busy` / `done` / `error`)을 제공한다.
- **모션 접근성**: `prefers-reduced-motion: reduce`(또는 Windows 애니메이션 끄기) 설정 시 모든 반복 애니메이션·전환 효과를 정지한다.

### 3.3 화면 흐름 및 구성 요소
1. **상단 헤더 (`header`)**
   - 좌측: 4개 언어 즉시 전환 필(`EN` · `한` · `中` · `日`, `aria-pressed` 표시). 초기값은 기존 `%AppData%\Chalkak\settings.txt`의 `lang=` 설정을 우선 따르고, 없으면 Windows UI 언어를 따르며 미지원 언어는 `en`으로 폴백한다.
   - 중앙: 3단계 진행 점(Step dots: `1 준비` → `2 설치 중` → `3 완료`).
   - 우측: 닫기 버튼(`✕`). 설치 진행 중(`busy`)에는 비활성화하고 `Alt+F4`/`Esc` 종료를 차단한다.
2. **시작 화면 (`start`)**
   - 버전 배지: 신규 설치 시 `v1.2.0`, 업데이트 시 `v1.1.2 → 1.2.0` + 기존 캡처·설정 보존 안내 태그.
   - **다운그레이드 차단**: 이미 설치된 버전(`DisplayVersion`)이 설치 파일 버전보다 높으면 설치를 차단하고 안내 문구와 닫기 버튼만 표시한다(무인 모드에서는 종료 코드 `1638` 반환).
   - 옵션 토글 필 카드 2종(시작 메뉴 바로 가기는 항상 생성):
     - **Windows 시작 시 자동 실행** (업그레이드/재설치 시 기존 `HKCU\...\Run\Chalkak` 등록 상태 보존)
     - **바탕 화면 바로 가기 만들기** (업그레이드/재설치 시 기존 바탕 화면 `.lnk` 존재 여부 보존)
   - 주 CTA 버튼: 상태에 따라 **설치 / 업데이트 / 다시 설치** 문구 자동 분기.
   - 하단 메타 바: 읽기 전용 설치 경로(`%LocalAppData%\Programs\Chalkak`, `dir="ltr"`), **GPL-3.0** 라이선스 보기 버튼.
3. **인라인 라이선스 화면 (`license`)**
   - 루트 `LICENSE`(`GPL-3.0-only`) 전문을 오프라인으로 열람하고, **뒤로** 버튼 또는 `Esc`로 시작 화면에 복귀한다.
4. **진행 화면 (`progress`)**
   - UI 스레드를 차단하지 않는 백그라운드 스레드에서 실행하며 **3단계 진행률**을 표시한다:
     - `1 / 3`: 설치 파일 무결성 확인 (`verify`)
     - `2 / 3`: 실행 중인 찰칵 종료 대기 및 파일 설치 (`install`)
     - `3 / 3`: 시작 메뉴·바탕 화면 바로 가기 및 자동 실행 적용 (`options`)
5. **완료 화면 (`done`)**
   - 신규 설치 vs 업데이트 완료 메시지, 기존 캡처 사진과 설정 보존 안내, **찰칵 실행** 주 버튼 및 **닫기** 보조 버튼.
6. **오류 화면 (`error`)**
   - 원인별 명확한 한국어/다국어 안내(무결성 오류, 임시 폴더 오류, 실행 중 앱 종료 타임아웃, 경로 점유 충돌, 옵션 적용 실패, 실행 실패).
   - 본체 설치가 이미 끝난 뒤 3단계(바로 가기·자동 실행)만 실패한 경우, 본체를 다시 설치하지 않고 **옵션만 다시 적용(`retryOptions`)**을 제공한다.

### 3.4 접근성 기준
- 마우스 없이 키보드만으로 모든 조작 가능(`Tab` 이동, `Enter`/`Space` 토글·실행, `Esc` 라이선스 닫기/창 닫기).
- 모든 상호작용 컨트롤에 명확한 `:focus-visible` 포커스 링 제공.
- 진행 상태는 `role="status"` / `aria-live="polite"`, 오류는 `role="alert"`로 노출.
- 라이트/다크 모든 화면의 텍스트 명도 대비 **WCAG AA `>= 4.5:1`** 충족.

---

## 4. 보안 · 무결성 · 설치 엔진 · 무인 CLI 명세

### 4.1 기존 `src/Setup.cs` 안전 메커니즘 필수 계승
모던커스텀으로 개편하더라도 기존 `src/Setup.cs`의 아래 안전 보장은 **단 하나도 축소하지 않는다**:
- **권한**: `requestedExecutionLevel level="asInvoker"` — 관리자 권한 없이 현재 사용자(`%LocalAppData%\Programs\Chalkak`)에만 설치.
- **동시 실행 방지**: 사용자 SID 범위 전역 Mutex(`Global\Chalkak.Setup.<UserSID>`)로 설치·제거 중복 실행 차단.
- **안전한 업데이트 종료**: 같은 세션·동일 실행 경로의 `찰칵.exe`만 확인해 등록 창 메시지 `Chalkak.Quit`으로 정상 종료를 요청하고 저장 완료를 대기(강제 종료 금지).
- **원자적 파일 교체 및 롤백**: 스테이징 임시 파일 생성 → `File.Replace` 교체 → 실패 시 역순 `undo` 롤백 → 잠긴 임시 파일은 핸들 식별자(`Volume`+`FileIndex`+타임스탬프+크기) 검증 기반 `PendingCleanup` 재시도.
- **소유권 및 리파스 포인트 보호**: `Uninstall` 레지스트리 키, `Run` 키, `.lnk` 바로 가기 교체 전 소유권 검증 및 심볼릭 링크/리파스 포인트 차단. 여기에 형제 프로젝트(`TailnetMount`, `Livingscape`)에서 보강된 **8.3 단축 경로 확장(`GetLongPathNameW`)** 비교를 추가 적용한다.
- **검색 가능한 등록 메타데이터**:
  - `DisplayName = "Chalkak (찰칵)"` (한·영 검색 호환, `tests/Verify-Release.ps1` 필수 검증 항목)
  - `Publisher = "shrimpdev"`
  - `URLInfoAbout = "https://shrimpdev.win/en/programs/chalkak/"`
  - `UninstallString = "<UninstallerPath>" /uninstall`, `QuietUninstallString = "<UninstallerPath>" /uninstall /silent`
- **사용자 데이터 보존**: 제거(`uninstall.exe`) 시 캡처 폴더(`사진\찰칵` / `Pictures\Chalkak` / 사용자 지정 경로)와 `%AppData%\Chalkak\settings.txt`를 삭제하지 않는다.

### 4.2 무결성 및 WebView2 하드닝 (WebView2 래퍼 채택 시 필수)
- **페이로드 SHA-256 검증**: 빌드 시 내장 페이로드의 SHA-256 해시를 컴파일 상수로 고정하고, 실행 시 리파스 포인트 없는 무작위 임시 디렉터리(`BCryptGenRandom` / `OsRng`)에 배타적으로 추출한 뒤 읽기 공유 잠금 핸들로 해시를 재검증한 상태에서 실행한다.
- **환경·DLL 하드닝**: WebView2 생성 전 `WEBVIEW2_*` 환경 변수를 모두 제거하고, 프로세스 초기에 `SetDefaultDllDirectories(LOAD_LIBRARY_SEARCH_DEFAULT_DIRS)` 및 `SetDllDirectoryW("")`를 호출해 작업 디렉터리 DLL 하이재킹을 차단한다.
- **웹뷰 샌드박스**:
  - 엄격한 CSP(`default-src 'none'; script-src 'self'; style-src 'self'; img-src 'self'; connect-src 'none'; base-uri 'none'; form-action 'none'; frame-src 'none'; object-src 'none'` 또는 실행 시 무작위 `nonce` 기반 잠금 정책).
  - DevTools·브라우저 확장·줌 단축키·브라우저 가속키·기본 컨텍스트 메뉴·드래그 앤 드롭·새 창·외부 네비게이션 전면 차단.
  - 허용 목록(`deny_unknown_fields`, 메시지 바이트 상한) 기반 타입 제한 IPC만 수락하며, 설치 경로 문자열을 IPC 입력으로 받지 않는다.
- **네이티브 폴백**: WebView2 런타임이 없거나 초기화에 실패하면 검증된 내장 네이티브 설치 UI(`src/Setup.cs`)로 자동 폴백한다.

### 4.3 무인(Silent) CLI 계약
- **하위 호환 필수 유지**: 기존 찰칵 스위치 `/silent`, `/desktop`, `/autostart`, `/uninstall`은 그대로 동작해야 한다.
- **형제 표준 별칭 및 명시적 켜기/끄기 확장**: 무인 배포 도구와의 호환을 위해 `/S` 및 `--silent`를 `/silent` 별칭으로 지원한다. 또한 현재 `src/Setup.cs:1009-1010`의 `/silent`는 기존 등록을 유지(`opt || Has...`)만 하고 끄기(`false`)를 전달할 수 없으므로, 래퍼/엔진 연동 시 명시적 on/off(`=1`/`=0`) 또는 옵션 분리(`/no-shortcuts` 등) 스위치를 함께 정의한다.
- **허용 목록 검증**: 명시된 스위치 외 임의 경로 주입(`/D=...`) 등 미허용 인자는 거부한다(종료 코드 `87`).

### 4.4 메타데이터 · 파일명 · 배포 및 서명 정합성
- **버전 동기화**: `src/Chalkak.cs`, `src/Setup.cs` 및 별도 래퍼 도입 시 `installer/Cargo.toml`의 버전과 PE `ProductName`/`FileVersion`/`ProductVersion`/`CompanyName`을 항상 일치시킨다.
- **배포 파일명 정렬**: 공식 배포 사이트(`shrimpdev.win`)는 `Chalkak_<version>_x64-setup.exe` 규칙을 사용한다. 모던커스텀 전환 시 로컬/CI 산출물 및 `CODE_SIGNING.md`의 서명 대상 파일명을 이 규칙과 일관되게 정렬한다.
- **공개 배포·서명 원칙**: 공식 설치 파일은 `https://shrimpdev.win`을 통해서만 배포하고 GitHub Releases에 바이너리를 첨부하지 않는다. 코드 서명은 [`CODE_SIGNING.md`](../CODE_SIGNING.md)의 SignPath Foundation 정책을 따른다.

---

## 5. 전환 전 v1.2.0 `src/Setup.cs` 대비 갭 분석 (이전 기준)

### 5.1 이미 충족하는 항목 (유지·계승 대상)
- 관리자 권한 없는 현재 사용자 설치(`%LocalAppData%\Programs\Chalkak`, `src/Setup.cs:85-95`)
- `Global\Chalkak.Setup.<UserSID>` Mutex 동시 실행 방지 (`src/Setup.cs:755-767`)
- `Chalkak.Quit` 등록 창 메시지 기반 실행 중 앱 정상 종료 및 저장 완료 대기 (`src/Setup.cs:282-309`)
- `Changes` undo 스택 기반 트랜잭션 롤백, `File.Replace` 교체, `PendingCleanup` 재시도 (`src/Setup.cs:155-239, 465-589`)
- `HasOwnedRegistration` 및 `IsAppLink` 리파스 포인트 차단 (`src/Setup.cs:259-280, 327-349`)
- 기존 바탕 화면 바로 가기·자동 실행 상태 자동 감지 (`src/Setup.cs:136-153, 818-821`)
- 한·영 검색 등록명 `Chalkak (찰칵)`, `Publisher = "shrimpdev"`, `URLInfoAbout` (`src/Setup.cs:65, 648-659`)
- 제거 시 캡처 폴더 및 `%AppData%\Chalkak\settings.txt` 보존 (`src/Setup.cs:720-753`)
- 4개 언어(`en, ko, zh, ja`) 공유 테이블(`src/Lang.cs`) 및 디버그 스냅샷 훅 `/render`, `/render-done` (`src/Setup.cs:963-982`)

### 5.2 모던커스텀 전환을 위한 갭 목록

| # | 영역 | 현재 `src/Setup.cs` 구현 (근거) | 모던커스텀 표준 요구사항 |
| --- | --- | --- | --- |
| 1 | **창 프레임 · DWM** | 기본 WinForms `FixedDialog` 시스템 타이틀바 (`src/Setup.cs:792`), DWM 둥근 모서리 미적용 | 프레임 없는 컴팩트 카드 + 드래그 헤더 + `DWMWA_WINDOW_CORNER_PREFERENCE (DWMWCP_ROUND)` |
| 2 | **다크 테마 동기화** | `Paper`/`Ink`/`Muted` 라이트 색상 하드코딩 (`src/Setup.cs:772-774`) | 본체(`src/Chalkak.cs:95-133`)와 동일한 라이트/다크 자동 동기화 + `DWMWA_USE_IMMERSIVE_DARK_MODE` |
| 3 | **DPI · 작업 영역 보정** | 레거시 `SetProcessDPIAware()` (`src/Setup.cs:959`) + 고정 `ClientSize(380, 262)` (`src/Setup.cs:796`) | `PerMonitorV2` 매니페스트 + 커서 모니터 중앙 배치 + 혼합 DPI / 저해상도 작업 영역 보정 |
| 4 | **브랜드 히어로 · 컨트롤** | 텍스트 라벨 3개 + 기본 `CheckBox` 2개 + 단일 `Button` (`src/Setup.cs:777-833`) | 찰칵 뷰파인더·셔터 히어로 스테이지(4상태 반응, `prefers-reduced-motion` 존중) + 토글 필 스위치 카드 |
| 5 | **인앱 언어 전환기** | 시작 시 1회 `L.Use(Installer.ReadSetting("lang"))` 고정 (`src/Setup.cs:958`) | 상단 헤더 `EN / 한 / 中 / 日` 즉시 전환 필 |
| 6 | **업그레이드 표시 · 다운그레이드 차단** | 기존 `DisplayVersion` 미조회, 신규/업데이트/재설치 분기 및 구버전 덮어쓰기 차단 없음 (`src/Setup.cs:636-671`) | `UninstallKey` 버전 비교로 신규/업데이트/재설치 UI 분기 + 다운그레이드 차단(종료 코드 `1638`) |
| 7 | **비동기 3단계 진행 · 부분 재시도** | `OnGo()`에서 UI 스레드 동기 실행(`Cursor = WaitCursor`, `src/Setup.cs:932-938`), 진행바·부분 재시도 없음 | 백그라운드 스레드 3단계 진행률(`verify` → `install` → `options`) + 3단계 실패 시 `retryOptions` |
| 8 | **인라인 라이선스 뷰어** | 설치 화면에 라이선스 열람 UI 없음 | 인라인 `GPL-3.0-only` 전문 뷰어 + 뒤로 가기/`Esc` 복귀 |
| 9 | **무결성 · DLL 강화 · 8.3 경로** | 내장 `app.exe` 길이만 확인(`src/Setup.cs:640`, SHA-256 런타임 재검증 없음), `SetDefaultDllDirectories` 미호출, `IsAppLink`에 `GetLongPathNameW` 미적용 (`src/Setup.cs:335-336`) | 빌드 타임 SHA-256 상수 기반 런타임 무결성 재검증 + DLL 검색 강화 + 8.3 단축 경로 정규화 |
| 10 | **CLI 별칭 · 배포 파일명** | `/silent`만 지원(`/S` 미지원, `src/Setup.cs:989`), `build.ps1` 출력이 `dist\찰칵 설치.exe` (`build.ps1:101`) | `/silent` 하위 호환 + `/S`·`--silent` 허용 목록 별칭 + `Chalkak_<version>_x64-setup.exe` 배포 파일명 정렬 |
| 11 | **자동 시각·접근성 QA** | `tests/Verify-Release.ps1`에 설치 UI 레이아웃·대비·상태 검증 없음 | 4언어 × 라이트/다크 × 전 화면 상태(신규/업데이트/다운그레이드/진행/완료/오류/라이선스) 오버플로·클리핑·명도 대비(`>= 4.5:1`) 자동 검증 |

---

## 6. 찰칵 구현 경로 (Implementation Architecture Options)

본체와 네이티브 엔진은 **Windows 기본 `csc.exe`와 `.NET Framework 4.x`**로 빌드한다. v1.3.0에서는 아래 경로 A를 채택했다.

### 경로 A (권장 — 형제 프로젝트 표준 `installer/` WebView2 래퍼 + `src/Setup.cs` 엔진)
- **구조**: `Molliplog` / `Token Usage` / `TailnetMount` / `TailnetDesk` / `Livingscape`와 동일한 `installer/` Rust 크레이트(`tao` + `wry` WebView2, `setup.manifest`, `build.rs`, `src/{main.rs, payload.rs, platform.rs, translations.json, wizard.rs, wizard.html, wizard.css, wizard.js}`) + `scripts/build-modern-installer.ps1` + `installer/tests/wizard.cjs`.
- **동작 방식**: `build.ps1`로 빌드한 검증된 `Setup.cs` 산출물(내부 `app.exe` 포함)을 SHA-256 검증과 함께 래퍼에 내장한다. 모던 WebView2 UI가 옵션을 수집한 뒤 내장 엔진을 헤드리스 모드로 실행하고(기존 `Setup.cs:1009-1010`의 `||` 보존 전용 동작을 고려해 3단계 옵션 적용은 명시적 on/off 스위치 또는 래퍼 측 `options` 단계로 분리), WebView2 런타임이 없는 환경에서는 내장 `Setup.cs` UI로 자동 폴백한다. 제거는 기존 `uninstall.exe`가 그대로 담당한다.
- **장점**: 형제 프로젝트 5종과 100% 동일한 시각 품질·CSS/SVG·접근성·CDP 자동 QA 파이프라인·보안 패턴을 재사용할 수 있다.
- **함께 갱신할 항목**: `.github/workflows/check.yml`(Rust `fmt`/`clippy`/`test` + `wizard.cjs` QA), `tests/Verify-Release.ps1`, `CONTRIBUTING.md`, `CODE_SIGNING.md`, `.gitignore`(`installer/target/`).

### 경로 B (무의존 `csc.exe` 유지 — `src/Setup.cs` 네이티브 모던커스텀 전면 재구축)
- **구조**: Rust/WebView2 빌드 도구를 추가하지 않고 `src/Setup.cs`의 `SetupForm`과 `Installer`를 직접 개편한다.
- **동작 방식**: 커스텀 페인트 프레임리스 카드(`FormBorderStyle.None` + DWM `DWMWCP_ROUND` + `DWMWA_USE_IMMERSIVE_DARK_MODE`), `PerMonitorV2` 매니페스트, `Palette` 라이트/다크 자동 동기화, 벡터 GDI+ 뷰파인더 히어로 스테이지, 상단 4언어 전환 필, 커스텀 스위치 카드, 백그라운드 스레드 3단계 진행바, `retryOptions`, 인라인 `LICENSE` 뷰어, 다운그레이드 차단, SHA-256 무결성 검증을 순수 C#/.NET 4.x로 구현한다.
- **장점**: "Windows만 있으면 추가 설치 없이 `.\build.ps1`만으로 빌드"라는 찰칵의 무의존 철학과 기존 CI·`Verify-Release.ps1` 구조를 그대로 유지하고 설치 파일 용량도 초경량(수백 KiB)으로 유지한다.
- **함께 갱신할 항목**: `build.ps1`(매니페스트/리소스/`LICENSE`/해시 상수 주입 및 출력 파일명), `src/Lang.cs`(신규 설치 UI 키 4개 언어 추가), `tests/Verify-Release.ps1`(필수 키·`/render` 기반 전 상태·테마·언어 검증).

> **현재 엔진 계약** — 래퍼가 검증한 엔진은 `/silent /modern /inspect`로 언어·버전·옵션만 반환한다. 설치 시에는 두 옵션을 명시하고 파일 교체가 끝나면 `options`를 출력한다. 옵션 적용 실패(`1601`) 후 `/retryOptions`, 완료 후 `/launch`는 등록 정보·설치 버전·앱 해시를 대조한다. 이 내부 인자는 외부 설치 프로그램에서 받지 않는다. 무인 설치와 네이티브 폴백은 기존 단일 트랜잭션을 유지한다.

---

## 7. 릴리스 검증 게이트 (Acceptance Checklist)

모던커스텀 설치본 구현 완료 및 릴리스 전 아래 항목을 모두 통과해야 한다.

- [ ] **버전 · 메타데이터 일치**: 본체와 설치기(래퍼 포함)의 버전, `ProductName`, `CompanyName = shrimpdev`, `LegalCopyright`, `DisplayName = Chalkak (찰칵)` 일치
- [ ] **무결성 · 보안**: 내장 페이로드 SHA-256 검증 통과, `asInvoker` + `PerMonitorV2` 매니페스트 확인, 리파스 포인트/심볼릭 링크 차단 및 DLL 검색 강화 확인(WebView2 채택 시 `WEBVIEW2_*` 제거·CSP·IPC 차단 단위 테스트 포함)
- [ ] **시각 · 다국어 · 접근성 QA**: `4개 언어(EN/KO/ZH/JA) × 라이트/다크 × 전 화면 상태(신규/업데이트/재설치/다운그레이드/진행 1~3/완료/오류/라이선스)`에서 오버플로·클리핑·겹침 0건 및 WCAG AA 명도 대비(`>= 4.5:1`) 통과
- [ ] **혼합 DPI · 작은 화면**: 100% / 125% / 150% / 200% 배율 및 저해상도 작업 영역에서 잘림 없이 중앙 표시
- [ ] **업그레이드 · 다운그레이드 · 제거**: 실행 중 찰칵 정상 종료 후 교체, 기존 옵션(바로 가기·자동 실행)·캡처 이미지·`settings.txt` 보존, 상위 버전 설치 시 다운그레이드 차단, 제거 후 사용자 데이터 보존
- [ ] **무인 배포 · 폴백**: `/silent`(`/desktop`, `/autostart`) 및 `/S` 무인 설치·`uninstall.exe /uninstall /silent` 동작, 미허용 인자 거부, WebView2 미지원 시 네이티브 폴백(경로 A)
- [ ] **배포 · 서명 위생**: 공식 배포 파일명 정렬, SignPath Foundation 정책(`CODE_SIGNING.md`) 준수, `shrimpdev.win` 다운로드 링크 유지 및 GitHub Releases 바이너리 0건
