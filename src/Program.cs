using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using NowKit;

namespace QSetNow
{
    static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            Kit.Meta = new AppMeta
            {
                Name = "QuickSup", OldNames = new[] { "QSetNow" }, Repo = "kgy9948/QuickSup", Brand = Color.FromArgb(0x0B, 0x74, 0x70), BrandDark = Color.FromArgb(0x10, 0xA7, 0xA1),
                DescKo = "새 PC 준비 — 필수 프로그램 · 드라이버 · 최적화", DescEn = "New PC setup — apps, drivers and tweaks",
                UpdateKo = "새 PC 준비 중이라면 프로그램 · 드라이버 설치를 마친 뒤 업데이트하세요.",
                UpdateEn = "If you are setting up a new PC, let the apps and drivers finish installing first.",
                NeedsAdmin = true, ExtraThemes = false, Cli = true,
            };
            if (Updater.HandleApplyUpdate(args)) return 0;
            if (args.Length >= 2 && args[0] == "--shot-edgewarn") { DevShot.On = true; MainForm.Demo(); Kit.RunGui(() => { var f = new MainForm(); f.Shown += (s, e) => f.BeginInvoke(new Action(() => { f.EdgeWarningShot(args[1]); Application.Exit(); })); return f; }); return 0; }
            if (args.Length >= 2 && args[0] == "--shot-firstrun") return FirstRun.ShotMain(args);     // 포터블 사본에서만
            if (args.Length >= 2 && args[0] == "--test-firstrun") return FirstRun.TestMain(args);
            if (args.Length >= 2 && args[0] == "--shot") { DevShot.Run(args, () => { MainForm.Demo(); return new MainForm(); }); return 0; }
            if (args.Length > 0 && !args[0].StartsWith("--") || args.Length > 0 && (args[0] == "--help" || args[0] == "-h")) return CliMain(args);
            if (args.Length > 0 && args[0] == "--labs-revert") return LabsRevertSilent();   // 제거 프로그램이 부름 (cleanup.exec)
            if (Kit.ElevateIfNeeded(args)) return 0;
            if (!Kit.SingleInstance()) return 0;
            FirstRun.MarkExistingUser();   // 업데이트로 온 기존 사용자에게는 처음 설정을 띄우지 않음
            Kit.RunGui(() => new MainForm());
            return 0;
        }

        static int CliMain(string[] argv)
        {
            Cli.Begin();
            try { CustomApps.Load(); } catch { }
            var a = Cli.Parse(argv);
            string cmd = a.Count > 0 ? a[0].ToLowerInvariant() : "help"; if (a.Count > 0) a.RemoveAt(0);
            try
            {
                switch (cmd)
                {
                    case "startup": return StartupCmd(a);
                    case "finish": return FinishCmd(a);
                    case "debloat": return DebloatCmd(a);
                    case "search": return SearchCmd(a);
                    case "updates": return UpdatesCmd(a);
                    case "profile": return ProfileCmd(a);
                    case "labs": return LabsCmd(a);
                    case "update": return Updater.Command(a);
                    case "version": Cli.Out("QuickSup " + Kit.Version); return 0;
                    case "help": case "-h": case "--help": case "/?": Help(); return 0;
                    default: Cli.Err(I18n.F("알 수 없는 명령: {0}", cmd)); Help(); return 2;
                }
            }
            catch (Exception ex) { Cli.Err(ex.GetBaseException().Message); return 1; }
        }

        static void Help()
        {
            Cli.Out("QuickSup " + Kit.Version + " — " + I18n.T("새 PC 준비 — 필수 프로그램 · 드라이버 · 최적화"));
            Cli.Out("");
            Cli.Out(I18n.T("사용법: quicksup <명령> [옵션] [--json]"));
            Cli.Out("");
            Cli.Out("  startup [list]");
            Cli.Out("      " + I18n.T("로그온할 때 켜지는 앱 (켜짐 · 꺼짐 · 위치)"));
            Cli.Out("  startup on|off <" + I18n.T("이름") + ">");
            Cli.Out("      " + I18n.T("시작 프로그램 켜기 · 끄기 (작업 관리자와 같은 설정, 모든 사용자 항목은 관리자)"));
            Cli.Out("  debloat [list]");
            Cli.Out("      " + I18n.T("지울 수 있는 Windows 기본 앱 (추천 · 주의 · 위험 표시, 아무것도 바꾸지 않음)"));
            Cli.Out("  debloat remove <" + I18n.T("패키지") + "...> [--dry-run]");
            Cli.Out("      " + I18n.T("앱 제거 (관리자). --dry-run 은 무엇을 지울지만 보여 줌"));
            Cli.Out("  debloat removed");
            Cli.Out("      " + I18n.T("QuickSup 으로 지운 앱 (되돌리기 목록)"));
            Cli.Out("  search <" + I18n.T("이름") + ">");
            Cli.Out("      " + I18n.T("winget 저장소에서 프로그램 찾기 (설치하지 않음)"));
            Cli.Out("  updates");
            Cli.Out("      " + I18n.T("설치 안 된 Windows 업데이트 (보안 · 품질, 아무것도 설치하지 않음)"));
            Cli.Out("  profile export <" + I18n.T("파일") + ">  |  profile show <" + I18n.T("파일") + ">");
            Cli.Out("      " + I18n.T("이 PC 의 설치 프로그램 · 최적화를 프로필로 저장 · 프로필 내용 보기"));
            Cli.Out("  labs [list]  |  labs revert");
            Cli.Out("      " + I18n.T("실험 기능 켜짐 · 꺼짐 · 바꾼 시스템 값 보기 | 모두 끄고 원래 값으로 되돌리기 (관리자)"));
            Cli.Out("  finish [--launcher] [--remove]");
            Cli.Out("      " + I18n.T("마무리: NowDock 설치 · QuickSup 스스로 삭제 (옵션 없이 = 설정에 체크한 것)"));
        }

        static int SearchCmd(List<string> a)
        {
            if (a.Count == 0) { Cli.Err(I18n.T("찾을 이름을 주세요.")); return 2; }
            var r = WingetTable.Search(string.Join(" ", a), out var err);
            if (Cli.Json) { Cli.JsonOut(r.Select(x => (object)new Dictionary<string, object> { ["name"] = x.Name, ["id"] = x.Id, ["version"] = x.Version }).ToList()); return 0; }
            if (r.Count == 0) { Cli.Err(I18n.T(err ?? "찾은 프로그램이 없습니다.")); return 1; }
            Cli.Table(new[] { I18n.T("이름"), "ID", I18n.T("버전") }, r.Select(x => (IList<string>)new[] { x.Name, x.Id, x.Version }));
            return 0;
        }

        static int UpdatesCmd(List<string> a)
        {
            Cli.Progress(I18n.T("Windows Update 에서 업데이트를 찾는 중… (몇 분 걸릴 수 있음)"));
            var r = WinUpdates.Search(System.Threading.CancellationToken.None);
            Cli.ProgressEnd();
            bool reboot = WinUpdates.RebootPending;
            if (Cli.Json) { Cli.JsonOut(new Dictionary<string, object> { ["rebootPending"] = reboot, ["updates"] = r.Select(x => (object)new Dictionary<string, object> { ["title"] = x.Title, ["category"] = x.Class, ["size"] = (double)x.Size, ["optional"] = x.Optional }).ToList() }); return 0; }
            if (reboot) Cli.Out(I18n.T("Windows 가 다시 시작을 기다리고 있습니다."));
            if (r.Count == 0) { Cli.Out(I18n.T("받을 업데이트가 없습니다 — 최신 상태입니다")); return 0; }
            Cli.Table(new[] { I18n.T("업데이트"), I18n.T("분류"), I18n.T("크기"), I18n.T("선택") }, r.Select(x => (IList<string>)new[] { x.Title, x.Class, x.Size > 0 ? Kit.Size(x.Size) : "-", x.Optional ? I18n.T("선택") : "" }));
            return 0;
        }

        static int ProfileCmd(List<string> a)
        {
            string sub = a.Count > 0 ? a[0].ToLowerInvariant() : ""; if (a.Count > 0) a.RemoveAt(0);
            if (a.Count == 0 || (sub != "export" && sub != "show")) { Cli.Err(I18n.T("사용법: quicksup profile export <파일> | profile show <파일>")); return 2; }
            string file = string.Join(" ", a);
            if (sub == "show")
            {
                var p = SetupProfile.FromJson(System.IO.File.ReadAllText(file));
                if (Cli.Json) { Cli.JsonOut(MiniJson.Parse(System.IO.File.ReadAllText(file))); return 0; }
                Cli.Out(p.Summary());
                Cli.Out(I18n.T("프로그램") + ": " + string.Join(", ", p.Apps));
                Cli.Out(I18n.T("최적화") + ": " + string.Join(", ", p.Tweaks));
                if (p.Policies.Count > 0) Cli.Out(I18n.T("고급 정책") + ": " + string.Join(", ", p.Policies));
                return 0;
            }
            Cli.Progress(I18n.T("설치된 프로그램을 확인하는 중…"));
            var err = Apps.Refresh();
            Cli.ProgressEnd();
            if (err != null) Cli.Err(I18n.T(err));
            var pr = SetupProfile.FromThisPc();
            System.IO.File.WriteAllText(file, pr.ToJson(), new System.Text.UTF8Encoding(false));
            Cli.Out(I18n.T("프로필을 저장했습니다:") + " " + pr.Summary());
            return 0;
        }

        static int LabsCmd(List<string> a)
        {
            string sub = a.Count > 0 ? a[0].ToLowerInvariant() : "list";
            if (sub == "revert")
            {
                if (Labs.AnySystemBackup && !Kit.IsAdmin) { Cli.Err(I18n.T("관리자 권한이 필요합니다. 관리자 터미널에서 다시 실행하세요.")); return 1; }
                var fails = Labs.RevertAll();
                foreach (var f in fails) Cli.Err(f);
                if (fails.Count == 0) Cli.Out(I18n.T("실험 기능을 모두 끄고 원래 값으로 되돌렸습니다."));
                return fails.Count == 0 ? 0 : 1;
            }
            if (sub != "list") { Cli.Err(I18n.F("알 수 없는 명령: {0}", sub)); return 2; }
            bool Changed(string k) => k == "lab.dns" ? Labs.DnsHasBackup : Labs.SystemLabs.Contains(k) && Labs.HasBackup(k.Substring(4));
            if (Cli.Json) { Cli.JsonOut(Labs.AllLabs.Select(k => (object)new Dictionary<string, object> { ["key"] = k, ["on"] = Kit.GetBool(k, false), ["system"] = Labs.SystemLabs.Contains(k), ["changed"] = Changed(k) }).ToList()); return 0; }
            Cli.Table(new[] { I18n.T("실험 기능"), I18n.T("켜짐"), I18n.T("바꾼 시스템 값") }, Labs.AllLabs.Select(k => (IList<string>)new[] { k, Kit.GetBool(k, false) ? "O" : "-", Changed(k) ? I18n.T("있음") : "-" }));
            return 0;
        }

        /// <summary>QSetNow 를 제거할 때: 실험실이 바꾼 시스템 값을 원래대로 (필요하면 관리자 권한 요청)</summary>
        static int LabsRevertSilent()
        {
            try
            {
                if (!Labs.AnySystemBackup) return 0;
                if (!Kit.IsAdmin) { Kit.RelaunchElevated("--labs-revert", true); return 0; }
                return Labs.RevertAll(false).Count == 0 ? 0 : 1;
            }
            catch (Exception ex) { Kit.Log("실험실 되돌리기 실패: " + ex.Message); return 1; }
        }

        static int FinishCmd(List<string> a)
        {
            bool l = a.Any(x => x == "--launcher"), r = a.Any(x => x == "--remove");
            if (!l && !r) { l = Finish.Launcher; r = Finish.Remove; }
            if (!l && !r) { Cli.Out(I18n.T("할 일이 없습니다 (--launcher · --remove).")); return 0; }
            if (l)
            {
                var err = Finish.InstallLauncherAsync((p, s) => { if (s != null) Cli.Out(s); }, System.Threading.CancellationToken.None).GetAwaiter().GetResult();
                if (err != null) { Cli.Err(err); return 1; }
                Cli.Out(I18n.T("NowDock 을 설치했습니다."));
            }
            if (r) { Finish.ScheduleRemove(); Cli.Out(I18n.T("QuickSup 을 지웁니다.")); }
            return 0;
        }

        static int DebloatCmd(List<string> a)
        {
            string sub = a.Count > 0 ? a[0].ToLowerInvariant() : "list"; if (a.Count > 0) a.RemoveAt(0);
            bool dry = a.Remove("--dry-run");
            if (sub == "removed")
            {
                var rl = Adv.RemovedList();
                if (Cli.Json) { Cli.JsonOut(rl.Select(x => (object)new Dictionary<string, object> { ["name"] = x.Name, ["display"] = x.Display, ["kind"] = x.Kind, ["pfn"] = x.Pfn }).ToList()); return 0; }
                Cli.Table(new[] { I18n.T("패키지"), I18n.T("앱"), I18n.T("종류") }, rl.Select(x => (IList<string>)new[] { x.Name, I18n.T(x.Display), x.Kind }));
                return 0;
            }
            var all = Adv.ListApps(out var err);
            if (err != null) Cli.Err(I18n.T(err));
            string Risk(Adv.AppPkg x) => I18n.T(x.Risk >= 2 ? "위험" : x.Risk == 1 ? "주의" : x.Suggest ? "추천" : "-");
            if (sub == "list" || sub == "ls")
            {
                if (Cli.Json) { Cli.JsonOut(all.Select(x => (object)new Dictionary<string, object> { ["name"] = x.Name, ["display"] = x.Display, ["kind"] = x.Kind, ["suggest"] = x.Suggest, ["risk"] = x.Risk, ["note"] = Adv.NoteOf(x.Name), ["pfn"] = x.Pfn }).ToList()); return 0; }
                Cli.Table(new[] { I18n.T("패키지"), I18n.T("앱"), I18n.T("구분"), I18n.T("메모") }, all.Select(x => (IList<string>)new[] { x.Name, I18n.T(x.Display), Risk(x), I18n.T(Adv.NoteOf(x.Name) ?? "") }));
                return 0;
            }
            if (sub != "remove" && sub != "rm") { Cli.Err(I18n.F("알 수 없는 명령: {0}", sub)); return 2; }
            if (a.Count == 0) { Cli.Err(I18n.T("패키지 이름을 주세요 (quicksup debloat list).")); return 2; }
            var sel = new List<Adv.AppPkg>(); int rc = 0;
            foreach (var n in a)
            {
                var hit = all.FirstOrDefault(x => string.Equals(x.Name, n, StringComparison.OrdinalIgnoreCase) || string.Equals(x.Display, n, StringComparison.OrdinalIgnoreCase));
                if (hit == null) { Cli.Err(I18n.F("설치되어 있지 않거나 지울 수 없는 앱: {0}", n)); rc = 1; } else if (!sel.Contains(hit)) sel.Add(hit);
            }
            foreach (var x in sel)
            {
                if (x.Risk >= 2) Cli.Err(I18n.F("경고: {0} — {1}", x.Display, I18n.T(Adv.NoteOf(x.Name) ?? "")));
                if (dry) { Cli.Out(I18n.F("[미리 보기] 지울 앱: {0} ({1}) · {2}", I18n.T(x.Display), x.Name, Risk(x))); continue; }
                if (!Kit.IsAdmin) { Cli.Err(I18n.T("관리자 권한이 필요합니다.")); return 1; }
                var e = Adv.RemoveApp(x);
                if (e != null) { Cli.Err(I18n.T(x.Display) + ": " + I18n.T(e)); rc = 1; } else { Cli.Out(I18n.F("지웠습니다: {0}", I18n.T(x.Display))); if (Adv.Warn != null) Cli.Err(I18n.T(Adv.Warn)); }
            }
            return rc;
        }

        static int StartupCmd(List<string> a)
        {
            string sub = a.Count > 0 ? a[0].ToLowerInvariant() : "list"; if (a.Count > 0) a.RemoveAt(0);
            var all = Startup.List();
            if (sub == "list" || sub == "ls")
            {
                if (Cli.Json) { Cli.JsonOut(all.Select(x => (object)new Dictionary<string, object> { ["name"] = x.Name, ["enabled"] = x.Enabled, ["allUsers"] = x.AllUsers, ["folder"] = x.Folder, ["command"] = x.Command }).ToList()); return 0; }
                Cli.Table(new[] { I18n.T("이름"), I18n.T("상태"), I18n.T("위치"), I18n.T("명령") }, all.Select(x => (IList<string>)new[] { x.Name, I18n.T(x.Enabled ? "켜짐" : "꺼짐"), I18n.T(x.Source), x.Command.Length > 70 ? x.Command.Substring(0, 67) + "..." : x.Command }));
                return 0;
            }
            if (sub != "on" && sub != "off") { Cli.Err(I18n.F("알 수 없는 명령: {0}", sub)); return 2; }
            if (a.Count == 0) { Cli.Err(I18n.T("이름을 주세요 (quicksup startup list).")); return 2; }
            var name = string.Join(" ", a);
            var hit = all.Where(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase)).ToList();
            if (hit.Count == 0) { Cli.Err(I18n.F("그런 시작 프로그램이 없습니다: {0}", name)); return 1; }
            int rc = 0;
            foreach (var x in hit)
            {
                if (x.NeedsAdmin && !Kit.IsAdmin) { Cli.Err(I18n.F("관리자 권한이 필요합니다: {0}", x.Name)); rc = 1; continue; }
                Startup.Set(x, sub == "on");
                Cli.Out(x.Name + ": " + I18n.T(x.Enabled ? "켜짐" : "꺼짐"));
            }
            return rc;
        }
    }
}
