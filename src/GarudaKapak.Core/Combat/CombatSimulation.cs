using System.Numerics;
using Blitz.Net.Ecs;
using EcsWorld = Blitz.Net.Ecs.World;
using Blitz.Net.Mathematics;
using GarudaKapak.Core.Audio;
using GarudaKapak.Core.Data;
using GarudaKapak.Core.Ecs;
using GarudaKapak.Core.Networking;
using GarudaKapak.Core.Progression;

namespace GarudaKapak.Core.Combat;

public sealed record HudHeroSnapshot(
    HeroId HeroId,
    string Name,
    int Slot,
    bool IsPlayer,
    float Hp,
    float MaxHp,
    float DisplayHp,
    float Mp,
    float MaxMp,
    float Shield,
    float UltimateGauge,
    int Level,
    MountId ActiveMount,
    float MountHp,
    float MountMaxHp,
    float SkillCd1,
    float SkillCd2,
    float SkillCd3,
    float SkillCd4,
    bool IsAlive);

public sealed record HudBossSnapshot(
    bool Active,
    string Title,
    EnemyId BossId,
    float Hp,
    float MaxHp,
    int Phase,
    int MaxPhases);

public sealed record HudSnapshot(
    GameModeKind Mode,
    int StageNumber,
    string StageName,
    string RegionName,
    WeatherKind Weather,
    int WaveIndex,
    int TotalWaves,
    int Score,
    int GoldEarned,
    int ComboCount,
    int MaxCombo,
    StyleRank StyleRank,
    float StyleMeter,
    bool GoArrowVisible,
    float WayangCutInTimer,
    HeroId WayangCutInHero,
    string WayangCutInTitle,
    string BannerNotification,
    float BannerTimer,
    HudBossSnapshot Boss,
    HudHeroSnapshot[] Squad,
    List<RelicDef> ActiveRelics,
    RelicDef[]? PendingRelicChoices,
    GameOverlayEventKind OverlayEvent,
    string OverlaySpeaker,
    string OverlayTitle,
    string OverlayMessage,
    string OverlayArtAsset,
    bool IsPaused);

/// <summary>
/// Full 2.5D Belt-Scrolling Beat 'em Up ECS simulation using Blitz.Net.Ecs.World.
/// Supports 5 Heroes, 4P Squad/Co-op, 6 Mounts, 19 Enemies, 3-Phase Maharaja Kala Naga,
/// Air Combos, Grab & Throw, Parry/Counter, Team Combo, Wayang Ultimate, 11 Stages,
/// Survival, Boss Rush, Roguelike Expedition, and New Game Plus.
/// </summary>
public sealed class CombatSimulation
{
    public const float GroundMinZ = 188f;
    public const float GroundMaxZ = 330f;
    public const float Gravity = 780f;
    public const float StageLength = 1920f;

    public EcsWorld World { get; private set; } = new();
    public NusantaraAudioEngine Audio { get; }
    public RpgProgressionManager Progression { get; }
    public CoopNetworkSession? CoopSession { get; set; }

    // Active run configuration
    public GameModeKind Mode { get; private set; } = GameModeKind.StoryCampaign;
    public StageDef CurrentStage { get; private set; } = StageCatalog.All[0];
    public int StageIndex { get; private set; }
    public bool IsNewGamePlus => Mode == GameModeKind.NewGamePlus;

    // Camera & Juice state
    public float CameraX { get; set; }
    public float CameraTargetX { get; private set; }
    public float CameraLockMinX { get; private set; }
    public float CameraLockMaxX { get; private set; } = StageLength;
    public float ShakeStrength { get; private set; }
    public float ShakeTimer { get; private set; }
    public float HitstopTimer { get; private set; }
    public float LightningFlashAlpha { get; private set; }
    public float ScreenFlashAlpha { get; private set; }
    public Color ScreenFlashColor { get; private set; } = Color.White;

    // Signature Wayang Cut-In Ultimate state
    public float WayangCutInTimer { get; private set; }
    public HeroId WayangCutInHero { get; private set; }
    public string WayangCutInTitle { get; private set; } = "";

    // Waves, Style Rank & Score
    public int CurrentWaveIndex { get; private set; }
    public int TotalWaves { get; private set; } = 3;
    public bool WaveLocked { get; private set; }
    public bool StageCompleted { get; private set; }
    public int Score { get; private set; }
    public int GoldEarned { get; private set; }
    public int ComboCount { get; private set; }
    public int MaxCombo { get; private set; }
    public float ComboDecayTimer { get; private set; }
    public float StyleMeter { get; private set; }
    public StyleRank StyleRank { get; private set; } = StyleRank.D;
    public float ElapsedTime { get; private set; }
    public float SurvivalWaveTimer { get; private set; }
    public int BossRushIndex { get; private set; }

    // Overlays & Cutscenes
    public GameOverlayEventKind OverlayEvent { get; private set; } = GameOverlayEventKind.None;
    public string OverlaySpeaker { get; private set; } = "";
    public string OverlayTitle { get; private set; } = "";
    public string OverlayMessage { get; private set; } = "";
    public string OverlayArtAsset { get; private set; } = "title_keyart.png";
    public bool IsPaused { get; set; }

    public string BannerNotification { get; private set; } = "";
    public float BannerTimer { get; private set; }

    // Roguelike Expedition relics
    public List<RelicDef> ActiveRelics { get; } = new(16);
    public RelicDef[]? PendingRelicChoices { get; private set; }

    // Pooled lists to avoid per-frame allocations
    public List<Entity> HeroEntities { get; } = new(4);
    public List<Entity> EnemyEntities { get; } = new(48);
    public List<Entity> MountEntities { get; } = new(8);
    public List<Entity> ProjectileEntities { get; } = new(64);
    public List<Entity> PickupEntities { get; } = new(32);
    public List<Entity> PropEntities { get; } = new(16);
    public List<Entity> NpcEntities { get; } = new(8);

    public List<SlashArcVfx> SlashArcs { get; } = new(64);
    public List<ImpactFlareVfx> ImpactFlares { get; } = new(64);
    public List<DustPuffVfx> DustPuffs { get; } = new(96);
    public List<EnergyBoltVfx> EnergyBolts { get; } = new(32);
    public List<AfterimageVfx> Afterimages { get; } = new(64);
    public List<DamagePopupVfx> DamagePopups { get; } = new(96);
    public List<ShockwaveVfx> Shockwaves { get; } = new(32);
    public List<MeteorHazardVfx> MeteorHazards { get; } = new(24);

    // Particle burst callbacks (hooked by GarudaKapakGame's Blitz.Net ParticleSystem2D)
    public Action<Vector2, Color, int>? OnSparkBurst;
    public Action<Vector2, Color, int>? OnFireBurst;

    private FastRandom _rng = new(212_1945);
    private float _networkSyncTimer;
    private float _meteorSpawnTimer;
    private readonly List<Entity> _destroyQueue = new(32);
    private HeroId[] _squadHeroes = [HeroId.WiroSableng, HeroId.JoniStm];
    private int _squadSize = 2;

    public CombatSimulation(NusantaraAudioEngine audio, RpgProgressionManager progression)
    {
        Audio = audio;
        Progression = progression;
    }

    public void StartRun(GameModeKind mode, int stageIndex, HeroId primaryHero, HeroId[]? companions = null, bool showIntroCutscene = true)
    {
        Mode = mode;
        StageIndex = Math.Clamp(stageIndex, 0, StageCatalog.All.Length - 1);
        CurrentStage = StageCatalog.GetByIndex(StageIndex);

        var squad = new List<HeroId> { primaryHero };
        if (companions != null)
        {
            foreach (var c in companions)
            {
                if (squad.Count < 4) squad.Add(c);
            }
        }
        _squadHeroes = squad.ToArray();
        _squadSize = _squadHeroes.Length;

        ActiveRelics.Clear();
        PendingRelicChoices = null;
        Score = 0;
        GoldEarned = 0;
        ComboCount = 0;
        MaxCombo = 0;
        StyleMeter = 0f;
        StyleRank = StyleRank.D;
        BossRushIndex = 0;
        ElapsedTime = 0f;

        ResetStageWorld(showIntroCutscene);
    }

    public void AdvanceToNextStage()
    {
        if (Mode == GameModeKind.StoryCampaign || Mode == GameModeKind.NewGamePlus)
        {
            if (StageIndex + 1 < 10)
            {
                StageIndex++;
                CurrentStage = StageCatalog.GetByIndex(StageIndex);
                ResetStageWorld(showIntroCutscene: true);
            }
            else
            {
                OverlayEvent = GameOverlayEventKind.VictoryEnding;
                OverlayTitle = Localization.T("KEMENANGAN NUSANTARA!", "VICTORY FOR NUSANTARA!");
                OverlayMessage = Localization.T(
                    "Maharaja Kala Naga telah tumbang! Fajar kembali menyinari Nusantara.",
                    "Maharaja Kala Naga has fallen! Dawn illuminates the archipelago once more.");
                OverlayArtAsset = "title_keyart.png";
                Audio.PlayMusic(NusantaraMusicTrack.VictoryCredits);
            }
        }
        else
        {
            ResetStageWorld(showIntroCutscene: false);
        }
    }

    public void ResetStageWorld(bool showIntroCutscene)
    {
        World = new EcsWorld();
        HeroEntities.Clear();
        EnemyEntities.Clear();
        MountEntities.Clear();
        ProjectileEntities.Clear();
        PickupEntities.Clear();
        PropEntities.Clear();
        NpcEntities.Clear();
        SlashArcs.Clear();
        ImpactFlares.Clear();
        DustPuffs.Clear();
        EnergyBolts.Clear();
        Afterimages.Clear();
        DamagePopups.Clear();
        Shockwaves.Clear();
        MeteorHazards.Clear();
        _destroyQueue.Clear();

        CameraX = 0f;
        CameraTargetX = 0f;
        CameraLockMinX = 0f;
        CameraLockMaxX = Mode is GameModeKind.SurvivalArena or GameModeKind.BossRush ? 760f : StageLength;
        CurrentWaveIndex = 0;
        TotalWaves = Mode switch
        {
            GameModeKind.SurvivalArena => 99,
            GameModeKind.RoguelikeExpedition => 12,
            GameModeKind.BossRush => 7,
            _ => CurrentStage.Waves.Length
        };
        WaveLocked = false;
        StageCompleted = false;
        WayangCutInTimer = 0f;
        HitstopTimer = 0f;
        ShakeTimer = 0f;
        SurvivalWaveTimer = 1.0f;
        _meteorSpawnTimer = 2.0f;
        OverlayEvent = GameOverlayEventKind.None;
        IsPaused = false;

        // Spawn Player 1 + Squad (up to 4 heroes!)
        for (int i = 0; i < _squadSize; i++)
        {
            SpawnHero(_squadHeroes[i], slot: i, isPlayerControlled: i == 0,
                startX: 110f - i * 32f, startZ: 245f + (i % 2 == 0 ? -18f : 18f));
        }

        // Spawn iconic destructible street props & living Nusantara NPCs along the stage!
        SpawnStageProps();
        SpawnStageNpcs();

        // Spawn an early mount in Survival/Roguelike/BossRush so players immediately experience mounts!
        if (Mode is GameModeKind.SurvivalArena or GameModeKind.RoguelikeExpedition or GameModeKind.BossRush)
        {
            SpawnMount(CurrentStage.FeaturedMount, 340f, 275f);
            SpawnDynamicWave();
        }
        else
        {
            // Also place a stage-featured mount near the opening stretch in Secret Stage
            if (CurrentStage.IsSecret)
                SpawnMount(CurrentStage.FeaturedMount, 240f, 270f);
        }

        // Choose fitting Nusantara music track
        Audio.PlayMusic(StageIndex switch
        {
            0 or 1 => NusantaraMusicTrack.UrbanArcade,
            9 => NusantaraMusicTrack.BossBattle,
            _ => NusantaraMusicTrack.MysticNusantara
        });

        if (showIntroCutscene && Mode is GameModeKind.StoryCampaign or GameModeKind.NewGamePlus)
        {
            OverlayEvent = GameOverlayEventKind.StoryCutscene;
            OverlaySpeaker = Localization.T(CurrentStage.IntroSpeaker);
            OverlayTitle = $"STAGE {CurrentStage.Number} · {Localization.T(CurrentStage.Name)}";
            OverlayMessage = Localization.T(CurrentStage.IntroLine);
            OverlayArtAsset = CurrentStage.BackdropAsset;
        }
        else
        {
            ShowBanner($"{Localization.ModeTitle(Mode)} · {Localization.T(CurrentStage.Name)}", 2.8f);
        }
    }

    public Entity SpawnHero(HeroId heroId, int slot, bool isPlayerControlled, float startX, float startZ)
    {
        var def = HeroCatalog.Get(heroId);
        var prog = Progression.GetHero(heroId);
        float maxHp = Progression.GetHeroMaxHp(heroId) + GetRelicHpBonus();
        float maxMp = Progression.GetHeroMaxMp(heroId);
        float atk = Progression.GetHeroAttack(heroId) * (1f + GetRelicAttackPct());
        float spd = Progression.GetHeroMoveSpeed(heroId) * (1f + GetRelicSpeedPct());

        var e = World.CreateEntity(
            new Transform25D { X = startX, Z = startZ, Y = 0f, Facing = 1, Scale = 1f },
            new Velocity25D(),
            new HeroComponent
            {
                HeroId = heroId,
                PlayerSlot = slot,
                IsPlayerControlled = isPlayerControlled,
                Level = prog.Level
            });
        World.Add(e, new FighterVitals
        {
            Hp = maxHp,
            MaxHp = maxHp,
            DisplayHp = maxHp,
            Mp = maxMp,
            MaxMp = maxMp,
            Shield = 0f,
            UltimateGauge = 35f,
            Attack = atk,
            Defense = def.BaseDefense + prog.Level * 0.6f,
            MoveSpeed = spd,
            JumpForce = def.JumpForce,
            AttackSpeed = def.AttackSpeed,
            CritChance = 0.12f + GetRelicCritPct(),
            Lifesteal = GetRelicLifestealPct()
        });
        World.Add(e, new FighterCombatState
        {
            Action = FighterAction.Idle,
            GrabbedEntity = Entity.Null,
            MountedEntity = Entity.Null
        });

        HeroEntities.Add(e);
        return e;
    }

