using System.Numerics;
using Blitz.Net.Ecs;
using Blitz.Net.Graphics;
using Blitz.Net.Mathematics;
using GarudaKapak.Core.Combat;
using GarudaKapak.Core.Data;
using GarudaKapak.Core.Ecs;

namespace GarudaKapak.Core.World;

internal readonly record struct DrawableItem(float SortZ, int Kind, Entity Entity);

internal readonly record struct MountRigSpec(
    float MountScale,
    float SaddleOffsetX,
    float SaddleOffsetY,
    float RiderScale,
    float BaseHoverY,
    float ShadowRadius);

/// <summary>
/// Calibrated HD 2.5D Belt-Scrolling Renderer built on Blitz.Net.
/// Features 100% Rodin MCP transparent sprites, smooth 4-frame hero run cycles,
/// dedicated seated mounted-rider animations with exact per-mount saddle anchors,
/// realistic entity size proportions (including full-sized Geng Motor motorcycle, mounts, NPCs, props),
/// mathematically seamless scrolling panoramas &amp; roads, and multi-layered combat VFX.
/// </summary>
public sealed class NusantaraRenderer
{
    private readonly Dictionary<string, Texture2D?> _textureCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, SpriteAtlasManifest?> _manifestCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<DrawableItem> _sortBuffer = new(160);
    private readonly Texture2D _glowTex;
    private readonly string _assetsRootDir;

    public NusantaraRenderer(string? backdropBaseDir = null)
    {
        if (!string.IsNullOrEmpty(backdropBaseDir))
            _assetsRootDir = Directory.GetParent(backdropBaseDir)?.FullName ?? backdropBaseDir;
        else
            _assetsRootDir = Path.Combine(AppContext.BaseDirectory, "Assets");

        _glowTex = TextureFactory.SoftCircle(64);
    }

    private Texture2D? LoadTexture(string subfolder, string fileName)
    {
        string key = $"{subfolder}/{fileName}";
        if (_textureCache.TryGetValue(key, out var cached)) return cached;

        Texture2D? loaded = null;
        string path = Path.Combine(_assetsRootDir, subfolder, fileName);
        if (!File.Exists(path))
        {
            string devPath = Path.Combine(Directory.GetCurrentDirectory(), "src", "GarudaKapak.Core", "Assets", subfolder, fileName);
            if (File.Exists(devPath)) path = devPath;
        }

        if (File.Exists(path))
        {
            try { loaded = Texture2D.LoadPng(path); }
            catch { loaded = null; }
        }

        _textureCache[key] = loaded;
        return loaded;
    }

    private SpriteAtlasManifest? LoadManifest(string subfolder, string pngFileName)
    {
        string jsonName = Path.ChangeExtension(pngFileName, ".manifest.json");
        string key = $"{subfolder}/{jsonName}";
        if (_manifestCache.TryGetValue(key, out var cached)) return cached;

        string path = Path.Combine(_assetsRootDir, subfolder, jsonName);
        if (!File.Exists(path))
        {
            string devPath = Path.Combine(Directory.GetCurrentDirectory(), "src", "GarudaKapak.Core", "Assets", subfolder, jsonName);
            if (File.Exists(devPath)) path = devPath;
        }

        var loaded = SpriteAtlasManifest.TryLoad(path);
        _manifestCache[key] = loaded;
        return loaded;
    }

    private static float GetManifestBottomMargin(SpriteAtlasManifest manifest)
        => manifest.CellHeight switch
        {
            >= 250 => 24f,
            >= 220 => 21f,
            _ => 18f
        };

    private void DrawGroundShadow(SpriteBatch batch, float cx, float cy, float radiusX)
    {
        float rx = radiusX * 1.15f;
        float ry = radiusX * 0.34f;
        batch.DrawStretched(new TextureRegion(_glowTex), new Vector2(cx - rx, cy - ry), new Vector2(rx * 2f, ry * 2f),
            new Color(5, 3, 10, 185));
    }

    private static TextureRegion SliceStrip(Texture2D strip, int frameIndex, int frameCount = 4)
    {
        int fw = strip.Width / frameCount;
        int idx = Math.Clamp(frameIndex, 0, frameCount - 1);
        return new TextureRegion(strip, new RectI(idx * fw, 0, fw, strip.Height));
    }

    private static string HeroCombatStripFile(HeroId id) => id switch
    {
        HeroId.JoniStm => "hero_joni.png",
        HeroId.WiroSableng => "hero_wiro.png",
        HeroId.Gaban => "hero_gaban.png",
        HeroId.Surti => "hero_surti.png",
        _ => "hero_habib.png"
    };

    private static string HeroRunStripFile(HeroId id) => id switch
    {
        HeroId.JoniStm => "hero_joni_run.png",
        HeroId.WiroSableng => "hero_wiro_run.png",
        HeroId.Gaban => "hero_gaban_run.png",
        HeroId.Surti => "hero_surti_run.png",
        _ => "hero_habib_run.png"
    };

    private static (string File, int Frame) MapSeatedRiderSprite(HeroId id, bool attacking) => id switch
    {
        HeroId.JoniStm => attacking ? ("heroes_mounted_b.png", 3) : ("heroes_mounted_a.png", 0),
        HeroId.WiroSableng => attacking ? ("heroes_mounted_b.png", 2) : ("heroes_mounted_a.png", 1),
        HeroId.Gaban => ("heroes_mounted_a.png", 2),
        HeroId.Surti => ("heroes_mounted_a.png", 3),
        _ => attacking ? ("heroes_mounted_b.png", 1) : ("heroes_mounted_b.png", 0)
    };

    // Per-hero base human scale (reference height ~94px logical) + manifest 6-frame run scale + attack wide-frame compensation
    private static float GetHeroBaseScale(HeroId id, bool useRunStrip, int frameIndex, bool hasRunManifest = false)
    {
        if (useRunStrip && hasRunManifest)
        {
            return id switch
            {
                HeroId.JoniStm => 0.48f,
                HeroId.Surti => 0.45f,
                _ => 0.47f
            };
        }

        float baseScale = id switch
        {
            HeroId.JoniStm => 0.75f,
            HeroId.Surti => 0.70f,
            _ => 0.73f
        };
        if (useRunStrip) return baseScale * 1.02f;

        // Compensate wide horizontal weapon slash frames so heroes never shrink vertically mid-swing!
        if (frameIndex == 2)
        {
            return baseScale * id switch
            {
                HeroId.WiroSableng => 1.32f,
                HeroId.Gaban => 1.24f,
                HeroId.Surti => 1.15f,
                HeroId.HabibSorban => 1.12f,
                _ => 1.02f
            };
        }
        return baseScale;
    }

    // Unified 6-frame sprite-gen Mounted Hero + Mount Atlases (anatomically seated rider + full galloping/flying mount!)
    private static bool TryGetUnifiedMountedAtlas(HeroId heroId, MountId mountId, out string fileName, out float scale, out float bottomMargin, out float hoverY, out float shadowR)
    {
        switch ((heroId, mountId))
        {
            case (HeroId.WiroSableng, MountId.KudaSandelwood):
                fileName = "mounted_wiro_kuda.png"; scale = 0.78f; bottomMargin = 24f; hoverY = 0f; shadowR = 46f; return true;
            case (HeroId.WiroSableng, MountId.GarudaMuda):
                fileName = "mounted_wiro_garuda.png"; scale = 0.86f; bottomMargin = 37f; hoverY = 26f; shadowR = 42f; return true;
            case (HeroId.JoniStm, MountId.KomodoTempur):
                fileName = "mounted_joni_komodo.png"; scale = 0.82f; bottomMargin = 18f; hoverY = 0f; shadowR = 54f; return true;
            case (HeroId.JoniStm, MountId.KerbauRaksasa):
                fileName = "mounted_joni_kerbau.png"; scale = 0.86f; bottomMargin = 21f; hoverY = 0f; shadowR = 50f; return true;
            case (HeroId.Surti, MountId.KudaSandelwood):
                fileName = "mounted_surti_kuda.png"; scale = 0.78f; bottomMargin = 24f; hoverY = 0f; shadowR = 46f; return true;
            case (HeroId.HabibSorban, MountId.HarimauJawaMistis):
                fileName = "mounted_habib_harimau.png"; scale = 0.82f; bottomMargin = 21f; hoverY = 0f; shadowR = 48f; return true;
            case (HeroId.Gaban, MountId.NagaLautSelatan):
                fileName = "mounted_gaban_naga.png"; scale = 0.90f; bottomMargin = 33f; hoverY = 22f; shadowR = 50f; return true;
            default:
                fileName = ""; scale = 0f; bottomMargin = 0f; hoverY = 0f; shadowR = 38f; return false;
        }
    }

    // Dedicated 2-row sprite-gen Enemy Atlases (walk/ride 6f + attack 4f) calibrated to real pixel sizes!
    private static bool TryGetAnimatedEnemyAtlas(EnemyId id, bool isBoss, bool isAttacking, out string fileName, out float scale, out float bottomMargin)
    {
        float bossBoost = isBoss ? 1.15f : 1.0f;
        switch (id)
        {
            case EnemyId.GengMotor:
                fileName = "enemy_gengmotor.png";
                scale = 0.70f * bossBoost;
                bottomMargin = 21f;
                return true;
            case EnemyId.Preman:
                fileName = "enemy_preman.png";
                scale = (isAttacking ? 0.64f : 0.54f) * bossBoost;
                bottomMargin = 21f;
                return true;
            case EnemyId.Mafia:
            case EnemyId.Koruptor:
                fileName = "enemy_mafia.png";
                scale = (isAttacking ? 0.62f : 0.55f) * bossBoost;
                bottomMargin = 21f;
                return true;
            case EnemyId.Pocong:
                fileName = "enemy_pocong.png";
                scale = 0.58f * bossBoost;
                bottomMargin = 21f;
                return true;
            case EnemyId.Genderuwo:
                fileName = "enemy_genderuwo.png";
                scale = (isAttacking ? 0.80f : 0.76f) * bossBoost;
                bottomMargin = 24f;
                return true;
            default:
                fileName = "";
                scale = 0f;
                bottomMargin = 0f;
                return false;
        }
    }

