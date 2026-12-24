using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using NowKit;
using NowKit.UI;

namespace QSetNow
{
    // ── 1.3.0: winget 에서 더 찾기 · 설치 프로필 · Windows 업데이트 · 실험실 ──
    public sealed partial class MainForm
    {
        // ═══════════ winget 에서 더 찾기 ═══════════
        void FindMore(string seed)
        {
            var q = Dialogs.Input(this, "winget 저장소(수천 개 프로그램)에서 찾을 이름을 입력하세요.", seed, I18n.T("winget 에서 더 찾기"));
            if (string.IsNullOrWhiteSpace(q)) return;
            List<WingetTable.Found> found = null; string err = null;
            Dialogs.Progress(this, "winget 에서 더 찾기", async (pr, ct) => { pr(-1, I18n.F("'{0}' 찾는 중…", q.Trim())); await Task.Run(() => found = WingetTable.Search(q, out err, ct)); pr(1, null); });
            if (found == null) return;
            if (found.Count == 0) { Dialogs.Info(this, err ?? "찾은 프로그램이 없습니다."); return; }
            var checks = new List<(TCheck c, WingetTable.Found f)>();
            int r = Dialogs.Custom(this, I18n.T("winget 에서 더 찾기"), I18n.F("{0}개 찾음 — 목록에 넣을 프로그램을 체크하세요. '직접 추가' 분류에 들어가고 설치할 항목으로 체크됩니다.", found.Count), new[] { I18n.T("목록에 추가"), I18n.T("취소") }, b =>
            {
                foreach (var x in found.Take(40))
                {
                    bool have = Apps.All.Any(a => string.Equals(a.Id, x.Id, StringComparison.OrdinalIgnoreCase));
                    var c = new TCheck(x.Name + "   ·   " + x.Id + (x.Version.Length > 0 ? "   ·   " + x.Version : "") + (have ? "   (" + I18n.T("이미 목록에 있음") + ")" : "")) { Enabled = !have, Margin = new Padding(0, T.Dpi(2), 0, T.Dpi(2)) };
                    checks.Add((c, x)); b.Body.Controls.Add(c);
                }
                if (found.Count > 40) b.Body.Controls.Add(L.Text(I18n.F("{0}개 더 있음 — 더 자세한 이름으로 찾으세요.", found.Count - 40), true));
            }, 680);
            if (r != 0) return;
            int n = 0;
            foreach (var (c, x) in checks) if (c.Checked && c.Enabled) { var a = CustomApps.Add(x.Id, x.Name); _picked.Add(a.Id); n++; }
            if (n == 0) return;
            _appsFilter = "";
            Banner(I18n.F("{0}개를 '직접 추가' 에 넣고 체크했습니다.", n), ("닫기", () => Banner(null), false));
            _appsLoaded = false; LoadApps();
            RefreshPage();
        }

        // ═══════════ 🧪 동시 설치 (2개씩) ═══════════
        /// <summary>두 개씩 함께 설치. 실패한 것은 끝에 하나씩 다시 (설치 프로그램끼리 부딪힌 경우)</summary>
        static void InstallParallel(List<AppItem> items, List<(AppItem a, string err)> results, Action<double, string> pr, System.Threading.CancellationToken ct)
        {
            var res = new System.Collections.Concurrent.ConcurrentDictionary<AppItem, string>();
            int done = 0;
            void Record(AppItem a, string err)
            {
                res[a] = err;
                if (err == null) lock (_picked) { a.Installed = true; a.Update = false; _picked.Remove(a.Id); }
            }
            try
            {
                Parallel.ForEach(items, new ParallelOptions { MaxDegreeOfParallelism = 2, CancellationToken = ct }, a =>
                {
                    pr(-1, I18n.F("🧪 동시 설치 — {0} {1}", I18n.T(a.Name), I18n.T(a.Installed ? "업데이트 중…" : "설치 중…")));
                    Record(a, Apps.Install(a, null, ct));
                    int d = System.Threading.Interlocked.Increment(ref done);
                    pr(d / (double)items.Count * 0.9, I18n.F("({0}/{1}) {2}", d, items.Count, I18n.T(a.Name)));
                });
                foreach (var a in items.Where(x => res.TryGetValue(x, out var e) && e != null && e != "취소 · 시간 초과").ToList())
                {
                    ct.ThrowIfCancellationRequested();
                    pr(-1, I18n.F("{0} — 하나씩 다시 시도", I18n.T(a.Name)));
                    Record(a, Apps.Install(a, null, ct));
                }
            }
            finally { lock (results) foreach (var a in items) if (res.TryGetValue(a, out var e)) results.Add((a, e)); }
        }

