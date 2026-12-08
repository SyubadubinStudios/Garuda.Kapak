using Blitz.Net.Ecs;
using Blitz.Net.Input;
using Blitz.Net.Networking;
using GarudaKapak.Core.Audio;
using GarudaKapak.Core.Combat;
using GarudaKapak.Core.Data;
using GarudaKapak.Core.Ecs;
using GarudaKapak.Core.Engine;
using GarudaKapak.Core.Networking;
using GarudaKapak.Core.Progression;
using Xunit;

namespace GarudaKapak.Tests;

public sealed class GarudaKapakTests
{
    [Fact]
    public void Catalogs_ContainAllRequiredHeroesMountsEnemiesStagesAndCredits()
    {
        Assert.Equal(5, HeroCatalog.All.Length);
        Assert.Contains(HeroCatalog.All, h => h.Name == "Joni STM" && h.Skills.Length == 3);
        Assert.Contains(HeroCatalog.All, h => h.Name == "Wiro Sableng" && h.Skills.Length == 3);
        Assert.Contains(HeroCatalog.All, h => h.Name == "Gaban" && h.Skills.Length == 3);
        Assert.Contains(HeroCatalog.All, h => h.Name == "Surti" && h.Skills.Length == 4);
        Assert.Contains(HeroCatalog.All, h => h.Name == "Habib Sorban" && h.Skills.Length == 3);

        Assert.Equal(6, MountCatalog.All.Length);
        Assert.Equal(20, EnemyCatalog.All.Length); // 7 Gaib + 5 Mitologi + 7 Modern + 1 Maharaja Kala Naga
        Assert.Equal(11, StageCatalog.All.Length); // 10 Main + 1 Secret Stage Kahyangan Garuda
        Assert.True(StageCatalog.All[10].IsSecret);
        Assert.True(RelicCatalog.All.Length >= 9);

        Localization.Current = Language.Indonesian;
        Assert.Contains("Ariana Mischa Fadhila", Localization.StudioCredit);
        Assert.Contains("Syubadubin Studios", Localization.StudioCredit);
        Localization.Current = Language.English;
        Assert.Contains("Ariana Mischa Fadhila", Localization.StudioCredit);
        Localization.Current = Language.Indonesian;
    }

    [Fact]
    public void Combat_LightHeavyAirComboAndWayangUltimate_DealDamageAndBuildStyleRank()
    {
        using var audio = new NusantaraAudioEngine();
        var prog = new RpgProgressionManager(enableDiskPersistence: false);
        var sim = new CombatSimulation(audio, prog);
        sim.StartRun(GameModeKind.StoryCampaign, 0, HeroId.WiroSableng, [HeroId.JoniStm], showIntroCutscene: false);

        var hero = sim.HeroEntities[0];
        var enemy = sim.SpawnEnemy(EnemyId.Genderuwo, 142f, 227f);
        float startHp = sim.World.Get<FighterVitals>(enemy).Hp;

        // Execute Light Combo + Heavy Launcher
        for (int f = 0; f < 30; f++)
        {
            var inp = new PlayerInputSnapshot { LightPressed = f == 1, HeavyPressed = f == 14 };
            sim.Step(1f / 60f, inp);
        }

        Assert.True(sim.World.Get<FighterVitals>(enemy).Hp < startHp, "Enemy should take combo damage");
        Assert.True(sim.ComboCount >= 1);

        // Trigger Wayang Ultimate Cut-In
        ref var vit = ref sim.World.Get<FighterVitals>(hero);
        vit.UltimateGauge = 100f;
        sim.Step(1f / 60f, new PlayerInputSnapshot { UltimatePressed = true });

        Assert.True(sim.WayangCutInTimer > 0.5f, "Wayang Shadow-Theater Ultimate cut-in must activate");
        Assert.Contains("MATAHARI NAGA 212", sim.WayangCutInTitle);
    }

