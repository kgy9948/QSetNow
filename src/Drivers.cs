// 드라이버: Windows 업데이트의 드라이버(WUA COM) 검색 · 설치 + 문제 있는 장치 + 그래픽 카드 제조사 안내 + 시스템 요약
using System;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using System.Threading;
using Microsoft.Win32;
using NowKit;

namespace QSetNow
{
    public sealed class DriverUpdate { public string Title, Class, Provider, Model; public DateTime? Date; public long Size; public object Raw; public bool Selected = true, Optional; }
    public sealed class BadDevice { public string Name, Id, Class; public int Code; }
    public sealed class Gpu { public string Name, Vendor, Version; public DateTime? Date; }

    public static class Drivers
    {
        static T V<T>(ManagementBaseObject o, string p, T def = default) { try { var v = o[p]; return v == null ? def : (T)Convert.ChangeType(v, typeof(T)); } catch { return def; } }
        static DateTime? Cim(string s) { try { return string.IsNullOrEmpty(s) ? (DateTime?)null : ManagementDateTimeConverter.ToDateTime(s); } catch { return null; } }
        static List<ManagementBaseObject> Q(string wql) { try { using (var s = new ManagementObjectSearcher(wql)) return s.Get().Cast<ManagementBaseObject>().ToList(); } catch { return new List<ManagementBaseObject>(); } }

        public static List<Gpu> Gpus() => Q("SELECT Name, AdapterCompatibility, DriverVersion, DriverDate, PNPDeviceID FROM Win32_VideoController")
            .Where(o => (V<string>(o, "PNPDeviceID") ?? "").StartsWith("PCI", StringComparison.OrdinalIgnoreCase))
            .Select(o => new Gpu { Name = V<string>(o, "Name"), Vendor = VendorOf(V<string>(o, "Name") + " " + V<string>(o, "AdapterCompatibility")), Version = V<string>(o, "DriverVersion"), Date = Cim(V<string>(o, "DriverDate")) }).ToList();

        public static string VendorOf(string s)
        {
            s = (s ?? "").ToLowerInvariant();
            return s.Contains("nvidia") ? "nvidia" : s.Contains("amd") || s.Contains("radeon") || s.Contains("advanced micro") ? "amd" : s.Contains("intel") ? "intel" : "";
        }

        /// <summary>제조사 드라이버 받는 곳 (공식)</summary>
        public static (string label, string url, string winget) VendorTool(string vendor)
        {
            switch (vendor)
            {
                case "nvidia": return ("NVIDIA 앱 (드라이버 자동 업데이트)", "https://www.nvidia.com/ko-kr/software/nvidia-app/", null);
                case "amd": return ("AMD Software: Adrenalin Edition", "https://www.amd.com/ko/support/download/drivers.html", null);
                case "intel": return ("Intel 드라이버 및 지원 도우미", "https://www.intel.co.kr/content/www/kr/ko/support/detect.html", "Intel.IntelDriverAndSupportAssistant");
                default: return (null, null, null);
            }
        }

        public static List<BadDevice> Problems() => Q("SELECT Name, DeviceID, PNPClass, ConfigManagerErrorCode FROM Win32_PnPEntity WHERE ConfigManagerErrorCode <> 0")
            .Select(o => new BadDevice { Name = V<string>(o, "Name") ?? V<string>(o, "DeviceID"), Id = V<string>(o, "DeviceID"), Class = V<string>(o, "PNPClass"), Code = V<int>(o, "ConfigManagerErrorCode") })
            .Where(d => d.Code != 22 /*사용 안 함*/ && d.Code != 45 /*연결 안 됨*/).ToList();

        public static string CodeText(int c)
        {
            switch (c)
            {
                case 1: case 18: return "드라이버 다시 설치 필요";
                case 3: return "드라이버 손상 · 메모리 부족";
                case 10: return "장치를 시작할 수 없음";
                case 12: return "리소스 충돌";
                case 28: return "드라이버가 설치되지 않음";
                case 31: return "드라이버를 불러오지 못함";
                case 39: case 41: return "드라이버 손상 · 누락";
                case 43: return "장치가 문제를 보고함";
                case 52: return "서명 확인 실패";
                default: return "문제 코드 " + c;
            }
        }

        // ── Windows 업데이트 드라이버 ──
        /// <summary>설치 안 된 드라이버 업데이트 검색 (Windows Update 서버). 몇십 초 걸릴 수 있음</summary>
        public static List<DriverUpdate> Search(CancellationToken ct)
        {
            var res = new List<DriverUpdate>();
            dynamic session = Activator.CreateInstance(Type.GetTypeFromProgID("Microsoft.Update.Session"));
            session.ClientApplicationID = "QuickSup";
            dynamic searcher = session.CreateUpdateSearcher();
            searcher.ServerSelection = 2; // Windows Update
            searcher.Online = true;
            dynamic r = searcher.Search("IsInstalled=0 and Type='Driver' and IsHidden=0");
            ct.ThrowIfCancellationRequested();
            foreach (dynamic u in r.Updates)
            {
                DateTime? d = null; try { d = (DateTime)u.DriverVerDate; } catch { }
                long size = 0; try { size = (long)(decimal)u.MaxDownloadSize; } catch { }
                res.Add(new DriverUpdate { Title = u.Title, Class = Safe(() => (string)u.DriverClass), Provider = Safe(() => (string)u.DriverProvider), Model = Safe(() => (string)u.DriverModel), Date = d, Size = size, Raw = u });
            }
            return res;
        }
        static string Safe(Func<string> f) { try { return f() ?? ""; } catch { return ""; } }

