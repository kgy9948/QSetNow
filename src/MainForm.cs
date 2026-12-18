using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using NowKit;
using NowKit.UI;

namespace QSetNow
{
    public sealed partial class MainForm : KitForm
    {
        static List<(string k, string v)> _sum;
        static bool _appsLoaded, _appsLoading;
        static string _appsErr;
        static List<Gpu> _gpus;
        static List<BadDevice> _bad;
        static List<DriverUpdate> _drv;
        static string _drvErr;
        static bool _demo;

        static bool _customLoaded;
        public MainForm() : base(1100, 740)
        {
            if (!_customLoaded) { _customLoaded = true; try { CustomApps.Load(); } catch (Exception ex) { Kit.Log("직접 추가한 프로그램 읽기 실패: " + ex.Message); } }
            ExtraSettings = BuildLabs;
            AddPage("home", "시작", "", BuildHome);
            AddFillPage("apps", "프로그램", "", BuildApps);
            AddPage("drivers", "드라이버 · 업데이트", "", BuildDrivers);
            AddFillPage("tweaks", "최적화", "", BuildTweaks);
            AddFillPage("debloat", "블로트웨어 삭제", "", BuildDebloat);
            AddFillPage("startup", "시작 프로그램", "", BuildStartup);
            AddFillPage("system", "고급 시스템", "", BuildSystem);
            AddSettingsPage();
            if (!Kit.IsAdmin && !DevShot.On) Shown += (s, e) => Banner("관리자 권한이 없어 설치 · 드라이버 · 최적화 기능이 꺼져 있습니다. QSetNow 를 다시 실행해 권한을 허용하세요.", ("닫기", () => Banner(null), false));
        }

        // ── 시작 ──
        void BuildHome(FlowLayoutPanel f)
        {
            var t = T.Cur;
            Header(f, "새 PC 준비", "Windows 를 새로 설치한 뒤 필요한 일을 순서대로: 필수 프로그램 → 드라이버 → 최적화.");

            int n = 1;
            foreach (var (key, title, desc) in new[] {
                ("apps", "필수 프로그램 설치", "메신저 · 게임 런처 · 브라우저 · 유틸리티 · 그래픽 · 개발 도구 등 120여 종(오픈 소스 다수)을 골라 한 번에 설치하고, 이미 있는 프로그램은 최신으로 업데이트합니다."),
                ("drivers", "드라이버 · 업데이트", "그래픽 드라이버, Windows Update 의 드라이버와 보안 업데이트, 문제가 있는 장치를 확인합니다."),
                ("tweaks", "Windows 최적화", "게임 · 작업 · 사무 용도에 맞춰 설정을 바꿉니다. 바꾼 설정은 언제든 되돌릴 수 있습니다."),
                ("debloat", "Windows 블로트웨어 삭제", "Edge · Copilot · OneDrive · Xbox · Clipchamp · 뉴스 · 팁 · Teams 처럼 기본으로 깔린 앱을 골라 지웁니다. 위험한 항목은 경고하고, 지운 앱은 되돌릴 수 있습니다.") })
            {
                var c = new TCard(I18n.F("{0}. {1}", n++, I18n.T(title)), desc);
                string st = key == "apps" ? AppsStatus() : key == "tweaks" ? I18n.F("{0}개 적용됨 · 전체 {1}개", Tweaks.All.Count(x => SafeOn(x)), Tweaks.All.Count) : key == "drivers" && _bad != null ? (_bad.Count == 0 ? I18n.T("문제 있는 장치 없음") : I18n.F("문제 있는 장치 {0}개", _bad.Count)) : null;
                var go = new TButton("열기", BtnKind.Primary, "");
                var k = key; go.Click += (s, e) => ShowPage(k);
                var row = st == null ? L.Row(go) : L.Row(go, L.Text(st, true));
                Full(c, row);
                f.Controls.Add(c);
            }

            // ── 마무리 (선택, 기본 꺼짐) ──
            var fc = new TCard(I18n.F("{0}. {1}", n++, I18n.T("마무리 (선택)")), "QSetNow 를 닫을 때 — 모든 설치 · 작업이 끝난 뒤 — 실행합니다. '지금 마무리' 로 바로 할 수도 있습니다.");
            var fl = new TCheck("LauncherNow 설치 (Now 앱을 한곳에서 설치 · 업데이트)") { Checked = Finish.Launcher };
            var fr = new TCheck("QSetNow 스스로 삭제 (설치본은 제거, 포터블은 파일 삭제)") { Checked = Finish.Remove };
            fl.CheckedChanged += (s, e) => { if (!_demo) Finish.Launcher = fl.Checked; };
            fr.CheckedChanged += (s, e) => { if (!_demo) Finish.Remove = fr.Checked; };
            if (Finish.LauncherInstalled) fl.Text = I18n.T("LauncherNow 설치 (이미 설치됨)");
            Full(fc, fl); Full(fc, fr);
            var fnow = new TButton("지금 마무리", BtnKind.Normal, "");
            fnow.Click += (s, e) => { if (!Finish.Any) Dialogs.Info(this, "할 일을 먼저 체크하세요."); else RunFinish(false); };
            Full(fc, L.Row(fnow));
            f.Controls.Add(fc);
            ProfileCard(f);

            if (_sum == null) _sum = Drivers.Summary();
            var sc = new TCard("이 PC");
            foreach (var (k, v) in _sum) Row(sc, k.StartsWith("드라이브 ") ? I18n.T("드라이브") + k.Substring(4) : I18n.T(k), L.Text(v.Replace(" 남음 / ", " " + I18n.T("남음") + " / ")));
            f.Controls.Add(sc);
            if (Labs.Dns) DnsCard(f);
        }
        static bool SafeOn(Tweak t) { try { return t.IsOn; } catch { return false; } }

