# Architecture & Performance Engineering — Garuda Kapak: Legenda Nusantara

> **Created by Ariana Mischa Fadhila of Syubadubin Studios**  
> [Baca dalam Bahasa Indonesia](../id/architecture.md)

---

## 1. Multi-Project Solution Structure

```text
GarudaKapak.slnx
├── src/GarudaKapak.Core         # Pure .NET 10 engine-agnostic game logic & Blitz.Net rendering/audio/net
│   ├── Data/                    # HeroCatalog, MountCatalog, EnemyCatalog, StageCatalog, RelicAndStoryCatalog, Localization
│   ├── Ecs/                     # Struct components (Transform25D, FighterVitals, FighterCombatState, MountComponent, etc.)
│   ├── Combat/                  # CombatSimulation (2.5D belt-scroller ECS, waves, boss phases, style rank, relics)
│   ├── World/                   # NusantaraRenderer (parallax painted backdrops, articulated entities, VFX, weather, credits)
│   ├── Audio/                   # NusantaraAudioEngine (Slendro/Pelog StepSequencer BGM + SfxSynth SFX + Reverb/Limiter)
│   ├── Progression/             # RpgProgressionManager (XP/leveling, Pusaka upgrades, JSON save)
│   ├── Networking/              # CoopNetworkSession (Blitz.Net.Networking NetServer/NetClient/BitWriter/BitReader)
│   └── Engine/                  # GarudaKapakGame (Blitz.Net.Game integrating LightingSystem, PostProcessor, ParticleSystem2D)
├── src/GarudaKapak.Desktop      # Avalonia UI 11.3 + Blitz.Net.Avalonia + Blitz.Net.Audio.OpenAL desktop host
│   ├── Assets/Art/              # High-resolution hand-painted 2D Nusantara art (Rodin MCP / GPT Image Flare)
│   ├── Styles/                  # NusantaraTheme.axaml (Double-Bezel architecture, Nusantara color tokens)
│   └── Views/                   # MainWindow (Title, Opening Story, Hero Select, Archipelago Map, Live HUD, Armory, Bestiary, Co-op, Credits)
└── src/GarudaKapak.Tests        # Automated xUnit verification suite
```

## 2. Rendering, Keyframe Animation & VFX Pipeline (`Blitz.Net`)

`GarudaKapakGame` renders at a crisp `800×450` HD internal widescreen framebuffer scaled cleanly to desktop resolutions via `BlitzView` (`ScaleMode.Fit`, straight premultiplied RGBA `memcpy` into Avalonia's compositor):

1. **Painted Parallax & Seamless 2.5D Road Layers**: Cached Rodin MCP panoramas (`bg_jakarta`, `bg_pasarmalam`, `bg_jungle`, `bg_borobudur`, `bg_ocean`, `bg_kuburan`, `bg_palace`) scrolling at `0.24×` camera speed paired with 4 hand-painted seamless 2.5D biome roads (`road_jakarta`, `road_temple`, `road_nature`, `road_volcano`) scrolling at `1.0×` speed.
2. **100% Rodin Transparent Keyframe Sprites & `KeyframeAnimator`**: All 5 heroes, 3-phase Maharaja Kala Naga, all 19 enemies, all 6 mounts, 4 friendly Nusantara NPCs (*Abang Bakso*, *Mbah Guru*, *Mbok Jamu*, *Warga Pelajar*), street props, and food pickups are packed into foot-baseline-aligned transparent sprite strips driven by `Blitz.Net.Animation.Keyframe<float>` + `Ease` squash/stretch/lean/bounce curves and grounded with flattened soft-ellipse shadows.
3. **Layered Additive VFX & Dynamic Weather**: Tapered luminous plasma weapon slash ribbons, 4-point anime hit-impact starburst flares, crackling electric/volcanic lightning bolts, real hero-sprite dash afterimages, ground dust puffs, `ParticleSystem2D` SIMD spark/fire emitters (4,096 capacity each), rain with puddle splash rings, fireflies, lanterns, and foreground depth embers.
4. **2D Dynamic Lighting (`LightingSystem`)**: Real-time `Downscale = 3` HDR lightmap with dynamic point lights attached to heroes, bosses, and stage lanterns.
5. **Post-Processing (`PostProcessor`)**: `BloomEffect`, `VignetteEffect`, `ColorGradeEffect`, and optional retro arcade `ScanlineEffect` — all toggleable live in the Pause menu.

![Live 120 FPS Gameplay HUD](../screenshots/ui_gameplay_hud.png)

## 3. Performance & Memory Best Practices

- **Struct ECS Components**: Every entity component in `GarudaKapak.Core/Ecs/Components.cs` is a plain value-type `struct` stored in `Blitz.Net.Ecs.World` sparse sets — zero boxing, cache-friendly iteration.
- **Pre-Allocated Pooled VFX**: `SlashArcs`, `Afterimages`, `DamagePopups`, `Shockwaves`, `MeteorHazards`, and `_sortBuffer` reuse pre-sized lists across frames.
- **Zero-Allocation Audio Thread**: All 16 combat SFX clips and 6 Slendro/Pelog music loops are pre-rendered and prepared (`AudioMixer.Prepare`) at startup; the OpenAL audio callback renders stereo blocks with zero heap allocations.
- **Allocation-Free Networking**: `CoopNetworkSession` writes quantized player transforms directly into a reused `byte[256]` packet buffer via `ref struct BitWriter` / `BitReader`.
- **Headless Deterministic Testing**: `GarudaKapakGame.RunHeadless` and `SaveScreenshot` allow automated CI tests and reproducible visual regression screenshots without opening an interactive desktop window.
