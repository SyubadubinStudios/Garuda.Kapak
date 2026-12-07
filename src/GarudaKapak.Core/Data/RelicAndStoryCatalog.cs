using Blitz.Net.Mathematics;

namespace GarudaKapak.Core.Data;

public sealed record RelicDef(
    string Id,
    LocalizedText Name,
    LocalizedText Effect,
    Color BadgeColor,
    float AttackBonusPct = 0f,
    float SpeedBonusPct = 0f,
    float MaxHpBonus = 0f,
    float MpRegenBonus = 0f,
    float CritBonusPct = 0f,
    float LifestealPct = 0f,
    float UltimateChargePct = 0f,
    bool LightningOnHit = false,
    bool FireOnHeavy = false);

public static class RelicCatalog
{
    public static readonly RelicDef[] All =
    [
        new("keris_gandring", new("Keris Empu Gandring", "Empu Gandring's Keris"),
            new("+25% Serangan & +15% Critical Hit", "+25% Attack Power & +15% Crit Chance"),
            Color.FromHex("#E63946"), AttackBonusPct: 0.25f, CritBonusPct: 0.15f),

        new("merah_delima", new("Mustika Merah Delima", "Ruby Delima Talisman"),
            new("+45 Max HP & 8% Lifesteal tiap kombo", "+45 Max HP & 8% Lifesteal on hit"),
            Color.FromHex("#F43F5E"), MaxHpBonus: 45f, LifestealPct: 0.08f),

        new("sayap_garuda", new("Bulu Emas Garuda", "Golden Garuda Plume"),
            new("+22% Kecepatan & +35% Isi Gauge Ultimate", "+22% Move Speed & +35% Ultimate Charge"),
            Color.FromHex("#F2B705"), SpeedBonusPct: 0.22f, UltimateChargePct: 0.35f),

        new("petir_212", new("Segel Petir 212", "212 Thunder Seal"),
            new("Setiap hit menyambar petir berantai (+15% ATK)", "Strikes trigger chain lightning (+15% ATK)"),
            Color.FromHex("#38BDF8"), AttackBonusPct: 0.15f, LightningOnHit: true),

        new("bara_merapi", new("Bara Merapi Abadi", "Eternal Merapi Ember"),
            new("Heavy Attack & Air Combo meledak api (+20% ATK)", "Heavy & Air attacks erupt in volcanic flame (+20% ATK)"),
            Color.FromHex("#F97316"), AttackBonusPct: 0.20f, FireOnHeavy: true),

        new("jamu_keraton", new("Jamu Keraton Sakti", "Royal Palace Elixir"),
            new("+60 Max HP & +50% Regenerasi MP/Chi", "+60 Max HP & +50% MP/Chi Regeneration"),
            Color.FromHex("#10B981"), MaxHpBonus: 60f, MpRegenBonus: 0.50f),

        new("kopiah_baja", new("Kopiah Baja Betawi", "Iron Betawi Cap"),
            new("+35 Max HP & +25% Critical Counter", "+35 Max HP & +25% Critical Counter"),
            Color.FromHex("#14B8A6"), MaxHpBonus: 35f, CritBonusPct: 0.25f),

        new("skripsi_suci", new("Naskah Lontar Emas", "Golden Lontar Manuscript"),
            new("+65% Regenerasi MP & +25% Isi Ultimate", "+65% MP Regeneration & +25% Ultimate Charge"),
            Color.FromHex("#A855F7"), MpRegenBonus: 0.65f, UltimateChargePct: 0.25f),

        new("taring_komodo", new("Taring Naga Komodo", "Komodo Dragon Fang"),
            new("+30% Damage Serangan & +10% Kecepatan", "+30% Attack Damage & +10% Move Speed"),
            Color.FromHex("#84CC16"), AttackBonusPct: 0.30f, SpeedBonusPct: 0.10f)
    ];
}

public sealed record StorySlide(
    string BackdropAsset,
    LocalizedText ChapterTag,
    LocalizedText Headline,
    LocalizedText Narration,
    Color TintColor,
    float PanDirectionX,
    float DurationSeconds);

public sealed record CreditEntry(
    LocalizedText Role,
    string Name,
    LocalizedText Note,
    Color Accent);

public static class StoryCatalog
{
    public static readonly StorySlide[] OpeningCinematic =
    [
        new(
            "story_rift.png",
            new("PROLOG · BABAK I", "PROLOGUE · ACT I"),
            new("RETAKAN ANTARA DUA ALAM", "THE RIFT BETWEEN TWO REALMS"),
            new("Ketika dunia modern Indonesia mulai melupakan nilai-nilai luhur, langit Jakarta terbelah oleh gerbang gaib berwarna merah darah. Makhluk legenda, arwah mistis, dan penjahat modern yang dirasuki kegelapan tumpah ruah ke seluruh Nusantara.",
                "When modern Indonesia began losing its noble values, a crimson supernatural rift tore open above Jakarta. Folklore spirits, ancient myths, and darkness-possessed syndicates flooded across the archipelago."),
            Color.FromHex("#E63946"), 1f, 7.5f),

        new(
            "story_kalanaga.png",
            new("PROLOG · BABAK II", "PROLOGUE · ACT II"),
            new("KEBANGKITAN MAHARAJA KALA NAGA", "AWAKENING OF MAHARAJA KALA NAGA"),
            new("Dari reruntuhan kerajaan purba yang terlupakan dan kawah berapi, bangkit sang penguasa iblis: Maharaja Kala Naga. Ia bersumpah menelan matahari Nusantara dalam malam abadi dan gunung meletus.",
                "From forgotten ancient ruins and erupting calderas rose the ancient demon sovereign: Maharaja Kala Naga. He swore to swallow Nusantara's sun beneath eternal darkness and volcanic wrath."),
            Color.FromHex("#F97316"), -1f, 7.5f),

        new(
            "title_keyart.png",
            new("PROLOG · BABAK III", "PROLOGUE · ACT III"),
            new("LIMA PENDEKAR HARAPAN INDONESIA", "FIVE UNLIKELY HEROES UNITE"),
            new("Joni STM dengan Tongkat Besinya, Wiro Sableng bersama Kampak Naga 212, Gaban sang Ksatria Pedang Cahaya, Surti penyihir Tongkat Kasti Sakti, dan Habib Sorban ahli tangkisan Golok — bersatu dalam Sumpah Garuda Kapak!",
                "Joni STM with his Iron Rod, Wiro Sableng bearing the 212 Dragon Axe, Gaban the Photon Sword Master, Surti with her Enchanted Kasti Bat, and Habib Sorban the Sacred Golok Counter Master — united under the Garuda Kapak Oath!"),
            Color.FromHex("#F2B705"), 0.7f, 8.0f)
    ];

