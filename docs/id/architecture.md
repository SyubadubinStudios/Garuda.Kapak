# Arsitektur & Optimasi Performa — Garuda Kapak: Legenda Nusantara

> **Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios**  
> [Read in English](../en/architecture.md)

---

## 1. Struktur Solusi Multi-Proyek

```text
GarudaKapak.slnx
├── src/GarudaKapak.Core         # Logika game .NET 10 + Rendering/Audio/Networking Blitz.Net
│   ├── Data/                    # HeroCatalog, MountCatalog, EnemyCatalog, StageCatalog, RelicAndStoryCatalog, Localization
│   ├── Ecs/                     # Komponen struct ECS (Transform25D, FighterVitals, FighterCombatState, MountComponent, dll.)
│   ├── Combat/                  # CombatSimulation (simulasi 2.5D belt-scroller, gelombang, 3 fase boss, style rank, pusaka)
│   ├── World/                   # NusantaraRenderer (latar parallax lukisan, karakter artikulasi, VFX, cuaca, kredit side-scroll)
│   ├── Audio/                   # NusantaraAudioEngine (BGM Gamelan Slendro/Pelog + SfxSynth + Reverb/Limiter)
│   ├── Progression/             # RpgProgressionManager (XP/Level, Upgrade Pusaka, simpan JSON lokal)
│   ├── Networking/              # CoopNetworkSession (Blitz.Net.Networking NetServer/NetClient/BitWriter/BitReader)
│   └── Engine/                  # GarudaKapakGame (Blitz.Net.Game dengan LightingSystem, PostProcessor, ParticleSystem2D)
├── src/GarudaKapak.Desktop      # Host Desktop Avalonia UI 11.3 + Blitz.Net.Avalonia + Blitz.Net.Audio.OpenAL
│   ├── Assets/Art/              # Seni 2D Nusantara lukisan tangan resolusi tinggi (Rodin MCP / GPT Image Flare)
│   ├── Styles/                  # NusantaraTheme.axaml (arsitektur Double-Bezel & palet warna khas Nusantara)
│   └── Views/                   # MainWindow (Title, Prolog Animasi, Pilih Hero, Peta Nusantara, Live HUD, Armory, Bestiary, Co-op, Kredit)
└── src/GarudaKapak.Tests        # Automated unit test xUnit
```

## 2. Pipeline Rendering, Animasi Keyframe & VFX (`Blitz.Net`)

`GarudaKapakGame` merender pada resolusi HD widescreen internal `800×450` yang di-upscale mulus ke jendela desktop oleh `BlitzView` (`ScaleMode.Fit`, penyalinan langsung premultiplied RGBA ke compositor Avalonia):

1. **Lapisan Latar Parallax & Jalan 2.5D Mulus (*Efros-Freeman Seamless Quilting*)**: Seluruh 7 panorama lukisan Rodin MCP (`bg_jakarta`, `bg_pasarmalam`, `bg_jungle`, `bg_borobudur`, `bg_ocean`, `bg_kuburan`, `bg_palace`) bergulir `0.24×` dipadukan dengan 4 jalan 2.5D (`road_jakarta`, `road_temple`, `road_nature`, `road_volcano`) bergulir `1.0×` — seluruhnya tanpa garis batas sambungan maupun efek cermin.
2. **Atlas Multi-Frame `aldegad/sprite-gen` + `SpriteAtlasManifest` & `KeyframeAnimator`**:
   - **5 Hero**: siklus lari 6-frame dengan *identity lock*, *soft-alpha unmix*, dan `manifest.json` (`frame_layout` + FPS).
   - **7 Atlas Penunggang-Mount Menyatu 6-Frame**: hero duduk secara anatomis di sanggurdi menyatu dengan gerakan galop/kepakan penuh mount.
   - **6 Atlas Musuh 2-Baris (`walk/ride` 6f + `attack` 4f)**: termasuk *Geng Motor* (roda berputar + *wheelie boost* + fisika melaju khusus di `CombatSimulation`), *Maharaja Kala Naga* Naga Vulkanik utuh tanpa tepi terpotong, *Preman*, *Genderuwo*, *Pocong* melompat, dan *Mafia*.
3. **VFX Aditif Berlapis, Api Volumetrik Naga & Cuaca Dinamis**: Semburan api magma volumetrik 28-segmen langsung dari rahang *Maharaja Kala Naga* (bebas terpotong kotak sprite), pita tebasan plasma bercahaya, kilatan bintang tumbukan anime (*starburst*), sambaran petir/kilat vulkanik, afterimage 6-frame dash hero, kepulan knalpot motor & debu langkah, partikel SIMD `ParticleSystem2D` (4.096 percikan + 4.096 api), hujan dengan riak genangan, kunang-kunang, lentera, dan bara api kedalaman latar depan.
4. **Pencahayaan 2D Dinamis (`LightingSystem`)**: Lightmap HDR (`Downscale = 3`) dengan titik cahaya dinamis mengikuti pahlawan, boss, dan lentera stage.
5. **Efek Pasca-Proses (`PostProcessor`)**: `BloomEffect`, `VignetteEffect`, `ColorGradeEffect`, serta `ScanlineEffect` bergaya arcade retro yang dapat dinyalakan/dimatikan langsung dari menu Jeda.

| Live HUD Gameplay 120 FPS & Api Volumetrik Kala Naga | Pertarungan Berkuda Menyatu vs Geng Motor |
|---|---|
| ![Live HUD Gameplay 120 FPS](../screenshots/ui_gameplay_hud.png) | ![Pertarungan Berkuda](../screenshots/gameplay_mounted_combat.png) |

## 3. Praktik Terbaik Performa & Efisiensi Memori

- **Komponen ECS Berbasis Struct**: Seluruh komponen di `GarudaKapak.Core/Ecs/Components.cs` adalah `struct` ringan di dalam sparse-set `Blitz.Net.Ecs.World` tanpa boxing.
- **Pooling VFX Tanpa Beban GC**: `SlashArcs`, `Afterimages`, `DamagePopups`, `Shockwaves`, `MeteorHazards`, dan `_sortBuffer` memakai ulang koleksi yang sudah dialokasikan.
- **Audio Bebas Alokasi di Thread Audio**: Seluruh 16 SFX tempur dan 6 musik Slendro/Pelog dirender dan dipersiapkan (`AudioMixer.Prepare`) saat aplikasi dimulai sehingga pemutaran audio saat bertarung bebas alokasi memori.
- **Networking Hemat Bandwidth**: `CoopNetworkSession` mengemas posisi dan aksi pemain secara terkuantisasi memakai `ref struct BitWriter` / `BitReader` ke buffer tetap `byte[256]`.
- **Pengujian Headless Deterministik**: `GarudaKapakGame.RunHeadless` dan `SaveScreenshot` memungkinkan pengujian otomatis dan pengambilan screenshot deterministik secara langsung.
