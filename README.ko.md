<p align="center"><img src="docs/icon.png" width="88" alt="찰칵"></p>
<h1 align="center">찰칵 (Chalkak)</h1>
<p align="center">가장 단순한 Windows 화면 캡처 — 끌면 그 영역, 창을 누르면 그 창, 단축키 하나로 모니터 전체. 찍으면 바로 복사되고 파일로 저장됩니다.</p>

<p align="center">
  <a href="https://shrimpdev.win/ko/programs/chalkak/"><img alt="shrimpdev.win에서 다운로드" src="https://img.shields.io/badge/Download-shrimpdev.win-0f6cbd"></a>
  <a href="https://github.com/shrimpdev-win/chalkak/actions/workflows/check.yml"><img alt="Checks" src="https://github.com/shrimpdev-win/chalkak/actions/workflows/check.yml/badge.svg"></a>
  <a href="LICENSE"><img alt="GPL-3.0-only" src="https://img.shields.io/badge/License-GPL--3.0-blue"></a>
  <a href="https://shrimpdev.win/ko/programs/chalkak/"><img alt="Version v1.1.2" src="https://img.shields.io/badge/Version-v1.1.2-326d54"></a>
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
- 무인 설치는 `"찰칵 설치.exe" /silent`(바탕 화면 바로 가기·자동 실행은 `/desktop /autostart` 추가), 무인 제거는 `uninstall.exe /uninstall /silent`입니다.

## 쓰는 법

| 하고 싶은 것 | 방법 |
|---|---|
| 영역이나 창 하나 | **캡처** 버튼 또는 `Ctrl + Shift + A` → 끌면 그 영역, 창을 누르면 그 창 |
| 모니터 한 대 전체 | 모니터 모양 버튼 또는 `Ctrl + Shift + D` → 마우스가 있는 모니터가 바로 찍힘 |

찍으면 클립보드에 복사되고 PNG로 저장됩니다. 기본 저장 폴더는 한국어에서 `사진\찰칵`, 다른 언어에서 `사진\Chalkak`입니다. 이미 만들어 둔 폴더가 있으면 언어를 바꿔도 계속 사용합니다. 두 이름이 모두 일반 파일로 사용 중이면 `사진\Chalkak (2)`부터 사용 가능한 폴더를 찾습니다. 영역 선택은 `Esc` 또는 마우스 오른쪽 버튼으로 취소합니다.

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

큰 창 오른쪽 위의 설정 버튼을 누르거나, 트레이 아이콘이나 창을 마우스 오른쪽 버튼으로 누르고 **설정…**을 고르면 설정 창이 열립니다. 확인 버튼 없이 바꾸는 즉시 적용되고 저장됩니다. 키보드로도 쓸 수 있습니다(`Tab`이나 화살표로 이동, `Enter`·`Space`로 실행, 좌우 화살표로 값 바꾸기, `Esc`로 닫기).

- **단축키**: 영역 캡처와 모니터 전체, 각각 칸을 누른 뒤 새 키를 누르면 바뀝니다 (`PrtSc` 한 키도 가능, `Esc`로 취소). 다른 프로그램이 이미 쓰는 단축키면 시작할 때 알려 줍니다
- **저장 위치**, **파일 형식**(PNG / JPG), **찍으면 바로 복사**
- **미니 모드 모양**: 세로 막대(기본) / 가로 알약
- **숨기는 방식**
  - 안 숨김(기본)
  - 서랍: 화면 왼쪽이나 오른쪽 가장자리에 붙어 얇은 띠만 남기고, 마우스를 대면 나옵니다. 서랍 방식에서는 "항상 위에 두기"와 상관없이 항상 맨 위에 있습니다
  - 트레이: 트레이 아이콘을 누르면 열리고, 다른 곳을 누르면 다시 들어갑니다. 시작할 때도 창 없이 트레이 아이콘만 뜹니다
- **항상 위에 두기**, **윈도우 시작할 때 실행**
- **언어**: 시스템 언어(기본) / English / 한국어 / 简体中文 / 日本語. 바꾸는 즉시 모든 화면에 적용되며, 지원하지 않는 시스템 언어면 English로 표시됩니다

미니 모드 모양과 숨기는 방식은 오른쪽 버튼 메뉴에서도 바로 바꿀 수 있습니다.

## 소스에서 빌드

Windows 10·11에 기본으로 들어 있는 .NET Framework 4.x의 C# 컴파일러를 쓰므로 따로 설치할 것이 없습니다.

```powershell
.\build.ps1                    # dist\찰칵.exe, dist\찰칵 설치.exe
.\tests\Verify-Release.ps1     # 릴리스 검증
```

소스는 본체가 `src\Chalkak.cs`, 설치 프로그램이 `src\Setup.cs`, 언어 표가 `src\Lang.cs`입니다. 문구를 더할 때는 `src\Lang.cs`의 `Fill()` 표에 `Add("키", "English", "한국어", "简体中文", "日本語");` 한 줄을 넣으면 됩니다. `.\build.ps1 -Debug`로 디버그 빌드(`dist\debug.exe`, `dist\debug-setup.exe`)를 만들고, `dist\debug.exe --render <폴더>`로 창을 띄우지 않고 각 화면을 PNG로 저장해 확인할 수 있습니다. `dist\찰칵.exe`를 실행 중이면 먼저 끝내야 빌드됩니다.

설정은 `%AppData%\Chalkak\settings.txt`에 저장되며 인터넷 연결을 사용하지 않습니다. 기여 방법은 [CONTRIBUTING.md](CONTRIBUTING.md), 보안 문제 신고는 [SECURITY.md](SECURITY.md), Windows 코드 서명 정책은 [CODE_SIGNING.md](CODE_SIGNING.md)를 참고하세요.

## 라이선스

Copyright © 2026 shrimpdev. [GNU General Public License v3.0 only](LICENSE) (`GPL-3.0-only`)로 배포됩니다.