    public Entity SpawnEnemy(EnemyId enemyId, float x, float z, bool isBoss = false)
    {
        var def = EnemyCatalog.Get(enemyId);
        Progression.RecordEnemyEncounter(enemyId);

        float stageScale = 1f + StageIndex * 0.11f;
        float ngMult = IsNewGamePlus ? 1.55f : 1f;
        float modeMult = Mode == GameModeKind.SurvivalArena ? 1f + CurrentWaveIndex * 0.12f : 1f;
        float bossMult = isBoss && enemyId != EnemyId.MaharajaKalaNaga ? 2.5f : 1f;
        float maxHp = def.BaseHp * stageScale * ngMult * modeMult * bossMult;
        float atk = def.BaseAttack * (1f + StageIndex * 0.08f) * (IsNewGamePlus ? 1.35f : 1f);

        var e = World.CreateEntity(
            new Transform25D
            {
                X = x,
                Z = Math.Clamp(z, GroundMinZ, GroundMaxZ),
                Y = def.IsFloating ? 26f : 0f,
                Facing = -1,
                Scale = isBoss && enemyId != EnemyId.MaharajaKalaNaga ? def.Scale * 1.24f : def.Scale
            },
            new Velocity25D(),
            new EnemyComponent
            {
                EnemyId = enemyId,
                Category = def.Category,
                AiPattern = def.AiPattern,
                IsBoss = isBoss || enemyId == EnemyId.MaharajaKalaNaga,
                IsEliteGolden = IsNewGamePlus,
                BossPhase = 1,
                AiThinkTimer = _rng.NextFloat(0.2f, 0.7f),
                AttackCooldown = _rng.NextFloat(0.6f, 1.3f),
                DesiredOffsetX = _rng.NextFloat(38f, 82f) * (_rng.NextBool() ? 1f : -1f),
                DesiredOffsetZ = _rng.NextFloat(-24f, 24f)
            });
        World.Add(e, new FighterVitals
        {
            Hp = maxHp,
            MaxHp = maxHp,
            DisplayHp = maxHp,
            Mp = 100f,
            MaxMp = 100f,
            Attack = atk,
            Defense = isBoss ? 8f : 3f,
            MoveSpeed = def.MoveSpeed * (IsNewGamePlus ? 1.15f : 1f),
            JumpForce = 240f,
            AttackSpeed = 1f
        });
        World.Add(e, new FighterCombatState
        {
            Action = FighterAction.Idle,
            GrabbedEntity = Entity.Null,
            MountedEntity = Entity.Null
        });

        EnemyEntities.Add(e);
        return e;
    }

    public Entity SpawnMount(MountId mountId, float x, float z)
    {
        var def = MountCatalog.Get(mountId);
        var e = World.CreateEntity(
            new Transform25D { X = x, Z = Math.Clamp(z, GroundMinZ + 12f, GroundMaxZ - 12f), Y = def.CanHover ? 16f : 0f, Facing = 1, Scale = 1f },
            new Velocity25D(),
            new MountComponent
            {
                MountId = mountId,
                Hp = def.MaxHp,
                MaxHp = def.MaxHp,
                Rider = Entity.Null
            });
        MountEntities.Add(e);
        ShowBanner(Localization.T($"MOUNT TIBA: {def.Name}! Tekan [E] untuk menunggang!", $"MOUNT ARRIVED: {def.Name}! Press [E] to mount!"), 2.4f);
        Audio.PlaySfx(CombatSfxId.MountCall, 0.8f);
        return e;
    }

    private void SpawnStageProps()
    {
        PropKind[] pool = StageIndex switch
        {
            0 or 1 => [PropKind.GerobakBakso, PropKind.WarungPecel, PropKind.TongMinyak, PropKind.PetiPusaka],
            2 or 3 => [PropKind.LenteraBambu, PropKind.PetiPusaka, PropKind.WarungPecel],
            _ => [PropKind.BatuCandi, PropKind.PetiPusaka, PropKind.TongMinyak, PropKind.LenteraBambu]
        };

        int count = Mode is GameModeKind.SurvivalArena or GameModeKind.BossRush ? 3 : 7;
        for (int i = 0; i < count; i++)
        {
            float px = 210f + i * (Mode is GameModeKind.SurvivalArena or GameModeKind.BossRush ? 170f : 225f);
            float pz = i % 2 == 0 ? GroundMinZ + 18f : GroundMaxZ - 22f;
            var kind = pool[i % pool.Length];
            var e = World.CreateEntity(
                new Transform25D { X = px, Z = pz, Y = 0f, Facing = 1, Scale = 1f },
                new DestructiblePropComponent
                {
                    Kind = kind,
                    Hp = 35f,
                    MaxHp = 35f,
                    ExplodesOnBreak = kind == PropKind.TongMinyak
                });
            PropEntities.Add(e);
        }
    }

    public void DismissOverlay()
    {
        if (OverlayEvent is GameOverlayEventKind.StoryCutscene or GameOverlayEventKind.BossIntro or GameOverlayEventKind.BossPhaseTransform)
        {
            OverlayEvent = GameOverlayEventKind.None;
            Audio.PlaySfx(CombatSfxId.UiConfirm, 0.7f, uiBus: true);
        }
    }

    public void SelectRelic(int index)
    {
        if (PendingRelicChoices == null || index < 0 || index >= PendingRelicChoices.Length) return;
        var relic = PendingRelicChoices[index];
        ActiveRelics.Add(relic);
        PendingRelicChoices = null;
        OverlayEvent = GameOverlayEventKind.None;

        // Apply relic buffs immediately to all active heroes
        foreach (var he in HeroEntities)
        {
            if (!World.IsAlive(he)) continue;
            ref var vit = ref World.Get<FighterVitals>(he);
            vit.MaxHp += relic.MaxHpBonus;
            vit.Hp = MathF.Min(vit.MaxHp, vit.Hp + relic.MaxHpBonus + 25f);
            vit.Attack *= (1f + relic.AttackBonusPct);
            vit.MoveSpeed *= (1f + relic.SpeedBonusPct);
            vit.CritChance += relic.CritBonusPct;
            vit.Lifesteal += relic.LifestealPct;
        }

        Audio.PlaySfx(CombatSfxId.PickupFood, 0.9f, 1.15f);
        ShowBanner(Localization.T($"PUSAKA DIPEROLEH: {relic.Name.Id}!", $"RELIC FORGED: {relic.Name.En}!"), 2.6f);
        SpawnDynamicWave();
    }

    public void Step(float dt, in PlayerInputSnapshot p1Input, in PlayerInputSnapshot? p2Input = null)
    {
        if (IsPaused) return;

        // Allow overlays to pause combat simulation cleanly
        if (OverlayEvent != GameOverlayEventKind.None)
        {
            if (ScreenFlashAlpha > 0f) ScreenFlashAlpha = MathF.Max(0f, ScreenFlashAlpha - dt * 2.2f);
            return;
        }

        ElapsedTime += dt;

        if (BannerTimer > 0f) BannerTimer = MathF.Max(0f, BannerTimer - dt);
        if (ScreenFlashAlpha > 0f) ScreenFlashAlpha = MathF.Max(0f, ScreenFlashAlpha - dt * 2.6f);
        if (LightningFlashAlpha > 0f) LightningFlashAlpha = MathF.Max(0f, LightningFlashAlpha - dt * 3.8f);

        if (CurrentStage.Weather is WeatherKind.Thunderstorm or WeatherKind.EruptingInferno)
        {
            if (_rng.NextFloat() < dt * 0.22f)
                LightningFlashAlpha = 0.72f;
        }

        // Wayang Ultimate Cut-In freeze beat
        if (WayangCutInTimer > 0f)
        {
            WayangCutInTimer = MathF.Max(0f, WayangCutInTimer - dt);
            UpdateVfxLists(dt * 0.45f);
            return;
        }

        // Impact hitstop frames (signature beat-'em-up crunch!)
        if (HitstopTimer > 0f)
        {
            HitstopTimer = MathF.Max(0f, HitstopTimer - dt);
            if (ShakeTimer > 0f) ShakeTimer = MathF.Max(0f, ShakeTimer - dt);
            return;
        }

        if (ShakeTimer > 0f)
        {
            ShakeTimer = MathF.Max(0f, ShakeTimer - dt);
            if (ShakeTimer <= 0f) ShakeStrength = 0f;
        }

        // Combo & Style Rank decay
        if (ComboCount > 0)
        {
            ComboDecayTimer -= dt;
            if (ComboDecayTimer <= 0f)
            {
                ComboCount = 0;
            }
        }
        StyleMeter = MathF.Max(0f, StyleMeter - dt * 6.5f);
        StyleRank = ComputeStyleRank(StyleMeter);

        // Update heroes (Player 1, optional Local P2, or Smart AI Squad)
        for (int i = 0; i < HeroEntities.Count; i++)
        {
            var he = HeroEntities[i];
            if (!World.IsAlive(he)) continue;
            ref var hc = ref World.Get<HeroComponent>(he);
            if (hc.PlayerSlot == 0)
                UpdateHeroEntity(he, dt, p1Input);
            else if (hc.PlayerSlot == 1 && p2Input.HasValue)
                UpdateHeroEntity(he, dt, p2Input.Value);
            else
                UpdateAiAllyHero(he, dt);
        }

        // Update Enemies & Bosses
        for (int i = 0; i < EnemyEntities.Count; i++)
        {
            var ee = EnemyEntities[i];
            if (!World.IsAlive(ee)) continue;
            UpdateEnemyEntity(ee, dt);
        }

        // Update Mounts & Friendly Nusantara NPCs
        UpdateMounts(dt);
        UpdateNpcs(dt);

        // Update Projectiles, Pickups, Meteors & VFX
        UpdateProjectiles(dt);
        UpdatePickups(dt);
        UpdateMeteorHazards(dt);
        UpdateVfxLists(dt);

        // Flush destroyed entities safely
        FlushDestroyed();

        // Update Waves, Progression & Camera
        UpdateWaveDirector(dt);
        UpdateCamera(dt);

        // Co-op UDP sync
        if (CoopSession != null && CoopSession.IsActive)
        {
            CoopSession.Update(dt);
            _networkSyncTimer += dt;
            if (_networkSyncTimer >= 1f / 20f && HeroEntities.Count > 0 && World.IsAlive(HeroEntities[0]))
            {
                _networkSyncTimer = 0f;
                ref var tr = ref World.Get<Transform25D>(HeroEntities[0]);
                ref var st = ref World.Get<FighterCombatState>(HeroEntities[0]);
                CoopSession.SendLocalHeroState(tr.X, tr.Z, tr.Facing, st.Action);
            }
        }
    }