        // ═══════════ 🧪 모든 프로그램 한 번에 업데이트 ═══════════
        void UpgradeAllApps()
        {
            List<string[]> ups = null;
            Dialogs.Progress(this, "모두 업데이트", async (pr, ct) => { pr(-1, "업데이트할 프로그램을 찾는 중…"); await Task.Run(() => ups = WingetTable.Upgradable(ct)); });
            if (ups == null) return;
            if (ups.Count == 0) { Dialogs.Info(this, "winget 이 아는 프로그램은 모두 최신입니다."); return; }
            string list = string.Join("\n", ups.Take(20).Select(c => "· " + c[0] + "   " + c[2] + " → " + c[3])) + (ups.Count > 20 ? "\n…" : "");
            if (!Dialogs.Confirm(this, I18n.F("🧪 실험 기능: winget 이 아는 프로그램 {0}개를 모두 업데이트합니다 (QuickSup 목록에 없는 것 포함).", ups.Count) + "\n" + list + "\n\n" + I18n.T("업데이트하는 동안 그 프로그램이 닫힐 수 있습니다."), "모두 업데이트", "취소", true)) return;
            int code = 0; int done = 0;
            Dialogs.Progress(this, "모두 업데이트", async (pr, ct) =>
            {
                pr(0, "업데이트 시작…");
                await Task.Run(() => code = Apps.Run("upgrade --all --silent --accept-package-agreements --accept-source-agreements --disable-interactivity", out _, 3 * 3600 * 1000, line =>
                {
                    if (line.StartsWith("(") && line.Contains("/")) { done++; pr(Math.Min(0.95, done / (double)ups.Count), null); }
                    if (line.Length < 90) pr(-1, line);
                }, ct));
                pr(0.97, "확인 중…");
                await Task.Run(() => { try { Apps.Refresh(); } catch { } });
            });
            _fillApps?.Invoke();
            Banner(code == 0 ? I18n.T("winget 이 아는 프로그램을 모두 업데이트했습니다.") : I18n.F("일부 프로그램을 업데이트하지 못했습니다 (0x{0}). 남은 것은 '업데이트 있는 항목 체크' 로 다시 해 보세요.", unchecked((uint)code).ToString("X8")), ("닫기", () => Banner(null), false));
        }

        // ═══════════ 설치 프로필 ═══════════
        void ProfileCard(FlowLayoutPanel f)
        {
            var c = new TCard("설치 프로필", "체크한 프로그램 · 최적화를 파일로 저장해 두었다가 다른 PC 에서 불러오세요.");
            var ex = new TButton("내보내기", BtnKind.Normal, "");
            var im = new TButton("가져오기", BtnKind.Normal, "");
            ex.Click += (s, e) => ExportProfile();
            im.Click += (s, e) => ImportProfile();
            Full(c, L.Row(ex, im));
            Full(c, Sub("불러오면 같은 항목이 체크될 뿐, 바로 설치 · 적용하지는 않습니다. 이미 설치 · 적용된 항목은 건너뜁니다."));
            f.Controls.Add(c);
        }

        void ExportProfile()
        {
            int w = Dialogs.Choose(this, I18n.T("무엇을 프로필로 저장할까요?") + "\n\n" + I18n.T("· 체크한 항목: 프로그램 · 최적화 · 고급 시스템에서 지금 체크해 둔 것\n· 이 PC 그대로: 이 PC 에 설치된 프로그램(목록에 있는 것)과 적용된 최적화 · 고급 정책"), "체크한 항목", "이 PC 그대로", "취소");
            if (w != 0 && w != 1) return;
            SetupProfile p;
            if (w == 0)
            {
                p = new SetupProfile { Pc = Environment.MachineName, Apps = _picked.ToList(), Tweaks = _tpick.ToList(), Policies = _apick.ToList() };
                p.Custom = Apps.All.Where(a => a.Cat == CustomApps.Cat && _picked.Contains(a.Id)).Select(a => (a.Id, a.Name)).ToList();
                if (p.Apps.Count + p.Tweaks.Count + p.Policies.Count == 0) { Dialogs.Info(this, "체크한 항목이 없습니다. 프로그램 · 최적화 페이지에서 먼저 체크하세요."); return; }
            }
            else
            {
                if (_appsLoading) { Dialogs.Info(this, "설치 상태를 확인하는 중입니다. 잠시 뒤에 다시 하세요."); return; }
                if (!_appsLoaded && !_demo)
                {
                    if (!Dialogs.Progress(this, "설치 프로필", async (pr, ct) => { pr(-1, "설치된 프로그램을 확인하는 중…"); _appsErr = await Task.Run(() => { try { return Apps.Refresh(ct); } catch (Exception ex) { return ex.Message; } }); })) return;
                    _appsLoaded = true;
                }
                p = SetupProfile.FromThisPc();
            }
            using (var d = new SaveFileDialog { Filter = I18n.T("QuickSup 프로필") + " (*.quicksup.json)|*.quicksup.json|JSON (*.json)|*.json", FileName = "QuickSup-" + DateTime.Now.ToString("yyyyMMdd") + ".quicksup.json", OverwritePrompt = true })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try { File.WriteAllText(d.FileName, p.ToJson(), new UTF8Encoding(false)); }
                catch (Exception ex) { Dialogs.Error(this, ex.Message); return; }
                Banner(I18n.T("프로필을 저장했습니다:") + " " + p.Summary(), ("폴더 열기", () => Kit.Reveal(d.FileName), false), ("닫기", () => Banner(null), false));
            }
        }

