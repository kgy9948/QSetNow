// 필수 프로그램 목록 + winget 으로 설치 · 업데이트.
// 설치 여부는 'winget list' 결과에 그 ID 가 있는지(언어 · 열 너비와 상관없이) + 레지스트리 이름으로 확인한다.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;
using NowKit;

namespace QSetNow
{
    public sealed class AppItem
    {
        public string Id, Name, Cat, Desc, Match, Url, Source = "winget";
        public bool Popular, Oss;   // Oss = 오픈 소스
        public bool Installed, Update;
        public string Version;
        public AppItem(string cat, string id, string name, string desc, string match = null, bool popular = false) { Cat = cat; Id = id; Name = name; Desc = desc; Match = match ?? Regex.Escape(name); Popular = popular; }
    }

    public static class Apps
    {
        public static readonly List<AppItem> All = new List<AppItem>
        {
            new AppItem("메신저", "Kakao.KakaoTalk", "카카오톡", "국내 대표 메신저", "KakaoTalk|카카오톡", true),
            new AppItem("메신저", "Discord.Discord", "Discord", "게임 · 커뮤니티 음성 채팅", popular: true),
            new AppItem("메신저", "Telegram.TelegramDesktop", "Telegram", "빠르고 가벼운 메신저", "Telegram Desktop|Telegram") { Oss = true },
            new AppItem("메신저", "OpenWhisperSystems.Signal", "Signal", "종단 간 암호화 메신저", "^Signal") { Oss = true },
            new AppItem("메신저", "XPFCC4CD725961", "LINE", "일본 · 동남아 대표 메신저 (Microsoft Store)", "^LINE( Desktop)?$") { Source = "msstore" },
            new AppItem("메신저", "SlackTechnologies.Slack", "Slack", "업무용 메신저"),
            new AppItem("메신저", "Zoom.Zoom", "Zoom", "화상 회의", "Zoom Workplace|Zoom"),
            new AppItem("메신저", "Mozilla.Thunderbird", "Thunderbird", "메일 · 일정 프로그램", "Thunderbird") { Oss = true },
            new AppItem("게임", "Valve.Steam", "Steam", "PC 게임 스토어 · 런처", popular: true),
            new AppItem("게임", "EpicGames.EpicGamesLauncher", "Epic Games", "에픽게임즈 런처 (무료 게임)", "Epic Games Launcher", true),
            new AppItem("게임", "Blizzard.BattleNet", "Battle.net", "블리자드 게임 런처", "Battle\\.net"),
            new AppItem("게임", "ElectronicArts.EADesktop", "EA app", "EA 게임 런처", "^EA app|EA Desktop"),
            new AppItem("게임", "Ubisoft.Connect", "Ubisoft Connect", "유비소프트 게임 런처"),
            new AppItem("게임", "GOG.Galaxy", "GOG GALAXY", "GOG 게임 런처 (DRM 없는 게임)"),
            new AppItem("게임", "HeroicGamesLauncher.HeroicGamesLauncher", "Heroic", "Epic · GOG · Amazon 게임을 한곳에서", "^Heroic") { Oss = true },
            new AppItem("게임", "Playnite.Playnite", "Playnite", "모든 게임 런처를 하나로 모으는 라이브러리") { Oss = true },
            new AppItem("게임", "Mojang.MinecraftLauncher", "Minecraft Launcher", "마인크래프트 공식 런처"),
            new AppItem("게임", "PrismLauncher.PrismLauncher", "Prism Launcher", "마인크래프트 여러 인스턴스 · 모드 관리") { Oss = true },
            new AppItem("브라우저", "Google.Chrome", "Chrome", "구글 크롬", "Google Chrome", true),
            new AppItem("브라우저", "NAVER.Whale", "Whale", "네이버 웨일", "Naver Whale|Whale"),
            new AppItem("브라우저", "Mozilla.Firefox", "Firefox", "모질라 파이어폭스", "Mozilla Firefox") { Oss = true },
            new AppItem("브라우저", "Brave.Brave", "Brave", "광고 차단 브라우저", "^Brave") { Oss = true },
            new AppItem("브라우저", "LibreWolf.LibreWolf", "LibreWolf", "개인 정보 보호를 강화한 Firefox") { Oss = true },
            new AppItem("브라우저", "Zen-Team.Zen-Browser", "Zen Browser", "세로 탭 · 깔끔한 Firefox 기반 브라우저", "^Zen") { Oss = true },
            new AppItem("브라우저", "Vivaldi.Vivaldi", "Vivaldi", "기능 많은 Chromium 브라우저"),
            new AppItem("브라우저", "Opera.OperaGX", "Opera GX", "게이머용 브라우저"),
            new AppItem("브라우저", "TorProject.TorBrowser", "Tor Browser", "익명 브라우저") { Oss = true },
            new AppItem("브라우저", "Microsoft.EdgeWebView2Runtime", "WebView2 런타임", "많은 앱이 쓰는 웹 화면 구성 요소 (Edge 를 지웠다면 꼭 확인)", "WebView2 Runtime"),
            new AppItem("유틸리티", "Bandisoft.Bandizip", "반디집", "압축 프로그램", "Bandizip|반디집"),
            new AppItem("유틸리티", "7zip.7zip", "7-Zip", "오픈소스 압축 프로그램", "^7-Zip", true) { Oss = true },
            new AppItem("유틸리티", "M2Team.NanaZip", "NanaZip", "Windows 11 메뉴에 맞춘 7-Zip") { Oss = true },
            new AppItem("유틸리티", "Giorgiotani.Peazip", "PeaZip", "다양한 형식을 지원하는 압축 프로그램") { Oss = true },
            new AppItem("유틸리티", "Microsoft.PowerToys", "PowerToys", "Windows 고급 도구 모음", "PowerToys") { Oss = true },
            new AppItem("유틸리티", "voidtools.Everything", "Everything", "파일 이름 즉시 검색", "^Everything"),
            new AppItem("유틸리티", "Flow-Launcher.Flow-Launcher", "Flow Launcher", "키보드로 앱 · 파일 빠르게 실행") { Oss = true },
            new AppItem("유틸리티", "ShareX.ShareX", "ShareX", "화면 캡처 · 녹화") { Oss = true },
            new AppItem("유틸리티", "Greenshot.Greenshot", "Greenshot", "가벼운 화면 캡처") { Oss = true },
            new AppItem("유틸리티", "Flameshot.Flameshot", "Flameshot", "캡처 후 바로 그리기 · 표시") { Oss = true },
            new AppItem("유틸리티", "Notepad++.Notepad++", "Notepad++", "가벼운 텍스트 편집기", "Notepad\\+\\+") { Oss = true },
            new AppItem("유틸리티", "Microsoft.WindowsTerminal", "Windows Terminal", "탭 · 테마 지원 터미널") { Oss = true },
            new AppItem("유틸리티", "LocalSend.LocalSend", "LocalSend", "같은 와이파이의 휴대폰 · PC 와 파일 주고받기") { Oss = true },
            new AppItem("유틸리티", "qBittorrent.qBittorrent", "qBittorrent", "광고 없는 토렌트 프로그램") { Oss = true },
            new AppItem("유틸리티", "AutoHotkey.AutoHotkey", "AutoHotkey", "단축키 · 자동화 스크립트") { Oss = true },
            new AppItem("유틸리티", "File-New-Project.EarTrumpet", "EarTrumpet", "앱별 볼륨 조절 (작업 표시줄)") { Oss = true },
            new AppItem("유틸리티", "xanderfrangos.twinkletray", "Twinkle Tray", "모니터 밝기 조절") { Oss = true },
            new AppItem("유틸리티", "CharlesMilette.TranslucentTB", "TranslucentTB", "작업 표시줄 투명하게") { Oss = true },
            new AppItem("시스템 도구", "CrystalDewWorld.CrystalDiskInfo", "CrystalDiskInfo", "SSD · HDD 건강 상태 확인") { Oss = true },
            new AppItem("시스템 도구", "CrystalDewWorld.CrystalDiskMark", "CrystalDiskMark", "디스크 속도 측정") { Oss = true },
            new AppItem("시스템 도구", "CPUID.CPU-Z", "CPU-Z", "CPU · 메인보드 · 메모리 정보"),
            new AppItem("시스템 도구", "REALiX.HWiNFO", "HWiNFO", "하드웨어 정보 · 온도 · 센서"),
            new AppItem("시스템 도구", "Guru3D.Afterburner", "MSI Afterburner", "그래픽 카드 모니터링 · 오버클럭"),
            new AppItem("시스템 도구", "WinDirStat.WinDirStat", "WinDirStat", "디스크 용량을 차지하는 파일 찾기") { Oss = true },
            new AppItem("시스템 도구", "BleachBit.BleachBit", "BleachBit", "임시 파일 · 캐시 정리") { Oss = true },
            new AppItem("시스템 도구", "Klocman.BulkCrapUninstaller", "Bulk Crap Uninstaller", "프로그램 여러 개 한 번에 깨끗이 삭제", "BCUninstaller|Bulk Crap") { Oss = true },
            new AppItem("시스템 도구", "Rufus.Rufus", "Rufus", "Windows 설치 USB 만들기") { Oss = true },
            new AppItem("시스템 도구", "Ventoy.Ventoy", "Ventoy", "USB 하나에 여러 ISO 넣고 부팅") { Oss = true },
            new AppItem("시스템 도구", "WinMerge.WinMerge", "WinMerge", "파일 · 폴더 비교") { Oss = true },
            new AppItem("보안", "KeePassXCTeam.KeePassXC", "KeePassXC", "오프라인 비밀번호 관리자") { Oss = true },
            new AppItem("보안", "Bitwarden.Bitwarden", "Bitwarden", "동기화되는 비밀번호 관리자") { Oss = true },
            new AppItem("보안", "IDRIX.VeraCrypt", "VeraCrypt", "드라이브 · 파일 암호화") { Oss = true },
            new AppItem("미디어", "Daum.PotPlayer", "팟플레이어", "동영상 플레이어", "PotPlayer|팟플레이어", true),
            new AppItem("미디어", "VideoLAN.VLC", "VLC", "만능 미디어 플레이어", "VLC media player") { Oss = true },
            new AppItem("미디어", "clsid2.mpc-hc", "MPC-HC", "가벼운 고전 동영상 플레이어", "^MPC-HC") { Oss = true },
            new AppItem("미디어", "Spotify.Spotify", "Spotify", "음악 스트리밍"),
            new AppItem("미디어", "PeterPawlowski.foobar2000", "foobar2000", "가벼운 음악 플레이어"),
            new AppItem("미디어", "OBSProject.OBSStudio", "OBS Studio", "방송 · 녹화") { Oss = true },
            new AppItem("미디어", "Audacity.Audacity", "Audacity", "녹음 · 오디오 편집") { Oss = true },
            new AppItem("미디어", "HandBrake.HandBrake", "HandBrake", "동영상 변환 · 압축") { Oss = true },
            new AppItem("미디어", "KDE.Kdenlive", "Kdenlive", "동영상 편집") { Oss = true },
            new AppItem("미디어", "Meltytech.Shotcut", "Shotcut", "동영상 편집") { Oss = true },
            new AppItem("미디어", "OpenShot.OpenShot", "OpenShot", "쉬운 동영상 편집", "OpenShot") { Oss = true },
            new AppItem("미디어", "MusicBrainz.Picard", "MusicBrainz Picard", "음악 파일 태그 정리") { Oss = true },
            new AppItem("미디어", "Gyan.FFmpeg", "FFmpeg", "명령줄 영상 · 음성 변환 도구", "^FFmpeg") { Oss = true },
            new AppItem("미디어", "yt-dlp.yt-dlp", "yt-dlp", "명령줄 동영상 내려받기 도구") { Oss = true },
            new AppItem("그래픽 · 디자인", "ArtCraft.ArtCraft", "ArtCraft", "AI 이미지 · 영상 제작 도구 (2D 구성 · 3D 장면)", "^ArtCraft(?! Launcher)") { Oss = true },
            new AppItem("그래픽 · 디자인", "ArtCraft.CraftLauncher", "ArtCraft Launcher", "Craft 앱(PhotoCraft · VectorCraft 등) 설치 · 업데이트") { Oss = true },
            new AppItem("그래픽 · 디자인", "ArtCraft.PhotoCraft", "PhotoCraft", "레이어 · PSD 를 지원하는 사진 편집 (ArtCraft)") { Oss = true },
            new AppItem("그래픽 · 디자인", "ArtCraft.VectorCraft", "VectorCraft", "벡터 일러스트 (ArtCraft)") { Oss = true },
            new AppItem("그래픽 · 디자인", "ArtCraft.FilmCraft", "FilmCraft", "동영상 편집 · 색 · 소리 (ArtCraft)") { Oss = true },
            new AppItem("그래픽 · 디자인", "KDE.Krita", "Krita", "디지털 페인팅 · 일러스트") { Oss = true },
            new AppItem("그래픽 · 디자인", "GIMP.GIMP.3", "GIMP", "사진 편집 (포토샵 대안)", "^GIMP") { Oss = true },
            new AppItem("그래픽 · 디자인", "Inkscape.Inkscape", "Inkscape", "벡터 그래픽 (일러스트레이터 대안)") { Oss = true },
            new AppItem("그래픽 · 디자인", "dotPDN.PaintDotNet", "Paint.NET", "쉬운 사진 편집 (무료)", "paint\\.net"),
            new AppItem("그래픽 · 디자인", "Pinta.Pinta", "Pinta", "그림판처럼 쉬운 이미지 편집") { Oss = true },
            new AppItem("그래픽 · 디자인", "darktable.darktable", "darktable", "RAW 사진 현상 (라이트룸 대안)") { Oss = true },
            new AppItem("그래픽 · 디자인", "Upscayl.Upscayl", "Upscayl", "AI 이미지 확대 (화질 개선)") { Oss = true },
            new AppItem("그래픽 · 디자인", "JGraph.Draw", "draw.io", "순서도 · 다이어그램", "draw\\.io") { Oss = true },
            new AppItem("3D · 제작", "BlenderFoundation.Blender", "Blender", "3D 모델링 · 애니메이션 · 렌더링", "^Blender") { Oss = true },
            new AppItem("3D · 제작", "FreeCAD.FreeCAD", "FreeCAD", "3D CAD 설계") { Oss = true },
            new AppItem("3D · 제작", "Ultimaker.Cura", "UltiMaker Cura", "3D 프린터 슬라이서", "Cura") { Oss = true },
            new AppItem("3D · 제작", "Prusa3D.PrusaSlicer", "PrusaSlicer", "3D 프린터 슬라이서") { Oss = true },
            new AppItem("3D · 제작", "GodotEngine.GodotEngine", "Godot", "게임 엔진", "^Godot") { Oss = true },
            new AppItem("3D · 제작", "Unity.UnityHub", "Unity Hub", "Unity 게임 엔진 설치 · 관리"),
            new AppItem("문서", "Adobe.Acrobat.Reader.64-bit", "Adobe Acrobat Reader", "PDF 보기", "Adobe Acrobat"),
            new AppItem("문서", "SumatraPDF.SumatraPDF", "SumatraPDF", "아주 가벼운 PDF · 전자책 뷰어") { Oss = true },
            new AppItem("문서", "TheDocumentFoundation.LibreOffice", "LibreOffice", "무료 오피스 (한글 · 워드 · 엑셀 파일 열기)", "LibreOffice") { Oss = true },
            new AppItem("문서", "ONLYOFFICE.DesktopEditors", "ONLYOFFICE", "MS 오피스와 비슷한 무료 오피스", "ONLYOFFICE") { Oss = true },
            new AppItem("문서", "ArtCraft.PdfCraft", "PdfCraft", "PDF 정리 · 합치기 · 나누기 (ArtCraft)") { Oss = true },
            new AppItem("문서", "Joplin.Joplin", "Joplin", "메모 · 노트 (동기화 · 마크다운)") { Oss = true },
            new AppItem("문서", "Obsidian.Obsidian", "Obsidian", "마크다운 노트 · 지식 관리"),
            new AppItem("문서", "Notion.Notion", "Notion", "노트 · 협업 문서"),
            new AppItem("문서", "Anki.Anki", "Anki", "암기 카드 (간격 반복 학습)") { Oss = true },
            new AppItem("문서", "calibre.calibre", "calibre", "전자책 관리 · 변환") { Oss = true },
            new AppItem("개발", "Microsoft.VisualStudioCode", "VS Code", "코드 편집기", "Microsoft Visual Studio Code|Visual Studio Code"),
            new AppItem("개발", "VSCodium.VSCodium", "VSCodium", "추적 기능을 뺀 오픈 소스 VS Code") { Oss = true },
            new AppItem("개발", "Neovim.Neovim", "Neovim", "터미널 코드 편집기") { Oss = true },
            new AppItem("개발", "Git.Git", "Git", "버전 관리", "^Git( version|$)") { Oss = true },
            new AppItem("개발", "GitHub.GitHubDesktop", "GitHub Desktop", "Git 을 쉽게 쓰는 GitHub 앱") { Oss = true },
            new AppItem("개발", "Python.Python.3.13", "Python 3.13", "파이썬", "Python 3\\.13") { Oss = true },
            new AppItem("개발", "OpenJS.NodeJS.LTS", "Node.js LTS", "자바스크립트 런타임", "^Node\\.js") { Oss = true },
            new AppItem("개발", "Rustlang.Rustup", "Rust (rustup)", "러스트 도구 설치 관리자", "^Rustup") { Oss = true },
            new AppItem("개발", "GoLang.Go", "Go", "Go 프로그래밍 언어", "^Go Programming Language") { Oss = true },
            new AppItem("개발", "Kitware.CMake", "CMake", "C · C++ 빌드 도구") { Oss = true },
            new AppItem("개발", "Docker.DockerDesktop", "Docker Desktop", "컨테이너 개발 환경"),
            new AppItem("개발", "WinSCP.WinSCP", "WinSCP", "SFTP · FTP 파일 전송") { Oss = true },
            new AppItem("개발", "PuTTY.PuTTY", "PuTTY", "SSH 터미널") { Oss = true },
            new AppItem("런타임", "Microsoft.VCRedist.2015+.x64", "Visual C++ 재배포 패키지 (x64)", "대부분의 게임 · 프로그램이 필요로 함", "Visual C\\+\\+ 20(15|17|19|22).*x64|Visual C\\+\\+ v14.*x64", true),
            new AppItem("런타임", "Microsoft.VCRedist.2015+.x86", "Visual C++ 재배포 패키지 (x86)", "32비트 게임 · 프로그램용", "Visual C\\+\\+ 20(15|17|19|22).*x86|Visual C\\+\\+ v14.*x86", true),
            new AppItem("런타임", "Microsoft.DotNet.DesktopRuntime.8", ".NET 데스크톱 런타임 8", ".NET 으로 만든 프로그램용", "Desktop Runtime - 8\\."),
            new AppItem("런타임", "Microsoft.DotNet.DesktopRuntime.9", ".NET 데스크톱 런타임 9", "최신 .NET 프로그램용", "Desktop Runtime - 9\\."),
            new AppItem("런타임", "Microsoft.DirectX", "DirectX (June 2010)", "옛 게임이 쓰는 DirectX 9 구성 요소", "^DirectX"),
            new AppItem("런타임", "EclipseAdoptium.Temurin.21.JRE", "Java 21 (Temurin JRE)", "마인크래프트 서버 · 자바 프로그램", "Temurin.*21") { Oss = true },
        };