    private void UpdateHeroEntity(Entity e, float dt, in PlayerInputSnapshot input)
    {
        ref var tr = ref World.Get<Transform25D>(e);
        ref var vel = ref World.Get<Velocity25D>(e);
        ref var vit = ref World.Get<FighterVitals>(e);
        ref var st = ref World.Get<FighterCombatState>(e);
        ref var hc = ref World.Get<HeroComponent>(e);
        var def = HeroCatalog.Get(hc.HeroId);

        st.AnimTime += dt;
        vit.DisplayHp += (vit.Hp - vit.DisplayHp) * MathF.Min(1f, dt * 6f);

        // Dead / auto-revive for allies, Game Over if all heroes fall
        if (vit.Hp <= 0f)
        {
            st.Action = FighterAction.Dead;
            if (!hc.IsPlayerControlled)
            {
                hc.ReviveTimer += dt;
                if (hc.ReviveTimer >= 9f)
                {
                    hc.ReviveTimer = 0f;
                    vit.Hp = vit.MaxHp * 0.5f;
                    st.Action = FighterAction.Idle;
                    st.InvincibleTimer = 2f;
                    AddPopup(tr.X, tr.Z - 42f, 0, Color.FromHex("#10B981"), customTag: "BANGKIT!");
                }
            }
            return;
        }

        // Timers & MP Regen
        float mpRegen = (hc.HeroId == HeroId.WiroSableng ? 8.5f : 6.2f) * (1f + GetRelicMpRegenBonus());
        vit.Mp = MathF.Min(vit.MaxMp, vit.Mp + mpRegen * dt);
        if (st.InvincibleTimer > 0f) st.InvincibleTimer -= dt;
        if (st.ParryWindowTimer > 0f) st.ParryWindowTimer -= dt;
        if (st.HitFlashTimer > 0f) st.HitFlashTimer -= dt;
        if (st.DashCooldown > 0f) st.DashCooldown -= dt;
        if (st.ComboWindowTimer > 0f) st.ComboWindowTimer -= dt;
        if (st.SkillCd1 > 0f) st.SkillCd1 = MathF.Max(0f, st.SkillCd1 - dt);
        if (st.SkillCd2 > 0f) st.SkillCd2 = MathF.Max(0f, st.SkillCd2 - dt);
        if (st.SkillCd3 > 0f) st.SkillCd3 = MathF.Max(0f, st.SkillCd3 - dt);
        if (st.SkillCd4 > 0f) st.SkillCd4 = MathF.Max(0f, st.SkillCd4 - dt);

        // Handle Grabbed Enemy positioning
        if (st.Action == FighterAction.GrabHold)
        {
            if (st.GrabbedEntity == Entity.Null || !World.IsAlive(st.GrabbedEntity))
            {
                st.Action = FighterAction.Idle;
                st.GrabbedEntity = Entity.Null;
            }
            else
            {
                ref var gtr = ref World.Get<Transform25D>(st.GrabbedEntity);
                gtr.X = tr.X + tr.Facing * 24f;
                gtr.Z = tr.Z + 1f;
                gtr.Y = 6f;
                st.ActionTimer -= dt;
                if (input.LightPressed)
                {
                    // Knee/Pommel pummel during grab!
                    ApplyDamageToEnemy(st.GrabbedEntity, e, vit.Attack * 0.7f, 0f, 0f, def.WeaponGlow, false);
                    Audio.PlaySfx(CombatSfxId.LightHit, 0.8f, 1.15f);
                }
                else if (input.HeavyPressed || input.GrabMountPressed || st.ActionTimer <= 0f)
                {
                    ExecuteGrabThrow(e, ref tr, ref st, ref vit);
                }
                return;
            }
        }

        // Active locked actions (Attacks, Skills, Dash, Hurt, Launched)
        if (st.Action is FighterAction.Hurt or FighterAction.Launched or FighterAction.Knockdown)
        {
            Apply25DPhysics(ref tr, ref vel, dt, clampCamera: true);
            st.ActionTimer -= dt;
            if (st.ActionTimer <= 0f && tr.Y <= 0.1f)
            {
                st.Action = FighterAction.Idle;
                st.InvincibleTimer = 0.35f;
            }
            return;
        }

        if (st.Action == FighterAction.Dash)
        {
            Apply25DPhysics(ref tr, ref vel, dt, clampCamera: true);
            st.ActionTimer -= dt;
            if ((int)(st.AnimTime * 35f) % 2 == 0)
            {
                Afterimages.Add(new AfterimageVfx
                {
                    X = tr.X, Z = tr.Z, Y = tr.Y, Facing = tr.Facing, HeroId = hc.HeroId,
                    FrameIndex = 1, Life = 0.24f, MaxLife = 0.24f, Tint = def.WeaponGlow
                });
                EmitDustPuffs(tr.X - tr.Facing * 10f, tr.Z, 2, new Color(210, 200, 185, 165));
            }
            if (st.ActionTimer <= 0f)
            {
                vel.Vx = 0f;
                st.Action = FighterAction.Idle;
            }
            return;
        }

        bool isMounted = st.MountedEntity != Entity.Null && World.IsAlive(st.MountedEntity);

        // Check high-priority triggers: Ultimate, Team Combo, Mount/Grab, Dash/Parry, Skills
        if (input.UltimatePressed && vit.UltimateGauge >= 100f)
        {
            TriggerHeroUltimate(e, ref tr, ref vit, ref st, def);
            return;
        }

        if (input.TeamComboPressed && vit.Mp >= 30f && HeroEntities.Count > 1)
        {
            TriggerTeamCombo(e, ref tr, ref vit, ref st, def);
            return;
        }

        if (input.GrabMountPressed)
        {
            if (isMounted)
            {
                DismountHero(e, ref tr, ref st);
                return;
            }
            if (TryMountNearby(e, ref tr, ref st))
                return;
            if (TryGrabNearbyEnemy(e, ref tr, ref st))
                return;
        }

        if (input.DashParryPressed && st.DashCooldown <= 0f)
        {
            TriggerDashOrParry(ref tr, ref vel, ref st, def, hc.HeroId, input.MoveX);
            return;
        }

        // Skills U/I/O/P
        int requestedSkill = input.Skill1Pressed ? 1 : input.Skill2Pressed ? 2 : input.Skill3Pressed ? 3 : input.Skill4Pressed ? 4 : 0;
        if (requestedSkill > 0 && requestedSkill <= def.Skills.Length && CanActForAttack(st.Action))
        {
            if (TryStartHeroSkill(e, ref tr, ref vel, ref vit, ref st, def, requestedSkill))
                return;
        }

        // Mount attack override
        if (isMounted && (input.LightPressed || input.HeavyPressed) && CanActForAttack(st.Action))
        {
            ExecuteMountAttack(e, ref tr, ref st);
            return;
        }

        // Air Combo when airborne!
        if (tr.Y > 4f && (input.LightPressed || input.HeavyPressed) && st.AirAttackCount < 3 && st.Action != FighterAction.AirAttack)
        {
            st.Action = FighterAction.AirAttack;
            st.ActionDuration = 0.22f / vit.AttackSpeed;
            st.ActionTimer = st.ActionDuration;
            st.AttackHitApplied = false;
            st.AirAttackCount++;
            vel.Vy = MathF.Max(vel.Vy, 125f); // Hang-time juggle boost!
            Audio.PlaySfx(CombatSfxId.SlashWhoosh, 0.7f, 1.3f);
        }
        else if (tr.Y <= 1f && CanActForAttack(st.Action))
        {
            if (input.HeavyPressed)
            {
                st.Action = FighterAction.HeavyAttack;
                st.ActionDuration = 0.34f / vit.AttackSpeed;
                st.ActionTimer = st.ActionDuration;
                st.AttackHitApplied = false;
                st.HasSuperArmor = hc.HeroId == HeroId.JoniStm;
                vel.Vx = tr.Facing * 48f;
                Audio.PlaySfx(CombatSfxId.SlashWhoosh, 0.85f, 0.85f);
            }
            else if (input.LightPressed)
            {
                st.ComboStep = st.ComboWindowTimer > 0f ? (st.ComboStep % 3) + 1 : 1;
                st.ComboWindowTimer = 0.58f;
                st.Action = st.ComboStep switch
                {
                    1 => FighterAction.LightAttack1,
                    2 => FighterAction.LightAttack2,
                    _ => FighterAction.LightAttack3
                };
                st.ActionDuration = (st.ComboStep == 3 ? 0.30f : 0.21f) / vit.AttackSpeed;
                st.ActionTimer = st.ActionDuration;
                st.AttackHitApplied = false;
                vel.Vx = tr.Facing * (st.ComboStep == 3 ? 55f : 24f);
                Audio.PlaySfx(CombatSfxId.SlashWhoosh, 0.7f, 1.0f + st.ComboStep * 0.1f);
            }
        }

        // Resolve active attack / skill hit frames
        if (IsAttackAction(st.Action))
        {
            st.ActionTimer -= dt;
            if (!st.AttackHitApplied && st.ActionTimer <= st.ActionDuration * 0.58f)
            {
                st.AttackHitApplied = true;
                ResolveHeroAttackHitbox(e, ref tr, ref vit, ref st, def, hc.HeroId);
            }

            if (st.ActionTimer <= 0f)
            {
                st.Action = tr.Y > 1f ? FighterAction.Jump : FighterAction.Idle;
                st.HasSuperArmor = false;
            }

            Apply25DPhysics(ref tr, ref vel, dt, clampCamera: true);
            vel.Vx *= MathF.Max(0f, 1f - dt * 8f);
            return;
        }

        // Free Movement & Jump
        float moveSpeed = vit.MoveSpeed;
        bool hoverMount = false;
        if (isMounted)
        {
            ref var mc = ref World.Get<MountComponent>(st.MountedEntity);
            var mdef = MountCatalog.Get(mc.MountId);
            moveSpeed += mdef.SpeedBonus;
            hoverMount = mdef.CanHover;
        }

        vel.Vx = input.MoveX * moveSpeed;
        vel.Vz = input.MoveZ * moveSpeed * 0.68f;
        if (MathF.Abs(input.MoveX) > 0.1f)
            tr.Facing = input.MoveX > 0f ? 1 : -1;

        if (input.JumpPressed && tr.Y <= 1f)
        {
            vel.Vy = vit.JumpForce;
            st.Action = FighterAction.Jump;
            st.AirAttackCount = 0;
            EmitDustPuffs(tr.X, tr.Z, 6, new Color(220, 210, 195, 185));
            Audio.PlaySfx(CombatSfxId.Jump, 0.65f, 1.05f);
        }

        Apply25DPhysics(ref tr, ref vel, dt, clampCamera: true, hoverHeight: hoverMount ? 18f : 0f);

        if (tr.Y <= 1f && !hoverMount)
        {
            st.AirAttackCount = 0;
            st.Action = (MathF.Abs(vel.Vx) > 6f || MathF.Abs(vel.Vz) > 6f) ? FighterAction.Walk : FighterAction.Idle;
        }
        else if (hoverMount)
        {
            st.Action = (MathF.Abs(vel.Vx) > 6f || MathF.Abs(vel.Vz) > 6f) ? FighterAction.Walk : FighterAction.Idle;
        }
    }

    private void UpdateAiAllyHero(Entity e, float dt)
    {
        ref var tr = ref World.Get<Transform25D>(e);
        ref var hc = ref World.Get<HeroComponent>(e);
        ref var vit = ref World.Get<FighterVitals>(e);

        // If networked remote player, follow network state
        if (CoopSession != null && CoopSession.TryGetRemoteState(hc.PlayerSlot, out var netState))
        {
            tr.X += (netState.X - tr.X) * MathF.Min(1f, dt * 12f);
            tr.Z += (netState.Z - tr.Z) * MathF.Min(1f, dt * 12f);
            tr.Facing = netState.Facing;
            return;
        }

        var aiInput = new PlayerInputSnapshot();

        // Find nearest alive enemy
        Entity nearest = Entity.Null;
        float bestDist = float.MaxValue;
        for (int i = 0; i < EnemyEntities.Count; i++)
        {
            var ee = EnemyEntities[i];
            if (!World.IsAlive(ee)) continue;
            ref var evit = ref World.Get<FighterVitals>(ee);
            if (evit.Hp <= 0f) continue;
            ref var etr = ref World.Get<Transform25D>(ee);
            float d = MathF.Abs(etr.X - tr.X) + MathF.Abs(etr.Z - tr.Z) * 1.4f;
            if (d < bestDist)
            {
                bestDist = d;
                nearest = ee;
            }
        }

        if (nearest != Entity.Null)
        {
            ref var etr = ref World.Get<Transform25D>(nearest);
            float dx = etr.X - tr.X;
            float dz = etr.Z - tr.Z;
            if (MathF.Abs(dx) > 40f) aiInput.MoveX = MathF.Sign(dx);
            if (MathF.Abs(dz) > 14f) aiInput.MoveZ = MathF.Sign(dz);

            if (MathF.Abs(dx) <= 48f && MathF.Abs(dz) <= 22f)
            {
                tr.Facing = dx >= 0f ? 1 : -1;
                float roll = _rng.NextFloat();
                if (vit.Mp >= 26f && roll < dt * 1.2f) aiInput.Skill1Pressed = true;
                else if (roll < dt * 4.2f) aiInput.LightPressed = true;
                else if (roll < dt * 5.2f) aiInput.HeavyPressed = true;
            }
        }
        else if (HeroEntities.Count > 0 && World.IsAlive(HeroEntities[0]))
        {
            // Regroup behind Player 1
            ref var p1Tr = ref World.Get<Transform25D>(HeroEntities[0]);
            float targetX = p1Tr.X - hc.PlayerSlot * 36f;
            float targetZ = p1Tr.Z + (hc.PlayerSlot % 2 == 0 ? 16f : -16f);
            float dx = targetX - tr.X;
            float dz = targetZ - tr.Z;
            if (MathF.Abs(dx) > 12f) aiInput.MoveX = Math.Clamp(dx / 30f, -1f, 1f);
            if (MathF.Abs(dz) > 10f) aiInput.MoveZ = Math.Clamp(dz / 24f, -1f, 1f);
        }

        UpdateHeroEntity(e, dt, aiInput);
    }

    private void ResolveHeroAttackHitbox(Entity attacker, ref Transform25D tr, ref FighterVitals vit, ref FighterCombatState st, HeroDef def, HeroId heroId)
    {
        float dmgMult = 1f;
        float rangeX = def.Reach;
        float rangeZ = 26f;
        float knockX = 35f;
        float launchY = 0f;
        Color vfxColor = def.WeaponGlow;
        bool isSkill = false;
        HeroSkillDef? skill = null;

        switch (st.Action)
        {
            case FighterAction.LightAttack1:
                dmgMult = 0.85f; knockX = 22f; break;
            case FighterAction.LightAttack2:
                dmgMult = 1.05f; knockX = 34f; break;
            case FighterAction.LightAttack3:
                dmgMult = 1.45f; knockX = 95f; launchY = 150f; break;
            case FighterAction.HeavyAttack:
                dmgMult = 1.85f; rangeX += 14f; knockX = 85f; launchY = 230f; break;
            case FighterAction.AirAttack:
                dmgMult = heroId == HeroId.Gaban ? 1.5f : 1.2f;
                rangeX += 10f; knockX = 55f; launchY = 175f; break;
            case FighterAction.Skill1:
            case FighterAction.Skill2:
            case FighterAction.Skill3:
            case FighterAction.Skill4:
                int idx = Math.Clamp(st.ActiveSkillSlot - 1, 0, def.Skills.Length - 1);
                skill = def.Skills[idx];
                isSkill = true;
                dmgMult = skill.DamageMultiplier;
                rangeX = skill.RangeX;
                rangeZ = skill.RangeZ;
                knockX = skill.KnockbackX;
                launchY = skill.LaunchY;
                vfxColor = skill.VfxColor;
                break;
        }

        // Emit crisp directional slash ribbon
        SlashArcs.Add(new SlashArcVfx
        {
            X = tr.X + tr.Facing * (rangeX * 0.45f),
            Z = tr.Z,
            Y = tr.Y + 24f,
            Facing = tr.Facing,
            Radius = rangeX * 0.72f,
            StartAngle = tr.Facing > 0 ? -1.1f : 2.0f,
            SweepAngle = isSkill ? 3.2f : 2.2f,
            Life = isSkill ? 0.24f : 0.16f,
            MaxLife = isSkill ? 0.24f : 0.16f,
            Color = vfxColor,
            CoreColor = Color.White,
            IsCircular = isSkill && skill!.IsAoe
        });

        // Skill special utilities (Projectiles, Shields, Squad Heal)
        if (skill != null)
        {
            if (skill.GrantsShield)
            {
                vit.Shield = MathF.Max(vit.Shield, 55f);
                Shockwaves.Add(new ShockwaveVfx { X = tr.X, Z = tr.Z, Radius = 12f, MaxRadius = 85f, Life = 0.35f, MaxLife = 0.35f, Color = vfxColor });
            }
            if (skill.HealsSquad)
            {
                foreach (var ally in HeroEntities)
                {
                    if (!World.IsAlive(ally)) continue;
                    ref var av = ref World.Get<FighterVitals>(ally);
                    if (av.Hp <= 0f) continue;
                    float heal = 34f;
                    av.Hp = MathF.Min(av.MaxHp, av.Hp + heal);
                    ref var atr = ref World.Get<Transform25D>(ally);
                    AddPopup(atr.X, atr.Z - 42f, (int)heal, Color.FromHex("#10B981"), isHeal: true);
                }
            }
            if (skill.IsCounterBuff)
            {
                st.ParryWindowTimer = 1.15f;
            }
            if (skill.IsProjectile)
            {
                int count = skill.HitCount >= 4 ? 3 : 1;
                for (int p = 0; p < count; p++)
                {
                    SpawnProjectile(
                        fromHero: true, owner: attacker,
                        x: tr.X + tr.Facing * 24f, z: tr.Z + (p - count / 2) * 18f, y: tr.Y + 22f,
                        vx: tr.Facing * 270f, vz: 0f,
                        damage: vit.Attack * dmgMult * (count > 1 ? 0.55f : 0.9f),
                        knockX: knockX, launchY: launchY,
                        radius: 22f, life: 1.05f, color: vfxColor,
                        visualKind: heroId switch
                        {
                            HeroId.WiroSableng => 2,
                            HeroId.Gaban => 4,
                            HeroId.Surti => 3,
                            _ => 1
                        });
                }
            }
        }

        // Check enemies inside melee / AOE volume
        bool hitAnything = false;
        float baseDamage = vit.Attack * dmgMult;
        bool hasLightning = HasRelicLightning();
        bool hasFireHeavy = HasRelicFireHeavy() && st.Action is FighterAction.HeavyAttack or FighterAction.AirAttack;

        for (int i = 0; i < EnemyEntities.Count; i++)
        {
            var ee = EnemyEntities[i];
            if (!World.IsAlive(ee)) continue;
            ref var etr = ref World.Get<Transform25D>(ee);
            ref var evit = ref World.Get<FighterVitals>(ee);
            if (evit.Hp <= 0f) continue;

            float dx = etr.X - tr.X;
            float dz = MathF.Abs(etr.Z - tr.Z);
            bool inDir = (skill != null && skill.IsAoe) || (dx * tr.Facing >= -18f && MathF.Abs(dx) <= rangeX + 20f);
            if (inDir && MathF.Abs(dx) <= rangeX + 26f && dz <= rangeZ + 12f)
            {
                float finalDmg = baseDamage;
                ref var ec = ref World.Get<EnemyComponent>(ee);
                // Habib Sorban's Pengusiran Setan bonus vs Supernatural!
                if (heroId == HeroId.HabibSorban && st.Action == FighterAction.Skill3 && ec.Category == EnemyCategory.MakhlukGaib)
                    finalDmg *= 1.5f;

                if (hasLightning) finalDmg *= 1.15f;
                if (hasFireHeavy)
                {
                    finalDmg *= 1.25f;
                    OnFireBurst?.Invoke(new Vector2(etr.X, etr.Z - etr.Y - 20f), Color.FromHex("#F97316"), 14);
                }

                bool crit = _rng.NextFloat() < vit.CritChance + (heroId == HeroId.WiroSableng && ComboCount >= 10 ? 0.25f : 0f);
                if (crit) finalDmg *= 1.55f;

                ApplyDamageToEnemy(ee, attacker, finalDmg, tr.Facing * knockX, launchY, vfxColor, crit);
                hitAnything = true;
            }
        }

        // Check Destructible Street Props (Gerobak Bakso, Warung Pecel, Peti Pusaka, Tong Minyak!)
        for (int i = 0; i < PropEntities.Count; i++)
        {
            var pe = PropEntities[i];
            if (!World.IsAlive(pe)) continue;
            ref var ptr = ref World.Get<Transform25D>(pe);
            if (MathF.Abs(ptr.X - tr.X) <= rangeX + 18f && MathF.Abs(ptr.Z - tr.Z) <= rangeZ + 14f)
            {
                DamageProp(pe, baseDamage);
                hitAnything = true;
            }
        }

        if (hitAnything)
        {
            HitstopTimer = st.Action is FighterAction.HeavyAttack or FighterAction.LightAttack3 || isSkill ? 0.048f : 0.024f;
            AddShake(isSkill ? 5.5f : st.Action == FighterAction.HeavyAttack ? 4.2f : 2.1f, 0.14f);
            Audio.PlaySfx(isSkill || st.Action == FighterAction.HeavyAttack ? CombatSfxId.HeavyHit : CombatSfxId.LightHit, 0.85f, _rng.NextFloat(0.92f, 1.12f));
        }
    }

