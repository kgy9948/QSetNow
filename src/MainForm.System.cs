using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.ServiceProcess;
using System.Threading.Tasks;
using System.Windows.Forms;
using NowKit;
using NowKit.UI;

namespace QSetNow
{
    // ── 고급 시스템: 정책 · 기능 / 서비스 / 앱 제거 / 보안 정책 ──
    public sealed partial class MainForm
    {
        static int _sysTab;
        static readonly HashSet<string> _apick = new HashSet<string>();
        static readonly string[] SysTabs = { "정책 · 기능", "서비스", "보안 정책" };
        const string SysDesc = "Windows Update · Edge · 서비스 · 보안 정책처럼 Windows 깊은 곳을 바꿉니다. 바꾸기 전 값을 저장해 두므로 되돌릴 수 있지만, 큰 변경 전에는 복원 지점을 만드세요.";

        Control BuildSystem()
        {
            if (DevShot.On && int.TryParse(Environment.GetEnvironmentVariable("QSET_SYSTAB"), out var st)) _sysTab = st;   // 스크린샷용
            switch (_sysTab)
            {
                case 1: return BuildServices();
                case 2: return CardHost(BuildSecPolicy);
                default: return BuildPolicies();
            }
        }

        TSegment SysSeg()
        {
            var seg = new TSegment(SysTabs.Select(I18n.T).ToArray()) { SelectedIndex = _sysTab, Margin = new Padding(0, 0, T.Dpi(12), T.Dpi(4)) };
            seg.SelectedIndexChanged += (s, e) => { if (seg.SelectedIndex >= 0 && seg.SelectedIndex != _sysTab) { _sysTab = seg.SelectedIndex; RefreshPage(); } };
            return seg;
        }
        TButton RestoreBtn()
        {
            var b = new TButton("복원 지점 만들기", BtnKind.Normal, "");
            b.Click += (s, e) =>
            {
                if (_demo || !Kit.IsAdmin) return;
                string err = null;
                Dialogs.Progress(this, "복원 지점", async (pr, ct) => { pr(-1, "복원 지점을 만드는 중… (1~2분)"); err = await Task.Run(() => Adv.RestorePoint()); }, false);
                if (err != null) Dialogs.Error(this, I18n.T("복원 지점을 만들지 못했습니다.") + "\n" + err);
                else Banner(I18n.T("복원 지점을 만들었습니다. 문제가 생기면 '시스템 복원' (rstrui) 으로 되돌리세요."), ("닫기", () => Banner(null), false));
            };
            return b;
        }

        // ═══════════ 정책 · 기능 ═══════════
        Control BuildPolicies()
        {
            var t = T.Cur;
            var list = new TList { Checkable = true, Sortable = false };
            list.Col("항목", 300).Col("상태", 100).Col("적용", 110).Col("설명", 460);
            var page = ListFrame("고급 시스템", SysDesc, list, out var tools, out var status);
            var apply = new TButton("체크한 항목 적용", BtnKind.Primary, "");
            var revert = new TButton("체크한 항목 되돌리기", BtnKind.Normal, "");
            var gp = new TButton("그룹 정책 새로 고침", BtnKind.Normal, "");
            tools.Controls.AddRange(new Control[] { SysSeg(), apply, revert, RestoreBtn(), gp });

            void Fill()
            {
                var rows = new List<TRow>();
                foreach (var g in Adv.Policies.GroupBy(x => x.Cat))
                {
                    rows.Add(new TRow(null, I18n.T(g.Key)) { Header = true });
                    foreach (var x in g)
                    {
                        bool on = SafeOn(x);
                        string when = x.Reboot ? I18n.T("다시 시작 후") : x.SignOut ? I18n.T("로그아웃 후") : I18n.T("바로");
                        rows.Add(new TRow(x, (x.Risky ? "⚠ " : "") + I18n.T(x.Name), on ? I18n.T("적용됨") : I18n.T("기본값"), when, I18n.T(x.Desc)) { Checked = _apick.Contains(x.Id), Fore = on ? (Color?)t.Accent : x.Risky ? (Color?)t.Danger : null });
                    }
                }
                list.SetRows(rows);
                Status();
            }
            void Status()
            {
                status.Text = I18n.F("{0}개 적용됨 · {1}개 체크함 · 되돌릴 수 있는 항목 {2}개", Adv.Policies.Count(SafeOn), _apick.Count, Adv.Policies.Count(x => x.HasBackup));
                apply.Enabled = revert.Enabled = _apick.Count > 0 && Kit.IsAdmin;
            }
            list.CheckedChanged += () => { _apick.Clear(); foreach (var r in list.CheckedRows) if (r.Tag is Tweak x) _apick.Add(x.Id); Status(); };
            list.RowActivated += r => { if (r.Tag is Tweak x) { r.Checked = !r.Checked; list.RefreshRows(); if (r.Checked) _apick.Add(x.Id); else _apick.Remove(x.Id); Status(); } };
            apply.Click += (s, e) =>
            {
                if (_apick.Contains("a.wu.notify") && _apick.Contains("a.wu.noauto")) { Dialogs.Info(this, "'업데이트를 알림만' 과 '자동 업데이트 끄기' 는 같은 정책이라 하나만 고르세요."); return; }
                RunTweaks(Adv.Policies.Where(x => _apick.Contains(x.Id)).ToList(), true, Fill, false, _apick);
            };
            revert.Click += (s, e) => RunTweaks(Adv.Policies.Where(x => _apick.Contains(x.Id)).ToList(), false, Fill, false, _apick);
            gp.Click += (s, e) =>
            {
                if (_demo) return;
                Dialogs.Progress(this, "그룹 정책", async (pr, ct) => { pr(-1, "gpupdate /force 실행 중…"); await Task.Run(() => Kit.Run("gpupdate.exe", "/force", 120000)); }, false);
                Banner(I18n.T("그룹 정책을 새로 고쳤습니다."), ("닫기", () => Banner(null), false));
            };
            gp.Enabled = Kit.IsAdmin;
            Fill();
            return page;
        }

