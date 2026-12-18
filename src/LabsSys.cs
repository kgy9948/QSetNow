// 1.4.0 실험실 2차 — 시스템을 건드리는 실험 기능 (켤 때 경고 · 원래 값 백업 · 끄면 정확히 복원 · 모두 되돌리기)
//   🧪 숨겨진 전원 옵션 보이기 (PowerSettings\…\Attributes)
//   🧪 CPU 코어 파킹 끄기 (전원 연결 시, powercfg CPMINCORES)
//   🧪 Nagle 알고리즘 끄기 (Tcpip\Parameters\Interfaces\{id} TcpAckFrequency · TCPNoDelay)
//   🧪 설치가 끝나면 PC 끄기 (시스템 값은 바꾸지 않음)
// 백업은 tweaks-backup.json 의 "lab:<이름>" (설정 파일과 따로 — 설정이 지워져도 되돌릴 수 있음)
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using NowKit;

namespace QSetNow
{
    public static partial class Labs
    {
        public static bool AutoShutdown => On("lab.autoshutdown");

        // ═══════════ 레지스트리 값: 백업 → 쓰기 → 정확히 복원 ═══════════
        public struct RegSet
        {
            public RegistryHive Hive; public string Key, Name; public object Value; public RegistryValueKind Kind;
            public RegSet(RegistryHive h, string key, string name, object v, RegistryValueKind k = RegistryValueKind.DWord) { Hive = h; Key = key; Name = name; Value = v; Kind = k; }
        }

        static RegistryKey Base(RegistryHive h) => RegistryKey.OpenBaseKey(h, RegistryView.Registry64);
        static string B64(string s) => Convert.ToBase64String(Encoding.UTF8.GetBytes(s ?? ""));
        static string UnB64(string s) => Encoding.UTF8.GetString(Convert.FromBase64String(s ?? ""));

        public static bool HasBackup(string id) => Tweaks.Backup.TryGetValue("lab:" + id, out var v) && v is string s && s.Length > 0;

        /// <summary>바꾸기 전 값을 (처음 한 번만) 저장하고 새 값을 씀. 중간에 실패하면 저장한 값으로 되돌림. null = 성공</summary>
        public static string RegApply(string id, IList<RegSet> set)
        {
            if (set.Count == 0) return null;
            if (!HasBackup(id))
            {
                var lines = new List<string>();
                foreach (var s in set)
                {
                    object cur = null; RegistryValueKind kind = s.Kind;
                    try { using (var b = Base(s.Hive)) using (var k = b.OpenSubKey(s.Key)) { cur = k?.GetValue(s.Name, null, RegistryValueOptions.DoNotExpandEnvironmentNames); if (cur != null) kind = k.GetValueKind(s.Name); } } catch { }
                    string val = cur == null ? "" : kind == RegistryValueKind.DWord ? unchecked((int)Convert.ToInt64(cur)).ToString() : cur.ToString();
                    lines.Add(string.Join("\t", s.Hive.ToString(), B64(s.Key), B64(s.Name), cur != null ? "1" : "0", kind.ToString(), B64(val)));
                }
                Tweaks.Backup["lab:" + id] = string.Join("\n", lines); Tweaks.SaveBackup();
            }
            try
            {
                foreach (var s in set)
                    using (var b = Base(s.Hive)) using (var k = b.OpenSubKey(s.Key, true))
                    {
                        if (k == null) throw new InvalidOperationException("키가 없습니다: " + s.Key);
                        k.SetValue(s.Name, s.Value, s.Kind);
                    }
                Kit.Log("실험실 " + id + ": 값 " + set.Count + "개 바꿈");
                return null;
            }
            catch (Exception ex) { RegRestore(id); return ex.Message; }
        }

        /// <summary>저장해 둔 원래 값으로 (없던 값은 지움). null = 성공 (백업이 없으면 할 일 없음)</summary>
        public static string RegRestore(string id)
        {
            if (!(Tweaks.Backup.TryGetValue("lab:" + id, out var v) && v is string all) || all.Length == 0) return null;
            var fails = new List<string>();
            foreach (var line in all.Split('\n'))
            {
                var p = line.Split('\t'); if (p.Length < 6) continue;
                try
                {
                    var hive = (RegistryHive)Enum.Parse(typeof(RegistryHive), p[0]);
                    string key = UnB64(p[1]), name = UnB64(p[2]), val = UnB64(p[5]);
                    var kind = (RegistryValueKind)Enum.Parse(typeof(RegistryValueKind), p[4]);
                    using (var b = Base(hive)) using (var k = b.OpenSubKey(key, true))
                    {
                        if (k == null) continue;   // 키가 사라졌으면 되돌릴 것도 없음
                        if (p[3] != "1") k.DeleteValue(name, false);
                        else k.SetValue(name, kind == RegistryValueKind.DWord ? (object)int.Parse(val) : kind == RegistryValueKind.QWord ? (object)long.Parse(val) : kind == RegistryValueKind.MultiString ? (object)val.Split('\n') : val, kind);
                    }
                }
                catch (Exception ex) { fails.Add(ex.Message); }
            }
            if (fails.Count > 0) return string.Join("; ", fails.Distinct());
            Tweaks.Backup.Remove("lab:" + id); Tweaks.SaveBackup();
            Kit.Log("실험실 " + id + ": 원래 값으로 되돌림");
            return null;
        }