    // Exact per-mount calibration: imposing realistic scale + snug seated saddle anchor!
    private static MountRigSpec GetMountRig(MountId id, int frame = 0) => id switch
    {
        MountId.KudaSandelwood    => new(MountScale: 0.96f, SaddleOffsetX: -5f,  SaddleOffsetY: 36f, RiderScale: 0.60f, BaseHoverY: 0f,  ShadowRadius: 38f),
        MountId.KerbauRaksasa     => new(MountScale: 1.06f, SaddleOffsetX: -12f, SaddleOffsetY: 52f, RiderScale: 0.60f, BaseHoverY: 0f,  ShadowRadius: 42f),
        MountId.KomodoTempur      => new(MountScale: 0.98f, SaddleOffsetX: 4f,   SaddleOffsetY: 32f, RiderScale: 0.60f, BaseHoverY: 0f,  ShadowRadius: 44f),
        MountId.GarudaMuda        => frame == 1
                                     ? new(MountScale: 1.04f, SaddleOffsetX: -5f, SaddleOffsetY: 66f, RiderScale: 0.58f, BaseHoverY: 18f, ShadowRadius: 36f)
                                     : new(MountScale: 1.04f, SaddleOffsetX: -6f, SaddleOffsetY: 30f, RiderScale: 0.58f, BaseHoverY: 18f, ShadowRadius: 36f),
        MountId.HarimauJawaMistis => new(MountScale: 0.96f, SaddleOffsetX: -6f,  SaddleOffsetY: 36f, RiderScale: 0.60f, BaseHoverY: 0f,  ShadowRadius: 40f),
        MountId.NagaLautSelatan   => frame == 3
                                     ? new(MountScale: 1.06f, SaddleOffsetX: 2f,  SaddleOffsetY: 42f, RiderScale: 0.58f, BaseHoverY: 16f, ShadowRadius: 42f)
                                     : new(MountScale: 1.06f, SaddleOffsetX: 10f, SaddleOffsetY: 36f, RiderScale: 0.58f, BaseHoverY: 16f, ShadowRadius: 42f),
        _                         => new(MountScale: 0.96f, SaddleOffsetX: -5f,  SaddleOffsetY: 34f, RiderScale: 0.60f, BaseHoverY: 0f,  ShadowRadius: 36f)
    };

    // Realistic per-enemy scale calibrated against actual opaque sprite pixel heights (Hero ≈ 95px logical)!
    private static float GetEnemyVisualScale(EnemyId id, bool isBoss, int bossPhase, float entityScale)
    {
        if (id == EnemyId.MaharajaKalaNaga)
        {
            return bossPhase switch
            {
                1 => 0.78f,
                2 => 0.96f,
                _ => 1.06f
            };
        }

        // Boss multiplier on regular archetypes stays tasteful (+18%) instead of absurdly huge
        float bossBoost = isBoss ? 1.16f : 1.0f;

        float calibrated = id switch
        {
            // Motorcycle + Biker: wide silhouette needs ~1.22f so motorcycle & rider tower realistically over standing heroes!
            EnemyId.GengMotor         => 1.22f,
            EnemyId.Preman            => 0.78f,
            EnemyId.Mafia             => 0.80f,
            EnemyId.Koruptor          => 0.86f,
            EnemyId.BandarNarkoba     => 0.80f,
            EnemyId.Teroris           => 0.80f,
            EnemyId.Hacker            => 0.84f,

            EnemyId.Pocong            => 0.80f,
            EnemyId.Kuntilanak        => 0.84f,
            EnemyId.WeweGombel        => 0.84f,
            EnemyId.Palasik           => 0.82f,
            EnemyId.Leak              => 0.86f,
            EnemyId.Banaspati         => 0.88f,
            EnemyId.Genderuwo         => 1.14f, // Towering giant banyan demon!

            EnemyId.OrangBunian       => 0.80f,
            EnemyId.SilumanBuaya      => 1.02f, // Hulking crocodile guardian!
            EnemyId.HarimauJadiJadian => 1.00f, // Large ferocious weretiger!
            EnemyId.GarudaHitam       => 1.08f, // Imposing winged Garuda shadow!
            EnemyId.NagaJawa          => 1.12f, // Giant crowned serpent!
            _                         => 0.80f * entityScale
        };

        return calibrated * bossBoost;
    }

    private static (string File, int Frame) MapEnemySprite(EnemyId id, bool attacking) => id switch
    {
        EnemyId.Preman => ("enemy_urban.png", attacking ? 1 : 0),
        EnemyId.GengMotor => ("enemy_urban.png", 2),
        EnemyId.Mafia or EnemyId.Koruptor => ("enemy_urban.png", 3),

        EnemyId.Pocong => ("enemy_gaib.png", 0),
        EnemyId.Kuntilanak => ("enemy_gaib.png", 1),
        EnemyId.Genderuwo => ("enemy_gaib.png", 2),
        EnemyId.Leak or EnemyId.Banaspati => ("enemy_gaib.png", 3),

        EnemyId.GarudaHitam => ("enemy_mythic.png", 0),
        EnemyId.NagaJawa => ("enemy_mythic.png", 1),
        EnemyId.SilumanBuaya => ("enemy_mythic.png", 2),
        EnemyId.HarimauJadiJadian => ("enemy_mythic.png", 3),

        EnemyId.Hacker => ("enemy_extra.png", 0),
        EnemyId.Teroris or EnemyId.BandarNarkoba => ("enemy_extra.png", 1),
        EnemyId.WeweGombel or EnemyId.Palasik => ("enemy_extra.png", 2),
        EnemyId.OrangBunian => ("enemy_extra.png", 3),

        _ => ("boss_kalanaga.png", 0)
    };

    private static (string File, int Frame) MapMountSprite(MountId id, int animFrame) => id switch
    {
        MountId.KudaSandelwood => ("mounts_land.png", 0),
        MountId.KerbauRaksasa => ("mounts_land.png", 1),
        MountId.KomodoTempur => ("mounts_land.png", 2),
        MountId.HarimauJawaMistis => ("mounts_land.png", 3),
        MountId.GarudaMuda => ("mounts_sky.png", animFrame % 2),
        MountId.NagaLautSelatan => ("mounts_sky.png", 2 + (animFrame % 2)),
        _ => ("mounts_land.png", 0)
    };

