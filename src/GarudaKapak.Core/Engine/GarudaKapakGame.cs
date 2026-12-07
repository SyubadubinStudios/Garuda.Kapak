using System.Numerics;
using Blitz.Net;
using Blitz.Net.Graphics;
using Blitz.Net.Graphics.Lighting;
using Blitz.Net.Graphics.PostProcessing;
using Blitz.Net.Input;
using Blitz.Net.Mathematics;
using Blitz.Net.Particles;
using GarudaKapak.Core.Audio;
using GarudaKapak.Core.Combat;
using GarudaKapak.Core.Data;
using GarudaKapak.Core.Ecs;
using GarudaKapak.Core.Networking;
using GarudaKapak.Core.Progression;
using GarudaKapak.Core.World;

namespace GarudaKapak.Core.Engine;

/// <summary>
/// Main Blitz.Net Game class for Garuda Kapak: Legenda Nusantara.
/// Embeddable in Avalonia (BlitzView) OR runnable headlessly for automated testing & screenshot capture.
/// </summary>
public sealed class GarudaKapakGame : Game
{
    public CombatSimulation Simulation { get; }
    public NusantaraAudioEngine Audio { get; }
    public RpgProgressionManager Progression { get; }
    public CoopNetworkSession CoopSession { get; }
    public NusantaraRenderer Renderer { get; }

    public bool EnableDynamicLighting { get; set; } = true;
    public bool EnablePostEffects { get; set; } = true;
    public bool EnableScanlines { get; set; } = false;
    public bool IsInCombatMode { get; set; } = false;
    public bool IsSideScrollingCredits { get; set; } = false;

    public float CreditsElapsed { get; private set; }
    public event Action? ExitCreditsRequested;
    public event Action? TogglePauseRequested;

    private LightingSystem? _lighting;
    private PostProcessor? _postProcessor;
    private ScanlineEffect? _scanlineEffect;
    private ParticleSystem2D? _sparks;
    private ParticleSystem2D? _fire;
    private readonly List<PointLight2D> _frameLights = new(16);
    private float _elapsed;
    private bool _prevEsc, _prevPause, _prevEnter;

    public GarudaKapakGame(bool enableDiskPersistence = true, string? backdropDir = null)
        : base(new GameSettings
        {
            Title = "Garuda Kapak: Legenda Nusantara — Syubadubin Studios",
            Width = 800,
            Height = 450,
            FixedUpdateHz = 60,
            ClearColor = Color.FromHex("#0B090E")
        })
    {
        Audio = new NusantaraAudioEngine();
        Progression = new RpgProgressionManager(enableDiskPersistence);
        CoopSession = new CoopNetworkSession();
        Simulation = new CombatSimulation(Audio, Progression) { CoopSession = CoopSession };
        Renderer = new NusantaraRenderer(backdropDir);
    }

    protected override void Initialize()
    {
        // Configure Blitz.Net 2D Dynamic Lighting
        _lighting = new LightingSystem
        {
            Ambient = new Color(175, 165, 195),
            Downscale = 3,
            ShadowSoftness = 2
        };

        // Configure Blitz.Net Post Processing (Bloom + Vignette + ColorGrade + optional Scanline)
        _postProcessor = new PostProcessor();
        _postProcessor.Add(new BloomEffect { Threshold = 0.72f, Intensity = 0.65f });
        _postProcessor.Add(new VignetteEffect { Strength = 0.28f });
        _postProcessor.Add(new ColorGradeEffect { Contrast = 1.08f, Saturation = 1.14f });
        _scanlineEffect = new ScanlineEffect { Strength = 0.16f };

        // Configure Blitz.Net SIMD Particle Systems!
        var sparkSettings = ParticleEmitterSettings.Sparks();
        sparkSettings.Rate = 0f;
        sparkSettings.StartSize = new Vector2(2f, 5f);
        sparkSettings.EndSize = new Vector2(0.5f, 1.5f);
        sparkSettings.Lifetime = new Vector2(0.18f, 0.48f);
        _sparks = new ParticleSystem2D(sparkSettings, capacity: 4096) { AutoSimulate = false };

        var fireSettings = ParticleEmitterSettings.Fire();
        fireSettings.Rate = 0f;
        fireSettings.StartSize = new Vector2(3f, 7f);
        fireSettings.EndSize = new Vector2(1f, 2f);
        fireSettings.Lifetime = new Vector2(0.25f, 0.62f);
        _fire = new ParticleSystem2D(fireSettings, capacity: 4096) { AutoSimulate = false };

        // Hook simulation bursts directly into Blitz.Net SIMD particle buffers (scaled to HD framebuffer!)
        Simulation.OnSparkBurst = (worldPos, col, count) =>
        {
            if (_sparks == null) return;
            float sc = Framebuffer.Width / 640f;
            _sparks.Settings.StartColor = col;
            _sparks.Settings.StartColorAlt = Color.White;
            _sparks.Burst(count, new Vector2((worldPos.X - Simulation.CameraX) * sc, worldPos.Y * sc));
        };

        Simulation.OnFireBurst = (worldPos, col, count) =>
        {
            if (_fire == null) return;
            float sc = Framebuffer.Width / 640f;
            _fire.Settings.StartColor = col;
            _fire.Settings.StartColorAlt = Color.FromHex("#FEF08A");
            _fire.Burst(count, new Vector2((worldPos.X - Simulation.CameraX) * sc, worldPos.Y * sc));
        };

        // Start in demo backdrop state until Avalonia UI starts a campaign
        Audio.PlayMusic(NusantaraMusicTrack.TitleLegend);
    }

