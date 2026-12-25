# Changelog

## 1.9.1 (2026-12-25) — 창 크기와 업데이트 고침 · Window size and update fixes
- 최대화 · 최소화했던 창을 되돌릴 때마다 아래로 길어져 설정 목록 끝이 화면 밖으로 나가던 문제를 고쳤습니다
- 앱 안에서 업데이트하면 지금 쓰는 QuickSup 이 그 자리에서 바뀝니다. 모든 사용자용으로 폴더를 직접 골라 설치했을 때 사용자 폴더에 하나 더 깔리고 쓰던 것은 옛 버전으로 남던 문제를 고쳤습니다

---
- Restoring the window from maximised or minimised no longer makes it taller, which pushed the end of the settings list off the screen
- Updating from inside the app now replaces the QuickSup you use. If it was installed for all users in a folder of your choice, a second copy went into your user folder and the one in use stayed old

## 1.9.0 (2026-12-25) — 새 이름 QuickSup (옛 이름 QSetNow) · New name: QuickSup (formerly QSetNow)
- **이름이 QuickSup 으로 바뀌었습니다** (옛 이름 QSetNow). 설정과 기록은 그대로 이어집니다. 업데이트하면 바로 가기 이름도 함께 바뀝니다
- 새 아이콘과 새 시작 애니메이션, 새 포인트 색
- **업데이트한 뒤 다시 켜기** (설정 › 업데이트): 끄면 새 버전으로 바꾸기만 하고 앱을 다시 열지 않습니다

---
- **The app is now called QuickSup** (formerly QSetNow). Your settings and records carry over, and the shortcuts are renamed when you update
- New icon, new startup animation and a new accent colour
- **Reopen after updating** (Settings › Updates): when off, it only installs the new version and does not open the app again

## 1.8.0 (2026-12-24) — 새 테마 네 가지 · Four new themes
- **라이트 플러스 · 다크 플러스**: 미리 만든 색 묶음을 고르거나 색 · 모서리 · 간격을 바꿔 나만의 팔레트로 저장하고, 코드로 주고받을 수 있습니다 (설정 › 화면)
- **클로드 에디션 라이트 · 다크**: 준비 단계를 한 줄씩 차분하게 보여 주고, 드라이버 찾기 · 설치 버튼은 아래에 모입니다
- 비어 있던 왼쪽 메뉴 아이콘을 채웠습니다
- 키보드로 버튼 · 목록 상자 · 슬라이더를 모두 다룰 수 있습니다
- 기본 테마는 그대로 자동(심플 라이트 · 심플 다크)입니다

---
- **Light Plus and Dark Plus**: pick a ready-made palette, or change colours, corners and spacing, save your own and share it as a code (Settings › Display)
- **Claude Edition light and dark**: setup steps read as one calm list, with the driver buttons gathered at the bottom
- The side menu now has its icons, which were missing
- Buttons, drop-down lists and sliders all work from the keyboard
- The default stays Auto (Simple light / Simple dark)

## 1.7.0 (2026-12-22) — 부팅 애니메이션 · Startup animation
- **앱을 켤 때 짧은 부팅 애니메이션**: 창이 그려지고 번개가 꽂힙니다. 이어서 로고 자리에서 원이 열리며 바로 앱 화면이 나옵니다 (약 1.5초)
- **끄기**: 설정 › 화면 의 부팅 애니메이션 항목. 클릭하거나 키를 누르면 그때만 건너뜁니다. Windows 의 애니메이션 효과를 꺼 두었으면 나오지 않습니다

---
- **A short startup animation**: a window is drawn and the bolt strikes it, then a circle opens from the logo onto the app (about 1.5 s)
- **Turn it off** with the startup animation switch in Settings › Display. Click or press a key to skip it once. It does not play when animation effects are off in Windows