        public static string Winget { get { var p = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\WindowsApps\winget.exe"); return File.Exists(p) ? p : "winget.exe"; } }
        public static bool HasWinget { get { try { return Kit.Run(Winget, "--version", out var o, 20000) == 0 && o.Trim().StartsWith("v"); } catch { return false; } } }

        /// <summary>winget 실행 (UTF-8 출력 · 진행 줄 정리)</summary>
        public static int Run(string args, out string output, int timeoutMs, Action<string> line = null, CancellationToken ct = default)
        {
            var psi = new ProcessStartInfo(Winget, args) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8 };
            var sb = new StringBuilder();
            using (var p = new Process { StartInfo = psi })
            {
                p.OutputDataReceived += (s, e) => { if (e.Data == null) return; lock (sb) sb.AppendLine(e.Data); var l = Clean(e.Data); if (l.Length > 0) line?.Invoke(l); };
                p.ErrorDataReceived += (s, e) => { if (e.Data != null) lock (sb) sb.AppendLine(e.Data); };
                p.Start(); p.BeginOutputReadLine(); p.BeginErrorReadLine();
                var sw = Stopwatch.StartNew();
                while (!p.WaitForExit(250))
                {
                    if (ct.IsCancellationRequested || sw.ElapsedMilliseconds > timeoutMs) { try { p.Kill(); } catch { } output = sb.ToString(); return -2; }
                }
                p.WaitForExit();
                lock (sb) output = sb.ToString();
                return p.ExitCode;
            }
        }
        static readonly Regex Spinner = new Regex(@"^[\s\-\\|/]+$|[█▒░]+");
        static string Clean(string l) { l = l.Replace("\r", "").Trim(); if (Spinner.IsMatch(l) && !l.Any(char.IsLetter)) return ""; l = Regex.Replace(l, @"[█▒░]+", "").Trim(); return l; }

        static bool HasId(string output, string id) => Regex.IsMatch(output, @"(?<![\w.+-])" + Regex.Escape(id) + @"(?![\w.+-])", RegexOptions.IgnoreCase);

        /// <summary>설치 · 업데이트 상태 새로 고침 (winget list + upgrade 각 한 번, 레지스트리 이름 보조)</summary>
        public static string Refresh(CancellationToken ct = default)
        {
            var names = InstalledNames();
            string list = "", up = "";
            bool wg = HasWinget;
            if (wg)
            {
                Run("list --accept-source-agreements --disable-interactivity", out list, 120000, null, ct);
                Run("upgrade --accept-source-agreements --disable-interactivity", out up, 120000, null, ct);
            }
            foreach (var a in All)
            {
                var rx = new Regex(a.Match, RegexOptions.IgnoreCase);
                var hit = names.FirstOrDefault(n => rx.IsMatch(n.name));
                a.Installed = (wg && HasId(list, a.Id)) || hit.name != null;
                a.Version = hit.ver;
                a.Update = a.Installed && wg && HasId(up, a.Id);
            }
            return wg ? null : "winget(앱 설치 관리자)을 찾지 못했습니다.";
        }

        static List<(string name, string ver)> InstalledNames()
        {
            var res = new List<(string, string)>();
            foreach (var (hive, view) in new[] { (RegistryHive.LocalMachine, RegistryView.Registry64), (RegistryHive.LocalMachine, RegistryView.Registry32), (RegistryHive.CurrentUser, RegistryView.Default) })
                try
                {
                    using (var b = RegistryKey.OpenBaseKey(hive, view))
                    using (var k = b.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall"))
                        if (k != null)
                            foreach (var n in k.GetSubKeyNames())
                                using (var s = k.OpenSubKey(n))
                                {
                                    var dn = s?.GetValue("DisplayName") as string;
                                    if (!string.IsNullOrWhiteSpace(dn)) res.Add((dn, s.GetValue("DisplayVersion") as string));
                                }
                }
                catch { }
            return res;
        }

        /// <summary>설치 또는 업데이트 한 개. 결과 글 (null = 성공)</summary>
        public static string Install(AppItem a, Action<string> line, CancellationToken ct)
        {
            string verb = a.Installed ? "upgrade" : "install";
            int code = Run($"{verb} --id {a.Id} --exact --silent --accept-package-agreements --accept-source-agreements --disable-interactivity --source {a.Source}", out var o, 1800000, line, ct);
            if (code == 0) return null;
            uint u = unchecked((uint)code);
            if (u == 0x8A15002B) return null;                 // 이미 최신
            if (u == 0x8A150061 || u == 0x8A15010D) return null; // 이미 설치됨
            if (u == 0x8A150014) return "패키지를 찾지 못했습니다";
            if (u == 0x8A150011 || u == 0x8A15000F) return "네트워크 · 원본 오류";
            if (code == -2) return "취소 · 시간 초과";
            string last = o.Split('\n').Select(Clean).Where(x => x.Length > 0).LastOrDefault() ?? "";
            return "실패 (0x" + u.ToString("X8") + ") " + last;
        }

        /// <summary>winget 이 없을 때: 앱 설치 관리자(App Installer) 최신판을 GitHub 에서 받아 설치</summary>
        public static async Task<string> InstallWingetAsync(IProgress<double> prog, CancellationToken ct)
        {
            var r = await Updater.LatestAsync("microsoft/winget-cli", null);
            var asset = r.Assets.FirstOrDefault(x => x.Key.EndsWith(".msixbundle", StringComparison.OrdinalIgnoreCase));
            if (asset.Value == null) return "winget 릴리스를 찾지 못했습니다. Microsoft Store 에서 '앱 설치 관리자' 를 업데이트하세요.";
            Directory.CreateDirectory(Updater.TempDir);
            r.Info.TryGetValue(asset.Key, out var inf); string f = await Updater.DownloadAsync(asset.Value, Path.Combine(Updater.TempDir, asset.Key), inf.Key, prog, ct, inf.Value);
            int code = Kit.Run("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -Command \"Add-AppxPackage -Path '" + (f ?? "").Replace("'", "''") + "'\"", out var o, 600000);
            return code == 0 ? null : "설치 실패: " + o.Trim();
        }
    }
}
