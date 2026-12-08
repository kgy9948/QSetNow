using System;
using System.Drawing;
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
                Name = "QSetNow", Repo = "kgy9948/QSetNow", Brand = Color.FromArgb(0x1D, 0xB3, 0xA0),
                DescKo = "새 PC 준비 — 필수 프로그램 · 드라이버 · 최적화", DescEn = "New PC setup — apps, drivers and tweaks",
                NeedsAdmin = true, ExtraThemes = false, Cli = false,
            };
            if (Updater.HandleApplyUpdate(args)) return 0;
            if (args.Length >= 2 && args[0] == "--shot") { DevShot.Run(args, () => { MainForm.Demo(); return new MainForm(); }); return 0; }
            if (Kit.ElevateIfNeeded(args)) return 0;
            if (!Kit.SingleInstance()) return 0;
            Kit.RunGui(() => new MainForm());
            return 0;
        }
    }
}