    public void RenderCombatFrame(SpriteBatch batch, Texture2D target, CombatSimulation sim, float timeSec)
    {
        int w = target.Width;
        int h = target.Height;
        float uiScale = w / 640f;
        float shakeX = sim.ShakeTimer > 0f ? MathF.Sin(timeSec * 68f) * sim.ShakeStrength : 0f;
        float shakeY = sim.ShakeTimer > 0f ? MathF.Cos(timeSec * 57f) * sim.ShakeStrength * 0.7f : 0f;
        float camX = sim.CameraX + shakeX;

        batch.Begin(target, Matrix3x2.Identity, BlendMode.Alpha, SpriteSortMode.Deferred);

        // 1. Seamless Loopable Painted Stage Backdrop (Parallax 0.24x — ZERO visible boundary!)
        DrawSeamlessBackdrop(batch, w, h, uiScale, sim.CurrentStage, camX);

        // 2. Seamless Loopable Painted 2.5D Road (1.0x scrolling — ZERO visible boundary!)
        DrawSeamlessRoad(batch, w, h, uiScale, sim.CurrentStage, camX);

        // 3. Volcanic Meteor Telegraph Rings (Kala Naga Phase 3)
        for (int i = 0; i < sim.MeteorHazards.Count; i++)
        {
            var m = sim.MeteorHazards[i];
            float sx = (m.TargetX - camX) * uiScale;
            float sy = (m.TargetZ + shakeY) * uiScale;
            float rad = m.Radius * uiScale;
            if (!m.Impacted)
            {
                float pulse = 0.55f + 0.45f * MathF.Sin(timeSec * 20f);
                batch.FillCircle(new Vector2(sx, sy), rad * 0.88f, new Color(230, 57, 70, (int)(92 * pulse)));
                batch.DrawCircle(new Vector2(sx, sy), rad, Color.FromHex("#FDE047"));
                batch.DrawCircle(new Vector2(sx, sy), rad * pulse, Color.FromHex("#F97316"));
            }
            else
            {
                int alpha = (int)(Math.Clamp(m.AftermathTimer / 0.45f, 0f, 1f) * 205);
                batch.FillCircle(new Vector2(sx, sy), rad * 1.15f, new Color(249, 115, 22, alpha));
            }
        }

        // 4. Ground Dust & Ash Puffs
        for (int i = 0; i < sim.DustPuffs.Count; i++)
        {
            var d = sim.DustPuffs[i];
            float a = Math.Clamp(d.Life / d.MaxLife, 0f, 1f);
            float sx = (d.X - camX) * uiScale;
            float sy = (d.Z - d.Y + shakeY) * uiScale;
            batch.FillCircle(new Vector2(sx, sy), d.Size * uiScale,
                new Color(d.Color.R, d.Color.G, d.Color.B, (byte)(a * d.Color.A)));
        }

        // 5. Real Hero 6-Frame Run-Sprite Tinted Dash Afterimages!
        for (int i = 0; i < sim.Afterimages.Count; i++)
        {
            var af = sim.Afterimages[i];
            float alpha = Math.Clamp(af.Life / af.MaxLife, 0f, 1f);
            string runFile = HeroRunStripFile(af.HeroId);
            var tex = LoadTexture("Sprites", runFile) ?? LoadTexture("Sprites", HeroCombatStripFile(af.HeroId));
            if (tex == null) continue;
            var manifest = LoadManifest("Sprites", runFile);
            TextureRegion reg;
            Vector2 origin;
            float spScale;
            if (manifest != null)
            {
                reg = manifest.GetRegion(tex, "walk", af.FrameIndex / 10f);
                origin = new Vector2(reg.Source.Width * 0.5f, reg.Source.Height - GetManifestBottomMargin(manifest));
                spScale = GetHeroBaseScale(af.HeroId, true, af.FrameIndex, hasRunManifest: true) * uiScale;
            }
            else
            {
                reg = SliceStrip(tex, af.FrameIndex % 4);
                origin = new Vector2(reg.Source.Width * 0.5f, reg.Source.Height - 4f);
                spScale = GetHeroBaseScale(af.HeroId, true, af.FrameIndex) * uiScale;
            }
            var pos = new Vector2((af.X - camX) * uiScale, (af.Z - af.Y + shakeY) * uiScale);
            var fx = af.Facing < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            batch.Draw(reg, pos, new Color(af.Tint.R, af.Tint.G, af.Tint.B, (byte)(alpha * 145)),
                0.08f * af.Facing, origin, new Vector2(spScale * 1.04f, spScale * 0.96f), fx, 0f);
        }

        // 6. Z-Sort ALL NPCs, Props, Pickups, Mounts, Enemies, Bosses, and Heroes!
        _sortBuffer.Clear();
        for (int i = 0; i < sim.NpcEntities.Count; i++)
        {
            var e = sim.NpcEntities[i];
            if (sim.World.IsAlive(e)) _sortBuffer.Add(new(sim.World.Get<Transform25D>(e).Z, 5, e));
        }
        for (int i = 0; i < sim.PropEntities.Count; i++)
        {
            var e = sim.PropEntities[i];
            if (sim.World.IsAlive(e)) _sortBuffer.Add(new(sim.World.Get<Transform25D>(e).Z, 0, e));
        }
        for (int i = 0; i < sim.PickupEntities.Count; i++)
        {
            var e = sim.PickupEntities[i];
            if (sim.World.IsAlive(e)) _sortBuffer.Add(new(sim.World.Get<Transform25D>(e).Z, 1, e));
        }
        for (int i = 0; i < sim.MountEntities.Count; i++)
        {
            var e = sim.MountEntities[i];
            if (sim.World.IsAlive(e) && sim.World.Get<MountComponent>(e).Rider == Entity.Null)
                _sortBuffer.Add(new(sim.World.Get<Transform25D>(e).Z, 2, e));
        }
        for (int i = 0; i < sim.EnemyEntities.Count; i++)
        {
            var e = sim.EnemyEntities[i];
            if (sim.World.IsAlive(e)) _sortBuffer.Add(new(sim.World.Get<Transform25D>(e).Z, 3, e));
        }
        for (int i = 0; i < sim.HeroEntities.Count; i++)
        {
            var e = sim.HeroEntities[i];
            if (sim.World.IsAlive(e)) _sortBuffer.Add(new(sim.World.Get<Transform25D>(e).Z, 4, e));
        }
        _sortBuffer.Sort(static (a, b) => a.SortZ.CompareTo(b.SortZ));

        for (int i = 0; i < _sortBuffer.Count; i++)
        {
            var item = _sortBuffer[i];
            switch (item.Kind)
            {
                case 0: DrawProp(batch, sim, item.Entity, camX, shakeY, uiScale); break;
                case 1: DrawPickup(batch, sim, item.Entity, camX, shakeY, uiScale); break;
                case 2: DrawMount(batch, sim, item.Entity, camX, shakeY, uiScale, timeSec); break;
                case 3: DrawEnemy(batch, sim, item.Entity, camX, shakeY, uiScale, timeSec); break;
                case 4: DrawHero(batch, sim, item.Entity, camX, shakeY, uiScale, timeSec); break;
                case 5: DrawNpc(batch, sim, item.Entity, camX, shakeY, uiScale); break;
            }
        }

        // 7. Falling Volcanic Meteors in air
        for (int i = 0; i < sim.MeteorHazards.Count; i++)
        {
            var m = sim.MeteorHazards[i];
            if (m.Impacted) continue;
            float sx = (m.TargetX - camX + m.CurrentY * 0.18f) * uiScale;
            float sy = (m.TargetZ - m.CurrentY + shakeY) * uiScale;
            batch.FillTriangle(new Vector2(sx - 10 * uiScale, sy), new Vector2(sx + 10 * uiScale, sy),
                new Vector2(sx + 24 * uiScale, sy - 58 * uiScale), new Color(249, 115, 22, 210));
            batch.FillCircle(new Vector2(sx, sy), 14f * uiScale, Color.FromHex("#EA580C"));
            batch.FillCircle(new Vector2(sx, sy), 8f * uiScale, Color.FromHex("#FEF08A"));
        }

        // 8. Projectiles
        for (int i = 0; i < sim.ProjectileEntities.Count; i++)
        {
            var pe = sim.ProjectileEntities[i];
            if (!sim.World.IsAlive(pe)) continue;
            DrawProjectile(batch, sim, pe, camX, shakeY, uiScale, timeSec);
        }

        batch.End();

        // 9. Additive VFX & Dynamic Weather Pass
        batch.Begin(target, Matrix3x2.Identity, BlendMode.Additive, SpriteSortMode.Deferred);
        DrawAdditiveVfx(batch, sim, camX, shakeY, uiScale, timeSec);
        DrawDynamicWeather(batch, w, h, uiScale, sim.CurrentStage.Weather, camX, timeSec);
        batch.End();

        // 10. Crisp Screen-Space HUD Popups, Lightning Flash & Wayang Cut-In
        batch.Begin(target, Matrix3x2.Identity, BlendMode.Alpha, SpriteSortMode.Deferred);
        DrawDamagePopups(batch, sim, camX, shakeY, uiScale);

        if (sim.LightningFlashAlpha > 0.01f)
            batch.FillRect(new Rect(0, 0, w, h), new Color(210, 230, 255, (int)(sim.LightningFlashAlpha * 165)));

        if (sim.ScreenFlashAlpha > 0.01f)
            batch.FillRect(new Rect(0, 0, w, h), new Color(sim.ScreenFlashColor.R, sim.ScreenFlashColor.G, sim.ScreenFlashColor.B, (byte)(sim.ScreenFlashAlpha * 145)));

        if (sim.WayangCutInTimer > 0.01f)
            DrawWayangUltimateCutIn(batch, w, h, uiScale, sim, timeSec);

        if (!sim.WaveLocked && !sim.StageCompleted && sim.CountAliveEnemies() == 0 && sim.Mode is GameModeKind.StoryCampaign or GameModeKind.NewGamePlus)
        {
            if (MathF.Sin(timeSec * 8f) > -0.2f)
            {
                float pulseX = w - 122f * uiScale + MathF.Sin(timeSec * 10f) * 8f;
                batch.FillRect(new Rect(pulseX - 8, 92 * uiScale, 92 * uiScale, 28 * uiScale), new Color(11, 9, 14, 210));
                batch.DrawRect(new Rect(pulseX - 8, 92 * uiScale, 92 * uiScale, 28 * uiScale), Color.FromHex("#F2B705"));
                batch.DrawStringShadowed(BitmapFont.Default, "MAJU >>", new Vector2(pulseX + 2, 100 * uiScale), Color.FromHex("#F2B705"), 1.25f * uiScale);
            }
        }
        batch.End();
    }

    public void RenderSideScrollingCredits(SpriteBatch batch, Texture2D target, float creditsTime)
    {
        int w = target.Width;
        int h = target.Height;
        float uiScale = w / 640f;
        float horizonY = h * 0.56f;

        batch.Begin(target, Matrix3x2.Identity, BlendMode.Alpha, SpriteSortMode.Deferred);

        // Smooth seamless scrolling panoramas + silky 2-second alpha crossfade between Nusantara regions!
        (string Bg, string Road)[] vistas =
        [
            ("bg_jakarta.png", "road_jakarta.png"),
            ("bg_jungle.png", "road_nature.png"),
            ("bg_borobudur.png", "road_temple.png"),
            ("bg_ocean.png", "road_temple.png")
        ];

        const float vistaDur = 9.0f;
        const float fadeDur = 2.0f;
        int vistaIdx = ((int)(creditsTime / vistaDur)) % vistas.Length;
        int nextIdx = (vistaIdx + 1) % vistas.Length;
        float localT = creditsTime % vistaDur;
        float fadeT = localT > (vistaDur - fadeDur) ? (localT - (vistaDur - fadeDur)) / fadeDur : 0f;

        float bgTileW = w * 1.35f;
        float roadTileW = w * 1.35f;
        float bgScroll = (creditsTime * 52f) % bgTileW;
        float roadScroll = (creditsTime * 138f) % roadTileW;

        DrawTiledLayer(batch, LoadTexture("Backdrops", vistas[vistaIdx].Bg), bgScroll, bgTileW, 0, horizonY + 12, Color.White);
        DrawTiledLayer(batch, LoadTexture("Roads", vistas[vistaIdx].Road), roadScroll, roadTileW, horizonY, h - horizonY, Color.White);

        if (fadeT > 0.005f)
        {
            byte a = (byte)(Math.Clamp(fadeT, 0f, 1f) * 255);
            var blendCol = new Color((byte)255, (byte)255, (byte)255, a);
            DrawTiledLayer(batch, LoadTexture("Backdrops", vistas[nextIdx].Bg), bgScroll, bgTileW, 0, horizonY + 12, blendCol);
            DrawTiledLayer(batch, LoadTexture("Roads", vistas[nextIdx].Road), roadScroll, roadTileW, horizonY, h - horizonY, blendCol);
        }

        // Soft feathered horizon mist seam blend
        DrawHorizonSoftBlend(batch, w, horizonY, new Color(18, 14, 24), uiScale);

        // Parade of ALL 5 HEROES: Seated astride their mounts (with exact saddle anchors!) + Gaban running smoothly with 4-frame run cycle!
        HeroId[] paradeHeroes = [HeroId.JoniStm, HeroId.WiroSableng, HeroId.Gaban, HeroId.Surti, HeroId.HabibSorban];
        MountId[] paradeMounts = [MountId.KomodoTempur, MountId.GarudaMuda, MountId.None, MountId.KudaSandelwood, MountId.HarimauJawaMistis];
        for (int i = 0; i < paradeHeroes.Length; i++)
        {
            float hx = (84f + i * 118f + MathF.Sin(creditsTime * 1.2f + i) * 10f) * uiScale;
            float hz = (272f + (i % 2 == 0 ? 16f : 6f)) * uiScale;
            bool mounted = paradeMounts[i] != MountId.None;

            if (mounted)
            {
                DrawMountedHeroAndMount(batch, paradeHeroes[i], paradeMounts[i], hx, hz, 0f, 1,
                    creditsTime + i * 0.45f, isMoving: true, isAttacking: false, hitFlash: false, uiScale);
            }
            else
            {
                DrawGroundShadow(batch, hx, hz + 2, 22f * uiScale);
                string runFile = HeroRunStripFile(paradeHeroes[i]);
                var runTex = LoadTexture("Sprites", runFile) ?? LoadTexture("Sprites", HeroCombatStripFile(paradeHeroes[i]));
                var runManifest = LoadManifest("Sprites", runFile);
                if (runTex != null)
                {
                    var hPose = KeyframeAnimator.EvaluateHero(FighterAction.Walk, creditsTime + i * 0.5f, 0f, 0f, 1);
                    TextureRegion reg;
                    Vector2 origin;
                    float sc;
                    if (runManifest != null)
                    {
                        reg = runManifest.GetRegion(runTex, "walk", creditsTime + i * 0.5f);
                        origin = new Vector2(reg.Source.Width * 0.5f, reg.Source.Height - GetManifestBottomMargin(runManifest));
                        sc = GetHeroBaseScale(paradeHeroes[i], true, hPose.FrameIndex, hasRunManifest: true) * uiScale;
                    }
                    else
                    {
                        reg = SliceStrip(runTex, hPose.FrameIndex % 4);
                        origin = new Vector2(reg.Source.Width * 0.5f, reg.Source.Height - 4f);
                        sc = GetHeroBaseScale(paradeHeroes[i], true, hPose.FrameIndex) * uiScale;
                    }
                    batch.Draw(reg, new Vector2(hx, hz + hPose.OffsetY * uiScale), Color.White, hPose.Rotation,
                        origin, new Vector2(sc * hPose.ScaleX, sc * hPose.ScaleY), SpriteEffects.None, 0f);
                }
            }
        }

        // Cinematic Letterbox Frame + Side-Scrolling Credit Cards
        batch.FillRect(new Rect(0, 0, w, 54 * uiScale), new Color(11, 9, 14, 232));
        batch.FillRect(new Rect(0, 53 * uiScale, w, 2.5f), Color.FromHex("#F2B705"));
        batch.FillRect(new Rect(0, h - 54 * uiScale, w, 54 * uiScale), new Color(11, 9, 14, 236));
        batch.FillRect(new Rect(0, h - 54 * uiScale, w, 2.5f), Color.FromHex("#F2B705"));

        batch.DrawStringShadowed(BitmapFont.Default, "GARUDA KAPAK: LEGENDA NUSANTARA", new Vector2(22, 12 * uiScale), Color.FromHex("#F2B705"), 1.35f * uiScale);
        batch.DrawStringShadowed(BitmapFont.Default, "SYUBADUBIN STUDIOS  |  ARIANA MISCHA FADHILA", new Vector2(22, 31 * uiScale), Color.FromHex("#F6EFE2"), 1.05f * uiScale);

        var entries = StoryCatalog.SideScrollingCredits;
        float spacing = 465f * uiScale;
        float totalSpan = entries.Length * spacing + w;
        float scrollOffset = (creditsTime * 82f * uiScale) % totalSpan;

        for (int i = 0; i < entries.Length; i++)
        {
            float cardX = w - scrollOffset + i * spacing;
            if (cardX < -460f * uiScale || cardX > w + 40f) continue;

            var c = entries[i];
            string roleTxt = ToAsciiBitmapText(Localization.T(c.Role));
            string nameTxt = ToAsciiBitmapText(c.Name);
            string noteTxt = ToAsciiBitmapText(Localization.T(c.Note));
            int maxChars = Math.Max(roleTxt.Length, Math.Max(nameTxt.Length + 4, noteTxt.Length));
            float cw = MathF.Max(395f, maxChars * 7.2f + 34f) * uiScale;
            float ch = 68f * uiScale;
            float cy = 66f * uiScale;
            batch.FillRect(new Rect(cardX, cy, cw, ch), new Color(15, 11, 24, 215));
            batch.DrawRect(new Rect(cardX, cy, cw, ch), c.Accent);
            batch.FillRect(new Rect(cardX, cy, 5 * uiScale, ch), c.Accent);
            batch.DrawStringShadowed(BitmapFont.Default, roleTxt, new Vector2(cardX + 14 * uiScale, cy + 9 * uiScale), c.Accent, 0.95f * uiScale);
            batch.DrawStringShadowed(BitmapFont.Default, nameTxt, new Vector2(cardX + 14 * uiScale, cy + 26 * uiScale), Color.FromHex("#F6EFE2"), 1.25f * uiScale);
            batch.DrawStringShadowed(BitmapFont.Default, noteTxt, new Vector2(cardX + 14 * uiScale, cy + 48 * uiScale), Color.FromHex("#CBD5E1"), 0.85f * uiScale);
        }

        string ticker = "   ::  DIBUAT OLEH ARIANA MISCHA FADHILA DARI SYUBADUBIN STUDIOS  ::  CREATED BY ARIANA MISCHA FADHILA OF SYUBADUBIN STUDIOS  ::  .NET 10 + AVALONIA UI + BLITZ.NET  ::  ";
        float tickerW = ticker.Length * 8.5f * uiScale;
        float txPos = -((creditsTime * 75f * uiScale) % tickerW);
        batch.DrawStringShadowed(BitmapFont.Default, ticker, new Vector2(txPos, h - 32 * uiScale), Color.FromHex("#F2B705"), 1.1f * uiScale);
        batch.DrawStringShadowed(BitmapFont.Default, ticker, new Vector2(txPos + tickerW, h - 32 * uiScale), Color.FromHex("#F2B705"), 1.1f * uiScale);

        batch.End();
    }