## 1.6.0 (2026-12-22) — 앱 안에서 업데이트 · In-app updates
- **QSetNow 업데이트 창**: 새 버전 확인 → 달라진 점 → 받기 → 설치 → 다시 열기까지 브라우저를 열지 않고 앱 안에서 끝납니다. QSetNow 에 맞는 안내가 나오고, '끝낼 때 설치' 와 '이 버전 건너뛰기' 를 고를 수 있습니다
- 설치 권한 요청을 취소하면 앱을 끄지 않고 지금 버전을 그대로 씁니다

---
- **QSetNow update window**: check, read what changed, download, install and reopen without leaving the app or opening a browser. It shows guidance written for QSetNow, plus "Install on exit" and "Skip this version"
- Cancelling the administrator prompt now leaves the app running on the current version

## 1.5.1 (2026-12-22) — 깜빡임 · 끊김 고침 · Flicker fixes
- **페이지를 바꿀 때 깜빡이던 것 고침**: 예전에는 덜 그려진 화면이 최대 0.1초 동안 조각조각 보였습니다. 이제 다 그린 뒤 한 번에 바뀝니다
- **창이 사라졌다 나타나지 않음**: 테마 · 언어 · 모니터 배율이 바뀔 때 새 창을 다 그린 뒤 바꿔 끼웁니다. 알림 영역에 있거나 최소화한 창은 저절로 튀어나오지 않고, 다른 프로그램(게임)을 쓰는 중이면 포커스를 가져오지 않으며, 최대화한 창은 그대로 최대화됩니다
- 게임 전체 화면 전환처럼 배율이 잠깐 바뀔 때 여러 번 다시 그리지 않음 · 같은 페이지를 다시 그려도 보던 자리 유지

---
- **No more flicker when switching pages**: half-drawn pages used to show for up to 0.1 s; the new page now appears all at once
- **The window no longer vanishes and comes back** when the theme, language or monitor scale changes. Hidden or minimized windows stay put, focus is not taken from the app or game you are using, and maximized windows stay maximized
- Brief scale changes (a game going full screen) no longer redraw the window several times; refreshing a page keeps your scroll position

## 1.5.0 (2026-12-18) — 처음 설정 · First-run setup
- **처음 설정 마법사**: 처음 켤 때 한 번 뜨는 5단계 설정 — ① 모양 (테마 자동 · 심플 라이트 · 심플 다크, 언어 자동 · 한국어 · English, 고르면 바로 미리 보기) → ② 업데이트 · 마무리 (자동 확인 · 닫을 때 자동 설치, 닫을 때 LauncherNow 설치 · QSetNow 스스로 삭제) → ③ 이 PC 의 용도 (게임 · 작업 · 사무 최적화 미리 체크, 인기 · 업데이트 있는 프로그램 미리 체크 — 설치 · 적용은 하지 않음) → ④ 실험실 (켜고 끄기, [시스템] 항목은 설정 › 실험실과 같은 경고 창 · 원래 값 백업을 그대로 거침) → ⑤ 끝 (요약)
- 모든 단계 '건너뛰기' (그 단계는 그대로), 아무것도 고르지 않으면 설정이 하나도 바뀌지 않음. 중간에 닫아도 다시 뜨지 않고, 업데이트로 온 기존 사용자에게는 뜨지 않음
- 키보드: Enter 다음 · Backspace 이전 · Ctrl+→ 건너뛰기 · 1~9 항목 고르기 · Esc 닫기
- **설정 › 처음 설정 › '처음 설정 다시'** 로 언제든 다시 열기
---
- **First-run setup wizard**: a 5-step setup shown once on first launch — ① Appearance (theme Auto / Simple Light / Simple Dark, language Auto / 한국어 / English, previewed right away) → ② Updates and wrap-up (auto check, auto install on close; install LauncherNow / remove QSetNow itself on close) → ③ What this PC is for (pre-check Gaming / Work / Office tweaks, pre-check popular programs and programs with updates — nothing is installed or applied) → ④ Labs (turn on/off; [System] items go through the same warning and original-value backup as Settings › Labs) → ⑤ Done (summary)
- Every step can be skipped (that step stays as it is), and picking nothing changes no settings. Closing midway doesn't bring it back, and existing users coming from an update don't see it
- Keyboard: Enter next · Backspace back · Ctrl+→ skip · 1–9 pick an item · Esc close
- Open it again any time from **Settings › First-run setup › 'Run first-run setup again'**

