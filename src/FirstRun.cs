// 처음 설정 마법사: ① 모양 → ② 업데이트 · 마무리 → ③ 이 PC 의 용도 → ④ 실험실 → ⑤ 끝.
// 처음 켤 때 한 번 (설정에 firstrun.done 이 없을 때, 중간에 닫아도 '본 것'), 설정 › '처음 설정 다시' 로 언제든 다시.
// 단계마다 '다음' 은 그 단계에서 고른 것을 저장하고, '건너뛰기' 는 그 단계를 그대로 둔 채 넘어감.
// 아무것도 고르지 않으면 설정은 하나도 바뀌지 않음 (완료 표시만 남음).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using NowKit;
using NowKit.UI;

namespace QSetNow
{
    sealed class FirstRun : ThemedForm
    {
        public const string DoneKey = "firstrun.done";
        static readonly string[] StepNames = { "모양", "업데이트 · 마무리", "이 PC 의 용도", "실험실", "끝" };
        public const int Steps = 5;

        readonly MainForm _main;
        public int Step { get; private set; }
        readonly List<Action> _opts = new List<Action>();   // 숫자 키 1~9 로 고르는 항목 (화면 순서)
        FlowLayoutPanel _body;

        // ① 모양: 미리 보기로 바로 저장하고, 건너뛰기 · 닫기면 마지막으로 확정한 값으로 되돌림
        object _themeOk, _langOk; bool _lookDirty;
        // ② · ③ 고르는 중인 값 ('다음' 에 저장)
        bool _upAuto, _upInst, _finL, _finR;
        int _preset = -1; bool _popular, _updates;
        // ③ 에서 실제로 넣은 것 (요약용)
        int _donePreset = -1; bool _donePopular, _doneUpdates;

        public FirstRun(MainForm main)
        {
            _main = main;
            T.DpiScale = T.FormScale(this);
            Text = I18n.T("QSetNow 처음 설정");
            ShowMinMax = false; MinimizeBox = MaximizeBox = false; ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            try { Icon = Icon.ExtractAssociatedIcon(Kit.ExePath); } catch { }
            var wa = Screen.FromPoint(Cursor.Position).WorkingArea;
            ClientSize = new Size(Math.Min(T.Dpi(720), wa.Width - 40), Math.Min(T.Dpi(620), wa.Height - 40));
            MinimumSize = new Size(Math.Min(T.Dpi(560), wa.Width - 40), Math.Min(T.Dpi(460), wa.Height - 40));
            KeyPreview = true;
            _themeOk = Kit.GetRaw("theme"); _langOk = Kit.GetRaw("lang");
            LoadStep2();
            Build();
            Resize += (s, e) => FitBody();
            FormClosing += (s, e) => { if (_lookDirty) RestoreLook(false); };
        }

        void LoadStep2() { _upAuto = Updater.AutoCheck; _upInst = Updater.AutoInstall; _finL = Finish.Launcher; _finR = Finish.Remove; }

        // ── 이동 ──
        public void GoTo(int s) { Step = Math.Max(0, Math.Min(Steps - 1, s)); if (Step == 1) LoadStep2(); Build(); }
        public void Next()
        {
            Commit();
            if (Step >= Steps - 1) { Close(); return; }
            GoTo(Step + 1);
        }
        public void Skip()
        {
            if (Step == 0 && _lookDirty) RestoreLook();
            if (Step == 2) { _preset = -1; _popular = _updates = false; }
            if (Step >= Steps - 1) { Close(); return; }
            GoTo(Step + 1);
        }
        public void Back() { if (Step == 0) return; if (Step == 1 && _lookDirty) RestoreLook(); GoTo(Step - 1); }
        /// <summary>지금 단계의 i 번째 항목을 고름 (라디오는 선택, 체크는 켜기 · 끄기)</summary>
        public void Toggle(int i) { if (i >= 0 && i < _opts.Count) _opts[i](); }

