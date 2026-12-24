// 1.3.0 에서 더한 것: winget 전체 검색 · 직접 추가한 프로그램, 설치 프로필(내보내기 · 가져오기), Windows 업데이트(품질 · 보안), 다시 시작 대기 확인
// + 실험실(Labs): 동시 설치 · 모두 업데이트 · 새 바탕 화면 바로 가기 정리 · DNS 속도 측정
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32;
using NowKit;

namespace QSetNow
{
    // ═══════════ winget 표 읽기 · 검색 · 직접 추가 ═══════════
    public static class WingetTable
    {
        /// <summary>콘솔 칸 너비 (한글 · 한자 · 전각은 2칸) — winget 은 칸 너비로 열을 맞춤</summary>
        static int W(char c) => c >= 0x1100 && (c <= 0x115F || (c >= 0x2E80 && c <= 0xA4CF) || (c >= 0xAC00 && c <= 0xD7A3) || (c >= 0xF900 && c <= 0xFAFF) || (c >= 0xFE30 && c <= 0xFE4F) || (c >= 0xFF00 && c <= 0xFF60) || (c >= 0xFFE0 && c <= 0xFFE6)) ? 2 : 1;
        static string Cut(string line, int from, int to)
        {
            var sb = new StringBuilder(); int col = 0;
            foreach (var c in line) { if (col >= from && (to < 0 || col < to)) sb.Append(c); col += W(c); }
            return sb.ToString().Trim();
        }

        /// <summary>winget list · search · upgrade 의 표를 행마다 열 배열로 (머리줄은 언어와 상관없이 '----' 줄 바로 위)</summary>
        public static List<string[]> Parse(string output)
        {
            var res = new List<string[]>();
            var lines = (output ?? "").Split('\n').Select(l => { l = l.TrimEnd('\r'); int i = Math.Max(l.LastIndexOf('\r'), l.LastIndexOf('\b')); return i >= 0 ? l.Substring(i + 1) : l; }).ToList();   // 진행 표시(\r)로 덮어쓴 앞부분은 버림
            int dash = lines.FindIndex(l => l.Trim().Length > 10 && l.Trim().All(c => c == '-'));
            if (dash < 1) return res;
            string head = lines[dash - 1];
            // 열 시작 = 칸 위치 (빈칸 다음 글자)
            var starts = new List<int>(); int col = 0; char prev = ' ';
            foreach (var c in head) { if (c != ' ' && prev == ' ') starts.Add(col); col += W(c); prev = c; }
            if (starts.Count < 2) return res;
            for (int i = dash + 1; i < lines.Count; i++)
            {
                var l = lines[i];
                if (l.Trim().Length == 0) { if (res.Count > 0) break; continue; }   // 표 끝 (뒤의 '명시적 대상 지정' 표 · 안내 글은 읽지 않음)
                if (!l.Contains("  ") && Regex.IsMatch(l, @"^\d+\s")) break;   // '업그레이드 3개 사용 가능' 같은 꼬리 줄
                var cells = new string[starts.Count];
                for (int k = 0; k < starts.Count; k++) cells[k] = Cut(l, starts[k], k + 1 < starts.Count ? starts[k + 1] : -1);
                if (cells[0].Length == 0 && cells[1].Length == 0) continue;
                res.Add(cells);
            }
            return res;
        }

        /// <summary>올바른 winget ID 인지 (잘린 ID · 빈칸 섞인 것 제외)</summary>
        public static bool IsId(string id) => !string.IsNullOrEmpty(id) && !id.Contains("…") && Regex.IsMatch(id, @"^[A-Za-z0-9][\w\-\+\.]*$");

        public sealed class Found { public string Name, Id, Version, Source; }

