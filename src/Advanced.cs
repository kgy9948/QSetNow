// 고급 시스템: 그룹 정책(레지스트리 정책) · 서비스 · 기본 앱 제거 · 로컬 보안 정책(secedit).
// 바꾸기 전 원래 값을 Tweaks.Backup 에 저장해 두고 '되돌리기' 로 복원한다.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.ServiceProcess;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using NowKit;

namespace QSetNow
{
    public static class Adv
    {
        const RegistryHive CU = RegistryHive.CurrentUser, LM = RegistryHive.LocalMachine;
        const string WU = @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate", AU = WU + @"\AU";
        const string Sys = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System";
        const string EdgeP = @"SOFTWARE\Policies\Microsoft\Edge";
        const string DefP = @"SOFTWARE\Policies\Microsoft\Windows Defender";
        static RegVal R(RegistryHive h, string k, string n, object v, RegistryValueKind kind = RegistryValueKind.DWord) => new RegVal(h, k, n, v, kind);
        // 레지스트리 백업이 없는 항목: 적용했다는 표시만 남겨 '되돌리기' 가 되게
        static Func<string> Mark(string id, Func<string> f) => () => { var e = f(); if (e == null) { Tweaks.Backup[id] = "on"; Tweaks.SaveBackup(); } return e; };
        static Func<string> Unmark(string id, Func<string> f) => () => { var e = f(); if (e == null) { Tweaks.Backup.Remove(id); Tweaks.SaveBackup(); } return e; };