## 1.4.1 (2026-12-18) — 업데이트 확인 · Update check
- 업데이트 확인이 사이트의 releases.json 을 먼저 읽어 GitHub 요청 한도(403)에 덜 걸립니다 (3시간 이내 정보는 그대로 쓰고, 아니면 GitHub 에 물어봄).
---
- Update checks read the site's releases.json first, so they hit GitHub's rate limit (403) less often (data under 3 hours old is used as is, otherwise GitHub is asked).

## 1.4.0 — 2026-12-18
- **실험실 2차** (설정 맨 아래, 모두 기본 꺼짐). [시스템] 표시 항목은 Windows 설정을 바꾸므로 켤 때 경고 창(바꾸는 키 · 값, 생길 수 있는 문제, 되돌리는 법)에서 '이해했고 켭니다' 를 눌러야 켜지고, 바꾸기 전 원래 값을 저장해 끄면 정확히 원래대로 돌아감
  - 🧪 숨겨진 전원 옵션 보이기 [시스템]: 터보 부스트 모드 · 코어 파킹 최소/최대 코어 · EPP · AHCI 링크 전원 관리 · 콘솔 잠금 디스플레이 끄기 시간 · 무인 절전 시간을 제어판 › 전원 옵션 › 고급 설정에 보이게 함 (PowerSettings\…\Attributes, 값 자체는 그대로)
  - 🧪 CPU 코어 파킹 끄기 (전원 연결 시) [시스템]: 지금 전원 관리 옵션의 최소 코어(CPMINCORES)를 전원 연결 시 100% 로 — 게임 · 음악 작업 끊김 줄이기, 배터리 값은 그대로
  - 🧪 온라인 게임 지연 줄이기 (Nagle 끄기) [시스템]: 연결된 어댑터의 TcpAckFrequency = 1 · TCPNoDelay = 1
  - 🧪 설치가 끝나면 PC 끄기: 설치 · 업데이트가 끝나면 2분 뒤 종료 (취소 창)
- **실험실 › 모두 되돌리기**: 실험 기능을 모두 끄고 실험실이 바꾼 시스템 값(전원 옵션 · 코어 파킹 · Nagle · DNS)을 원래대로. QSetNow 를 제거할 때도 자동으로 되돌림
- CLI: `qsetnow labs [list]` (켜짐 · 바꾼 시스템 값) · `qsetnow labs revert` (모두 되돌리기, 관리자)

---
- **Labs, round 2** (bottom of Settings, all off by default). Items marked [System] change Windows settings: turning one on shows a warning (which keys and values change, what can go wrong, how to undo) and needs 'I understand, turn on'; the original values are saved first and restored exactly when you turn it off
  - 🧪 Show hidden power options [System]: shows boost mode, core parking min/max cores, EPP, AHCI link power management, console lock display-off timeout and unattended sleep timeout in Control Panel › Power Options › Advanced settings (PowerSettings\…\Attributes; the values themselves are untouched)
  - 🧪 Turn off CPU core parking (plugged in) [System]: sets min cores (CPMINCORES) of the current power plan to 100% on AC — less stutter in games and audio work, battery value unchanged
  - 🧪 Lower online game latency (turn off Nagle) [System]: TcpAckFrequency = 1, TCPNoDelay = 1 on connected adapters
  - 🧪 Shut down the PC when installs finish: shuts down 2 minutes after installs and updates finish (with a cancel window)