        // ═══════════ 서비스 ═══════════
        sealed class Svc { public string Name, Display; public ServiceControllerStatus? State; public int Start; public bool Delayed; }
        static List<Svc> _svcs;
        static bool _svcSuggestOnly;
        static string _svcFilter = "";

        static List<Svc> LoadSvcs()
        {
            var r = new List<Svc>();
            foreach (var s in ServiceController.GetServices())
                using (s)
                {
                    ServiceControllerStatus? st = null; try { st = s.Status; } catch { }
                    // 사용자별 서비스(이름_1a2b3c)는 템플릿과 같아 뺌
                    if (System.Text.RegularExpressions.Regex.IsMatch(s.ServiceName, @"_[0-9a-f]{4,8}$")) continue;
                    r.Add(new Svc { Name = s.ServiceName, Display = s.DisplayName, State = st, Start = Adv.SvcStart(s.ServiceName), Delayed = Adv.SvcDelayed(s.ServiceName) });
                }
            return r.OrderBy(x => x.Display, StringComparer.CurrentCultureIgnoreCase).ToList();
        }
        static string StartName(Svc s) => s.Start == 2 ? I18n.T(s.Delayed ? "자동 (지연)" : "자동") : s.Start == 3 ? I18n.T("수동") : s.Start == 4 ? I18n.T("사용 안 함") : s.Start < 0 ? "-" : I18n.T("시스템");
        static string StateName(ServiceControllerStatus? s) => s == ServiceControllerStatus.Running ? I18n.T("실행 중") : s == ServiceControllerStatus.Stopped ? I18n.T("멈춤") : s == null ? "-" : I18n.T("바뀌는 중");