    [Fact]
    public void MountSystem_HeroCanMountAttackAndDismount()
    {
        using var audio = new NusantaraAudioEngine();
        var prog = new RpgProgressionManager(enableDiskPersistence: false);
        var sim = new CombatSimulation(audio, prog);
        sim.StartRun(GameModeKind.StoryCampaign, 4, HeroId.Gaban, null, showIntroCutscene: false);

        var hero = sim.HeroEntities[0];
        ref var htr = ref sim.World.Get<Transform25D>(hero);
        var mount = sim.SpawnMount(MountId.GarudaMuda, htr.X + 8f, htr.Z);
        var target = sim.SpawnEnemy(EnemyId.Leak, htr.X + 60f, htr.Z);

        // Mount Garuda Muda
        sim.Step(1f / 60f, new PlayerInputSnapshot { GrabMountPressed = true });
        Assert.Equal(mount, sim.World.Get<FighterCombatState>(hero).MountedEntity);

        // Execute Mount Attack (fires Golden Feathers!)
        sim.Step(1f / 60f, new PlayerInputSnapshot { LightPressed = true });
        Assert.True(sim.ProjectileEntities.Count > 0, "Garuda Muda mount attack should fire golden feather projectiles");

        // Dismount
        sim.Step(1f / 60f, new PlayerInputSnapshot { GrabMountPressed = true });
        Assert.Equal(Entity.Null, sim.World.Get<FighterCombatState>(hero).MountedEntity);
    }

    [Fact]
    public void GrabAndThrow_GrabsAndHurlsEnemyWithSplashDamage()
    {
        using var audio = new NusantaraAudioEngine();
        var prog = new RpgProgressionManager(enableDiskPersistence: false);
        var sim = new CombatSimulation(audio, prog);
        sim.StartRun(GameModeKind.StoryCampaign, 0, HeroId.JoniStm, null, showIntroCutscene: false);

        var hero = sim.HeroEntities[0];
        ref var htr = ref sim.World.Get<Transform25D>(hero);
        var foe1 = sim.SpawnEnemy(EnemyId.Preman, htr.X + 16f, htr.Z);
        var foe2 = sim.SpawnEnemy(EnemyId.Preman, htr.X + 80f, htr.Z);
        float foe2HpBefore = sim.World.Get<FighterVitals>(foe2).Hp;

        // Grab foe1
        sim.Step(1f / 60f, new PlayerInputSnapshot { GrabMountPressed = true });
        Assert.Equal(FighterAction.GrabHold, sim.World.Get<FighterCombatState>(hero).Action);

        // Throw foe1 into foe2!
        sim.Step(1f / 60f, new PlayerInputSnapshot { HeavyPressed = true });
        Assert.True(sim.World.Get<FighterVitals>(foe2).Hp < foe2HpBefore, "Thrown enemy should bowl into foes behind them");
    }

    [Fact]
    public void FinalBoss_MaharajaKalaNaga_TransformsAcrossAllThreePhases()
    {
        using var audio = new NusantaraAudioEngine();
        var prog = new RpgProgressionManager(enableDiskPersistence: false);
        var sim = new CombatSimulation(audio, prog);
        sim.StartRun(GameModeKind.StoryCampaign, 9, HeroId.HabibSorban, null, showIntroCutscene: false);

        var hero = sim.HeroEntities[0];
        ref var htr = ref sim.World.Get<Transform25D>(hero);
        var boss = sim.SpawnEnemy(EnemyId.MaharajaKalaNaga, htr.X + 36f, htr.Z, isBoss: true);

        // Drop HP below 66% threshold and trigger a hit -> Phase 2 Transformation!
        ref var bvit = ref sim.World.Get<FighterVitals>(boss);
        bvit.Hp = bvit.MaxHp * 0.65f;
        ref var hvit = ref sim.World.Get<FighterVitals>(hero);
        hvit.UltimateGauge = 100f;
        sim.Step(1f / 60f, new PlayerInputSnapshot { UltimatePressed = true });

        Assert.Equal(2, sim.World.Get<EnemyComponent>(boss).BossPhase);
        Assert.Equal(GameOverlayEventKind.BossPhaseTransform, sim.OverlayEvent);
        sim.DismissOverlay();

        // Drop HP below 33% threshold and strike -> Phase 3 Volcano Eruption!
        bvit = ref sim.World.Get<FighterVitals>(boss);
        bvit.Hp = bvit.MaxHp * 0.30f;
        hvit = ref sim.World.Get<FighterVitals>(hero);
        hvit.UltimateGauge = 100f;
        sim.Step(1f / 60f, new PlayerInputSnapshot { UltimatePressed = true });

        Assert.Equal(3, sim.World.Get<EnemyComponent>(boss).BossPhase);
        Assert.Equal(GameOverlayEventKind.BossPhaseTransform, sim.OverlayEvent);
    }