    private void ApplyDamageToEnemy(Entity enemy, Entity attacker, float damage, float knockbackX, float launchY, Color vfxColor, bool isCrit, bool isCounter = false)
    {
        if (!World.IsAlive(enemy)) return;
        ref var etr = ref World.Get<Transform25D>(enemy);
        ref var evel = ref World.Get<Velocity25D>(enemy);
        ref var evit = ref World.Get<FighterVitals>(enemy);
        ref var est = ref World.Get<FighterCombatState>(enemy);
        ref var ec = ref World.Get<EnemyComponent>(enemy);

        if (evit.Hp <= 0f) return;

        float actual = MathF.Max(4f, damage - evit.Defense * 0.35f);
        evit.Hp = MathF.Max(0f, evit.Hp - actual);
        est.HitFlashTimer = 0.14f;

        // Combo & Style Rank update
        ComboCount++;
        if (ComboCount > MaxCombo) MaxCombo = ComboCount;
        ComboDecayTimer = 3.2f;
        StyleMeter = MathF.Min(100f, StyleMeter + (isCounter ? 18f : isCrit ? 11f : 7.5f));
        Score += (int)(actual * (1f + (int)StyleRank * 0.25f));

        // Attacker ultimate charge & lifesteal
        if (attacker != Entity.Null && World.IsAlive(attacker) && World.Has<FighterVitals>(attacker))
        {
            ref var av = ref World.Get<FighterVitals>(attacker);
            float ultMult = 1f + GetRelicUltChargePct();
            if (World.Has<HeroComponent>(attacker))
                ultMult *= Progression.GetHeroUltChargeMult(World.Get<HeroComponent>(attacker).HeroId);

            av.UltimateGauge = MathF.Min(100f, av.UltimateGauge + (isCounter ? 16f : 5.5f) * ultMult);
            if (av.Lifesteal > 0f)
                av.Hp = MathF.Min(av.MaxHp, av.Hp + actual * av.Lifesteal);
        }

        // Knockback & Launch (bosses resist full knockback unless counter-flashed)
        float kbMult = ec.IsBoss ? 0.32f : 1f;
        if (!ec.IsBoss || isCounter)
        {
            evel.Vx = knockbackX * kbMult;
            if (launchY > 20f)
            {
                evel.Vy = MathF.Max(evel.Vy, launchY * (ec.IsBoss ? 0.35f : 1f));
                est.Action = FighterAction.Launched;
                est.ActionTimer = 0.48f;
            }
            else if (est.Action != FighterAction.Launched)
            {
                est.Action = FighterAction.Hurt;
                est.ActionTimer = 0.24f;
            }
        }

        AddPopup(etr.X + _rng.NextFloat(-10f, 10f), etr.Z - etr.Y - 36f, (int)actual,
            isCounter ? Color.FromHex("#10B981") : isCrit ? Color.FromHex("#F2B705") : Color.White,
            isCrit: isCrit, isCounter: isCounter, customTag: isCounter ? "COUNTER!" : null);

        // High-impact starburst flare + lightning/ember bolts!
        ImpactFlares.Add(new ImpactFlareVfx
        {
            X = etr.X,
            Y = etr.Z - etr.Y - 26f,
            Radius = isCrit || isCounter ? 34f : 22f,
            Angle = _rng.NextFloat(0f, 3.14f),
            Life = 0.16f,
            MaxLife = 0.16f,
            Color = vfxColor,
            CoreColor = Color.White
        });
        if (isCrit || isCounter || HasRelicLightning())
        {
            EnergyBolts.Add(new EnergyBoltVfx
            {
                X1 = etr.X + _rng.NextFloat(-18f, 18f), Y1 = etr.Z - etr.Y - 120f,
                X2 = etr.X, Y2 = etr.Z - etr.Y - 20f,
                Life = 0.18f, MaxLife = 0.18f, Color = isCounter ? Color.FromHex("#10B981") : Color.FromHex("#38BDF8")
            });
        }

        OnSparkBurst?.Invoke(new Vector2(etr.X, etr.Z - etr.Y - 22f), vfxColor, isCrit ? 22 : 12);

        // Maharaja Kala Naga 3-Phase Boss Transformation Check!
        if (ec.EnemyId == EnemyId.MaharajaKalaNaga && evit.Hp > 0f)
        {
            float ratio = evit.Hp / evit.MaxHp;
            if (ratio <= 0.66f && !ec.HasTransformedPhase2)
            {
                ec.HasTransformedPhase2 = true;
                ec.BossPhase = 2;
                etr.Scale = 2.05f;
                evit.Attack *= 1.25f;
                TriggerBossTransformCutscene(
                    "MAHARAJA KALA NAGA · FASE 2: NAGA RAKSASA!",
                    "MAHARAJA KALA NAGA · PHASE 2: COLOSSAL DRAGON!",
                    "Raja Iblis menanggalkan wujud manusianya dan membesar menjadi Naga Purba Raksasa!",
                    "The Demon King sheds his humanoid shell and transforms into the Colossal Ancient Dragon!");
            }
            else if (ratio <= 0.33f && !ec.HasTransformedPhase3)
            {
                ec.HasTransformedPhase3 = true;
                ec.BossPhase = 3;
                etr.Scale = 2.25f;
                evit.Attack *= 1.3f;
                evit.MoveSpeed *= 1.2f;
                TriggerBossTransformCutscene(
                    "MAHARAJA KALA NAGA · FASE 3: NAGA + GUNUNG MELETUS!!",
                    "MAHARAJA KALA NAGA · PHASE 3: DRAGON + VOLCANO ERUPTION!!",
                    "Kawah Istana Kegelapan meletus! Hujan meteor lava berjatuhan — habisi sang Naga sekarang!",
                    "The Dark Citadel caldera erupts! Molten meteors rain from above — end the Dragon's reign now!");
                Audio.PlayMusic(NusantaraMusicTrack.KalaNagaInferno, 0.35f);
            }
        }

        // Handle Enemy Defeat
        if (evit.Hp <= 0f)
        {
            est.Action = FighterAction.Dead;
            est.ActionTimer = 0.45f;
            var edef = EnemyCatalog.Get(ec.EnemyId);
            Score += edef.XpReward * 15;
            GoldEarned += edef.GoldReward;

            if (HeroEntities.Count > 0 && World.IsAlive(HeroEntities[0]))
            {
                var p1HeroId = World.Get<HeroComponent>(HeroEntities[0]).HeroId;
                if (Progression.AwardXpAndGold(p1HeroId, edef.XpReward, edef.GoldReward, out bool leveledUp) && leveledUp)
                {
                    ref var p1Tr = ref World.Get<Transform25D>(HeroEntities[0]);
                    ref var p1Vit = ref World.Get<FighterVitals>(HeroEntities[0]);
                    p1Vit.MaxHp = Progression.GetHeroMaxHp(p1HeroId) + GetRelicHpBonus();
                    p1Vit.Hp = p1Vit.MaxHp;
                    p1Vit.Attack = Progression.GetHeroAttack(p1HeroId) * (1f + GetRelicAttackPct());
                    AddPopup(p1Tr.X, p1Tr.Z - 58f, 0, Color.FromHex("#F2B705"), customTag: "LEVEL UP!");
                    ShowBanner(Localization.T("LEVEL UP! Kekuatan Pendekar Meningkat!", "LEVEL UP! Hero Power Ascended!"), 2.4f);
                }
            }

            // Drop gold or Indonesian street food pickup
            if (_rng.NextFloat() < 0.42f || ec.IsBoss)
            {
                PickupKind drop = _rng.NextFloat() < 0.45f
                    ? (PickupKind)_rng.Next(0, 4) // Nasi Goreng, Sate Ayam, Es Cendol, Jamu Kunyit
                    : PickupKind.GoldCoin;
                SpawnPickup(drop, etr.X, etr.Z);
            }

            Shockwaves.Add(new ShockwaveVfx { X = etr.X, Z = etr.Z, Radius = 8f, MaxRadius = ec.IsBoss ? 140f : 44f, Life = 0.32f, MaxLife = 0.32f, Color = edef.GlowColor });
            OnFireBurst?.Invoke(new Vector2(etr.X, etr.Z - 20f), edef.GlowColor, ec.IsBoss ? 48 : 16);
            Audio.PlaySfx(CombatSfxId.EnemyDefeat, ec.IsBoss ? 1.0f : 0.72f);
        }
    }

    private void TriggerBossTransformCutscene(string titleId, string titleEn, string msgId, string msgEn)
    {
        WayangCutInTimer = 0f;
        HitstopTimer = 0f;
        OverlayEvent = GameOverlayEventKind.BossPhaseTransform;
        OverlaySpeaker = "Maharaja Kala Naga";
        OverlayTitle = Localization.T(titleId, titleEn);
        OverlayMessage = Localization.T(msgId, msgEn);
        OverlayArtAsset = "story_kalanaga.png";
        ScreenFlashAlpha = 0.9f;
        ScreenFlashColor = Color.FromHex("#E63946");
        AddShake(11f, 0.5f);
        Audio.PlaySfx(CombatSfxId.BossTransform, 1.0f);
    }

    private bool TryStartHeroSkill(Entity e, ref Transform25D tr, ref Velocity25D vel, ref FighterVitals vit, ref FighterCombatState st, HeroDef def, int slot)
    {
        var skill = def.Skills[slot - 1];
        float cd = slot switch { 1 => st.SkillCd1, 2 => st.SkillCd2, 3 => st.SkillCd3, _ => st.SkillCd4 };
        float mpCost = def.Id == HeroId.Surti ? skill.MpCost * 0.85f : skill.MpCost;
        if (cd > 0f || vit.Mp < mpCost) return false;

        vit.Mp -= mpCost;
        switch (slot)
        {
            case 1: st.SkillCd1 = skill.Cooldown; break;
            case 2: st.SkillCd2 = skill.Cooldown; break;
            case 3: st.SkillCd3 = skill.Cooldown; break;
            default: st.SkillCd4 = skill.Cooldown; break;
        }

        st.ActiveSkillSlot = slot;
        st.Action = slot switch { 1 => FighterAction.Skill1, 2 => FighterAction.Skill2, 3 => FighterAction.Skill3, _ => FighterAction.Skill4 };
        st.ActionDuration = 0.36f;
        st.ActionTimer = st.ActionDuration;
        st.AttackHitApplied = false;
        st.InvincibleTimer = 0.28f;
        vel.Vx = tr.Facing * 68f;
        ShowBanner($"{def.Name}: {skill.Name.ToUpperInvariant()}!", 1.3f);
        Audio.PlaySfx(CombatSfxId.SkillCast, 0.88f, 0.95f + slot * 0.08f);
        return true;
    }

    private void TriggerDashOrParry(ref Transform25D tr, ref Velocity25D vel, ref FighterCombatState st, HeroDef def, HeroId heroId, float moveX)
    {
        st.DashCooldown = heroId == HeroId.Gaban ? 0.42f : 0.65f;
        st.ParryWindowTimer = heroId == HeroId.HabibSorban ? 0.56f : 0.28f;
        st.InvincibleTimer = 0.26f;
        st.Action = FighterAction.Dash;
        st.ActionDuration = 0.18f;
        st.ActionTimer = 0.18f;
        int dir = MathF.Abs(moveX) > 0.1f ? (moveX > 0f ? 1 : -1) : tr.Facing;
        tr.Facing = dir;
        vel.Vx = dir * (heroId == HeroId.Gaban ? 390f : 295f);
        Audio.PlaySfx(CombatSfxId.SlashWhoosh, 0.6f, 1.45f);
    }

    private void TriggerTeamCombo(Entity leader, ref Transform25D tr, ref FighterVitals vit, ref FighterCombatState st, HeroDef def)
    {
        vit.Mp -= 30f;
        st.Action = FighterAction.TeamCombo;
        st.ActionDuration = 0.45f;
        st.ActionTimer = 0.45f;
        st.InvincibleTimer = 0.6f;
        ScreenFlashAlpha = 0.55f;
        ScreenFlashColor = Color.FromHex("#F2B705");
        AddShake(7.5f, 0.28f);
        ShowBanner(Localization.T("TEAM COMBO: SERBUAN PENDEKAR NUSANTARA!", "TEAM COMBO: NUSANTARA VANGUARD ASSAULT!"), 1.9f);
        Audio.PlaySfx(CombatSfxId.SkillCast, 0.95f, 1.1f);

        // Allies dash toward leader and unleash synchronized cross-slash shockwaves
        foreach (var ally in HeroEntities)
        {
            if (!World.IsAlive(ally)) continue;
            ref var atr = ref World.Get<Transform25D>(ally);
            ref var ahc = ref World.Get<HeroComponent>(ally);
            var adef = HeroCatalog.Get(ahc.HeroId);
            Shockwaves.Add(new ShockwaveVfx { X = atr.X, Z = atr.Z, Radius = 12f, MaxRadius = 125f, Life = 0.4f, MaxLife = 0.4f, Color = adef.WeaponGlow });
        }

        for (int i = 0; i < EnemyEntities.Count; i++)
        {
            var ee = EnemyEntities[i];
            if (!World.IsAlive(ee)) continue;
            ref var etr = ref World.Get<Transform25D>(ee);
            if (MathF.Abs(etr.X - tr.X) <= 240f)
                ApplyDamageToEnemy(ee, leader, vit.Attack * 2.9f, tr.Facing * 135f, 220f, Color.FromHex("#F2B705"), true);
        }
    }

