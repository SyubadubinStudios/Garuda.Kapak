using Blitz.Net.Mathematics;

namespace GarudaKapak.Core.Data;

public sealed record MountDef(
    MountId Id,
    string Name,
    LocalizedText Subtitle,
    LocalizedText AttackName,
    LocalizedText Lore,
    Color PrimaryColor,
    Color SecondaryColor,
    Color AuraColor,
    float MaxHp,
    float SpeedBonus,
    float AttackDamage,
    float AttackRange,
    float Knockback,
    bool CanHover,
    bool FiresProjectile,
    Color ProjectileColor);

public static class MountCatalog
{
    public static readonly MountDef[] All =
    [
        new MountDef(
            Id: MountId.KudaSandelwood,
            Name: "Kuda Sandelwood",
            Subtitle: new("Kuda Perang Sumba Kilat", "Swift Sumba Warhorse"),
            AttackName: new("Terjangan Tapal Petir", "Thunder Hoof Charge"),
            Lore: new(
                "Kuda tangguh legendaris dari padang sabana Sumba. Kecepatan larinya melampaui angin dan tendangannya menerbangkan barisan musuh.",
                "A legendary warhorse from the savannas of Sumba. Its blistering charge tramples enemy formations effortlessly."),
            PrimaryColor: Color.FromHex("#92400E"),
            SecondaryColor: Color.FromHex("#FDE68A"),
            AuraColor: Color.FromHex("#F59E0B"),
            MaxHp: 110f, SpeedBonus: 62f, AttackDamage: 32f, AttackRange: 56f, Knockback: 145f,
            CanHover: false, FiresProjectile: false, ProjectileColor: Color.FromHex("#F59E0B")),

        new MountDef(
            Id: MountId.KerbauRaksasa,
            Name: "Kerbau Raksasa",
            Subtitle: new("Banteng Baja Toraja", "Armored Toraja Titan"),
            AttackName: new("Serudukan Tanduk Gempa", "Quake Horn Gore"),
            Lore: new(
                "Kerbau keramat bertanduk emas yang kulitnya sekeras batu andesit. Mampu menerobos kepungan monster berat tanpa goyah.",
                "A sacred golden-horned titan buffalo whose hide shrugs off heavy blows while goring crowds with seismic shockwaves."),
            PrimaryColor: Color.FromHex("#475569"),
            SecondaryColor: Color.FromHex("#F2B705"),
            AuraColor: Color.FromHex("#F97316"),
            MaxHp: 165f, SpeedBonus: 28f, AttackDamage: 46f, AttackRange: 64f, Knockback: 190f,
            CanHover: false, FiresProjectile: false, ProjectileColor: Color.FromHex("#F97316")),

        new MountDef(
            Id: MountId.KomodoTempur,
            Name: "Komodo Tempur",
            Subtitle: new("Naga Purba Pulau Komodo", "Armored Komodo Dragon"),
            AttackName: new("Semburan Bisa Purba", "Venom Spit & Tail Whip"),
            Lore: new(
                "Kadal purba raksasa berzirah perang Nusantara. Ekornya menyapu musuh di belakang dan semburan bisanya melumpuhkan barisan depan.",
                "A battle-armored ancient Komodo dragon whose whip tail sweeps flanks while corrosive venom melts enemy lines."),
            PrimaryColor: Color.FromHex("#3F6212"),
            SecondaryColor: Color.FromHex("#84CC16"),
            AuraColor: Color.FromHex("#A3E635"),
            MaxHp: 135f, SpeedBonus: 36f, AttackDamage: 38f, AttackRange: 130f, Knockback: 120f,
            CanHover: false, FiresProjectile: true, ProjectileColor: Color.FromHex("#84CC16")),

        new MountDef(
            Id: MountId.GarudaMuda,
            Name: "Garuda Muda",
            Subtitle: new("Sayap Emas Kahyangan", "Golden Celestial Wings"),
            AttackName: new("Badai Bulu Emas", "Golden Feather Barrage"),
            Lore: new(
                "Burung sakti keturunan sang Garuda. Mampu melayang di atas rintangan dan menghujani musuh dengan bulu emas tajam berkilau.",
                "A sacred fledgling of the mythic Garuda. Capable of aerial hovering while unleashing razor-sharp golden feather volleys."),
            PrimaryColor: Color.FromHex("#D97706"),
            SecondaryColor: Color.FromHex("#FEF08A"),
            AuraColor: Color.FromHex("#FACC15"),
            MaxHp: 125f, SpeedBonus: 58f, AttackDamage: 40f, AttackRange: 155f, Knockback: 130f,
            CanHover: true, FiresProjectile: true, ProjectileColor: Color.FromHex("#FACC15")),

        new MountDef(
            Id: MountId.HarimauJawaMistis,
            Name: "Harimau Jawa Mistis",
            Subtitle: new("Roh Maung Penjaga Hutan", "Spectral Javanese Tiger"),
            AttackName: new("Cakaran Maung Gaib", "Phantom Tiger Pounce"),
            Lore: new(
                "Harimau Jawa mistis yang bangkit dari legenda hutan keramat. Serangan cakarnya menembus pertahanan dan meninggalkan jejak bara zamrud.",
                "A spectral Javanese tiger awakened from sacred forests. Its ferocious pounce shreds armor with ghostly emerald trails."),
            PrimaryColor: Color.FromHex("#EA580C"),
            SecondaryColor: Color.FromHex("#1E293B"),
            AuraColor: Color.FromHex("#10B981"),
            MaxHp: 130f, SpeedBonus: 66f, AttackDamage: 44f, AttackRange: 68f, Knockback: 155f,
            CanHover: false, FiresProjectile: false, ProjectileColor: Color.FromHex("#10B981")),

        new MountDef(
            Id: MountId.NagaLautSelatan,
            Name: "Naga Laut Selatan",
            Subtitle: new("Penjaga Samudra Zamrud", "Emerald Southern Sea Dragon"),
            AttackName: new("Napas Gelombang Samudra", "Tidal Wave Breath"),
            Lore: new(
                "Naga mistis berbalut ombak zamrud dari Pantai Selatan. Melayang anggun di atas tanah sambil menyemburkan pusaran air suci.",
                "A mystic emerald serpent of the Southern Sea. Glides effortlessly over the battlefield unleashing crashing tidal blasts."),
            PrimaryColor: Color.FromHex("#0D9488"),
            SecondaryColor: Color.FromHex("#5EEAD4"),
            AuraColor: Color.FromHex("#2DD4BF"),
            MaxHp: 155f, SpeedBonus: 54f, AttackDamage: 50f, AttackRange: 165f, Knockback: 165f,
            CanHover: true, FiresProjectile: true, ProjectileColor: Color.FromHex("#2DD4BF"))
    ];

    public static MountDef Get(MountId id) => All[(int)id];
}