    public static readonly StorySlide[] VictoryEnding =
    [
        new(
            "bg_borobudur.png",
            new("EPILOG · CAHAYA KEMBALI", "EPILOGUE · DAWN RETURNS"),
            new("GERBANG KEGELAPAN TERTUTUP", "THE DARK RIFT IS SEALED"),
            new("Dengan satu tebasan terakhir Sumpah Nusantara, Maharaja Kala Naga hancur menjadi abu cahaya. Kawah mereda, stupa Borobudur kembali bersinar keemasan, dan rakyat Indonesia menyambut fajar baru.",
                "With one final unified strike of the Nusantara Oath, Maharaja Kala Naga shattered into embers of light. The volcano calmed, Borobudur gleamed gold once more, and Indonesia greeted a new dawn."),
            Color.FromHex("#F2B705"), 0.8f, 7.0f),

        new(
            "title_keyart.png",
            new("EPILOG · LEGENDA ABADI", "EPILOGUE · ETERNAL LEGEND"),
            new("GARUDA KAPAK: LEGENDA NUSANTARA", "GARUDA KAPAK: LEGENDA NUSANTARA"),
            new("Lima pendekar melangkah menuju cakrawala Nusantara — siap menjawab panggilan kapan pun negeri membutuhkan. Terima kasih telah bermain!",
                "The five heroes march onward across the Nusantara horizon — ever ready whenever the archipelago calls. Thank you for playing!"),
            Color.FromHex("#10B981"), -0.6f, 6.5f)
    ];

    public static readonly CreditEntry[] SideScrollingCredits =
    [
        new(new("DIPERSEMBAHKAN OLEH", "PRESENTED BY"), "SYUBADUBIN STUDIOS",
            new("Karya Beat 'em Up Legenda Nusantara", "Nusantara Mythic Beat 'em Up"), Color.FromHex("#F2B705")),
        new(new("KREATOR, SUTRADARA & PENGEMBANG UTAMA", "CREATOR, DIRECTOR & LEAD DEVELOPER"), "Ariana Mischa Fadhila",
            new("Syubadubin Studios · Desain Game, Dunia & Visi Kreatif", "Syubadubin Studios · Game Design, World & Creative Vision"), Color.FromHex("#FACC15")),
        new(new("ARSITEKTUR ENGINE & GRAFIS", "ENGINE ARCHITECTURE & GRAPHICS"), ".NET 10 · Avalonia UI · Blitz.Net",
            new("Multithreaded Software Rasterizer, ECS, 2D Lighting, SIMD Particles", "Multithreaded Software Rasterizer, ECS, 2D Lighting, SIMD Particles"), Color.FromHex("#38BDF8")),
        new(new("SENI ILUSTRASI 2D & KONSEP", "2D ILLUSTRATION & KEY ART"), "Syubadubin Art Pipeline · Rodin MCP",
            new("Gaya Lukisan Tangan Nusantara · GPT Image Flare", "Hand-Painted Nusantara Style · GPT Image Flare"), Color.FromHex("#FB923C")),
        new(new("AUDIO & MUSIK GAMELAN SYNTH", "AUDIO & GAMELAN SYNTH SCORE"), "Blitz.Net.Audio · OpenAL Soft",
            new("Sekuenser Skala Slendro & Pelog Prosedural + SFX Tempur", "Procedural Slendro & Pelog Sequencer + Combat SFX"), Color.FromHex("#10B981")),
        new(new("LIMA PENDEKAR NUSANTARA", "THE FIVE NUSANTARA HEROES"), "Joni STM · Wiro Sableng · Gaban · Surti · Habib Sorban",
            new("Bersatu Membela Ibu Pertiwi", "United to Defend the Archipelago"), Color.FromHex("#E63946")),
        new(new("TERIMA KASIH KHUSUS", "SPECIAL THANKS"), "Seluruh Pecinta Game Arcade Indonesia",
            new("Golden Axe · Streets of Rage 4 · D&D Mystara · Dragon's Crown", "Inspired by Classic Arcade Beat 'em Up Legends"), Color.FromHex("#C084FC")),
        new(new("HAK CIPTA", "COPYRIGHT"), "© 2026 Ariana Mischa Fadhila · Syubadubin Studios",
            new("Tekan ESC atau ENTER untuk kembali ke Menu Utama", "Press ESC or ENTER to return to Main Menu"), Color.FromHex("#F2B705"))
    ];
}