    public void StartCombat(GameModeKind mode, int stageIndex, HeroId primaryHero, HeroId[]? companions = null, bool showIntro = true)
    {
        IsSideScrollingCredits = false;
        IsInCombatMode = true;
        Simulation.StartRun(mode, stageIndex, primaryHero, companions, showIntro);
    }

    public void StartSideScrollingCredits()
    {
        IsInCombatMode = false;
        IsSideScrollingCredits = true;
        CreditsElapsed = 0f;
        Audio.PlayMusic(NusantaraMusicTrack.VictoryCredits, 0.4f);
    }

    public void ReturnToMenuBackdrop()
    {
        IsInCombatMode = false;
        IsSideScrollingCredits = false;
        Audio.PlayMusic(NusantaraMusicTrack.TitleLegend, 0.5f);
    }

    protected override void Update(in GameTime time)
    {
        float dt = MathF.Min(0.05f, time.Delta);
        _elapsed += dt;

        bool escNow = Input.IsDown(Keys.Escape);
        bool enterNow = Input.IsDown(Keys.Enter) || Input.IsDown(Keys.Space);
        bool pauseNow = Input.IsDown(Keys.P);

        if (IsSideScrollingCredits)
        {
            CreditsElapsed += dt;
            if ((escNow && !_prevEsc) || (enterNow && !_prevEnter))
                ExitCreditsRequested?.Invoke();
            _prevEsc = escNow;
            _prevEnter = enterNow;
            _prevPause = pauseNow;
            return;
        }

        if (!IsInCombatMode)
        {
            _prevEsc = escNow;
            _prevEnter = enterNow;
            _prevPause = pauseNow;
            return;
        }

        // Overlay dismiss shortcut (Enter / Space)
        if (Simulation.OverlayEvent is GameOverlayEventKind.StoryCutscene or GameOverlayEventKind.BossIntro or GameOverlayEventKind.BossPhaseTransform)
        {
            if ((enterNow && !_prevEnter) || (escNow && !_prevEsc))
                Simulation.DismissOverlay();
        }
        else if (escNow && !_prevEsc)
        {
            TogglePauseRequested?.Invoke();
        }

        _prevEsc = escNow;
        _prevEnter = enterNow;
        _prevPause = pauseNow;

        var p1 = ReadPlayer1Input();
        Simulation.Step(dt, p1);
        _sparks?.Simulate(dt);
        _fire?.Simulate(dt);
    }

