// Windows 최적화 항목: 대부분 레지스트리 값 하나~몇 개. 적용 전에 원래 값을 백업해 두고 '되돌리기' 로 복원한다.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using NowKit;

namespace QSetNow
{
    public sealed class RegVal
    {
        public RegistryHive Hive; public string Key, Name; public object Value; public RegistryValueKind Kind;
        public RegVal(RegistryHive h, string key, string name, object v, RegistryValueKind k = RegistryValueKind.DWord) { Hive = h; Key = key; Name = name; Value = v; Kind = k; }
        public string Id => Hive + "\\" + Key + "\\" + Name;
    }

    public sealed class Tweak
    {
        public string Id, Name, Desc, Cat;
        public string[] Presets = new string[0];   // game · work · office
        public bool Reboot, SignOut;
        public RegVal[] Vals = new RegVal[0];
        public Func<bool> CustomIsOn;
        public Func<string> CustomApply;           // null = 성공
        public Func<string> CustomRevert;
        public bool IsOn => CustomIsOn != null ? CustomIsOn() : Vals.All(Tweaks.Matches);
        public bool HasBackup => Tweaks.Backup.ContainsKey(Id);
    }

    public static class Tweaks
    {
        const RegistryHive CU = RegistryHive.CurrentUser, LM = RegistryHive.LocalMachine, U = RegistryHive.Users;
        const string Adv = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
        const string CDM = @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager";
        const string SysProf = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile";
        static RegVal R(RegistryHive h, string k, string n, object v, RegistryValueKind kind = RegistryValueKind.DWord) => new RegVal(h, k, n, v, kind);
        static string[] P(params string[] p) => p;