        Control BuildServices()
        {
            var t = T.Cur;
            var list = new TList { Checkable = true, Sortable = true };
            list.Col("서비스", 300).Col("이름", 170).Col("상태", 80).Col("시작 유형", 110).Col("메모", 360);
            var page = ListFrame("고급 시스템", SysDesc, list, out var tools, out var status);
            var find = new TInput(180); find.Box.Text = _svcFilter;
            var findL = new Label { Text = I18n.T("찾기"), AutoSize = true, ForeColor = t.SubText, Margin = new Padding(0, T.Dpi(8), T.Dpi(4), 0) };
            var sug = new TCheck("끄면 좋은 것만") { Checked = _svcSuggestOnly, Margin = new Padding(T.Dpi(4), T.Dpi(6), T.Dpi(8), 0) };
            var auto = new TButton("자동", BtnKind.Normal, "");
            var man = new TButton("수동", BtnKind.Normal, "");
            var dis = new TButton("사용 안 함", BtnKind.Primary, "");
            var run = new TButton("시작", BtnKind.Normal, "");
            var stop = new TButton("중지", BtnKind.Normal, "");
            var back = new TButton("원래대로", BtnKind.Normal, "");
            var open = new TButton("services.msc", BtnKind.Ghost, "");
            tools.Controls.AddRange(new Control[] { SysSeg(), findL, find, sug, auto, man, dis, run, stop, back, open });

            void Fill()
            {
                if (_svcs == null) { list.SetRows(new TRow[0]); status.Text = I18n.T("서비스 목록을 읽는 중…"); return; }
                string q = _svcFilter.Trim();
                var rows = new List<TRow>();
                foreach (var s in _svcs)
                {
                    bool sg = Adv.Suggest.TryGetValue(s.Name, out var why);
                    if (_svcSuggestOnly && !sg) continue;
                    if (q.Length > 0 && s.Display.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0 && s.Name.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0) continue;
                    string memo = Adv.SvcHasBackup(s.Name) ? I18n.T("QuickSup 이 바꿈 · 되돌릴 수 있음") : sg ? I18n.T("끄면 좋음: ") + I18n.T(why) : "";
                    rows.Add(new TRow(s, s.Display, s.Name, StateName(s.State), StartName(s), memo)
                    { Fore = Adv.SvcHasBackup(s.Name) ? (Color?)t.Accent : s.Start == 4 ? (Color?)t.SubText : null }
                        .K(s.Display, s.Name, StateName(s.State), s.Start, memo));
                }
                list.SetRows(rows);
                status.Text = I18n.F("서비스 {0}개 · 보이는 것 {1}개 · QuickSup 이 바꾼 것 {2}개", _svcs.Count, rows.Count, _svcs.Count(x => Adv.SvcHasBackup(x.Name)));
            }
            async void Load() { _svcs = await Task.Run(() => { try { return LoadSvcs(); } catch { return new List<Svc>(); } }); if (!IsDisposed) Fill(); }
            List<Svc> Sel() { var c = list.CheckedRows.Select(r => r.Tag).OfType<Svc>().ToList(); return c.Count > 0 ? c : list.SelectedRows.Select(r => r.Tag).OfType<Svc>().ToList(); }
            void Act(string what, Func<Svc, string> f, bool warn)
            {
                var sel = Sel();
                if (sel.Count == 0) { Dialogs.Info(this, "서비스를 체크하거나 고르세요."); return; }
                if (!Kit.IsAdmin || _demo) return;
                if (warn && !Dialogs.Confirm(this, I18n.F("{0}개 서비스를 '{1}' (으)로 바꿉니다:\n{2}\n\n필요한 서비스를 끄면 Windows 기능이 멈출 수 있습니다. '원래대로' 로 되돌릴 수 있습니다.", sel.Count, I18n.T(what), string.Join("\n", sel.Take(15).Select(x => "· " + x.Display)) + (sel.Count > 15 ? "\n…" : "")), what, "취소", true)) return;
                var fails = new List<string>();
                Dialogs.Progress(this, what, async (pr, ct) =>
                {
                    await Task.Run(() =>
                    {
                        for (int i = 0; i < sel.Count; i++) { pr(i / (double)sel.Count, sel[i].Display); var e = f(sel[i]); if (e != null) fails.Add(sel[i].Display + ": " + I18n.T(e)); }
                        _svcs = LoadSvcs();
                    });
                }, false);
                Fill();
                if (fails.Count > 0) Dialogs.Error(this, string.Join("\n", fails.Take(20)));
            }
            string SetS(Svc s, int start) { Adv.BackupSvc(s.Name); return Adv.SetStart(s.Name, start, start == 4); }
            auto.Click += (s, e) => Act("자동", x => SetS(x, 2), false);
            man.Click += (s, e) => Act("수동", x => SetS(x, 3), false);
            dis.Click += (s, e) => Act("사용 안 함", x => SetS(x, 4), true);
            run.Click += (s, e) => Act("시작", x => Adv.StartStop(x.Name, true), false);
            stop.Click += (s, e) => Act("중지", x => Adv.StartStop(x.Name, false), true);
            back.Click += (s, e) => Act("원래대로", x => Adv.SvcHasBackup(x.Name) ? Adv.SvcRestore(x.Name) : null, false);
            open.Click += (s, e) => { try { System.Diagnostics.Process.Start("services.msc"); } catch { } };
            foreach (var b in new[] { auto, man, dis, run, stop, back }) b.Enabled = Kit.IsAdmin;
            find.Box.TextChanged += (s, e) => { _svcFilter = find.Box.Text; Fill(); };
            sug.CheckedChanged += (s, e) => { _svcSuggestOnly = sug.Checked; Fill(); };
            Fill();
            if (_svcs == null) Load();
            return page;
        }

