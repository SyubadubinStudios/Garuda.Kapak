using Blitz.Net.Mathematics;

namespace GarudaKapak.Core.Data;

public sealed record StageWaveDef(
    float TriggerX,
    EnemyId[] Enemies,
    MountId? SpawnMount = null,
    bool IsBossWave = false,
    string? BossTitleId = null,
    string? BossTitleEn = null);

public sealed record StageDef(
    int Number,
    string Id,
    LocalizedText Name,
    LocalizedText Region,
    LocalizedText IntroSpeaker,
    LocalizedText IntroLine,
    LocalizedText BossTaunt,
    string BackdropAsset,
    string RoadAsset,
    WeatherKind Weather,
    Color AmbientLight,
    Color GroundTopColor,
    Color GroundBottomColor,
    Color AccentLightColor,
    float MapX,
    float MapY,
    int RecommendedLevel,
    bool IsSecret,
    EnemyId BossId,
    MountId FeaturedMount,
    StageWaveDef[] Waves);

public static class StageCatalog
{
    public static readonly StageDef[] All =
    [
        new StageDef(
            1, "jakarta",
            new("Kampung Kumuh Jakarta", "Jakarta Slums"),
            new("DKI Jakarta · Senja Hujan", "Jakarta · Rainy Dusk"),
            new("Joni STM", "Joni STM"),
            new("Gerbang gaib meledak di atas Monas! Preman dan geng motor dirasuki asap hitam — kita bersihkan kampung ini sekarang!",
                "A spectral rift tore open above Monas! Street thugs and bikers are possessed by dark mist — let's clear our turf!"),
            new("BOS PREMAN: 'Kalian pikir tongkat besi bisa hentikan kami?! HABISI MEREKA!'",
                "BOSS PREMAN: 'Think an iron pipe can stop us?! CRUSH THEM ALL!'"),
            "bg_jakarta.png", "road_jakarta.png", WeatherKind.MonsoonRain,
            AmbientLight: new Color(160, 145, 185),
            GroundTopColor: Color.FromHex("#282334"),
            GroundBottomColor: Color.FromHex("#14111C"),
            AccentLightColor: Color.FromHex("#F59E0B"),
            MapX: 0.24f, MapY: 0.62f, RecommendedLevel: 1, IsSecret: false,
            BossId: EnemyId.Preman, FeaturedMount: MountId.KudaSandelwood,
            Waves:
            [
                new(260f, [EnemyId.Preman, EnemyId.Preman, EnemyId.GengMotor]),
                new(760f, [EnemyId.Preman, EnemyId.GengMotor, EnemyId.Pocong, EnemyId.Preman], MountId.KudaSandelwood),
                new(1280f, [EnemyId.Preman, EnemyId.GengMotor, EnemyId.GengMotor], IsBossWave: true,
                    BossTitleId: "BOS PREMAN & GENG MOTOR", BossTitleEn: "CRIME BOSS & BIKER CREW")
            ]),

        new StageDef(
            2, "pasar_malam",
            new("Pasar Malam", "Night Market Carnival"),
            new("Jawa Barat · Lentera Malam", "West Java · Lantern Night"),
            new("Surti", "Surti"),
            new("Lentera Pasar Malam berubah merah! Mafia gelap bersekutu dengan Pocong dan Bandar Narkoba!",
                "The Night Market lanterns turned crimson! Syndicate Mafia joined forces with Pocong spirits and underworld dealers!"),
            new("DON MAFIA: 'Pasar Malam ini milik Kala Naga! Bayar upeti atau lenyap!'",
                "MAFIA DON: 'This Night Market belongs to Kala Naga! Pay tribute or vanish!'"),
            "bg_pasarmalam.png", "road_jakarta.png", WeatherKind.LanternSparks,
            AmbientLight: new Color(195, 155, 130),
            GroundTopColor: Color.FromHex("#33222E"),
            GroundBottomColor: Color.FromHex("#1A1019"),
            AccentLightColor: Color.FromHex("#FB923C"),
            MapX: 0.30f, MapY: 0.65f, RecommendedLevel: 2, IsSecret: false,
            BossId: EnemyId.Mafia, FeaturedMount: MountId.KudaSandelwood,
            Waves:
            [
                new(260f, [EnemyId.Preman, EnemyId.Pocong, EnemyId.BandarNarkoba]),
                new(780f, [EnemyId.Mafia, EnemyId.Pocong, EnemyId.BandarNarkoba, EnemyId.Kuntilanak], MountId.KudaSandelwood),
                new(1300f, [EnemyId.Mafia, EnemyId.Pocong, EnemyId.BandarNarkoba], IsBossWave: true,
                    BossTitleId: "DON MAFIA & SIRKUS POCONG", BossTitleEn: "MAFIA DON & POCONG TROUPE")
            ]),

        new StageDef(
            3, "sawah_jateng",
            new("Sawah Jawa Tengah", "Central Java Rice Terraces"),
            new("Jawa Tengah · Kabut Senja", "Central Java · Golden Mist"),
            new("Wiro Sableng", "Wiro Sableng"),
            new("Ha ha! Bau menyan dan kabut sawah ini tak asing! Wewe Gombel dan Genderuwo mulai mengganggu para petani!",
                "Ha ha! I know that twilight mist anywhere! Wewe Gombel and Genderuwo are terrorizing the rice terraces!"),
            new("GENDERUWO SAWAH: 'GRAAAH!! TANAH INI MILIK KEGELAPAN!'",
                "TERRACE GENDERUWO: 'GRAAAH!! THESE FIELDS BELONG TO SHADOW!'"),
            "bg_jungle.png", "road_nature.png", WeatherKind.GoldenMist,
            AmbientLight: new Color(210, 185, 135),
            GroundTopColor: Color.FromHex("#364526"),
            GroundBottomColor: Color.FromHex("#1D2614"),
            AccentLightColor: Color.FromHex("#FACC15"),
            MapX: 0.36f, MapY: 0.66f, RecommendedLevel: 3, IsSecret: false,
            BossId: EnemyId.Genderuwo, FeaturedMount: MountId.KerbauRaksasa,
            Waves:
            [
                new(260f, [EnemyId.Pocong, EnemyId.WeweGombel, EnemyId.Kuntilanak]),
                new(780f, [EnemyId.WeweGombel, EnemyId.Genderuwo, EnemyId.Palasik], MountId.KerbauRaksasa),
                new(1320f, [EnemyId.Genderuwo, EnemyId.WeweGombel, EnemyId.Pocong], IsBossWave: true,
                    BossTitleId: "RAJA GENDERUWO & WEWE GOMBEL", BossTitleEn: "TITAN GENDERUWO & WEWE GOMBEL")
            ]),

        new StageDef(
            4, "hutan_kalimantan",
            new("Hutan Kalimantan", "Kalimantan Rainforest"),
            new("Kalimantan · Rimba Zamrud", "Borneo · Emerald Canopy"),
            new("Habib Sorban", "Habib Sorban"),
            new("Rimba Kalimantan bergetar oleh amarah siluman. Tenangkan hati—Siluman Buaya dan Harimau Jadi-jadian mengintai di balik kabut.",
                "The Borneo rainforest trembles with corrupted guardians. Steady your spirit—River Crocodiles and Weretigers prowl ahead."),
            new("SILUMAN BUAYA: 'Rawa ini akan menelan kalian hidup-hidup!'",
                "RIVER CROCODILE: 'This swamp will swallow your bones whole!'"),
            "bg_jungle.png", "road_nature.png", WeatherKind.JungleFireflies,
            AmbientLight: new Color(135, 195, 160),
            GroundTopColor: Color.FromHex("#223828"),
            GroundBottomColor: Color.FromHex("#111F16"),
            AccentLightColor: Color.FromHex("#34D399"),
            MapX: 0.42f, MapY: 0.36f, RecommendedLevel: 4, IsSecret: false,
            BossId: EnemyId.SilumanBuaya, FeaturedMount: MountId.HarimauJawaMistis,
            Waves:
            [
                new(260f, [EnemyId.SilumanBuaya, EnemyId.HarimauJadiJadian, EnemyId.OrangBunian]),
                new(800f, [EnemyId.SilumanBuaya, EnemyId.HarimauJadiJadian, EnemyId.Palasik, EnemyId.Leak], MountId.HarimauJawaMistis),
                new(1340f, [EnemyId.SilumanBuaya, EnemyId.HarimauJadiJadian], IsBossWave: true,
                    BossTitleId: "PENJAGA RAWA & MACAN SILUMAN", BossTitleEn: "SWAMP TITAN & PHANTOM TIGER")
            ]),

        new StageDef(
            5, "borobudur",
            new("Situs Purbakala Borobudur", "Ancient Borobudur Temple"),
            new("Magelang · Senja Keramat", "Magelang · Sacred Twilight"),
            new("Wiro Sableng", "Wiro Sableng"),
            new("Stupa Borobudur memancarkan bara hitam! Garuda Hitam dan pasukan Leak turun untuk menghancurkan segel leluhur!",
                "The Borobudur stupas blaze with dark embers! Dark Garuda and Leak spirits descend to shatter the ancestral seal!"),
            new("GARUDA HITAM: 'SAYAP KEGELAPAN AKAN MENUTUPI MATAHARI NUSANTARA!'",
                "DARK GARUDA: 'WINGS OF SHADOW SHALL ECLIPSE THE SUN OF NUSANTARA!'"),
            "bg_borobudur.png", "road_temple.png", WeatherKind.SacredEmbers,
            AmbientLight: new Color(185, 155, 200),
            GroundTopColor: Color.FromHex("#3A3442"),
            GroundBottomColor: Color.FromHex("#1E1A24"),
            AccentLightColor: Color.FromHex("#F2B705"),
            MapX: 0.41f, MapY: 0.69f, RecommendedLevel: 5, IsSecret: false,
            BossId: EnemyId.GarudaHitam, FeaturedMount: MountId.GarudaMuda,
            Waves:
            [
                new(260f, [EnemyId.Leak, EnemyId.Banaspati, EnemyId.OrangBunian]),
                new(800f, [EnemyId.Leak, EnemyId.GarudaHitam, EnemyId.Banaspati, EnemyId.Genderuwo], MountId.GarudaMuda),
                new(1350f, [EnemyId.GarudaHitam, EnemyId.Leak, EnemyId.Banaspati], IsBossWave: true,
                    BossTitleId: "GARUDA HITAM & LEAK AGUNG", BossTitleEn: "DARK GARUDA & ARCH-LEAK")
            ]),

        new StageDef(
            6, "pantai_selatan",
            new("Pantai Selatan", "Mystic Southern Coast"),
            new("Samudra Hindia · Bulan Zamrud", "Southern Sea · Emerald Moon"),
            new("Surti", "Surti"),
            new("Ombak Pantai Selatan mengamuk di bawah bulan purnama! Naga Jawa bangkit dari palung laut!",
                "The Southern Sea surges beneath a glowing emerald moon! The Javanese Sea Dragon rises from the abyss!"),
            new("NAGA JAWA: 'GELOMBANG SAMUDRA AKAN MENGHAPUS JEJAK KALIAN!'",
                "JAVANESE DRAGON: 'THE TIDAL ABYSS SHALL ERASE YOUR LEGEND!'"),
            "bg_ocean.png", "road_temple.png", WeatherKind.OceanSquall,
            AmbientLight: new Color(125, 195, 195),
            GroundTopColor: Color.FromHex("#1F3B42"),
            GroundBottomColor: Color.FromHex("#0F2026"),
            AccentLightColor: Color.FromHex("#2DD4BF"),
            MapX: 0.46f, MapY: 0.77f, RecommendedLevel: 6, IsSecret: false,
            BossId: EnemyId.NagaJawa, FeaturedMount: MountId.NagaLautSelatan,
            Waves:
            [
                new(260f, [EnemyId.Kuntilanak, EnemyId.SilumanBuaya, EnemyId.OrangBunian]),
                new(820f, [EnemyId.NagaJawa, EnemyId.WeweGombel, EnemyId.SilumanBuaya], MountId.NagaLautSelatan),
                new(1360f, [EnemyId.NagaJawa, EnemyId.OrangBunian, EnemyId.Kuntilanak], IsBossWave: true,
                    BossTitleId: "NAGA JAWA SAMUDRA SELATAN", BossTitleEn: "SOUTHERN SEA JAVANESE DRAGON")
            ]),

        new StageDef(
            7, "kuburan_tua",
            new("Kuburan Tua", "Ancient Haunted Graveyard"),
            new("Jawa Timur · Kabut Arwah", "East Java · Phantom Fog"),
            new("Habib Sorban", "Habib Sorban"),
            new("Kabut tebal menyelimuti pusara tua. Ratu Kuntilanak dan Banaspati menghimpun arwah di sini — nyalakan cahaya penjaga!",
                "Dense fog blankets the ancient graves. Queen Kuntilanak and Banaspati rally restless spirits here — ignite the sacred light!"),
            new("RATU KUNTILANAK: 'HIHIHI... BERGABUNGLAH DENGAN MALAM ABADI...'",
                "QUEEN KUNTILANAK: 'HEEHEE... JOIN OUR ETERNAL NIGHT...'"),
            "bg_kuburan.png", "road_nature.png", WeatherKind.GraveyardFog,
            AmbientLight: new Color(130, 120, 175),
            GroundTopColor: Color.FromHex("#242031"),
            GroundBottomColor: Color.FromHex("#120F1A"),
            AccentLightColor: Color.FromHex("#C084FC"),
            MapX: 0.49f, MapY: 0.68f, RecommendedLevel: 7, IsSecret: false,
            BossId: EnemyId.Kuntilanak, FeaturedMount: MountId.HarimauJawaMistis,
            Waves:
            [
                new(260f, [EnemyId.Pocong, EnemyId.Kuntilanak, EnemyId.Palasik, EnemyId.Banaspati]),
                new(820f, [EnemyId.WeweGombel, EnemyId.Genderuwo, EnemyId.Banaspati, EnemyId.Leak], MountId.HarimauJawaMistis),
                new(1380f, [EnemyId.Kuntilanak, EnemyId.Banaspati, EnemyId.Pocong], IsBossWave: true,
                    BossTitleId: "RATU KUNTILANAK & BANASPATI", BossTitleEn: "QUEEN KUNTILANAK & BANASPATI")
            ]),

        new StageDef(
            8, "tambang_ilegal",
            new("Tambang Ilegal", "Illegal Obsidian Mine"),
            new("Sulawesi · Bara Industri", "Sulawesi · Industrial Ash"),
            new("Gaban", "Gaban"),
            new("Sensor fotonku mendeteksi jaringan Koruptor dan Hacker! Mereka menambang batu pusaka untuk membangkitkan kekuatan penuh Kala Naga!",
                "My photon sensors detect Corruptors and Hackers mining sacred obsidian to fuel Kala Naga's resurrection!"),
            new("BOS KORUPTOR: 'Uang, drone laser, dan sihir gelap — segalanya bisa kubeli!'",
                "TYCOON CORRUPTOR: 'Money, laser drones, dark magic — I bought them all!'"),
            "bg_palace.png", "road_volcano.png", WeatherKind.VolcanicAsh,
            AmbientLight: new Color(185, 130, 115),
            GroundTopColor: Color.FromHex("#3B2624"),
            GroundBottomColor: Color.FromHex("#1E1211"),
            AccentLightColor: Color.FromHex("#22D3EE"),
            MapX: 0.60f, MapY: 0.44f, RecommendedLevel: 8, IsSecret: false,
            BossId: EnemyId.Koruptor, FeaturedMount: MountId.KomodoTempur,
            Waves:
            [
                new(260f, [EnemyId.Hacker, EnemyId.Teroris, EnemyId.Mafia, EnemyId.BandarNarkoba]),
                new(840f, [EnemyId.Koruptor, EnemyId.Hacker, EnemyId.Teroris, EnemyId.GengMotor], MountId.KomodoTempur),
                new(1400f, [EnemyId.Koruptor, EnemyId.Hacker, EnemyId.Teroris], IsBossWave: true,
                    BossTitleId: "SINDIKAT KORUPTOR & CYBER-HACKER", BossTitleEn: "CORRUPTOR TYCOON & CYBER-HACKER")
            ]),

        new StageDef(
            9, "pulau_mistis",
            new("Pulau Mistis Nusantara", "Mystic Archipelago Isle"),
            new("Nusa Tenggara · Badai Petir", "Lesser Sunda · Thunder Gale"),
            new("Joni STM", "Joni STM"),
            new("Petir menyambar dari segala arah! Ini gerbang terakhir menuju Istana Kegelapan. Komodo Tempur siap kita tunggangi!",
                "Lightning tears the sky! This is the final gate before the Dark Citadel. Mount up on the Battle Komodo!"),
            new("PANGLIMA KEGELAPAN: 'Tidak ada satu pun pendekar yang selamat dari pulau ini!'",
                "SHADOW COMMANDER: 'No warrior leaves this cursed island alive!'"),
            "bg_ocean.png", "road_temple.png", WeatherKind.Thunderstorm,
            AmbientLight: new Color(145, 145, 205),
            GroundTopColor: Color.FromHex("#2A2D3E"),
            GroundBottomColor: Color.FromHex("#141621"),
            AccentLightColor: Color.FromHex("#60A5FA"),
            MapX: 0.69f, MapY: 0.74f, RecommendedLevel: 9, IsSecret: false,
            BossId: EnemyId.Teroris, FeaturedMount: MountId.KomodoTempur,
            Waves:
            [
                new(260f, [EnemyId.OrangBunian, EnemyId.GarudaHitam, EnemyId.Teroris, EnemyId.Hacker]),
                new(840f, [EnemyId.NagaJawa, EnemyId.HarimauJadiJadian, EnemyId.Genderuwo, EnemyId.Leak], MountId.KomodoTempur),
                new(1420f, [EnemyId.Teroris, EnemyId.OrangBunian, EnemyId.GarudaHitam], IsBossWave: true,
                    BossTitleId: "PANGLIMA BAYANGAN & ORANG BUNIAN", BossTitleEn: "SHADOW WARLORD & PHANTOM BUNIAN")
            ]),

        new StageDef(
            10, "istana_kegelapan",
            new("Istana Kegelapan", "Citadel of Darkness"),
            new("Kawah Purba · Takhta Kala Naga", "Ancient Caldera · Kala Naga's Throne"),
            new("Wiro Sableng", "Wiro Sableng"),
            new("Akhirnya kita tiba di jantung kegelapan! Maharaja Kala Naga menanti di puncak kawah. Satukan Sumpah Nusantara!",
                "At last — the heart of darkness! Maharaja Kala Naga awaits atop the volcanic throne. Unite the Oath of Nusantara!"),
            new("MAHARAJA KALA NAGA: 'SEMUT-SEMUT FANA! SAKSIKAN KEBANGKITAN PENGUASA NUSANTARA!'",
                "MAHARAJA KALA NAGA: 'MORTAL INSECTS! WITNESS THE TRUE SOVEREIGN OF NUSANTARA!'"),
            "bg_palace.png", "road_volcano.png", WeatherKind.EruptingInferno,
            AmbientLight: new Color(205, 120, 110),
            GroundTopColor: Color.FromHex("#3A1A1D"),
            GroundBottomColor: Color.FromHex("#1A0A0D"),
            AccentLightColor: Color.FromHex("#E63946"),
            MapX: 0.89f, MapY: 0.50f, RecommendedLevel: 10, IsSecret: false,
            BossId: EnemyId.MaharajaKalaNaga, FeaturedMount: MountId.GarudaMuda,
            Waves:
            [
                new(280f, [EnemyId.GarudaHitam, EnemyId.NagaJawa, EnemyId.Genderuwo, EnemyId.Hacker]),
                new(840f, [EnemyId.Banaspati, EnemyId.Leak, EnemyId.Koruptor, EnemyId.HarimauJadiJadian], MountId.GarudaMuda),
                new(1420f, [EnemyId.MaharajaKalaNaga], IsBossWave: true,
                    BossTitleId: "MAHARAJA KALA NAGA · FASE 1: RAJA IBLIS",
                    BossTitleEn: "MAHARAJA KALA NAGA · PHASE 1: DEMON KING")
            ]),

        new StageDef(
            11, "kahyangan_garuda",
            new("Secret Stage: Kahyangan Garuda", "Secret Stage: Celestial Garuda Sanctuary"),
            new("Langit Nusantara · Alam Pusaka", "Celestial Archipelago · Astral Realm"),
            new("Habib Sorban", "Habib Sorban"),
            new("Selamat datang di Kahyangan Garuda — ujian rahasia para legenda Nusantara! Semua tunggangan keramat bangkit di sini!",
                "Welcome to Kahyangan Garuda — the secret celestial trial of Nusantara legends! All sacred mounts awaken here!"),
            new("BAYANGAN LELUHUR: 'BUKTIKAN Kalian LAYAK MEMEGANG GARUDA KAPAK!'",
                "ANCESTRAL AVATAR: 'PROVE YOU ARE WORTHY OF THE GARUDA AXE!'"),
            "bg_borobudur.png", "road_temple.png", WeatherKind.CelestialPetals,
            AmbientLight: new Color(225, 200, 155),
            GroundTopColor: Color.FromHex("#3D314A"),
            GroundBottomColor: Color.FromHex("#1D1626"),
            AccentLightColor: Color.FromHex("#F2B705"),
            MapX: 0.52f, MapY: 0.16f, RecommendedLevel: 12, IsSecret: true,
            BossId: EnemyId.MaharajaKalaNaga, FeaturedMount: MountId.NagaLautSelatan,
            Waves:
            [
                new(280f, [EnemyId.GarudaHitam, EnemyId.NagaJawa, EnemyId.OrangBunian, EnemyId.HarimauJadiJadian], MountId.GarudaMuda),
                new(840f, [EnemyId.Genderuwo, EnemyId.Leak, EnemyId.Koruptor, EnemyId.Hacker, EnemyId.Banaspati], MountId.NagaLautSelatan),
                new(1440f, [EnemyId.MaharajaKalaNaga, EnemyId.GarudaHitam], IsBossWave: true,
                    BossTitleId: "UJIAN RAHASIA · KALA NAGA ASTRAL", BossTitleEn: "SECRET TRIAL · ASTRAL KALA NAGA")
            ])
    ];

    public static StageDef GetByIndex(int index) => All[Math.Clamp(index, 0, All.Length - 1)];
}