        /// <summary>고른 드라이버 · 업데이트 받기 + 설치. (설치한 수, 다시 시작 필요)</summary>
        public static (int ok, bool reboot, string error) Install(List<DriverUpdate> list, Action<double, string> prog, CancellationToken ct, string dlMsg = "드라이버 받는 중…", string insMsg = "드라이버 설치 중…")
        {
            if (list.Count == 0) return (0, false, null);
            dynamic session = Activator.CreateInstance(Type.GetTypeFromProgID("Microsoft.Update.Session"));
            session.ClientApplicationID = "QuickSup";
            dynamic coll = Activator.CreateInstance(Type.GetTypeFromProgID("Microsoft.Update.UpdateColl"));
            foreach (var d in list) { dynamic u = d.Raw; try { if (!(bool)u.EulaAccepted) u.AcceptEula(); } catch { } coll.Add(u); }
            prog(0.05, dlMsg);
            dynamic dl = session.CreateUpdateDownloader(); dl.Updates = coll;
            dl.Download();
            ct.ThrowIfCancellationRequested();
            prog(0.5, insMsg);
            dynamic ins = session.CreateUpdateInstaller(); ins.Updates = coll;
            dynamic res = ins.Install();
            int ok = 0;
            for (int i = 0; i < list.Count; i++) { try { int rc = res.GetUpdateResult(i).ResultCode; if (rc == 2 || rc == 3) ok++; } catch { } }
            bool reboot = false; try { reboot = (bool)res.RebootRequired; } catch { }
            prog(1, null);
            return (ok, reboot, ok == 0 ? "설치하지 못했습니다 (결과 코드 " + (int)res.ResultCode + ")" : null);
        }

        // ── 시스템 요약 ──
        public static List<(string k, string v)> Summary()
        {
            var r = new List<(string, string)>();
            var os = Q("SELECT Caption, BuildNumber FROM Win32_OperatingSystem").FirstOrDefault();
            string disp = null, ubr = null;
            try { using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion")) { disp = k?.GetValue("DisplayVersion") as string; ubr = k?.GetValue("UBR")?.ToString(); } } catch { }
            if (os != null) r.Add(("Windows", (V<string>(os, "Caption") ?? "").Replace("Microsoft ", "") + (disp != null ? " " + disp : "") + " (" + V<string>(os, "BuildNumber") + (ubr != null ? "." + ubr : "") + ")"));
            var cpu = Q("SELECT Name, NumberOfCores, NumberOfLogicalProcessors FROM Win32_Processor").FirstOrDefault();
            if (cpu != null) r.Add(("CPU", (V<string>(cpu, "Name") ?? "").Trim() + " · " + V<int>(cpu, "NumberOfCores") + "C/" + V<int>(cpu, "NumberOfLogicalProcessors") + "T"));
            foreach (var g in Gpus()) r.Add(("GPU", g.Name + (g.Version != null ? " · " + g.Version : "") + (g.Date.HasValue ? " (" + g.Date.Value.ToString("yyyy-MM-dd") + ")" : "")));
            var cs = Q("SELECT TotalPhysicalMemory FROM Win32_ComputerSystem").FirstOrDefault();
            if (cs != null) r.Add(("RAM", Kit.Size(V<long>(cs, "TotalPhysicalMemory"))));
            var bb = Q("SELECT Manufacturer, Product FROM Win32_BaseBoard").FirstOrDefault();
            if (bb != null) r.Add(("메인보드", (V<string>(bb, "Manufacturer") ?? "").Trim() + " " + (V<string>(bb, "Product") ?? "").Trim()));
            foreach (var d in System.IO.DriveInfo.GetDrives().Where(d => d.DriveType == System.IO.DriveType.Fixed && d.IsReady))
                r.Add(("드라이브 " + d.Name.TrimEnd('\\'), Kit.Size(d.AvailableFreeSpace) + " 남음 / " + Kit.Size(d.TotalSize)));
            if (WinUpdates.RebootPending) r.Add(("다시 시작", "필요 — 설치한 업데이트를 마무리하려면 PC 를 다시 시작하세요"));
            return r;
        }
        public static string Board()
        {
            var bb = Q("SELECT Manufacturer, Product FROM Win32_BaseBoard").FirstOrDefault();
            return bb == null ? null : ((V<string>(bb, "Manufacturer") ?? "").Trim() + " " + (V<string>(bb, "Product") ?? "").Trim()).Trim();
        }
    }
}