        // ═══════════ Windows 블로트웨어 삭제 ═══════════
        static List<Adv.AppPkg> _pkgs;
        static string _pkgErr;
        static readonly HashSet<string> _ppick = new HashSet<string>();
        const string BloatDesc = "Windows 에 기본으로 깔린 앱(Edge · Copilot · OneDrive · Xbox · Clipchamp · 뉴스 · 날씨 · 팁 · Cortana · Teams 등)을 골라 모든 사용자에게서 지우고, 새 사용자에게도 설치되지 않게 합니다. 노란색은 주의, 빨간색은 위험 항목입니다. 지운 앱은 '되돌리기' 로 다시 설치할 수 있습니다.";

        Control BuildDebloat()
        {
            var t = T.Cur;
            var list = new TList { Checkable = true, Sortable = false };
            list.Col("앱", 220).Col("영향", 400).Col("되돌리기", 340);
            var page = ListFrame("Windows 블로트웨어 삭제", BloatDesc, list, out var tools, out var status);
            var rec = new TButton("추천 항목 체크", BtnKind.Normal, "");
            var rm = new TButton("체크한 앱 제거", BtnKind.Danger, "");
            var undo = new TButton("되돌리기", BtnKind.Normal, "");
            var re = new TButton("새로 고침", BtnKind.Normal, "");
            tools.Controls.AddRange(new Control[] { rec, rm, undo, RestoreBtn(), re });

            string Undo(Adv.AppPkg a) => I18n.T(a.Kind == "edge" ? "'되돌리기' 로 winget 다시 설치 · WebView2 는 남김" : a.Kind == "onedrive" ? "파일은 지우지 않음 · winget 으로 다시 설치" : a.Kind == "copilot" ? "정책 되돌리기 + Store 에서 다시 설치" : "Microsoft Store 에서 다시 설치");
            string Impact(Adv.AppPkg a) => a.Kind == "edge" ? I18n.T("⚠ 위험: 위젯 · 검색 · 도움말 등 Windows 일부 기능 영향") : a.Kind == "copilot" ? I18n.T("Copilot 앱을 지우고 정책 · 작업 표시줄 단추까지 끕니다") : a.Kind == "onedrive" ? I18n.T("클라우드 동기화가 멈춥니다") : Adv.NoteOf(a.Name) is string n ? (a.Risk >= 2 ? "⚠ " : "") + I18n.T(n) : a.Suggest ? I18n.T("지워도 괜찮습니다") : "";

            void Fill()
            {
                if (_pkgs == null) { list.SetRows(new TRow[0]); status.Text = I18n.T("설치된 앱을 읽는 중…"); return; }
                var rows = new List<TRow>();
                foreach (var g in _pkgs.GroupBy(x => x.Kind != "appx" ? 0 : x.Risk > 0 ? 2 : x.Suggest ? 1 : 3).OrderBy(g => g.Key))
                {
                    rows.Add(new TRow(null, I18n.T(g.Key == 0 ? "Microsoft 프로그램" : g.Key == 1 ? "지워도 되는 기본 앱 (추천)" : g.Key == 2 ? "주의: 지우면 영향이 있는 앱" : "기타 Store 앱")) { Header = true });
                    foreach (var a in g)
                        rows.Add(new TRow(a, (a.Risk >= 2 ? "⚠ " : "") + I18n.T(a.Display), Impact(a), Undo(a)) { Checked = _ppick.Contains(a.Name), Fore = a.Risk >= 2 ? (Color?)t.Danger : a.Risk == 1 ? (Color?)t.Warn : null });
                }
                list.SetRows(rows);
                int nr = _demo ? 0 : Adv.RemovedList().Count;
                status.Text = (_pkgErr != null ? I18n.T(_pkgErr) + " · " : "") + I18n.F("앱 {0}개 · {1}개 체크함", _pkgs.Count, _ppick.Count) + (nr > 0 ? " · " + I18n.F("되돌릴 수 있는 앱 {0}개", nr) : "");
                rm.Enabled = _ppick.Count > 0 && Kit.IsAdmin;
                undo.Enabled = Kit.IsAdmin && (nr > 0 || _demo);
            }
            async void Load()
            {
                if (_demo) { _pkgs = new List<Adv.AppPkg> { new Adv.AppPkg { Name = "Microsoft.Edge", Display = "Microsoft Edge", Kind = "edge", Risk = 2 }, new Adv.AppPkg { Name = "Microsoft.Copilot", Display = "Copilot", Kind = "copilot", Suggest = true }, new Adv.AppPkg { Name = "Microsoft.OneDrive", Display = "OneDrive", Kind = "onedrive", Suggest = true } };
                    foreach (var n in new[] { "Clipchamp.Clipchamp", "Microsoft.BingNews", "Microsoft.BingWeather", "Microsoft.GetHelp", "Microsoft.Getstarted", "Microsoft.549981C3F5F10", "MicrosoftTeams", "Microsoft.MicrosoftSolitaireCollection", "Microsoft.WindowsFeedbackHub", "Microsoft.Todos" }) _pkgs.Add(new Adv.AppPkg { Name = n, Display = Adv.Bloat[n], Kind = "appx", Suggest = true });
                    foreach (var n in new[] { "Microsoft.GamingApp", "Microsoft.XboxGamingOverlay", "Microsoft.XboxIdentityProvider", "Microsoft.Paint", "Microsoft.WindowsCalculator" }) _pkgs.Add(new Adv.AppPkg { Name = n, Display = Adv.Bloat[n], Kind = "appx", Risk = Adv.RiskOf(n) });
                    _ppick.Clear(); foreach (var x in _pkgs.Where(x => x.Suggest)) _ppick.Add(x.Name); Fill(); return; }
                _pkgs = null; Fill(); var r = await Task.Run(() => { var l = Adv.ListApps(out var e); return (l, e); }); _pkgs = r.l; _pkgErr = r.e; if (!IsDisposed) Fill(); }
            list.CheckedChanged += () => { _ppick.Clear(); foreach (var r in list.CheckedRows) if (r.Tag is Adv.AppPkg a) _ppick.Add(a.Name); Fill(); };
            rec.Click += (s, e) => { if (_pkgs == null) return; foreach (var a in _pkgs.Where(x => x.Suggest && x.Risk == 0)) _ppick.Add(a.Name); Fill(); };
            rm.Click += (s, e) =>
            {
                var sel = (_pkgs ?? new List<Adv.AppPkg>()).Where(a => _ppick.Contains(a.Name)).ToList();
                if (sel.Count == 0 || _demo || !Kit.IsAdmin) return;
                if (sel.Any(a => a.Kind == "edge") && !EdgeWarning()) { _ppick.Remove("Microsoft.Edge"); Fill(); return; }
                var risky = sel.Where(a => a.Kind == "appx" && a.Risk > 0).ToList();
                string text = I18n.F("{0}개 앱을 모든 사용자에게서 지우고, 새 사용자에게도 설치되지 않게 합니다:\n{1}", sel.Count, string.Join("\n", sel.Select(a => "· " + I18n.T(a.Display))));
                if (Dialogs.Custom(this, I18n.T("앱 제거"), text, new[] { I18n.T("제거"), I18n.T("취소") }, b =>
                {
                    if (risky.Count == 0) return;
                    b.Body.Controls.Add(new Label { AutoSize = true, ForeColor = t.Warn, BackColor = Color.Transparent, Font = new Font(t.Font, FontStyle.Bold), Margin = new Padding(0, 0, 0, T.Dpi(8)),
                        Text = I18n.T("주의 — 지우면 영향이 있는 앱:") + "\n" + string.Join("\n", risky.Select(a => "· " + I18n.T(a.Display) + ": " + I18n.T(Adv.NoteOf(a.Name) ?? ""))) });
                }) != 0) return;
                var fails = new List<string>(); string warn = null;
                Dialogs.Progress(this, "앱 제거", async (pr, ct) =>
                {
                    await Task.Run(() =>
                    {
                        for (int i = 0; i < sel.Count; i++) { pr(i / (double)sel.Count, I18n.F("({0}/{1}) {2} 지우는 중…", i + 1, sel.Count, I18n.T(sel[i].Display))); var err = Adv.RemoveApp(sel[i]); if (err != null) fails.Add(I18n.T(sel[i].Display) + ": " + I18n.T(err)); else { _ppick.Remove(sel[i].Name); if (Adv.Warn != null) warn = Adv.Warn; } }
                    });
                }, false);
                if (fails.Count > 0) Dialogs.Error(this, string.Join("\n", fails));
                else Banner(I18n.F("{0}개 앱을 지웠습니다.", sel.Count) + (sel.Any(a => a.Kind == "copilot") ? " " + I18n.T("Copilot 은 로그아웃 후 완전히 사라집니다.") : "") + (warn != null ? " " + I18n.T(warn) : ""), ("닫기", () => Banner(null), false));
                Load();
            };
            undo.Click += (s, e) =>
            {
                if (_demo || !Kit.IsAdmin) return;
                var rmd = Adv.RemovedList();
                if (rmd.Count == 0) { Dialogs.Info(this, "되돌릴 앱이 없습니다. (QuickSup 으로 지운 앱만 여기에 나옵니다.)"); return; }
                int i = Dialogs.Pick(this, I18n.T("다시 설치할 앱을 고르세요. Edge · OneDrive 는 winget 으로 설치하고, 나머지는 Microsoft Store 의 앱 페이지가 열립니다 ('받기' 를 누르세요)."), rmd.Select(x => I18n.T(x.Display)).ToList(), 0, I18n.T("되돌리기"));
                if (i < 0) return;
                string err = null; var x0 = rmd[i];
                Dialogs.Progress(this, "되돌리기", async (pr, ct) => { pr(-1, I18n.F("{0} 다시 설치 중…", I18n.T(x0.Display))); err = await Task.Run(() => Adv.Restore(x0)); }, false);
                if (err != null) Dialogs.Error(this, err); else Banner(I18n.F("{0}: 다시 설치를 시작했습니다.", I18n.T(x0.Display)), ("닫기", () => Banner(null), false));
                Load();
            };
            re.Click += (s, e) => Load();
            Fill();
            if (_pkgs == null) Load();
            return page;
        }

