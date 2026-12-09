# QSetNow

**새 PC 준비 — 필수 프로그램 설치 · 업데이트, 드라이버, Windows 최적화, 시작 프로그램.**
**Set up a fresh Windows PC — essential apps, drivers, Windows tweaks and startup apps.**

**[🌐 웹사이트 · Website](https://kgy9948.github.io/QSetNow/)** · [다운로드 · Download](../../releases/latest)

## 기능
- 필수 프로그램: 메신저(카카오톡 · Discord · Telegram · LINE …) · 게임 런처(Steam · Epic · Battle.net · EA · Ubisoft) · 브라우저 · 유틸리티 · 미디어 · 문서 · 개발 · 런타임 37종을 분류별로 골라 winget 으로 한 번에 설치, 이미 있는 프로그램은 업데이트
- winget 이 없는 PC 는 앱 설치 관리자를 받아 바로 설치
- 드라이버: 그래픽 카드 · 드라이버 날짜와 제조사 앱(NVIDIA app · AMD Software · Intel DSA), 문제 있는 장치, Windows Update 드라이버 검색 · 설치, 메인보드 지원 페이지 찾기
- Windows 최적화 23종: 게임 · 작업 · 사무 프리셋 (게임 모드 · HAGS · Game DVR · 마우스 가속 · 전원 관리 · 확장자 · 클래식 메뉴 · 긴 경로 · 웹 검색 · 광고 · 진단 데이터 …)
- 바꾸기 전 원래 값을 저장 → 항목별 · 전체 되돌리기
- 시작 프로그램: 로그온할 때 켜지는 앱(Run 레지스트리 · 시작 프로그램 폴더, 사용자 · 모든 사용자)을 켜고 끄기 — 작업 관리자 '시작 앱' 과 같은 설정이라 서로 맞고, 항목은 지우지 않음
- 심플 다크 / 심플 라이트(시스템 따름), 한국어 / English, 자체 자동 업데이트

## 앱 성격
| 항목 | QSetNow |
|---|---|
| 관리자 권한 | O (필수) |
| 자동 실행 | X |
| LauncherNow 실행 버튼 | O |
| LauncherNow 관리 · 업데이트 | X · O |
| 앱 자체 자동 업데이트 | O |
| 추가 테마 · 클로드 에디션 | X · X |
| CLI | O (시작 프로그램) |

## CLI
```
qsetnow startup list [--json]
qsetnow startup off Discord        # 켜기: on (모든 사용자 항목은 관리자 터미널에서)
```

## 빌드
.NET SDK 6 이상: `dotnet build -c Release` → `bin\Release\QSetNow.exe` (.NET Framework 4.8, 런타임 설치 불필요).
공용 코드 `src\Kit` 는 NowKit(NAMU.LABS 공용 UI · 업데이트)에서 옵니다.

## English
QSetNow gets a freshly installed Windows PC ready: pick essential programs by category and install or update them in one go with winget, check graphics drivers, problem devices and Windows Update drivers, apply gaming, work or office tweaks, and turn startup apps on or off (the same setting Task Manager uses). Every tweak saves the original value first, so it can be reverted. A small CLI lists and toggles startup apps. Windows 10/11.

MIT License · NAMU.LABS