    protected override void Draw(in GameTime time)
    {
        base.Draw(time);

        if (IsSideScrollingCredits)
        {
            Renderer.RenderSideScrollingCredits(Batch, Framebuffer, CreditsElapsed);
            return;
        }

        if (!IsInCombatMode)
        {
            // Ambient animated Nusantara title backdrop inside BlitzView even when idle
            Batch.Begin(Framebuffer, Matrix3x2.Identity, BlendMode.Alpha, SpriteSortMode.Deferred);
            Batch.FillRect(new Rect(0, 0, Framebuffer.Width, Framebuffer.Height), Color.FromHex("#0B090E"));
            Batch.End();
            return;
        }

        // 1. Render 2.5D combat world
        Renderer.RenderCombatFrame(Batch, Framebuffer, Simulation, _elapsed);

        // 2. Render SIMD Sparks & Fire particles
        Batch.Begin(Framebuffer, Matrix3x2.Identity, BlendMode.Additive, SpriteSortMode.Deferred);
        _sparks?.Render(Batch, Matrix3x2.Identity);
        _fire?.Render(Batch, Matrix3x2.Identity);
        Batch.End();

        // 3. Apply Blitz.Net 2D Dynamic Lighting (scaled cleanly to HD framebuffer!)
        if (EnableDynamicLighting && _lighting != null && Simulation.WayangCutInTimer <= 0f)
        {
            float sc = Framebuffer.Width / 640f;
            _lighting.Ambient = Simulation.CurrentStage.AmbientLight;
            _lighting.Lights.Clear();
            _frameLights.Clear();

            // Player & Hero weapon lights
            for (int i = 0; i < Simulation.HeroEntities.Count; i++)
            {
                var he = Simulation.HeroEntities[i];
                if (!Simulation.World.IsAlive(he)) continue;
                ref var tr = ref Simulation.World.Get<Transform25D>(he);
                ref var hc = ref Simulation.World.Get<HeroComponent>(he);
                var hdef = HeroCatalog.Get(hc.HeroId);
                _lighting.Lights.Add(new PointLight2D
                {
                    Position = new Vector2((tr.X - Simulation.CameraX) * sc, (tr.Z - tr.Y - 28f) * sc),
                    Color = hdef.WeaponGlow,
                    Radius = 160f * sc,
                    Intensity = 1.15f
                });
            }

            // Boss / fiery enemy lights
            for (int i = 0; i < Simulation.EnemyEntities.Count && _lighting.Lights.Count < 8; i++)
            {
                var ee = Simulation.EnemyEntities[i];
                if (!Simulation.World.IsAlive(ee)) continue;
                ref var ec = ref Simulation.World.Get<EnemyComponent>(ee);
                if (!ec.IsBoss && ec.EnemyId is not (EnemyId.Banaspati or EnemyId.Leak)) continue;
                ref var tr = ref Simulation.World.Get<Transform25D>(ee);
                var edef = EnemyCatalog.Get(ec.EnemyId);
                _lighting.Lights.Add(new PointLight2D
                {
                    Position = new Vector2((tr.X - Simulation.CameraX) * sc, (tr.Z - tr.Y - 36f) * sc),
                    Color = edef.GlowColor,
                    Radius = (ec.IsBoss ? 230f : 120f) * sc,
                    Intensity = ec.IsBoss ? 1.45f : 1.0f,
                    Flicker = 0.14f
                });
            }

            // Stage accent lantern light
            _lighting.Lights.Add(new PointLight2D
            {
                Position = new Vector2(Framebuffer.Width * 0.5f, 110f * sc),
                Color = Simulation.CurrentStage.AccentLightColor,
                Radius = 310f * sc,
                Intensity = 0.88f
            });

            _lighting.Update(time.Delta);
            _lighting.Apply(Framebuffer, Camera);
        }

        // 4. Apply Blitz.Net Post Processing (Bloom + Vignette + ColorGrade + optional Scanlines)
        if (EnablePostEffects && _postProcessor != null)
        {
            _postProcessor.Apply(Framebuffer);
            if (EnableScanlines && _scanlineEffect != null)
                _scanlineEffect.Apply(Framebuffer);
        }
    }

    private PlayerInputSnapshot ReadPlayer1Input()
    {
        float mx = 0f, mz = 0f;
        if (Input.IsDown(Keys.A) || Input.IsDown(Keys.Left)) mx -= 1f;
        if (Input.IsDown(Keys.D) || Input.IsDown(Keys.Right)) mx += 1f;
        if (Input.IsDown(Keys.W) || Input.IsDown(Keys.Up)) mz -= 1f;
        if (Input.IsDown(Keys.S) || Input.IsDown(Keys.Down)) mz += 1f;

        return new PlayerInputSnapshot
        {
            MoveX = mx,
            MoveZ = mz,
            LightPressed = Input.IsPressed(Keys.J) || Input.IsPressed(Keys.Z),
            HeavyPressed = Input.IsPressed(Keys.K) || Input.IsPressed(Keys.X),
            JumpPressed = Input.IsPressed(Keys.L) || Input.IsPressed(Keys.Space) || Input.IsPressed(Keys.C),
            DashParryPressed = Input.IsPressed(Keys.LeftShift) || Input.IsPressed(Keys.RightShift),
            GrabMountPressed = Input.IsPressed(Keys.E),
            Skill1Pressed = Input.IsPressed(Keys.U) || Input.IsPressed(Keys.D1),
            Skill2Pressed = Input.IsPressed(Keys.I) || Input.IsPressed(Keys.D2),
            Skill3Pressed = Input.IsPressed(Keys.O) || Input.IsPressed(Keys.D3),
            Skill4Pressed = Input.IsPressed(Keys.P) || Input.IsPressed(Keys.D4),
            TeamComboPressed = Input.IsPressed(Keys.Q),
            UltimatePressed = Input.IsPressed(Keys.R) || Input.IsPressed(Keys.F)
        };
    }

    public new void Dispose()
    {
        CoopSession.Dispose();
        Audio.Dispose();
        base.Dispose();
    }
}