        void ImportProfile()
        {
            string file;
            using (var d = new OpenFileDialog { Filter = I18n.T("QuickSup 프로필") + " (*.json)|*.json|" + I18n.T("모든 파일") + " (*.*)|*.*" })
            { if (d.ShowDialog(this) != DialogResult.OK) return; file = d.FileName; }
            SetupProfile p;
            try { p = SetupProfile.FromJson(File.ReadAllText(file)); }
            catch (Exception ex) { Dialogs.Error(this, I18n.T("프로필을 읽지 못했습니다.") + "\n" + ex.Message); return; }
            var r = ApplyProfile(p);
            if (p.Custom.Count > 0 && !_demo) { _appsLoaded = false; LoadApps(); }
            RefreshPage();
            Banner(I18n.F("프로필을 불러와 프로그램 {0}개 · 최적화 {1}개 · 고급 정책 {2}개를 체크했습니다. 각 페이지에서 확인한 뒤 설치 · 적용하세요.", r.apps, r.tweaks, r.pols) + (r.skip > 0 ? " " + I18n.F("모르는 항목 {0}개는 건너뜀.", r.skip) : ""),
                ("프로그램 열기", () => { Banner(null); ShowPage("apps"); }, true), ("닫기", () => Banner(null), false));
        }

        /// <summary>프로필의 항목을 체크 (이미 설치 · 적용된 것은 건너뜀)</summary>
        static (int apps, int tweaks, int pols, int skip) ApplyProfile(SetupProfile p)
        {
            foreach (var (id, name) in p.Custom) CustomApps.Add(id, name);
            int na = 0, nt = 0, np = 0, skip = 0;
            foreach (var id in p.Apps)
            {
                var a = Apps.All.FirstOrDefault(x => string.Equals(x.Id, id, StringComparison.OrdinalIgnoreCase));
                if (a == null) { skip++; continue; }
                if (_appsLoaded && a.Installed && !a.Update) continue;
                if (_picked.Add(a.Id)) na++;
            }
            foreach (var id in p.Tweaks)
            {
                var x = Tweaks.All.FirstOrDefault(t => t.Id == id);
                if (x == null) { skip++; continue; }
                if (!SafeOn(x) && _tpick.Add(x.Id)) nt++;
            }
            foreach (var id in p.Policies)
            {
                var x = Adv.Policies.FirstOrDefault(t => t.Id == id);
                if (x == null) { skip++; continue; }
                if (!SafeOn(x) && _apick.Add(x.Id)) np++;
            }
            _preset = -1;
            return (na, nt, np, skip);
        }

        // ═══════════ Windows 업데이트 (드라이버 페이지) ═══════════
        static List<DriverUpdate> _wu;
        static string _wuErr;

