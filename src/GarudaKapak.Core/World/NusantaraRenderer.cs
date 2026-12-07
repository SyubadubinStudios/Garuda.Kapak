using System.Numerics;
using Blitz.Net.Ecs;
using Blitz.Net.Graphics;
using Blitz.Net.Mathematics;
using GarudaKapak.Core.Combat;
using GarudaKapak.Core.Data;
using GarudaKapak.Core.Ecs;

namespace GarudaKapak.Core.World;

internal readonly record struct DrawableItem(float SortZ, int Kind, Entity Entity);

/// <summary>
/// Upgraded HD 2.5D Belt-Scrolling Renderer built on Blitz.Net.
/// Uses 100% Rodin MCP hand-painted transparent keyframe sprite sheets for all 5 Heroes,
/// 3-Phase Maharaja Kala Naga, all 19 Enemies, all 6 Mounts, 4 friendly Nusantara NPCs,
/// street props &amp; Indonesian food pickups, seamless painted 2.5D biome roads,
/// KeyframeAnimator squash/stretch/tilt curves, and multi-layered combat VFX.
/// </summary>
public sealed class NusantaraRenderer
{
    private readonly Dictionary<string, Texture2D?> _textureCache = new(StringComparer.OrdinalIgnoreCase);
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

    private void DrawGroundShadow(SpriteBatch batch, float cx, float cy, float radiusX)
    {
        float rx = radiusX * 1.15f;
        float ry = radiusX * 0.36f;
        batch.DrawStretched(new TextureRegion(_glowTex), new Vector2(cx - rx, cy - ry), new Vector2(rx * 2f, ry * 2f),
            new Color(5, 3, 10, 185));
    }

    private static TextureRegion SliceStrip(Texture2D strip, int frameIndex, int frameCount = 4)
    {
        int fw = strip.Width / frameCount;
        int idx = Math.Clamp(frameIndex, 0, frameCount - 1);
        return new TextureRegion(strip, new RectI(idx * fw, 0, fw, strip.Height));
    }

    private static string HeroSpriteFile(HeroId id) => id switch
    {
        HeroId.JoniStm => "hero_joni.png",
        HeroId.WiroSableng => "hero_wiro.png",
        HeroId.Gaban => "hero_gaban.png",
        HeroId.Surti => "hero_surti.png",
        _ => "hero_habib.png"
    };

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
        float uiScale = w / 640f; // Crisp 1.5x at 960x540 HD!
        float shakeX = sim.ShakeTimer > 0f ? MathF.Sin(timeSec * 68f) * sim.ShakeStrength : 0f;
        float shakeY = sim.ShakeTimer > 0f ? MathF.Cos(timeSec * 57f) * sim.ShakeStrength * 0.7f : 0f;
        float camX = sim.CameraX + shakeX;

        batch.Begin(target, Matrix3x2.Identity, BlendMode.Alpha, SpriteSortMode.Deferred);

        // 1. Painted Rodin Stage Vista Backdrop (Parallax 0.24x)
        DrawBackdropAndParallax(batch, w, h, uiScale, sim.CurrentStage, camX, timeSec);

        // 2. Painted Seamless 2.5D Biome Road (1.0x scrolling ground plane!)
        DrawPaintedRoad(batch, w, h, uiScale, sim.CurrentStage, camX, timeSec);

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

        // 4. Ground Dust & Ash Puffs (behind feet!)
        for (int i = 0; i < sim.DustPuffs.Count; i++)
        {
            var d = sim.DustPuffs[i];
            float a = Math.Clamp(d.Life / d.MaxLife, 0f, 1f);
            float sx = (d.X - camX) * uiScale;
            float sy = (d.Z - d.Y + shakeY) * uiScale;
            batch.FillCircle(new Vector2(sx, sy), d.Size * uiScale,
                new Color(d.Color.R, d.Color.G, d.Color.B, (byte)(a * d.Color.A)));
        }

