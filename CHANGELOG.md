# Changelog

## 1.2.3 — 2026-12-18
- 고침: 다른 프로세스(명령 줄 · 관리자로 다시 실행 등)가 바꾼 설정을 켜져 있는 앱이 몰랐고, 나중에 저장하면서 그 값을 덮어쓰던 문제 (설정 파일이 바뀌면 다시 읽고, 저장 직전에도 다시 읽음)

## 1.2.2 — 2026-12-16
- 고침: 창을 열거나 페이지를 바꿀 때 잠깐 검은 화면 · 반쯤 그린 회색 칸으로 깨져 보이던 문제 (다 그린 뒤 한 번에 보이도록)

## 1.2.1 — 2026-12-15
- 블로트웨어 삭제: 일부 PC 에서 DISM(새 사용자용 앱 목록) 접근이 막혀 있으면 앱을 지우고도 '실패' 로 나오던 문제 고침 — 지금 있는 사용자에게서 지워졌으면 성공으로 보고, 새 사용자용 단계만 경고로 알림 (되돌리기 목록에도 기록)

## 1.2.0 — 2026-12-15
- 필수 프로그램 37종 → 122종: 오픈 소스 위주로 크게 늘림 — ArtCraft(+ PhotoCraft · VectorCraft · FilmCraft · PdfCraft · ArtCraft Launcher) · Krita · GIMP · Inkscape · Blender · FreeCAD · darktable · Kdenlive · Shotcut · Audacity · HandBrake · ONLYOFFICE · SumatraPDF · KeePassXC · Bitwarden · VeraCrypt · Signal · Thunderbird · LibreWolf · VSCodium · GitHub Desktop · CrystalDiskInfo · Rufus · Ventoy 등. 새 분류: 시스템 도구 · 보안 · 그래픽 · 디자인 · 3D · 제작. 오픈 소스는 [오픈 소스] 표시
- **Windows 블로트웨어 삭제** 메뉴 새로 만듦 (고급 시스템 › 앱 제거를 옮기고 강화)
  - Edge 제거 전 빨간색 경고 창: 위젯 · 검색 · 도움말 · 웹 기반 앱 영향, 다시 설치될 수 있음, WebView2 는 남김, 다른 브라우저가 없으면 추가 경고. '위험을 이해했습니다' 를 체크해야 진행
  - Copilot: 앱 삭제 + 정책으로 끄기 + 작업 표시줄 단추 숨기기를 한 번에
  - 추천 · 주의(노란색: Xbox · 게임 바 · 사진 · 그림판 · 캡처 도구 등) · 위험(빨간색) 구분과 항목별 영향 설명
  - 되돌리기: QSetNow 로 지운 앱 기록 → Edge · OneDrive 는 winget 으로, Store 앱은 Microsoft Store 페이지로 다시 설치
  - 언어 팩 · 게임 서비스 · 코덱처럼 지우면 안 되는 패키지는 목록에서 뺌
- CLI: `qsetnow debloat list` (아무것도 바꾸지 않음) · `debloat remove <패키지...> [--dry-run]` · `debloat removed`

## 1.1.1 — 2026-12-11
- 설정 › 정보에 버그 리포트 버튼: 개인정보(사용자 이름 · 경로 · 이메일 · 토큰)를 가린 로그 ZIP 을 만들고, 기기 · 조건 · 오류 · 시각 · 원인 요약이 채워진 메일 창을 엽니다 (요약 복사도 가능)
- 이메일 · X · 후원 버튼 추가 (후원은 웹사이트의 후원 안내로 연결)
- 버그 리포트에 Windows '이 장치로 듣기'가 켜진 마이크 감지 포함 (방송 · 녹화에서 목소리가 울리는 원인)

## 1.1.0 — 2026-12-09
- 고급 시스템 탭: Windows Update(일시 중지 · 알림만 · 끄기 · 완전히 끄기 · 미루기 · 버전 고정 · 드라이버 제외), Microsoft Edge(제거 · 다시 설치 막기 · 백그라운드 끄기), 보안(UAC · SmartScreen · Defender · 메모리 무결성 · 방화벽 · SMBv1 · 원격 데스크톱 · 자동 실행), AI · 기능(Copilot · Recall · 위젯 · OneDrive · 최대 절전 · 예약된 저장 공간), 개인 정보
- 서비스: 모든 서비스의 시작 유형 · 시작 · 중지, 끄면 좋은 서비스 표시, 원래대로
- 앱 제거: Edge · OneDrive · 기본 Store 앱 (모든 사용자 + 새 사용자), Edge 다시 설치
- 보안 정책: 로컬 보안 정책(암호 · 계정 잠금 · Guest · Administrator), UAC 단계, 로그온 화면 옵션 · 알림 문구, 복원 지점 만들기
- 마무리 (선택, 기본 꺼짐): 다 끝나면 LauncherNow 설치 · QSetNow 스스로 삭제 (CLI: qsetnow finish)
- LauncherNow 에서 실행 · 관리

## 1.0.0 — 2026-12-09
- 첫 출시: 필수 프로그램 37종(분류별 · winget 설치 · 업데이트), winget 자동 설치, 드라이버(그래픽 · 문제 장치 · Windows Update 드라이버 · 메인보드), Windows 최적화 23종(게임 · 작업 · 사무 프리셋, 되돌리기), 시작 프로그램 켜기 · 끄기(작업 관리자와 같은 설정)
- CLI: startup list · on · off (`--json`)
- 심플 다크 / 라이트(자동), 한국어 / English, 자체 자동 업데이트
