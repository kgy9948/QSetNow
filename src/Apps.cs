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
        public bool Popular;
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
            new AppItem("메신저", "Telegram.TelegramDesktop", "Telegram", "빠르고 가벼운 메신저", "Telegram Desktop|Telegram"),
            new AppItem("메신저", "XPFCC4CD725961", "LINE", "일본 · 동남아 대표 메신저 (Microsoft Store)", "^LINE( Desktop)?$") { Source = "msstore" },
            new AppItem("메신저", "SlackTechnologies.Slack", "Slack", "업무용 메신저"),
            new AppItem("메신저", "Zoom.Zoom", "Zoom", "화상 회의", "Zoom Workplace|Zoom"),
            new AppItem("게임", "Valve.Steam", "Steam", "PC 게임 스토어 · 런처", popular: true),
            new AppItem("게임", "EpicGames.EpicGamesLauncher", "Epic Games", "에픽게임즈 런처 (무료 게임)", "Epic Games Launcher", true),
            new AppItem("게임", "Blizzard.BattleNet", "Battle.net", "블리자드 게임 런처", "Battle\\.net"),
            new AppItem("게임", "ElectronicArts.EADesktop", "EA app", "EA 게임 런처", "^EA app|EA Desktop"),
            new AppItem("게임", "Ubisoft.Connect", "Ubisoft Connect", "유비소프트 게임 런처"),
            new AppItem("브라우저", "Google.Chrome", "Chrome", "구글 크롬", "Google Chrome", true),
            new AppItem("브라우저", "NAVER.Whale", "Whale", "네이버 웨일", "Naver Whale|Whale"),
            new AppItem("브라우저", "Mozilla.Firefox", "Firefox", "모질라 파이어폭스", "Mozilla Firefox"),
            new AppItem("브라우저", "Brave.Brave", "Brave", "광고 차단 브라우저", "^Brave"),
            new AppItem("유틸리티", "Bandisoft.Bandizip", "반디집", "압축 프로그램", "Bandizip|반디집"),
            new AppItem("유틸리티", "7zip.7zip", "7-Zip", "오픈소스 압축 프로그램", "^7-Zip", true),
            new AppItem("유틸리티", "Microsoft.PowerToys", "PowerToys", "Windows 고급 도구 모음", "PowerToys"),
            new AppItem("유틸리티", "voidtools.Everything", "Everything", "파일 이름 즉시 검색", "^Everything"),
            new AppItem("유틸리티", "ShareX.ShareX", "ShareX", "화면 캡처 · 녹화"),
            new AppItem("유틸리티", "Notepad++.Notepad++", "Notepad++", "가벼운 텍스트 편집기", "Notepad\\+\\+"),
            new AppItem("유틸리티", "Microsoft.WindowsTerminal", "Windows Terminal", "탭 · 테마 지원 터미널"),
            new AppItem("미디어", "Daum.PotPlayer", "팟플레이어", "동영상 플레이어", "PotPlayer|팟플레이어", true),
            new AppItem("미디어", "VideoLAN.VLC", "VLC", "만능 미디어 플레이어", "VLC media player"),
            new AppItem("미디어", "Spotify.Spotify", "Spotify", "음악 스트리밍"),
            new AppItem("미디어", "OBSProject.OBSStudio", "OBS Studio", "방송 · 녹화"),
            new AppItem("문서", "Adobe.Acrobat.Reader.64-bit", "Adobe Acrobat Reader", "PDF 보기", "Adobe Acrobat"),
            new AppItem("문서", "TheDocumentFoundation.LibreOffice", "LibreOffice", "무료 오피스 (한글 · 워드 · 엑셀 파일 열기)", "LibreOffice"),
            new AppItem("개발", "Microsoft.VisualStudioCode", "VS Code", "코드 편집기", "Microsoft Visual Studio Code|Visual Studio Code"),
            new AppItem("개발", "Git.Git", "Git", "버전 관리", "^Git( version|$)"),
            new AppItem("개발", "Python.Python.3.13", "Python 3.13", "파이썬", "Python 3\\.13"),
            new AppItem("개발", "OpenJS.NodeJS.LTS", "Node.js LTS", "자바스크립트 런타임", "^Node\\.js"),
            new AppItem("런타임", "Microsoft.VCRedist.2015+.x64", "Visual C++ 재배포 패키지 (x64)", "대부분의 게임 · 프로그램이 필요로 함", "Visual C\\+\\+ 20(15|17|19|22).*x64|Visual C\\+\\+ v14.*x64", true),
            new AppItem("런타임", "Microsoft.VCRedist.2015+.x86", "Visual C++ 재배포 패키지 (x86)", "32비트 게임 · 프로그램용", "Visual C\\+\\+ 20(15|17|19|22).*x86|Visual C\\+\\+ v14.*x86", true),
            new AppItem("런타임", "Microsoft.DotNet.DesktopRuntime.8", ".NET 데스크톱 런타임 8", ".NET 으로 만든 프로그램용", "Desktop Runtime - 8\\."),
            new AppItem("런타임", "Microsoft.DirectX", "DirectX (June 2010)", "옛 게임이 쓰는 DirectX 9 구성 요소", "^DirectX"),
            new AppItem("런타임", "EclipseAdoptium.Temurin.21.JRE", "Java 21 (Temurin JRE)", "마인크래프트 서버 · 자바 프로그램", "Temurin.*21"),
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
            string f = await Updater.DownloadAsync(asset.Value, Path.Combine(Updater.TempDir, asset.Key), 0, prog, ct);
            int code = Kit.Run("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -Command \"Add-AppxPackage -Path '" + (f ?? "").Replace("'", "''") + "'\"", out var o, 600000);
            return code == 0 ? null : "설치 실패: " + o.Trim();
        }
    }
}