    [Fact]
    public void RpgProgression_AwardsXpLevelsUpAndForgesUpgrades()
    {
        var prog = new RpgProgressionManager(enableDiskPersistence: false);
        float baseAtk = prog.GetHeroAttack(HeroId.Surti);
        bool leveled = prog.AwardXpAndGold(HeroId.Surti, xp: 300, gold: 250, out bool didLevel);
        Assert.True(leveled && didLevel);
        Assert.True(prog.GetHero(HeroId.Surti).Level >= 2);

        bool upgraded = prog.TryUpgradeStat(HeroId.Surti, "ATK", out _);
        Assert.True(upgraded);
        Assert.True(prog.GetHeroAttack(HeroId.Surti) > baseAtk);

        prog.RecordStageClear(10, StyleRank.SSS, 42);
        Assert.True(prog.Data.NewGamePlusUnlocked);
        Assert.Equal(3, prog.Data.StageBestStars[10]);
    }

    [Fact]
    public void NusantaraAudioEngine_RendersProceduralGamelanAndSfxOffline()
    {
        using var audio = new NusantaraAudioEngine(sampleRate: 22050);
        audio.PlayMusic(NusantaraMusicTrack.MysticNusantara, crossfade: 0f);
        audio.PlaySfx(CombatSfxId.HeavyHit, 0.9f);
        var rendered = audio.Mixer.RenderOffline(0.35);

        Assert.True(rendered.Samples.Length > 0);
        bool hasSignal = false;
        foreach (float s in rendered.Samples)
        {
            if (MathF.Abs(s) > 0.001f) { hasSignal = true; break; }
        }
        Assert.True(hasSignal, "Procedural Nusantara audio mixer should output non-silent PCM");
    }

    [Fact]
    public void CoopNetworkSession_ConnectsAndSyncsOverLoopbackTransport()
    {
        var (serverTransport, clientTransport, net) = LoopbackNetwork.CreatePair(LoopbackConditions.Perfect, seed: 212);

        using var host = new CoopNetworkSession();
        using var client = new CoopNetworkSession();

        host.StartHost(7777, "WiroHost", HeroId.WiroSableng, serverTransport);
        client.ConnectClient("loopback", 7777, "GabanGuest", HeroId.Gaban, clientTransport, serverTransport.LocalAddress);

        for (int i = 0; i < 60; i++)
        {
            net.Advance(1.0 / 60.0);
            host.Update(1.0 / 60.0);
            client.Update(1.0 / 60.0);
        }

        Assert.True(host.Peers.Count >= 2, "Host should register connected Co-op client");
        client.SendLocalHeroState(420f, 250f, 1, FighterAction.HeavyAttack);

        for (int i = 0; i < 15; i++)
        {
            net.Advance(1.0 / 60.0);
            host.Update(1.0 / 60.0);
            client.Update(1.0 / 60.0);
        }

        Assert.True(host.TryGetRemoteState(1, out var remote));
        Assert.InRange(remote.X, 415f, 425f);
        Assert.Equal(FighterAction.HeavyAttack, remote.Action);
    }

    [Fact]
    public void HeadlessGame_RunsCombatAndSideScrollingCreditsWithoutErrors()
    {
        using var game = new GarudaKapakGame(enableDiskPersistence: false);
        game.RunHeadless(frames: 15, frameSeconds: 1.0 / 60.0);

        game.StartCombat(GameModeKind.RoguelikeExpedition, 2, HeroId.Surti, [HeroId.HabibSorban], showIntro: false);
        for (int i = 0; i < 30; i++)
        {
            game.Input.SetKey(Keys.D, i < 15);
            game.Input.SetKey(Keys.U, i == 18);
            game.Tick(1.0 / 60.0);
        }

        game.StartSideScrollingCredits();
        for (int i = 0; i < 20; i++)
            game.Tick(1.0 / 60.0);

        Assert.True(game.CreditsElapsed > 0.25f);
        Assert.Equal(800, game.Framebuffer.Width);
        Assert.Equal(450, game.Framebuffer.Height);
    }