        /// <summary>개발용: Edge 경고 창을 PNG 로 저장 (--shot-edgewarn 파일)</summary>
        public void EdgeWarningShot(string file) => EdgeWarning(file);

        /// <summary>Edge 제거 전 빨간 경고. '이해했습니다' 를 체크해야 진행</summary>
        bool EdgeWarning(string shot = null)
        {
            var t = T.Cur;
            bool other = shot == null && (_demo || Adv.OtherBrowser);
            TCheck ok = null;
            int r = Dialogs.Custom(this, I18n.T("Microsoft Edge 제거 — 위험"), null, new[] { I18n.T("Edge 제거"), I18n.T("취소") }, b =>
            {
                var big = new Font(t.Font.FontFamily, t.Font.Size * 1.15f, FontStyle.Bold);
                b.Body.Controls.Add(new Label { AutoSize = true, ForeColor = t.Danger, BackColor = Color.Transparent, Font = big, Margin = new Padding(0, 0, 0, T.Dpi(8)), Text = I18n.T("경고: Edge 는 Windows 의 일부입니다. 지우면 아래 문제가 생길 수 있습니다.") });
                b.Body.Controls.Add(new Label { AutoSize = true, ForeColor = t.Danger, BackColor = Color.Transparent, Font = t.Font, Margin = new Padding(0, 0, 0, T.Dpi(8)), Text = I18n.T(
                    "· 위젯 · 검색 · 시작 메뉴의 웹 결과 · 도움말 · 일부 설정 링크가 열리지 않거나 오류가 납니다\n" +
                    "· 새 Outlook · Teams · Microsoft 365 등 웹 기반 앱 일부가 제대로 동작하지 않을 수 있습니다\n" +
                    "· PDF 를 Edge 로 열던 경우 다른 PDF 뷰어가 필요합니다\n" +
                    "· Windows Update · Edge 업데이트가 Edge 를 다시 설치할 수 있습니다 (고급 시스템 › 'Edge 다시 설치 막기')\n" +
                    "· 이 Windows 빌드가 Edge 제거를 막고 있으면 실패할 수 있습니다\n" +
                    "· WebView2 런타임은 지우지 않습니다 — 많은 앱(카카오톡 · Teams · 게임 런처 등)이 WebView2 를 씁니다") });
                if (!other) b.Body.Controls.Add(new Label { AutoSize = true, ForeColor = t.Danger, BackColor = Color.Transparent, Font = big, Margin = new Padding(0, 0, 0, T.Dpi(8)), Text = I18n.T("다른 브라우저가 설치되어 있지 않습니다! '프로그램' 에서 Chrome · Firefox 등을 먼저 설치하세요.") });
                b.Body.Controls.Add(L.Text(I18n.T("되돌리기: 이 화면의 '되돌리기' 또는 winget install Microsoft.Edge"), true));
                ok = new TCheck(I18n.T("위험을 이해했고 Edge 를 지우겠습니다")) { Margin = new Padding(0, T.Dpi(8), 0, 0) };
                b.Body.Controls.Add(ok);
                b.CanClose = i => i != 0 || ok.Checked;
                void Red(Control c) { foreach (Control x in c.Controls) { if (x is TButton tb && tb.Text == I18n.T("Edge 제거")) { tb.Kind = BtnKind.Danger; tb.Invalidate(); } Red(x); } }
                b.Shown += (s, e) => Red(b);
                if (shot != null) b.Shown += (s, e) => { b.Refresh(); using (var bmp = new Bitmap(b.Width, b.Height)) { b.DrawToBitmap(bmp, new Rectangle(0, 0, b.Width, b.Height)); bmp.Save(shot); } b.Close(); };
            }, 600);
            return r == 0 && ok != null && ok.Checked;
        }

