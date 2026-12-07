# PLAN.md — Garuda Kapak: Legenda Nusantara

> **Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios**  
> **Created by Ariana Mischa Fadhila of Syubadubin Studios**

---

## 1. Vision & Creative Direction

**Garuda Kapak: Legenda Nusantara** is a high-octane 2.5D belt-scrolling Beat 'em Up / Hack & Slash built on **.NET 10**, **Avalonia UI**, and **Blitz.Net** (multithreaded software rasterizer, ECS, 2D dynamic lighting, SIMD particles, procedural audio mixer, and UDP networking).

Inspired by *Golden Axe*, *Cadillacs and Dinosaurs*, *Dungeons & Dragons: Shadow over Mystara*, *Streets of Rage 4*, and *Dragon's Crown*, the game fuses Indonesian folklore (*wayang*, Majapahit motifs, mystical *pusaka* relics, regional spirits) with contemporary urban Nusantara action.

### Signature Creative Pillars
1. **Wayang Shadow-Theater Ultimate Cut-Ins**: Triggering an Ultimate (*Sumpah Nusantara*) snaps the arena into a golden backlit *wayang kulit* silhouette burst with calligraphy banners and hitstop impact.
2. **Fluid 2.5D Belt-Scrolling Combat**: Ground combos, launchers, **Air Combos**, **Grab & Throw**, **Parry / Counter** flash windows, dash afterimages, **Team Combos**, and a stylish rank meter (*D: Pemula → SSS: GARUDA!*).
3. **Six Rideable Nusantara Mounts**: *Kuda Sandelwood*, *Kerbau Raksasa*, *Komodo Tempur*, *Garuda Muda*, *Harimau Jawa Mistis*, and *Naga Laut Selatan* — each with unique movement physics and signature mount attacks.
4. **Animated Story Cinematics & Side-Scrolling Credits**: Multi-scene animated Opening Story, pre-stage briefings, boss entrance & multi-phase transformation cutscenes, and a classic arcade **side-scrolling Nusantara parallax credit march** celebrating **Ariana Mischa Fadhila — Syubadubin Studios**.
5. **Deep Replayability**: 10 Main Stages + Secret Stage (*Kahyangan Garuda*), Survival Arena, Boss Rush, New Game Plus (NG+), **Roguelike Expedition Mode** (draft 1-of-3 mystical Nusantara Relics between waves), RPG Progression with persistent saves, and 4-Player Co-op (AI Squad + Local + LAN/UDP).

---

## 2. Architecture Overview

```text
GarudaKapak.sln
├── src/GarudaKapak.Core         # .NET 10 + Blitz.Net + Blitz.Net.Audio + Blitz.Net.Networking
│   ├── Data/                    # Heroes, Enemies, Mounts, Stages, Relics, Story Scripts, EN/ID Localization
│   ├── Ecs/                     # Struct Components & Zero-Allocation ECS Pools/Systems
│   ├── Combat/                  # Combos, Air Juggle, Grab/Throw, Parry, Skills, Team Ultimate, Style Rank
│   ├── World/                   # 11 Stages, Wave Director, Weather, 2D Lighting, Parallax & Articulated Renderer
│   ├── Audio/                   # Nusantara Slendro/Pelog StepSequencer BGM + SfxSynth + OpenAL/Null bridge
│   ├── Progression/             # RPG XP/Leveling, Pusaka Upgrades, Roguelike Relics, JSON Persistence
│   ├── Networking/              # 4P Co-op UDP NetServer / NetClient + State Snapshot Sync
│   └── Engine/                  # GarudaKapakGame (Blitz.Net.Game hostable on Desktop & Headless)
├── src/GarudaKapak.Desktop      # .NET 10 + Avalonia UI + Blitz.Net.Avalonia + Blitz.Net.Audio.OpenAL
│   ├── Assets/Art/              # Custom 2D painted art generated via Rodin MCP (GPT Image Flare)
│   ├── Styles/                  # Nusantara Double-Bezel Theme (ObsidianKeris, GarudaGold, MerapiEmber, NusantaraJade)
│   └── Views/ & ViewModels/     # Title, Story Cinema, Hero Select, Nusantara Map, Live HUD, Upgrades, Bestiary, Co-op, Credits
└── src/GarudaKapak.Tests        # Automated xUnit Verification (Combat, Boss Phases, Mounts, Audio, Networking, Headless Render)
```

---

## 3. Development Milestones

| Phase | Milestone | Key Deliverables |
|---|---|---|
| **Phase 1** | Foundation & Visual Identity | Roadmap (`PLAN.md`, `Progress.md`), Rodin MCP bespoke 2D art assets (Title Key Art, Story Scenes, 5 Hero Portraits, Stage Backdrops, Boss & Mount Art). |
| **Phase 2** | Solution Scaffold & Game Catalogs | `.NET 10` multi-project solution, complete data catalogs for all 5 Heroes, 6 Mounts, 19 Enemies, 11 Stages, Relics, Story Scripts, and full EN/ID Localization. |
| **Phase 3** | ECS Combat, AI, Mounts, Bosses & Audio | 2.5D belt-scroller physics, Light/Heavy/Air combos, Grab & Throw, Counter/Parry, Team/Ultimate combos, 3-phase Maharaja Kala Naga boss transformation, 6 Mounts, RPG progression, Roguelike Expedition boons, 4P LAN/UDP Co-op networking, and Nusantara Gamelan-Synth audio engine. |
| **Phase 4** | Rendering, Lighting, VFX & Cinematics | Multi-layer parallax backgrounds fusing Rodin art + procedural landmarks, articulated animated fighters & mounts, slash arcs, SIMD particles (`ParticleSystem2D`), 2D dynamic lighting & bloom/vignette/color-grading, dynamic weather, Opening Story & in-game cutscenes, and Side-Scrolling Credits march. |
| **Phase 5** | Premium Avalonia UI & Live HUD | Double-Bezel Nusantara UI shell: Title screen, Opening Story player, Hero Select + Squad setup, Interactive Nusantara Archipelago Stage Map, Live Combat HUD, Boss Splash & Relic Draft overlays, RPG Upgrade Armory, Bestiary Encyclopedia, Co-op Lobby, Settings (EN/ID, Audio, Graphics), and Credits screen. |
| **Phase 6** | Testing, Optimization & Screenshots | Full xUnit test suite, allocation/performance audit (60–120 FPS target), automated screenshot capture of key scenes into `docs/screenshots/`. |
| **Phase 7** | Bilingual Documentation & Final Polish | Comprehensive `README.md` (EN), `README.id.md` (ID), `docs/en/*`, `docs/id/*` with embedded screenshots and full build/test verification. |

---

## 4. Performance & Memory Engineering Goals

- **Frame Rate**: 60–120 FPS deterministic fixed-timestep simulation (`60 Hz` combat logic, uncapped/vsync-paced render via Avalonia compositor + `BlitzView`).
- **Memory Discipline**: Struct-based ECS components (`Blitz.Net.Ecs.World`), preallocated particle buffers (`ParticleSystem2D`), pre-baked audio clips (`AudioMixer.Prepare`), pooled VFX/damage popups, cached `Texture2D` assets, zero per-frame LINQ allocations in hot Update/Draw loops.
- **Headless Testability**: Full `Game.RunHeadless` & `Game.SaveScreenshot` compatibility for automated CI verification and deterministic rendering checks.