        // ═══════════ 정책 · 기능 ═══════════
        public static readonly List<Tweak> Policies = new List<Tweak>
        {
            // ── Windows Update ──
            new Tweak { Id = "a.wu.pause", Cat = "Windows Update", Name = "업데이트 5주 일시 중지", Desc = "설정 앱의 '업데이트 일시 중지' 를 최대 기간(35일)으로 겁니다. 되돌리면 바로 다시 받습니다.",
                Vals = PauseVals(), CustomIsOn = () => Paused() },
            new Tweak { Id = "a.wu.notify", Cat = "Windows Update", Name = "업데이트를 알림만 (자동으로 받지 않음)", Desc = "새 업데이트가 있으면 알려 주기만 하고, 받기 · 설치는 직접 합니다 (그룹 정책 '자동 업데이트 구성' = 2).",
                Vals = new[] { R(LM, AU, "NoAutoUpdate", 0), R(LM, AU, "AUOptions", 2) } },
            new Tweak { Id = "a.wu.noauto", Cat = "Windows Update", Name = "자동 업데이트 끄기 (정책)", Desc = "그룹 정책으로 자동 업데이트를 끕니다. 설정 앱에서 직접 '업데이트 확인' 은 할 수 있습니다.",
                Vals = new[] { R(LM, AU, "NoAutoUpdate", 1) } },
            new Tweak { Id = "a.wu.off", Cat = "Windows Update", Name = "Windows Update 완전히 끄기 (서비스)", Desc = "Windows Update · 업데이트 오케스트레이터 · 의료 서비스를 '사용 안 함' 으로 바꾸고 멈춥니다. 보안 업데이트도 받지 못하니 필요할 때 되돌리세요.",
                Risky = true, Reboot = true, CustomIsOn = () => SvcIs("wuauserv", 4), CustomApply = () => SvcSet("a.wu.off", new[] { "wuauserv", "UsoSvc", "WaaSMedicSvc", "uhssvc" }, 4, true, R(LM, AU, "NoAutoUpdate", 1)), CustomRevert = () => SvcRevert("a.wu.off") },
            new Tweak { Id = "a.wu.feature", Cat = "Windows Update", Name = "기능 업데이트 365일 미루기", Desc = "새 Windows 버전(24H2 → 25H2 같은 큰 업데이트)을 1년 동안 받지 않습니다. 보안 업데이트는 계속 받습니다.",
                Vals = new[] { R(LM, WU, "DeferFeatureUpdates", 1), R(LM, WU, "DeferFeatureUpdatesPeriodInDays", 365) } },
            new Tweak { Id = "a.wu.quality", Cat = "Windows Update", Name = "품질 업데이트 30일 미루기", Desc = "매달 나오는 누적 업데이트를 30일 뒤에 받습니다 (문제가 있는 업데이트를 피하기 좋음).",
                Vals = new[] { R(LM, WU, "DeferQualityUpdates", 1), R(LM, WU, "DeferQualityUpdatesPeriodInDays", 30) } },
            new Tweak { Id = "a.wu.pin", Cat = "Windows Update", Name = "지금 Windows 버전에 고정", Desc = "지금 버전(예: 24H2)에 머물고 다음 버전으로 올라가지 않습니다 (대상 버전 정책).",
                Vals = PinVals() },
            new Tweak { Id = "a.wu.drivers", Cat = "Windows Update", Name = "드라이버는 Windows Update 로 받지 않기", Desc = "그래픽 · 칩셋 드라이버가 Windows Update 로 바뀌지 않게 합니다 (제조사 드라이버 유지).",
                Vals = new[] { R(LM, WU, "ExcludeWUDriversInQualityUpdate", 1) } },
            new Tweak { Id = "a.wu.reboot", Cat = "Windows Update", Name = "업데이트 후 자동 다시 시작 막기", Desc = "로그인해 있는 동안에는 업데이트 때문에 PC 가 저절로 다시 시작하지 않습니다.",
                Vals = new[] { R(LM, AU, "NoAutoRebootWithLoggedOnUsers", 1) } },
            new Tweak { Id = "a.wu.store", Cat = "Windows Update", Name = "Microsoft Store 앱 자동 업데이트 끄기", Desc = "Store 앱이 백그라운드에서 저절로 업데이트되지 않습니다.",
                Vals = new[] { R(LM, @"SOFTWARE\Policies\Microsoft\WindowsStore", "AutoDownload", 2) } },
            new Tweak { Id = "a.wu.p2p", Cat = "Windows Update", Name = "배달 최적화 끄기 (서비스)", Desc = "다른 PC 와 업데이트를 주고받는 배달 최적화 서비스를 끕니다.",
                CustomIsOn = () => SvcIs("DoSvc", 4), CustomApply = () => SvcSet("a.wu.p2p", new[] { "DoSvc" }, 4, true), CustomRevert = () => SvcRevert("a.wu.p2p") },

            // ── Microsoft Edge ──
            new Tweak { Id = "a.edge.block", Cat = "Microsoft Edge", Name = "Edge 다시 설치 막기", Desc = "Edge 를 지운 뒤 Windows Update · Edge 업데이트가 다시 설치하지 않게 합니다.",
                Vals = new[] { R(LM, @"SOFTWARE\Microsoft\EdgeUpdate", "DoNotUpdateToEdgeWithChromium", 1), R(LM, @"SOFTWARE\Policies\Microsoft\EdgeUpdate", "InstallDefault", 0) } },
            new Tweak { Id = "a.edge.bg", Cat = "Microsoft Edge", Name = "Edge 백그라운드 · 시작 부스트 끄기", Desc = "Edge 를 닫아도 남아 있는 백그라운드 실행과 로그인할 때 미리 띄우는 '시작 부스트' 를 끕니다.",
                Vals = new[] { R(LM, EdgeP, "StartupBoostEnabled", 0), R(LM, EdgeP, "BackgroundModeEnabled", 0) } },
            new Tweak { Id = "a.edge.nag", Cat = "Microsoft Edge", Name = "Edge 추천 · 쇼핑 · 사이드바 끄기", Desc = "첫 실행 화면, 기본 브라우저 권유, 쇼핑 도우미, Copilot 사이드바를 끕니다.",
                Vals = new[] { R(LM, EdgeP, "HideFirstRunExperience", 1), R(LM, EdgeP, "DefaultBrowserSettingEnabled", 0), R(LM, EdgeP, "EdgeShoppingAssistantEnabled", 0), R(LM, EdgeP, "HubsSidebarEnabled", 0), R(LM, EdgeP, "PersonalizationReportingEnabled", 0) } },

            // ── 보안 ──
            new Tweak { Id = "a.sec.uacquiet", Cat = "보안", Name = "UAC 창 띄우지 않기 (관리자)", Desc = "관리자 계정에서 '이 앱이 변경할 수 있게 허용할까요?' 를 묻지 않고 바로 허용합니다. UAC 자체는 켜져 있습니다.",
                Risky = true, Vals = new[] { R(LM, Sys, "ConsentPromptBehaviorAdmin", 0), R(LM, Sys, "PromptOnSecureDesktop", 0) } },
            new Tweak { Id = "a.sec.uacoff", Cat = "보안", Name = "UAC 완전히 끄기", Desc = "모든 프로그램이 관리자 권한으로 실행됩니다. 일부 Store 앱이 열리지 않을 수 있고 보안이 크게 약해집니다.",
                Risky = true, Reboot = true, Vals = new[] { R(LM, Sys, "EnableLUA", 0) } },
            new Tweak { Id = "a.sec.smartscreen", Cat = "보안", Name = "SmartScreen 끄기", Desc = "인터넷에서 받은 프로그램을 실행할 때 'PC 보호' 창이 뜨지 않습니다.",
                Risky = true, Vals = new[] { R(LM, @"SOFTWARE\Policies\Microsoft\Windows\System", "EnableSmartScreen", 0), R(LM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer", "SmartScreenEnabled", "Off", RegistryValueKind.String) } },
            new Tweak { Id = "a.sec.defrt", Cat = "보안", Name = "Defender 실시간 보호 끄기 (정책)", Desc = "Windows 보안 › 바이러스 및 위협 방지 › '변조 보호' 를 먼저 꺼야 적용됩니다. 다른 백신을 쓸 때만 권합니다.",
                Risky = true, Reboot = true, Vals = new[] { R(LM, DefP + @"\Real-Time Protection", "DisableRealtimeMonitoring", 1), R(LM, DefP + @"\Real-Time Protection", "DisableBehaviorMonitoring", 1), R(LM, DefP + @"\Spynet", "SubmitSamplesConsent", 2) } },
            new Tweak { Id = "a.sec.vbs", Cat = "보안", Name = "메모리 무결성(VBS) 끄기", Desc = "코어 격리 › 메모리 무결성을 꺼서 게임 성능을 몇 % 올립니다. 오래된 드라이버 호환 문제도 해결됩니다.",
                Risky = true, Reboot = true, Vals = new[] { R(LM, @"SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity", "Enabled", 0) } },
            new Tweak { Id = "a.sec.fw", Cat = "보안", Name = "Windows 방화벽 끄기 (모든 프로필)", Desc = "도메인 · 개인 · 공용 네트워크의 방화벽을 모두 끕니다. 공유기 뒤의 PC 에서 문제를 찾을 때만 잠깐 쓰세요.",
                Risky = true, CustomIsOn = () => Firewall.AllOff(), CustomApply = () => Firewall.Off(), CustomRevert = () => Firewall.Restore() },
            new Tweak { Id = "a.sec.smb1", Cat = "보안", Name = "SMBv1 끄기", Desc = "랜섬웨어가 퍼지는 데 쓰인 오래된 파일 공유 프로토콜을 끕니다 (아주 오래된 NAS 는 연결이 안 될 수 있음).",
                Reboot = true, Vals = new[] { R(LM, @"SYSTEM\CurrentControlSet\Services\LanmanServer\Parameters", "SMB1", 0) } },
            new Tweak { Id = "a.sec.rdp", Cat = "보안", Name = "원격 데스크톱 켜기", Desc = "다른 PC 에서 이 PC 에 원격 데스크톱으로 접속할 수 있게 하고 방화벽 규칙도 엽니다 (Pro 이상).",
                CustomIsOn = () => Tweaks.Matches(R(LM, @"SYSTEM\CurrentControlSet\Control\Terminal Server", "fDenyTSConnections", 0)),
                CustomApply = Mark("a.sec.rdp", () => Rdp(true)), CustomRevert = Unmark("a.sec.rdp", () => Rdp(false)) },
            new Tweak { Id = "a.sec.autorun", Cat = "보안", Name = "USB · CD 자동 실행 끄기", Desc = "USB 를 꽂았을 때 프로그램이 저절로 실행되지 않습니다 (모든 드라이브).",
                Vals = new[] { R(LM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer", "NoDriveTypeAutoRun", 255) } },

            // ── AI · 기능 ──
            new Tweak { Id = "a.f.copilot", Cat = "AI · 기능", Name = "Copilot 끄기", Desc = "작업 표시줄 · Win+C 의 Windows Copilot 을 정책으로 끕니다.", SignOut = true,
                Vals = new[] { R(CU, @"Software\Policies\Microsoft\Windows\WindowsCopilot", "TurnOffWindowsCopilot", 1), R(LM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsCopilot", "TurnOffWindowsCopilot", 1) } },
            new Tweak { Id = "a.f.recall", Cat = "AI · 기능", Name = "Recall (화면 기록) 끄기", Desc = "Copilot+ PC 의 Recall 이 화면을 저장하지 않게 합니다.",
                Vals = new[] { R(LM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsAI", "DisableAIDataAnalysis", 1), R(LM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsAI", "AllowRecallEnablement", 0) } },
            new Tweak { Id = "a.f.widgets", Cat = "AI · 기능", Name = "위젯 · 뉴스 끄기", Desc = "작업 표시줄의 날씨 · 뉴스 위젯을 정책으로 끕니다.", SignOut = true,
                Vals = new[] { R(LM, @"SOFTWARE\Policies\Microsoft\Dsh", "AllowNewsAndInterests", 0) } },
            new Tweak { Id = "a.f.consumer", Cat = "AI · 기능", Name = "추천 앱 자동 설치 막기", Desc = "Windows 가 캔디 크러시 같은 추천 앱을 몰래 설치하는 '소비자 기능' 을 끕니다.",
                Vals = new[] { R(LM, @"SOFTWARE\Policies\Microsoft\Windows\CloudContent", "DisableWindowsConsumerFeatures", 1), R(CU, @"Software\Policies\Microsoft\Windows\CloudContent", "DisableWindowsSpotlightFeatures", 1) } },
            new Tweak { Id = "a.f.onedrive", Cat = "AI · 기능", Name = "OneDrive 사용 막기 (정책)", Desc = "OneDrive 가 파일을 동기화하지 못하게 합니다. 앱 자체를 지우려면 '블로트웨어 삭제' 를 쓰세요.",
                Vals = new[] { R(LM, @"SOFTWARE\Policies\Microsoft\Windows\OneDrive", "DisableFileSyncNGSC", 1) } },
            new Tweak { Id = "a.f.lock", Cat = "AI · 기능", Name = "잠금 화면 건너뛰기", Desc = "켜거나 잠금을 풀 때 사진 화면 없이 바로 로그인 화면이 나옵니다.",
                Vals = new[] { R(LM, @"SOFTWARE\Policies\Microsoft\Windows\Personalization", "NoLockScreen", 1) } },
            new Tweak { Id = "a.f.hiber", Cat = "AI · 기능", Name = "최대 절전 모드 끄기", Desc = "hiberfil.sys(메모리 크기만큼)를 지워 C 드라이브 공간을 돌려받습니다. 빠른 시작도 함께 꺼집니다.",
                CustomIsOn = () => !Hiber(), CustomApply = Mark("a.f.hiber", () => Kit.Run("powercfg.exe", "/hibernate off", 20000) == 0 ? null : "powercfg 실패"), CustomRevert = Unmark("a.f.hiber", () => Kit.Run("powercfg.exe", "/hibernate on", 20000) == 0 ? null : "powercfg 실패") },
            new Tweak { Id = "a.f.maint", Cat = "AI · 기능", Name = "자동 유지 관리 끄기", Desc = "PC 를 쓰지 않을 때 Windows 가 스스로 돌리는 조각 모음 · 검사 · 업데이트 작업을 멈춥니다.",
                Vals = new[] { R(LM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Schedule\Maintenance", "MaintenanceDisabled", 1) } },
            new Tweak { Id = "a.f.reserved", Cat = "AI · 기능", Name = "예약된 저장 공간 끄기", Desc = "업데이트용으로 미리 잡아 둔 약 7GB 를 돌려받습니다 (다음 업데이트 뒤 적용).",
                CustomIsOn = () => Reserved() == false, CustomApply = Mark("a.f.reserved", () => Kit.Run("dism.exe", "/Online /Set-ReservedStorageState /State:Disabled /Quiet", 120000) == 0 ? null : "DISM 실패 (업데이트가 진행 중이면 나중에 다시)"), CustomRevert = Unmark("a.f.reserved", () => Kit.Run("dism.exe", "/Online /Set-ReservedStorageState /State:Enabled /Quiet", 120000) == 0 ? null : "DISM 실패") },

            // ── 개인 정보 ──
            new Tweak { Id = "a.p.telemetry", Cat = "개인 정보", Name = "진단 데이터 끄기 (서비스까지)", Desc = "진단 데이터 정책을 최소로 하고, 연결된 사용자 환경 · 원격 분석 서비스(DiagTrack)를 끕니다.",
                CustomIsOn = () => SvcIs("DiagTrack", 4), CustomApply = () => SvcSet("a.p.telemetry", new[] { "DiagTrack", "dmwappushservice" }, 4, true, R(LM, @"SOFTWARE\Policies\Microsoft\Windows\DataCollection", "AllowTelemetry", 0)), CustomRevert = () => SvcRevert("a.p.telemetry") },
            new Tweak { Id = "a.p.activity", Cat = "개인 정보", Name = "활동 기록 끄기", Desc = "사용한 앱 · 문서 기록을 저장 · 업로드하지 않습니다.",
                Vals = new[] { R(LM, @"SOFTWARE\Policies\Microsoft\Windows\System", "EnableActivityFeed", 0), R(LM, @"SOFTWARE\Policies\Microsoft\Windows\System", "PublishUserActivities", 0), R(LM, @"SOFTWARE\Policies\Microsoft\Windows\System", "UploadUserActivities", 0) } },
            new Tweak { Id = "a.p.location", Cat = "개인 정보", Name = "위치 서비스 끄기", Desc = "모든 앱이 위치를 쓰지 못하게 합니다 (지도 · 날씨는 직접 입력).",
                Vals = new[] { R(LM, @"SOFTWARE\Policies\Microsoft\Windows\LocationAndSensors", "DisableLocation", 1) } },
            new Tweak { Id = "a.p.wer", Cat = "개인 정보", Name = "오류 보고 끄기", Desc = "프로그램이 멈췄을 때 Microsoft 로 보고서를 보내지 않습니다.",
                Vals = new[] { R(LM, @"SOFTWARE\Policies\Microsoft\Windows\Windows Error Reporting", "Disabled", 1) } },
            new Tweak { Id = "a.p.feedback", Cat = "개인 정보", Name = "피드백 요청 끄기", Desc = "'Windows 를 추천하시겠습니까?' 같은 설문 알림을 끕니다.",
                Vals = new[] { R(LM, @"SOFTWARE\Policies\Microsoft\Windows\DataCollection", "DoNotShowFeedbackNotifications", 1) } },
        };

        // ── 일시 중지 · 버전 고정 값 (적용하는 순간의 날짜 · 버전) ──
        static RegVal[] PauseVals()
        {
            const string K = @"SOFTWARE\Microsoft\WindowsUpdate\UX\Settings";
            string now = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"), end = DateTime.UtcNow.AddDays(35).ToString("yyyy-MM-ddTHH:mm:ssZ");
            return new[] { R(LM, K, "PauseUpdatesExpiryTime", end, RegistryValueKind.String), R(LM, K, "PauseFeatureUpdatesStartTime", now, RegistryValueKind.String), R(LM, K, "PauseFeatureUpdatesEndTime", end, RegistryValueKind.String), R(LM, K, "PauseQualityUpdatesStartTime", now, RegistryValueKind.String), R(LM, K, "PauseQualityUpdatesEndTime", end, RegistryValueKind.String) };
        }
        static bool Paused()
        {
            var v = Tweaks.Read(R(LM, @"SOFTWARE\Microsoft\WindowsUpdate\UX\Settings", "PauseUpdatesExpiryTime", "")) as string;
            return DateTime.TryParse(v, null, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out var d) && d > DateTime.UtcNow;
        }
        static RegVal[] PinVals()
        {
            string ver = "", prod = "Windows 11";
            try { using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion")) { ver = k?.GetValue("DisplayVersion") as string ?? ""; int.TryParse(k?.GetValue("CurrentBuildNumber") as string, out var b); if (b > 0 && b < 22000) prod = "Windows 10"; } } catch { }
            return new[] { R(LM, WU, "TargetReleaseVersion", 1), R(LM, WU, "ProductVersion", prod, RegistryValueKind.String), R(LM, WU, "TargetReleaseVersionInfo", ver, RegistryValueKind.String) };
        }
        static bool Hiber() { try { using (var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Power")) return Convert.ToInt32(k?.GetValue("HibernateEnabled") ?? 1) != 0; } catch { return true; } }
        static bool? Reserved() { try { using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\ReserveManager")) { var v = k?.GetValue("ShippedWithReserves"); var a = k?.GetValue("ActiveScenario"); return a == null ? (bool?)null : Convert.ToInt32(a) != 0; } } catch { return null; } }
        static string Rdp(bool on)
        {
            try
            {
                using (var k = Registry.LocalMachine.CreateSubKey(@"SYSTEM\CurrentControlSet\Control\Terminal Server")) k.SetValue("fDenyTSConnections", on ? 0 : 1, RegistryValueKind.DWord);
                Kit.Run("netsh.exe", "advfirewall firewall set rule group=\"@FirewallAPI.dll,-28752\" new enable=" + (on ? "Yes" : "No"), 20000);
                return null;
            }
            catch (Exception ex) { return ex.Message; }
        }

        // ═══════════ 서비스 ═══════════
        public static string SvcKey(string name) => @"SYSTEM\CurrentControlSet\Services\" + name;
        /// <summary>시작 유형: 2 자동, 3 수동, 4 사용 안 함 (0·1 = 부팅 · 시스템 드라이버)</summary>
        public static int SvcStart(string name) { try { using (var k = Registry.LocalMachine.OpenSubKey(SvcKey(name))) return k == null ? -1 : Convert.ToInt32(k.GetValue("Start") ?? -1); } catch { return -1; } }
        public static bool SvcDelayed(string name) { try { using (var k = Registry.LocalMachine.OpenSubKey(SvcKey(name))) return Convert.ToInt32(k?.GetValue("DelayedAutostart") ?? 0) == 1; } catch { return false; } }
        static bool SvcIs(string name, int start) => SvcStart(name) == start;

        /// <summary>시작 유형 바꾸기 (+멈춤). 보호된 서비스는 sc 로 다시 시도. null = 성공</summary>
        public static string SetStart(string name, int start, bool stop)
        {
            string err = null;
            try { using (var k = Registry.LocalMachine.OpenSubKey(SvcKey(name), true)) { if (k == null) return null; k.SetValue("Start", start, RegistryValueKind.DWord); } }
            catch (Exception ex)
            {
                string mode = start == 2 ? "auto" : start == 3 ? "demand" : "disabled";
                if (Kit.Run("sc.exe", "config \"" + name + "\" start= " + mode, out var o, 20000) != 0) err = ex.Message;
            }
            if (stop && start == 4) try { using (var s = new ServiceController(name)) if (s.Status != ServiceControllerStatus.Stopped && s.CanStop) { s.Stop(); s.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(15)); } } catch { }
            return err;
        }
        public static string StartStop(string name, bool start)
        {
            try
            {
                using (var s = new ServiceController(name))
                {
                    if (start) { if (s.Status != ServiceControllerStatus.Running) { s.Start(); s.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(20)); } }
                    else if (s.Status != ServiceControllerStatus.Stopped) { s.Stop(); s.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(20)); }
                }
                return null;
            }
            catch (Exception ex) { return ex.GetBaseException().Message; }
        }
        /// <summary>서비스 원래 시작 유형을 처음 한 번만 저장 (svc:이름)</summary>
        public static void BackupSvc(string name)
        {
            string k = "svc:" + name;
            if (!Tweaks.Backup.ContainsKey(k)) { int s = SvcStart(name); if (s >= 0) { Tweaks.Backup[k] = (double)s; Tweaks.SaveBackup(); } }
        }
        public static bool SvcHasBackup(string name) => Tweaks.Backup.ContainsKey("svc:" + name);
        public static string SvcRestore(string name)
        {
            if (!(Tweaks.Backup.TryGetValue("svc:" + name, out var v) && v is double d)) return "백업이 없어 되돌릴 수 없습니다";
            var err = SetStart(name, (int)d, false);
            if (err == null) { Tweaks.Backup.Remove("svc:" + name); Tweaks.SaveBackup(); }
            return err;
        }

        static string SvcSet(string id, string[] names, int start, bool stop, params RegVal[] extra)
        {
            var fails = new List<string>();
            foreach (var n in names) { if (SvcStart(n) < 0) continue; BackupSvc(n); var e = SetStart(n, start, stop); if (e != null) fails.Add(n + ": " + e); }
            if (extra.Length > 0) { var t = new Tweak { Id = id + ".pol", Vals = extra }; var e = Tweaks.Apply(t); if (e != null) fails.Add(e); }
            Tweaks.Backup[id] = string.Join(",", names); Tweaks.SaveBackup();
            // 보호된 서비스(WaaSMedicSvc 등)는 실패해도 핵심 서비스가 꺼졌으면 성공으로 봄
            return fails.Count > 0 && SvcStart(names[0]) != start ? string.Join("; ", fails) : null;
        }
        static string SvcRevert(string id)
        {
            if (!(Tweaks.Backup.TryGetValue(id, out var v) && v is string list)) return "백업이 없어 되돌릴 수 없습니다";
            var fails = new List<string>();
            foreach (var n in list.Split(',')) if (SvcHasBackup(n)) { var e = SvcRestore(n); if (e != null) fails.Add(n + ": " + e); }
            if (Tweaks.Backup.ContainsKey(id + ".pol")) { var e = Tweaks.Revert(new Tweak { Id = id + ".pol", Vals = PolOf(id) }); if (e != null) fails.Add(e); }
            Tweaks.Backup.Remove(id); Tweaks.SaveBackup();
            return fails.Count > 0 ? string.Join("; ", fails) : null;
        }
        static RegVal[] PolOf(string id) => id == "a.wu.off" ? new[] { R(LM, AU, "NoAutoUpdate", 1) } : id == "a.p.telemetry" ? new[] { R(LM, @"SOFTWARE\Policies\Microsoft\Windows\DataCollection", "AllowTelemetry", 0) } : new RegVal[0];

        /// <summary>끄면 좋은 서비스 (이름 → 이유)</summary>
        public static readonly Dictionary<string, string> Suggest = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["DiagTrack"] = "진단 데이터 전송",
            ["dmwappushservice"] = "진단 데이터 전송 (WAP 푸시)",
            ["SysMain"] = "SSD 에선 효과 적음, 디스크 사용 줄임",
            ["WSearch"] = "파일 검색 색인 (검색을 안 쓰면)",
            ["Fax"] = "팩스",
            ["RemoteRegistry"] = "원격 레지스트리 (보안)",
            ["MapsBroker"] = "오프라인 지도 다운로드",
            ["RetailDemo"] = "매장 전시용 데모",
            ["WerSvc"] = "오류 보고",
            ["XblAuthManager"] = "Xbox Live (Xbox 앱을 안 쓰면)",
            ["XblGameSave"] = "Xbox 게임 저장 동기화",
            ["XboxNetApiSvc"] = "Xbox Live 네트워킹",
            ["XboxGipSvc"] = "Xbox 액세서리",
            ["lfsvc"] = "위치 서비스",
            ["PhoneSvc"] = "전화 연결",
            ["TabletInputService"] = "터치 키보드 · 필기 (터치 화면이 없으면)",
            ["Spooler"] = "인쇄 스풀러 (프린터가 없으면)",
            ["PrintNotify"] = "프린터 알림",
            ["WbioSrvc"] = "지문 · 얼굴 인식 (Windows Hello 를 안 쓰면)",
            ["wisvc"] = "Windows 참가자 프로그램",
            ["DoSvc"] = "배달 최적화 (업데이트 P2P)",
            ["SEMgrSvc"] = "결제 · NFC",
            ["WpcMonSvc"] = "자녀 보호",
            ["icssvc"] = "모바일 핫스팟",
            ["TrkWks"] = "분산 링크 추적",
            ["diagsvc"] = "진단 실행",
        };

        // ═══════════ 앱 제거 ═══════════
        public sealed class AppPkg { public string Name, Full, Display, Kind, Pfn; public bool Suggest; public int Risk; }   // Kind: appx · edge · onedrive · copilot.  Risk: 0 안전 · 1 주의 · 2 위험

        /// <summary>지워도 되는 기본 앱 (패키지 이름 앞부분 → 표시 이름)</summary>
        public static readonly Dictionary<string, string> Bloat = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Clipchamp.Clipchamp"] = "Clipchamp", ["Microsoft.BingNews"] = "뉴스", ["Microsoft.BingWeather"] = "날씨", ["Microsoft.BingSearch"] = "Bing 검색",
            ["Microsoft.MicrosoftSolitaireCollection"] = "Solitaire", ["MicrosoftTeams"] = "Teams (개인)", ["MSTeams"] = "Teams", ["Microsoft.GetHelp"] = "도움말 보기",
            ["Microsoft.Getstarted"] = "팁", ["Microsoft.WindowsFeedbackHub"] = "피드백 허브", ["Microsoft.WindowsMaps"] = "지도", ["Microsoft.People"] = "사람",
            ["Microsoft.MicrosoftOfficeHub"] = "Microsoft 365 (Office)", ["Microsoft.Todos"] = "To Do", ["Microsoft.549981C3F5F10"] = "Cortana",
            ["Microsoft.OutlookForWindows"] = "Outlook (새 버전)", ["microsoft.windowscommunicationsapps"] = "메일 및 일정", ["Microsoft.Windows.DevHome"] = "Dev Home",
            ["Microsoft.Copilot"] = "Copilot", ["Microsoft.PowerAutomateDesktop"] = "Power Automate", ["Microsoft.YourPhone"] = "휴대폰과 연결",
            ["Microsoft.ZuneMusic"] = "미디어 플레이어", ["Microsoft.ZuneVideo"] = "영화 및 TV", ["Microsoft.MicrosoftStickyNotes"] = "스티커 메모",
            ["Microsoft.WindowsSoundRecorder"] = "녹음기", ["Microsoft.WindowsAlarms"] = "알람 및 시계", ["Microsoft.Xbox.TCUI"] = "Xbox TCUI",
            ["Microsoft.XboxGamingOverlay"] = "Xbox Game Bar", ["Microsoft.GamingApp"] = "Xbox", ["Microsoft.XboxSpeechToTextOverlay"] = "Xbox 음성 입력",
            ["Microsoft.XboxIdentityProvider"] = "Xbox ID 공급자", ["Microsoft.MixedReality.Portal"] = "혼합 현실 포털", ["Microsoft.SkypeApp"] = "Skype",
            ["Microsoft.Wallet"] = "Wallet", ["Microsoft.Messaging"] = "메시지", ["Microsoft.Microsoft3DViewer"] = "3D 뷰어", ["Microsoft.Office.OneNote"] = "OneNote (Store)",
            ["Microsoft.WindowsCamera"] = "카메라", ["Microsoft.Windows.Photos"] = "사진", ["Microsoft.Paint"] = "그림판", ["Microsoft.ScreenSketch"] = "캡처 도구",
            ["Microsoft.WindowsCalculator"] = "계산기", ["Microsoft.WindowsNotepad"] = "메모장", ["Microsoft.WindowsTerminal"] = "터미널",
            ["MicrosoftCorporationII.QuickAssist"] = "빠른 지원", ["Microsoft.MicrosoftJournal"] = "Journal", ["MicrosoftCorporationII.MicrosoftFamily"] = "Microsoft Family",
            ["Microsoft.MSPaint"] = "Paint 3D", ["Microsoft.Office.Sway"] = "Sway", ["Microsoft.MicrosoftPCManager"] = "PC Manager", ["Microsoft.BingFinance"] = "금융",
            ["Microsoft.BingSports"] = "스포츠", ["Microsoft.BingTravel"] = "여행", ["Microsoft.BingFoodAndDrink"] = "요리", ["Microsoft.BingHealthAndFitness"] = "건강",
            ["MicrosoftWindows.CrossDevice"] = "휴대폰 연결 (교차 장치)", ["Microsoft.Windows.Ai.Copilot.Provider"] = "Copilot 공급자", ["Microsoft.WindowsCamera"] = "카메라",
        };
        /// <summary>지우면 영향이 있는 앱: 1 = 주의 (노란색), 2 = 위험 (빨간색) · 설명</summary>
        public static readonly Dictionary<string, (int lv, string note)> Risks = new Dictionary<string, (int, string)>(StringComparer.OrdinalIgnoreCase)
        {
            ["Microsoft.Edge"] = (2, "위젯 · 검색 · 도움말 링크 등 Windows 일부 기능이 영향을 받습니다"),
            ["Microsoft.XboxIdentityProvider"] = (1, "Xbox · Game Pass · 일부 PC 게임 로그인이 안 될 수 있습니다"),
            ["Microsoft.Xbox.TCUI"] = (1, "Xbox 로그인 · 친구 창을 쓰는 게임이 영향을 받을 수 있습니다"),
            ["Microsoft.XboxGamingOverlay"] = (1, "Win+G 게임 바 · 게임 녹화 · 캡처가 사라집니다"),
            ["Microsoft.GamingApp"] = (1, "Game Pass PC 게임 설치 · 실행에 필요합니다"),
            ["Microsoft.YourPhone"] = (1, "휴대폰 알림 · 사진 연결을 쓰면 지우지 마세요"),
            ["MicrosoftWindows.CrossDevice"] = (1, "휴대폰 연결 · 근거리 공유 기능이 영향을 받습니다"),
            ["Microsoft.Windows.Photos"] = (1, "기본 사진 보기 · 다른 뷰어를 먼저 설치하세요"),
            ["Microsoft.Paint"] = (1, "자주 쓰는 기본 도구입니다"), ["Microsoft.ScreenSketch"] = (1, "Win+Shift+S 화면 캡처가 사라집니다"),
            ["Microsoft.WindowsCalculator"] = (1, "자주 쓰는 기본 도구입니다"), ["Microsoft.WindowsNotepad"] = (1, "자주 쓰는 기본 도구입니다"),
            ["Microsoft.WindowsCamera"] = (1, "웹캠 확인 · 촬영 앱입니다"), ["Microsoft.WindowsTerminal"] = (1, "명령 프롬프트 · PowerShell 창이 옛 콘솔로 바뀝니다"),
            ["Microsoft.ZuneMusic"] = (1, "기본 음악 · 동영상 플레이어 · 다른 플레이어를 먼저 설치하세요"),
            ["Microsoft.WindowsAlarms"] = (1, "알람 · 타이머 · 집중 세션이 사라집니다"), ["Microsoft.MicrosoftStickyNotes"] = (1, "메모가 저장돼 있으면 먼저 옮기세요"),
            ["MicrosoftCorporationII.QuickAssist"] = (1, "원격 지원을 받을 때 씁니다"), ["Microsoft.OutlookForWindows"] = (1, "새 Outlook 으로 메일을 쓰면 지우지 마세요"),
            ["MSTeams"] = (1, "회사 · 학교 Teams 를 쓰면 지우지 마세요"),
        };
        public static int RiskOf(string name) => Risks.TryGetValue(name, out var r) ? r.lv : 0;
        public static string NoteOf(string name) => Risks.TryGetValue(name, out var r) ? r.note : null;
        // 지우면 곤란한 것 (목록에서 뺌)
        static readonly string[] Keep = { "Microsoft.WindowsStore", "Microsoft.StorePurchaseApp", "Microsoft.DesktopAppInstaller", "Microsoft.SecHealthUI", "Microsoft.VCLibs", "Microsoft.UI.Xaml", "Microsoft.NET", "Microsoft.WindowsAppRuntime", "Microsoft.HEIFImageExtension", "Microsoft.VP9VideoExtensions", "Microsoft.WebMediaExtensions", "Microsoft.WebpImageExtension", "Microsoft.HEVCVideoExtension", "Microsoft.AV1VideoExtension", "Microsoft.RawImageExtension", "MicrosoftWindows.Client", "Microsoft.ApplicationCompatibilityEnhancements", "Microsoft.Services.Store.Engagement", "Microsoft.Edge.GameAssist", "MicrosoftCorporationII.WinAppRuntime", "Microsoft.WidgetsPlatformRuntime", "Microsoft.Winget", "Microsoft.GamingServices", "Microsoft.LanguageExperiencePack", "Microsoft.Ink.Handwriting", "Microsoft.AVCEncoderVideoExtension", "Microsoft.MPEG2VideoExtension", "DolbyLaboratories.", "Microsoft.StartExperiencesApp", "Microsoft.OneDriveSync", "MicrosoftWindows.Client" };
        static readonly string[] Starred = { "Clipchamp.Clipchamp", "Microsoft.BingNews", "Microsoft.BingWeather", "Microsoft.BingSearch", "Microsoft.MicrosoftSolitaireCollection", "MicrosoftTeams", "Microsoft.GetHelp", "Microsoft.Getstarted", "Microsoft.WindowsFeedbackHub", "Microsoft.WindowsMaps", "Microsoft.People", "Microsoft.MicrosoftOfficeHub", "Microsoft.Todos", "Microsoft.549981C3F5F10", "Microsoft.Windows.DevHome", "Microsoft.PowerAutomateDesktop", "Microsoft.MixedReality.Portal", "Microsoft.SkypeApp", "Microsoft.Wallet", "Microsoft.Messaging", "Microsoft.Microsoft3DViewer", "microsoft.windowscommunicationsapps", "Microsoft.Copilot", "Microsoft.Windows.Ai.Copilot.Provider", "Microsoft.MicrosoftJournal", "MicrosoftCorporationII.MicrosoftFamily", "Microsoft.MSPaint", "Microsoft.Office.Sway", "Microsoft.MicrosoftPCManager", "Microsoft.BingFinance", "Microsoft.BingSports", "Microsoft.BingTravel", "Microsoft.BingFoodAndDrink", "Microsoft.BingHealthAndFitness" };

        static string PS(string script, out string output, int ms = 120000)
        {
            int rc = Kit.Run("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -Command \"[Console]::OutputEncoding=[Text.Encoding]::UTF8; " + script.Replace("\"", "\\\"") + "\"", out output, ms);
            return rc == 0 ? null : (output ?? "").Trim();
        }

        public static string EdgeExe
        {
            get
            {
                foreach (var pf in new[] { Environment.GetEnvironmentVariable("ProgramFiles(x86)"), Environment.GetEnvironmentVariable("ProgramFiles") })
                    if (pf != null && File.Exists(Path.Combine(pf, @"Microsoft\Edge\Application\msedge.exe"))) return Path.Combine(pf, @"Microsoft\Edge\Application\msedge.exe");
                return null;
            }
        }
        static string OneDriveExe
        {
            get
            {
                foreach (var p in new[] { Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\OneDrive\OneDrive.exe"), Path.Combine(Environment.GetEnvironmentVariable("ProgramFiles") ?? "", @"Microsoft OneDrive\OneDrive.exe"), Path.Combine(Environment.GetEnvironmentVariable("ProgramFiles(x86)") ?? "", @"Microsoft OneDrive\OneDrive.exe") })
                    if (File.Exists(p)) return p;
                return null;
            }
        }

        /// <summary>설치된 앱 (Edge · OneDrive · Copilot + 지울 수 있는 Store 앱). 아무것도 바꾸지 않음</summary>
        public static List<AppPkg> ListApps(out string err)
        {
            var r = new List<AppPkg>();
            if (EdgeExe != null) r.Add(new AppPkg { Name = "Microsoft.Edge", Full = "", Display = "Microsoft Edge", Kind = "edge", Risk = 2 });
            if (OneDriveExe != null) r.Add(new AppPkg { Name = "Microsoft.OneDrive", Full = "", Display = "OneDrive", Kind = "onedrive", Suggest = true });
            err = PS("Get-AppxPackage" + (Kit.IsAdmin ? " -AllUsers" : "") + " | ? { -not $_.IsFramework -and -not $_.NonRemovable -and $_.SignatureKind -eq 'Store' } | % { $_.Name + '|' + $_.PackageFullName + '|' + $_.PackageFamilyName }", out var o);
            if (err != null) err = "Store 앱 목록을 읽지 못했습니다: " + FirstLine(err);
            var apps = new List<AppPkg>();
            foreach (var line in (o ?? "").Split('\n').Select(x => x.Trim()).Where(x => x.Contains("|")))
            {
                var p = line.Split('|'); string n = p[0];
                if (Keep.Any(k => n.StartsWith(k, StringComparison.OrdinalIgnoreCase)) || apps.Any(x => x.Name == n)) continue;
                string disp = Bloat.TryGetValue(n, out var d) ? d : n;
                apps.Add(new AppPkg { Name = n, Full = p[1], Pfn = p.Length > 2 ? p[2] : null, Display = disp, Kind = "appx", Suggest = Starred.Contains(n, StringComparer.OrdinalIgnoreCase), Risk = RiskOf(n) });
            }
            // Copilot: 앱이 있거나 정책으로 아직 꺼지지 않았으면 '지우기 + 끄기' 한 항목으로
            var cop = apps.FirstOrDefault(x => x.Name.Equals("Microsoft.Copilot", StringComparison.OrdinalIgnoreCase));
            if (cop != null || !CopilotOff) { if (cop != null) apps.Remove(cop); r.Add(new AppPkg { Name = "Microsoft.Copilot", Full = cop?.Full ?? "", Pfn = cop?.Pfn ?? "Microsoft.Copilot_8wekyb3d8bbwe", Display = "Copilot", Kind = "copilot", Suggest = true }); }
            r.AddRange(apps);
            return r.OrderBy(x => x.Kind == "appx" ? 1 : 0).ThenBy(x => x.Suggest ? 0 : 1).ThenBy(x => x.Display, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        static Tweak CopilotPolicy => Policies.First(x => x.Id == "a.f.copilot");
        public static bool CopilotOff { get { try { return CopilotPolicy.IsOn; } catch { return false; } } }

        /// <summary>제거 기록 (되돌리기용) : appx:이름 → 패키지 패밀리 이름</summary>
        public sealed class Removed { public string Name, Display, Kind, Pfn; }
        public static List<Removed> RemovedList()
        {
            var r = new List<Removed>();
            foreach (var kv in Tweaks.Backup.Where(x => x.Key.StartsWith("rm:")))
            {
                var v = (kv.Value as string ?? "").Split('|');
                string name = kv.Key.Substring(3), kind = v.Length > 0 ? v[0] : "appx";
                if (kind == "edge" && EdgeExe != null || kind == "onedrive" && OneDriveExe != null) continue;
                r.Add(new Removed { Name = name, Kind = kind, Pfn = v.Length > 1 ? v[1] : "", Display = v.Length > 2 ? v[2] : name });
            }
            return r;
        }
        static void Remember(AppPkg a) { Tweaks.Backup["rm:" + a.Name] = a.Kind + "|" + (a.Pfn ?? "") + "|" + a.Display; Tweaks.SaveBackup(); }

        /// <summary>되돌리기: Edge · OneDrive 는 winget, Store 앱은 Microsoft Store 의 앱 페이지를 연다. null = 성공</summary>
        public static string Restore(Removed x)
        {
            string err = null;
            switch (x.Kind)
            {
                case "edge": err = ReinstallEdge(); break;
                case "onedrive": err = Apps.Run("install --id Microsoft.OneDrive -e --silent --accept-source-agreements --accept-package-agreements --disable-interactivity", out var o, 900000) == 0 || OneDriveExe != null ? null : FirstLine(o ?? "winget 실패"); break;
                default:
                    if (x.Kind == "copilot") Tweaks.Revert(CopilotPolicy);
                    if (!string.IsNullOrEmpty(x.Pfn)) try { Process.Start(new ProcessStartInfo("ms-windows-store://pdp/?PFN=" + Uri.EscapeDataString(x.Pfn)) { UseShellExecute = true }); } catch (Exception ex) { err = ex.Message; }
                    break;
            }
            if (err == null) { Tweaks.Backup.Remove("rm:" + x.Name); Tweaks.SaveBackup(); }
            return err;
        }

        /// <summary>다른 브라우저가 있는지 (Edge 를 지우기 전 확인)</summary>
        public static bool OtherBrowser
        {
            get
            {
                try { using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Clients\StartMenuInternet")) if (k != null && k.GetSubKeyNames().Any(n => n.IndexOf("Edge", StringComparison.OrdinalIgnoreCase) < 0 && n.IndexOf("IEXPLORE", StringComparison.OrdinalIgnoreCase) < 0)) return true; } catch { }
                try { using (var k = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Clients\StartMenuInternet")) if (k != null && k.GetSubKeyNames().Any(n => n.IndexOf("Edge", StringComparison.OrdinalIgnoreCase) < 0)) return true; } catch { }
                return false;
            }
        }

        /// <summary>앱 제거 (모든 사용자 + 새 사용자에게도 설치되지 않게). null = 성공</summary>
        /// <summary>마지막 제거의 경고 (성공했지만 일부 단계가 안 됨). 없으면 null</summary>
        public static string Warn;
        static bool StillThere(string q) { PS("@(Get-AppxPackage -AllUsers -Name '" + q + "').Count", out var c); return (c ?? "").Trim() != "0"; }
        public static string RemoveApp(AppPkg a)
        {
            Warn = null;
            var e0 = RemoveCore(a);
            if (e0 == null) Remember(a);
            return e0;
        }
        static string RemoveCore(AppPkg a)
        {
            switch (a.Kind)
            {
                case "edge": return RemoveEdge();
                case "copilot":
                    var pe = Tweaks.Apply(CopilotPolicy);
                    try { using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced")) k.SetValue("ShowCopilotButton", 0, RegistryValueKind.DWord); } catch { }
                    foreach (var n in new[] { "Microsoft.Copilot", "Microsoft.Windows.Ai.Copilot.Provider" })
                        PS("Get-AppxPackage -AllUsers -Name '" + n + "' | Remove-AppxPackage -AllUsers -EA SilentlyContinue; Get-AppxProvisionedPackage -Online | ? DisplayName -eq '" + n + "' | Remove-AppxProvisionedPackage -Online -EA SilentlyContinue | Out-Null", out _, 300000);
                    return pe;
                case "onedrive":
                    foreach (var p in Process.GetProcessesByName("OneDrive")) try { p.Kill(); } catch { }
                    var setup = new[] { Path.Combine(Environment.SystemDirectory, "OneDriveSetup.exe"), Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), @"SysWOW64\OneDriveSetup.exe") }.FirstOrDefault(File.Exists);
                    if (setup != null) Kit.Run(setup, "/uninstall", 180000);
                    if (OneDriveExe != null) Apps.Run("uninstall --id Microsoft.OneDrive --silent --accept-source-agreements --disable-interactivity", out _, 300000);
                    return OneDriveExe == null ? null : "OneDrive 를 지우지 못했습니다";
                default:
                    string q = a.Name.Replace("'", "''");
                    var e = PS("Get-AppxPackage -AllUsers -Name '" + q + "' | Remove-AppxPackage -AllUsers -EA Stop", out var o, 300000);
                    if (e != null && StillThere(q)) return FirstLine(e);
                    // 새 사용자에게 다시 설치되지 않게 (provisioned). 일부 PC 는 DISM 이 막혀 있음 → 제거 자체는 성공으로 보고 경고만
                    if (PS("try { Get-AppxProvisionedPackage -Online -EA Stop | ? DisplayName -eq '" + q + "' | Remove-AppxProvisionedPackage -Online -EA Stop | Out-Null } catch { Write-Output $_.Exception.Message; exit 3 }", out var po, 300000) != null)
                    { Warn = "새 사용자에게 다시 설치되지 않게 하는 단계는 이 PC 에서 막혀 있습니다 (지금 있는 사용자에게서는 지웠습니다)."; Kit.Log("provisioned 제거 실패 " + a.Name + ": " + FirstLine(po ?? "")); }
                    return null;
            }
        }
        static string FirstLine(string s) { var l = s.Split('\n').Select(x => x.Trim()).FirstOrDefault(x => x.Length > 0) ?? s; return l.Length > 200 ? l.Substring(0, 200) + "…" : l; }

        /// <summary>Edge 제거: Edge 설치 관리자의 공식 제거 경로 (AllowUninstall) 를 씀. WebView2 는 남김</summary>
        static string RemoveEdge()
        {
            string app = Path.GetDirectoryName(EdgeExe ?? "");
            if (string.IsNullOrEmpty(app)) return null;
            var setup = Directory.GetDirectories(app).Select(d => Path.Combine(d, @"Installer\setup.exe")).Where(File.Exists).OrderByDescending(x => x).FirstOrDefault();
            if (setup == null) return "Edge 설치 관리자(setup.exe)를 찾지 못했습니다";
            try { using (var k = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry32).CreateSubKey(@"SOFTWARE\Microsoft\EdgeUpdateDev")) k.SetValue("AllowUninstall", "", RegistryValueKind.String); } catch { }
            foreach (var p in Process.GetProcessesByName("msedge")) try { p.Kill(); } catch { }
            Kit.Run(setup, "--uninstall --system-level --verbose-logging --force-uninstall", 300000);
            // 시작 메뉴 · 바탕 화면에 남은 바로 가기
            foreach (var lnk in new[] { Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu), @"Programs\Microsoft Edge.lnk"), Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory), "Microsoft Edge.lnk") })
                try { if (File.Exists(lnk)) File.Delete(lnk); } catch { }
            return EdgeExe == null ? null : "Edge 를 지우지 못했습니다 (이 Windows 빌드가 Edge 제거를 막고 있을 수 있습니다)";
        }
        public static string ReinstallEdge() => Apps.Run("install --id Microsoft.Edge -e --silent --accept-source-agreements --accept-package-agreements --disable-interactivity", out var o, 900000) == 0 || EdgeExe != null ? null : FirstLine(o ?? "winget 실패");

        // ═══════════ 로컬 보안 정책 (secedit) ═══════════
        public sealed class SecKey { public string Key, Name, Unit, Help; public int Min, Max; public bool Bool; }
        public static readonly SecKey[] SecKeys =
        {
            new SecKey { Key = "MinimumPasswordLength", Name = "최소 암호 길이", Unit = "글자", Min = 0, Max = 14, Help = "0 = 빈 암호 허용" },
            new SecKey { Key = "MaximumPasswordAge", Name = "최대 암호 사용 기간", Unit = "일 (날짜)", Min = -1, Max = 999, Help = "-1 = 만료 없음" },
            new SecKey { Key = "MinimumPasswordAge", Name = "최소 암호 사용 기간", Unit = "일 (날짜)", Min = 0, Max = 998 },
            new SecKey { Key = "PasswordHistorySize", Name = "최근 암호 기억", Unit = "개 (암호)", Min = 0, Max = 24, Help = "같은 암호를 다시 못 씀" },
            new SecKey { Key = "PasswordComplexity", Name = "암호는 복잡해야 함", Bool = true },
            new SecKey { Key = "LockoutBadCount", Name = "계정 잠금 임계값", Unit = "번 틀리면", Min = 0, Max = 999, Help = "0 = 잠그지 않음" },
            new SecKey { Key = "LockoutDuration", Name = "계정 잠금 기간", Unit = "분", Min = -1, Max = 99999, Help = "-1 = 관리자가 풀 때까지" },
            new SecKey { Key = "ResetLockoutCount", Name = "잠금 횟수 초기화", Unit = "분 후", Min = 1, Max = 99999 },
            new SecKey { Key = "EnableGuestAccount", Name = "Guest 계정 사용", Bool = true },
            new SecKey { Key = "EnableAdminAccount", Name = "기본 제공 Administrator 계정 사용", Bool = true },
            new SecKey { Key = "LSAAnonymousNameLookup", Name = "익명 SID/이름 변환 허용", Bool = true },
        };
        static string SecDir => Path.Combine(Path.GetTempPath(), "QuickSup-sec");

        /// <summary>현재 [System Access] 값 읽기. 실패하면 null + err</summary>
        public static Dictionary<string, int> ReadSec(out string err)
        {
            err = null;
            try
            {
                Directory.CreateDirectory(SecDir);
                string f = Path.Combine(SecDir, "cur.inf"); try { File.Delete(f); } catch { }
                if (Kit.Run("secedit.exe", "/export /cfg \"" + f + "\" /areas SECURITYPOLICY /quiet", out var o, 60000) != 0 || !File.Exists(f)) { err = (o ?? "").Trim().Length > 0 ? o.Trim() : "secedit 실패 (관리자 권한 필요)"; return null; }
                var d = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                bool inSec = false;
                foreach (var line in File.ReadAllLines(f, Encoding.Unicode))
                {
                    var l = line.Trim();
                    if (l.StartsWith("[")) { inSec = l.Equals("[System Access]", StringComparison.OrdinalIgnoreCase); continue; }
                    if (!inSec) continue;
                    var m = Regex.Match(l, @"^(\w+)\s*=\s*(-?\d+)");
                    if (m.Success) d[m.Groups[1].Value] = int.Parse(m.Groups[2].Value);
                }
                // 처음 한 번 원래 정책 백업
                string bk = Path.Combine(Kit.DataDir, "secpol-backup.inf");
                if (!File.Exists(bk)) { Directory.CreateDirectory(Kit.DataDir); File.Copy(f, bk); }
                return d;
            }
            catch (Exception ex) { err = ex.Message; return null; }
        }
        public static bool SecHasBackup => File.Exists(Path.Combine(Kit.DataDir, "secpol-backup.inf"));

        /// <summary>[System Access] 값 적용 (바뀐 것만)</summary>
        public static string WriteSec(Dictionary<string, int> vals)
        {
            if (vals.Count == 0) return null;
            var sb = new StringBuilder();
            sb.AppendLine("[Unicode]").AppendLine("Unicode=yes").AppendLine("[System Access]");
            foreach (var kv in vals) sb.AppendLine(kv.Key + " = " + kv.Value);
            sb.AppendLine("[Version]").AppendLine("signature=\"$CHICAGO$\"").AppendLine("Revision=1");
            return Configure(sb.ToString());
        }
        public static string RestoreSec()
        {
            string bk = Path.Combine(Kit.DataDir, "secpol-backup.inf");
            if (!File.Exists(bk)) return "백업이 없어 되돌릴 수 없습니다";
            var e = Configure(File.ReadAllText(bk, Encoding.Unicode));
            if (e == null) try { File.Delete(bk); } catch { }
            return e;
        }
        static string Configure(string inf)
        {
            try
            {
                Directory.CreateDirectory(SecDir);
                string f = Path.Combine(SecDir, "new.inf"), db = Path.Combine(SecDir, "new.sdb");
                try { File.Delete(db); } catch { }
                File.WriteAllText(f, inf, Encoding.Unicode);
                int rc = Kit.Run("secedit.exe", "/configure /db \"" + db + "\" /cfg \"" + f + "\" /areas SECURITYPOLICY /quiet", out var o, 120000);
                return rc == 0 ? null : (o ?? "").Trim().Length > 0 ? o.Trim() : "secedit 실패 (코드 " + rc + ")";
            }
            catch (Exception ex) { return ex.Message; }
        }

        // ── 보안 옵션 (레지스트리) ──
        public static int UacLevel
        {
            get
            {
                int G(string n, int d) { try { using (var k = Registry.LocalMachine.OpenSubKey(Sys)) return Convert.ToInt32(k?.GetValue(n) ?? d); } catch { return d; } }
                if (G("EnableLUA", 1) == 0) return 4;
                int c = G("ConsentPromptBehaviorAdmin", 5), s = G("PromptOnSecureDesktop", 1);
                return c == 2 ? 0 : c == 0 ? 3 : s == 0 ? 2 : 1;
            }
        }
        public static readonly string[] UacNames = { "항상 알림", "앱이 바꿀 때만 알림 (기본)", "앱이 바꿀 때만 알림 (화면 어둡게 안 함)", "알리지 않음", "UAC 끔 (다시 시작 필요)" };
        public static string SetUac(int level)
        {
            try
            {
                if (!Tweaks.Backup.ContainsKey("sec.uac")) { Tweaks.Backup["sec.uac"] = (double)UacLevel; Tweaks.SaveBackup(); }
                using (var k = Registry.LocalMachine.CreateSubKey(Sys))
                {
                    k.SetValue("EnableLUA", level == 4 ? 0 : 1, RegistryValueKind.DWord);
                    k.SetValue("ConsentPromptBehaviorAdmin", level == 0 ? 2 : level == 3 || level == 4 ? 0 : 5, RegistryValueKind.DWord);
                    k.SetValue("PromptOnSecureDesktop", level <= 1 ? 1 : 0, RegistryValueKind.DWord);
                }
                return null;
            }
            catch (Exception ex) { return ex.Message; }
        }
        public static RegVal CadReq => R(LM, Sys, "DisableCAD", 0);
        public static RegVal HideLast => R(LM, Sys, "DontDisplayLastUserName", 1);
        public static RegVal BlankPw => R(LM, @"SYSTEM\CurrentControlSet\Control\Lsa", "LimitBlankPasswordUse", 1);
        public static string Notice(bool title) { try { using (var k = Registry.LocalMachine.OpenSubKey(Sys)) return k?.GetValue(title ? "legalnoticecaption" : "legalnoticetext") as string ?? ""; } catch { return ""; } }

        /// <summary>보안 옵션 값 하나 켜기 · 끄기 (끄면 반대값)</summary>
        public static void SetFlag(RegVal v, bool on)
        {
            int val = on ? Convert.ToInt32(v.Value) : 1 - Convert.ToInt32(v.Value);
            using (var b = RegistryKey.OpenBaseKey(v.Hive, RegistryView.Registry64)) using (var k = b.CreateSubKey(v.Key, true)) k.SetValue(v.Name, val, RegistryValueKind.DWord);
        }
        public static void SetNotice(string title, string text)
        {
            using (var k = Registry.LocalMachine.CreateSubKey(Sys)) { k.SetValue("legalnoticecaption", title ?? "", RegistryValueKind.String); k.SetValue("legalnoticetext", text ?? "", RegistryValueKind.String); }
        }

        // ── 복원 지점 ──
        public static string RestorePoint()
        {
            // 하루 한 번 제한을 잠깐 풂
            try { using (var k = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\SystemRestore")) k.SetValue("SystemRestorePointCreationFrequency", 0, RegistryValueKind.DWord); } catch { }
            var e = PS("Enable-ComputerRestore -Drive \"$env:SystemDrive\\\" -EA SilentlyContinue; Checkpoint-Computer -Description 'QuickSup' -RestorePointType MODIFY_SETTINGS -EA Stop", out var o, 300000);
            return e == null ? null : FirstLine(e);
        }
    }

    /// <summary>방화벽 프로필 (netsh)</summary>
    static class Firewall
    {
        static readonly string[] Profiles = { "Domain", "Standard", "Public" };
        static readonly string[] Netsh = { "domainprofile", "privateprofile", "publicprofile" };
        static bool On(string p) { try { using (var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\SharedAccess\Parameters\FirewallPolicy\" + p + "Profile")) return Convert.ToInt32(k?.GetValue("EnableFirewall") ?? 1) != 0; } catch { return true; } }
        public static bool AllOff() => Profiles.All(p => !On(p));
        public static string Off()
        {
            if (!Tweaks.Backup.ContainsKey("a.sec.fw")) { Tweaks.Backup["a.sec.fw"] = string.Join(",", Profiles.Select(p => On(p) ? "1" : "0")); Tweaks.SaveBackup(); }
            return Kit.Run("netsh.exe", "advfirewall set allprofiles state off", 20000) == 0 ? null : "netsh 실패";
        }
        public static string Restore()
        {
            string[] st = Tweaks.Backup.TryGetValue("a.sec.fw", out var v) && v is string s ? s.Split(',') : new[] { "1", "1", "1" };
            for (int i = 0; i < 3; i++) Kit.Run("netsh.exe", "advfirewall set " + Netsh[i] + " state " + (st.ElementAtOrDefault(i) == "0" ? "off" : "on"), 20000);
            Tweaks.Backup.Remove("a.sec.fw"); Tweaks.SaveBackup();
            return null;
        }
    }
}