    private static string ToAsciiBitmapText(string s)
        => s.Replace('\u2014', '-').Replace('\u2013', '-').Replace('\u00B7', '|').Replace('\u2022', '*');

    private static void DrawTiledLayer(SpriteBatch batch, Texture2D? tex, float scrollPx, float tileW, float y, float height, Color tint)
    {
        if (tex == null) return;
        float wrapped = ((scrollPx % tileW) + tileW) % tileW;
        var reg = new TextureRegion(tex);
        batch.DrawStretched(reg, new Vector2(-wrapped, y), new Vector2(tileW, height), tint);
        batch.DrawStretched(reg, new Vector2(tileW - wrapped, y), new Vector2(tileW, height), tint);
    }

    private static void DrawHorizonSoftBlend(SpriteBatch batch, int w, float horizonY, Color haze, float uiScale)
    {
        // Multi-band feathered mist smoothing the background-to-sidewalk horizon line
        batch.FillRect(new Rect(0, horizonY - 18 * uiScale, w, 10 * uiScale), new Color(haze.R, haze.G, haze.B, (byte)22));
        batch.FillRect(new Rect(0, horizonY - 8 * uiScale, w, 10 * uiScale), new Color(haze.R, haze.G, haze.B, (byte)55));
        batch.FillRect(new Rect(0, horizonY + 1 * uiScale, w, 5 * uiScale), new Color(haze.R, haze.G, haze.B, (byte)32));
    }

    private void DrawSeamlessBackdrop(SpriteBatch batch, int w, int h, float uiScale, StageDef stage, float camX)
    {
        float horizonY = (CombatSimulation.GroundMinZ - 14f) * uiScale;
        var bg = LoadTexture("Backdrops", stage.BackdropAsset);
        if (bg != null)
        {
            // Organic Efros-Freeman seamless panorama — zero seam, zero mirror symmetry!
            float tileW = w * 1.35f;
            DrawTiledLayer(batch, bg, camX * 0.24f * uiScale, tileW, 0, horizonY + 14 * uiScale, Color.White);
        }
        else
        {
            batch.FillRect(new Rect(0, 0, w, horizonY + 14 * uiScale), Color.FromHex("#171321"));
        }
    }

    private void DrawSeamlessRoad(SpriteBatch batch, int w, int h, float uiScale, StageDef stage, float camX)
    {
        float topY = (CombatSimulation.GroundMinZ - 14f) * uiScale;
        float roadH = h - topY;
        var road = LoadTexture("Roads", stage.RoadAsset);
        if (road != null)
        {
            float tileW = w * 1.35f;
            DrawTiledLayer(batch, road, camX * uiScale, tileW, topY, roadH, Color.White);
        }
        else
        {
            batch.FillRect(new Rect(0, topY, w, roadH), stage.GroundTopColor);
        }

        DrawHorizonSoftBlend(batch, w, topY, stage.AmbientLight, uiScale);
    }

    private void DrawMountedHeroAndMount(SpriteBatch batch, HeroId heroId, MountId mountId, float sx, float sy, float y, int facing, float animTime, bool isMoving, bool isAttacking, bool hitFlash, float uiScale)
    {
        Color tint = hitFlash ? new Color(255, 190, 190, 255) : Color.White;

        // 1. Prefer 100% Unified 6-Frame sprite-gen Mounted Hero Atlas (anatomical straddle + full galloping/flying mount!)
        if (TryGetUnifiedMountedAtlas(heroId, mountId, out string unifiedFile, out float uScale, out float uBotMargin, out float uHoverY, out float uShadowR))
        {
            var uTex = LoadTexture("Sprites", unifiedFile);
            var uManifest = LoadManifest("Sprites", unifiedFile);
            if (uTex != null && uManifest != null)
            {
                bool aerial = mountId is MountId.GarudaMuda or MountId.NagaLautSelatan;
                float hoverWave = aerial ? MathF.Sin(animTime * 4.5f) * 5.0f : 0f;
                float totalAlt = y + uHoverY + MathF.Max(0f, -hoverWave);
                float shScale = Math.Clamp(1f - totalAlt / 220f, 0.45f, 1f);
                DrawGroundShadow(batch, sx, sy + 2, uShadowR * shScale * uiScale);

                // Freeze softly on contact pose when standing completely idle on ground; gallop/fly full speed when moving or aerial!
                float sampleTime = (isMoving || aerial) ? animTime : 0.12f;
                var reg = uManifest.GetRegion(uTex, "ride", sampleTime);
                var origin = new Vector2(reg.Source.Width * 0.5f, reg.Source.Height - uBotMargin);
                var fx = facing < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
                float sc = uScale * uiScale;
                float lungeX = isAttacking ? 8f * facing * uiScale : 0f;
                float rot = isAttacking ? 0.08f * facing : (aerial ? MathF.Cos(animTime * 4.5f) * 0.025f * facing : 0f);
                float gyUnified = sy - (y + uHoverY) * uiScale + hoverWave * uiScale;

                batch.Draw(reg, new Vector2(sx + lungeX, gyUnified), tint, rot, origin,
                    new Vector2(sc * (isAttacking ? 1.05f : 1f), sc), fx, 0f);
                return;
            }
        }

        // 2. Fallback for arbitrary non-signature Hero x Mount combinations (calibrated seated rider + mount rig)
        var mPose = KeyframeAnimator.EvaluateMount(mountId, animTime, isMoving, facing);
        var (mFile, mFrame) = MapMountSprite(mountId, mPose.FrameIndex);
        var rig = GetMountRig(mountId, mFrame);
        float hover = rig.BaseHoverY * uiScale;
        float gy = sy - y * uiScale - hover;

        // Ground shadow scaled smoothly with aerial altitude
        float totalAltFb = y + rig.BaseHoverY;
        float shadowScale = Math.Clamp(1f - totalAltFb / 220f, 0.45f, 1f);
        DrawGroundShadow(batch, sx, sy + 2, rig.ShadowRadius * shadowScale * uiScale);

        var mTex = LoadTexture("Sprites", mFile);

        // Draw Mount
        if (mTex != null)
        {
            var mReg = SliceStrip(mTex, mFrame);
            var mOrigin = new Vector2(mReg.Source.Width * 0.5f, mReg.Source.Height - 4f);
            var mFx = facing < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            float mSc = rig.MountScale * uiScale;
            batch.Draw(mReg, new Vector2(sx, gy + mPose.OffsetY * uiScale), tint, mPose.Rotation, mOrigin,
                new Vector2(mSc * mPose.ScaleX, mSc * mPose.ScaleY), mFx, 0f);
        }

        // Draw Seated Rider anchored into saddle
        var (rFile, rFrame) = MapSeatedRiderSprite(heroId, isAttacking);
        var rTex = LoadTexture("Sprites", rFile) ?? LoadTexture("Sprites", HeroCombatStripFile(heroId));
        if (rTex != null)
        {
            var rReg = SliceStrip(rTex, rFrame);
            var rOrigin = new Vector2(rReg.Source.Width * 0.5f, rReg.Source.Height * 0.86f);
            var rFx = facing < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            float rSc = rig.RiderScale * uiScale;

            float riderX = sx + rig.SaddleOffsetX * facing * uiScale;
            float riderBob = isMoving ? MathF.Sin(animTime * 18f) * 1.4f * uiScale : 0f;
            float riderY = gy + mPose.OffsetY * uiScale - rig.SaddleOffsetY * uiScale + riderBob;
            float riderRot = mPose.Rotation * 0.65f + (isAttacking ? 0.14f * facing : 0.04f * facing);

            batch.Draw(rReg, new Vector2(riderX, riderY), tint, riderRot, rOrigin,
                new Vector2(rSc * (isAttacking ? 1.12f : 1f), rSc), rFx, 0f);
        }
    }