        // ═══════════ 🧪 숨겨진 전원 옵션 보이기 ═══════════
        public const string PowerSettingsKey = @"SYSTEM\CurrentControlSet\Control\Power\PowerSettings";
        public static readonly (string sub, string guid, string name)[] HiddenPower =
        {
            ("54533251-82be-4824-96c1-47b60b740d00", "be337238-0d82-4146-a960-4f3749d470c7", "프로세서 성능 향상 모드 (터보 부스트)"),
            ("54533251-82be-4824-96c1-47b60b740d00", "0cc5b647-c1df-4637-891a-dec35c318583", "프로세서 코어 파킹 최소 코어"),
            ("54533251-82be-4824-96c1-47b60b740d00", "ea062031-0e34-4ff1-9b6d-eb1059334028", "프로세서 코어 파킹 최대 코어"),
            ("54533251-82be-4824-96c1-47b60b740d00", "36687f9e-e3a5-4dbf-b1dc-15eb381c6863", "프로세서 에너지 성능 기본 설정 (EPP)"),
            ("0012ee47-9041-4b5d-9b77-535fba8b1442", "0b2d69d7-a2a1-449c-9680-f91c70521c60", "AHCI 링크 전원 관리 (HIPM/DIPM)"),
            ("7516b95f-f776-4464-8c53-06167f40cc99", "8ec4b3a5-6868-48c2-be75-4f3044be88a7", "콘솔 잠금 디스플레이 끄기 시간"),
            ("238c9fa8-0aad-41ed-83f4-97be242c8f20", "7bc4a2f9-d8fc-4469-b07b-33eb785aaca0", "시스템 무인 절전 시간 제한"),
        };

        /// <summary>숨김 비트(1)를 끄고 '보이기'(2)를 켠 값. 이미 보이면 null</summary>
        public static int? ShowAttr(int cur) => (cur & 1) == 0 ? (int?)null : (cur & ~1) | 2;

        /// <summary>root 아래(기본 = 실제 PowerSettings)에서 숨겨진 항목만 골라 바꿀 값 목록</summary>
        public static List<RegSet> HiddenPowerSet(RegistryHive hive = RegistryHive.LocalMachine, string root = PowerSettingsKey)
        {
            var r = new List<RegSet>();
            foreach (var (sub, guid, _) in HiddenPower)
            {
                string key = root + "\\" + sub + "\\" + guid;
                try
                {
                    using (var b = Base(hive)) using (var k = b.OpenSubKey(key))
                    {
                        if (k == null) continue;
                        var cur = k.GetValue("Attributes");
                        int? nv = cur == null ? null : ShowAttr(unchecked((int)Convert.ToInt64(cur)));
                        if (nv.HasValue) r.Add(new RegSet(hive, key, "Attributes", nv.Value));
                    }
                }
                catch { }
            }
            return r;
        }

        // ═══════════ 🧪 CPU 코어 파킹 끄기 (전원 연결 시) ═══════════
        const string SubProc = "54533251-82be-4824-96c1-47b60b740d00", CpMinCores = "0cc5b647-c1df-4637-891a-dec35c318583";
        static readonly Regex GuidRx = new Regex(@"[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}", RegexOptions.IgnoreCase);

        public static string ActiveScheme() { Kit.Run("powercfg.exe", "/getactivescheme", out var o, 15000); var m = GuidRx.Match(o ?? ""); return m.Success ? m.Value.ToLowerInvariant() : null; }

        /// <summary>powercfg /qh 출력의 마지막 두 16진수 = 지금 AC · DC 값 (언어와 상관없이)</summary>
        public static (int ac, int dc)? ParseQuery(string output)
        {
            var hex = Regex.Matches(output ?? "", @"0x([0-9a-fA-F]{8})").Cast<Match>().Select(m => Convert.ToInt32(m.Groups[1].Value, 16)).ToList();
            return hex.Count >= 2 ? (hex[hex.Count - 2], hex[hex.Count - 1]) : ((int, int)?)null;
        }

        public static (int ac, int dc)? CoreParkingValue(string scheme)
        {
            if (Kit.Run("powercfg.exe", "/qh " + scheme + " " + SubProc + " " + CpMinCores, out var o, 15000) != 0) return null;
            return ParseQuery(o);
        }

        public static string CoreParkingOff()
        {
            var scheme = ActiveScheme(); if (scheme == null) return "지금 전원 관리 옵션을 알 수 없습니다.";
            if (!HasBackup("coreparking"))
            {
                var cur = CoreParkingValue(scheme); if (cur == null) return "이 PC 는 코어 파킹 설정을 쓸 수 없습니다.";
                Tweaks.Backup["lab:coreparking"] = scheme + "|" + cur.Value.ac; Tweaks.SaveBackup();
            }
            if (Kit.Run("powercfg.exe", "/setacvalueindex " + scheme + " " + SubProc + " " + CpMinCores + " 100", out var o, 15000) != 0) { CoreParkingRestore(); return "powercfg: " + (o ?? "").Trim(); }
            Kit.Run("powercfg.exe", "/setactive " + scheme, 15000);
            Kit.Log("실험실 coreparking: " + scheme + " AC 최소 코어 100%");
            return null;
        }