        void Commit()
        {
            switch (Step)
            {
                case 0: _themeOk = Kit.GetRaw("theme"); _langOk = Kit.GetRaw("lang"); _lookDirty = false; break;
                case 1:
                    SetIf("update.auto", _upAuto, true); SetIf("update.install", _upInst, true);
                    SetIf("finish.launcher", _finL, false); SetIf("finish.remove", _finR, false);
                    break;
                case 2:
                    if (_preset >= 0 || _popular || _updates) _main?.ApplyWizardPicks(_preset, _popular, _updates);
                    _donePreset = _preset; _donePopular = _popular; _doneUpdates = _updates;
                    break;
            }
        }
        static void SetIf(string k, bool v, bool def) { if (Kit.GetBool(k, def) != v) Kit.Set(k, v); }

        void PreviewLook(string key, string value)
        {
            if (Kit.Get(key, "auto") == value) return;
            Kit.Set(key, value); _lookDirty = true;
            Kit.ApplyTheme(); I18n.Init(Kit.Get("lang", "auto"));
            BeginInvoke(new Action(Build));   // 누른 컨트롤의 이벤트가 끝난 뒤 새로 그림
        }
        void RestoreLook(bool rebuild = true)
        {
            Kit.Set("theme", _themeOk); Kit.Set("lang", _langOk); _lookDirty = false;
            Kit.ApplyTheme(); I18n.Init(Kit.Get("lang", "auto"));
            if (rebuild && !IsDisposed) Build();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys k)
        {
            switch (k)
            {
                case Keys.Enter: Next(); return true;
                case Keys.Escape: Close(); return true;
                case Keys.Back: case Keys.Alt | Keys.Left: case Keys.Control | Keys.Left: Back(); return true;
                case Keys.Control | Keys.Right: Skip(); return true;
            }
            var kc = k & Keys.KeyCode;
            if ((k & Keys.Modifiers) == 0 && (kc >= Keys.D1 && kc <= Keys.D9 || kc >= Keys.NumPad1 && kc <= Keys.NumPad9))
            { Toggle(kc >= Keys.NumPad1 ? kc - Keys.NumPad1 : kc - Keys.D1); return true; }
            if ((k & Keys.Modifiers) == 0 && (kc == Keys.D0 || kc == Keys.NumPad0)) { Toggle(9); return true; }   // 열 번째 항목
            return base.ProcessCmdKey(ref msg, k);
        }

        // ── 화면 ──
        void Build()
        {
            if (IsDisposed) return;
            var t = T.Cur;
            SuspendLayout();
            foreach (var c in Controls.Cast<Control>().ToList()) { Controls.Remove(c); c.Dispose(); }
            BackColor = t.Window; ForeColor = t.Text; Font = t.Font;
            Padding = new Padding(0, TitleH, 0, 0);
            Text = I18n.T("QSetNow 처음 설정");
            _opts.Clear();

            var root = new Panel { Dock = DockStyle.Fill, BackColor = t.Window, Padding = new Padding(T.Dpi(28), T.Dpi(12), T.Dpi(20), T.Dpi(12)) };
            // 단계 표시
            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = true, BackColor = t.Window, Padding = new Padding(0, 0, 0, T.Dpi(4)) };
            for (int i = 0; i < Steps; i++)
                bar.Controls.Add(new Label
                {
                    AutoSize = true, BackColor = Color.Transparent, Text = (i + 1) + ". " + I18n.T(StepNames[i]),
                    ForeColor = i == Step ? t.Accent : i < Step ? t.Text : t.SubText, Font = i == Step ? t.Bold : t.Small,
                    Margin = new Padding(0, T.Dpi(i == Step ? 0 : 1), T.Dpi(14), 0),
                });
            var line = new Panel { Dock = DockStyle.Top, Height = Math.Max(2, T.Dpi(3)), BackColor = t.Border, Margin = Padding.Empty };
            var fillLine = new Panel { Dock = DockStyle.Left, BackColor = t.Accent, Width = 1 };
            line.Controls.Add(fillLine);
            line.Resize += (s, e) => fillLine.Width = line.Width * (Step + 1) / Steps;
            var gap = new Panel { Dock = DockStyle.Top, Height = T.Dpi(14), BackColor = t.Window };

            _body = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = t.Window, Padding = new Padding(0, 0, T.Dpi(8), 0) };