        /// <summary>winget 저장소에서 찾기 (설치하지 않음)</summary>
        public static List<Found> Search(string query, out string err, CancellationToken ct = default)
        {
            err = null;
            var q = (query ?? "").Trim().Replace("\"", "");
            if (q.Length < 2) { err = "두 글자 이상 입력하세요."; return new List<Found>(); }
            int code = Apps.Run("search \"" + q + "\" --source winget --accept-source-agreements --disable-interactivity", out var o, 120000, null, ct);
            var rows = Parse(o);
            var r = rows.Where(c => c.Length >= 3 && IsId(c[1])).Select(c => new Found { Name = c[0], Id = c[1], Version = c[2], Source = "winget" }).ToList();
            if (r.Count == 0) err = code == -2 ? "취소 · 시간 초과" : "찾은 프로그램이 없습니다.";
            return r;
        }

        /// <summary>winget 이 업데이트를 아는 모든 프로그램 (이름, ID, 지금 버전, 새 버전)</summary>
        public static List<string[]> Upgradable(CancellationToken ct = default)
        {
            Apps.Run("upgrade --accept-source-agreements --disable-interactivity", out var o, 180000, null, ct);
            return Parse(o).Where(c => c.Length >= 4 && IsId(c[1])).ToList();
        }
    }

    /// <summary>사용자가 winget 에서 찾아 '직접 추가' 한 프로그램 (설정 apps.custom = "id\tname" 줄)</summary>
    public static class CustomApps
    {
        public const string Cat = "직접 추가";
        public static void Load()
        {
            foreach (var line in Kit.Get("apps.custom", "").Split('\n'))
            {
                var p = line.Split('\t');
                if (p.Length >= 2 && WingetTable.IsId(p[0])) AddItem(p[0], p[1]);
            }
        }
        static AppItem AddItem(string id, string name)
        {
            var hit = Apps.All.FirstOrDefault(a => string.Equals(a.Id, id, StringComparison.OrdinalIgnoreCase));
            if (hit != null) return hit;
            var a = new AppItem(Cat, id, name, "winget: " + id, "^" + Regex.Escape(name.TrimEnd('…')));
            Apps.All.Add(a);
            return a;
        }
        static void Save() => Kit.Set("apps.custom", string.Join("\n", Apps.All.Where(a => a.Cat == Cat).Select(a => a.Id + "\t" + a.Name.Replace("\t", " ").Replace("\n", " "))));
        public static AppItem Add(string id, string name) { var a = AddItem(id, string.IsNullOrWhiteSpace(name) ? id : name.Trim()); Save(); return a; }
        public static void Remove(AppItem a) { if (a.Cat != Cat) return; Apps.All.Remove(a); Save(); }
    }

    // ═══════════ 설치 프로필 (다른 PC 에 같은 구성) ═══════════
    public sealed class SetupProfile
    {
        public List<string> Apps = new List<string>(), Tweaks = new List<string>(), Policies = new List<string>();
        public List<(string id, string name)> Custom = new List<(string, string)>();
        public string Pc, Created;

        public string ToJson() => MiniJson.Write(MiniJson.O(
            "app", "QuickSup", "kind", "profile", "format", 1.0, "version", Kit.Version, "created", Created ?? DateTime.Now.ToString("yyyy-MM-dd HH:mm"), "pc", Pc ?? "",
            "apps", Apps.Cast<object>().ToList(), "tweaks", Tweaks.Cast<object>().ToList(), "policies", Policies.Cast<object>().ToList(),
            "custom", Custom.Select(c => (object)MiniJson.O("id", c.id, "name", c.name)).ToList()));