        void WinUpdateCard(FlowLayoutPanel f)
        {
            var t = T.Cur;
            var c = new TCard("Windows 업데이트", _wu == null ? I18n.T("보안 · 품질 업데이트와 .NET · Defender 업데이트를 찾아 설치합니다 (드라이버는 아래)") : _wuErr != null ? I18n.T(_wuErr) : _wu.Count == 0 ? I18n.T("받을 업데이트가 없습니다 — 최신 상태입니다") : I18n.F("{0}개 찾음 — 설치할 항목을 체크하세요", _wu.Count));
            if (!_demo && WinUpdates.RebootPending)
            {
                var w = Sub("Windows 가 다시 시작을 기다리고 있습니다. 앞서 설치한 업데이트를 마무리하려면 PC 를 다시 시작하세요."); w.ForeColor = t.Warn; Full(c, w);
            }
            if (_wu != null)
                foreach (var u in _wu)
                {
                    var cb = new TCheck((u.Optional ? "[" + I18n.T("선택") + "] " : "") + u.Title + (u.Size > 0 ? "  (" + Kit.Size(u.Size) + ")" : "")) { Checked = u.Selected };
                    var uu = u; cb.CheckedChanged += (s, e) => uu.Selected = cb.Checked;
                    Full(c, cb);
                }
            var find = new TButton(_wu == null ? "업데이트 찾기" : "다시 찾기", _wu == null ? BtnKind.Primary : BtnKind.Normal, "");
            find.Enabled = Kit.IsAdmin;
            find.Click += (s, e) => SearchWinUpdates();
            var ins = new TButton("체크한 업데이트 설치", BtnKind.Primary, "");
            ins.Enabled = Kit.IsAdmin && _wu != null && _wu.Count > 0;
            ins.Click += (s, e) => InstallWinUpdates();
            var set = new TButton("Windows 업데이트 설정", BtnKind.Ghost, "");
            set.Click += (s, e) => Kit.Open("ms-settings:windowsupdate");
            Full(c, _wu != null && _wu.Count > 0 ? L.Row(ins, find, set) : L.Row(find, set));
            Full(c, Sub("[선택] 표시는 Windows 가 자동으로 고르지 않는 업데이트입니다. 기능 업데이트(새 Windows 버전)는 Windows 업데이트 설정에서 하세요."));
            f.Controls.Add(c);
        }

        void SearchWinUpdates()
        {
            List<DriverUpdate> found = null; string err = null;
            Dialogs.Progress(this, "Windows 업데이트", async (pr, ct) =>
            {
                pr(-1, "Windows Update 에서 업데이트를 찾는 중… (몇 분 걸릴 수 있음)");
                await Task.Run(() => { try { found = WinUpdates.Search(ct); } catch (OperationCanceledException) { throw; } catch (Exception ex) { err = I18n.T("업데이트를 찾지 못했습니다:") + " " + ex.GetBaseException().Message; } });
                pr(1, null);
            });
            if (found == null && err == null) return;
            _wu = found ?? new List<DriverUpdate>(); _wuErr = err;
            RefreshPage();
        }

        void InstallWinUpdates()
        {
            var sel = _wu.Where(d => d.Selected).ToList();
            if (sel.Count == 0) { Dialogs.Info(this, "설치할 업데이트를 체크하세요."); return; }
            if (!Dialogs.Confirm(this, I18n.F("업데이트 {0}개를 받아 설치합니다. 크기에 따라 오래 걸릴 수 있습니다.", sel.Count), "설치", "취소")) return;
            (int ok, bool reboot, string error) r = (0, false, null);
            Dialogs.Progress(this, "Windows 업데이트", async (pr, ct) => { await Task.Run(() => r = Drivers.Install(sel, pr, ct, "업데이트 받는 중…", "업데이트 설치 중…")); }, false);
            _wu = null;
            RefreshPage();
            if (r.error != null) Dialogs.Error(this, I18n.T(r.error));
            else if (r.reboot) { if (Dialogs.Confirm(this, I18n.F("업데이트 {0}개를 설치했습니다. 마무리하려면 PC 를 다시 시작해야 합니다.", r.ok), "지금 다시 시작", "나중에")) Kit.Run("shutdown.exe", "/r /t 5", 10000); }
            else Banner(I18n.F("업데이트 {0}개를 설치했습니다.", r.ok), ("닫기", () => Banner(null), false));
        }