    private void DrawHero(SpriteBatch batch, CombatSimulation sim, Entity e, float camX, float shakeY, float uiScale, float timeSec)
    {
        ref var tr = ref sim.World.Get<Transform25D>(e);
        ref var hc = ref sim.World.Get<HeroComponent>(e);
        ref var vit = ref sim.World.Get<FighterVitals>(e);
        ref var st = ref sim.World.Get<FighterCombatState>(e);

        float sx = (tr.X - camX) * uiScale;
        float sy = (tr.Z + shakeY) * uiScale;
        float gy = (tr.Z - tr.Y + shakeY) * uiScale;

        bool isMounted = st.MountedEntity != Entity.Null && sim.World.IsAlive(st.MountedEntity);
        if (isMounted)
        {
            ref var mc = ref sim.World.Get<MountComponent>(st.MountedEntity);
            bool moving = st.Action is FighterAction.Walk or FighterAction.Dash;
            bool attacking = st.Action is FighterAction.MountAttack or FighterAction.LightAttack1 or FighterAction.HeavyAttack or FighterAction.Skill1 or FighterAction.Skill2 or FighterAction.Skill3;
            DrawMountedHeroAndMount(batch, hc.HeroId, mc.MountId, sx, sy, tr.Y, tr.Facing, mc.AnimTime,
                moving, attacking, st.HitFlashTimer > 0f, uiScale);

            if (vit.Hp > 0f)
            {
                var rig = GetMountRig(mc.MountId);
                string tag = hc.PlayerSlot == 0 ? "P1" : $"P{hc.PlayerSlot + 1}";
                Color tagCol = hc.PlayerSlot == 0 ? Color.FromHex("#F2B705") : Color.FromHex("#38BDF8");
                batch.DrawStringShadowed(BitmapFont.Default, tag,
                    new Vector2(sx - 8 * uiScale, gy - (rig.BaseHoverY + rig.SaddleOffsetY + 74f) * uiScale), tagCol, 0.95f * uiScale);
            }
            return;
        }

        // Standard on-foot Hero with smooth 6-frame sprite-gen Run Atlas & keyframe combat animations!
        float shadowScale = Math.Clamp(1f - tr.Y / 210f, 0.42f, 1f);
        DrawGroundShadow(batch, sx, sy + 2, 21f * shadowScale * uiScale);

        var pose = KeyframeAnimator.EvaluateHero(st.Action, st.AnimTime, st.ActionTimer, st.ActionDuration, tr.Facing);
        string runFile = HeroRunStripFile(hc.HeroId);
        var runManifest = pose.UseRunStrip ? LoadManifest("Sprites", runFile) : null;
        var tex = pose.UseRunStrip
            ? (LoadTexture("Sprites", runFile) ?? LoadTexture("Sprites", HeroCombatStripFile(hc.HeroId)))
            : LoadTexture("Sprites", HeroCombatStripFile(hc.HeroId));

        Color tint = st.HitFlashTimer > 0f ? new Color(255, 190, 190, 255)
            : st.ParryWindowTimer > 0f ? Color.FromHex("#A7F3D0")
            : Color.White;

        if (tex != null)
        {
            TextureRegion reg;
            Vector2 origin;
            float baseScale;
            if (pose.UseRunStrip && runManifest != null)
            {
                float speedMul = st.Action == FighterAction.Dash ? 1.45f : 1.0f;
                reg = runManifest.GetRegion(tex, "walk", st.AnimTime * speedMul);
                origin = new Vector2(reg.Source.Width * 0.5f, reg.Source.Height - GetManifestBottomMargin(runManifest));
                baseScale = GetHeroBaseScale(hc.HeroId, true, pose.FrameIndex, hasRunManifest: true) * uiScale;
            }
            else
            {
                reg = SliceStrip(tex, pose.FrameIndex % 4);
                origin = new Vector2(reg.Source.Width * 0.5f, reg.Source.Height - 4f);
                baseScale = GetHeroBaseScale(hc.HeroId, pose.UseRunStrip, pose.FrameIndex) * uiScale;
            }

            var fx = tr.Facing < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            var drawPos = new Vector2(sx + pose.OffsetX * uiScale, gy + pose.OffsetY * uiScale);
            batch.Draw(reg, drawPos, tint, pose.Rotation, origin,
                new Vector2(baseScale * pose.ScaleX, baseScale * pose.ScaleY), fx, 0f);
        }

        // Protective Shield / Sacred Parry Aura Ring
        if (vit.Shield > 0f || st.ParryWindowTimer > 0f)
        {
            Color aura = st.ParryWindowTimer > 0f ? Color.FromHex("#10B981") : Color.FromHex("#38BDF8");
            float ar = (34f + MathF.Sin(timeSec * 12f) * 3f) * uiScale;
            batch.DrawCircle(new Vector2(sx, gy - 38f * uiScale), ar, new Color(aura.R, aura.G, aura.B, (byte)220));
        }

        // Crisp player slot tag (P1 / P2 / P3 / P4)
        if (vit.Hp > 0f)
        {
            string tag = hc.PlayerSlot == 0 ? "P1" : $"P{hc.PlayerSlot + 1}";
            Color tagCol = hc.PlayerSlot == 0 ? Color.FromHex("#F2B705") : Color.FromHex("#38BDF8");
            batch.DrawStringShadowed(BitmapFont.Default, tag,
                new Vector2(sx - 8 * uiScale, gy - 96 * uiScale), tagCol, 0.95f * uiScale);
        }
    }

    private void DrawMount(SpriteBatch batch, CombatSimulation sim, Entity e, float camX, float shakeY, float uiScale, float timeSec)
    {
        ref var tr = ref sim.World.Get<Transform25D>(e);
        ref var mc = ref sim.World.Get<MountComponent>(e);
        var rig = GetMountRig(mc.MountId);

        float sx = (tr.X - camX) * uiScale;
        float sy = (tr.Z + shakeY) * uiScale;
        float gy = (tr.Z - tr.Y - rig.BaseHoverY + shakeY) * uiScale;

        DrawGroundShadow(batch, sx, sy + 2, rig.ShadowRadius * uiScale);

        var pose = KeyframeAnimator.EvaluateMount(mc.MountId, mc.AnimTime, false, tr.Facing);
        var (file, frame) = MapMountSprite(mc.MountId, pose.FrameIndex);
        var tex = LoadTexture("Sprites", file);
        if (tex != null)
        {
            var reg = SliceStrip(tex, frame);
            var origin = new Vector2(reg.Source.Width * 0.5f, reg.Source.Height - 4f);
            var fx = tr.Facing < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            float sc = rig.MountScale * uiScale;
            batch.Draw(reg, new Vector2(sx, gy + pose.OffsetY * uiScale), Color.White, pose.Rotation, origin,
                new Vector2(sc * pose.ScaleX, sc * pose.ScaleY), fx, 0f);
        }

        // Floating golden [E] Mount prompt badge
        float promptY = gy - 94f * uiScale + MathF.Sin(timeSec * 6f) * 4f;
        batch.FillRect(new Rect(sx - 18 * uiScale, promptY - 4, 36 * uiScale, 16 * uiScale), new Color(11, 9, 14, 210));
        batch.DrawRect(new Rect(sx - 18 * uiScale, promptY - 4, 36 * uiScale, 16 * uiScale), Color.FromHex("#F2B705"));
        batch.DrawStringShadowed(BitmapFont.Default, "[E]", new Vector2(sx - 11 * uiScale, promptY), Color.FromHex("#F2B705"), 0.95f * uiScale);
    }