    private void TriggerHeroUltimate(Entity hero, ref Transform25D tr, ref FighterVitals vit, ref FighterCombatState st, HeroDef def)
    {
        vit.UltimateGauge = 0f;
        st.Action = FighterAction.Ultimate;
        st.ActionDuration = 0.65f;
        st.ActionTimer = 0.65f;
        st.InvincibleTimer = 1.4f;

        // Signature Wayang Shadow-Theater Cut-In!
        WayangCutInTimer = 0.92f;
        WayangCutInHero = def.Id;
        WayangCutInTitle = $"{def.Name.ToUpperInvariant()} · {def.UltimateName}";
        ScreenFlashAlpha = 0.85f;
        ScreenFlashColor = Color.FromHex("#F2B705");
        AddShake(12f, 0.55f);
        Audio.PlaySfx(CombatSfxId.UltimateRoar, 1.0f);
        ShowBanner($"{def.UltimateName}! — \"{Localization.T(def.BattleCryId, def.BattleCryEn)}\"", 2.8f);

        Shockwaves.Add(new ShockwaveVfx { X = tr.X, Z = tr.Z, Radius = 18f, MaxRadius = 310f, Life = 0.55f, MaxLife = 0.55f, Color = Color.FromHex("#F2B705") });

        // Screen-wide devastating strike on all enemies in camera view
        for (int i = 0; i < EnemyEntities.Count; i++)
        {
            var ee = EnemyEntities[i];
            if (!World.IsAlive(ee)) continue;
            ref var etr = ref World.Get<Transform25D>(ee);
            if (MathF.Abs(etr.X - CameraX - 320f) <= 380f)
            {
                ApplyDamageToEnemy(ee, hero, vit.Attack * 5.4f, tr.Facing * 180f, 260f, Color.FromHex("#F2B705"), isCrit: true);
            }
        }

        // Surti & Habib ultimates also revitalize the squad
        if (def.Id is HeroId.Surti or HeroId.HabibSorban)
        {
            foreach (var ally in HeroEntities)
            {
                if (!World.IsAlive(ally)) continue;
                ref var av = ref World.Get<FighterVitals>(ally);
                if (av.Hp > 0f)
                {
                    av.Hp = MathF.Min(av.MaxHp, av.Hp + 45f);
                    av.Shield = MathF.Max(av.Shield, 60f);
                }
            }
        }
    }

    private bool TryMountNearby(Entity hero, ref Transform25D tr, ref FighterCombatState st)
    {
        for (int i = 0; i < MountEntities.Count; i++)
        {
            var me = MountEntities[i];
            if (!World.IsAlive(me)) continue;
            ref var mc = ref World.Get<MountComponent>(me);
            if (mc.Rider != Entity.Null) continue;
            ref var mtr = ref World.Get<Transform25D>(me);
            if (MathF.Abs(mtr.X - tr.X) <= 44f && MathF.Abs(mtr.Z - tr.Z) <= 32f)
            {
                mc.Rider = hero;
                st.MountedEntity = me;
                tr.X = mtr.X;
                tr.Z = mtr.Z;
                var mdef = MountCatalog.Get(mc.MountId);
                ShowBanner(Localization.T($"MENUNGGANGI {mdef.Name.ToUpperInvariant()}!", $"MOUNTED {mdef.Name.ToUpperInvariant()}!"), 1.6f);
                Audio.PlaySfx(CombatSfxId.MountCall, 0.85f, 1.15f);
                return true;
            }
        }
        return false;
    }

    private void DismountHero(Entity hero, ref Transform25D tr, ref FighterCombatState st)
    {
        if (st.MountedEntity != Entity.Null && World.IsAlive(st.MountedEntity))
        {
            ref var mc = ref World.Get<MountComponent>(st.MountedEntity);
            mc.Rider = Entity.Null;
        }
        st.MountedEntity = Entity.Null;
        tr.Y = 0f;
        Audio.PlaySfx(CombatSfxId.Jump, 0.65f, 0.9f);
    }

    private void ExecuteMountAttack(Entity hero, ref Transform25D tr, ref FighterCombatState st)
    {
        if (st.MountedEntity == Entity.Null || !World.IsAlive(st.MountedEntity)) return;
        ref var mc = ref World.Get<MountComponent>(st.MountedEntity);
        if (mc.AttackCooldown > 0f) return;

        var mdef = MountCatalog.Get(mc.MountId);
        mc.AttackCooldown = 0.45f;
        st.Action = FighterAction.MountAttack;
        st.ActionDuration = 0.28f;
        st.ActionTimer = 0.28f;
        st.AttackHitApplied = true;
        Audio.PlaySfx(CombatSfxId.HeavyHit, 0.85f, 0.85f);

        if (mdef.FiresProjectile)
        {
            SpawnProjectile(
                fromHero: true, owner: hero,
                x: tr.X + tr.Facing * 30f, z: tr.Z, y: tr.Y + 24f,
                vx: tr.Facing * 290f, vz: 0f,
                damage: mdef.AttackDamage, knockX: mdef.Knockback, launchY: 165f,
                radius: 22f, life: 1.0f, color: mdef.ProjectileColor,
                visualKind: mc.MountId == MountId.GarudaMuda ? 7 : 5);
        }

        // Melee trample / horn / claw hit
        for (int i = 0; i < EnemyEntities.Count; i++)
        {
            var ee = EnemyEntities[i];
            if (!World.IsAlive(ee)) continue;
            ref var etr = ref World.Get<Transform25D>(ee);
            if (MathF.Abs(etr.X - (tr.X + tr.Facing * 34f)) <= mdef.AttackRange * 0.7f && MathF.Abs(etr.Z - tr.Z) <= 32f)
            {
                ApplyDamageToEnemy(ee, hero, mdef.AttackDamage, tr.Facing * mdef.Knockback, 175f, mdef.AuraColor, false);
            }
        }
        Shockwaves.Add(new ShockwaveVfx { X = tr.X + tr.Facing * 28f, Z = tr.Z, Radius = 10f, MaxRadius = 62f, Life = 0.28f, MaxLife = 0.28f, Color = mdef.AuraColor });
    }

    private bool TryGrabNearbyEnemy(Entity hero, ref Transform25D tr, ref FighterCombatState st)
    {
        for (int i = 0; i < EnemyEntities.Count; i++)
        {
            var ee = EnemyEntities[i];
            if (!World.IsAlive(ee)) continue;
            ref var ec = ref World.Get<EnemyComponent>(ee);
            if (ec.IsBoss) continue;
            ref var evit = ref World.Get<FighterVitals>(ee);
            if (evit.Hp <= 0f) continue;
            ref var etr = ref World.Get<Transform25D>(ee);
            if (MathF.Abs(etr.X - tr.X) <= 38f && MathF.Abs(etr.Z - tr.Z) <= 22f)
            {
                ref var est = ref World.Get<FighterCombatState>(ee);
                est.IsBeingGrabbed = true;
                est.Action = FighterAction.Hurt;
                est.ActionTimer = 2.0f;
                st.GrabbedEntity = ee;
                st.Action = FighterAction.GrabHold;
                st.ActionTimer = 1.6f;
                AddPopup(tr.X, tr.Z - 46f, 0, Color.FromHex("#38BDF8"), customTag: "GRAB!");
                Audio.PlaySfx(CombatSfxId.GrabThrow, 0.75f, 1.25f);
                return true;
            }
        }
        return false;
    }

    private void ExecuteGrabThrow(Entity hero, ref Transform25D tr, ref FighterCombatState st, ref FighterVitals vit)
    {
        var target = st.GrabbedEntity;
        st.GrabbedEntity = Entity.Null;
        st.Action = FighterAction.GrabThrow;
        st.ActionDuration = 0.26f;
        st.ActionTimer = 0.26f;
        st.AttackHitApplied = true;
        if (target == Entity.Null || !World.IsAlive(target)) return;

        ref var est = ref World.Get<FighterCombatState>(target);
        est.IsBeingGrabbed = false;
        ApplyDamageToEnemy(target, hero, vit.Attack * 1.9f, tr.Facing * 250f, 185f, Color.FromHex("#38BDF8"), true);

        // Bowling-pin splash damage on enemies along the throw trajectory!
        ref var ttr = ref World.Get<Transform25D>(target);
        for (int i = 0; i < EnemyEntities.Count; i++)
        {
            var other = EnemyEntities[i];
            if (other == target || !World.IsAlive(other)) continue;
            ref var otr = ref World.Get<Transform25D>(other);
            float dx = (otr.X - ttr.X) * tr.Facing;
            if (dx >= 0f && dx <= 135f && MathF.Abs(otr.Z - ttr.Z) <= 26f)
                ApplyDamageToEnemy(other, hero, vit.Attack * 1.2f, tr.Facing * 150f, 160f, Color.FromHex("#38BDF8"), false);
        }

        Audio.PlaySfx(CombatSfxId.GrabThrow, 0.95f, 0.85f);
        AddShake(5f, 0.18f);
    }

    private void UpdateEnemyEntity(Entity e, float dt)
    {
        ref var tr = ref World.Get<Transform25D>(e);
        ref var vel = ref World.Get<Velocity25D>(e);
        ref var vit = ref World.Get<FighterVitals>(e);
        ref var st = ref World.Get<FighterCombatState>(e);
        ref var ec = ref World.Get<EnemyComponent>(e);
        var def = EnemyCatalog.Get(ec.EnemyId);

        st.AnimTime += dt;
        vit.DisplayHp += (vit.Hp - vit.DisplayHp) * MathF.Min(1f, dt * 6f);
        if (st.HitFlashTimer > 0f) st.HitFlashTimer -= dt;

        if (vit.Hp <= 0f)
        {
            st.ActionTimer -= dt;
            Apply25DPhysics(ref tr, ref vel, dt, clampCamera: false);
            if (st.ActionTimer <= 0f) _destroyQueue.Add(e);
            return;
        }

        if (st.IsBeingGrabbed) return;

        if (st.Action is FighterAction.Hurt or FighterAction.Launched or FighterAction.Knockdown)
        {
            Apply25DPhysics(ref tr, ref vel, dt, clampCamera: false);
            vel.Vx *= MathF.Max(0f, 1f - dt * 5f);
            st.ActionTimer -= dt;
            if (st.ActionTimer <= 0f && tr.Y <= (def.IsFloating ? 28f : 1f))
                st.Action = FighterAction.Idle;
            return;
        }

        // Find nearest alive hero target
        Entity target = FindNearestAliveHero(tr.X, tr.Z);
        if (target == Entity.Null) return;

        ref var htr = ref World.Get<Transform25D>(target);
        float dx = htr.X - tr.X;
        float dz = htr.Z - tr.Z;
        tr.Facing = dx >= 0f ? 1 : -1;

        ec.AttackCooldown -= dt;
        ec.SpecialTimer += dt;

        // Maharaja Kala Naga Phase 3 volcanic meteors!
        if (ec.EnemyId == EnemyId.MaharajaKalaNaga && ec.BossPhase == 3)
        {
            _meteorSpawnTimer -= dt;
            if (_meteorSpawnTimer <= 0f)
            {
                _meteorSpawnTimer = 1.65f;
                SpawnVolcanicMeteor(htr.X + _rng.NextFloat(-75f, 75f), Math.Clamp(htr.Z + _rng.NextFloat(-35f, 35f), GroundMinZ, GroundMaxZ));
            }
        }

        // Active attack state
        if (st.Action == FighterAction.LightAttack1)
        {
            st.ActionTimer -= dt;
            // Geng Motor performs a roaring high-speed wheelie ram charge instead of stopping on foot!
            if (ec.EnemyId == EnemyId.GengMotor)
            {
                vel.Vx = tr.Facing * vit.MoveSpeed * 1.55f;
                vel.Vz *= MathF.Max(0f, 1f - dt * 6f);
                if (((int)(ElapsedTime * 35f)) % 2 == 0)
                {
                    DustPuffs.Add(new DustPuffVfx
                    {
                        X = tr.X - tr.Facing * 34f,
                        Z = tr.Z + 2f,
                        Y = 8f,
                        Vx = -tr.Facing * 65f,
                        Vy = 18f,
                        Size = 6.5f,
                        Life = 0.24f,
                        MaxLife = 0.24f,
                        Color = new Color(255, 140, 35, 195)
                    });
                }
            }
            if (!st.AttackHitApplied && st.ActionTimer <= st.ActionDuration * 0.45f)
            {
                st.AttackHitApplied = true;
                ResolveEnemyAttack(e, target, ref tr, ref vit, ref ec, def);
            }
            if (st.ActionTimer <= 0f) st.Action = FighterAction.Idle;
            Apply25DPhysics(ref tr, ref vel, dt, clampCamera: false, hoverHeight: def.IsFloating ? 24f : 0f);
            return;
        }

        // Authentic Motorcycle Physics & Drive-By AI for Geng Motor (never walks like a pedestrian!)
        if (ec.EnemyId == EnemyId.GengMotor)
        {
            float targetVx = MathF.Sign(dx == 0f ? -1f : dx) * vit.MoveSpeed * 1.25f;
            float targetVz = Math.Clamp(dz * 2.2f, -vit.MoveSpeed * 0.52f, vit.MoveSpeed * 0.52f);
            // Smooth motorcycle throttle/steering inertia rather than instant foot stop-and-go
            vel.Vx += (targetVx - vel.Vx) * MathF.Min(1f, dt * 4.5f);
            vel.Vz += (targetVz - vel.Vz) * MathF.Min(1f, dt * 4.0f);
            tr.Facing = vel.Vx >= 0f ? 1 : -1;
            st.Action = FighterAction.Walk; // Drives motorcycle ride animation track

            // Subtle exhaust smoke & road spray trailing behind rear tire
            if (((int)(st.AnimTime * 22f)) % 3 == 0 && MathF.Abs(vel.Vx) > 25f)
            {
                DustPuffs.Add(new DustPuffVfx
                {
                    X = tr.X - tr.Facing * 32f,
                    Z = tr.Z + 2f,
                    Y = 6f,
                    Vx = -tr.Facing * 38f,
                    Vy = 12f,
                    Size = 4.8f,
                    Life = 0.22f,
                    MaxLife = 0.22f,
                    Color = new Color(185, 175, 165, 120)
                });
            }

            if (ec.AttackCooldown <= 0f && MathF.Abs(dx) <= def.AttackRange + 46f && MathF.Abs(dz) <= 32f)
            {
                st.Action = FighterAction.LightAttack1;
                st.ActionDuration = 0.48f;
                st.ActionTimer = st.ActionDuration;
                st.AttackHitApplied = false;
                ec.AttackCooldown = def.AttackCooldown * 1.1f;
                tr.Facing = dx >= 0f ? 1 : -1;
            }

            Apply25DPhysics(ref tr, ref vel, dt, clampCamera: false, hoverHeight: 0f);
            return;
        }

        // AI Pattern movement
        float desiredX = htr.X - MathF.Sign(dx == 0f ? 1f : dx) * MathF.Min(def.AttackRange * 0.8f, 42f);
        float desiredZ = htr.Z;

        if (ec.AiPattern == EnemyAiPattern.HopperRush && tr.Y <= 1f && ec.SpecialTimer > 0.7f)
        {
            vel.Vy = 215f; // Iconic Pocong fast hop!
            ec.SpecialTimer = 0f;
        }
        else if (ec.AiPattern == EnemyAiPattern.StealthTeleporter && ec.SpecialTimer > 3.6f)
        {
            // Orang Bunian / Wewe Gombel blink ambush behind hero!
            tr.X = Math.Clamp(htr.X - htr.Facing * 46f, CameraLockMinX + 20f, CameraLockMaxX - 20f);
            tr.Z = htr.Z;
            ec.SpecialTimer = 0f;
            OnSparkBurst?.Invoke(new Vector2(tr.X, tr.Z - 24f), def.GlowColor, 14);
        }

        float moveDx = desiredX - tr.X;
        float moveDz = desiredZ - tr.Z;
        float dist = MathF.Sqrt(moveDx * moveDx + moveDz * moveDz);

        if (dist > 14f)
        {
            vel.Vx = (moveDx / dist) * vit.MoveSpeed;
            vel.Vz = (moveDz / dist) * vit.MoveSpeed * 0.65f;
            st.Action = FighterAction.Walk;
        }
        else
        {
            vel.Vx = 0f;
            vel.Vz = 0f;
            st.Action = FighterAction.Idle;
        }

        // Trigger Attack if in range
        if (ec.AttackCooldown <= 0f && MathF.Abs(dx) <= def.AttackRange + 14f && MathF.Abs(dz) <= 28f)
        {
            st.Action = FighterAction.LightAttack1;
            st.ActionDuration = 0.42f;
            st.ActionTimer = st.ActionDuration;
            st.AttackHitApplied = false;
            ec.AttackCooldown = def.AttackCooldown * (ec.BossPhase >= 2 ? 0.72f : 1f);
            vel.Vx = 0f;
            vel.Vz = 0f;
        }

        Apply25DPhysics(ref tr, ref vel, dt, clampCamera: false, hoverHeight: def.IsFloating ? 24f : 0f);
    }