        public static readonly List<Tweak> All = new List<Tweak>
        {
            // ── 게임 ──
            new Tweak { Id = "gamemode", Cat = "게임", Name = "게임 모드 켜기", Desc = "게임 중에 백그라운드 작업 · 업데이트를 줄입니다.", Presets = P("game"), Vals = new[] { R(CU, @"Software\Microsoft\GameBar", "AutoGameModeEnabled", 1), R(CU, @"Software\Microsoft\GameBar", "AllowAutoGameMode", 1) } },
            new Tweak { Id = "hags", Cat = "게임", Name = "하드웨어 가속 GPU 예약", Desc = "GPU 가 직접 작업 순서를 관리해 지연을 줄입니다 (지원 GPU · 드라이버 필요).", Presets = P("game"), Reboot = true, Vals = new[] { R(LM, @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode", 2) } },
            new Tweak { Id = "gamedvr", Cat = "게임", Name = "백그라운드 게임 녹화 끄기", Desc = "Xbox Game Bar 의 백그라운드 녹화(Game DVR)를 꺼서 프레임 손실을 막습니다.", Presets = P("game"), Vals = new[] { R(CU, @"System\GameConfigStore", "GameDVR_Enabled", 0), R(CU, @"Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", 0) } },
            new Tweak { Id = "mouseaccel", Cat = "게임", Name = "마우스 가속 끄기", Desc = "'포인터 정확도 향상' 을 꺼서 손 움직임과 커서 이동을 1:1 로 맞춥니다.", Presets = P("game"), Vals = new[] { R(CU, @"Control Panel\Mouse", "MouseSpeed", "0", RegistryValueKind.String), R(CU, @"Control Panel\Mouse", "MouseThreshold1", "0", RegistryValueKind.String), R(CU, @"Control Panel\Mouse", "MouseThreshold2", "0", RegistryValueKind.String) } },
            new Tweak { Id = "gamesched", Cat = "게임", Name = "게임 작업 우선순위 높이기", Desc = "멀티미디어 스케줄러에서 게임의 CPU · GPU 우선순위를 높입니다.", Presets = P("game"), Vals = new[] { R(LM, SysProf + @"\Tasks\Games", "GPU Priority", 8), R(LM, SysProf + @"\Tasks\Games", "Priority", 6), R(LM, SysProf + @"\Tasks\Games", "Scheduling Category", "High", RegistryValueKind.String), R(LM, SysProf, "SystemResponsiveness", 10) } },
            new Tweak { Id = "nettrottle", Cat = "게임", Name = "네트워크 조절 끄기", Desc = "멀티미디어 재생 중 네트워크 처리량을 제한하는 기능을 끕니다.", Presets = P("game"), Vals = new[] { R(LM, SysProf, "NetworkThrottlingIndex", unchecked((int)0xFFFFFFFF)) } },
            new Tweak { Id = "stickykeys", Cat = "게임", Name = "Shift 5번 고정 키 창 끄기", Desc = "게임 중 Shift 를 연타해도 고정 키 창이 뜨지 않게 합니다.", Presets = P("game"), Vals = new[] { R(CU, @"Control Panel\Accessibility\StickyKeys", "Flags", "506", RegistryValueKind.String), R(CU, @"Control Panel\Accessibility\ToggleKeys", "Flags", "58", RegistryValueKind.String), R(CU, @"Control Panel\Accessibility\Keyboard Response", "Flags", "122", RegistryValueKind.String) } },
            new Tweak { Id = "dop2p", Cat = "게임", Name = "업데이트 P2P 공유 끄기", Desc = "배달 최적화로 다른 PC 에 업데이트를 올려 주는 것을 꺼서 대역폭을 아낍니다.", Presets = P("game", "office"), Vals = new[] { R(LM, @"SOFTWARE\Policies\Microsoft\Windows\DeliveryOptimization", "DODownloadMode", 0) } },
            new Tweak { Id = "power", Cat = "게임", Name = "고성능 전원 관리 옵션", Desc = "CPU 가 절전 상태로 덜 내려가 반응이 빨라집니다 (노트북은 배터리가 빨리 닳음).", Presets = P("game"), CustomIsOn = () => Power.ActiveIsHigh(), CustomApply = () => Power.SetHigh(), CustomRevert = () => Power.Restore() },
            // ── 작업 ──
            new Tweak { Id = "ext", Cat = "탐색기", Name = "파일 확장자 보이기", Desc = "'사진.jpg.exe' 같은 위장 파일을 알아보기 쉽게 확장자를 항상 표시합니다.", Presets = P("game", "work", "office"), Vals = new[] { R(CU, Adv, "HideFileExt", 0) } },
            new Tweak { Id = "hidden", Cat = "탐색기", Name = "숨김 파일 보이기", Desc = "AppData 같은 숨김 폴더를 탐색기에서 보여 줍니다.", Presets = P("work"), Vals = new[] { R(CU, Adv, "Hidden", 1) } },
            new Tweak { Id = "thispc", Cat = "탐색기", Name = "탐색기를 '내 PC' 로 열기", Desc = "탐색기를 열면 홈 대신 드라이브 목록이 바로 보입니다.", Presets = P("work", "office"), Vals = new[] { R(CU, Adv, "LaunchTo", 1) } },
            new Tweak { Id = "classicmenu", Cat = "탐색기", Name = "예전 오른쪽 클릭 메뉴 (Windows 11)", Desc = "'더 많은 옵션 표시' 없이 전체 메뉴가 바로 나옵니다.", Presets = P("work"), SignOut = true,
                CustomIsOn = () => { using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32")) return k != null; },
                CustomApply = () => { using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32")) k.SetValue("", ""); Backup["classicmenu"] = "created"; SaveBackup(); return null; },
                CustomRevert = () => { Registry.CurrentUser.DeleteSubKeyTree(@"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}", false); Backup.Remove("classicmenu"); SaveBackup(); return null; } },
            new Tweak { Id = "longpath", Cat = "탐색기", Name = "긴 경로 허용 (260자 넘는 경로)", Desc = "개발 도구 · 깊은 폴더에서 '경로가 너무 깁니다' 오류를 줄입니다.", Presets = P("work"), Vals = new[] { R(LM, @"SYSTEM\CurrentControlSet\Control\FileSystem", "LongPathsEnabled", 1) } },
            new Tweak { Id = "clipboard", Cat = "편의", Name = "클립보드 기록 켜기", Desc = "Win + V 로 최근에 복사한 항목을 다시 붙여 넣습니다.", Presets = P("work", "office"), Vals = new[] { R(CU, @"Software\Microsoft\Clipboard", "EnableClipboardHistory", 1) } },
            new Tweak { Id = "numlock", Cat = "편의", Name = "시작할 때 Num Lock 켜기", Desc = "로그인 화면부터 숫자 키패드가 켜져 있습니다.", Presets = P("office"), Vals = new[] { R(U, @".DEFAULT\Control Panel\Keyboard", "InitialKeyboardIndicators", "2", RegistryValueKind.String) } },
            new Tweak { Id = "startdelay", Cat = "편의", Name = "시작 프로그램 지연 없애기", Desc = "로그인 후 시작 프로그램이 기다리지 않고 바로 실행됩니다.", Presets = P("game", "work"), Vals = new[] { R(CU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Serialize", "StartupDelayInMSec", 0) } },
            new Tweak { Id = "fastboot", Cat = "편의", Name = "빠른 시작 끄기", Desc = "'종료' 가 진짜 종료가 됩니다. 드라이버 · 업데이트 문제와 듀얼 부팅 문제를 줄입니다 (부팅이 조금 느려짐).", Presets = P("work"), Vals = new[] { R(LM, @"SYSTEM\CurrentControlSet\Control\Session Manager\Power", "HiberbootEnabled", 0) } },
            // ── 개인 정보 · 광고 ──
            new Tweak { Id = "websearch", Cat = "개인 정보 · 광고", Name = "시작 메뉴 웹 검색 끄기", Desc = "시작 메뉴 검색에 Bing 웹 결과가 섞이지 않아 검색이 빨라집니다.", Presets = P("game", "work", "office"), SignOut = true, Vals = new[] { R(CU, @"Software\Policies\Microsoft\Windows\Explorer", "DisableSearchBoxSuggestions", 1) } },
            new Tweak { Id = "ads", Cat = "개인 정보 · 광고", Name = "추천 · 광고 끄기", Desc = "시작 메뉴 · 설정 · 잠금 화면의 추천 앱과 '팁', 몰래 설치되는 추천 앱을 끕니다.", Presets = P("game", "work", "office"), Vals = new[] { R(CU, CDM, "SystemPaneSuggestionsEnabled", 0), R(CU, CDM, "SilentInstalledAppsEnabled", 0), R(CU, CDM, "SubscribedContent-338388Enabled", 0), R(CU, CDM, "SubscribedContent-338389Enabled", 0), R(CU, CDM, "SubscribedContent-353694Enabled", 0), R(CU, CDM, "SubscribedContent-353696Enabled", 0), R(CU, Adv, "Start_IrisRecommendations", 0) } },
            new Tweak { Id = "adid", Cat = "개인 정보 · 광고", Name = "광고 ID 끄기", Desc = "앱이 맞춤 광고용 ID 를 쓰지 못하게 합니다.", Presets = P("game", "work", "office"), Vals = new[] { R(CU, @"Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo", "Enabled", 0) } },
            new Tweak { Id = "telemetry", Cat = "개인 정보 · 광고", Name = "진단 데이터 최소화", Desc = "Microsoft 로 보내는 진단 데이터를 '필수' 수준으로 줄입니다.", Presets = P("office"), Vals = new[] { R(LM, @"SOFTWARE\Policies\Microsoft\Windows\DataCollection", "AllowTelemetry", 1) } },
            new Tweak { Id = "visualfx", Cat = "성능", Name = "시각 효과 줄이기", Desc = "창 애니메이션 · 그림자를 줄여 오래된 PC 에서 더 가볍게 느껴집니다.", Presets = P(), SignOut = true, Vals = new[] { R(CU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects", "VisualFXSetting", 2) } },
        };

        public static readonly string[] PresetIds = { "game", "work", "office" };
        public static readonly string[] PresetNames = { "게임", "작업", "사무" };

        // ── 레지스트리 ──
        static RegistryKey Base(RegistryHive h) => RegistryKey.OpenBaseKey(h, RegistryView.Registry64);
        public static object Read(RegVal v) { try { using (var b = Base(v.Hive)) using (var k = b.OpenSubKey(v.Key)) return k?.GetValue(v.Name, null, RegistryValueOptions.DoNotExpandEnvironmentNames); } catch { return null; } }
        public static bool Matches(RegVal v)
        {
            var cur = Read(v);
            if (cur == null) return false;
            if (v.Kind == RegistryValueKind.DWord) { try { return unchecked((int)Convert.ToInt64(cur)) == Convert.ToInt32(v.Value) || Convert.ToInt64(cur) == Convert.ToInt64(v.Value); } catch { return false; } }
            return string.Equals(cur.ToString(), v.Value.ToString(), StringComparison.Ordinal);
        }
        static void Write(RegVal v, object value, RegistryValueKind kind) { using (var b = Base(v.Hive)) using (var k = b.CreateSubKey(v.Key, true)) k.SetValue(v.Name, value, kind); }
        static void Delete(RegVal v) { using (var b = Base(v.Hive)) using (var k = b.OpenSubKey(v.Key, true)) k?.DeleteValue(v.Name, false); }
        static RegistryValueKind KindOf(RegVal v) { try { using (var b = Base(v.Hive)) using (var k = b.OpenSubKey(v.Key)) return k?.GetValueKind(v.Name) ?? v.Kind; } catch { return v.Kind; } }

        // ── 백업 (원래 값) ──
        static string BackupPath => Path.Combine(Kit.DataDir, "tweaks-backup.json");
        public static Dictionary<string, object> Backup = LoadBackup();
        static Dictionary<string, object> LoadBackup() { try { return File.Exists(BackupPath) ? MiniJson.Obj(MiniJson.Parse(File.ReadAllText(BackupPath))) ?? new Dictionary<string, object>() : new Dictionary<string, object>(); } catch { return new Dictionary<string, object>(); } }
        internal static void SaveBackup() { try { Directory.CreateDirectory(Kit.DataDir); File.WriteAllText(BackupPath, MiniJson.Write(Backup)); } catch (Exception ex) { Kit.Log("백업 저장 실패: " + ex.Message); } }

        /// <summary>적용 (원래 값을 처음 한 번만 백업). null = 성공</summary>
        public static string Apply(Tweak t)
        {
            try
            {
                if (t.CustomApply != null) return t.CustomApply();
                if (!Backup.ContainsKey(t.Id))
                {
                    var list = new List<object>();
                    foreach (var v in t.Vals) { var cur = Read(v); list.Add(MiniJson.O("id", v.Id, "exists", cur != null, "kind", cur != null ? KindOf(v).ToString() : "", "value", cur == null ? null : cur is string[] arr ? string.Join("\n", arr) : cur.ToString())); }
                    Backup[t.Id] = list; SaveBackup();
                }
                foreach (var v in t.Vals) Write(v, v.Value, v.Kind);
                Broadcast();
                return null;
            }
            catch (Exception ex) { return ex.Message; }
        }

        /// <summary>되돌리기 (백업이 있을 때만)</summary>
        public static string Revert(Tweak t)
        {
            try
            {
                if (t.CustomRevert != null) return t.CustomRevert();
                if (!(Backup.TryGetValue(t.Id, out var b) && b is List<object> list)) return "백업이 없어 되돌릴 수 없습니다";
                foreach (var v in t.Vals)
                {
                    var e = list.Select(MiniJson.Obj).FirstOrDefault(x => x != null && (x["id"] as string) == v.Id);
                    if (e == null) continue;
                    if (!(e["exists"] is bool ex && ex)) { Delete(v); continue; }
                    var kind = Enum.TryParse<RegistryValueKind>(e["kind"] as string, out var k) ? k : v.Kind;
                    string s = e["value"] as string;
                    object val = kind == RegistryValueKind.DWord ? (object)unchecked((int)long.Parse(s)) : kind == RegistryValueKind.QWord ? (object)long.Parse(s) : kind == RegistryValueKind.MultiString ? (object)s.Split('\n') : s;
                    Write(v, val, kind);
                }
                Backup.Remove(t.Id); SaveBackup();
                Broadcast();
                return null;
            }
            catch (Exception ex) { return ex.Message; }
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessageTimeout(IntPtr h, int msg, IntPtr w, string l, int flags, int timeout, out IntPtr res);
        [DllImport("user32.dll")] static extern bool SystemParametersInfo(int a, int b, int[] c, int d);
        /// <summary>바뀐 설정을 탐색기 · 앱에 알리고, 마우스 가속은 바로 반영</summary>
        static void Broadcast()
        {
            try
            {
                SendMessageTimeout((IntPtr)0xFFFF, 0x1A, IntPtr.Zero, "Environment", 2, 1000, out _);
                SendMessageTimeout((IntPtr)0xFFFF, 0x1A, IntPtr.Zero, "Policy", 2, 1000, out _);
                using (var k = Registry.CurrentUser.OpenSubKey(@"Control Panel\Mouse"))
                {
                    int G(string n, int d) => int.TryParse(k?.GetValue(n) as string, out var v) ? v : d;
                    SystemParametersInfo(0x0004 /*SPI_SETMOUSE*/, 0, new[] { G("MouseThreshold1", 6), G("MouseThreshold2", 10), G("MouseSpeed", 1) }, 2 /*SPIF_SENDCHANGE*/);
                }
            }
            catch { }
        }
    }

    /// <summary>전원 관리 옵션 (powercfg)</summary>
    static class Power
    {
        const string High = "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c", Ultimate = "e9a42b02-d5df-448d-aa00-03f14749eb61";
        static string Active() { Kit.Run("powercfg.exe", "/getactivescheme", out var o, 15000); var m = System.Text.RegularExpressions.Regex.Match(o, @"[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}"); return m.Success ? m.Value : null; }
        static string ListText() { Kit.Run("powercfg.exe", "/list", out var o, 15000); return o; }
        static bool? _high; static DateTime _highAt;
        public static bool ActiveIsHigh()
        {
            if (_high.HasValue && (DateTime.Now - _highAt).TotalSeconds < 20) return _high.Value;
            _highAt = DateTime.Now; return (_high = Calc()).Value;
        }
        static bool Calc()
        {
            var a = Active(); if (a == null) return false;
            if (a == High || a == Ultimate) return true;
            return Tweaks.Backup.ContainsKey("power") && Tweaks.Backup["power"] is string prev && prev != a; // QSetNow 가 만든 고성능 사본
        }
        public static string SetHigh()
        {
            _high = null;
            var cur = Active();
            if (!Tweaks.Backup.ContainsKey("power") && cur != null) { Tweaks.Backup["power"] = cur; Tweaks.SaveBackup(); }
            // 고성능이 숨겨져 있으면(최신 노트북 · 모던 스탠바이) 사본을 만들어 씀
            if (Kit.Run("powercfg.exe", "/setactive " + High, 15000) == 0) return null;
            Kit.Run("powercfg.exe", "/duplicatescheme " + High, out var o, 15000);
            var m = System.Text.RegularExpressions.Regex.Match(o, @"[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}");
            if (m.Success && Kit.Run("powercfg.exe", "/setactive " + m.Value, 15000) == 0) return null;
            return "이 PC 는 고성능 전원 관리 옵션을 쓸 수 없습니다 (모던 스탠바이 기기)";
        }
        public static string Restore()
        {
            _high = null;
            if (!(Tweaks.Backup.TryGetValue("power", out var p) && p is string prev)) return "백업이 없어 되돌릴 수 없습니다";
            Kit.Run("powercfg.exe", "/setactive " + prev, 15000);
            Tweaks.Backup.Remove("power"); Tweaks.SaveBackup();
            return null;
        }
    }
}