        // ═══════════ 실험실 (설정 · 처음 설정 마법사가 함께 씀) ═══════════
        /// <summary>실험 기능 목록: 키 · 이름 · 한 줄 설명 · 켤 때 확인 문구 (시스템 항목은 LabWarning 이 따로 경고)</summary>
        internal static readonly (string key, string name, string desc, string ask)[] LabItems = new[] {
                ("lab.parallel", "🧪 동시 설치 (2개씩)", "프로그램을 두 개씩 함께 설치해 시간을 줄입니다. 설치 프로그램끼리 부딪혀 실패하면 그것만 하나씩 다시 설치합니다.", (string)null),
                ("lab.upgradeall", "🧪 모든 프로그램 한 번에 업데이트", "'프로그램' 에 '모두 업데이트' 단추가 생깁니다. QuickSup 목록에 없는 프로그램까지, winget 이 아는 것은 모두 업데이트합니다.", null),
                ("lab.shortcuts", "🧪 설치 후 새 바탕 화면 바로 가기 정리", "QuickSup 으로 설치하는 동안 바탕 화면에 새로 생긴 바로 가기를 휴지통으로 옮깁니다. 원래 있던 바로 가기는 그대로 둡니다.",
                    "설치하는 동안 바탕 화면에 새로 생긴 바로 가기를 자동으로 휴지통으로 옮깁니다. 그 사이 직접 만든 바로 가기도 옮겨질 수 있습니다 (휴지통에서 되살릴 수 있음). 켤까요?"),
                ("lab.dns", "🧪 DNS 속도 측정 · 바꾸기", "'시작' 에 DNS 카드가 생깁니다. 공개 DNS 서버의 응답 시간을 재고 가장 빠른 서버로 바꿉니다 (원래 DNS 로 되돌리기 가능).",
                    "DNS 카드에서 '바꾸기' 를 누르면 이 PC 의 네트워크 설정이 바뀝니다. 회사 · 학교 네트워크나 VPN 에서는 내부 사이트가 열리지 않을 수 있습니다. 켤까요?"),
                ("lab.autoshutdown", "🧪 설치가 끝나면 PC 끄기", "프로그램 설치 · 업데이트가 끝나면 2분 뒤 PC 를 끕니다 (취소 단추가 뜸). 밤새 설치를 걸어 둘 때 쓰세요.",
                    "프로그램 설치가 끝날 때마다 2분 뒤 PC 가 꺼집니다. 저장하지 않은 작업이 있으면 잃을 수 있으니, 뜨는 창에서 '끄지 않기' 를 누르면 취소됩니다. 켤까요?"),
                ("lab.hiddenpower", "🧪 숨겨진 전원 옵션 보이기  [시스템]", "Windows 가 숨겨 둔 전원 옵션(터보 부스트 모드 · 코어 파킹 · EPP · AHCI 링크 전원 · 무인 절전 시간)을 제어판 › 전원 옵션 › 고급 설정에 보이게 합니다. 값 자체는 바꾸지 않습니다.", null),
                ("lab.coreparking", "🧪 CPU 코어 파킹 끄기 (전원 연결 시)  [시스템]", "지금 전원 관리 옵션에서 전원 연결 시 '최소 코어'를 100% 로 해 CPU 코어가 잠들지 않게 합니다. 게임 · 음악 작업의 끊김(스터터)을 줄일 수 있습니다. 배터리 사용 시 값은 그대로입니다.", null),
                ("lab.nagle", "🧪 온라인 게임 지연 줄이기 (Nagle 끄기)  [시스템]", "연결된 네트워크 어댑터에서 작은 패킷을 모아 보내는 Nagle 알고리즘과 지연 ACK 를 꺼서, 일부 온라인 게임 · 원격 접속의 반응을 빠르게 합니다.", null) };

        /// <summary>실험 기능 켜기 · 끄기 (설정 › 실험실과 처음 설정이 같은 경고 · 확인 · 백업을 거침). 끝난 뒤 실제 상태를 돌려줌</summary>
        internal bool ToggleLab(IWin32Window owner, string key, bool on)
        {
            var it = LabItems.First(x => x.key == key);
            if (Labs.SystemLabs.Contains(key))
            {
                if (_demo) { Kit.Set(key, on); return on; }
                if (!Kit.IsAdmin) { Dialogs.Error(owner, I18n.T("관리자 권한이 필요합니다. QuickSup 을 관리자로 다시 실행하세요.")); return !on; }
                if (on)
                {
                    if (!LabWarning(key, owner)) return false;
                    string err = null;
                    Cursor = Cursors.WaitCursor;
                    try { err = Labs.ApplySystem(key); } catch (Exception ex) { err = ex.Message; } finally { Cursor = Cursors.Default; }
                    if (err != null) { Kit.Set(key, false); Dialogs.Error(owner, I18n.T("바꾸지 못했습니다 (원래 값 그대로):") + " " + I18n.T(err)); return false; }
                    Kit.Set(key, true);
                    if (key == "lab.hiddenpower") Banner(I18n.T(Labs.HasBackup("hiddenpower") ? "숨겨진 전원 옵션을 보이게 했습니다. 제어판 › 전원 옵션 › 고급 설정에서 바꿀 수 있습니다." : "숨겨진 전원 옵션이 이미 모두 보입니다 (바꾼 값 없음)."),
                        ("전원 옵션 열기", () => { try { System.Diagnostics.Process.Start("control.exe", "powercfg.cpl,,3"); } catch { } }, false), ("닫기", () => Banner(null), false));
                    else if (key == "lab.coreparking") Banner(I18n.T("코어 파킹을 껐습니다 (전원 연결 시). 끄면 원래 값으로 돌아갑니다."), ("닫기", () => Banner(null), false));
                    else Banner(I18n.T("Nagle 을 껐습니다. 네트워크를 다시 연결하거나 PC 를 다시 시작하면 적용됩니다."), ("닫기", () => Banner(null), false));
                    return true;
                }
                else
                {
                    string err; Cursor = Cursors.WaitCursor;
                    try { err = Labs.RevertSystem(key); } catch (Exception ex) { err = ex.Message; } finally { Cursor = Cursors.Default; }
                    if (err != null) { Dialogs.Error(owner, I18n.T("원래 값으로 되돌리지 못했습니다:") + " " + I18n.T(err)); return true; }
                    Kit.Set(key, false);
                    Banner(I18n.T(key == "lab.nagle" ? "원래 값으로 되돌렸습니다. 네트워크를 다시 연결하거나 PC 를 다시 시작하면 적용됩니다." : "원래 값으로 되돌렸습니다."), ("닫기", () => Banner(null), false));
                    return false;
                }
            }
            if (on && it.ask != null && !Dialogs.Confirm(owner, it.ask, "켜기", "취소", true, I18n.T("실험실"))) return false;
            Kit.Set(key, on);
            if (key == "lab.dns" && !on && Labs.DnsHasBackup) Banner(I18n.T("바꾼 DNS 는 그대로입니다. 되돌리려면 실험실에서 다시 켜고 '원래 DNS 로' 를 누르세요."), ("닫기", () => Banner(null), false));
            return on;
        }