    private void ResolveEnemyAttack(Entity enemy, Entity targetHero, ref Transform25D tr, ref FighterVitals vit, ref EnemyComponent ec, EnemyDef def)
    {
        bool ranged = ec.AiPattern is EnemyAiPattern.RangedShooter or EnemyAiPattern.FloaterScreech or EnemyAiPattern.DiveBomber or EnemyAiPattern.SummonerBuffer
            || (ec.EnemyId == EnemyId.MaharajaKalaNaga && ec.BossPhase >= 2);

        if (ranged)
        {
            int count = ec.EnemyId == EnemyId.MaharajaKalaNaga ? ec.BossPhase : 1;
            for (int i = 0; i < count; i++)
            {
                SpawnProjectile(
                    fromHero: false, owner: enemy,
                    x: tr.X + tr.Facing * 24f, z: tr.Z + (i - count / 2) * 22f, y: tr.Y + 24f,
                    vx: tr.Facing * 185f, vz: 0f,
                    damage: vit.Attack, knockX: 65f, launchY: 0f,
                    radius: ec.IsBoss ? 22f : 14f, life: 1.5f, color: def.GlowColor, visualKind: 0);
            }

            // Koruptor buffs nearby enemies!
            if (ec.EnemyId == EnemyId.Koruptor)
            {
                Shockwaves.Add(new ShockwaveVfx { X = tr.X, Z = tr.Z, Radius = 10f, MaxRadius = 90f, Life = 0.35f, MaxLife = 0.35f, Color = Color.FromHex("#F2B705") });
            }
            return;
        }

        // Melee check against hero
        if (!World.IsAlive(targetHero)) return;
        ref var htr = ref World.Get<Transform25D>(targetHero);
        if (MathF.Abs(htr.X - tr.X) <= def.AttackRange + 18f && MathF.Abs(htr.Z - tr.Z) <= 28f)
        {
            DamageHero(targetHero, enemy, vit.Attack, tr.Facing * 68f);
        }
    }

    private void DamageHero(Entity hero, Entity attacker, float rawDamage, float knockbackX)
    {
        if (!World.IsAlive(hero)) return;
        ref var htr = ref World.Get<Transform25D>(hero);
        ref var hvel = ref World.Get<Velocity25D>(hero);
        ref var hvit = ref World.Get<FighterVitals>(hero);
        ref var hst = ref World.Get<FighterCombatState>(hero);
        ref var hhc = ref World.Get<HeroComponent>(hero);

        if (hvit.Hp <= 0f) return;

        // PARRY / COUNTER CHECK (Habib Sorban signature mechanic + all heroes!)
        if (hst.ParryWindowTimer > 0f)
        {
            hst.ParryWindowTimer = 0f;
            hst.InvincibleTimer = 0.55f;
            hst.Action = FighterAction.CounterFlash;
            hst.ActionDuration = 0.22f;
            hst.ActionTimer = 0.22f;
            ScreenFlashAlpha = 0.45f;
            ScreenFlashColor = Color.FromHex("#10B981");
            HitstopTimer = 0.06f;
            Shockwaves.Add(new ShockwaveVfx { X = htr.X, Z = htr.Z, Radius = 12f, MaxRadius = 95f, Life = 0.35f, MaxLife = 0.35f, Color = Color.FromHex("#10B981") });
            Audio.PlaySfx(CombatSfxId.ParryCounter, 0.95f, 1.1f);
            AddPopup(htr.X, htr.Z - 48f, 0, Color.FromHex("#10B981"), isCounter: true, customTag: "PARRY COUNTER!");

            if (attacker != Entity.Null && World.IsAlive(attacker) && World.Has<EnemyComponent>(attacker))
            {
                float reflectMult = hhc.HeroId == HeroId.HabibSorban ? 2.4f : 1.5f;
                ApplyDamageToEnemy(attacker, hero, hvit.Attack * reflectMult, htr.Facing * 150f, 195f, Color.FromHex("#10B981"), true, isCounter: true);
            }
            return;
        }

        if (hst.InvincibleTimer > 0f) return;

        // If riding a Mount, mount absorbs the hit first!
        if (hst.MountedEntity != Entity.Null && World.IsAlive(hst.MountedEntity))
        {
            ref var mc = ref World.Get<MountComponent>(hst.MountedEntity);
            mc.Hp -= rawDamage * 0.7f;
            AddPopup(htr.X, htr.Z - 40f, (int)(rawDamage * 0.7f), Color.FromHex("#F97316"));
            if (mc.Hp <= 0f)
            {
                var broken = hst.MountedEntity;
                DismountHero(hero, ref htr, ref hst);
                _destroyQueue.Add(broken);
                ShowBanner(Localization.T("Tunggangan tumbang!", "Mount exhausted!"), 1.4f);
            }
            hst.InvincibleTimer = 0.35f;
            return;
        }

        // Joni STM passive damage reduction during attacks
        float mitigation = (hhc.HeroId == HeroId.JoniStm && IsAttackAction(hst.Action)) ? 0.78f : 1f;
        float dmg = MathF.Max(3f, (rawDamage - hvit.Defense * 0.4f) * mitigation);

        if (hvit.Shield > 0f)
        {
            float absorbed = MathF.Min(hvit.Shield, dmg);
            hvit.Shield -= absorbed;
            dmg -= absorbed;
        }

        hvit.Hp = MathF.Max(0f, hvit.Hp - dmg);
        hst.HitFlashTimer = 0.16f;
        hst.InvincibleTimer = 0.42f;
        hvit.UltimateGauge = MathF.Min(100f, hvit.UltimateGauge + 4f);

        if (!hst.HasSuperArmor)
        {
            hst.Action = FighterAction.Hurt;
            hst.ActionTimer = 0.24f;
            hvel.Vx = knockbackX;
        }

        AddPopup(htr.X, htr.Z - 42f, (int)dmg, Color.FromHex("#E63946"));
        AddShake(3.2f, 0.12f);
        Audio.PlaySfx(CombatSfxId.LightHit, 0.78f, 0.75f);

        // Check if Player 1 and all heroes are defeated
        bool anyAlive = false;
        foreach (var he in HeroEntities)
        {
            if (World.IsAlive(he) && World.Get<FighterVitals>(he).Hp > 0f) { anyAlive = true; break; }
        }
        if (!anyAlive)
        {
            OverlayEvent = GameOverlayEventKind.GameOver;
            OverlayTitle = Localization.T("PENDEKAR TUMBANG", "HEROES FALLEN");
            OverlayMessage = Localization.T("Jangan menyerah! Bangkit lagi dan rebut kembali Nusantara!", "Never surrender! Rise again and reclaim Nusantara!");
            OverlayArtAsset = "story_rift.png";
        }
    }

    private void SpawnProjectile(bool fromHero, Entity owner, float x, float z, float y, float vx, float vz, float damage, float knockX, float launchY, float radius, float life, Color color, int visualKind)
    {
        var e = World.CreateEntity(
            new Transform25D { X = x, Z = z, Y = y, Facing = vx >= 0 ? 1 : -1, Scale = 1f },
            new Velocity25D { Vx = vx, Vz = vz, Vy = 0f },
            new ProjectileComponent
            {
                FromHero = fromHero,
                Owner = owner,
                Damage = damage,
                KnockbackX = knockX,
                LaunchY = launchY,
                Radius = radius,
                Life = life,
                MaxLife = life,
                Color = color,
                CoreColor = Color.White,
                Piercing = fromHero && visualKind is 1 or 4 or 5 or 7,
                VisualKind = visualKind
            });
        ProjectileEntities.Add(e);
    }

    private void UpdateProjectiles(float dt)
    {
        for (int i = 0; i < ProjectileEntities.Count; i++)
        {
            var pe = ProjectileEntities[i];
            if (!World.IsAlive(pe)) continue;
            ref var tr = ref World.Get<Transform25D>(pe);
            ref var vel = ref World.Get<Velocity25D>(pe);
            ref var pr = ref World.Get<ProjectileComponent>(pe);

            tr.X += vel.Vx * dt;
            tr.Z += vel.Vz * dt;
            pr.Life -= dt;

            if (pr.Life <= 0f)
            {
                _destroyQueue.Add(pe);
                continue;
            }

            if (pr.FromHero)
            {
                for (int j = 0; j < EnemyEntities.Count; j++)
                {
                    var ee = EnemyEntities[j];
                    if (!World.IsAlive(ee)) continue;
                    ref var etr = ref World.Get<Transform25D>(ee);
                    if (MathF.Abs(etr.X - tr.X) <= pr.Radius + 16f && MathF.Abs(etr.Z - tr.Z) <= 26f)
                    {
                        ApplyDamageToEnemy(ee, pr.Owner, pr.Damage, tr.Facing * pr.KnockbackX, pr.LaunchY, pr.Color, false);
                        if (!pr.Piercing)
                        {
                            _destroyQueue.Add(pe);
                            break;
                        }
                    }
                }
            }
            else
            {
                for (int j = 0; j < HeroEntities.Count; j++)
                {
                    var he = HeroEntities[j];
                    if (!World.IsAlive(he)) continue;
                    ref var htr = ref World.Get<Transform25D>(he);
                    if (MathF.Abs(htr.X - tr.X) <= pr.Radius + 14f && MathF.Abs(htr.Z - tr.Z) <= 22f)
                    {
                        DamageHero(he, pr.Owner, pr.Damage, tr.Facing * pr.KnockbackX);
                        _destroyQueue.Add(pe);
                        break;
                    }
                }
            }
        }
    }

    private void UpdateMounts(float dt)
    {
        for (int i = 0; i < MountEntities.Count; i++)
        {
            var me = MountEntities[i];
            if (!World.IsAlive(me)) continue;
            ref var tr = ref World.Get<Transform25D>(me);
            ref var mc = ref World.Get<MountComponent>(me);
            mc.AnimTime += dt;
            if (mc.AttackCooldown > 0f) mc.AttackCooldown = MathF.Max(0f, mc.AttackCooldown - dt);

            if (mc.Rider != Entity.Null && World.IsAlive(mc.Rider))
            {
                ref var rtr = ref World.Get<Transform25D>(mc.Rider);
                tr.X = rtr.X;
                tr.Z = rtr.Z;
                tr.Y = rtr.Y;
                tr.Facing = rtr.Facing;
            }
            else
            {
                mc.Rider = Entity.Null;
            }
        }
    }

    private void DamageProp(Entity pe, float damage)
    {
        ref var prop = ref World.Get<DestructiblePropComponent>(pe);
        ref var tr = ref World.Get<Transform25D>(pe);
        prop.Hp -= damage;
        prop.HitFlash = 0.14f;
        OnSparkBurst?.Invoke(new Vector2(tr.X, tr.Z - 16f), Color.FromHex("#F59E0B"), 10);

        if (prop.Hp <= 0f)
        {
            if (prop.ExplodesOnBreak)
            {
                // Explosive oil barrel blasts nearby enemies!
                Shockwaves.Add(new ShockwaveVfx { X = tr.X, Z = tr.Z, Radius = 12f, MaxRadius = 115f, Life = 0.36f, MaxLife = 0.36f, Color = Color.FromHex("#F97316") });
                OnFireBurst?.Invoke(new Vector2(tr.X, tr.Z - 18f), Color.FromHex("#F97316"), 30);
                AddShake(6.5f, 0.22f);
                Audio.PlaySfx(CombatSfxId.HeavyHit, 0.9f, 0.7f);
                for (int i = 0; i < EnemyEntities.Count; i++)
                {
                    var ee = EnemyEntities[i];
                    if (!World.IsAlive(ee)) continue;
                    ref var etr = ref World.Get<Transform25D>(ee);
                    if (MathF.Abs(etr.X - tr.X) <= 115f && MathF.Abs(etr.Z - tr.Z) <= 55f)
                        ApplyDamageToEnemy(ee, Entity.Null, 55f, MathF.Sign(etr.X - tr.X) * 140f, 180f, Color.FromHex("#F97316"), true);
                }
            }
            else
            {
                PickupKind drop = prop.Kind switch
                {
                    PropKind.GerobakBakso => PickupKind.NasiGoreng,
                    PropKind.WarungPecel => PickupKind.SateAyam,
                    PropKind.PetiPusaka => PickupKind.ChiOrb,
                    _ => PickupKind.JamuKunyit
                };
                SpawnPickup(drop, tr.X, tr.Z);
            }
            _destroyQueue.Add(pe);
        }
    }

    private void SpawnPickup(PickupKind kind, float x, float z)
    {
        var e = World.CreateEntity(
            new Transform25D { X = x, Z = Math.Clamp(z, GroundMinZ, GroundMaxZ), Y = 6f, Facing = 1, Scale = 1f },
            new PickupComponent { Kind = kind, Value = kind == PickupKind.GoldCoin ? 40f : 42f, Life = 22f, BobPhase = _rng.NextFloat(0f, 6.28f) });
        PickupEntities.Add(e);
    }

