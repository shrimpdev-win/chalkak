<p align="center"><img src="docs/icon.png" width="88" alt="찰칵"></p>
<h1 align="center">찰칵 (Chalkak)</h1>
<p align="center">Windows에서 영역을 끌거나 창을 눌러 캡처하세요. 단축키로 모니터 전체를 찍고, 화면이나 최근 캡처에서 글자를 복사할 수 있습니다.</p>

<p align="center">
  <a href="https://shrimpdev.win/ko/programs/chalkak/"><img alt="shrimpdev.win에서 다운로드" src="https://img.shields.io/badge/Download-shrimpdev.win-0f6cbd"></a>
  <a href="https://github.com/shrimpdev-win/chalkak/actions/workflows/check.yml"><img alt="Checks" src="https://github.com/shrimpdev-win/chalkak/actions/workflows/check.yml/badge.svg"></a>
  <a href="LICENSE"><img alt="GPL-3.0-only" src="https://img.shields.io/badge/License-GPL--3.0-blue"></a>
  <a href="https://shrimpdev.win/ko/programs/chalkak/"><img alt="Version v1.3.0" src="https://img.shields.io/badge/Version-v1.3.0-326d54"></a>
  <img alt="C# · WinForms · .NET Framework 4" src="https://img.shields.io/badge/Stack-C%23%20%C2%B7%20WinForms%20%C2%B7%20.NET%20Framework%204-43556c">
  <img alt="Windows 10 · 11" src="https://img.shields.io/badge/Platform-Windows%2010%20%C2%B7%2011-0078d4">
  <img alt="EN · KO · ZH · JA" src="https://img.shields.io/badge/Languages-EN%20%C2%B7%20KO%20%C2%B7%20ZH%20%C2%B7%20JA-654e88">
</p>

<p align="center">
  <strong><a href="https://shrimpdev.win/ko/programs/chalkak/">공식 사이트 및 Windows 다운로드 (shrimpdev.win)</a></strong> · <a href="https://shrimpdev.win/en/programs/chalkak/">English download page</a>
</p>

[English](README.md) | **한국어**

<p align="center">
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/screenshots/hero-dark-ko.png">
  <source media="(prefers-color-scheme: light)" srcset="docs/screenshots/hero-light-ko.png">
  <img src="docs/screenshots/hero-light-ko.png" alt="방금 찍은 그림 미리보기 위에 '복사하고 저장했어요'가 표시된 찰칵 창과 캡처·모니터 전체·폴더 버튼" width="420">
</picture>
</p>

## 다운로드 및 설치