        // 5. Real Hero-Sprite Tinted Dash Afterimages!
        for (int i = 0; i < sim.Afterimages.Count; i++)
        {
            var af = sim.Afterimages[i];
            float alpha = Math.Clamp(af.Life / af.MaxLife, 0f, 1f);
            var tex = LoadTexture("Sprites", HeroSpriteFile(af.HeroId));
            if (tex == null) continue;
            var reg = SliceStrip(tex, af.FrameIndex);
            var pos = new Vector2((af.X - camX) * uiScale, (af.Z - af.Y + shakeY) * uiScale);
            var origin = new Vector2(reg.Source.Width * 0.5f, reg.Source.Height - 4f);
            float spScale = 0.72f * uiScale;
            var fx = af.Facing < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            batch.Draw(reg, pos, new Color(af.Tint.R, af.Tint.G, af.Tint.B, (byte)(alpha * 150)),
                0.15f * af.Facing, origin, new Vector2(spScale * 1.08f, spScale * 0.94f), fx, 0f);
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

        // 9. MASSIVE ADDITIVE VFX PASS (Plasma Slash Ribbons, Impact Starbursts, Lightning Bolts, Auras, Dynamic Weather!)
        batch.Begin(target, Matrix3x2.Identity, BlendMode.Additive, SpriteSortMode.Deferred);
        DrawAdditiveVfx(batch, sim, camX, shakeY, uiScale, timeSec);
        DrawDynamicWeather(batch, w, h, uiScale, sim.CurrentStage.Weather, camX, timeSec);
        batch.End();

        // 10. Crisp Screen-Space HUD Popups, Lightning Flash & Wayang Shadow-Theater Ultimate Cut-In
        batch.Begin(target, Matrix3x2.Identity, BlendMode.Alpha, SpriteSortMode.Deferred);
        DrawDamagePopups(batch, sim, camX, shakeY, uiScale);

        if (sim.LightningFlashAlpha > 0.01f)
            batch.FillRect(new Rect(0, 0, w, h), new Color(210, 230, 255, (int)(sim.LightningFlashAlpha * 165)));

        if (sim.ScreenFlashAlpha > 0.01f)
            batch.FillRect(new Rect(0, 0, w, h), new Color(sim.ScreenFlashColor.R, sim.ScreenFlashColor.G, sim.ScreenFlashColor.B, (byte)(sim.ScreenFlashAlpha * 145)));

        if (sim.WayangCutInTimer > 0.01f)
            DrawWayangUltimateCutIn(batch, w, h, uiScale, sim, timeSec);

        // Classic Arcade "MAJU >>" Indicator when wave cleared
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

        batch.Begin(target, Matrix3x2.Identity, BlendMode.Alpha, SpriteSortMode.Deferred);

        // Cycle seamlessly across painted Rodin vistas + matching painted roads!
        (string Bg, string Road)[] vistas =
        [
            ("bg_jakarta.png", "road_jakarta.png"),
            ("bg_jungle.png", "road_nature.png"),
            ("bg_borobudur.png", "road_temple.png"),
            ("bg_ocean.png", "road_temple.png")
        ];
        int vistaIdx = ((int)(creditsTime / 8f)) % vistas.Length;
        float horizonY = h * 0.56f;

        var bg = LoadTexture("Backdrops", vistas[vistaIdx].Bg);
        float bgScroll = (creditsTime * 54f) % w;
        if (bg != null)
        {
            var reg = new TextureRegion(bg);
            batch.DrawStretched(reg, new Vector2(-bgScroll, 0), new Vector2(w, horizonY + 14), Color.White);
            batch.DrawStretched(reg, new Vector2(w - bgScroll, 0), new Vector2(w, horizonY + 14), Color.White);
        }

        // Painted scrolling Nusantara road!
        var road = LoadTexture("Roads", vistas[vistaIdx].Road);
        float roadScroll = (creditsTime * 145f) % w;
        if (road != null)
        {
            var rreg = new TextureRegion(road);
            batch.DrawStretched(rreg, new Vector2(-roadScroll, horizonY), new Vector2(w, h - horizonY), Color.White);
            batch.DrawStretched(rreg, new Vector2(w - roadScroll, horizonY), new Vector2(w, h - horizonY), Color.White);
        }
        else
        {
            batch.FillRect(new Rect(0, horizonY, w, h - horizonY), Color.FromHex("#241C2B"));
        }

        // Parade of ALL 5 REAL HAND-PAINTED RODIN HEROES riding REAL PAINTED RODIN MOUNTS!
        HeroId[] paradeHeroes = [HeroId.JoniStm, HeroId.WiroSableng, HeroId.Gaban, HeroId.Surti, HeroId.HabibSorban];
        MountId[] paradeMounts = [MountId.KomodoTempur, MountId.GarudaMuda, MountId.None, MountId.KudaSandelwood, MountId.HarimauJawaMistis];
        for (int i = 0; i < paradeHeroes.Length; i++)
        {
            float hx = (88f + i * 116f + MathF.Sin(creditsTime * 1.4f + i) * 14f) * uiScale;
            float hz = (255f + (i % 2 == 0 ? 22f : -6f)) * uiScale;
            bool mounted = paradeMounts[i] != MountId.None;

            // Ground shadow
            DrawGroundShadow(batch, hx, hz + 2, (mounted ? 34f : 22f) * uiScale);

            if (mounted)
            {
                var mPose = KeyframeAnimator.EvaluateMount(paradeMounts[i], creditsTime + i * 0.4f, true, 1);
                var (mFile, mFrame) = MapMountSprite(paradeMounts[i], mPose.FrameIndex);
                var mTex = LoadTexture("Sprites", mFile);
                if (mTex != null)
                {
                    var mReg = SliceStrip(mTex, mFrame);
                    var mOrigin = new Vector2(mReg.Source.Width * 0.5f, mReg.Source.Height - 4f);
                    float hoverY = paradeMounts[i] == MountId.GarudaMuda ? 18f * uiScale : 0f;
                    batch.Draw(mReg, new Vector2(hx, hz - hoverY + mPose.OffsetY * uiScale), Color.White, mPose.Rotation,
                        mOrigin, new Vector2(0.76f * uiScale * mPose.ScaleX, 0.76f * uiScale * mPose.ScaleY), SpriteEffects.None, 0f);
                }
            }

            var hPose = KeyframeAnimator.EvaluateHero(mounted ? FighterAction.Idle : FighterAction.Walk, creditsTime + i * 0.5f, 0f, 0f, 1);
            var hTex = LoadTexture("Sprites", HeroSpriteFile(paradeHeroes[i]));
            if (hTex != null)
            {
                var hReg = SliceStrip(hTex, hPose.FrameIndex);
                var hOrigin = new Vector2(hReg.Source.Width * 0.5f, hReg.Source.Height - 4f);
                float seatY = mounted ? (paradeMounts[i] == MountId.GarudaMuda ? 46f : 32f) * uiScale : 0f;
                batch.Draw(hReg, new Vector2(hx, hz - seatY + hPose.OffsetY * uiScale), Color.White, hPose.Rotation,
                    hOrigin, new Vector2(0.68f * uiScale * hPose.ScaleX, 0.68f * uiScale * hPose.ScaleY), SpriteEffects.None, 0f);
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
        float spacing = 420f * uiScale;
        float totalSpan = entries.Length * spacing + w;
        float scrollOffset = (creditsTime * 82f * uiScale) % totalSpan;

        for (int i = 0; i < entries.Length; i++)
        {
            float cardX = w - scrollOffset + i * spacing;
            if (cardX < -390f * uiScale || cardX > w + 40f) continue;

            var c = entries[i];
            float cw = 365f * uiScale;
            float ch = 68f * uiScale;
            float cy = 66f * uiScale;
            batch.FillRect(new Rect(cardX, cy, cw, ch), new Color(15, 11, 24, 215));
            batch.DrawRect(new Rect(cardX, cy, cw, ch), c.Accent);
            batch.FillRect(new Rect(cardX, cy, 5 * uiScale, ch), c.Accent);
            batch.DrawStringShadowed(BitmapFont.Default, Localization.T(c.Role), new Vector2(cardX + 14 * uiScale, cy + 9 * uiScale), c.Accent, 0.95f * uiScale);
            batch.DrawStringShadowed(BitmapFont.Default, c.Name, new Vector2(cardX + 14 * uiScale, cy + 26 * uiScale), Color.FromHex("#F6EFE2"), 1.25f * uiScale);
            batch.DrawStringShadowed(BitmapFont.Default, Localization.T(c.Note), new Vector2(cardX + 14 * uiScale, cy + 48 * uiScale), Color.FromHex("#CBD5E1"), 0.85f * uiScale);
        }

        string ticker = "   ::  DIBUAT OLEH ARIANA MISCHA FADHILA DARI SYUBADUBIN STUDIOS  ::  CREATED BY ARIANA MISCHA FADHILA OF SYUBADUBIN STUDIOS  ::  .NET 10 + AVALONIA UI + BLITZ.NET  ::  ";
        float tickerW = ticker.Length * 8.5f * uiScale;
        float txPos = -((creditsTime * 75f * uiScale) % tickerW);
        batch.DrawStringShadowed(BitmapFont.Default, ticker, new Vector2(txPos, h - 32 * uiScale), Color.FromHex("#F2B705"), 1.1f * uiScale);
        batch.DrawStringShadowed(BitmapFont.Default, ticker, new Vector2(txPos + tickerW, h - 32 * uiScale), Color.FromHex("#F2B705"), 1.1f * uiScale);

        batch.End();
    }

    private void DrawBackdropAndParallax(SpriteBatch batch, int w, int h, float uiScale, StageDef stage, float camX, float timeSec)
    {
        float horizonY = (CombatSimulation.GroundMinZ - 14f) * uiScale;
        var bg = LoadTexture("Backdrops", stage.BackdropAsset);
        if (bg != null)
        {
            float parallaxX = ((camX * 0.24f * uiScale) % w + w) % w;
            var reg = new TextureRegion(bg);
            batch.DrawStretched(reg, new Vector2(-parallaxX, 0), new Vector2(w, horizonY + 18 * uiScale), Color.White);
            batch.DrawStretched(reg, new Vector2(w - parallaxX, 0), new Vector2(w, horizonY + 18 * uiScale), Color.White);
        }
        else
        {
            batch.FillRect(new Rect(0, 0, w, horizonY + 14 * uiScale), Color.FromHex("#171321"));
        }

        // Subtle atmospheric horizon glow blending vista into painted road
        batch.FillRect(new Rect(0, horizonY - 16 * uiScale, w, 22 * uiScale),
            new Color(stage.AmbientLight.R, stage.AmbientLight.G, stage.AmbientLight.B, (byte)42));
    }

    private void DrawPaintedRoad(SpriteBatch batch, int w, int h, float uiScale, StageDef stage, float camX, float timeSec)
    {
        float topY = (CombatSimulation.GroundMinZ - 14f) * uiScale;
        float roadH = h - topY;
        var road = LoadTexture("Roads", stage.RoadAsset);
        if (road != null)
        {
            float scroll = ((camX * uiScale) % w + w) % w;
            var reg = new TextureRegion(road);
            batch.DrawStretched(reg, new Vector2(-scroll, topY), new Vector2(w, roadH), Color.White);
            batch.DrawStretched(reg, new Vector2(w - scroll, topY), new Vector2(w, roadH), Color.White);
        }
        else
        {
            batch.FillRect(new Rect(0, topY, w, roadH), stage.GroundTopColor);
        }

        // Subtle stage accent edge trim at sidewalk horizon
        batch.FillRect(new Rect(0, topY, w, 2.5f), new Color(stage.AccentLightColor.R, stage.AccentLightColor.G, stage.AccentLightColor.B, (byte)130));
    }

    private void DrawHero(SpriteBatch batch, CombatSimulation sim, Entity e, float camX, float shakeY, float uiScale, float timeSec)
    {
        ref var tr = ref sim.World.Get<Transform25D>(e);
        ref var hc = ref sim.World.Get<HeroComponent>(e);
        ref var vit = ref sim.World.Get<FighterVitals>(e);
        ref var st = ref sim.World.Get<FighterCombatState>(e);
        var def = HeroCatalog.Get(hc.HeroId);

        float sx = (tr.X - camX) * uiScale;
        float sy = (tr.Z + shakeY) * uiScale;
        float gy = (tr.Z - tr.Y + shakeY) * uiScale;

        bool isMounted = st.MountedEntity != Entity.Null && sim.World.IsAlive(st.MountedEntity);

        // Soft elliptical ground shadow scaled by air height
        float shadowScale = Math.Clamp(1f - tr.Y / 210f, 0.4f, 1f);
        DrawGroundShadow(batch, sx, sy + 2, (isMounted ? 30f : 20f) * shadowScale * uiScale);

        // Draw Mount underneath rider if mounted!
        float riderSeatOffset = 0f;
        if (isMounted)
        {
            ref var mc = ref sim.World.Get<MountComponent>(st.MountedEntity);
            bool moving = st.Action == FighterAction.Walk;
            var mPose = KeyframeAnimator.EvaluateMount(mc.MountId, mc.AnimTime, moving, tr.Facing);
            var (mFile, mFrame) = MapMountSprite(mc.MountId, mPose.FrameIndex);
            var mTex = LoadTexture("Sprites", mFile);
            if (mTex != null)
            {
                var mReg = SliceStrip(mTex, mFrame);
                var mOrigin = new Vector2(mReg.Source.Width * 0.5f, mReg.Source.Height - 4f);
                var mFx = tr.Facing < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
                batch.Draw(mReg, new Vector2(sx, gy + mPose.OffsetY * uiScale), Color.White, mPose.Rotation, mOrigin,
                    new Vector2(0.76f * uiScale * mPose.ScaleX, 0.76f * uiScale * mPose.ScaleY), mFx, 0f);
            }
            riderSeatOffset = 30f * uiScale;
        }

        // Draw Hand-Painted Rodin Hero Sprite driven by KeyframeAnimator!
        var pose = KeyframeAnimator.EvaluateHero(st.Action, st.AnimTime, st.ActionTimer, st.ActionDuration, tr.Facing);
        var tex = LoadTexture("Sprites", HeroSpriteFile(hc.HeroId));
        Color tint = st.HitFlashTimer > 0f ? new Color(255, 195, 195, 255)
            : st.ParryWindowTimer > 0f ? Color.FromHex("#A7F3D0")
            : Color.White;

        if (tex != null)
        {
            var reg = SliceStrip(tex, pose.FrameIndex);
            var origin = new Vector2(reg.Source.Width * 0.5f, reg.Source.Height - 4f);
            float baseScale = 0.72f * uiScale;
            var fx = tr.Facing < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            var drawPos = new Vector2(sx + pose.OffsetX * uiScale, gy - riderSeatOffset + pose.OffsetY * uiScale);
            batch.Draw(reg, drawPos, tint, pose.Rotation, origin,
                new Vector2(baseScale * pose.ScaleX, baseScale * pose.ScaleY), fx, 0f);
        }

        // Protective Shield / Sacred Parry Aura Ring
        if (vit.Shield > 0f || st.ParryWindowTimer > 0f)
        {
            Color aura = st.ParryWindowTimer > 0f ? Color.FromHex("#10B981") : Color.FromHex("#38BDF8");
            float ar = (34f + MathF.Sin(timeSec * 12f) * 3f) * uiScale;
            batch.DrawCircle(new Vector2(sx, gy - riderSeatOffset - 36f * uiScale), ar, new Color(aura.R, aura.G, aura.B, (byte)220));
        }

        // Crisp player slot tag (P1 / P2 / P3 / P4)
        if (vit.Hp > 0f)
        {
            string tag = hc.PlayerSlot == 0 ? "P1" : $"P{hc.PlayerSlot + 1}";
            Color tagCol = hc.PlayerSlot == 0 ? Color.FromHex("#F2B705") : Color.FromHex("#38BDF8");
            batch.DrawStringShadowed(BitmapFont.Default, tag,
                new Vector2(sx - 8 * uiScale, gy - riderSeatOffset - 88 * uiScale), tagCol, 0.95f * uiScale);
        }
    }

    private void DrawMount(SpriteBatch batch, CombatSimulation sim, Entity e, float camX, float shakeY, float uiScale, float timeSec)
    {
        ref var tr = ref sim.World.Get<Transform25D>(e);
        ref var mc = ref sim.World.Get<MountComponent>(e);
        float sx = (tr.X - camX) * uiScale;
        float sy = (tr.Z + shakeY) * uiScale;
        float gy = (tr.Z - tr.Y + shakeY) * uiScale;

        DrawGroundShadow(batch, sx, sy + 2, 28f * uiScale);

        var pose = KeyframeAnimator.EvaluateMount(mc.MountId, mc.AnimTime, false, tr.Facing);
        var (file, frame) = MapMountSprite(mc.MountId, pose.FrameIndex);
        var tex = LoadTexture("Sprites", file);
        if (tex != null)
        {
            var reg = SliceStrip(tex, frame);
            var origin = new Vector2(reg.Source.Width * 0.5f, reg.Source.Height - 4f);
            var fx = tr.Facing < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            batch.Draw(reg, new Vector2(sx, gy + pose.OffsetY * uiScale), Color.White, pose.Rotation, origin,
                new Vector2(0.76f * uiScale * pose.ScaleX, 0.76f * uiScale * pose.ScaleY), fx, 0f);
        }

        // Floating golden [E] Mount prompt badge
        float promptY = gy - 78f * uiScale + MathF.Sin(timeSec * 6f) * 4f;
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

        // Ground shadow
        float shadowR = (ec.EnemyId == EnemyId.MaharajaKalaNaga ? 56f : 21f * tr.Scale) * uiScale;
        DrawGroundShadow(batch, sx, sy + 2, shadowR);

        // New Game Plus Golden Aura ring
        if (ec.IsEliteGolden)
            batch.DrawCircle(new Vector2(sx, sy), shadowR * 1.15f, new Color(242, 183, 5, 175));

        Color tint = st.HitFlashTimer > 0f ? new Color(255, 165, 165, 255)
            : vit.Hp <= 0f ? new Color(255, 255, 255, 110)
            : Color.White;

        if (ec.EnemyId == EnemyId.MaharajaKalaNaga)
        {
            var kPose = KeyframeAnimator.EvaluateKalaNaga(ec.BossPhase, st.Action, st.AnimTime, st.ActionTimer, st.ActionDuration, tr.Facing);
            var bTex = LoadTexture("Sprites", "boss_kalanaga.png");
            if (bTex != null)
            {
                var reg = SliceStrip(bTex, kPose.FrameIndex);
                var origin = new Vector2(reg.Source.Width * 0.5f, reg.Source.Height - 6f);
                // Boss raw sprites face LEFT naturally; flip horizontally when facing RIGHT!
                var fx = tr.Facing > 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
                float bossScale = (ec.BossPhase == 1 ? 0.72f : ec.BossPhase == 2 ? 0.90f : 0.98f) * uiScale;
                batch.Draw(reg, new Vector2(sx + kPose.OffsetX * uiScale, gy + kPose.OffsetY * uiScale), tint, kPose.Rotation,
                    origin, new Vector2(bossScale * kPose.ScaleX, bossScale * kPose.ScaleY), fx, 0f);
            }
            return;
        }

        // Standard & Mythic Enemies (All 19 mapped to transparent Rodin sprites!)
        var pose = KeyframeAnimator.EvaluateEnemy(st.Action, def.IsFloating, st.AnimTime, st.ActionTimer, st.ActionDuration, tr.Facing);
        var (file, frame) = MapEnemySprite(ec.EnemyId, st.Action == FighterAction.LightAttack1);
        var tex = LoadTexture("Sprites", file);
        if (tex != null)
        {
            var reg = SliceStrip(tex, frame);
            var origin = new Vector2(reg.Source.Width * 0.5f, reg.Source.Height - 4f);
            // Enemy sprites face LEFT naturally; flip when facing RIGHT
            var fx = tr.Facing > 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            float eScale = 0.70f * tr.Scale * uiScale;
            batch.Draw(reg, new Vector2(sx + pose.OffsetX * uiScale, gy + pose.OffsetY * uiScale), tint, pose.Rotation,
                origin, new Vector2(eScale * pose.ScaleX, eScale * pose.ScaleY), fx, 0f);
        }

        // Compact world-space HP bar for damaged non-boss foes
        if (!ec.IsBoss && vit.Hp > 0f && vit.Hp < vit.MaxHp)
        {
            float bw = 38f * tr.Scale * uiScale;
            float ratio = Math.Clamp(vit.Hp / vit.MaxHp, 0f, 1f);
            float barY = gy - 78f * tr.Scale * uiScale;
            batch.FillRect(new Rect(sx - bw * 0.5f, barY, bw, 5 * uiScale), new Color(10, 10, 14, 220));
            batch.FillRect(new Rect(sx - bw * 0.5f, barY, bw * ratio, 5 * uiScale), Color.FromHex("#E63946"));
        }
    }

    private void DrawNpc(SpriteBatch batch, CombatSimulation sim, Entity e, float camX, float shakeY, float uiScale)
    {
        ref var tr = ref sim.World.Get<Transform25D>(e);
        ref var npc = ref sim.World.Get<NpcComponent>(e);
        float sx = (tr.X - camX) * uiScale;
        float sy = (tr.Z + shakeY) * uiScale;

        DrawGroundShadow(batch, sx, sy + 2, 18f * uiScale);

        var pose = KeyframeAnimator.EvaluateNpc(npc.AnimTime, npc.CheerTimer > 0f);
        var tex = LoadTexture("Sprites", "npcs_nusantara.png");
        if (tex != null)
        {
            var reg = SliceStrip(tex, (int)npc.Kind);
            var origin = new Vector2(reg.Source.Width * 0.5f, reg.Source.Height - 4f);
            var fx = tr.Facing < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            float sc = 0.68f * uiScale;
            batch.Draw(reg, new Vector2(sx, sy + pose.OffsetY * uiScale), Color.White, pose.Rotation, origin,
                new Vector2(sc * pose.ScaleX, sc * pose.ScaleY), fx, 0f);
        }

        // Cheering NPC speech bubble when comboing nearby!
        if (npc.CheerTimer > 0f && !string.IsNullOrEmpty(npc.ShoutText))
        {
            float bw = npc.ShoutText.Length * 7.2f * uiScale + 14;
            float bx = sx - bw * 0.5f;
            float by = sy - 86 * uiScale;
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

        DrawGroundShadow(batch, sx, sy + 2, 24f * uiScale);
        var tex = LoadTexture("Sprites", "props_pickups.png");
        if (tex != null)
        {
            int frame = p.Kind switch
            {
                PropKind.GerobakBakso or PropKind.WarungPecel => 0,
                PropKind.PetiPusaka or PropKind.BatuCandi or PropKind.LenteraBambu => 1,
                _ => 2
            };
            var reg = SliceStrip(tex, frame);
            var origin = new Vector2(reg.Source.Width * 0.5f, reg.Source.Height - 4f);
            Color tint = p.HitFlash > 0f ? new Color(255, 185, 140, 255) : Color.White;
            float sc = (frame == 0 ? 0.72f : 0.62f) * uiScale;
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
                var reg = SliceStrip(tex, 3); // Steaming Nasi Goreng + Sate Ayam + Es Cendol platter!
                var origin = new Vector2(reg.Source.Width * 0.5f, reg.Source.Height - 4f);
                float sc = 0.44f * uiScale;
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
            case 2: // Spinning golden Kampak Naga 212!
                float ang = timeSec * 22f;
                Vector2 a = new(sx + MathF.Cos(ang) * 18 * uiScale, sy + MathF.Sin(ang) * 18 * uiScale);
                Vector2 b = new(sx - MathF.Cos(ang) * 18 * uiScale, sy - MathF.Sin(ang) * 18 * uiScale);
                batch.FillCircle(new Vector2(sx, sy), 14 * uiScale, new Color(242, 183, 5, 165));
                batch.DrawLine(a, b, Color.White);
                batch.FillCircle(new Vector2(sx, sy), 7 * uiScale, Color.FromHex("#FEF08A"));
                break;
            case 3: // Flying enchanted glowing Skripsi Book!
                batch.FillRect(new Rect(sx - 11 * uiScale, sy - 8 * uiScale, 22 * uiScale, 16 * uiScale), Color.FromHex("#FEF3C7"));
                batch.DrawRect(new Rect(sx - 11 * uiScale, sy - 8 * uiScale, 22 * uiScale, 16 * uiScale), Color.FromHex("#F59E0B"));
                break;
            case 4: // Gaban blazing Photon Beam!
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

        // 1. Hero & Boss Dynamic Rim-Aura Halos
        for (int i = 0; i < sim.HeroEntities.Count; i++)
        {
            var he = sim.HeroEntities[i];
            if (!sim.World.IsAlive(he)) continue;
            ref var tr = ref sim.World.Get<Transform25D>(he);
            ref var hc = ref sim.World.Get<HeroComponent>(he);
            ref var vit = ref sim.World.Get<FighterVitals>(he);
            var def = HeroCatalog.Get(hc.HeroId);
            float sx = (tr.X - camX) * uiScale;
            float sy = (tr.Z - tr.Y - 34f + shakeY) * uiScale;
            float r = (vit.UltimateGauge >= 100f ? 52f + MathF.Sin(timeSec * 9f) * 8f : 32f) * uiScale;
            batch.DrawStretched(glowReg, new Vector2(sx - r, sy - r), new Vector2(r * 2, r * 2),
                new Color(def.WeaponGlow.R, def.WeaponGlow.G, def.WeaponGlow.B, vit.UltimateGauge >= 100f ? (byte)110 : (byte)48));
        }

        // 2. THICK TAPERED PLASMA WEAPON SLASH RIBBONS!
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

                // Hot white inner plasma core ribbon
                Vector2 core0 = new(sx + MathF.Cos(a0) * (rad - thick0 * 0.42f), sy + MathF.Sin(a0) * (rad - thick0 * 0.42f) * 0.56f);
                Vector2 core1 = new(sx + MathF.Cos(a1) * (rad - thick1 * 0.42f), sy + MathF.Sin(a1) * (rad - thick1 * 0.42f) * 0.56f);
                batch.FillQuad(out0, out1, core1, core0, new Color(255, 255, 255, (int)(alpha * 195)), 0f);
            }
        }

        // 3. ANIME HIT-IMPACT STARBURST CROSS-FLARES!
        for (int i = 0; i < sim.ImpactFlares.Count; i++)
        {
            var fl = sim.ImpactFlares[i];
            float alpha = Math.Clamp(fl.Life / fl.MaxLife, 0f, 1f);
            float sx = (fl.X - camX) * uiScale;
            float sy = (fl.Y + shakeY) * uiScale;
            float r = fl.Radius * uiScale * (1.25f - alpha * 0.35f);

            batch.DrawStretched(glowReg, new Vector2(sx - r, sy - r), new Vector2(r * 2, r * 2),
                new Color(fl.Color.R, fl.Color.G, fl.Color.B, (byte)(alpha * 185)));

            // 4-point sharp anime hit starburst rays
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

        // 4. CRACKLING ELECTRIC / VOLCANIC LIGHTNING BOLTS!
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

        // 5. EXPANDING GROUND SHOCKWAVE RINGS!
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
                // Live rain puddle splash rings on the wet road!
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
                    float depth = i % 3 == 0 ? 1.35f : 0.7f; // Foreground parallax depth sparks!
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
        // Signature Element: Backlit Wayang Kulit Golden-Crimson Shadow Theater Cut-In with Real Painted Hero Art!
        batch.FillRect(new Rect(0, 0, w, h), new Color(11, 9, 14, 215));
        float bandTop = h * 0.21f;
        float bandH = h * 0.50f;
        batch.FillRect(new Rect(0, bandTop, w, bandH), Color.FromHex("#5B1118"));
        batch.FillRect(new Rect(0, bandTop + 6, w, bandH - 12), Color.FromHex("#9A3412"));
        batch.FillRect(new Rect(0, bandTop, w, 5), Color.FromHex("#F2B705"));
        batch.FillRect(new Rect(0, bandTop + bandH - 5, w, 5), Color.FromHex("#F2B705"));

        // Diagonal arcade speedlines across the crimson band
        for (int s = 0; s < 14; s++)
        {
            float ly = bandTop + 12 + (s * 19f * uiScale) % (bandH - 24);
            float lx = ((s * 123f + timeSec * 820f) % (w + 180)) - 90f;
            batch.FillRect(new Rect(lx, ly, 95 * uiScale, 2.2f), new Color(254, 240, 138, 70));
        }

        // Golden Garuda Sunburst Mandala rays behind portrait
        Vector2 center = new(126f * uiScale, bandTop + bandH * 0.5f);
        batch.FillCircle(center, 78f * uiScale, Color.FromHex("#FDE047"));
        for (int r = 0; r < 18; r++)
        {
            float ang = r * (MathF.PI / 9f) + timeSec * 2.4f;
            batch.DrawLine(center, center + new Vector2(MathF.Cos(ang) * 180f * uiScale, MathF.Sin(ang) * 180f * uiScale), Color.FromHex("#F2B705"));
        }

        // Real Rodin Painted Hero Portrait framed in Double-Bezel Majapahit Gold!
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