    private void DrawEnemy(SpriteBatch batch, CombatSimulation sim, Entity e, float camX, float shakeY, float uiScale, float timeSec)
    {
        ref var tr = ref sim.World.Get<Transform25D>(e);
        ref var ec = ref sim.World.Get<EnemyComponent>(e);
        ref var vit = ref sim.World.Get<FighterVitals>(e);
        ref var st = ref sim.World.Get<FighterCombatState>(e);
        var def = EnemyCatalog.Get(ec.EnemyId);

        float sx = (tr.X - camX) * uiScale;
        float sy = (tr.Z + shakeY) * uiScale;
        float gy = (tr.Z - tr.Y + shakeY) * uiScale;

        float visScale = GetEnemyVisualScale(ec.EnemyId, ec.IsBoss, ec.BossPhase, tr.Scale);

        // Ground shadow scaled proportionally to enemy footprint (wide for Geng Motor motorcycle & Kala Naga!)
        float shadowR = ec.EnemyId switch
        {
            EnemyId.MaharajaKalaNaga => (ec.BossPhase == 1 ? 42f : 64f) * uiScale,
            EnemyId.GengMotor        => 48f * uiScale,
            EnemyId.Genderuwo or EnemyId.NagaJawa or EnemyId.GarudaHitam => 36f * uiScale,
            _                        => 22f * (visScale / 0.80f) * uiScale
        };
        DrawGroundShadow(batch, sx, sy + 2, shadowR);

        if (ec.IsEliteGolden)
            batch.DrawCircle(new Vector2(sx, sy), shadowR * 0.95f, new Color(242, 183, 5, 175));

        Color tint = st.HitFlashTimer > 0f ? new Color(255, 165, 165, 255)
            : vit.Hp <= 0f ? new Color(255, 255, 255, 110)
            : Color.White;

        if (ec.EnemyId == EnemyId.MaharajaKalaNaga)
        {
            // Phase 2 & 3 use the brand-new UNCLIPPED 2-row sprite-gen Dragon Atlas (6f wing-heave + 4f roar attack)!
            if (ec.BossPhase >= 2)
            {
                var dTex = LoadTexture("Sprites", "enemy_kalanaga_dragon.png");
                var dManifest = LoadManifest("Sprites", "enemy_kalanaga_dragon.png");
                if (dTex != null && dManifest != null)
                {
                    bool roaring = st.Action == FighterAction.LightAttack1;
                    float norm = st.ActionDuration > 0.001f ? Math.Clamp(1f - st.ActionTimer / st.ActionDuration, 0f, 1f) : 0f;
                    // Phase 3 periodically unleashes a dramatic roaring fire breath visual even between waves!
                    bool breathingFlame = ec.BossPhase == 3 && (roaring || MathF.Sin(timeSec * 1.5f) > 0.25f);
                    string track = (roaring || breathingFlame) ? "attack" : "walk";
                    float sampleT = st.AnimTime;
                    float prog = roaring ? norm : (breathingFlame ? 0.55f : -1f);
                    var reg = dManifest.GetRegion(dTex, track, sampleT, prog);
                    var origin = new Vector2(reg.Source.Width * 0.5f, reg.Source.Height - 24f);
                    var fx = tr.Facing > 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
                    float dragonScale = (ec.BossPhase == 3 ? 1.18f : 1.04f) * uiScale;

                    // Phase 3 gets fiery molten highlight tint!
                    Color dTint = st.HitFlashTimer > 0f ? new Color(255, 195, 195, 255)
                        : ec.BossPhase == 3 ? new Color(255, 232, 200, 255) : Color.White;
                    batch.Draw(reg, new Vector2(sx, gy), dTint, 0f, origin, new Vector2(dragonScale, dragonScale), fx, 0f);

                    // Live Unclipped Volumetric Magma Fire Breath directly from Kala Naga's open roaring jaws!
                    if (breathingFlame && vit.Hp > 0f)
                        DrawDragonFireBreath(batch, sx, gy, tr.Facing, uiScale, timeSec);
                    return;
                }
            }

            var kPose = KeyframeAnimator.EvaluateKalaNaga(ec.BossPhase, st.Action, st.AnimTime, st.ActionTimer, st.ActionDuration, tr.Facing);
            var bTex = LoadTexture("Sprites", "boss_kalanaga.png");
            if (bTex != null)
            {
                var reg = SliceStrip(bTex, kPose.FrameIndex);
                var origin = new Vector2(reg.Source.Width * 0.5f, reg.Source.Height - 6f);
                var fx = tr.Facing > 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
                float sc = visScale * uiScale;
                batch.Draw(reg, new Vector2(sx + kPose.OffsetX * uiScale, gy + kPose.OffsetY * uiScale), tint, kPose.Rotation,
                    origin, new Vector2(sc * kPose.ScaleX, sc * kPose.ScaleY), fx, 0f);
            }
            return;
        }

        // Prefer dedicated 2-row sprite-gen Multi-Frame Enemy Atlases (Geng Motor, Preman, Genderuwo, Pocong, Mafia)!
        bool isEnemyAttacking = st.Action == FighterAction.LightAttack1;
        if (TryGetAnimatedEnemyAtlas(ec.EnemyId, ec.IsBoss, isEnemyAttacking, out string animFile, out float animScale, out float animBotMargin))
        {
            var aTex = LoadTexture("Sprites", animFile);
            var aManifest = LoadManifest("Sprites", animFile);
            if (aTex != null && aManifest != null)
            {
                float norm = st.ActionDuration > 0.001f ? Math.Clamp(1f - st.ActionTimer / st.ActionDuration, 0f, 1f) : 0f;
                string track = isEnemyAttacking ? "attack" : "walk";
                bool isMovingOrBiker = st.Action == FighterAction.Walk || ec.EnemyId == EnemyId.GengMotor;
                float sampleTime = isMovingOrBiker ? st.AnimTime : 0f;
                var reg = aManifest.GetRegion(aTex, track, sampleTime, isEnemyAttacking ? norm : -1f);
                var origin = new Vector2(reg.Source.Width * 0.5f, reg.Source.Height - animBotMargin);
                var fx = tr.Facing > 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
                float sc = animScale * uiScale;

                // Subtle vibration ONLY for motorcycle; clean hurt recoil when struck; ZERO fake walking hop!
                float offX = 0f, offY = 0f, rot = 0f;
                if (ec.EnemyId == EnemyId.GengMotor)
                {
                    offY = MathF.Sin(st.AnimTime * 42f) * 0.65f * uiScale;
                }
                if (st.Action is FighterAction.Hurt or FighterAction.Launched or FighterAction.Knockdown)
                {
                    rot = -0.14f * tr.Facing;
                    offX = -4f * tr.Facing * uiScale;
                }

                batch.Draw(reg, new Vector2(sx + offX, gy + offY), tint, rot, origin, new Vector2(sc, sc), fx, 0f);

                if (!ec.IsBoss && vit.Hp > 0f && vit.Hp < vit.MaxHp)
                {
                    float bw = 42f * uiScale;
                    float ratio = Math.Clamp(vit.Hp / vit.MaxHp, 0f, 1f);
                    float barY = gy - (106f * (visScale / 0.80f)) * uiScale;
                    batch.FillRect(new Rect(sx - bw * 0.5f, barY, bw, 5 * uiScale), new Color(10, 10, 14, 220));
                    batch.FillRect(new Rect(sx - bw * 0.5f, barY, bw * ratio, 5 * uiScale), Color.FromHex("#E63946"));
                }
                return;
            }
        }

        // Remaining calibrated Rodin Enemy sprites!
        var pose = KeyframeAnimator.EvaluateEnemy(ec.EnemyId, st.Action, def.IsFloating, st.AnimTime, st.ActionTimer, st.ActionDuration, tr.Facing);
        var (file, frame) = MapEnemySprite(ec.EnemyId, isEnemyAttacking);
        var tex = LoadTexture("Sprites", file);
        if (tex != null)
        {
            var reg = SliceStrip(tex, frame);
            var origin = new Vector2(reg.Source.Width * 0.5f, reg.Source.Height - 4f);
            var fx = tr.Facing > 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            float sc = visScale * uiScale;
            batch.Draw(reg, new Vector2(sx + pose.OffsetX * uiScale, gy + pose.OffsetY * uiScale), tint, pose.Rotation,
                origin, new Vector2(sc * pose.ScaleX, sc * pose.ScaleY), fx, 0f);
        }

        // Compact world-space HP bar for damaged non-boss foes
        if (!ec.IsBoss && vit.Hp > 0f && vit.Hp < vit.MaxHp)
        {
            float bw = 42f * uiScale;
            float ratio = Math.Clamp(vit.Hp / vit.MaxHp, 0f, 1f);
            float barY = gy - (104f * (visScale / 0.80f)) * uiScale;
            batch.FillRect(new Rect(sx - bw * 0.5f, barY, bw, 5 * uiScale), new Color(10, 10, 14, 220));
            batch.FillRect(new Rect(sx - bw * 0.5f, barY, bw * ratio, 5 * uiScale), Color.FromHex("#E63946"));
        }
    }

    /// <summary>
    /// Renders a live, unclipped, multi-layered volumetric volcanic fire-breath stream directly
    /// from Maharaja Kala Naga's roaring jaws down across the battlefield — never clipped by a sprite box!
    /// </summary>
    private void DrawDragonFireBreath(SpriteBatch batch, float sx, float gy, int facing, float uiScale, float timeSec)
    {
        float dir = facing >= 0 ? 1f : -1f;
        // Exact roaring jaw coordinates of enemy_kalanaga_dragon (Phase 3 scale 1.18f)
        float mouthX = sx + dir * 106f * uiScale;
        float mouthY = gy - 134f * uiScale;
        float endX = sx + dir * 238f * uiScale;
        float endY = gy - 8f * uiScale;

        var glowReg = new TextureRegion(_glowTex);
        // Blazing incandescent core right inside the dragon's open roaring jaws
        float jawR = (22f + MathF.Sin(timeSec * 28f) * 3f) * uiScale;
        batch.DrawStretched(glowReg, new Vector2(mouthX - jawR, mouthY - jawR), new Vector2(jawR * 2f, jawR * 2f), new Color((byte)255, (byte)238, (byte)130, (byte)230));

        // Dense 28-segment overlapping volumetric fire torrent — completely smooth, ZERO beading & ZERO clipped edges!
        const int segs = 28;
        for (int i = 0; i < segs; i++)
        {
            float t = i / (float)(segs - 1);
            float wave = MathF.Sin(timeSec * 24f - i * 0.45f) * (2.5f + t * 11f) * uiScale;
            float px = mouthX + (endX - mouthX) * t;
            float py = mouthY + (endY - mouthY) * t + wave;

            float outerR = (14f + t * 38f) * uiScale;
            float midR = (10f + t * 26f) * uiScale;
            float coreR = (6f + t * 14f) * uiScale;

            byte outerA = (byte)(150 * (1f - t * 0.30f));
            byte midA = (byte)(185 * (1f - t * 0.25f));
            byte coreA = (byte)(215 * (1f - t * 0.42f));

            batch.DrawStretched(glowReg, new Vector2(px - outerR, py - outerR), new Vector2(outerR * 2f, outerR * 2f), new Color((byte)220, (byte)38, (byte)18, outerA));
            batch.DrawStretched(glowReg, new Vector2(px - midR, py - midR), new Vector2(midR * 2f, midR * 2f), new Color((byte)249, (byte)115, (byte)22, midA));
            batch.DrawStretched(glowReg, new Vector2(px - coreR, py - coreR), new Vector2(coreR * 2f, coreR * 2f), new Color((byte)254, (byte)245, (byte)165, coreA));
        }

        // Ground scorch flare & drifting incandescent embers where the fire strikes the stone floor!
        float impactR = (42f + MathF.Sin(timeSec * 18f) * 6f) * uiScale;
        batch.DrawStretched(glowReg, new Vector2(endX - impactR * 1.4f, endY - impactR * 0.48f),
            new Vector2(impactR * 2.8f, impactR * 0.96f), new Color((byte)251, (byte)146, (byte)60, (byte)190));
        for (int s = 0; s < 14; s++)
        {
            float st = ((timeSec * 1.9f + s * 0.13f) % 1f);
            float ex = mouthX + (endX - mouthX) * st + MathF.Sin(timeSec * 12f + s * 2.1f) * 18f * uiScale;
            float ey = mouthY + (endY - mouthY) * st - MathF.Abs(MathF.Cos(timeSec * 9f + s)) * 22f * uiScale;
            batch.FillCircle(new Vector2(ex, ey), (2.2f + (s % 2) * 1.1f) * uiScale,
                new Color((byte)254, (byte)240, (byte)138, (byte)((1f - st) * 235)));
        }
    }