    private void UpdatePickups(float dt)
    {
        for (int i = 0; i < PickupEntities.Count; i++)
        {
            var pe = PickupEntities[i];
            if (!World.IsAlive(pe)) continue;
            ref var tr = ref World.Get<Transform25D>(pe);
            ref var pk = ref World.Get<PickupComponent>(pe);
            pk.Life -= dt;
            pk.BobPhase += dt * 4.5f;
            if (pk.Life <= 0f)
            {
                _destroyQueue.Add(pe);
                continue;
            }

            // Hero pickup check
            for (int j = 0; j < HeroEntities.Count; j++)
            {
                var he = HeroEntities[j];
                if (!World.IsAlive(he)) continue;
                ref var htr = ref World.Get<Transform25D>(he);
                ref var hvit = ref World.Get<FighterVitals>(he);
                if (hvit.Hp <= 0f) continue;

                if (MathF.Abs(htr.X - tr.X) <= 28f && MathF.Abs(htr.Z - tr.Z) <= 24f)
                {
                    switch (pk.Kind)
                    {
                        case PickupKind.NasiGoreng:
                        case PickupKind.SateAyam:
                        case PickupKind.EsCendol:
                        case PickupKind.JamuKunyit:
                            hvit.Hp = MathF.Min(hvit.MaxHp, hvit.Hp + pk.Value);
                            hvit.Mp = MathF.Min(hvit.MaxMp, hvit.Mp + 22f);
                            string foodName = pk.Kind switch
                            {
                                PickupKind.NasiGoreng => "NASI GORENG +HP!",
                                PickupKind.SateAyam => "SATE AYAM +HP!",
                                PickupKind.EsCendol => "ES CENDOL +HP/MP!",
                                _ => "JAMU SAKTI +HP/MP!"
                            };
                            AddPopup(htr.X, htr.Z - 46f, (int)pk.Value, Color.FromHex("#10B981"), isHeal: true, customTag: foodName);
                            Audio.PlaySfx(CombatSfxId.PickupFood, 0.85f);
                            break;
                        case PickupKind.ChiOrb:
                            hvit.Mp = hvit.MaxMp;
                            hvit.UltimateGauge = MathF.Min(100f, hvit.UltimateGauge + 30f);
                            AddPopup(htr.X, htr.Z - 46f, 30, Color.FromHex("#38BDF8"), customTag: "CHI +30% ULT!");
                            Audio.PlaySfx(CombatSfxId.PickupFood, 0.85f, 1.25f);
                            break;
                        default:
                            GoldEarned += (int)pk.Value;
                            Progression.Data.Gold += (int)pk.Value;
                            Score += 150;
                            AddPopup(htr.X, htr.Z - 44f, (int)pk.Value, Color.FromHex("#F2B705"), customTag: $"+{(int)pk.Value}G");
                            Audio.PlaySfx(CombatSfxId.PickupGold, 0.8f);
                            break;
                    }
                    _destroyQueue.Add(pe);
                    break;
                }
            }
        }
    }

    private void SpawnVolcanicMeteor(float targetX, float targetZ)
    {
        MeteorHazards.Add(new MeteorHazardVfx
        {
            TargetX = targetX,
            TargetZ = targetZ,
            CurrentY = 260f,
            FallSpeed = 290f,
            Radius = 38f,
            Damage = 24f,
            Impacted = false,
            AftermathTimer = 0.45f
        });
    }

    private void UpdateMeteorHazards(float dt)
    {
        for (int i = MeteorHazards.Count - 1; i >= 0; i--)
        {
            var m = MeteorHazards[i];
            if (!m.Impacted)
            {
                m.CurrentY -= m.FallSpeed * dt;
                if (m.CurrentY <= 0f)
                {
                    m.CurrentY = 0f;
                    m.Impacted = true;
                    Shockwaves.Add(new ShockwaveVfx { X = m.TargetX, Z = m.TargetZ, Radius = 8f, MaxRadius = m.Radius * 1.4f, Life = 0.35f, MaxLife = 0.35f, Color = Color.FromHex("#EF4444") });
                    OnFireBurst?.Invoke(new Vector2(m.TargetX, m.TargetZ), Color.FromHex("#F97316"), 26);
                    AddShake(5f, 0.16f);
                    Audio.PlaySfx(CombatSfxId.MeteorCrash, 0.82f);

                    foreach (var he in HeroEntities)
                    {
                        if (!World.IsAlive(he)) continue;
                        ref var htr = ref World.Get<Transform25D>(he);
                        if (MathF.Abs(htr.X - m.TargetX) <= m.Radius && MathF.Abs(htr.Z - m.TargetZ) <= m.Radius * 0.7f)
                            DamageHero(he, Entity.Null, m.Damage, 0f);
                    }
                }
            }
            else
            {
                m.AftermathTimer -= dt;
                if (m.AftermathTimer <= 0f)
                {
                    MeteorHazards.RemoveAt(i);
                    continue;
                }
            }
            MeteorHazards[i] = m;
        }
    }

    private void UpdateWaveDirector(float dt)
    {
        int aliveEnemies = CountAliveEnemies();

        if (Mode is GameModeKind.SurvivalArena or GameModeKind.RoguelikeExpedition or GameModeKind.BossRush)
        {
            if (aliveEnemies == 0 && !StageCompleted)
            {
                SurvivalWaveTimer -= dt;
                if (SurvivalWaveTimer <= 0f)
                {
                    CurrentWaveIndex++;
                    if (Mode == GameModeKind.BossRush && CurrentWaveIndex >= TotalWaves)
                    {
                        StageCompleted = true;
                        OverlayEvent = GameOverlayEventKind.StageClear;
                        OverlayTitle = Localization.T("BOSS RUSH DITAKLUKKAN!", "BOSS RUSH CONQUERED!");
                        OverlayMessage = Localization.T($"Seluruh Boss Nusantara tumbang! Skor: {Score:N0}", $"Every Nusantara Boss defeated! Score: {Score:N0}");
                        OverlayArtAsset = "title_keyart.png";
                        Audio.PlayMusic(NusantaraMusicTrack.VictoryCredits);
                        return;
                    }
                    if (Mode == GameModeKind.RoguelikeExpedition && CurrentWaveIndex > 0)
                    {
                        if (CurrentWaveIndex >= TotalWaves)
                        {
                            StageCompleted = true;
                            OverlayEvent = GameOverlayEventKind.StageClear;
                            OverlayTitle = Localization.T("EKSPEDISI ROGUELIKE SELESAI!", "ROGUELIKE EXPEDITION COMPLETE!");
                            OverlayMessage = Localization.T($"Skor Akhir: {Score:N0} · Pusaka: {ActiveRelics.Count}", $"Final Score: {Score:N0} · Relics: {ActiveRelics.Count}");
                            OverlayArtAsset = "title_keyart.png";
                            return;
                        }
                        OpenRelicDraft();
                        SurvivalWaveTimer = 1.2f;
                        return;
                    }

                    SpawnDynamicWave();
                    SurvivalWaveTimer = 1.4f;
                }
            }
            return;
        }

        // Story Campaign & New Game Plus wave progression
        if (WaveLocked)
        {
            if (aliveEnemies == 0)
            {
                WaveLocked = false;
                CurrentWaveIndex++;
                if (CurrentWaveIndex >= CurrentStage.Waves.Length)
                {
                    StageCompleted = true;
                    Progression.RecordStageClear(CurrentStage.Number, StyleRank, MaxCombo);
                    if (CurrentStage.Number == 10)
                    {
                        OverlayEvent = GameOverlayEventKind.VictoryEnding;
                        OverlayTitle = Localization.T("MAHARAJA KALA NAGA KALAH!", "MAHARAJA KALA NAGA DEFEATED!");
                        OverlayMessage = Localization.T(
                            $"Skor: {Score:N0} · Max Kombo: {MaxCombo} · Rank: {Localization.StyleRankLabel(StyleRank)}",
                            $"Score: {Score:N0} · Max Combo: {MaxCombo} · Rank: {Localization.StyleRankLabel(StyleRank)}");
                        OverlayArtAsset = "title_keyart.png";
                        Audio.PlayMusic(NusantaraMusicTrack.VictoryCredits);
                    }
                    else
                    {
                        OverlayEvent = GameOverlayEventKind.StageClear;
                        OverlayTitle = Localization.T($"STAGE {CurrentStage.Number} SELESAI!", $"STAGE {CurrentStage.Number} CLEARED!");
                        OverlayMessage = Localization.T(
                            $"{CurrentStage.Name.Id} aman! Skor: {Score:N0} · Kombo: {MaxCombo} · Rank {StyleRank}",
                            $"{CurrentStage.Name.En} secured! Score: {Score:N0} · Combo: {MaxCombo} · Rank {StyleRank}");
                        OverlayArtAsset = CurrentStage.BackdropAsset;
                        Audio.PlayMusic(NusantaraMusicTrack.VictoryCredits);
                    }
                }
                else
                {
                    CameraLockMaxX = StageLength;
                    ShowBanner(Localization.T("MAJU TERUS! →", "GO! ADVANCE! →"), 2.0f);
                }
            }
            return;
        }

        if (CurrentWaveIndex < CurrentStage.Waves.Length && HeroEntities.Count > 0 && World.IsAlive(HeroEntities[0]))
        {
            var wave = CurrentStage.Waves[CurrentWaveIndex];
            float p1X = World.Get<Transform25D>(HeroEntities[0]).X;
            if (p1X >= wave.TriggerX)
            {
                WaveLocked = true;
                CameraLockMinX = MathF.Max(0f, wave.TriggerX - 240f);
                CameraLockMaxX = MathF.Min(StageLength, wave.TriggerX + 410f);

                if (wave.SpawnMount.HasValue)
                    SpawnMount(wave.SpawnMount.Value, wave.TriggerX + 60f, 265f);

                for (int i = 0; i < wave.Enemies.Length; i++)
                {
                    bool fromRight = i % 2 == 0;
                    float ex = fromRight ? CameraLockMaxX - 25f - i * 18f : CameraLockMinX + 25f + i * 18f;
                    float ez = GroundMinZ + 22f + (i * 34f) % (GroundMaxZ - GroundMinZ - 40f);
                    SpawnEnemy(wave.Enemies[i], ex, ez, isBoss: wave.IsBossWave && i == 0);
                }

                if (wave.IsBossWave)
                {
                    Audio.PlayMusic(NusantaraMusicTrack.BossBattle, 0.45f);
                    OverlayEvent = GameOverlayEventKind.BossIntro;
                    OverlaySpeaker = Localization.T(wave.BossTitleId ?? "BOSS", wave.BossTitleEn ?? "BOSS");
                    OverlayTitle = Localization.T("PERINGATAN BOSS!", "BOSS WARNING!");
                    OverlayMessage = Localization.T(CurrentStage.BossTaunt);
                    OverlayArtAsset = CurrentStage.BossId == EnemyId.MaharajaKalaNaga ? "story_kalanaga.png" : CurrentStage.BackdropAsset;
                    AddShake(7f, 0.35f);
                }
                else
                {
                    ShowBanner(Localization.T($"GELOMBANG {CurrentWaveIndex + 1} / {TotalWaves} — SERANG!", $"WAVE {CurrentWaveIndex + 1} / {TotalWaves} — ENGAGE!"), 1.8f);
                }
            }
        }
    }

    private void SpawnDynamicWave()
    {
        if (Mode == GameModeKind.BossRush)
        {
            EnemyId[] bosses =
            [
                EnemyId.Preman, EnemyId.Genderuwo, EnemyId.SilumanBuaya,
                EnemyId.GarudaHitam, EnemyId.NagaJawa, EnemyId.Koruptor, EnemyId.MaharajaKalaNaga
            ];
            EnemyId bossId = bosses[Math.Clamp(CurrentWaveIndex, 0, bosses.Length - 1)];
            SpawnEnemy(bossId, CameraX + 540f, 260f, isBoss: true);
            ShowBanner($"BOSS RUSH {CurrentWaveIndex + 1}/{bosses.Length}: {EnemyCatalog.Get(bossId).Name.ToUpperInvariant()}!", 2.4f);
            Audio.PlayMusic(bossId == EnemyId.MaharajaKalaNaga ? NusantaraMusicTrack.KalaNagaInferno : NusantaraMusicTrack.BossBattle);
            return;
        }

        // Survival & Roguelike waves
        int count = 3 + Math.Min(6, CurrentWaveIndex);
        for (int i = 0; i < count; i++)
        {
            EnemyId eid = (CurrentWaveIndex > 0 && CurrentWaveIndex % 4 == 0 && i == 0)
                ? EnemyId.MaharajaKalaNaga
                : (EnemyId)_rng.Next(0, 19);
            float ex = i % 2 == 0 ? CameraX + 575f : CameraX + 45f;
            float ez = _rng.NextFloat(GroundMinZ + 18f, GroundMaxZ - 18f);
            SpawnEnemy(eid, ex, ez, isBoss: eid == EnemyId.MaharajaKalaNaga || (CurrentWaveIndex % 3 == 2 && i == 0));
        }

        if (CurrentWaveIndex % 2 == 1)
            SpawnMount((MountId)_rng.Next(0, 6), CameraX + 320f, 275f);

        ShowBanner(Localization.T($"GELOMBANG {CurrentWaveIndex + 1} DIMULAI!", $"WAVE {CurrentWaveIndex + 1} INCOMING!"), 2.0f);
    }

    private void OpenRelicDraft()
    {
        var choices = new List<RelicDef>(3);
        int safety = 0;
        while (choices.Count < 3 && safety++ < 40)
        {
            var candidate = RelicCatalog.All[_rng.Next(0, RelicCatalog.All.Length)];
            if (!choices.Contains(candidate)) choices.Add(candidate);
        }
        PendingRelicChoices = choices.ToArray();
        OverlayEvent = GameOverlayEventKind.RelicDraft;
        OverlayTitle = Localization.T("PILIH PUSAKA NUSANTARA", "DRAFT A NUSANTARA RELIC");
        OverlayMessage = Localization.T("Pilih 1 dari 3 pusaka keramat untuk memperkuat kombomu!", "Choose 1 of 3 sacred relics to evolve your combat build!");
    }

    private void UpdateCamera(float dt)
    {
        if (HeroEntities.Count == 0 || !World.IsAlive(HeroEntities[0])) return;
        float p1X = World.Get<Transform25D>(HeroEntities[0]).X;
        CameraTargetX = Math.Clamp(p1X - 245f, CameraLockMinX, MathF.Max(CameraLockMinX, CameraLockMaxX - 640f));
        CameraX += (CameraTargetX - CameraX) * MathF.Min(1f, dt * 7f);
    }

    private void Apply25DPhysics(ref Transform25D tr, ref Velocity25D vel, float dt, bool clampCamera, float hoverHeight = 0f)
    {
        tr.X += vel.Vx * dt;
        tr.Z = Math.Clamp(tr.Z + vel.Vz * dt, GroundMinZ, GroundMaxZ);

        if (hoverHeight > 0f && tr.Y <= hoverHeight + 2f && vel.Vy <= 0f)
        {
            tr.Y = hoverHeight + MathF.Sin(ElapsedTime * 4.2f) * 4f;
            vel.Vy = 0f;
        }
        else
        {
            tr.Y += vel.Vy * dt;
            if (tr.Y > hoverHeight)
                vel.Vy -= Gravity * dt;
            if (tr.Y <= hoverHeight)
            {
                tr.Y = hoverHeight;
                vel.Vy = 0f;
            }
        }

        if (clampCamera)
            tr.X = Math.Clamp(tr.X, CameraLockMinX + 20f, CameraLockMaxX - 24f);
        else
            tr.X = Math.Clamp(tr.X, 16f, StageLength - 16f);
    }