        // ═══════════ 보안 정책 ═══════════
        static Dictionary<string, int> _sec;
        static string _secErr;

        void BuildSecPolicy(FlowLayoutPanel f)
        {
            Header(f, "고급 시스템", SysDesc);
            var top = L.Row(SysSeg(), RestoreBtn());
            f.Controls.Add(top);

            if (_sec == null && _secErr == null)
            {
                if (_demo) _sec = new Dictionary<string, int> { ["MinimumPasswordLength"] = 0, ["MaximumPasswordAge"] = 42, ["MinimumPasswordAge"] = 0, ["PasswordHistorySize"] = 0, ["PasswordComplexity"] = 0, ["LockoutBadCount"] = 10, ["LockoutDuration"] = 10, ["ResetLockoutCount"] = 10, ["EnableGuestAccount"] = 0, ["EnableAdminAccount"] = 0, ["LSAAnonymousNameLookup"] = 0 };
                else if (Kit.IsAdmin) _sec = Adv.ReadSec(out _secErr);
                else _secErr = "관리자 권한이 필요합니다.";
            }

            // ── 계정 정책 (로컬 보안 정책 › 계정 정책 · 보안 옵션 일부) ──
            var ac = new TCard("계정 정책", "로컬 보안 정책(secpol.msc)의 암호 · 계정 잠금 정책입니다. 바꾼 값만 적용하고, 처음 바꾸기 전 정책 전체를 백업합니다.");
            var inputs = new Dictionary<string, Control>();
            if (_sec == null) Full(ac, L.Text(I18n.T(_secErr ?? "읽지 못했습니다"), true));
            else
            {
                foreach (var k in Adv.SecKeys)
                {
                    int cur = _sec.TryGetValue(k.Key, out var v) ? v : 0;
                    if (k.Bool) { var c = new TCheck(k.Name) { Checked = cur != 0 }; inputs[k.Key] = c; Full(ac, c); continue; }
                    var box = new TInput(90); box.Box.Text = cur.ToString(); inputs[k.Key] = box;
                    box.Box.KeyPress += (s, e) => { if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar) && e.KeyChar != '-') e.Handled = true; };
                    var row = L.Row(box, L.Text(I18n.T(k.Unit) + (k.Help != null ? "   " + I18n.T(k.Help) : ""), true));
                    Row(ac, k.Name, row);
                }
                var ap = new TButton("정책 적용", BtnKind.Primary, "");
                var rs = new TButton("원래 정책으로", BtnKind.Normal, "");
                rs.Enabled = Adv.SecHasBackup && !_demo;
                ap.Click += (s, e) =>
                {
                    if (_demo) return;
                    var ch = new Dictionary<string, int>();
                    foreach (var k in Adv.SecKeys)
                    {
                        int nv;
                        if (inputs[k.Key] is TCheck c) nv = c.Checked ? 1 : 0;
                        else if (!int.TryParse(((TInput)inputs[k.Key]).Box.Text.Trim(), out nv) || nv < k.Min || nv > k.Max) { Dialogs.Error(this, I18n.F("{0}: {1} ~ {2} 사이로 입력하세요.", I18n.T(k.Name), k.Min, k.Max)); return; }
                        if (!_sec.TryGetValue(k.Key, out var old) || old != nv) ch[k.Key] = nv;
                    }
                    if (ch.Count == 0) { Dialogs.Info(this, "바뀐 값이 없습니다."); return; }
                    var err = Adv.WriteSec(ch);
                    _sec = null; _secErr = null;
                    if (err != null) Dialogs.Error(this, err); else Banner(I18n.F("보안 정책 {0}개를 바꿨습니다.", ch.Count), ("닫기", () => Banner(null), false));
                    RefreshPage();
                };
                rs.Click += (s, e) =>
                {
                    if (!Dialogs.Confirm(this, "처음 바꾸기 전에 저장해 둔 보안 정책으로 되돌릴까요?", "되돌리기", "취소")) return;
                    var err = Adv.RestoreSec(); _sec = null; _secErr = null;
                    if (err != null) Dialogs.Error(this, err); else Banner(I18n.T("보안 정책을 되돌렸습니다."), ("닫기", () => Banner(null), false));
                    RefreshPage();
                };
                Full(ac, L.Row(ap, rs));
            }
            f.Controls.Add(ac);

