// 시작 프로그램: 로그온할 때 실행되는 앱 (Run 레지스트리 · 시작 프로그램 폴더). 켜고 끄기는 작업 관리자와 같은 StartupApproved 값을 씀 → 서로 맞음, 항목 자체는 지우지 않음
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Win32;
using NowKit;

namespace QSetNow
{
    public sealed class StartItem
    {
        public string Name, Command, Source;   // Source: 표시용 (사용자 · 모든 사용자 / 레지스트리 · 폴더)
        public bool AllUsers, Folder, Enabled;
        internal RegistryKey Hive; internal string ApprovedKey;
        /// <summary>실행 파일 경로 (명령줄에서 뽑음, 없으면 null)</summary>
        public string Exe
        {
            get
            {
                var c = (Command ?? "").Trim();
                if (Folder) return Command;
                if (c.StartsWith("\"")) { int e = c.IndexOf('"', 1); return e > 1 ? Environment.ExpandEnvironmentVariables(c.Substring(1, e - 1)) : null; }
                int x = c.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
                return x > 0 ? Environment.ExpandEnvironmentVariables(c.Substring(0, x + 4)) : null;
            }
        }
        public bool NeedsAdmin => AllUsers;
    }

    public static class Startup
    {
        const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string Run32 = @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Run";
        const string Approved = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\";

        public static List<StartItem> List()
        {
            var r = new List<StartItem>();
            void FromReg(RegistryKey hive, string path, string approved, bool all, string src)
            {
                try
                {
                    using (var k = hive.OpenSubKey(path))
                    {
                        if (k == null) return;
                        foreach (var n in k.GetValueNames())
                        {
                            if (string.IsNullOrEmpty(n)) continue;
                            var cmd = k.GetValue(n) as string; if (string.IsNullOrWhiteSpace(cmd)) continue;
                            r.Add(new StartItem { Name = n, Command = cmd, AllUsers = all, Hive = hive, ApprovedKey = Approved + approved, Source = src, Enabled = IsOn(hive, Approved + approved, n) });
                        }
                    }
                }
                catch { }
            }
            void FromDir(string dir, RegistryKey hive, bool all, string src)
            {
                try
                {
                    if (!Directory.Exists(dir)) return;
                    foreach (var f in Directory.GetFiles(dir))
                    {
                        var fn = Path.GetFileName(f);
                        if (fn.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase)) continue;
                        r.Add(new StartItem { Name = Path.GetFileNameWithoutExtension(f), Command = f, Folder = true, AllUsers = all, Hive = hive, ApprovedKey = Approved + "StartupFolder", Source = src, Enabled = IsOn(hive, Approved + "StartupFolder", fn) });
                    }
                }
                catch { }
            }
            FromReg(Registry.CurrentUser, Run, "Run", false, "사용자 · 레지스트리");
            FromDir(Environment.GetFolderPath(Environment.SpecialFolder.Startup), Registry.CurrentUser, false, "사용자 · 시작 프로그램 폴더");
            FromReg(Registry.LocalMachine, Run, "Run", true, "모든 사용자 · 레지스트리");
            if (Environment.Is64BitOperatingSystem) FromReg(Registry.LocalMachine, Run32, "Run32", true, "모든 사용자 · 레지스트리 (32비트)");
            FromDir(Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup), Registry.LocalMachine, true, "모든 사용자 · 시작 프로그램 폴더");
            return r.OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        /// <summary>StartupApproved 값: 첫 바이트가 짝수면 켜짐 (값이 없으면 켜짐)</summary>
        static bool IsOn(RegistryKey hive, string key, string name)
        {
            try { using (var k = hive.OpenSubKey(key)) return !(k?.GetValue(name) is byte[] b && b.Length > 0 && (b[0] & 1) == 1); }
            catch { return true; }
        }
        static string ValueName(StartItem x) => x.Folder ? Path.GetFileName(x.Command) : x.Name;

        /// <summary>켜기 · 끄기 (작업 관리자와 같은 방식). 모든 사용자 항목은 관리자 권한 필요</summary>
        public static void Set(StartItem x, bool on)
        {
            var v = new byte[12];
            v[0] = on ? (byte)2 : (byte)3;
            if (!on) BitConverter.GetBytes(DateTime.Now.ToFileTime()).CopyTo(v, 4);
            using (var k = x.Hive.CreateSubKey(x.ApprovedKey))
                k.SetValue(ValueName(x), v, RegistryValueKind.Binary);
            x.Enabled = on;
            Kit.Log("시작 프로그램 " + (on ? "켬" : "끔") + ": " + x.Name);
        }
    }
}