        public static SetupProfile FromJson(string json)
        {
            var o = MiniJson.Obj(MiniJson.Parse(json));
            if (o == null || (MiniJson.Str(o, "app") != "QuickSup" && MiniJson.Str(o, "app") != "QSetNow") || MiniJson.Str(o, "kind") != "profile") throw new InvalidDataException(I18n.T("QuickSup 프로필 파일이 아닙니다."));
            List<string> L(string k) => (MiniJson.Arr(MiniJson.Get(o, k)) ?? new List<object>()).OfType<string>().Where(s => s.Length > 0 && s.Length < 200).Distinct().ToList();
            var p = new SetupProfile { Apps = L("apps"), Tweaks = L("tweaks"), Policies = L("policies"), Pc = MiniJson.Str(o, "pc"), Created = MiniJson.Str(o, "created") };
            foreach (var c in MiniJson.Arr(MiniJson.Get(o, "custom")) ?? new List<object>())
            {
                var id = MiniJson.Str(c, "id"); if (!WingetTable.IsId(id)) continue;
                p.Custom.Add((id, MiniJson.Str(c, "name") ?? id));
            }
            return p;
        }

        /// <summary>이 PC 그대로: 설치된 프로그램(목록에 있는 것) + 적용된 최적화 · 고급 정책. Apps.Refresh 를 먼저 해 둘 것</summary>
        public static SetupProfile FromThisPc()
        {
            bool On(Tweak t) { try { return t.IsOn; } catch { return false; } }
            var p = new SetupProfile { Pc = Environment.MachineName };
            p.Apps = QSetNow.Apps.All.Where(a => a.Installed).Select(a => a.Id).ToList();
            p.Custom = QSetNow.Apps.All.Where(a => a.Installed && a.Cat == CustomApps.Cat).Select(a => (a.Id, a.Name)).ToList();
            p.Tweaks = QSetNow.Tweaks.All.Where(On).Select(t => t.Id).ToList();
            p.Policies = Adv.Policies.Where(On).Select(t => t.Id).ToList();
            return p;
        }

        public string Summary() => I18n.F("프로그램 {0}개 · 최적화 {1}개 · 고급 정책 {2}개", Apps.Count, Tweaks.Count, Policies.Count) + (string.IsNullOrEmpty(Pc) ? "" : "  ·  " + Pc) + (string.IsNullOrEmpty(Created) ? "" : "  ·  " + Created);
    }

    // ═══════════ Windows 업데이트 (품질 · 보안 · 기능 업데이트, 드라이버 제외) ═══════════
    public static class WinUpdates
    {
        /// <summary>설치 안 된 소프트웨어 업데이트 (Windows Update 서버, 몇십 초 ~ 몇 분). Raw 는 IUpdate</summary>
        public static List<DriverUpdate> Search(CancellationToken ct)
        {
            var res = new List<DriverUpdate>();
            dynamic session = Activator.CreateInstance(Type.GetTypeFromProgID("Microsoft.Update.Session"));
            session.ClientApplicationID = "QuickSup";
            dynamic searcher = session.CreateUpdateSearcher();
            searcher.Online = true;
            dynamic r = searcher.Search("IsInstalled=0 and Type='Software' and IsHidden=0");
            ct.ThrowIfCancellationRequested();
            foreach (dynamic u in r.Updates)
            {
                long size = 0; try { size = (long)(decimal)u.MaxDownloadSize; } catch { }
                string cls = ""; try { foreach (dynamic c in u.Categories) { cls = (string)c.Name; break; } } catch { }
                bool optional = false; try { optional = !(bool)u.AutoSelectOnWebSites; } catch { }
                res.Add(new DriverUpdate { Title = (string)u.Title, Class = cls, Size = size, Raw = u, Selected = !optional, Optional = optional });
            }
            return res.OrderBy(x => x.Optional).ToList();
        }