            // ── 보안 옵션 (UAC · 로그온) ──
            var so = new TCard("보안 옵션", "사용자 계정 컨트롤과 로그온 화면 설정입니다.");
            var uac = new TCombo(360, Adv.UacNames.Select(x => (object)I18n.T(x)).ToArray()) { SelectedIndex = _demo ? 1 : Adv.UacLevel };
            Row(so, "사용자 계정 컨트롤 (UAC)", uac);
            var cad = new TCheck("로그온할 때 Ctrl+Alt+Del 누르기") { Checked = Tweaks.Matches(Adv.CadReq) };
            var hide = new TCheck("로그온 화면에 마지막 사용자 이름 숨기기") { Checked = Tweaks.Matches(Adv.HideLast) };
            var blank = new TCheck("빈 암호 계정은 이 PC 앞에서만 로그온 (원격 · 네트워크 막기)") { Checked = Tweaks.Matches(Adv.BlankPw) };
            Full(so, cad); Full(so, hide); Full(so, blank);
            var nt = new TInput(360); nt.Box.Text = _demo ? "" : Adv.Notice(true);
            var nx = new TInput(360); nx.Box.Text = _demo ? "" : Adv.Notice(false);
            Row(so, "로그온 전 알림 제목", nt);
            Row(so, "로그온 전 알림 내용", nx);
            var sa = new TButton("옵션 적용", BtnKind.Primary, "");
            sa.Enabled = Kit.IsAdmin && !_demo;
            sa.Click += (s, e) =>
            {
                try
                {
                    bool reboot = false;
                    if (uac.SelectedIndex != Adv.UacLevel)
                    {
                        if (uac.SelectedIndex >= 3 && !Dialogs.Confirm(this, "UAC 알림을 끄면 프로그램이 묻지 않고 관리자 권한을 얻습니다. 계속할까요?", "적용", "취소", true)) return;
                        reboot = (uac.SelectedIndex == 4) != (Adv.UacLevel == 4);
                        var er = Adv.SetUac(uac.SelectedIndex); if (er != null) throw new InvalidOperationException(er);
                    }
                    Adv.SetFlag(Adv.CadReq, cad.Checked); Adv.SetFlag(Adv.HideLast, hide.Checked); Adv.SetFlag(Adv.BlankPw, blank.Checked);
                    Adv.SetNotice(nt.Box.Text.Trim(), nx.Box.Text.Trim());
                    Banner(I18n.T(reboot ? "적용했습니다. UAC 를 켜거나 끈 것은 PC 를 다시 시작해야 반영됩니다." : "적용했습니다."), ("닫기", () => Banner(null), false));
                }
                catch (Exception ex) { Dialogs.Error(this, ex.Message); }
                RefreshPage();
            };
            Full(so, L.Row(sa));
            f.Controls.Add(so);

            // ── Windows 관리 도구 ──
            var tc = new TCard("Windows 관리 도구", "더 세밀하게 바꾸려면 Windows 의 관리 도구를 직접 여세요 (그룹 정책 편집기는 Pro 이상).");
            var tb = new FlowLayoutPanel { AutoSize = true, WrapContents = true, BackColor = T.Cur.Surface, Margin = Padding.Empty };
            foreach (var (txt, cmd) in new[] { ("로컬 보안 정책", "secpol.msc"), ("그룹 정책 편집기", "gpedit.msc"), ("서비스", "services.msc"), ("작업 스케줄러", "taskschd.msc"), ("컴퓨터 관리", "compmgmt.msc"), ("시스템 복원", "rstrui.exe") })
            {
                var b = new TButton(txt, BtnKind.Normal, "") { Margin = new Padding(0, 0, T.Dpi(6), T.Dpi(6)) };
                var c = cmd; b.Click += (s, e) => { try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(c) { UseShellExecute = true }); } catch (Exception ex) { Dialogs.Error(this, ex.Message); } };
                tb.Controls.Add(b);
            }
            Full(tc, tb);
            f.Controls.Add(tc);
        }
    }
}