        /// <summary>마무리 실행. closing = 창을 닫는 중 (끝나면 닫힘)</summary>
        bool RunFinish(bool closing)
        {
            if (_demo || Finish.Done) return true;
            if (!closing && Finish.Remove && !Dialogs.Confirm(this, "마무리하면 QSetNow 가 닫히고 지워집니다. 계속할까요?", "마무리", "취소", true)) return false;
            string err = null;
            if (Finish.Launcher && !Finish.LauncherInstalled)
                Dialogs.Progress(this, "마무리", async (pr, ct) => { try { err = await Finish.InstallLauncherAsync(pr, ct); } catch (OperationCanceledException) { err = I18n.T("취소했습니다."); } catch (Exception ex) { err = ex.GetBaseException().Message; } });
            Finish.Done = true;
            if (err != null)
            {
                Dialogs.Error(this, err);
                if (Finish.Remove && !Dialogs.Confirm(this, "LauncherNow 를 설치하지 못했습니다. 그래도 QSetNow 를 지울까요?", "지우기", "남겨 두기", true)) return true;
            }
            else if (!Finish.Remove) Banner(I18n.T("LauncherNow 를 설치했습니다."), ("닫기", () => Banner(null), false));
            if (Finish.Remove)
            {
                try { Finish.ScheduleRemove(); } catch (Exception ex) { Dialogs.Error(this, ex.Message); return true; }
                if (!closing) BeginInvoke(new Action(Close));
            }
            return true;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!Rebuilding && e.CloseReason == CloseReason.UserClosing && Finish.Any && !Finish.Done && !_demo) RunFinish(true);
            base.OnFormClosing(e);
        }
        static string AppsStatus()
        {
            if (!_appsLoaded) return _appsLoading ? I18n.T("설치 상태 확인 중…") : null;
            int inst = Apps.All.Count(a => a.Installed), up = Apps.All.Count(a => a.Update);
            return up > 0 ? I18n.F("{0}개 설치됨 · 업데이트 {1}개", inst, up) : I18n.F("{0}개 설치됨", inst);
        }

