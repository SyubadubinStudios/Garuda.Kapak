using Blitz.Net.Mathematics;

namespace GarudaKapak.Core.Data;

public sealed record EnemyDef(
    EnemyId Id,
    string Name,
    EnemyCategory Category,
    EnemyAiPattern AiPattern,
    LocalizedText Lore,
    Color PrimaryColor,
    Color SecondaryColor,
    Color GlowColor,
    float BaseHp,
    float BaseAttack,
    float MoveSpeed,
    float Scale,
    float AttackRange,
    float AttackCooldown,
    int XpReward,
    int GoldReward,
    bool IsFloating = false,
    bool IsBossCapable = false);

public static class EnemyCatalog
{
    public static readonly EnemyDef[] All =
    [
        // === MAKHLUK GAIB ===
        new(EnemyId.Kuntilanak, "Kuntilanak", EnemyCategory.MakhlukGaib, EnemyAiPattern.FloaterScreech,
            new("Arwah berbaju putih melayang dengan jeritan ultrasonik pembeku darah.", "Floating white-robed specter unleashing chilling sonic screeches."),
            Color.FromHex("#E2E8F0"), Color.FromHex("#1E1B4B"), Color.FromHex("#C084FC"),
            72f, 13f, 68f, 1.0f, 95f, 1.8f, 38, 22, IsFloating: true, IsBossCapable: true),

        new(EnemyId.Pocong, "Pocong", EnemyCategory.MakhlukGaib, EnemyAiPattern.HopperRush,
            new("Melompat secepat kilat untuk menubruk pahlawan dengan hentakan keramat.", "Relentless hopping shroud-spirit slamming into heroes at startling speed."),
            Color.FromHex("#F1F5F9"), Color.FromHex("#94A3B8"), Color.FromHex("#A7F3D0"),
            64f, 14f, 88f, 0.96f, 36f, 1.35f, 32, 18, IsBossCapable: true),

        new(EnemyId.Genderuwo, "Genderuwo", EnemyCategory.MakhlukGaib, EnemyAiPattern.HeavyBruiser,
            new("Raksasa berbulu gelap penunggu beringin tua yang menghantam tanah dengan gempa.", "Colossal shadow-furred banyan giant crushing the lane with earthquake slams."),
            Color.FromHex("#3B2820"), Color.FromHex("#991B1B"), Color.FromHex("#EF4444"),
            155f, 22f, 52f, 1.38f, 52f, 2.0f, 65, 42, IsBossCapable: true),

        new(EnemyId.Leak, "Leak", EnemyCategory.MakhlukGaib, EnemyAiPattern.DiveBomber,
            new("Siluman api berkepala menyala yang menyambar dari angkasa dengan bola kutukan.", "Blazing Balinese curse-spirit diving from above with fiery hex orbs."),
            Color.FromHex("#DC2626"), Color.FromHex("#FACC15"), Color.FromHex("#FB923C"),
            86f, 16f, 82f, 1.05f, 115f, 1.65f, 48, 30, IsFloating: true, IsBossCapable: true),

        new(EnemyId.Banaspati, "Banaspati", EnemyCategory.MakhlukGaib, EnemyAiPattern.ChargerRider,
            new("Bola api mistis hidup yang melesat membakar seluruh jalur pertarungan.", "Living spectral fireball rocketing across the lane in blazing infernos."),
            Color.FromHex("#EA580C"), Color.FromHex("#FEF08A"), Color.FromHex("#F97316"),
            80f, 18f, 108f, 1.05f, 44f, 1.5f, 46, 28, IsFloating: true, IsBossCapable: true),

        new(EnemyId.Palasik, "Palasik", EnemyCategory.MakhlukGaib, EnemyAiPattern.FloaterScreech,
            new("Makhluk mistis pemangsa tenaga dalam yang menembakkan kabut penguras energi.", "Spectral energy-drainer firing cursed violet wisps from mid-air."),
            Color.FromHex("#581C87"), Color.FromHex("#E879F9"), Color.FromHex("#D946EF"),
            76f, 15f, 74f, 0.98f, 120f, 1.9f, 44, 26, IsFloating: true),

        new(EnemyId.WeweGombel, "Wewe Gombel", EnemyCategory.MakhlukGaib, EnemyAiPattern.StealthTeleporter,
            new("Sosok kabut senja yang menghilang dan menyergap dari belakang dengan cakar panjang.", "Twilight mist apparition vanishing and ambushing from behind with wicked claws."),
            Color.FromHex("#4C1D95"), Color.FromHex("#F59E0B"), Color.FromHex("#A855F7"),
            94f, 17f, 78f, 1.12f, 44f, 1.55f, 52, 34, IsFloating: true, IsBossCapable: true),

        // === MITOLOGI ===
        new(EnemyId.GarudaHitam, "Garuda Hitam", EnemyCategory.Mitologi, EnemyAiPattern.DiveBomber,
            new("Bayangan gelap sang Garuda yang dirasuki Kala Naga, menyambar dengan cakar petir.", "Corrupted dark twin of the Garuda diving with obsidian lightning talons."),
            Color.FromHex("#1E1B4B"), Color.FromHex("#F43F5E"), Color.FromHex("#F43F5E"),
            135f, 21f, 96f, 1.28f, 125f, 1.6f, 75, 50, IsFloating: true, IsBossCapable: true),

        new(EnemyId.NagaJawa, "Naga Jawa", EnemyCategory.Mitologi, EnemyAiPattern.RangedShooter,
            new("Ular naga keramat bermahkota emas yang dirasuki kegelapan, menyemburkan api racun.", "Crowned Javanese serpent corrupted by shadow, unleashing venomous dragon breath."),
            Color.FromHex("#065F46"), Color.FromHex("#F2B705"), Color.FromHex("#10B981"),
            148f, 22f, 70f, 1.32f, 145f, 1.75f, 80, 54, IsBossCapable: true),

        new(EnemyId.SilumanBuaya, "Siluman Buaya", EnemyCategory.Mitologi, EnemyAiPattern.HeavyBruiser,
            new("Penjaga sungai Kalimantan bertubuh lapis sisik baja dengan gigitan mematikan.", "Armored river-guardian crocodile warrior with bone-crushing lunge jaws."),
            Color.FromHex("#166534"), Color.FromHex("#CA8A04"), Color.FromHex("#4ADE80"),
            138f, 20f, 64f, 1.26f, 48f, 1.65f, 68, 45, IsBossCapable: true),

        new(EnemyId.OrangBunian, "Orang Bunian", EnemyCategory.Mitologi, EnemyAiPattern.StealthTeleporter,
            new("Penghuni dimensi gaib yang bergerak secepat bayangan dengan keris kabut.", "Hidden-realm phantom blinking across space to strike with mist keris blades."),
            Color.FromHex("#0F766E"), Color.FromHex("#CCFBF1"), Color.FromHex("#2DD4BF"),
            98f, 18f, 94f, 1.02f, 46f, 1.4f, 58, 38, IsBossCapable: true),

        new(EnemyId.HarimauJadiJadian, "Harimau Jadi-jadian", EnemyCategory.Mitologi, EnemyAiPattern.ChargerRider,
            new("Pendekar siluman macan yang menerkam beruntun dengan cakaran berapi.", "Feral shapeshifting weretiger unleashing blistering multi-slash pounces."),
            Color.FromHex("#C2410C"), Color.FromHex("#18181B"), Color.FromHex("#FB923C"),
            122f, 19f, 102f, 1.18f, 48f, 1.3f, 66, 44, IsBossCapable: true),

        // === MUSUH MODERN ===
        new(EnemyId.GengMotor, "Geng Motor", EnemyCategory.MusuhModern, EnemyAiPattern.ChargerRider,
            new("Pengendara brutal bermotor knalpot berapi yang menerjang sepanjang jalanan.", "Reckless street biker roaring across the lane with flaming exhaust pipes."),
            Color.FromHex("#1E293B"), Color.FromHex("#EF4444"), Color.FromHex("#F97316"),
            78f, 15f, 128f, 1.08f, 52f, 1.55f, 36, 24, IsBossCapable: true),

        new(EnemyId.Preman, "Preman", EnemyCategory.MusuhModern, EnemyAiPattern.MeleeBrawler,
            new("Jawara pasar yang dirasuki kabut hitam, menyerang dengan pentungan paku.", "Dark-possessed street thug swinging spiked clubs and wild haymakers."),
            Color.FromHex("#334155"), Color.FromHex("#B45309"), Color.FromHex("#F59E0B"),
            68f, 12f, 72f, 1.02f, 36f, 1.35f, 28, 16, IsBossCapable: true),

        new(EnemyId.Mafia, "Mafia", EnemyCategory.MusuhModern, EnemyAiPattern.RangedShooter,
            new("Syndicate berjas gelap yang menembakkan rentetan peluru terkutuk dari jarak jauh.", "Sharp-suited syndicate enforcer firing cursed submachine bursts from range."),
            Color.FromHex("#18181B"), Color.FromHex("#DC2626"), Color.FromHex("#F87171"),
            84f, 15f, 68f, 1.02f, 150f, 1.85f, 42, 32, IsBossCapable: true),

        new(EnemyId.Koruptor, "Koruptor", EnemyCategory.MusuhModern, EnemyAiPattern.SummonerBuffer,
            new("Tikus berdasi berbalut aura rakus yang melempar koper uang peledak dan memperkuat bawahan.", "Greed-infused tycoon hurling explosive briefcases while buffing nearby minions."),
            Color.FromHex("#3F3F46"), Color.FromHex("#F2B705"), Color.FromHex("#FDE047"),
            128f, 17f, 58f, 1.15f, 130f, 2.2f, 70, 85, IsBossCapable: true),

        new(EnemyId.BandarNarkoba, "Bandar Narkoba", EnemyCategory.MusuhModern, EnemyAiPattern.RangedShooter,
            new("Penjahat jalanan yang melemparkan botol kabut beracun untuk melumpuhkan pahlawan.", "Underworld dealer lobbing toxic purple haze vials across the street."),
            Color.FromHex("#312E81"), Color.FromHex("#A3E635"), Color.FromHex("#84CC16"),
            90f, 16f, 70f, 1.04f, 135f, 1.9f, 48, 38),

        new(EnemyId.Teroris, "Teroris", EnemyCategory.MusuhModern, EnemyAiPattern.RangedShooter,
            new("Ekstremis bayangan yang melempar granat bara kejut di tengah kerumunan.", "Shadow extremist lobbing shock-ember grenades into crowded lanes."),
            Color.FromHex("#27272A"), Color.FromHex("#EA580C"), Color.FromHex("#FB923C"),
            96f, 19f, 74f, 1.06f, 145f, 1.95f, 54, 40, IsBossCapable: true),

        new(EnemyId.Hacker, "Hacker", EnemyCategory.MusuhModern, EnemyAiPattern.RangedShooter,
            new("Peretas cyber-dukun yang mengendalikan drone laser dan gelombang EMP ungu.", "Cyber-shaman hacker commanding plasma drones and violet EMP shockwaves."),
            Color.FromHex("#0F172A"), Color.FromHex("#06B6D4"), Color.FromHex("#22D3EE"),
            88f, 17f, 80f, 1.0f, 160f, 1.75f, 56, 46, IsBossCapable: true),

        // === FINAL BOSS ===
        new(EnemyId.MaharajaKalaNaga, "Maharaja Kala Naga", EnemyCategory.FinalBoss, EnemyAiPattern.KalaNagaBoss,
            new("Penguasa iblis kuno Nusantara dengan 3 Fase transformasi: Raja Iblis → Naga Raksasa → Naga + Gunung Meletus!",
                "Ancient demon sovereign of Nusantara with 3 terrifying phases: Demon King → Colossal Dragon → Dragon + Erupting Volcano!"),
            Color.FromHex("#1C0B13"), Color.FromHex("#E63946"), Color.FromHex("#F2B705"),
            980f, 28f, 76f, 1.72f, 145f, 1.45f, 500, 400, IsBossCapable: true)
    ];

    public static EnemyDef Get(EnemyId id) => All[(int)id];
}