    private void DrawNpc(SpriteBatch batch, CombatSimulation sim, Entity e, float camX, float shakeY, float uiScale)
    {
        ref var tr = ref sim.World.Get<Transform25D>(e);
        ref var npc = ref sim.World.Get<NpcComponent>(e);
        float sx = (tr.X - camX) * uiScale;
        float sy = (tr.Z + shakeY) * uiScale;

        DrawGroundShadow(batch, sx, sy + 2, 20f * uiScale);

        var pose = KeyframeAnimator.EvaluateNpc(npc.AnimTime, npc.CheerTimer > 0f);
        var tex = LoadTexture("Sprites", "npcs_nusantara.png");
        if (tex != null)
        {
            var reg = SliceStrip(tex, (int)npc.Kind);
            var origin = new Vector2(reg.Source.Width * 0.5f, reg.Source.Height - 4f);
            var fx = tr.Facing < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            float sc = 0.82f * uiScale; // Realistic human height matching heroes!
            batch.Draw(reg, new Vector2(sx, sy + pose.OffsetY * uiScale), Color.White, pose.Rotation, origin,
                new Vector2(sc * pose.ScaleX, sc * pose.ScaleY), fx, 0f);
        }

        if (npc.CheerTimer > 0f && !string.IsNullOrEmpty(npc.ShoutText))
        {
            float bw = npc.ShoutText.Length * 7.2f * uiScale + 14;
            float bx = sx - bw * 0.5f;
            float by = sy - 98 * uiScale;
            batch.FillRect(new Rect(bx, by, bw, 18 * uiScale), new Color(15, 11, 24, 215));
            batch.DrawRect(new Rect(bx, by, bw, 18 * uiScale), Color.FromHex("#10B981"));
            batch.DrawStringShadowed(BitmapFont.Default, npc.ShoutText, new Vector2(bx + 7, by + 4 * uiScale), Color.FromHex("#FEF08A"), 0.82f * uiScale);
        }
    }

    private void DrawProp(SpriteBatch batch, CombatSimulation sim, Entity e, float camX, float shakeY, float uiScale)
    {
        ref var tr = ref sim.World.Get<Transform25D>(e);
        ref var p = ref sim.World.Get<DestructiblePropComponent>(e);
        float sx = (tr.X - camX) * uiScale;
        float sy = (tr.Z + shakeY) * uiScale;

        int frame = p.Kind switch
        {
            PropKind.GerobakBakso or PropKind.WarungPecel => 0,
            PropKind.PetiPusaka or PropKind.BatuCandi or PropKind.LenteraBambu => 1,
            _ => 2
        };

        // Realistic proportions: Gerobak Bakso pushcart stands ~100px tall (near human height), Peti/Barrel ~55-64px!
        float propScale = frame switch
        {
            0 => 1.04f, // Authentic Indonesian street food cart!
            1 => 0.62f, // Ornate Majapahit treasure chest
            _ => 0.64f  // Waist-high oil drum
        };
        float shadowR = frame == 0 ? 38f : 24f;
        DrawGroundShadow(batch, sx, sy + 2, shadowR * uiScale);

        var tex = LoadTexture("Sprites", "props_pickups.png");
        if (tex != null)
        {
            var reg = SliceStrip(tex, frame);
            var origin = new Vector2(reg.Source.Width * 0.5f, reg.Source.Height - 4f);
            Color tint = p.HitFlash > 0f ? new Color(255, 185, 140, 255) : Color.White;
            float sc = propScale * uiScale;
            batch.Draw(reg, new Vector2(sx, sy), tint, 0f, origin, new Vector2(sc, sc), SpriteEffects.None, 0f);
        }
    }

    private void DrawPickup(SpriteBatch batch, CombatSimulation sim, Entity e, float camX, float shakeY, float uiScale)
    {
        ref var tr = ref sim.World.Get<Transform25D>(e);
        ref var pk = ref sim.World.Get<PickupComponent>(e);
        float sx = (tr.X - camX) * uiScale;
        float bob = MathF.Sin(pk.BobPhase) * 4.5f;
        float sy = (tr.Z - tr.Y + bob + shakeY) * uiScale;

        DrawGroundShadow(batch, sx, (tr.Z + shakeY + 2) * uiScale, 14f * uiScale);

        if (pk.Kind is PickupKind.NasiGoreng or PickupKind.SateAyam or PickupKind.EsCendol or PickupKind.JamuKunyit)
        {
            var tex = LoadTexture("Sprites", "props_pickups.png");
            if (tex != null)
            {
                var reg = SliceStrip(tex, 3);
                var origin = new Vector2(reg.Source.Width * 0.5f, reg.Source.Height - 4f);
                float sc = 0.46f * uiScale;
                batch.Draw(reg, new Vector2(sx, sy), Color.White, 0f, origin, new Vector2(sc, sc), SpriteEffects.None, 0f);
                return;
            }
        }

        Color col = pk.Kind == PickupKind.ChiOrb ? Color.FromHex("#38BDF8") : Color.FromHex("#F2B705");
        batch.FillCircle(new Vector2(sx, sy - 10 * uiScale), 8f * uiScale, col);
        batch.DrawCircle(new Vector2(sx, sy - 10 * uiScale), 11f * uiScale, Color.White);
    }

    private void DrawProjectile(SpriteBatch batch, CombatSimulation sim, Entity pe, float camX, float shakeY, float uiScale, float timeSec)
    {
        ref var tr = ref sim.World.Get<Transform25D>(pe);
        ref var pr = ref sim.World.Get<ProjectileComponent>(pe);
        float sx = (tr.X - camX) * uiScale;
        float sy = (tr.Z - tr.Y + shakeY) * uiScale;

        switch (pr.VisualKind)
        {
            case 2:
                float ang = timeSec * 22f;
                Vector2 a = new(sx + MathF.Cos(ang) * 18 * uiScale, sy + MathF.Sin(ang) * 18 * uiScale);
                Vector2 b = new(sx - MathF.Cos(ang) * 18 * uiScale, sy - MathF.Sin(ang) * 18 * uiScale);
                batch.FillCircle(new Vector2(sx, sy), 14 * uiScale, new Color(242, 183, 5, 165));
                batch.DrawLine(a, b, Color.White);
                batch.FillCircle(new Vector2(sx, sy), 7 * uiScale, Color.FromHex("#FEF08A"));
                break;
            case 3:
                batch.FillRect(new Rect(sx - 11 * uiScale, sy - 8 * uiScale, 22 * uiScale, 16 * uiScale), Color.FromHex("#FEF3C7"));
                batch.DrawRect(new Rect(sx - 11 * uiScale, sy - 8 * uiScale, 22 * uiScale, 16 * uiScale), Color.FromHex("#F59E0B"));
                break;
            case 4:
                batch.FillRect(new Rect(sx - 28 * uiScale, sy - 5 * uiScale, 56 * uiScale, 10 * uiScale), pr.Color);
                batch.FillRect(new Rect(sx - 24 * uiScale, sy - 2 * uiScale, 48 * uiScale, 4 * uiScale), Color.White);
                break;
            default:
                batch.FillCircle(new Vector2(sx, sy), pr.Radius * 0.65f * uiScale, pr.Color);
                batch.FillCircle(new Vector2(sx, sy), pr.Radius * 0.34f * uiScale, pr.CoreColor);
                break;
        }
    }

    private void DrawAdditiveVfx(SpriteBatch batch, CombatSimulation sim, float camX, float shakeY, float uiScale, float timeSec)
    {
        var glowReg = new TextureRegion(_glowTex);

        // 1. Subtle Hero Rim-Aura Halos
        for (int i = 0; i < sim.HeroEntities.Count; i++)
        {
            var he = sim.HeroEntities[i];
            if (!sim.World.IsAlive(he)) continue;
            ref var tr = ref sim.World.Get<Transform25D>(he);
            ref var hc = ref sim.World.Get<HeroComponent>(he);
            ref var vit = ref sim.World.Get<FighterVitals>(he);
            var def = HeroCatalog.Get(hc.HeroId);
            float sx = (tr.X - camX) * uiScale;
            float sy = (tr.Z - tr.Y - 36f + shakeY) * uiScale;
            float r = (vit.UltimateGauge >= 100f ? 52f + MathF.Sin(timeSec * 9f) * 8f : 30f) * uiScale;
            batch.DrawStretched(glowReg, new Vector2(sx - r, sy - r), new Vector2(r * 2, r * 2),
                new Color(def.WeaponGlow.R, def.WeaponGlow.G, def.WeaponGlow.B, vit.UltimateGauge >= 100f ? (byte)105 : (byte)40));
        }

        // 2. Thick Tapered Luminous Plasma Weapon Slash Ribbons
        for (int i = 0; i < sim.SlashArcs.Count; i++)
        {
            var s = sim.SlashArcs[i];
            float alpha = Math.Clamp(s.Life / s.MaxLife, 0f, 1f);
            float sx = (s.X - camX) * uiScale;
            float sy = (s.Z - s.Y + shakeY) * uiScale;
            float rad = s.Radius * uiScale;
            int segs = 12;

            for (int k = 0; k < segs; k++)
            {
                float t0 = k / (float)segs;
                float t1 = (k + 1) / (float)segs;
                float thick0 = MathF.Sin(t0 * MathF.PI) * 16f * uiScale;
                float thick1 = MathF.Sin(t1 * MathF.PI) * 16f * uiScale;

                float a0 = s.StartAngle + t0 * s.SweepAngle;
                float a1 = s.StartAngle + t1 * s.SweepAngle;
                Vector2 out0 = new(sx + MathF.Cos(a0) * rad, sy + MathF.Sin(a0) * rad * 0.56f);
                Vector2 out1 = new(sx + MathF.Cos(a1) * rad, sy + MathF.Sin(a1) * rad * 0.56f);
                Vector2 in0 = new(sx + MathF.Cos(a0) * (rad - thick0), sy + MathF.Sin(a0) * (rad - thick0) * 0.56f);
                Vector2 in1 = new(sx + MathF.Cos(a1) * (rad - thick1), sy + MathF.Sin(a1) * (rad - thick1) * 0.56f);

                var outerCol = new Color(s.Color.R, s.Color.G, s.Color.B, (byte)(alpha * 225));
                batch.FillQuad(out0, out1, in1, in0, outerCol, 0f);

                Vector2 core0 = new(sx + MathF.Cos(a0) * (rad - thick0 * 0.42f), sy + MathF.Sin(a0) * (rad - thick0 * 0.42f) * 0.56f);
                Vector2 core1 = new(sx + MathF.Cos(a1) * (rad - thick1 * 0.42f), sy + MathF.Sin(a1) * (rad - thick1 * 0.42f) * 0.56f);
                batch.FillQuad(out0, out1, core1, core0, new Color(255, 255, 255, (int)(alpha * 195)), 0f);
            }
        }

        // 3. Anime Hit-Impact Starburst Cross-Flares
        for (int i = 0; i < sim.ImpactFlares.Count; i++)
        {
            var fl = sim.ImpactFlares[i];
            float alpha = Math.Clamp(fl.Life / fl.MaxLife, 0f, 1f);
            float sx = (fl.X - camX) * uiScale;
            float sy = (fl.Y + shakeY) * uiScale;
            float r = fl.Radius * uiScale * (1.25f - alpha * 0.35f);

            batch.DrawStretched(glowReg, new Vector2(sx - r, sy - r), new Vector2(r * 2, r * 2),
                new Color(fl.Color.R, fl.Color.G, fl.Color.B, (byte)(alpha * 185)));

            for (int arm = 0; arm < 4; arm++)
            {
                float ang = fl.Angle + arm * (MathF.PI * 0.5f);
                float len = (arm % 2 == 0 ? 1.45f : 0.95f) * r;
                Vector2 tip = new(sx + MathF.Cos(ang) * len, sy + MathF.Sin(ang) * len);
                Vector2 sideA = new(sx + MathF.Cos(ang + 1.57f) * 4.5f * uiScale, sy + MathF.Sin(ang + 1.57f) * 4.5f * uiScale);
                Vector2 sideB = new(sx + MathF.Cos(ang - 1.57f) * 4.5f * uiScale, sy + MathF.Sin(ang - 1.57f) * 4.5f * uiScale);
                batch.FillTriangle(sideA, tip, sideB, new Color(255, 255, 255, (int)(alpha * 235)));
            }
        }

        // 4. Crackling Electric / Volcanic Lightning Bolts
        for (int i = 0; i < sim.EnergyBolts.Count; i++)
        {
            var b = sim.EnergyBolts[i];
            float alpha = Math.Clamp(b.Life / b.MaxLife, 0f, 1f);
            Vector2 p1 = new((b.X1 - camX) * uiScale, (b.Y1 + shakeY) * uiScale);
            Vector2 p2 = new((b.X2 - camX) * uiScale, (b.Y2 + shakeY) * uiScale);
            Vector2 prev = p1;
            int zigs = 5;
            for (int z = 1; z <= zigs; z++)
            {
                float t = z / (float)zigs;
                Vector2 pt = Vector2.Lerp(p1, p2, t);
                if (z < zigs)
                    pt.X += MathF.Sin(timeSec * 90f + z * 4.2f) * 14f * uiScale;
                batch.DrawLine(prev, pt, new Color(b.Color.R, b.Color.G, b.Color.B, (byte)(alpha * 240)));
                batch.DrawLine(prev + new Vector2(1.5f, 0), pt + new Vector2(1.5f, 0), new Color(255, 255, 255, (int)(alpha * 220)));
                prev = pt;
            }
        }

        // 5. Expanding Ground Shockwave Rings
        for (int i = 0; i < sim.Shockwaves.Count; i++)
        {
            var sw = sim.Shockwaves[i];
            float alpha = Math.Clamp(sw.Life / sw.MaxLife, 0f, 1f);
            float sx = (sw.X - camX) * uiScale;
            float sy = (sw.Z + shakeY) * uiScale;
            float r = sw.Radius * uiScale;
            batch.DrawCircle(new Vector2(sx, sy), r, new Color(sw.Color.R, sw.Color.G, sw.Color.B, (byte)(alpha * 235)));
            batch.DrawCircle(new Vector2(sx, sy), r * 0.86f, new Color(255, 255, 255, (int)(alpha * 175)));
        }
    }