        // ── 목록 페이지 틀 ──
        Control ListFrame(string title, string desc, TList list, out FlowLayoutPanel tools, out Label status)
        {
            var t = T.Cur;
            var p = new Panel { BackColor = t.Window, Padding = new Padding(T.Dpi(28), T.Dpi(20), T.Dpi(20), T.Dpi(14)) };
            var head = new FlowLayoutPanel { Dock = DockStyle.Top, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true, BackColor = t.Window };
            Header(head, title, desc);
            var tl = tools = new FlowLayoutPanel { AutoSize = true, WrapContents = true, BackColor = t.Window, Margin = new Padding(0, 0, 0, T.Dpi(10)) };
            head.Controls.Add(tl);
            status = new Label { Dock = DockStyle.Bottom, Height = T.Fh(30), ForeColor = t.SubText, BackColor = t.Window, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
            var frame = new Panel { Dock = DockStyle.Fill, BackColor = t.Border, Padding = new Padding(1) };
            list.Dock = DockStyle.Fill; list.SetRowHeight(32);
            frame.Controls.Add(list);
            p.Controls.Add(frame); p.Controls.Add(status); p.Controls.Add(head);
            p.Resize += (s, e) => tl.MaximumSize = new Size(Math.Max(100, p.ClientSize.Width - p.Padding.Horizontal), 0);
            return p;
        }

        // ── 프로그램 ──
        static readonly HashSet<string> _picked = new HashSet<string>();
        static string _appsFilter = "";
        Control BuildApps()
        {
            var t = T.Cur;
            var list = new TList { Checkable = true, Sortable = false };
            list.Col("프로그램", 220).Col("상태", 130).Col("버전", 120).Col("설명", 360);
            var page = ListFrame("필수 프로그램", "체크한 프로그램을 winget(Windows 앱 설치 관리자)으로 설치합니다. 이미 설치된 프로그램은 최신 버전으로 업데이트합니다.", list, out var tools, out var status);
            var go = new TButton("체크한 항목 설치 · 업데이트", BtnKind.Primary, "");
            var pop = new TButton("인기 항목 체크", BtnKind.Normal, "");
            var upd = new TButton("업데이트 있는 항목 체크", BtnKind.Normal, "");
            var none = new TButton("체크 해제", BtnKind.Normal, "");
            var re = new TButton("새로 고침", BtnKind.Normal, "");
            var find = new TInput(170); find.Box.Text = _appsFilter;
            var findL = new Label { Text = I18n.T("찾기"), AutoSize = true, ForeColor = t.SubText, Margin = new Padding(0, T.Dpi(8), T.Dpi(4), 0) };
            var more = new TButton("winget 에서 더 찾기", BtnKind.Normal, "");
            var findBox = new FlowLayoutPanel { AutoSize = true, WrapContents = false, BackColor = t.Window, Margin = Padding.Empty };   // '찾기' 와 입력 칸이 줄바꿈으로 갈리지 않게
            findBox.Controls.Add(findL); findBox.Controls.Add(find);
            tools.Controls.AddRange(new Control[] { go, pop, upd, none, findBox, more, re });
            if (Labs.UpgradeAll)
            {
                var all = new TButton("🧪 모두 업데이트", BtnKind.Normal, "");
                all.Click += (s, e) => { if (_appsLoading) return; UpgradeAllApps(); };
                all.Enabled = Kit.IsAdmin && !_demo;
                tools.Controls.Add(all);
            }

            bool Hit(AppItem a)
            {
                string q = _appsFilter.Trim();
                return q.Length == 0 || new[] { a.Name, I18n.T(a.Name), a.Desc, I18n.T(a.Desc), a.Id, a.Cat, I18n.T(a.Cat) }.Any(x => x != null && x.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0);
            }
            void Fill()
            {
                var rows = new List<TRow>();
                foreach (var g in Apps.All.Where(Hit).GroupBy(a => a.Cat))
                {
                    rows.Add(new TRow(null, I18n.T(g.Key)) { Header = true });
                    foreach (var a in g)
                    {
                        string st = !_appsLoaded ? (_appsLoading ? I18n.T("확인 중…") : "") : a.Update ? I18n.T("업데이트 있음") : a.Installed ? I18n.T("설치됨") : I18n.T("설치 안 됨");
                        rows.Add(new TRow(a, I18n.T(a.Name), st, a.Version ?? "", (a.Oss ? "[" + I18n.T("오픈 소스") + "] " : "") + I18n.T(a.Desc)) { Checked = _picked.Contains(a.Id), Fore = a.Update ? t.Warn : a.Installed ? (Color?)t.SubText : null });
                    }
                }
                if (rows.Count == 0) rows.Add(new TRow(null, I18n.F("'{0}' 은(는) 목록에 없습니다 — 'winget 에서 더 찾기' 로 찾아보세요", _appsFilter.Trim())) { Header = true });
                list.SetRows(rows);
                Status();
            }
            void Status()
            {
                int c = _picked.Count;
                status.Text = (_appsErr != null ? I18n.T(_appsErr) + "  ·  " : "") + (_appsLoaded ? AppsStatus() + "  ·  " : "") + I18n.F("{0}개 체크함", c);
                go.Enabled = c > 0 && Kit.IsAdmin && !_appsLoading;
            }
            list.CheckedChanged += () => { foreach (var r in list.Rows) if (r.Tag is AppItem a) { if (r.Checked) _picked.Add(a.Id); else _picked.Remove(a.Id); } Status(); };   // 찾기로 가려진 항목의 체크는 그대로
            list.RowActivated += r => { if (r.Tag is AppItem a) { r.Checked = !r.Checked; list.RefreshRows(); if (r.Checked) _picked.Add(a.Id); else _picked.Remove(a.Id); Status(); } };
            pop.Click += (s, e) => { foreach (var a in Apps.All.Where(x => x.Popular && !x.Installed)) _picked.Add(a.Id); Fill(); };
            upd.Click += (s, e) => { foreach (var a in Apps.All.Where(x => x.Update)) _picked.Add(a.Id); Fill(); };
            none.Click += (s, e) => { _picked.Clear(); Fill(); };
            find.Box.TextChanged += (s, e) => { _appsFilter = find.Box.Text; Fill(); };
            more.Click += (s, e) => FindMore(_appsFilter.Trim());
            re.Click += (s, e) => { _appsLoaded = false; LoadApps(); };
            go.Click += (s, e) => InstallPicked();
            list.RowMenu = r =>
            {
                if (!(r.Tag is AppItem a)) return null;
                var m = new ContextMenuStrip();
                m.Items.Add(I18n.T("이 프로그램만 설치 · 업데이트"), null, (s2, e2) => InstallList(new List<AppItem> { a })).Enabled = Kit.IsAdmin;
                m.Items.Add(I18n.T("winget 에서 정보 보기"), null, (s2, e2) => Kit.Open("https://winstall.app/apps/" + a.Id)).Enabled = a.Source == "winget";
                if (a.Cat == CustomApps.Cat) m.Items.Add(I18n.T("목록에서 빼기 (프로그램은 그대로)"), null, (s2, e2) => { CustomApps.Remove(a); _picked.Remove(a.Id); Fill(); });
                return m;
            };
            Fill();
            _fillApps = Fill;
            if (!_appsLoaded && !_appsLoading) LoadApps();
            return page;
        }
        Action _fillApps;
        protected override void OnLeavePage(string key) { if (key == "apps") _fillApps = null; }

        async void LoadApps()
        {
            if (_demo) { _appsLoaded = true; _fillApps?.Invoke(); return; }
            _appsLoading = true; _fillApps?.Invoke();
            _appsErr = await Task.Run(() => { try { return Apps.Refresh(); } catch (Exception ex) { return ex.Message; } });
            _appsLoading = false; _appsLoaded = true;
            if (IsDisposed) return;
            _fillApps?.Invoke();
            if (_appsErr != null && !Apps.HasWinget)
                Banner("winget(앱 설치 관리자)이 없어 프로그램을 설치할 수 없습니다. 지금 받아 설치할까요?", ("winget 설치", InstallWinget, true), ("닫기", () => Banner(null), false));
        }

        void InstallWinget()
        {
            Banner(null);
            string err = null;
            Dialogs.Progress(this, "winget 설치", async (pr, ct) =>
            {
                pr(0, "앱 설치 관리자 받는 중…");
                err = await Apps.InstallWingetAsync(new Progress<double>(p => pr(p * 0.8, null)), ct);
                pr(1, "설치 완료");
            });
            if (err != null) Dialogs.Error(this, err);
            else { _appsLoaded = false; LoadApps(); }
        }

        void InstallPicked() => InstallList(Apps.All.Where(a => _picked.Contains(a.Id)).ToList());

        void InstallList(List<AppItem> items)
        {
            if (items.Count == 0) return;
            if (!Dialogs.Confirm(this, I18n.F("{0}개 프로그램을 설치 · 업데이트합니다:\n{1}\n\n각 프로그램의 사용권 계약에 동의한 것으로 처리됩니다. 설치 중에는 다른 창이 잠깐 뜰 수 있습니다.", items.Count, string.Join(", ", items.Select(a => I18n.T(a.Name)))), "설치", "취소")) return;
            var results = new List<(AppItem a, string err)>();
            List<string> cleaned = null;
            bool finished = Dialogs.Progress(this, "프로그램 설치", async (pr, ct) =>
            {
                await Task.Run(() =>
                {
                    var snap = Labs.Shortcuts && !_demo ? Labs.Snapshot(Labs.DesktopDirs) : null; var t0 = DateTime.Now;
                    try
                    {
                    if (Labs.Parallel && items.Count > 1) { InstallParallel(items, results, pr, ct); }
                    else
                    for (int i = 0; i < items.Count; i++)
                    {
                        ct.ThrowIfCancellationRequested();
                        var a = items[i]; double b = i / (double)items.Count, span = 1.0 / items.Count;
                        string head = I18n.F("({0}/{1}) {2}", i + 1, items.Count, I18n.T(a.Name));
                        pr(b, head + " — " + I18n.T(a.Installed ? "업데이트 중…" : "설치 중…"));
                        var err = Apps.Install(a, line =>
                        {
                            var m = System.Text.RegularExpressions.Regex.Match(line, @"(\d{1,3})\s*%");
                            if (m.Success) pr(b + span * Math.Min(100, int.Parse(m.Groups[1].Value)) / 100.0 * 0.9, null);
                            else if (line.Length < 90) pr(-1, head + " — " + line);
                        }, ct);
                        results.Add((a, err));
                        if (err == null) { a.Installed = true; a.Update = false; _picked.Remove(a.Id); }
                    }
                    }
                    finally { if (snap != null) try { cleaned = Labs.CleanNew(snap, Labs.DesktopDirs, t0); } catch { } }
                    pr(1, "확인 중…");
                    try { Apps.Refresh(); } catch { }
                });
            });
            int ok = results.Count(r => r.err == null);
            var fail = results.Where(r => r.err != null).ToList();
            _fillApps?.Invoke();
            if (results.Count == 0) return;
            if (finished && Labs.AutoShutdown && !_demo) LabAutoShutdown(ok, fail.Count);
            string tail = cleaned != null && cleaned.Count > 0 ? " " + I18n.F("🧪 새 바탕 화면 바로 가기 {0}개를 휴지통으로 옮겼습니다: {1}", cleaned.Count, string.Join(", ", cleaned.Take(6)) + (cleaned.Count > 6 ? " …" : "")) : "";
            if (fail.Count == 0) Banner(I18n.F("{0}개 프로그램을 설치 · 업데이트했습니다.", ok) + tail, ("닫기", () => Banner(null), false));
            else if (tail.Length > 0) Banner(tail.Trim(), ("닫기", () => Banner(null), false));
            if (fail.Count > 0) Dialogs.Info(this, I18n.F("성공 {0}개 · 실패 {1}개\n\n{2}", ok, fail.Count, string.Join("\n", fail.Select(r => I18n.T(r.a.Name) + ": " + I18n.T(r.err)))), I18n.T("설치 결과"));
        }

        // ── 드라이버 ──
        void BuildDrivers(FlowLayoutPanel f)
        {
            var t = T.Cur;
            Header(f, "드라이버 · 업데이트", "그래픽 드라이버는 제조사 앱으로, 나머지는 Windows Update 로 받는 것이 가장 안전합니다.");
            if (_gpus == null) _gpus = Drivers.Gpus();
            if (_bad == null) _bad = Drivers.Problems();
            WinUpdateCard(f);

            // 그래픽
            var gc = new TCard("그래픽 카드");
            if (_gpus.Count == 0) Full(gc, L.Text("그래픽 카드를 찾지 못했습니다", true));
            foreach (var g in _gpus)
            {
                Row(gc, g.Vendor == "nvidia" ? "NVIDIA" : g.Vendor == "amd" ? "AMD" : g.Vendor == "intel" ? "Intel" : "GPU", L.Text(g.Name + (g.Version != null ? "  ·  " + g.Version : "") + (g.Date.HasValue ? "  (" + g.Date.Value.ToString("yyyy-MM-dd") + ")" : "")));
                if (g.Date.HasValue && g.Date.Value < DateTime.Now.AddMonths(-6)) { var w = Sub(I18n.F("드라이버가 {0}개월 넘게 지났습니다. 제조사 앱에서 최신 드라이버를 받으세요.", (int)((DateTime.Now - g.Date.Value).TotalDays / 30))); w.ForeColor = t.Warn; Full(gc, w); }
                var (label, url, wg) = Drivers.VendorTool(g.Vendor);
                if (url == null) continue;
                var open = new TButton(I18n.F("{0} 받기", label), BtnKind.Primary, "");
                open.Click += (s, e) => Kit.Open(url);
                var row = new List<Control> { open };
                if (wg != null)
                {
                    var inst = new TButton(I18n.F("{0} 바로 설치", label), BtnKind.Normal, "");
                    inst.Enabled = Kit.IsAdmin;
                    inst.Click += (s, e) => InstallList(new List<AppItem> { new AppItem("드라이버", wg, label, "") });
                    row.Add(inst);
                }
                Full(gc, L.Row(row.ToArray()));
            }
            Full(gc, Sub("NVIDIA app · AMD Software · Intel 드라이버 지원 도우미가 자동 업데이트까지 맡아 줍니다."));
            f.Controls.Add(gc);

            // 문제 장치
            var bc = new TCard("문제가 있는 장치", _bad.Count == 0 ? I18n.T("모든 장치가 정상입니다") : I18n.F("{0}개 — 아래 'Windows Update 드라이버' 에서 먼저 찾아보세요", _bad.Count));
            foreach (var d in _bad.Take(12))
            {
                var l = L.Text(d.Name + "  —  " + I18n.T(Drivers.CodeText(d.Code))); l.ForeColor = d.Code == 28 ? t.Warn : t.Danger;
                Full(bc, l);
            }
            if (_bad.Count > 0) { var dm = new TButton("장치 관리자 열기", BtnKind.Normal, ""); dm.Click += (s, e) => Kit.Open("devmgmt.msc"); Full(bc, dm); }
            f.Controls.Add(bc);

            // Windows Update
            var wc = new TCard("Windows Update 드라이버", _drv == null ? I18n.T("Microsoft 서버에서 이 PC 에 맞는 새 드라이버를 찾습니다 (30초 ~ 몇 분)") : _drvErr != null ? I18n.T(_drvErr) : _drv.Count == 0 ? I18n.T("받을 드라이버가 없습니다") : I18n.F("{0}개 찾음 — 설치할 항목을 체크하세요", _drv.Count));
            if (_drv != null)
                foreach (var d in _drv)
                {
                    var cb = new TCheck(d.Title + (d.Size > 0 ? "  (" + Kit.Size(d.Size) + ")" : "")) { Checked = d.Selected };
                    var dd = d; cb.CheckedChanged += (s, e) => dd.Selected = cb.Checked;
                    Full(wc, cb);
                }
            var find = new TButton(_drv == null ? "드라이버 찾기" : "다시 찾기", _drv == null ? BtnKind.Primary : BtnKind.Normal, "");
            find.Enabled = Kit.IsAdmin;
            find.Click += (s, e) => SearchDrivers();
            var ins = new TButton("체크한 드라이버 설치", BtnKind.Primary, "");
            ins.Enabled = Kit.IsAdmin && _drv != null && _drv.Count > 0;
            ins.Click += (s, e) => InstallDrivers();
            Full(wc, _drv != null && _drv.Count > 0 ? L.Row(ins, find) : L.Row(find));
            Full(wc, Sub("Windows Update 에 올라온 드라이버는 Microsoft 가 검증한 것입니다. 그래픽 드라이버는 위 제조사 앱의 최신판이 더 새로울 수 있습니다."));
            f.Controls.Add(wc);

            // 메인보드
            string board = Drivers.Board();
            if (!string.IsNullOrWhiteSpace(board))
            {
                var mc = new TCard("메인보드 · 칩셋", board);
                var s1 = new TButton("제조사 지원 페이지 찾기", BtnKind.Normal, "");
                s1.Click += (s, e) => Kit.Open("https://www.bing.com/search?q=" + Uri.EscapeDataString(board + " support driver download"));
                Full(mc, s1);
                Full(mc, Sub("칩셋 · 랜 · 오디오 드라이버는 메인보드 제조사 지원 페이지에서 받을 수 있습니다. 대부분은 Windows Update 로도 충분합니다."));
                f.Controls.Add(mc);
            }
            var rr = new TButton("다시 확인", BtnKind.Normal, "");
            rr.Click += (s, e) => { _gpus = null; _bad = null; RefreshPage(); };
            f.Controls.Add(rr);
        }

        void SearchDrivers()
        {
            List<DriverUpdate> found = null; string err = null;
            Dialogs.Progress(this, "드라이버 찾기", async (pr, ct) =>
            {
                pr(-1, "Windows Update 에서 드라이버를 찾는 중… (몇 분 걸릴 수 있음)");
                await Task.Run(() => { try { found = Drivers.Search(ct); } catch (OperationCanceledException) { throw; } catch (Exception ex) { err = "드라이버를 찾지 못했습니다: " + ex.GetBaseException().Message; } });
                pr(1, null);
            });
            if (found == null && err == null) return; // 취소
            _drv = found ?? new List<DriverUpdate>(); _drvErr = err;
            RefreshPage();
        }

        void InstallDrivers()
        {
            var sel = _drv.Where(d => d.Selected).ToList();
            if (sel.Count == 0) { Dialogs.Info(this, "설치할 드라이버를 체크하세요."); return; }
            if (!Dialogs.Confirm(this, I18n.F("드라이버 {0}개를 받아 설치합니다. 화면이 잠깐 깜빡이거나 장치 연결이 끊길 수 있습니다.", sel.Count), "설치", "취소")) return;
            (int ok, bool reboot, string error) r = (0, false, null);
            Dialogs.Progress(this, "드라이버 설치", async (pr, ct) => { await Task.Run(() => r = Drivers.Install(sel, pr, ct)); }, false);
            _drv = null; _bad = null; _gpus = null;
            RefreshPage();
            if (r.error != null) Dialogs.Error(this, I18n.T(r.error));
            else if (r.reboot) { if (Dialogs.Confirm(this, I18n.F("드라이버 {0}개를 설치했습니다. 마무리하려면 PC 를 다시 시작해야 합니다.", r.ok), "지금 다시 시작", "나중에")) Kit.Run("shutdown.exe", "/r /t 5", 10000); }
            else Banner(I18n.F("드라이버 {0}개를 설치했습니다.", r.ok), ("닫기", () => Banner(null), false));
        }

        // ── 최적화 ──
        static readonly HashSet<string> _tpick = new HashSet<string>();
        static int _preset = -1;
        Control BuildTweaks()
        {
            var t = T.Cur;
            var list = new TList { Checkable = true, Sortable = false };
            list.Col("항목", 270).Col("상태", 110).Col("적용", 110).Col("설명", 420);
            var page = ListFrame("Windows 최적화", "용도를 고르면 알맞은 항목이 체크됩니다. 적용하기 전의 원래 값을 저장해 두므로 언제든 되돌릴 수 있습니다.", list, out var tools, out var status);
            var seg = new TSegment(Tweaks.PresetNames.Select(I18n.T).ToArray()) { Margin = new Padding(0, 0, T.Dpi(12), T.Dpi(4)) };
            if (_preset >= 0) seg.SelectedIndex = _preset; else seg.SelectedIndex = -1;
            var apply = new TButton("체크한 항목 적용", BtnKind.Primary, "");
            var revert = new TButton("체크한 항목 되돌리기", BtnKind.Normal, "");
            var all = new TButton("모두 되돌리기", BtnKind.Normal, "");
            tools.Controls.AddRange(new Control[] { seg, apply, revert, all });

            void Fill()
            {
                var rows = new List<TRow>();
                foreach (var g in Tweaks.All.GroupBy(x => x.Cat))
                {
                    rows.Add(new TRow(null, I18n.T(g.Key)) { Header = true });
                    foreach (var x in g)
                    {
                        bool on = SafeOn(x);
                        string when = x.Reboot ? I18n.T("다시 시작 후") : x.SignOut ? I18n.T("로그아웃 후") : I18n.T("바로");
                        rows.Add(new TRow(x, I18n.T(x.Name), on ? I18n.T("적용됨") : I18n.T("기본값"), when, I18n.T(x.Desc)) { Checked = _tpick.Contains(x.Id), Fore = on ? (Color?)t.Accent : null });
                    }
                }
                list.SetRows(rows);
                Status();
            }
            void Status()
            {
                int on = Tweaks.All.Count(SafeOn);
                status.Text = I18n.F("{0}개 적용됨 · {1}개 체크함 · 되돌릴 수 있는 항목 {2}개", on, _tpick.Count, Tweaks.All.Count(x => x.HasBackup));
                apply.Enabled = revert.Enabled = _tpick.Count > 0 && Kit.IsAdmin;
                all.Enabled = Kit.IsAdmin && Tweaks.All.Any(x => x.HasBackup);
            }
            seg.SelectedIndexChanged += (s, e) =>
            {
                if (seg.SelectedIndex < 0) return;
                _preset = seg.SelectedIndex; string p = Tweaks.PresetIds[_preset];
                _tpick.Clear(); foreach (var x in Tweaks.All.Where(x => x.Presets.Contains(p) && !SafeOn(x))) _tpick.Add(x.Id);
                Fill();
            };
            void Manual() { _preset = -1; seg.SelectedIndex = -1; }
            list.CheckedChanged += () => { _tpick.Clear(); foreach (var r in list.CheckedRows) if (r.Tag is Tweak x) _tpick.Add(x.Id); Manual(); Status(); };
            list.RowActivated += r => { if (r.Tag is Tweak x) { r.Checked = !r.Checked; list.RefreshRows(); if (r.Checked) _tpick.Add(x.Id); else _tpick.Remove(x.Id); Manual(); Status(); } };
            apply.Click += (s, e) => RunTweaks(Tweaks.All.Where(x => _tpick.Contains(x.Id)).ToList(), true, Fill);
            revert.Click += (s, e) => RunTweaks(Tweaks.All.Where(x => _tpick.Contains(x.Id)).ToList(), false, Fill);
            all.Click += (s, e) =>
            {
                var bk = Tweaks.All.Where(x => x.HasBackup).ToList();
                if (Dialogs.Confirm(this, I18n.F("QSetNow 가 바꾼 {0}개 항목을 모두 원래 값으로 되돌립니다.", bk.Count), "되돌리기", "취소")) RunTweaks(bk, false, Fill, true);
            };
            Fill();
            return page;
        }

        void RunTweaks(List<Tweak> items, bool on, Action refill, bool confirmed = false, HashSet<string> pick = null)
        {
            if (items.Count == 0) return;
            if (on)
            {
                var skip = items.Where(SafeOn).ToList();
                items = items.Except(skip).ToList();
                if (items.Count == 0) { Dialogs.Info(this, "체크한 항목은 이미 모두 적용되어 있습니다."); return; }
            }
            else
            {
                var nob = items.Where(x => !x.HasBackup).ToList();
                items = items.Except(nob).ToList();
                if (items.Count == 0) { Dialogs.Info(this, "체크한 항목은 QSetNow 가 바꾼 적이 없어 되돌릴 값이 없습니다."); return; }
            }
            bool risky = on && items.Any(x => x.Risky);
            if (!confirmed && on && !Dialogs.Confirm(this, I18n.F("{0}개 항목을 적용합니다:\n{1}", items.Count, string.Join("\n", items.Select(x => (x.Risky ? "⚠ " : "· ") + I18n.T(x.Name)))) + (risky ? "\n\n" + I18n.T("⚠ 표시한 항목은 보안을 낮추거나 Windows 동작을 크게 바꿉니다. 먼저 '복원 지점 만들기' 를 권합니다.") : ""), "적용", "취소", risky)) return;
            var fails = new List<string>();
            foreach (var x in items) { var err = on ? Tweaks.Apply(x) : Tweaks.Revert(x); if (err != null) fails.Add(I18n.T(x.Name) + ": " + I18n.T(err)); }
            (pick ?? _tpick).Clear();
            refill();
            bool reboot = items.Any(x => x.Reboot), signout = items.Any(x => x.SignOut);
            string tail = reboot ? I18n.T(" 일부 항목은 PC 를 다시 시작해야 적용됩니다.") : signout ? I18n.T(" 일부 항목은 로그아웃 후 다시 로그인해야 적용됩니다.") : "";
            if (fails.Count > 0) Dialogs.Error(this, I18n.F("{0}개 항목을 처리하지 못했습니다:\n{1}", fails.Count, string.Join("\n", fails)));
            Banner(I18n.F(on ? "{0}개 항목을 적용했습니다." : "{0}개 항목을 되돌렸습니다.", items.Count - fails.Count) + tail,
                reboot ? new[] { ("지금 다시 시작", (Action)(() => { if (Dialogs.Confirm(this, "열린 창을 저장했는지 확인하세요. 5초 뒤에 PC 를 다시 시작합니다.", "다시 시작", "취소")) Kit.Run("shutdown.exe", "/r /t 5", 10000); }), true), ("닫기", (Action)(() => Banner(null)), false) }
                       : new[] { ("닫기", (Action)(() => Banner(null)), false) });
        }

        // DevShot 용 예시 데이터
        // ── 시작 프로그램 ──
        static List<StartItem> _start;
        Control BuildStartup()
        {
            var t = T.Cur;
            var list = new TList { Checkable = true };
            list.Col("이름", 220).Col("상태", 90).Col("위치", 230).Col("명령", 480);
            var page = ListFrame("시작 프로그램", "Windows 에 로그온할 때 함께 켜지는 앱입니다. 끄면 다음 로그온부터 켜지지 않고, 작업 관리자의 '시작 앱' 과 같은 설정이라 언제든 다시 켤 수 있습니다.", list, out var tools, out var status);
            var on = new TButton("켜기", BtnKind.Normal, "");
            var off = new TButton("끄기", BtnKind.Primary, "");
            var loc = new TButton("파일 위치 열기", BtnKind.Normal, "");
            var re = new TButton("새로 고침", BtnKind.Normal, "");
            tools.Controls.AddRange(new Control[] { off, on, loc, re });
            if (_start == null && !_demo) _start = Startup.List();
            void Fill()
            {
                list.SetRows((_start ?? new List<StartItem>()).Select(x => new TRow(x, x.Name, I18n.T(x.Enabled ? "켜짐" : "꺼짐"), I18n.T(x.Source), x.Command) { Fore = x.Enabled ? null : (Color?)t.SubText }));
                Status();
            }
            List<StartItem> Pick() { var c = list.CheckedRows.Select(r => (StartItem)r.Tag).ToList(); if (c.Count == 0 && list.SelectedRows.FirstOrDefault()?.Tag is StartItem s) c.Add(s); return c; }
            void Status()
            {
                var all = _start ?? new List<StartItem>();
                status.Text = I18n.F("{0}개 중 {1}개 켜짐", all.Count, all.Count(x => x.Enabled)) + (Kit.IsAdmin ? "" : "   ·   " + I18n.T("모든 사용자 항목은 관리자 권한으로 실행해야 바꿀 수 있습니다"));
            }
            void Apply(bool v)
            {
                var pick = Pick();
                if (pick.Count == 0) { Dialogs.Info(this, "바꿀 항목을 체크하거나 고르세요."); return; }
                var blocked = pick.Where(x => x.NeedsAdmin && !Kit.IsAdmin).ToList();
                int n = 0; var errs = new List<string>();
                foreach (var x in pick.Except(blocked).Where(x => x.Enabled != v))
                {
                    if (_demo) { x.Enabled = v; n++; continue; }
                    try { Startup.Set(x, v); n++; } catch (Exception ex) { errs.Add(x.Name + ": " + ex.Message); }
                }
                if (blocked.Count > 0) errs.Add(I18n.F("관리자 권한이 필요해 건너뜀: {0}", string.Join(", ", blocked.Select(x => x.Name))));
                if (errs.Count > 0) Dialogs.Error(this, string.Join("\n", errs));
                if (n > 0) Banner(I18n.F(v ? "{0}개를 켰습니다 (다음 로그온부터)" : "{0}개를 껐습니다 (다음 로그온부터)", n), ("닫기", () => Banner(null), false));
                list.CheckAll(false);
                Fill();
            }
            on.Click += (s, e) => Apply(true);
            off.Click += (s, e) => Apply(false);
            loc.Click += (s, e) => { var x = Pick().FirstOrDefault(); var p = x?.Exe; if (p != null && File.Exists(p)) Kit.Reveal(p); else if (x != null) Dialogs.Info(this, I18n.F("파일을 찾지 못했습니다: {0}", x.Command)); };
            re.Click += (s, e) => { if (!_demo) _start = Startup.List(); Fill(); };
            list.RowActivated += r => { if (r.Tag is StartItem x) { list.CheckAll(false); r.Checked = true; Apply(!x.Enabled); } };
            Fill();
            return page;
        }

        public static void Demo()
        {
            _demo = true;
            _start = new List<StartItem>
            {
                new StartItem { Name = "Discord", Command = @"""C:\Users\minji\AppData\Local\Discord\Update.exe"" --processStart Discord.exe", Source = "사용자 · 레지스트리", Enabled = true },
                new StartItem { Name = "Steam", Command = @"""C:\Program Files (x86)\Steam\steam.exe"" -silent", Source = "사용자 · 레지스트리", Enabled = false },
                new StartItem { Name = "KakaoTalk", Command = @"""C:\Program Files (x86)\Kakao\KakaoTalk\KakaoTalk.exe"" -bystartup", Source = "사용자 · 레지스트리", Enabled = true },
                new StartItem { Name = "SecurityHealth", Command = @"%windir%\system32\SecurityHealthSystray.exe", Source = "모든 사용자 · 레지스트리", AllUsers = true, Enabled = true },
                new StartItem { Name = "RtkAudUService", Command = @"""C:\Windows\System32\DriverStore\FileRepository\realtekservice.inf_amd64\RtkAudUService64.exe"" -background", Source = "모든 사용자 · 레지스트리", AllUsers = true, Enabled = true },
                new StartItem { Name = "Adobe Updater Startup Utility", Command = @"""C:\Program Files (x86)\Common Files\Adobe\OOBE\PDApp\UWA\UpdaterStartupUtility.exe""", Source = "모든 사용자 · 레지스트리 (32비트)", AllUsers = true, Enabled = false },
                new StartItem { Name = "OneNote로 보내기", Command = @"C:\Users\minji\AppData\Roaming\Microsoft\Windows\Start Menu\Programs\Startup\OneNote로 보내기.lnk", Source = "사용자 · 시작 프로그램 폴더", Folder = true, Enabled = true },
            };
            _appsLoaded = true;
            foreach (var a in Apps.All)
            {
                a.Installed = new[] { "Discord.Discord", "Valve.Steam", "Google.Chrome", "7zip.7zip", "Kakao.KakaoTalk", "VideoLAN.VLC", "Microsoft.VisualStudioCode", "Microsoft.DotNet.DesktopRuntime.8" }.Contains(a.Id);
                a.Update = a.Id == "Discord.Discord" || a.Id == "Google.Chrome";
                a.Version = a.Installed ? (a.Id.GetHashCode() & 0xF) + "." + (a.Id.Length % 10) + ".0" : null;
            }
            foreach (var id in new[] { "Telegram.TelegramDesktop", "EpicGames.EpicGamesLauncher", "Discord.Discord", "Google.Chrome" }) _picked.Add(id);
            _gpus = new List<Gpu> { new Gpu { Name = "NVIDIA GeForce RTX 4070", Vendor = "nvidia", Version = "32.0.15.6094", Date = DateTime.Now.AddMonths(-9) } };
            _bad = new List<BadDevice> { new BadDevice { Name = "PCI 데이터 수집 및 신호 처리 컨트롤러", Code = 28 } };
            _drv = new List<DriverUpdate> {
                new DriverUpdate { Title = "Intel - System - 10.1.19444.8378", Size = 2L << 20 },
                new DriverUpdate { Title = "Realtek Semiconductor Corp. - Extension - 10.0.26100.21329", Size = 14L << 20 },
                new DriverUpdate { Title = "Realtek - Net - 10.68.815.2023", Size = 1L << 20, Selected = false } };
            _preset = 0;
            foreach (var x in Tweaks.All.Where(x => x.Presets.Contains("game") && !SafeOn(x))) _tpick.Add(x.Id);
        }
    }
}