    [Fact]
    public void KeyframeAnimatorAndNpcs_AnimateSmoothlyAndSpawnWithStages()
    {
        var idle = GarudaKapak.Core.World.KeyframeAnimator.EvaluateHero(FighterAction.Idle, 0.3f, 0f, 0f, 1);
        var attack = GarudaKapak.Core.World.KeyframeAnimator.EvaluateHero(FighterAction.HeavyAttack, 0.2f, 0.22f, 0.30f, 1);
        var bossP3 = GarudaKapak.Core.World.KeyframeAnimator.EvaluateKalaNaga(3, FighterAction.Idle, 0.5f, 0f, 0f, -1);
        var npcCheer = GarudaKapak.Core.World.KeyframeAnimator.EvaluateNpc(0.18f, isCheering: true);

        Assert.Equal(0, idle.FrameIndex);
        Assert.Equal(2, attack.FrameIndex);
        Assert.Equal(3, bossP3.FrameIndex);
        Assert.True(npcCheer.OffsetY < 0f, "Cheering NPC should hop upward via keyframe curve");

        using var audio = new NusantaraAudioEngine();
        var prog = new RpgProgressionManager(enableDiskPersistence: false);
        var sim = new CombatSimulation(audio, prog);
        sim.StartRun(GameModeKind.StoryCampaign, 0, HeroId.WiroSableng, null, showIntroCutscene: false);
        Assert.True(sim.NpcEntities.Count >= 2, "Stages should populate animated friendly Nusantara NPCs");
    }

    [Fact]
    public void HeroRunCycles_GengMotorPose_AndSeamlessAssetsAreValid()
    {
        // Verify smooth 4-frame hero run cycle selects dedicated run strip across all 4 frames
        var seenFrames = new HashSet<int>();
        for (int i = 0; i < 20; i++)
        {
            var pose = GarudaKapak.Core.World.KeyframeAnimator.EvaluateHero(FighterAction.Walk, i * 0.05f, 0f, 0f, 1);
            Assert.True(pose.UseRunStrip, "Walking heroes must use dedicated 4-frame run sprite strips");
            seenFrames.Add(pose.FrameIndex);
        }
        Assert.Equal(4, seenFrames.Count);

        // Verify Geng Motor motorcycle keyframe evaluation
        var bikerWalk = GarudaKapak.Core.World.KeyframeAnimator.EvaluateEnemy(
            EnemyId.GengMotor, FighterAction.Walk, false, 0.25f, 0f, 0f, -1);
        Assert.True(bikerWalk.Rotation > 0f, "Charging Geng Motor facing left should tilt into wheelie");

        // Verify all new Rodin run strips, seated mounted sheets, seamless backdrops & roads exist in output Assets
        string assetsDir = Path.Combine(AppContext.BaseDirectory, "Assets");
        string[] requiredSprites =
        [
            "hero_joni_run.png", "hero_wiro_run.png", "hero_gaban_run.png",
            "hero_surti_run.png", "hero_habib_run.png",
            "heroes_mounted_a.png", "heroes_mounted_b.png",
            "enemy_urban.png", "enemy_gaib.png", "mounts_land.png", "mounts_sky.png"
        ];
        foreach (string f in requiredSprites)
            Assert.True(File.Exists(Path.Combine(assetsDir, "Sprites", f)), $"Missing sprite asset: {f}");

        string[] requiredBackdrops =
        [
            "bg_jakarta.png", "bg_pasarmalam.png", "bg_kuburan.png",
            "bg_jungle.png", "bg_borobudur.png", "bg_ocean.png", "bg_palace.png"
        ];
        foreach (string f in requiredBackdrops)
            Assert.True(File.Exists(Path.Combine(assetsDir, "Backdrops", f)), $"Missing backdrop asset: {f}");

        string[] requiredRoads = ["road_jakarta.png", "road_nature.png", "road_temple.png", "road_volcano.png"];
        foreach (string f in requiredRoads)
            Assert.True(File.Exists(Path.Combine(assetsDir, "Roads", f)), $"Missing road asset: {f}");
    }
}