    private void DrawDynamicWeather(SpriteBatch batch, int w, int h, float uiScale, WeatherKind weather, float camX, float timeSec)
    {
        var glowReg = new TextureRegion(_glowTex);

        switch (weather)
        {
            case WeatherKind.MonsoonRain:
            case WeatherKind.OceanSquall:
            case WeatherKind.Thunderstorm:
                for (int i = 0; i < 85; i++)
                {
                    float rx = ((i * 83.1f + timeSec * 240f + camX * 0.65f) % (w + 80)) - 40f;
                    float ry = ((i * 51.7f + timeSec * 560f) % h);
                    batch.DrawLine(new Vector2(rx, ry), new Vector2(rx - 8f * uiScale, ry + 22f * uiScale), new Color(165, 215, 255, 125));
                }
                for (int i = 0; i < 12; i++)
                {
                    float cycle = ((timeSec * 2.4f + i * 0.37f) % 1f);
                    float px = ((i * 119f - camX * uiScale) % w + w) % w;
                    float py = (CombatSimulation.GroundMinZ + 22f + (i * 29f) % 105f) * uiScale;
                    batch.DrawCircle(new Vector2(px, py), (3f + cycle * 14f) * uiScale, new Color(180, 225, 255, (int)((1f - cycle) * 110)));
                }
                break;

            case WeatherKind.JungleFireflies:
            case WeatherKind.LanternSparks:
            case WeatherKind.SacredEmbers:
            case WeatherKind.CelestialPetals:
                Color pCol = weather switch
                {
                    WeatherKind.JungleFireflies => Color.FromHex("#34D399"),
                    WeatherKind.CelestialPetals => Color.FromHex("#FDE047"),
                    _ => Color.FromHex("#F59E0B")
                };
                for (int i = 0; i < 42; i++)
                {
                    float fx = ((i * 117.3f + MathF.Sin(timeSec * 1.4f + i) * 34f - camX * 0.35f) % w + w) % w;
                    float fy = ((i * 63.7f - timeSec * 32f) % h + h) % h;
                    float glow = 0.45f + 0.55f * MathF.Sin(timeSec * 5f + i * 1.7f);
                    float sz = (5f + glow * 5f) * uiScale;
                    batch.DrawStretched(glowReg, new Vector2(fx - sz, fy - sz), new Vector2(sz * 2, sz * 2),
                        new Color(pCol.R, pCol.G, pCol.B, (byte)(165 * glow)));
                }
                break;

            case WeatherKind.VolcanicAsh:
            case WeatherKind.EruptingInferno:
                for (int i = 0; i < 60; i++)
                {
                    float depth = i % 3 == 0 ? 1.35f : 0.7f;
                    float ex = ((i * 99.2f - timeSec * 72f * depth) % w + w) % w;
                    float ey = ((i * 67.4f - timeSec * 88f * depth) % h + h) % h;
                    float sz = (3.5f * depth) * uiScale;
                    var col = i % 2 == 0 ? new Color(249, 115, 22, 210) : new Color(253, 224, 71, 195);
                    batch.DrawStretched(glowReg, new Vector2(ex - sz, ey - sz), new Vector2(sz * 2, sz * 2), col);
                }
                break;

            case WeatherKind.GoldenMist:
            case WeatherKind.GraveyardFog:
                Color fogCol = weather == WeatherKind.GoldenMist ? new Color(242, 183, 5, 32) : new Color(168, 85, 247, 38);
                for (int i = 0; i < 7; i++)
                {
                    float mx = ((i * 190f - timeSec * 24f) % (w + 220) + (w + 220)) % (w + 220) - 110f;
                    float r = 115f * uiScale;
                    batch.DrawStretched(glowReg, new Vector2(mx - r, (195 + (i % 3) * 44) * uiScale - r), new Vector2(r * 2, r * 2), fogCol);
                }
                break;
        }
    }

    private void DrawDamagePopups(SpriteBatch batch, CombatSimulation sim, float camX, float shakeY, float uiScale)
    {
        for (int i = 0; i < sim.DamagePopups.Count; i++)
        {
            var p = sim.DamagePopups[i];
            float sx = (p.X - camX) * uiScale;
            float sy = (p.Y + shakeY) * uiScale;
            string text = !string.IsNullOrEmpty(p.CustomTag)
                ? (p.Amount > 0 ? $"{p.CustomTag} {p.Amount}" : p.CustomTag)
                : p.IsCrit ? $"{p.Amount}!" : p.Amount.ToString();
            float scale = (p.IsCrit || p.IsCounter ? 1.35f : 1.05f) * uiScale;
            batch.DrawStringShadowed(BitmapFont.Default, text, new Vector2(sx - text.Length * 3.8f * uiScale, sy), p.Color, scale);
        }
    }

    private void DrawWayangUltimateCutIn(SpriteBatch batch, int w, int h, float uiScale, CombatSimulation sim, float timeSec)
    {
        batch.FillRect(new Rect(0, 0, w, h), new Color(11, 9, 14, 215));
        float bandTop = h * 0.21f;
        float bandH = h * 0.50f;
        batch.FillRect(new Rect(0, bandTop, w, bandH), Color.FromHex("#5B1118"));
        batch.FillRect(new Rect(0, bandTop + 6, w, bandH - 12), Color.FromHex("#9A3412"));
        batch.FillRect(new Rect(0, bandTop, w, 5), Color.FromHex("#F2B705"));
        batch.FillRect(new Rect(0, bandTop + bandH - 5, w, 5), Color.FromHex("#F2B705"));

        for (int s = 0; s < 14; s++)
        {
            float ly = bandTop + 12 + (s * 19f * uiScale) % (bandH - 24);
            float lx = ((s * 123f + timeSec * 820f) % (w + 180)) - 90f;
            batch.FillRect(new Rect(lx, ly, 95 * uiScale, 2.2f), new Color(254, 240, 138, 70));
        }

        Vector2 center = new(126f * uiScale, bandTop + bandH * 0.5f);
        batch.FillCircle(center, 78f * uiScale, Color.FromHex("#FDE047"));
        for (int r = 0; r < 18; r++)
        {
            float ang = r * (MathF.PI / 9f) + timeSec * 2.4f;
            batch.DrawLine(center, center + new Vector2(MathF.Cos(ang) * 180f * uiScale, MathF.Sin(ang) * 180f * uiScale), Color.FromHex("#F2B705"));
        }

        var heroDef = HeroCatalog.Get(sim.WayangCutInHero);
        var portraitTex = LoadTexture("Backdrops", heroDef.PortraitAsset);
        if (portraitTex != null)
        {
            float ps = 68f * uiScale;
            batch.FillRect(new Rect(center.X - ps - 4, center.Y - ps - 4, (ps + 4) * 2, (ps + 4) * 2), Color.FromHex("#0B090E"));
            batch.DrawRect(new Rect(center.X - ps - 4, center.Y - ps - 4, (ps + 4) * 2, (ps + 4) * 2), Color.FromHex("#F2B705"));
            batch.DrawStretched(new TextureRegion(portraitTex), new Vector2(center.X - ps, center.Y - ps), new Vector2(ps * 2, ps * 2), Color.White);
            batch.DrawRect(new Rect(center.X - ps, center.Y - ps, ps * 2, ps * 2), Color.FromHex("#FEF08A"));
        }

        string safeTitle = sim.WayangCutInTitle.Replace("·", "-");
        float tx = 224f * uiScale;
        batch.DrawStringShadowed(BitmapFont.Default, "SUMPAH NUSANTARA - ULTIMATE!", new Vector2(tx, bandTop + 34 * uiScale), Color.FromHex("#FEF08A"), 1.3f * uiScale);
        batch.DrawStringShadowed(BitmapFont.Default, safeTitle, new Vector2(tx, bandTop + 68 * uiScale), Color.White, 1.25f * uiScale);
        batch.DrawStringShadowed(BitmapFont.Default, $"\"{heroDef.BattleCryId}\"", new Vector2(tx, bandTop + 102 * uiScale), Color.FromHex("#F2B705"), 0.98f * uiScale);
        batch.DrawStringShadowed(BitmapFont.Default, "GARUDA KAPAK: LEGENDA NUSANTARA", new Vector2(tx, bandTop + 130 * uiScale), Color.FromHex("#FDBA74"), 0.92f * uiScale);
    }
}
