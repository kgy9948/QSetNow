# QuickSup

(옛 이름: QSetNow · Formerly QSetNow)

**새 PC 준비 — 필수 프로그램 설치 · 업데이트, 드라이버, Windows 최적화, 시작 프로그램.**
**Set up a fresh Windows PC — essential apps, drivers, Windows tweaks and startup apps.**

**[🌐 웹사이트 · Website](https://kgy9948.github.io/QuickSup/)** · [다운로드 · Download](../../releases/latest)

## 기능
- 필수 프로그램 122종: 메신저 · 게임 런처 · 브라우저 · 유틸리티 · 시스템 도구 · 보안 · 미디어 · 그래픽 · 디자인(ArtCraft · Krita · GIMP · Inkscape …) · 3D(Blender · FreeCAD …) · 문서(LibreOffice · ONLYOFFICE …) · 개발 · 런타임을 분류별로 골라 winget 으로 한 번에 설치, 이미 있는 프로그램은 업데이트. 오픈 소스 프로그램은 [오픈 소스] 로 표시
- winget 이 없는 PC 는 앱 설치 관리자를 받아 바로 설치
- 드라이버: 그래픽 카드 · 드라이버 날짜와 제조사 앱(NVIDIA app · AMD Software · Intel DSA), 문제 있는 장치, Windows Update 드라이버 검색 · 설치, 메인보드 지원 페이지 찾기
- Windows 최적화 23종: 게임 · 작업 · 사무 프리셋 (게임 모드 · HAGS · Game DVR · 마우스 가속 · 전원 관리 · 확장자 · 클래식 메뉴 · 긴 경로 · 웹 검색 · 광고 · 진단 데이터 …)
- 바꾸기 전 원래 값을 저장 → 항목별 · 전체 되돌리기
- 시작 프로그램: 로그온할 때 켜지는 앱(Run 레지스트리 · 시작 프로그램 폴더, 사용자 · 모든 사용자)을 켜고 끄기 — 작업 관리자 '시작 앱' 과 같은 설정이라 서로 맞고, 항목은 지우지 않음
- **고급 시스템** (관리자): Windows Update 일시 중지 · 알림만 · 끄기 · 완전히 끄기(서비스) · 기능/품질 업데이트 미루기 · 지금 버전에 고정 · 드라이버 제외 · 자동 다시 시작 끄기, Microsoft Edge 제거 · 다시 설치 막기 · 백그라운드 끄기, UAC · SmartScreen · Defender 실시간 보호 · 메모리 무결성(VBS) · 방화벽 · SMBv1 · 원격 데스크톱 · 자동 실행, Copilot · Recall · 위젯 · OneDrive · 최대 절전 · 예약된 저장 공간, 진단 데이터 · 활동 기록 · 위치 · 오류 보고
- 서비스: 모든 Windows 서비스의 시작 유형(자동 · 수동 · 사용 안 함) · 시작 · 중지, 끄면 좋은 서비스 표시, 원래대로
- Windows 블로트웨어 삭제: Edge(빨간 경고 + 확인 체크) · Copilot(앱 삭제 + 정책 · 작업 표시줄 단추 끄기) · OneDrive · Xbox · Clipchamp · 뉴스 · 날씨 · 팁 · Cortana · Teams · Solitaire 등 기본 앱을 모든 사용자 + 새 사용자에게서 제거. 추천 · 주의(노란색) · 위험(빨간색) 구분, 지운 앱은 되돌리기(Edge · OneDrive 는 winget, Store 앱은 Store 페이지). CLI: `quicksup debloat list` · `debloat remove <패키지> --dry-run`
- 보안 정책: 로컬 보안 정책(암호 길이 · 사용 기간 · 복잡성, 계정 잠금, Guest · Administrator 계정), UAC 단계, 로그온 화면 옵션 · 알림 문구 — 바꾸기 전 값을 저장해 되돌리기, 위험한 항목은 경고 + 복원 지점
- winget 에서 더 찾기: 목록에 없는 프로그램도 winget 저장소에서 찾아 '직접 추가' 후 설치, 목록 찾기 칸
- 설치 프로필: 체크한 항목 · 이 PC 그대로를 파일로 내보내고 다른 PC 에서 가져오기 (`quicksup profile export`)
- Windows 업데이트: 보안 · 품질 업데이트 찾기 · 설치, 다시 시작 대기 알림 (`quicksup updates`)
- 실험실 (기본 꺼짐): 🧪 동시 설치 · 🧪 모두 업데이트 · 🧪 새 바탕 화면 바로 가기 정리 · 🧪 DNS 속도 측정 · 바꾸기 · 🧪 설치가 끝나면 PC 끄기, [시스템] 🧪 숨겨진 전원 옵션 보이기 · 🧪 CPU 코어 파킹 끄기 · 🧪 Nagle 끄기 — 시스템 항목은 켤 때 경고, 원래 값 백업, 끄거나 '모두 되돌리기' · 제거할 때 정확히 복원 (`quicksup labs revert`)
- 마무리 (선택, 기본 꺼짐): 모든 작업이 끝나면 NowDock 설치 · QuickSup 스스로 삭제 (`quicksup finish --launcher --remove`)
- 처음 설정 마법사: 처음 켤 때 모양 → 업데이트 · 마무리 → 이 PC 의 용도(최적화 · 프로그램 미리 체크) → 실험실 → 요약, 모든 단계 건너뛰기, 설정 › '처음 설정 다시' 로 다시 열기
- 심플 다크 / 심플 라이트(시스템 따름), 한국어 / English, 자체 자동 업데이트
- 설정 › 정보: 버그 리포트(개인정보를 가린 로그 ZIP + 요약이 채워진 메일) · 이메일 · X · 후원

## 앱 성격
| 항목 | QuickSup |
|---|---|
| 관리자 권한 | O (필수) |
| 자동 실행 | X |
| NowDock 실행 버튼 | O |
| NowDock 관리 · 업데이트 | X · O |
| 앱 자체 자동 업데이트 | O |
| 추가 테마 · 클로드 에디션 | O · O |
| CLI | O (시작 프로그램 · 블로트웨어 · 검색 · 업데이트 · 프로필) |

## CLI
```
quicksup startup list [--json]
quicksup startup off Discord        # 켜기: on (모든 사용자 항목은 관리자 터미널에서)
quicksup search obsidian            # winget 저장소에서 찾기
quicksup updates [--json]           # 설치 안 된 Windows 업데이트
quicksup profile export my.quicksup.json   # 이 PC 를 프로필로 · show 로 내용 보기
quicksup labs [list] | labs revert       # 실험 기능 상태 · 모두 끄고 원래 값으로
```

## 빌드
.NET SDK 6 이상: `dotnet build -c Release` → `bin\Release\QuickSup.exe` (.NET Framework 4.8, 런타임 설치 불필요).
공용 코드 `src\Kit` 는 NowKit(NAMU.LABS 공용 UI · 업데이트)에서 옵니다.

## English
QuickSup gets a freshly installed Windows PC ready: pick essential programs by category and install or update them in one go with winget, check graphics drivers, problem devices and Windows Update drivers, apply gaming, work or office tweaks, and turn startup apps on or off (the same setting Task Manager uses). Every tweak saves the original value first, so it can be reverted. A small CLI lists and toggles startup apps. Windows 10/11.

Themes: Auto, Simple light/dark, Light Plus / Dark Plus with palettes you can make and share, and Claude Edition light/dark with its own layout.

MIT License · NAMU.LABS
