using Avalonia;
using Blitz.Net.Input;
using GarudaKapak.Core.Data;
using GarudaKapak.Core.Ecs;
using GarudaKapak.Core.Engine;

namespace GarudaKapak.Desktop;

internal static class Program
{
    public static bool CaptureScreenshotsMode { get; private set; }
    public static string ScreenshotOutputDir { get; private set; } = "docs/screenshots";

    [STAThread]
    public static void Main(string[] args)
    {
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i].Equals("--capture-screenshots", StringComparison.OrdinalIgnoreCase))
            {
                CaptureScreenshotsMode = true;
                if (i + 1 < args.Length && !args[i + 1].StartsWith("--"))
                    ScreenshotOutputDir = args[i + 1];
            }
        }

        if (CaptureScreenshotsMode)
        {
            Directory.CreateDirectory(ScreenshotOutputDir);
            CaptureHeadlessGameplayScreenshots(ScreenshotOutputDir);
        }

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .LogToTrace();

    /// <summary>
    /// Captures deterministic high-action gameplay screenshots directly from Blitz.Net's framebuffer
    /// using Game.RunHeadless + Game.SaveScreenshot!
    /// </summary>
    private static void CaptureHeadlessGameplayScreenshots(string outDir)
    {
        // 1. Jakarta Urban Rain Combat + Mount + 4-Hero Squad Action!
        using (var game = new GarudaKapakGame(enableDiskPersistence: false))
        {
            game.RunHeadless(frames: 2, frameSeconds: 1 / 60.0);
            game.StartCombat(GameModeKind.StoryCampaign, stageIndex: 0, HeroId.WiroSableng,
                [HeroId.JoniStm, HeroId.Gaban, HeroId.HabibSorban], showIntro: false);
            game.Simulation.SpawnMount(MountId.KudaSandelwood, 260f, 295f);
            game.Simulation.SpawnEnemy(EnemyId.GengMotor, 390f, 248f);
            game.Simulation.SpawnEnemy(EnemyId.Preman, 310f, 232f);
            game.Simulation.SpawnEnemy(EnemyId.Pocong, 435f, 278f);
            game.Simulation.SpawnEnemy(EnemyId.Genderuwo, 470f, 255f, isBoss: true);

            for (int f = 0; f < 40; f++)
            {
                game.Input.SetKey(Keys.D, f < 24);
                game.Input.SetKey(Keys.U, f == 26); // Wiro Angin Gila 212!
                game.Input.SetKey(Keys.J, f == 32);
                game.Tick(1 / 60.0);
            }
            game.SaveScreenshot(Path.Combine(outDir, "gameplay_jakarta.png"));
        }

        // 2. Wayang Shadow-Theater Ultimate Cut-In at Borobudur!
        using (var game = new GarudaKapakGame(enableDiskPersistence: false))
        {
            game.RunHeadless(frames: 2, frameSeconds: 1 / 60.0);
            game.StartCombat(GameModeKind.StoryCampaign, stageIndex: 4, HeroId.WiroSableng,
                [HeroId.Surti, HeroId.Gaban], showIntro: false);
            game.Simulation.SpawnEnemy(EnemyId.GarudaHitam, 380f, 250f, isBoss: true);
            game.Simulation.SpawnEnemy(EnemyId.Leak, 320f, 275f);
            ref var vit = ref game.Simulation.World.Get<FighterVitals>(game.Simulation.HeroEntities[0]);
            vit.UltimateGauge = 100f;
            for (int f = 0; f < 16; f++)
            {
                game.Input.SetKey(Keys.R, f == 8); // Trigger Wayang Ultimate!
                game.Tick(1 / 60.0);
            }
            game.SaveScreenshot(Path.Combine(outDir, "gameplay_wayang_ultimate.png"));
        }

        // 3. Final Boss Maharaja Kala Naga Phase 3 (Naga + Gunung Meletus!) + Garuda Muda Mount!
        using (var game = new GarudaKapakGame(enableDiskPersistence: false))
        {
            game.RunHeadless(frames: 2, frameSeconds: 1 / 60.0);
            game.StartCombat(GameModeKind.StoryCampaign, stageIndex: 9, HeroId.Gaban,
                [HeroId.WiroSableng, HeroId.Surti, HeroId.HabibSorban], showIntro: false);
            game.Simulation.SpawnMount(MountId.GarudaMuda, 195f, 290f);
            var boss = game.Simulation.SpawnEnemy(EnemyId.MaharajaKalaNaga, 465f, 255f, isBoss: true);
            ref var bec = ref game.Simulation.World.Get<EnemyComponent>(boss);
            ref var btr = ref game.Simulation.World.Get<Transform25D>(boss);
            ref var bvit = ref game.Simulation.World.Get<FighterVitals>(boss);
            bec.BossPhase = 3;
            bec.HasTransformedPhase2 = true;
            bec.HasTransformedPhase3 = true;
            btr.Scale = 2.25f;
            bvit.Hp = bvit.MaxHp * 0.28f;

            for (int f = 0; f < 55; f++)
            {
                game.Input.SetKey(Keys.D, f < 25);
                game.Input.SetKey(Keys.I, f == 34); // Gaban Laser Tempest!
                game.Tick(1 / 60.0);
            }
            game.SaveScreenshot(Path.Combine(outDir, "gameplay_kalanaga_boss.png"));
        }

        // 4. Side-Scrolling Nusantara Credits Parade (Ariana Mischa Fadhila — Syubadubin Studios!)
        using (var game = new GarudaKapakGame(enableDiskPersistence: false))
        {
            game.RunHeadless(frames: 2, frameSeconds: 1 / 60.0);
            game.StartSideScrollingCredits();
            for (int f = 0; f < 560; f++)
                game.Tick(1 / 60.0);
            game.SaveScreenshot(Path.Combine(outDir, "gameplay_credits.png"));
        }

        // 5. Mounted Combat Showcase: Wiro Sableng astride Kuda Sandelwood & Joni on Kerbau Raksasa vs Geng Motor!
        using (var game = new GarudaKapakGame(enableDiskPersistence: false))
        {
            game.RunHeadless(frames: 2, frameSeconds: 1 / 60.0);
            game.StartCombat(GameModeKind.StoryCampaign, stageIndex: 0, HeroId.WiroSableng,
                [HeroId.Surti], showIntro: false);
            var h0 = game.Simulation.HeroEntities[0];
            ref var htr = ref game.Simulation.World.Get<Transform25D>(h0);
            htr.X = 185f;
            htr.Z = 258f;
            game.Simulation.SpawnMount(MountId.KudaSandelwood, htr.X + 4f, htr.Z);
            game.Simulation.SpawnMount(MountId.KerbauRaksasa, 120f, 295f);
            game.Simulation.SpawnEnemy(EnemyId.GengMotor, 385f, 256f);
            game.Simulation.SpawnEnemy(EnemyId.Preman, 460f, 240f);
            game.Simulation.SpawnEnemy(EnemyId.Genderuwo, 515f, 270f);

            for (int f = 0; f < 28; f++)
            {
                game.Input.SetKey(Keys.E, f == 1);      // Mount Kuda Sandelwood!
                game.Input.SetKey(Keys.D, f >= 4 && f < 22);
                game.Input.SetKey(Keys.J, f == 24);     // Mounted axe cleave!
                game.Tick(1 / 60.0);
            }
            game.SaveScreenshot(Path.Combine(outDir, "gameplay_mounted_combat.png"));
        }
    }
}