        void BuildLabs(FlowLayoutPanel f)
        {
            var t = T.Cur;
            var c = new TCard("실험실");
            var warn = L.Text(I18n.T("실험 기능은 불안정하거나 예고 없이 바뀌거나 빠질 수 있습니다. 문제가 생기면 끄세요.")); warn.ForeColor = t.Warn;
            Full(c, warn);
            var boxes = new Dictionary<string, TCheck>(); bool syncing = false;
            foreach (var (key, name, desc, _) in LabItems)
            {
                var cb = new TCheck(name) { Checked = Kit.GetBool(key, false) };
                boxes[key] = cb;
                bool busy = false;
                cb.CheckedChanged += (s, e) =>
                {
                    if (busy || syncing) return;
                    bool r = ToggleLab(this, key, cb.Checked);
                    if (r != cb.Checked) { busy = true; cb.Checked = r; busy = false; }
                };
                Full(c, cb);
                var d = Sub(desc); d.Margin = new Padding(T.Dpi(28), 0, 0, T.Dpi(6)); Full(c, d);
            }
            var note = Sub("[시스템] 표시는 Windows 설정을 바꿉니다. 켤 때 원래 값을 저장해 두고, 끄거나 '모두 되돌리기' 를 누르면 정확히 원래대로 돌아갑니다. QuickSup 을 제거할 때도 자동으로 되돌립니다.");
            Full(c, note);
            var revert = new TButton("모두 되돌리기", BtnKind.Normal, "");
            revert.Click += (s, e) =>
            {
                if (!Dialogs.Confirm(this, I18n.T("실험 기능을 모두 끄고, 실험실이 바꾼 Windows 설정(전원 옵션 · 코어 파킹 · Nagle · DNS)을 저장해 둔 원래 값으로 되돌립니다."), "모두 되돌리기", "취소", false, I18n.T("실험실"))) return;
                if (_demo) return;
                if (Labs.AnySystemBackup && !Kit.IsAdmin) { Dialogs.Error(this, I18n.T("관리자 권한이 필요합니다. QuickSup 을 관리자로 다시 실행하세요.")); return; }
                List<string> fails = null;
                Cursor = Cursors.WaitCursor;
                try { fails = Labs.RevertAll(); } catch (Exception ex) { fails = new List<string> { ex.Message }; } finally { Cursor = Cursors.Default; }
                syncing = true; foreach (var kv in boxes) kv.Value.Checked = Kit.GetBool(kv.Key, false); syncing = false;
                if (fails != null && fails.Count > 0) Dialogs.Error(this, I18n.T("일부를 되돌리지 못했습니다:") + "\n" + string.Join("\n", fails));
                else Banner(I18n.T("실험 기능을 모두 끄고 원래 값으로 되돌렸습니다."), ("닫기", () => Banner(null), false));
            };
            Full(c, L.Row(revert));
            f.Controls.Add(c);
            // 실험실은 설정 맨 아래에 (공용 카드가 뒤에 붙어도)
            f.ControlAdded += (s, e) => { if (e.Control != c && !c.IsDisposed && f.Controls.Contains(c)) f.Controls.SetChildIndex(c, f.Controls.Count - 1); };
        }