        /// <summary>Windows 가 다시 시작을 기다리는지 (업데이트 · 구성 요소 설치 뒤)</summary>
        public static bool RebootPending
        {
            get
            {
                foreach (var k in new[] { @"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired", @"SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\RebootPending" })
                    try { using (var b = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64)) using (var x = b.OpenSubKey(k)) if (x != null) return true; } catch { }
                return false;
            }
        }
    }

    // ═══════════ 실험실 (Labs) ═══════════
    public static partial class Labs
    {
        static bool On(string k) => Kit.GetBool(k, false) || (DevShot.On && Environment.GetEnvironmentVariable("QSET_LABS") == "1");   // 스크린샷용
        public static bool Parallel => On("lab.parallel");
        public static bool UpgradeAll => On("lab.upgradeall");
        public static bool Shortcuts => On("lab.shortcuts");
        public static bool Dns => On("lab.dns");

        // ── 새 바탕 화면 바로 가기 정리 ──
        public static string[] DesktopDirs => new[] { Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory) }.Where(d => !string.IsNullOrEmpty(d)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

        /// <summary>바로 가기(.lnk · .url) 목록</summary>
        public static HashSet<string> Snapshot(IEnumerable<string> dirs)
        {
            var r = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var d in dirs)
                try { if (Directory.Exists(d)) foreach (var f in Directory.GetFiles(d)) if (f.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".url", StringComparison.OrdinalIgnoreCase)) r.Add(f); } catch { }
            return r;
        }

        /// <summary>snapshot 뒤에 새로 생긴 바로 가기만 휴지통으로 (지운 파일 이름 목록)</summary>
        public static List<string> CleanNew(HashSet<string> before, IEnumerable<string> dirs, DateTime since)
        {
            var done = new List<string>();
            foreach (var f in Snapshot(dirs))
            {
                if (before.Contains(f)) continue;
                try
                {
                    if (File.GetCreationTime(f) < since.AddSeconds(-5)) continue;   // 설치 전부터 있던 것 (안전 장치)
                    Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(f, Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs, Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
                    done.Add(Path.GetFileNameWithoutExtension(f));
                    Kit.Log("새 바탕 화면 바로 가기를 휴지통으로: " + f);
                }
                catch (Exception ex) { Kit.Log("바로 가기 정리 실패 " + f + ": " + ex.Message); }
            }
            return done;
        }

        // ── DNS 속도 ──
        public static readonly (string name, string a, string b)[] DnsList =
        {
            ("Cloudflare", "1.1.1.1", "1.0.0.1"),
            ("Google", "8.8.8.8", "8.8.4.4"),
            ("Quad9", "9.9.9.9", "149.112.112.112"),
            ("AdGuard (광고 차단)", "94.140.14.14", "94.140.15.15"),
            ("KT", "168.126.63.1", "168.126.63.2"),
            ("SK브로드밴드", "210.220.163.82", "219.250.36.130"),
            ("LG U+", "164.124.101.2", "203.248.252.2"),
        };
        static readonly string[] Probe = { "naver.com", "google.com", "youtube.com", "microsoft.com", "github.com" };

        /// <summary>A 레코드 질의 한 번의 왕복 시간 (ms, 실패 = -1)</summary>
        public static int QueryMs(string server, string host, int timeout = 1500)
        {
            try
            {
                var id = (ushort)new Random(Guid.NewGuid().GetHashCode()).Next(1, 65535);
                var q = new List<byte> { (byte)(id >> 8), (byte)id, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0 };
                foreach (var part in host.Split('.')) { q.Add((byte)part.Length); q.AddRange(Encoding.ASCII.GetBytes(part)); }
                q.AddRange(new byte[] { 0, 0, 1, 0, 1 });
                using (var u = new UdpClient(AddressFamily.InterNetwork))
                {
                    u.Client.ReceiveTimeout = timeout;
                    var ep = new IPEndPoint(IPAddress.Parse(server), 53);
                    var sw = Stopwatch.StartNew();
                    u.Send(q.ToArray(), q.Count, ep);
                    IPEndPoint from = null;
                    var r = u.Receive(ref from);
                    sw.Stop();
                    return r.Length >= 12 && r[0] == q[0] && r[1] == q[1] && (r[3] & 0x0F) == 0 ? (int)sw.ElapsedMilliseconds : -1;
                }
            }
            catch { return -1; }
        }

        /// <summary>서버 하나의 중간값 (ms, 실패 = -1)</summary>
        public static int Bench(string server)
        {
            var t = Probe.Select(h => QueryMs(server, h)).ToList();
            var ok = t.Where(x => x >= 0).OrderBy(x => x).ToList();
            return ok.Count < 3 ? -1 : ok[ok.Count / 2];
        }

        /// <summary>지금 쓰는 DNS (IPv4, 연결된 어댑터)</summary>
        public static List<string> CurrentDns()
        {
            var r = new List<string>();
            foreach (var n in ActiveNics())
                foreach (var d in n.GetIPProperties().DnsAddresses)
                    if (d.AddressFamily == AddressFamily.InterNetwork && !r.Contains(d.ToString())) r.Add(d.ToString());
            return r;
        }

        static IEnumerable<NetworkInterface> ActiveNics() => NetworkInterface.GetAllNetworkInterfaces().Where(n =>
            n.OperationalStatus == OperationalStatus.Up && (n.NetworkInterfaceType == NetworkInterfaceType.Ethernet || n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 || n.NetworkInterfaceType == NetworkInterfaceType.GigabitEthernet)
            && n.GetIPProperties().GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any)));

        public static bool DnsHasBackup => Kit.Get("lab.dns.backup", "").Length > 0;

        static string Ps(string cmd) { int c = Kit.Run("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -Command \"" + cmd.Replace("\"", "\\\"") + "\"", out var o, 60000); return c == 0 ? null : (o ?? "").Trim(); }

        /// <summary>연결된 어댑터의 IPv4 DNS 를 바꿈 (처음 바꿀 때 원래 값 저장). null = 성공</summary>
        public static string SetDns(string a, string b)
        {
            if (!IPAddress.TryParse(a, out _) || !IPAddress.TryParse(b, out _)) return "주소가 올바르지 않습니다.";
            var nics = ActiveNics().ToList();
            if (nics.Count == 0) return "연결된 네트워크 어댑터를 찾지 못했습니다.";
            if (!DnsHasBackup)
            {
                var bk = new List<string>();
                foreach (var n in nics)
                {
                    string ns = "";
                    try { using (var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces\" + n.Id)) ns = (k?.GetValue("NameServer") as string ?? "").Trim(); } catch { }
                    bk.Add(n.GetIPProperties().GetIPv4Properties().Index + "|" + ns);
                }
                Kit.Set("lab.dns.backup", string.Join(";", bk));
            }
            foreach (var n in nics)
            {
                var err = Ps("Set-DnsClientServerAddress -InterfaceIndex " + n.GetIPProperties().GetIPv4Properties().Index + " -ServerAddresses ('" + a + "','" + b + "')");
                if (err != null) return n.Name + ": " + err;
            }
            Ps("Clear-DnsClientCache");
            Kit.Log("DNS 바꿈: " + a + ", " + b);
            return null;
        }

        /// <summary>저장해 둔 원래 DNS 로 (자동이었으면 자동으로). null = 성공</summary>
        public static string RestoreDns()
        {
            var bk = Kit.Get("lab.dns.backup", "");
            if (bk.Length == 0) return "되돌릴 값이 없습니다.";
            foreach (var e in bk.Split(';'))
            {
                var p = e.Split('|'); if (p.Length < 2 || !int.TryParse(p[0], out var idx)) continue;
                var servers = p[1].Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries).Where(s => IPAddress.TryParse(s, out _)).ToList();
                var err = Ps("Set-DnsClientServerAddress -InterfaceIndex " + idx + (servers.Count == 0 ? " -ResetServerAddresses" : " -ServerAddresses (" + string.Join(",", servers.Select(s => "'" + s + "'")) + ")"));
                if (err != null && !err.Contains("No MSFT_NetIPInterface")) return err;
            }
            Ps("Clear-DnsClientCache");
            Kit.Set("lab.dns.backup", null);
            Kit.Log("DNS 되돌림");
            return null;
        }
    }
}
