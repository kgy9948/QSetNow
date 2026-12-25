using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;
using NowKit;

namespace QSetNow
{
    /// <summary>마무리: 다 끝난 뒤 LauncherNow 설치 · QSetNow 스스로 삭제 (둘 다 기본 꺼짐)</summary>
    public static class Finish
    {
        public static bool Launcher { get => Kit.GetBool("finish.launcher", false); set => Kit.Set("finish.launcher", value); }
        public static bool Remove { get => Kit.GetBool("finish.remove", false); set => Kit.Set("finish.remove", value); }
        public static bool Any => Launcher || Remove;
        public static bool Done;

        const string Uninst = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\";

        public static bool LauncherInstalled
        {
            get
            {
                foreach (var h in new[] { Registry.CurrentUser, Registry.LocalMachine })
                    foreach (var n in new[] { "NowDock", "LauncherNow" })   // 새 이름 먼저, 없으면 옛 이름
                        try { using (var k = h.OpenSubKey(Uninst + n)) if (k?.GetValue("InstallLocation") is string d && File.Exists(Path.Combine(d, n + ".exe"))) return true; } catch { }
                return false;
            }
        }

        /// <summary>GitHub 최신 LauncherNow 설치 파일을 받아 조용히 설치. 실패하면 이유, 성공하면 null</summary>
        public static async Task<string> InstallLauncherAsync(Action<double, string> pr, CancellationToken ct)
        {
            if (LauncherInstalled) return null;
            pr(0, I18n.T("NowDock 최신 버전 확인 중…"));
            var r = await Updater.LatestAsync("kgy9948/NowDock", "NowDock").ConfigureAwait(false);
            if (r.SetupUrl == null) { var o = await Updater.LatestAsync("kgy9948/LauncherNow", "LauncherNow").ConfigureAwait(false); if (o.SetupUrl != null) r = o; }
            if (r.SetupUrl == null) return I18n.T("NowDock 설치 파일을 찾지 못했습니다.") + (r.Error != null ? " (" + I18n.T(r.Error) + ")" : "");
            string path = Path.Combine(Updater.TempDir, Uri.UnescapeDataString(r.SetupUrl.Substring(r.SetupUrl.LastIndexOf('/') + 1)));
            pr(0.05, I18n.F("NowDock {0} 받는 중…", r.VerText));
            await Updater.DownloadAsync(r.SetupUrl, path, r.SetupSize, new Progress<double>(p => pr(0.05 + p * 0.75, null)), ct, r.SetupSha).ConfigureAwait(false);
            pr(0.85, I18n.T("NowDock 설치 중…"));
            using (var p = Process.Start(new ProcessStartInfo(path, "/S /desktop /lang=" + (I18n.En ? "en" : "ko")) { UseShellExecute = false }))
            {
                await Task.Run(() => p.WaitForExit(15 * 60 * 1000)).ConfigureAwait(false);
                try { File.Delete(path); } catch { }
                if (!p.HasExited) return I18n.T("NowDock 설치가 끝나지 않았습니다.");
                if (p.ExitCode != 0) return I18n.F("NowDock 설치 실패 (코드 {0})", p.ExitCode);
            }
            pr(1, null);
            return null;
        }

        /// <summary>이 프로세스가 끝난 뒤 QSetNow 를 지움: 설치본은 uninstall.exe /S, 포터블은 이 폴더의 QSetNow 파일</summary>
        public static void ScheduleRemove()
        {
            string dir = Kit.ExeDir.TrimEnd('\\'), un = Path.Combine(dir, "uninstall.exe");
            int pid = Process.GetCurrentProcess().Id;
            string act;
            if (!Kit.Portable && File.Exists(un))
                act = "Start-Process -FilePath '" + Q(un) + "' -ArgumentList '/uninstall','/S' -Wait";
            else
            {
                // 포터블: 폴더 이름이 QSetNow… 이면 폴더째, 아니면 QSetNow 파일 · 데이터만
                bool own = new[] { "QuickSup", "QSetNow" }.Any(n => Path.GetFileName(dir).StartsWith(n, StringComparison.OrdinalIgnoreCase));
                act = own ? "Remove-Item -LiteralPath '" + Q(dir) + "' -Recurse -Force"
                          : string.Join("; ", new[] { Kit.ExePath, Kit.ExePath + ".config", Path.Combine(dir, "portable"), Path.Combine(dir, "portable.txt"), Path.Combine(dir, "data") }
                              .Select(x => "Remove-Item -LiteralPath '" + Q(x) + "' -Recurse -Force -EA 0"));
            }
            string ps = "Wait-Process -Id " + pid + " -EA 0; Start-Sleep 1; " + act;
            Process.Start(new ProcessStartInfo("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -Command \"" + ps.Replace("\"", "\\\"") + "\"")
            { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Path.GetTempPath() });
        }
        static string Q(string s) => s.Replace("'", "''");
    }
}