            // 아래 단추
            var bottom = new Panel { Dock = DockStyle.Bottom, Height = Math.Max(T.Fh(58), T.Ch(32) + T.Dpi(30)), BackColor = t.Window };
            var sep = new Panel { Dock = DockStyle.Top, Height = 1, BackColor = t.Border };
            var left = new FlowLayoutPanel { Dock = DockStyle.Left, AutoSize = true, WrapContents = false, BackColor = t.Window, Padding = new Padding(0, T.Dpi(13), 0, 0) };
            var right = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, WrapContents = false, BackColor = t.Window, Padding = new Padding(0, T.Dpi(13), 0, 0) };
            var back = new TButton("이전", BtnKind.Normal) { Enabled = Step > 0 };
            back.Click += (s, e) => Back();
            left.Controls.Add(back);
            if (Step < Steps - 1)
            {
                var skip = new TButton("건너뛰기", BtnKind.Normal);
                skip.Click += (s, e) => Skip();
                right.Controls.Add(skip);
            }
            var next = new TButton(Step < Steps - 1 ? "다음" : "시작하기", BtnKind.Primary) { Margin = Padding.Empty };
            next.Click += (s, e) => Next();
            right.Controls.Add(next);
            var hint = new Label { UseMnemonic = false, Dock = DockStyle.Fill, ForeColor = t.SubText, BackColor = t.Window, Font = t.Small, TextAlign = ContentAlignment.MiddleCenter, AutoEllipsis = true, Padding = new Padding(0, T.Dpi(12), 0, 0),
                Text = I18n.T("Enter 다음 · Backspace 이전 · Ctrl+→ 건너뛰기 · 1~9 · 0 고르기 · Esc 닫기") };
            bottom.Controls.Add(hint); bottom.Controls.Add(left); bottom.Controls.Add(right); bottom.Controls.Add(sep);

            root.Controls.Add(_body); root.Controls.Add(gap); root.Controls.Add(line); root.Controls.Add(bar); root.Controls.Add(bottom);
            Controls.Add(root);

            switch (Step)
            {
                case 0: BuildLook(); break;
                case 1: BuildUpdate(); break;
                case 2: BuildUse(); break;
                case 3: BuildLabs(); break;
                default: BuildDone(); break;
            }
            ResumeLayout(true);
            FitBody();
            Invalidate(true);
        }

        void FitBody()
        {
            if (_body == null || _body.IsDisposed) return;
            int w = Math.Max(T.Dpi(300), _body.ClientSize.Width - _body.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth);
            _body.SuspendLayout();
            foreach (Control c in _body.Controls)
            {
                if (c is TCard card) card.SetWidth(w);
                else if (c is Label l) l.MaximumSize = new Size(Math.Max(T.Dpi(120), w - l.Margin.Left), 0);
            }
            _body.ResumeLayout(true);
        }

        // 화면 조각
        void Title(string title, string desc)
        {
            var t = T.Cur;
            _body.Controls.Add(new Label { UseMnemonic = false, Text = I18n.T(title), AutoSize = true, Font = t.Header, ForeColor = t.Text, BackColor = Color.Transparent, Margin = new Padding(0, 0, 0, T.Dpi(4)) });
            if (desc != null) _body.Controls.Add(new Label { UseMnemonic = false, Text = I18n.T(desc), AutoSize = true, ForeColor = t.SubText, BackColor = Color.Transparent, Margin = new Padding(0, 0, 0, T.Dpi(12)) });
        }
        void Section(string s)
        {
            var t = T.Cur;
            _body.Controls.Add(new Label { UseMnemonic = false, Text = I18n.T(s), AutoSize = true, Font = t.Bold, ForeColor = t.Text, BackColor = Color.Transparent, Margin = new Padding(0, T.Dpi(10), 0, T.Dpi(2)) });
        }
        Label Note(string s, int indent = 0, Color? color = null)
        {
            var t = T.Cur;
            var l = new Label { UseMnemonic = false, Text = I18n.T(s), AutoSize = true, Font = t.Small, ForeColor = color ?? t.SubText, BackColor = Color.Transparent, Margin = new Padding(T.Dpi(indent), 0, 0, T.Dpi(6)) };
            _body.Controls.Add(l);
            return l;
        }
        TCheck Opt(string text, bool on, Action<bool> changed, string group = null)
        {
            var cb = new TCheck(I18n.T(text).Replace("&", "&&"), group != null, group ?? "g") { Checked = on, Margin = new Padding(0, T.Dpi(3), 0, T.Dpi(3)) };
            cb.CheckedChanged += (s, e) => { if (group == null || cb.Checked) changed(cb.Checked); };
            _body.Controls.Add(cb);
            _opts.Add(() => cb.Checked = group != null || !cb.Checked);
            return cb;
        }

        // ① 모양
        void BuildLook()
        {
            Title("QSetNow 에 오신 것을 환영합니다", "새 PC 준비를 시작하기 전에 몇 가지만 고르세요. 모든 단계는 건너뛸 수 있고, 아무것도 고르지 않으면 지금 기본값 그대로입니다. 설정 › '처음 설정 다시' 로 언제든 다시 열 수 있습니다.");
            Section("테마");
            string th = Kit.Get("theme", "auto");
            foreach (var k in Kit.ThemeChoices) { var key = k; Opt(Kit.ThemeLabel(k), th == k, on => PreviewLook("theme", key), "fr.theme"); }
            Note("고르면 바로 미리 보입니다. 자동은 Windows 의 밝은 / 어두운 모드를 따라갑니다.", 28);
            Section("언어");
            string lg = Kit.Get("lang", "auto");
            var langs = new[] { ("auto", "자동 (Windows 언어)"), ("ko", "한국어"), ("en", "English") };
            foreach (var (k, name) in langs) { var key = k; Opt(name, lg == k, on => PreviewLook("lang", key), "fr.lang"); }
        }

        // ② 업데이트 · 마무리 (QSetNow 는 Windows 와 함께 켜지거나 트레이에 남지 않음)
        void BuildUpdate()
        {
            Title("업데이트 · 마무리", "QSetNow 는 Windows 와 함께 켜지지 않고 트레이에도 남지 않습니다. 새 버전 확인과, 모든 작업을 끝내고 창을 닫을 때 할 일을 고르세요.");
            Section("업데이트");
            Opt("자동으로 확인 (하루 한 번)", _upAuto, v => _upAuto = v);
            Opt("받아 둔 새 버전을 창을 닫을 때 자동 설치", _upInst, v => _upInst = v);
            Note("GitHub 릴리스에서 새 버전을 확인합니다. 둘 다 기본으로 켜져 있습니다.", 28);
            Section("마무리 (QSetNow 를 닫을 때)");
            Opt("LauncherNow 설치 (Now 앱을 한곳에서 설치 · 업데이트)", _finL, v => _finL = v);
            Opt("QSetNow 스스로 삭제 (설치본은 제거, 포터블은 파일 삭제)", _finR, v => _finR = v);
            Note("기본은 둘 다 꺼짐. 모든 설치 · 작업이 끝난 뒤 창을 닫을 때 실행되고, '시작' 페이지에서 바꾸거나 바로 마무리할 수 있습니다.", 28);
        }

        // ③ 이 PC 의 용도
        void BuildUse()
        {
            Title("이 PC 의 용도", "고른 용도에 맞는 최적화 항목과 프로그램을 미리 체크해 둡니다. 실제 설치 · 적용은 각 페이지에서 직접 누를 때만 합니다.");
            Section("용도 (최적화 미리 체크)");
            Opt("고르지 않음", _preset < 0, on => _preset = -1, "fr.use");
            for (int i = 0; i < Tweaks.PresetIds.Length; i++)
            {
                int idx = i; string id = Tweaks.PresetIds[i];
                var list = Tweaks.All.Where(x => x.Presets.Contains(id)).ToList();
                Opt(I18n.F("{0} — 최적화 {1}개", I18n.T(Tweaks.PresetNames[i]), list.Count), _preset == i, on => _preset = idx, "fr.use");
                Note(string.Join(" · ", list.Take(5).Select(x => I18n.T(x.Name))) + (list.Count > 5 ? " …" : ""), 28);
            }
            Section("프로그램 (미리 체크)");
            Opt("인기 프로그램 미리 체크 (설치 안 된 것만)", _popular, v => _popular = v);
            Opt("업데이트가 있는 프로그램 미리 체크", _updates, v => _updates = v);
            Note("설치 상태를 확인한 뒤(winget) '프로그램' 페이지에 체크됩니다. 설치는 '체크한 항목 설치 · 업데이트' 를 눌러야 합니다.", 28);
        }

        // ④ 실험실
        void BuildLabs()
        {
            var t = T.Cur;
            Title("실험실", "기본으로 모두 꺼져 있습니다. 켜 보고 싶은 것만 고르세요.");
            Note("실험 기능은 불안정하거나 예고 없이 바뀌거나 빠질 수 있습니다. 문제가 생기면 끄세요.", 0, t.Warn);
            foreach (var (key, name, desc, _) in MainForm.LabItems)
            {
                TCheck cb = null; bool busy = false;
                cb = Opt(name, Kit.GetBool(key, false), on =>
                {
                    if (busy) return;
                    bool r = _main != null ? _main.ToggleLab(this, key, on) : on;
                    if (_main == null) Kit.Set(key, on);
                    if (r != cb.Checked) { busy = true; cb.Checked = r; busy = false; }
                });
                Note(desc, 28);
            }
            Note("[시스템] 항목은 켤 때 무엇을 바꾸는지 경고 창이 뜨고, 원래 값을 저장해 둡니다. 설정 › 실험실에서 언제든 끄거나 '모두 되돌리기' 할 수 있고, QSetNow 를 제거할 때도 자동으로 되돌립니다.");
        }

        // ⑤ 끝
        void BuildDone()
        {
            Title("준비가 끝났습니다", "고른 내용입니다. 모두 설정에서 언제든 바꿀 수 있습니다 (설정 › '처음 설정 다시').");
            var c = new TCard("요약");
            string On(bool b) => I18n.T(b ? "켜짐" : "꺼짐");
            KitForm.Row(c, I18n.T("테마"), L.Text(I18n.T(Kit.ThemeLabel(Kit.Get("theme", "auto")))));
            string lg = Kit.Get("lang", "auto");
            KitForm.Row(c, I18n.T("언어"), L.Text(lg == "ko" ? "한국어" : lg == "en" ? "English" : I18n.T("자동 (Windows 언어)")));
            KitForm.Row(c, I18n.T("업데이트"), L.Text(I18n.F("자동 확인 {0} · 닫을 때 자동 설치 {1}", On(Updater.AutoCheck), On(Updater.AutoInstall))));
            var fin = new List<string>();
            if (Finish.Launcher) fin.Add(I18n.T("LauncherNow 설치"));
            if (Finish.Remove) fin.Add(I18n.T("QSetNow 스스로 삭제"));
            KitForm.Row(c, I18n.T("마무리"), L.Text(fin.Count == 0 ? I18n.T("없음") : string.Join(" · ", fin)));
            var use = new List<string>();
            if (_donePreset >= 0) use.Add(I18n.F("{0} 최적화 체크", I18n.T(Tweaks.PresetNames[_donePreset])));
            if (_donePopular) use.Add(I18n.T("인기 프로그램 체크"));
            if (_doneUpdates) use.Add(I18n.T("업데이트 있는 프로그램 체크"));
            KitForm.Row(c, I18n.T("용도"), L.Text(use.Count == 0 ? I18n.T("고르지 않음") : string.Join(" · ", use)));
            var labs = MainForm.LabItems.Where(x => Kit.GetBool(x.key, false)).Select(x => I18n.T(x.name).Replace("🧪 ", "").Replace("  [시스템]", "").Replace("  [System]", "")).ToList();
            var lv = L.Text(labs.Count == 0 ? I18n.T("모두 꺼짐") : string.Join(", ", labs)); lv.UseMnemonic = false;
            KitForm.Row(c, I18n.T("실험실"), lv);
            _body.Controls.Add(c);
            if (use.Count > 0) Note("체크해 둔 프로그램 · 최적화는 '프로그램' · '최적화' 페이지에서 '설치' · '적용' 을 눌러야 실제로 바뀝니다.");
            Note("'시작하기' 를 누르면 '시작' 페이지에서 필수 프로그램 → 드라이버 → 최적화 순서로 진행할 수 있습니다.");
        }

        // ═══════════ 시험 · 화면 확인 (포터블 사본에서만: 이 PC 의 실제 설정을 건드리지 않음) ═══════════

        /// <summary>업데이트로 처음 이 버전을 켠 기존 사용자: 데이터 폴더에 무엇이 있으면 마법사를 띄우지 않음</summary>
        public static void MarkExistingUser()
        {
            if (Kit.GetRaw(DoneKey) != null) return;
            try { if (Directory.EnumerateFileSystemEntries(Kit.DataDir).Any()) Kit.Set(DoneKey, true); } catch { }
        }
        public static bool Needed => !Kit.GetBool(DoneKey, false);

        static void Pump(int ms) { var end = DateTime.Now.AddMilliseconds(ms); while (DateTime.Now < end) { Application.DoEvents(); System.Threading.Thread.Sleep(15); } }
        static readonly Point Off = new Point(-20000, -20000);   // 화면 밖 (사용자 화면에 창이 보이지 않게)
        static void Save(Form f, string path)
        {
            using (var bmp = new Bitmap(f.Width, f.Height))
            {
                f.DrawToBitmap(bmp, new Rectangle(0, 0, f.Width, f.Height));
                // 바깥 테두리(WM_PRINT 가 그리는 기본 제목 줄)는 빼고 앱이 직접 그리는 클라이언트 영역만
                var o = f.PointToScreen(Point.Empty); var r = new Rectangle(o.X - f.Left, o.Y - f.Top, f.ClientSize.Width, f.ClientSize.Height);
                r.Intersect(new Rectangle(0, 0, bmp.Width, bmp.Height));
                using (var c = bmp.Clone(r, bmp.PixelFormat)) c.Save(path, ImageFormat.Png);
            }
        }
        static bool PortableOnly()
        {
            if (Kit.Portable) return true;
            Console.Error.WriteLine("portable copy only (put portable.txt next to the exe) — refusing to touch real settings");
            return false;
        }

        /// <summary>QSetNow.exe --shot-firstrun &lt;폴더&gt; [--en] : 마법사 5단계 + 설정 페이지를 화면 밖에서 그려 PNG 로</summary>
        public static int ShotMain(string[] args)
        {
            if (!PortableOnly()) return 2;
            DevShot.On = true;
            string dir = args[1]; Directory.CreateDirectory(dir);
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            bool en = args.Contains("--en");
            Kit.Set("lang", en ? "en" : "ko"); I18n.Init(en ? "en" : "ko");
            MainForm.Demo();
            foreach (var th in new[] { "light", "dark", "claude-light" })
            {
                Kit.Set("theme", th); Kit.ApplyTheme();
                var m = new MainForm { StartPosition = FormStartPosition.Manual, Location = Off, ShowInTaskbar = false };
                m.Show(); Pump(400);
                m.ShowPage("settings"); Pump(400);
                Save(m, Path.Combine(dir, "settings-" + th + (en ? "-en" : "") + ".png"));
                var w = new FirstRun(m) { StartPosition = FormStartPosition.Manual, Location = Off };
                w.Show(m); Pump(300);
                for (int s = 0; s < Steps; s++)
                {
                    w.GoTo(s); Pump(300);
                    Save(w, Path.Combine(dir, "firstrun-" + (s + 1) + "-" + th + (en ? "-en" : "") + ".png"));
                }
                w.Close(); w.Dispose();
                m.MarkRebuilding(); m.Close(); m.Dispose(); Pump(200);
            }
            return 0;
        }

        /// <summary>QSetNow.exe --test-firstrun &lt;결과 파일&gt; : 마법사 동작 시험 (포터블 · 빈 데이터 폴더에서)</summary>
        public static int TestMain(string[] args)
        {
            if (!PortableOnly()) return 2;
            var log = new List<string>(); int fail = 0;
            void Check(string name, bool ok) { log.Add((ok ? "PASS " : "FAIL ") + name); if (!ok) fail++; }
            DevShot.On = true;
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            try
            {
                // 1) 새 사용자 · 기존 사용자 판별
                bool empty = !Directory.EnumerateFileSystemEntries(Kit.DataDir).Any();
                Check("data folder starts empty", empty);
                MarkExistingUser();
                Check("new user: wizard needed", Needed);
                Kit.Set("test.marker", true);           // settings.json 생김 = 기존 사용자처럼
                MarkExistingUser();
                Check("existing user (data present): wizard not needed", !Needed);
                Kit.Set(DoneKey, null); Kit.Set("test.marker", null);
                Check("reset: wizard needed again", Needed);

                I18n.Init("ko"); Kit.ApplyTheme();
                MainForm.Demo();
                var m = new MainForm { StartPosition = FormStartPosition.Manual, Location = Off, ShowInTaskbar = false };
                m.Show(); Pump(300);
                string Snap() => string.Join(";", new[] { "theme", "lang", "update.auto", "update.install", "finish.launcher", "finish.remove" }.Concat(MainForm.LabItems.Select(x => x.key)).Select(k => k + "=" + Convert.ToString(Kit.GetRaw(k))));
                var (p0, t0, a0) = m.WizardState();

                // 2) 아무것도 안 고르고 끝까지 '다음' → 설정 그대로
                string s0 = Snap();
                var w = new FirstRun(m) { StartPosition = FormStartPosition.Manual, Location = Off };
                w.Show(m); Pump(200);
                for (int i = 0; i < Steps; i++) { w.Next(); Pump(80); }
                Check("all Next with no choice: closed", w.IsDisposed || !w.Visible);
                Check("all Next with no choice: settings unchanged", Snap() == s0);
                Check("all Next with no choice: no picks applied", m.WizardState() == (p0, t0, a0));

                // 3) 모양 미리 보기 → 건너뛰기면 원래대로, 다음이면 저장
                w = new FirstRun(m) { StartPosition = FormStartPosition.Manual, Location = Off };
                w.Show(m); Pump(200);
                w.Toggle(2); Pump(150);   // 심플 다크
                Check("preview: theme=dark saved for preview", Kit.Get("theme", "auto") == "dark" && T.Cur.Dark);
                w.Skip(); Pump(150);
                Check("skip step 1: theme restored", Kit.GetRaw("theme") == null && w.Step == 1);
                w.Back(); Pump(150);
                w.Toggle(2); Pump(150); w.Toggle(Kit.ThemeChoices.Length + 2); Pump(150);   // 다크 + English
                Check("preview: English on", I18n.En);
                w.Next(); Pump(150);
                Check("next: theme=dark, lang=en kept", Kit.Get("theme", "") == "dark" && Kit.Get("lang", "") == "en" && w.Step == 1);
                // ② 업데이트 · 마무리
                w.Toggle(1); w.Skip(); Pump(100);
                Check("skip step 2: update.install untouched", Kit.GetRaw("update.install") == null);
                w.Back(); Pump(100);
                Check("back to step 2 shows saved value (on)", w.Step == 1);
                w.Toggle(1); w.Toggle(2); w.Next(); Pump(100);
                Check("next step 2: update.install=false, finish.launcher=true", Kit.GetRaw("update.install") is bool b1 && !b1 && Kit.GetBool("finish.launcher", false));
                // ③ 용도: 게임 + 인기 프로그램
                w.Toggle(1); w.Toggle(4); w.Next(); Pump(150);
                var (p1, t1, a1) = m.WizardState();
                Check("step 3: game preset picked", p1 == 0 && t1 > 0);
                Check("step 3: popular programs checked", a1 > a0);
                // ④ 실험실: 동시 설치 켜기 · 끄기 (확인 창 없는 항목)
                w.Toggle(0); Pump(50);
                Check("labs: lab.parallel on", Kit.GetBool("lab.parallel", false));
                w.Toggle(0); Pump(50);
                Check("labs: lab.parallel off again", !Kit.GetBool("lab.parallel", false));
                w.Next(); Pump(150);
                Check("step 5 reached", w.Step == 4);
                w.Close(); Pump(100);
                Check("close on last step keeps choices", Kit.Get("theme", "") == "dark" && Kit.Get("lang", "") == "en");

                // 4) 모양을 고르다 닫으면 마지막으로 확정한 값으로
                w = new FirstRun(m) { StartPosition = FormStartPosition.Manual, Location = Off };
                w.Show(m); Pump(200);
                w.Toggle(1); Pump(150);   // 심플 라이트 미리 보기
                Check("preview light", Kit.Get("theme", "") == "light");
                w.Close(); Pump(150);
                Check("close mid-preview: back to dark", Kit.Get("theme", "") == "dark" && T.Cur.Dark);

                // 5) 설정 › '처음 설정 다시' 단추
                m.ShowPage("settings"); Pump(300);
                bool Find(Control c) => c is TButton tb && tb.Text == "처음 설정 다시" || c.Controls.Cast<Control>().Any(Find);
                Check("settings has 'run first-run setup again' button", Find(m));
                m.MarkRebuilding(); m.Close(); m.Dispose();
            }
            catch (Exception ex) { log.Add("FAIL exception: " + ex); fail++; }
            log.Add(fail == 0 ? "ALL PASS" : fail + " FAILED");
            File.WriteAllLines(args[1], log);
            return fail == 0 ? 0 : 1;
        }
    }

    // ── 메인 창 쪽: 처음 설정 열기 · 고른 것 반영 · 설정 카드 ──
    public sealed partial class MainForm
    {
        static bool _wizPopular, _wizUpdates, _wizBanner, _wizOpened;

        void FirstRunOnShown()
        {
            if (_wizBanner) { _wizBanner = false; WizardBanner(); }
            if (DevShot.On || _wizOpened || !FirstRun.Needed) return;
            _wizOpened = true;
            BeginInvoke(new Action(() => OpenFirstRun(true)));
        }

        void OpenFirstRun(bool auto)
        {
            if (auto) Kit.Set(FirstRun.DoneKey, true);   // 중간에 닫아도 본 것으로 (다음 실행 · 업데이트 뒤에는 다시 안 뜸)
            string th0 = Kit.Get("theme", "auto"), lg0 = Kit.Get("lang", "auto");
            using (var w = new FirstRun(this)) w.ShowDialog(this);
            if (Kit.Get("theme", "auto") != th0 || Kit.Get("lang", "auto") != lg0) { MarkRebuilding(); Kit.RequestRebuild(); return; }   // 새 창에서 알림 띠
            Kit.ApplyTheme(); I18n.Init(Kit.Get("lang", "auto"));
            RefreshPage();
            if (_wizBanner) { _wizBanner = false; WizardBanner(); }
        }

        /// <summary>마법사 ③: 용도 프리셋의 최적화 항목과 인기 · 업데이트 프로그램을 미리 체크 (설치 · 적용은 하지 않음)</summary>
        internal void ApplyWizardPicks(int preset, bool popular, bool updates)
        {
            if (preset >= 0 && preset < Tweaks.PresetIds.Length)
            {
                _preset = preset; string p = Tweaks.PresetIds[preset];
                _tpick.Clear(); foreach (var x in Tweaks.All.Where(x => x.Presets.Contains(p) && !SafeOn(x))) _tpick.Add(x.Id);
            }
            _wizPopular |= popular; _wizUpdates |= updates;
            if (popular || updates) { if (_appsLoaded) ApplyWizardApps(); else if (!_appsLoading) LoadApps(); }
            _wizBanner = true;
        }
        static void ApplyWizardApps()
        {
            if (_wizPopular) foreach (var a in Apps.All.Where(x => x.Popular && !x.Installed)) _picked.Add(a.Id);
            if (_wizUpdates) foreach (var a in Apps.All.Where(x => x.Update)) _picked.Add(a.Id);
            _wizPopular = _wizUpdates = false;
        }
        /// <summary>시험용: (프리셋, 체크한 최적화 수, 체크한 프로그램 수)</summary>
        internal (int, int, int) WizardState() => (_preset, _tpick.Count, _picked.Count);

        void WizardBanner()
        {
            Banner("처음 설정에서 고른 항목을 미리 체크해 두었습니다. 설치 · 적용은 각 페이지에서 직접 누르세요.",
                ("프로그램 열기", () => { Banner(null); ShowPage("apps"); }, true), ("최적화 열기", () => { Banner(null); ShowPage("tweaks"); }, false), ("닫기", () => Banner(null), false));
        }

        void FirstRunCard(FlowLayoutPanel f)
        {
            var c = new TCard("처음 설정", "테마 · 언어 → 업데이트 · 마무리 → 이 PC 의 용도 → 실험실을 차례로 고르는 처음 설정 화면을 다시 엽니다.");
            var b = new TButton("처음 설정 다시", BtnKind.Normal, "");
            b.Click += (s, e) => OpenFirstRun(false);
            Full(c, L.Row(b));
            f.Controls.Add(c);
        }
    }
}