    private void UpdateVfxLists(float dt)
    {
        for (int i = SlashArcs.Count - 1; i >= 0; i--)
        {
            var s = SlashArcs[i];
            s.Life -= dt;
            if (s.Life <= 0f) SlashArcs.RemoveAt(i);
            else SlashArcs[i] = s;
        }
        for (int i = Afterimages.Count - 1; i >= 0; i--)
        {
            var a = Afterimages[i];
            a.Life -= dt;
            if (a.Life <= 0f) Afterimages.RemoveAt(i);
            else Afterimages[i] = a;
        }
        for (int i = DamagePopups.Count - 1; i >= 0; i--)
        {
            var p = DamagePopups[i];
            p.Y += p.Vy * dt;
            p.Vy *= MathF.Max(0f, 1f - dt * 3.5f);
            p.Life -= dt;
            if (p.Life <= 0f) DamagePopups.RemoveAt(i);
            else DamagePopups[i] = p;
        }
        for (int i = Shockwaves.Count - 1; i >= 0; i--)
        {
            var sw = Shockwaves[i];
            sw.Life -= dt;
            float t = 1f - Math.Clamp(sw.Life / sw.MaxLife, 0f, 1f);
            sw.Radius = sw.MaxRadius * t;
            if (sw.Life <= 0f) Shockwaves.RemoveAt(i);
            else Shockwaves[i] = sw;
        }
        for (int i = ImpactFlares.Count - 1; i >= 0; i--)
        {
            var fl = ImpactFlares[i];
            fl.Life -= dt;
            if (fl.Life <= 0f) ImpactFlares.RemoveAt(i);
            else ImpactFlares[i] = fl;
        }
        for (int i = DustPuffs.Count - 1; i >= 0; i--)
        {
            var d = DustPuffs[i];
            d.X += d.Vx * dt;
            d.Y += d.Vy * dt;
            d.Size += 16f * dt;
            d.Life -= dt;
            if (d.Life <= 0f) DustPuffs.RemoveAt(i);
            else DustPuffs[i] = d;
        }
        for (int i = EnergyBolts.Count - 1; i >= 0; i--)
        {
            var b = EnergyBolts[i];
            b.Life -= dt;
            if (b.Life <= 0f) EnergyBolts.RemoveAt(i);
            else EnergyBolts[i] = b;
        }
    }

    private void SpawnStageNpcs()
    {
        NpcKind[] kinds = StageIndex switch
        {
            0 or 1 => [NpcKind.AbangBakso, NpcKind.WargaPelajar, NpcKind.MbokJamu],
            2 or 3 or 4 => [NpcKind.MbahGuru, NpcKind.MbokJamu, NpcKind.AbangBakso],
            _ => [NpcKind.MbahGuru, NpcKind.WargaPelajar, NpcKind.MbokJamu]
        };

        int count = Mode is GameModeKind.SurvivalArena or GameModeKind.BossRush ? 2 : 3;
        for (int i = 0; i < count; i++)
        {
            float nx = 185f + i * (Mode is GameModeKind.SurvivalArena or GameModeKind.BossRush ? 290f : 510f);
            var kind = kinds[i % kinds.Length];
            var e = World.CreateEntity(
                new Transform25D { X = nx, Z = GroundMinZ - 4f, Y = 0f, Facing = 1, Scale = 1f },
                new NpcComponent
                {
                    Kind = kind,
                    AnimTime = i * 0.7f,
                    GiftCooldown = 14f,
                    ShoutText = kind switch
                    {
                        NpcKind.AbangBakso => "SEMANGAT PENDEKAR!",
                        NpcKind.MbahGuru => "JAGA NUSANTARA!",
                        NpcKind.MbokJamu => "MINUM JAMU BIAR KUAT!",
                        _ => "HAJAR TERUS!"
                    }
                });
            NpcEntities.Add(e);
        }
    }

    private void UpdateNpcs(float dt)
    {
        if (HeroEntities.Count == 0 || !World.IsAlive(HeroEntities[0])) return;
        ref var p1Tr = ref World.Get<Transform25D>(HeroEntities[0]);
        ref var p1Vit = ref World.Get<FighterVitals>(HeroEntities[0]);

        for (int i = 0; i < NpcEntities.Count; i++)
        {
            var ne = NpcEntities[i];
            if (!World.IsAlive(ne)) continue;
            ref var ntr = ref World.Get<Transform25D>(ne);
            ref var npc = ref World.Get<NpcComponent>(ne);

            npc.AnimTime += dt;
            ntr.Facing = p1Tr.X >= ntr.X ? 1 : -1;
            if (npc.CheerTimer > 0f) npc.CheerTimer = MathF.Max(0f, npc.CheerTimer - dt);
            if (npc.GiftCooldown > 0f) npc.GiftCooldown = MathF.Max(0f, npc.GiftCooldown - dt);

            // Cheer whenever player lands stylish combos or defeats waves nearby!
            if ((ComboCount >= 3 || CountAliveEnemies() == 0) && MathF.Abs(p1Tr.X - ntr.X) < 260f)
                npc.CheerTimer = 1.6f;

            // Helpful Nusantara NPCs toss healing Bakso/Nasi Goreng/Jamu if hero approaches injured!
            if (npc.GiftCooldown <= 0f && MathF.Abs(p1Tr.X - ntr.X) < 115f && p1Vit.Hp < p1Vit.MaxHp * 0.78f)
            {
                npc.GiftCooldown = 28f;
                npc.CheerTimer = 2.4f;
                PickupKind gift = npc.Kind switch
                {
                    NpcKind.AbangBakso => PickupKind.NasiGoreng,
                    NpcKind.MbokJamu => PickupKind.JamuKunyit,
                    NpcKind.MbahGuru => PickupKind.ChiOrb,
                    _ => PickupKind.EsCendol
                };
                SpawnPickup(gift, ntr.X + ntr.Facing * 28f, GroundMinZ + 22f);
                AddPopup(ntr.X, ntr.Z - 48f, 0, Color.FromHex("#F2B705"), customTag: npc.ShoutText);
            }
        }
    }

    public void EmitDustPuffs(float x, float z, int count, Color color)
    {
        for (int i = 0; i < count; i++)
        {
            if (DustPuffs.Count >= 84) DustPuffs.RemoveAt(0);
            DustPuffs.Add(new DustPuffVfx
            {
                X = x + _rng.NextFloat(-12f, 12f),
                Z = z + _rng.NextFloat(-4f, 4f),
                Y = 2f,
                Vx = _rng.NextFloat(-28f, 28f),
                Vy = _rng.NextFloat(14f, 34f),
                Size = _rng.NextFloat(4f, 8f),
                Life = 0.34f,
                MaxLife = 0.34f,
                Color = color
            });
        }
    }

    private void FlushDestroyed()
    {
        if (_destroyQueue.Count == 0) return;
        for (int i = 0; i < _destroyQueue.Count; i++)
        {
            var e = _destroyQueue[i];
            if (World.IsAlive(e)) World.Destroy(e);
            EnemyEntities.Remove(e);
            MountEntities.Remove(e);
            ProjectileEntities.Remove(e);
            PickupEntities.Remove(e);
            PropEntities.Remove(e);
        }
        _destroyQueue.Clear();
    }

    public int CountAliveEnemies()
    {
        int count = 0;
        for (int i = 0; i < EnemyEntities.Count; i++)
        {
            var e = EnemyEntities[i];
            if (World.IsAlive(e) && World.Get<FighterVitals>(e).Hp > 0f) count++;
        }
        return count;
    }

    private Entity FindNearestAliveHero(float x, float z)
    {
        Entity best = Entity.Null;
        float bestD = float.MaxValue;
        for (int i = 0; i < HeroEntities.Count; i++)
        {
            var he = HeroEntities[i];
            if (!World.IsAlive(he)) continue;
            if (World.Get<FighterVitals>(he).Hp <= 0f) continue;
            ref var htr = ref World.Get<Transform25D>(he);
            float d = MathF.Abs(htr.X - x) + MathF.Abs(htr.Z - z);
            if (d < bestD) { bestD = d; best = he; }
        }
        return best;
    }

    public HudSnapshot BuildHudSnapshot()
    {
        var squad = new HudHeroSnapshot[HeroEntities.Count];
        for (int i = 0; i < HeroEntities.Count; i++)
        {
            var he = HeroEntities[i];
            if (!World.IsAlive(he)) continue;
            ref var hc = ref World.Get<HeroComponent>(he);
            ref var vit = ref World.Get<FighterVitals>(he);
            ref var st = ref World.Get<FighterCombatState>(he);
            MountId mId = MountId.None;
            float mHp = 0f, mMaxHp = 1f;
            if (st.MountedEntity != Entity.Null && World.IsAlive(st.MountedEntity))
            {
                ref var mc = ref World.Get<MountComponent>(st.MountedEntity);
                mId = mc.MountId;
                mHp = mc.Hp;
                mMaxHp = mc.MaxHp;
            }
            squad[i] = new HudHeroSnapshot(
                hc.HeroId, HeroCatalog.Get(hc.HeroId).Name, hc.PlayerSlot, hc.IsPlayerControlled,
                vit.Hp, vit.MaxHp, vit.DisplayHp, vit.Mp, vit.MaxMp, vit.Shield, vit.UltimateGauge,
                hc.Level, mId, mHp, mMaxHp, st.SkillCd1, st.SkillCd2, st.SkillCd3, st.SkillCd4, vit.Hp > 0f);
        }

        HudBossSnapshot bossSnap = new(false, "", EnemyId.Preman, 0, 1, 1, 1);
        for (int i = 0; i < EnemyEntities.Count; i++)
        {
            var ee = EnemyEntities[i];
            if (!World.IsAlive(ee)) continue;
            ref var ec = ref World.Get<EnemyComponent>(ee);
            if (!ec.IsBoss) continue;
            ref var vit = ref World.Get<FighterVitals>(ee);
            if (vit.Hp <= 0f) continue;
            string bTitle = ec.EnemyId == EnemyId.MaharajaKalaNaga
                ? ec.BossPhase switch
                {
                    1 => Localization.T("MAHARAJA KALA NAGA · FASE 1: RAJA IBLIS", "MAHARAJA KALA NAGA · PHASE 1: DEMON KING"),
                    2 => Localization.T("MAHARAJA KALA NAGA · FASE 2: NAGA RAKSASA", "MAHARAJA KALA NAGA · PHASE 2: COLOSSAL DRAGON"),
                    _ => Localization.T("MAHARAJA KALA NAGA · FASE 3: NAGA + GUNUNG MELETUS!", "MAHARAJA KALA NAGA · PHASE 3: VOLCANIC DRAGON!")
                }
                : EnemyCatalog.Get(ec.EnemyId).Name.ToUpperInvariant();
            bossSnap = new HudBossSnapshot(true, bTitle, ec.EnemyId, vit.Hp, vit.MaxHp, ec.BossPhase, ec.EnemyId == EnemyId.MaharajaKalaNaga ? 3 : 1);
            break;
        }

        return new HudSnapshot(
            Mode, CurrentStage.Number, Localization.T(CurrentStage.Name), Localization.T(CurrentStage.Region),
            CurrentStage.Weather, Math.Min(CurrentWaveIndex + 1, TotalWaves), TotalWaves,
            Score, GoldEarned, ComboCount, MaxCombo, StyleRank, StyleMeter,
            GoArrowVisible: !WaveLocked && !StageCompleted && CountAliveEnemies() == 0 && Mode is GameModeKind.StoryCampaign or GameModeKind.NewGamePlus,
            WayangCutInTimer, WayangCutInHero, WayangCutInTitle,
            BannerNotification, BannerTimer, bossSnap, squad, ActiveRelics, PendingRelicChoices,
            OverlayEvent, OverlaySpeaker, OverlayTitle, OverlayMessage, OverlayArtAsset, IsPaused);
    }

    public void ShowBanner(string text, float duration)
    {
        BannerNotification = text;
        BannerTimer = duration;
    }

    private void AddShake(float strength, float duration)
    {
        ShakeStrength = MathF.Max(ShakeStrength, strength);
        ShakeTimer = MathF.Max(ShakeTimer, duration);
    }

    private void AddPopup(float x, float y, int amount, Color color, bool isCrit = false, bool isHeal = false, bool isCounter = false, string? customTag = null)
    {
        if (DamagePopups.Count >= 80) DamagePopups.RemoveAt(0);
        DamagePopups.Add(new DamagePopupVfx
        {
            X = x, Y = y, Vy = -38f, Amount = amount,
            IsCrit = isCrit, IsHeal = isHeal, IsCounter = isCounter,
            CustomTag = customTag, Life = 0.85f, MaxLife = 0.85f, Color = color
        });
    }

    private static bool CanActForAttack(FighterAction a)
        => a is FighterAction.Idle or FighterAction.Walk or FighterAction.Jump;

    private static bool IsAttackAction(FighterAction a)
        => a is FighterAction.LightAttack1 or FighterAction.LightAttack2 or FighterAction.LightAttack3
            or FighterAction.HeavyAttack or FighterAction.AirAttack or FighterAction.Skill1
            or FighterAction.Skill2 or FighterAction.Skill3 or FighterAction.Skill4
            or FighterAction.TeamCombo or FighterAction.Ultimate or FighterAction.MountAttack
            or FighterAction.GrabThrow or FighterAction.CounterFlash;

    private static StyleRank ComputeStyleRank(float meter) => meter switch
    {
        >= 92f => StyleRank.SSS,
        >= 78f => StyleRank.SS,
        >= 64f => StyleRank.S,
        >= 48f => StyleRank.A,
        >= 32f => StyleRank.B,
        >= 16f => StyleRank.C,
        _ => StyleRank.D
    };

    private float GetRelicAttackPct() { float v = 0f; foreach (var r in ActiveRelics) v += r.AttackBonusPct; return v; }
    private float GetRelicSpeedPct() { float v = 0f; foreach (var r in ActiveRelics) v += r.SpeedBonusPct; return v; }
    private float GetRelicHpBonus() { float v = 0f; foreach (var r in ActiveRelics) v += r.MaxHpBonus; return v; }
    private float GetRelicMpRegenBonus() { float v = 0f; foreach (var r in ActiveRelics) v += r.MpRegenBonus; return v; }
    private float GetRelicCritPct() { float v = 0f; foreach (var r in ActiveRelics) v += r.CritBonusPct; return v; }
    private float GetRelicLifestealPct() { float v = 0f; foreach (var r in ActiveRelics) v += r.LifestealPct; return v; }
    private float GetRelicUltChargePct() { float v = 0f; foreach (var r in ActiveRelics) v += r.UltimateChargePct; return v; }
    private bool HasRelicLightning() { foreach (var r in ActiveRelics) if (r.LightningOnHit) return true; return false; }
    private bool HasRelicFireHeavy() { foreach (var r in ActiveRelics) if (r.FireOnHeavy) return true; return false; }
}