- **Labs › Revert all**: turns every experimental feature off and restores the system values Labs changed (power options, core parking, Nagle, DNS). Also done automatically when QSetNow is uninstalled
- CLI: `qsetnow labs [list]` (on/off and changed system values) · `qsetnow labs revert` (revert all, admin)

## 1.3.0 — 2026-12-18
- **winget 에서 더 찾기**: 목록에 없는 프로그램을 winget 저장소(수천 개)에서 찾아 '직접 추가' 분류에 넣고 설치 · 업데이트. 직접 넣은 것은 오른쪽 클릭으로 목록에서 뺄 수 있음
- **프로그램 찾기**: 필수 프로그램 목록에 찾기 칸 (이름 · 설명 · 분류 · ID). 찾기로 가려진 항목의 체크는 그대로 유지
- **설치 프로필 내보내기 · 가져오기** (시작 페이지): 체크한 항목 또는 '이 PC 그대로'(설치된 프로그램 · 적용된 최적화 · 고급 정책)를 파일로 저장하고, 다른 PC 에서 불러오면 같은 항목이 체크됨 (바로 설치 · 적용하지는 않음). CLI: `qsetnow profile export <파일>` · `profile show <파일>`
- **Windows 업데이트** (드라이버 · 업데이트 페이지): 보안 · 품질 · .NET · Defender 업데이트를 찾아 골라 설치, [선택] 업데이트 표시, 다시 시작 대기 알림 (시작 › 이 PC 에도 표시). CLI: `qsetnow updates` (설치하지 않음)
- CLI: `qsetnow search <이름>` — winget 저장소에서 찾기 (설치하지 않음)
- **실험실** (설정 맨 아래, 모두 기본 꺼짐 · 불안정할 수 있음)
  - 🧪 동시 설치 (2개씩): 실패한 것만 끝에 하나씩 다시
  - 🧪 모든 프로그램 한 번에 업데이트: '프로그램' 에 '모두 업데이트' 단추 (winget upgrade --all, 목록에 없는 프로그램 포함)
  - 🧪 설치 후 새 바탕 화면 바로 가기 정리: 설치하는 동안 새로 생긴 바로 가기만 휴지통으로 (켤 때 확인)
  - 🧪 DNS 속도 측정 · 바꾸기: 공개 DNS(Cloudflare · Google · Quad9 · AdGuard · KT · SK · LG U+)와 지금 DNS 의 응답 시간을 재고 가장 빠른 것으로 바꾸기 · 원래 DNS 로 되돌리기 (켤 때 · 바꿀 때 확인)

---
- **Find more on winget**: search the winget repository (thousands of programs) for anything not in the list, add it to 'Added by you' and install or update it. Remove added ones from the list with a right-click
- **Program search**: a search box for the essential programs list (name, description, category, ID). Checked items hidden by the search stay checked
- **Setup profile export / import** (Start page): save the checked items, or 'this PC as is' (installed programs, applied tweaks and advanced policies), to a file; loading it on another PC checks the same items (nothing is installed or applied right away). CLI: `qsetnow profile export <file>` · `profile show <file>`
- **Windows Update** (Drivers & updates page): find and install security, quality, .NET and Defender updates, with [Optional] updates marked and a notice when a restart is pending (also shown in Start › This PC). CLI: `qsetnow updates` (installs nothing)
- CLI: `qsetnow search <name>` — search the winget repository (installs nothing)
- **Labs** (bottom of Settings, all off by default, may be unstable)
  - 🧪 Parallel install (two at a time): only failed ones are retried one by one at the end
  - 🧪 Update every program at once: an 'Update everything' button in Programs (winget upgrade --all, including programs not in the list)
  - 🧪 Clean up new desktop shortcuts after installing: only shortcuts created during the install go to the Recycle Bin (asks before turning on)
  - 🧪 DNS speed test & switch: measure public DNS (Cloudflare, Google, Quad9, AdGuard, KT, SK, LG U+) and your current DNS, switch to the fastest and restore the original (asks before turning on and before switching)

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