        /// <summary>🧪 설치가 끝나면 PC 끄기: 2분 뒤 종료를 걸고 취소 창을 띄움</summary>
        void LabAutoShutdown(int ok, int fail)
        {
            if (Kit.Run("shutdown.exe", "/s /t 120 /c \"QuickSup: install finished\"", 15000) != 0) return;
            Kit.Log("🧪 설치가 끝나 2분 뒤 종료 예약");
            int r = Dialogs.Choose(this, I18n.F("🧪 설치가 끝났습니다 (성공 {0}개 · 실패 {1}개). 2분 뒤 PC 가 꺼집니다.", ok, fail) + "\n\n" + I18n.T("저장하지 않은 작업이 있으면 '끄지 않기' 를 누르세요."), "끄지 않기", "지금 끄기");
            if (r == 1) { Kit.Run("shutdown.exe", "/s /t 0", 15000); return; }
            Kit.Run("shutdown.exe", "/a", 15000);
            Kit.Log("🧪 예약 종료 취소");
        }

        /// <summary>시스템을 건드리는 실험 기능을 켜기 전 경고: 무엇을 바꾸는지 · 생길 수 있는 문제 · 되돌리는 법. '이해했고 켭니다' 를 눌러야 true</summary>
        bool LabWarning(string key, IWin32Window owner = null)
        {
            string[] what, risk;
            switch (key)
            {
                case "lab.hiddenpower":
                    var hp = Labs.HiddenPowerSet();
                    what = new[] { I18n.T("바꾸는 값: HKLM\\SYSTEM\\CurrentControlSet\\Control\\Power\\PowerSettings\\<하위 그룹>\\<설정>\\Attributes (숨김 1 → 보이기 2)"),
                        hp.Count == 0 ? I18n.T("이 PC 에서는 숨겨진 항목이 없어 바꿀 값이 없습니다.") : I18n.F("이 PC 에서 바꿀 항목 {0}개: {1}", hp.Count, string.Join(", ", Labs.HiddenPower.Where(x => hp.Any(h => h.Key.EndsWith(x.guid))).Select(x => I18n.T(x.name)))) };
                    risk = new[] { I18n.T("전원 옵션 화면에 항목이 보이기만 하고 성능 값은 바꾸지 않습니다. 보이게 된 항목을 직접 잘못 바꾸면 발열 · 배터리 · 절전 동작이 달라질 수 있습니다.") };
                    break;
                case "lab.coreparking":
                    var sch = Labs.ActiveScheme(); var cur = sch == null ? null : Labs.CoreParkingValue(sch);
                    what = new[] { I18n.T("바꾸는 값: powercfg 지금 전원 관리 옵션 › 프로세서 전원 관리 › 코어 파킹 최소 코어 (CPMINCORES, 전원 연결 시) → 100%"),
                        cur == null ? I18n.T("지금 값을 읽지 못했습니다.") : I18n.F("지금 값: 전원 연결 시 {0}% · 배터리 사용 시 {1}% (배터리 값은 그대로)", cur.Value.ac, cur.Value.dc) };
                    risk = new[] { I18n.T("전원이 연결돼 있을 때 소비 전력 · 발열 · 팬 소음이 늘 수 있습니다. 노트북은 어댑터를 꽂았을 때만 해당합니다. 전원 관리 옵션을 바꾸면 그 옵션에는 적용되지 않습니다.") };
                    break;
                default:
                    var nics = Labs.NagleSet().Select(x => x.Key.Substring(Labs.TcpIfKey.Length)).Distinct().ToList();
                    what = new[] { I18n.T("바꾸는 값: HKLM\\SYSTEM\\CurrentControlSet\\Services\\Tcpip\\Parameters\\Interfaces\\{어댑터} 의 TcpAckFrequency = 1, TCPNoDelay = 1"),
                        I18n.F("대상 어댑터 {0}개: {1}", nics.Count, string.Join(", ", nics)) };
                    risk = new[] { I18n.T("작은 패킷이 많아져 대용량 다운로드 · 파일 공유가 아주 조금 느려지거나 CPU 사용이 늘 수 있습니다. 효과는 게임 · 앱마다 다르고 없을 수도 있습니다. 네트워크를 다시 연결하거나 PC 를 다시 시작해야 적용됩니다.") };
                    break;
            }
            var paras = new List<string> { I18n.T("이 실험 기능은 Windows 시스템 설정을 바꿉니다.") };
            paras.AddRange(what); paras.AddRange(risk);
            paras.Add(I18n.T("되돌리는 법: 바꾸기 전 원래 값을 저장해 둡니다. 이 항목을 끄거나 설정 › 실험실 › '모두 되돌리기' 를 누르면 정확히 원래대로 돌아갑니다. QuickSup 을 제거할 때도 자동으로 되돌리고, 명령 줄에서는 quicksup labs revert 로 되돌릴 수 있습니다."));
            return Dialogs.Confirm(owner ?? this, string.Join("\n\n", paras), I18n.T("이해했고 켭니다"), I18n.T("취소"), true, I18n.T("⚠ 실험실 — 시스템 설정 변경"));
        }

