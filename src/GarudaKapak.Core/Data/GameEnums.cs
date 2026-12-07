namespace GarudaKapak.Core.Data;

public enum Language
{
    Indonesian,
    English
}

public enum HeroId
{
    JoniStm = 0,
    WiroSableng = 1,
    Gaban = 2,
    Surti = 3,
    HabibSorban = 4
}

public enum MountId
{
    None = -1,
    KudaSandelwood = 0,
    KerbauRaksasa = 1,
    KomodoTempur = 2,
    GarudaMuda = 3,
    HarimauJawaMistis = 4,
    NagaLautSelatan = 5
}

public enum EnemyCategory
{
    MakhlukGaib,
    Mitologi,
    MusuhModern,
    FinalBoss
}

public enum EnemyId
{
    // Makhluk Gaib
    Kuntilanak = 0,
    Pocong = 1,
    Genderuwo = 2,
    Leak = 3,
    Banaspati = 4,
    Palasik = 5,
    WeweGombel = 6,

    // Mitologi
    GarudaHitam = 7,
    NagaJawa = 8,
    SilumanBuaya = 9,
    OrangBunian = 10,
    HarimauJadiJadian = 11,

    // Musuh Modern
    GengMotor = 12,
    Preman = 13,
    Mafia = 14,
    Koruptor = 15,
    BandarNarkoba = 16,
    Teroris = 17,
    Hacker = 18,

    // Final Boss
    MaharajaKalaNaga = 19
}

public enum EnemyAiPattern
{
    MeleeBrawler,
    HopperRush,
    FloaterScreech,
    HeavyBruiser,
    RangedShooter,
    ChargerRider,
    StealthTeleporter,
    SummonerBuffer,
    DiveBomber,
    KalaNagaBoss
}

public enum WeatherKind
{
    ClearDusk,
    MonsoonRain,
    LanternSparks,
    GoldenMist,
    JungleFireflies,
    SacredEmbers,
    OceanSquall,
    GraveyardFog,
    VolcanicAsh,
    Thunderstorm,
    EruptingInferno,
    CelestialPetals
}

public enum GameModeKind
{
    StoryCampaign,
    SurvivalArena,
    BossRush,
    RoguelikeExpedition,
    NewGamePlus,
    CoopMultiplayer,
    SideScrollingCredits
}

public enum FighterAction
{
    Idle,
    Walk,
    Dash,
    Jump,
    LightAttack1,
    LightAttack2,
    LightAttack3,
    HeavyAttack,
    AirAttack,
    GrabHold,
    GrabThrow,
    ParryStance,
    CounterFlash,
    Skill1,
    Skill2,
    Skill3,
    Skill4,
    TeamCombo,
    Ultimate,
    MountAttack,
    Hurt,
    Launched,
    Knockdown,
    Dead,
    BossTransform
}

public enum StyleRank
{
    D = 0,
    C = 1,
    B = 2,
    A = 3,
    S = 4,
    SS = 5,
    SSS = 6
}

public enum PickupKind
{
    NasiGoreng,
    SateAyam,
    EsCendol,
    JamuKunyit,
    GoldCoin,
    ChiOrb,
    RelicChest
}

public enum PropKind
{
    GerobakBakso,
    WarungPecel,
    TongMinyak,
    PetiPusaka,
    LenteraBambu,
    BatuCandi
}

public enum GameOverlayEventKind
{
    None,
    StoryCutscene,
    BossIntro,
    BossPhaseTransform,
    RelicDraft,
    StageClear,
    VictoryEnding,
    GameOver
}
