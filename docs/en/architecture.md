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

1. **Organic Seamless Parallax & 2.5D Road Layers (*Efros-Freeman Minimum-Error Quilting*)**: All 7 Rodin MCP panoramas (`bg_jakarta`, `bg_pasarmalam`, `bg_jungle`, `bg_borobudur`, `bg_ocean`, `bg_kuburan`, `bg_palace`) scroll at `0.24×` paired with 4 biome 2.5D roads (`road_jakarta`, `road_temple`, `road_nature`, `road_volcano`) scrolling at `1.0×` — mathematically seamless with zero join seams and zero bilateral mirror symmetry.
2. **Manifest-Driven `aldegad/sprite-gen` Multi-Frame Atlases (`SpriteAtlasManifest` + `KeyframeAnimator`)**:
   - **5 Heroes**: identity-locked 6-frame run cycles with soft-alpha unmix and `manifest.json` (`frame_layout` + native FPS).
   - **7 Unified 6-Frame Mounted Hero Atlases**: anatomically seated riders gripping reins/stirrups integrated directly with full 6-frame galloping, striding, and wingbeat mount cycles.
   - **6 Two-Row Enemy Atlases (`walk/ride` 6f + `attack` 4f)**: including *Geng Motor* (spinning tires + wheelie boost + dedicated motorcycle physics in `CombatSimulation`), unclipped volcanic *Maharaja Kala Naga*, *Preman*, *Genderuwo*, bound-ankle hopping *Pocong*, and *Mafia*.
3. **Layered Additive VFX, Unclipped Volumetric Dragon Fire & Dynamic Weather**: Live 28-segment volumetric magma fire breath streaming directly from *Maharaja Kala Naga*'s roaring jaws (never clipped by sprite bounds), tapered plasma slash ribbons, 4-point anime starburst flares, lightning bolts, 6-frame hero dash afterimages, motorcycle exhaust & road dust puffs, `ParticleSystem2D` SIMD spark/fire emitters (4,096 capacity each), rain puddle ripples, fireflies, lanterns, and foreground depth embers.
4. **2D Dynamic Lighting (`LightingSystem`)**: Real-time `Downscale = 3` HDR lightmap with dynamic point lights attached to heroes, bosses, and stage lanterns.
5. **Post-Processing (`PostProcessor`)**: `BloomEffect`, `VignetteEffect`, `ColorGradeEffect`, and optional retro arcade `ScanlineEffect` — all toggleable live in the Pause menu.

| Live 120 FPS Gameplay HUD & Unclipped Dragon Fire | Unified Mounted Combat vs Wheelie Geng Motor |
|---|---|
| ![Live 120 FPS Gameplay HUD](../screenshots/ui_gameplay_hud.png) | ![Mounted Combat](../screenshots/gameplay_mounted_combat.png) |

## 3. Performance & Memory Best Practices

- **Struct ECS Components**: Every entity component in `GarudaKapak.Core/Ecs/Components.cs` is a plain value-type `struct` stored in `Blitz.Net.Ecs.World` sparse sets — zero boxing, cache-friendly iteration.
- **Pre-Allocated Pooled VFX**: `SlashArcs`, `Afterimages`, `DamagePopups`, `Shockwaves`, `MeteorHazards`, and `_sortBuffer` reuse pre-sized lists across frames.
- **Zero-Allocation Audio Thread**: All 16 combat SFX clips and 6 Slendro/Pelog music loops are pre-rendered and prepared (`AudioMixer.Prepare`) at startup; the OpenAL audio callback renders stereo blocks with zero heap allocations.
- **Allocation-Free Networking**: `CoopNetworkSession` writes quantized player transforms directly into a reused `byte[256]` packet buffer via `ref struct BitWriter` / `BitReader`.
- **Headless Deterministic Testing**: `GarudaKapakGame.RunHeadless` and `SaveScreenshot` allow automated CI tests and reproducible visual regression screenshots without opening an interactive desktop window.