        // ═══════════ 🧪 DNS 속도 (시작 페이지) ═══════════
        static List<(string name, string a, string b, int ms)> _dnsRes;

        void DnsCard(FlowLayoutPanel f)
        {
            var t = T.Cur;
            var c = new TCard("🧪 DNS 속도", "공개 DNS 서버의 응답 시간을 재고(작을수록 빠름), 가장 빠른 서버로 바꿉니다. 실험 기능입니다.");
            var cur = _demo ? new List<string> { "192.168.0.1" } : Labs.CurrentDns();
            Row(c, "지금 DNS", L.Text(cur.Count == 0 ? "-" : string.Join(", ", cur) + (Labs.DnsHasBackup ? "   (" + I18n.T("QuickSup 이 바꿈") + ")" : "")));
            if (_dnsRes != null)
                foreach (var x in _dnsRes.OrderBy(x => x.ms < 0 ? int.MaxValue : x.ms))
                {
                    var l = L.Text(x.ms < 0 ? I18n.T("응답 없음") : x.ms + " ms   ·   " + x.a + (x.b != null ? ", " + x.b : ""));
                    if (x.ms < 0) l.ForeColor = t.SubText;
                    Row(c, I18n.T(x.name), l);
                }
            var best = _dnsRes?.Where(x => x.ms >= 0 && x.b != null).OrderBy(x => x.ms).FirstOrDefault();
            var run = new TButton(_dnsRes == null ? "측정" : "다시 측정", _dnsRes == null ? BtnKind.Primary : BtnKind.Normal, "");
            run.Click += (s, e) => MeasureDns();
            var set = new TButton(best?.name != null ? I18n.F("{0} 로 바꾸기", I18n.T(best.Value.name)) : I18n.T("가장 빠른 DNS 로 바꾸기"), BtnKind.Primary, "");
            set.Enabled = best?.name != null && Kit.IsAdmin && !_demo;
            set.Click += (s, e) =>
            {
                var b = best.Value;
                if (!Dialogs.Confirm(this, I18n.F("연결된 네트워크 어댑터의 DNS 를 {0} ({1}, {2}) 로 바꿉니다.", I18n.T(b.name), b.a, b.b) + "\n\n" + I18n.T("원래 값은 저장해 두고 '원래 DNS 로' 로 되돌릴 수 있습니다. 회사 · 학교 네트워크나 VPN 에서는 내부 사이트가 열리지 않을 수 있습니다."), "바꾸기", "취소", true)) return;
                var err = Labs.SetDns(b.a, b.b);
                RefreshPage();
                if (err != null) Dialogs.Error(this, I18n.T(err)); else Banner(I18n.F("DNS 를 {0} 로 바꿨습니다.", I18n.T(b.name)), ("닫기", () => Banner(null), false));
            };
            var back = new TButton("원래 DNS 로", BtnKind.Normal, "");
            back.Enabled = Labs.DnsHasBackup && Kit.IsAdmin && !_demo;
            back.Click += (s, e) =>
            {
                var err = Labs.RestoreDns();
                RefreshPage();
                if (err != null) Dialogs.Error(this, I18n.T(err)); else Banner(I18n.T("DNS 를 원래대로 되돌렸습니다."), ("닫기", () => Banner(null), false));
            };
            Full(c, L.Row(run, set, back));
            f.Controls.Add(c);
        }

        void MeasureDns()
        {
            var cur = _demo ? new List<string>() : Labs.CurrentDns();
            var targets = Labs.DnsList.Select(x => (x.name, x.a, x.b)).ToList();
            foreach (var d in cur) if (!targets.Any(x => x.a == d || x.b == d)) targets.Insert(0, (I18n.T("지금 DNS") + " (" + d + ")", d, (string)null));
            List<(string, string, string, int)> res = null;
            Dialogs.Progress(this, "DNS 속도", async (pr, ct) =>
            {
                pr(-1, I18n.F("DNS 서버 {0}개의 응답 시간을 재는 중…", targets.Count));
                var tasks = targets.Select(x => Task.Run(() => (x.name, x.a, x.b, Labs.Bench(x.a)))).ToList();
                res = (await Task.WhenAll(tasks)).ToList();
                pr(1, null);
            });
            if (res == null) return;
            _dnsRes = res;
            RefreshPage();
        }
    }
}