        public static string CoreParkingRestore()
        {
            if (!(Tweaks.Backup.TryGetValue("lab:coreparking", out var v) && v is string s) || s.Length == 0) return null;
            var p = s.Split('|'); if (p.Length < 2 || !GuidRx.IsMatch(p[0]) || !int.TryParse(p[1], out var ac)) { Tweaks.Backup.Remove("lab:coreparking"); Tweaks.SaveBackup(); return null; }
            int rc = Kit.Run("powercfg.exe", "/setacvalueindex " + p[0] + " " + SubProc + " " + CpMinCores + " " + ac, out var o, 15000);
            if (rc != 0)
            {
                Kit.Run("powercfg.exe", "/list", out var l, 15000);
                if ((l ?? "").IndexOf(p[0], StringComparison.OrdinalIgnoreCase) >= 0) return "powercfg: " + (o ?? "").Trim();   // 전원 관리 옵션이 아직 있는데 실패 → 백업 유지
                // 전원 관리 옵션이 지워졌으면 되돌릴 대상도 없음 → 백업만 정리
            }
            if (ActiveScheme() == p[0]) Kit.Run("powercfg.exe", "/setactive " + p[0], 15000);
            Tweaks.Backup.Remove("lab:coreparking"); Tweaks.SaveBackup();
            Kit.Log("실험실 coreparking: 원래 값(" + ac + ")으로 되돌림");
            return null;
        }

        // ═══════════ 🧪 Nagle 알고리즘 끄기 ═══════════
        public const string TcpIfKey = @"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces\";
        public static List<RegSet> NagleSet() => ActiveNics().SelectMany(n => new[]
        {
            new RegSet(RegistryHive.LocalMachine, TcpIfKey + n.Id, "TcpAckFrequency", 1),
            new RegSet(RegistryHive.LocalMachine, TcpIfKey + n.Id, "TCPNoDelay", 1),
        }).ToList();

        // ═══════════ 켜기 · 끄기 · 모두 되돌리기 ═══════════
        public static readonly string[] SystemLabs = { "lab.hiddenpower", "lab.coreparking", "lab.nagle" };
        public static readonly string[] AllLabs = { "lab.parallel", "lab.upgradeall", "lab.shortcuts", "lab.dns", "lab.hiddenpower", "lab.coreparking", "lab.nagle", "lab.autoshutdown" };

        /// <summary>시스템을 건드리는 실험 기능을 적용. null = 성공</summary>
        public static string ApplySystem(string key)
        {
            switch (key)
            {
                case "lab.hiddenpower":
                    var hp = HiddenPowerSet();
                    if (hp.Count == 0 && !HasBackup("hiddenpower")) return null;   // 이미 모두 보임 (바꿀 것 없음)
                    return RegApply("hiddenpower", hp);
                case "lab.coreparking": return CoreParkingOff();
                case "lab.nagle":
                    var ns = NagleSet();
                    if (ns.Count == 0) return "연결된 네트워크 어댑터를 찾지 못했습니다.";
                    return RegApply("nagle", ns);
            }
            return null;
        }

        /// <summary>시스템을 건드리는 실험 기능을 원래대로. null = 성공</summary>
        public static string RevertSystem(string key)
        {
            switch (key)
            {
                case "lab.hiddenpower": return RegRestore("hiddenpower");
                case "lab.coreparking": return CoreParkingRestore();
                case "lab.nagle": return RegRestore("nagle");
                case "lab.dns": return DnsHasBackup ? RestoreDns() : null;
            }
            return null;
        }

        /// <summary>실험실이 바꾼 시스템 값이 남아 있는지 (DNS 포함)</summary>
        public static bool AnySystemBackup => HasBackup("hiddenpower") || HasBackup("coreparking") || HasBackup("nagle") || DnsHasBackup;

        /// <summary>실험실 › 모두 되돌리기: 바꾼 시스템 값을 전부 원래대로, 실험 기능은 모두 끔. 실패한 것 목록 (빈 = 성공)</summary>
        public static List<string> RevertAll(bool turnOff = true)
        {
            var fails = new List<string>();
            foreach (var k in new[] { "lab.hiddenpower", "lab.coreparking", "lab.nagle", "lab.dns" })
            {
                string err; try { err = RevertSystem(k); } catch (Exception ex) { err = ex.Message; }
                if (err != null) fails.Add(k + ": " + err);
                else if (turnOff) Kit.Set(k, false);
            }
            if (turnOff) foreach (var k in AllLabs.Except(SystemLabs).Where(k => k != "lab.dns")) Kit.Set(k, false);
            Kit.Log("실험실 모두 되돌리기" + (fails.Count > 0 ? " — 실패: " + string.Join("; ", fails) : ""));
            return fails;
        }
    }
}