설치 파일은 공식 사이트에서 받습니다: **[shrimpdev.win/ko/programs/chalkak](https://shrimpdev.win/ko/programs/chalkak/)**

- 관리자 권한 없이 현재 계정의 `%LocalAppData%\Programs\Chalkak`에 설치됩니다.
- 시작 메뉴와 **설정 → 앱 → 설치된 앱**에서 `찰칵` 또는 `Chalkak`으로 검색하세요.
- 업데이트할 때는 새 설치 파일을 실행하면 됩니다. 설치기가 실행 중인 앱에 종료를 요청하고, 캡처 저장이 끝나 앱이 종료되면 파일을 교체합니다.
- 제거하려면 **설치된 앱**에서 **Chalkak (찰칵)**을 선택합니다. 찍어 둔 그림과 사용자 설정은 보존됩니다.
- 무인 설치는 `Chalkak_1.3.0_x64-setup.exe /silent`로 실행합니다. `/S`와 `--silent`도 지원합니다. `/desktop /autostart`로 바탕 화면 바로 가기와 자동 실행을 켜고 `/desktop=0 /autostart=0`으로 끕니다. 생략한 옵션은 기존 값을 유지합니다. 무인 제거는 `uninstall.exe /uninstall /silent`입니다.
- 설치 화면은 오프라인으로 동작하며 WebView2를 사용할 수 없으면 내장 설치 창이 열립니다. 마지막 단계만 실패하면 바로 가기와 자동 실행만 다시 적용할 수 있습니다. 알 수 없는 인자는 종료 코드 87, 상위 버전 덮어쓰기는 1638로 차단합니다.

## 쓰는 법

| 하고 싶은 것 | 방법 |
|---|---|
| 영역이나 창 하나 | **캡처** 버튼 또는 `Ctrl + Shift + A` → 끌면 그 영역, 창을 누르면 그 창 |
| 모니터 한 대 전체 | 모니터 모양 버튼 또는 `Ctrl + Shift + D` → 마우스가 있는 모니터가 바로 찍힘 |
| 그림을 저장하지 않고 화면 글자 복사 | 영역 선택 중 `T`를 누르거나 메뉴의 **화면 글자 복사**를 선택한 뒤 영역을 끌거나 창을 누름 |
| 방금 찍은 그림에서 글자 추출 | 일반 창이나 미니 막대의 `[T]` 버튼, 지정한 **마지막 그림 글자 단축키**, 또는 미리보기 우클릭 메뉴의 **이 그림의 글자 복사** |
| 원본 그림을 다시 복사 | 찰칵 창에서 `Ctrl+C`를 누르거나 미리보기 우클릭 메뉴에서 **그림 다시 복사** 선택 |

첫 캡처 전에도 화면에서 바로 글자를 읽을 수 있습니다. 마지막 그림의 글자 추출은 캡처를 한 번 저장한 뒤 사용하세요.

창에 마우스를 올렸거나 영역을 끄는 중에 `Space`를 누르면 선택이 고정됩니다. 다시 `Space`를 누르면 고정이 풀립니다. 화살표는 이동, `Shift`+화살표는 크기 조정입니다. 한 번에 1픽셀씩 바뀌며 `Ctrl`을 함께 누르면 10픽셀씩 바뀝니다. `Enter`로 확정합니다. `Esc`나 마우스 오른쪽 버튼으로 취소합니다.

그림 캡처는 기본적으로 클립보드에 복사되고 PNG로 저장됩니다. 기본 저장 폴더는 한국어에서 `사진\찰칵`, 다른 언어에서 `사진\Chalkak`입니다. 이미 만들어 둔 폴더가 있으면 언어를 바꿔도 계속 사용합니다. 두 이름이 모두 일반 파일로 사용 중이면 `사진\Chalkak (2)`부터 사용 가능한 폴더를 찾습니다. 메뉴의 **최근 캡처**에서 이번 실행 중 저장한 최근 파일 5개를 열거나 그림 또는 글자를 복사할 수 있습니다.

| 끌어서 찍을 곳 고르기 | 크기에 맞춰 바뀌는 모양 |
| :--- | :--- |
| <img src="docs/screenshots/area.png" width="420" alt="예시 카페 지도 페이지 위로 영역을 끌며 크기가 표시된 모습"> | <img src="docs/screenshots/sizes.png" width="420" alt="큰 미리보기부터 세로·가로 미니 막대까지 여러 크기의 찰칵 창"> |

| 화면 옆 서랍에 숨기기 | 바꾸면 바로 적용되는 설정 |
| :--- | :--- |
| <img src="docs/screenshots/drawer.png" width="420" alt="화면 가장자리에서 나온 모습과 얇은 띠만 남은 숨은 모습"> | <img src="docs/screenshots/settings.png" width="420" alt="단축키, 저장 위치, 파일 형식, 숨기는 방식, 언어 등이 있는 설정 창"> |

## 창

- 아무 곳이나 잡고 끌면 움직이고, 가장자리를 끌면 크기가 자유롭게 바뀝니다
- 작게 줄이면 알아서 버튼만 남는 미니 모드가 됩니다 (오른쪽 위 버튼으로도 전환)
- 미리보기를 누르면 파일이 열리고, 끌어서 메신저나 메일에 바로 놓을 수 있습니다
- 찍는 순간에는 찰칵 창이 잠깐 숨어서 캡처에 찍히지 않습니다
- 찰칵은 작업 표시줄이 아니라 트레이에 있습니다. 창의 ✕는 끝내지 않고 트레이로 숨기고, 트레이 아이콘을 누르면 다시 나옵니다. 끝내려면 오른쪽 버튼 메뉴의 **끝내기**
- 창이 숨어 있을 때 저장이나 복사에 실패하면 트레이 알림으로 알려 줍니다

## 설정

큰 창 오른쪽 위의 설정 버튼을 누르거나, 트레이 아이콘이나 창을 마우스 오른쪽 버튼으로 누르고 **설정…**을 고르면 설정 창이 열립니다. 바꾸는 즉시 적용되고 저장됩니다. `Ctrl+Tab`으로 다음 탭, `Ctrl+Shift+Tab`으로 이전 탭으로 이동합니다. 탭 안에서는 `Tab`이나 화살표로 항목을 이동하고, `Enter`·`Space`로 실행하고, 좌우 화살표로 값을 바꿉니다. `Esc`를 누르면 설정이 닫힙니다.

1. **캡처 · 창**이 먼저 열립니다. 영역·모니터 전체 캡처 단축키, 그림 저장 위치, 파일 형식(PNG/JPG), 찍은 직후 복사를 설정합니다. `PrtSc` 같은 키 하나도 단축키로 쓸 수 있습니다. 미니 모드 모양, 서랍·트레이로 숨기는 방식, 항상 위에 두기, 자동 시작, 표시 언어도 여기서 바꿉니다.
2. **표시 버튼**에서 일반 창과 미니 모드를 각각 고르면 막대 미리보기에 변경 사항이 바로 나타납니다. 영역 캡처는 항상 표시됩니다. 일반 창은 글자 추출·모니터 전체·저장 폴더가 기본으로 켜져 있고, **그림 다시 복사**를 추가할 수 있습니다. 미니 모드는 글자 추출·모니터 전체가 기본으로 켜져 있고 저장 폴더는 꺼져 있습니다.
3. **글자 (OCR)**에서 마지막 그림과 화면 글자 복사 단축키를 각각 설정하고 인식 언어를 고릅니다. 두 OCR 단축키는 처음에는 미지정입니다. 단축키 입력 중 `Delete` 또는 `Backspace`를 누르면 캡처 단축키를 포함해 어느 항목이든 해제할 수 있습니다. 글자 인식은 Windows 기본 OCR로 오프라인에서 실행됩니다. 설치된 OCR 언어가 없으면 언어 선택 시 Windows 언어 설정이 열립니다. 하나 이상 설치되어 있으면 메뉴 맨 아래의 **Windows 언어 설정 열기…**에서 언어를 추가할 수 있습니다.

추출한 글자는 기본적으로 클립보드에 복사됩니다. 파일도 남기려면 **글자 (OCR)**에서 **추출한 글자 .txt 파일로 저장**을 켜세요. 캡처 폴더(기본), 그 아래의 **텍스트** 폴더, 직접 지정한 폴더 중 하나를 고를 수 있습니다. 기본인 **건당 1파일**은 `yyyy-MM-dd HH.mm.ss.txt`에 저장하고, **날짜 이어쓰기**는 `yyyy-MM-dd.txt`에 시각과 글자를 덧붙입니다.

미니 모드는 기본 세로 막대에서 가로 모양으로 바꿀 수 있습니다. 숨기는 방식은 기본적으로 꺼져 있습니다. **서랍**을 고르면 창이 화면 가장자리에 항상 위로 고정되고 마우스를 대면 열립니다. **트레이**를 고르면 트레이 아이콘으로 열고, 다른 곳을 누르면 숨겨집니다. 미니 모드 모양과 숨기는 방식은 우클릭 메뉴에서도 바꿀 수 있습니다.

다른 프로그램이 캡처 단축키를 사용 중이면 시작할 때 알려 줍니다. Windows OCR을 사용할 수 없는 환경에서도 그림을 캡처할 수 있습니다. 표시 언어는 기본적으로 시스템 언어를 따르며, 지원하지 않는 언어에서는 영어로 표시됩니다.

우클릭 메뉴의 **단축키 일시 중지**로 모든 전역 단축키를 잠시 끌 수 있습니다. 서랍은 같은 메뉴에서 반대쪽 가장자리로 옮길 수 있습니다. 전체 화면 앱 위에서는 손잡이를 클릭하면 열립니다.

**캡처 · 창**에서 다음 옵션을 켤 수 있습니다. 세 옵션 모두 기본값은 꺼짐입니다.

- **원격 뷰어에 단축키 양보**를 켜면 TailnetDesk 라이브 뷰어, 원격 데스크톱, Parsec, RustDesk가 활성화된 동안 단축키를 양보합니다.
- **원격 복사용 그림 크기 줄이기**는 클립보드 사본을 한 변 8,192px, 총 16,777,216픽셀, PNG 7.8 MiB 이내로 줄입니다. 저장한 파일은 선택한 형식과 원래 크기를 유지합니다.
- **서랍을 클릭으로만 열기**를 켜면 마우스를 올려도 서랍이 열리지 않습니다.

## 명령줄

찰칵이 실행 중이면 기존 창에 명령을 전달합니다. `--capture`는 영역 또는 창 선택, `--capture-monitor`는 현재 모니터 캡처, `--ocr-screen`은 화면 글자 복사, `--toggle-hotkeys`는 단축키 일시 중지와 재개입니다.

`찰칵.exe --ocr-file "C:\Pictures\sample.png"`로 파일의 글자를 읽을 수 있습니다. 로컬 절대 경로의 일반 PNG, JPG, JPEG, BMP 파일을 지정하세요. 파일 크기는 32 MiB, 디코딩한 그림은 3,600만 픽셀까지 허용합니다. 네트워크 경로와 리파스 포인트는 받지 않습니다.

## 소스에서 빌드

본체와 네이티브 설치 엔진은 Windows 10·11에 포함된 .NET Framework 4.x의 C# 컴파일러로 빌드합니다. 모던커스텀 설치본까지 만들려면 x64 Rust MSVC 도구 체인과 Windows SDK도 필요합니다.

```powershell
.\build.ps1                    # dist\찰칵.exe, dist\찰칵 설치.exe (native engine)
.\tests\Verify-Release.ps1     # release checks
.\scripts\build-modern-installer.ps1  # dist\Chalkak_1.3.0_x64-setup.exe
```

소스는 본체가 `src\Chalkak.cs`, 글자 인식이 `src\Ocr.cs`, 설치 프로그램이 `src\Setup.cs`, 언어 표가 `src\Lang.cs`입니다. 문구를 더할 때는 `src\Lang.cs`의 `Fill()` 표에 `Add("키", "English", "한국어", "简体中文", "日本語");` 한 줄을 넣으면 됩니다. `.\build.ps1 -Debug`로 디버그 빌드(`dist\debug.exe`, `dist\debug-setup.exe`)를 만들고, `dist\debug.exe --render <폴더>`로 창을 띄우지 않고 각 화면을 PNG로 저장해 확인할 수 있습니다. `dist\찰칵.exe`를 실행 중이면 먼저 끝내야 빌드됩니다.

설정은 `%AppData%\Chalkak\settings.txt`에 저장되며 인터넷 연결을 사용하지 않습니다. 기여 방법은 [CONTRIBUTING.md](CONTRIBUTING.md), 보안 문제 신고는 [SECURITY.md](SECURITY.md), Windows 코드 서명 정책은 [CODE_SIGNING.md](CODE_SIGNING.md)를 참고하세요.

## 라이선스

Copyright © 2026 shrimpdev. [GNU General Public License v3.0 only](LICENSE) (`GPL-3.0-only`)로 배포됩니다.
