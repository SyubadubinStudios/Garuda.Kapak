namespace GarudaKapak.Core.Data;

public readonly record struct LocalizedText(string Id, string En)
{
    public string Get(Language lang) => lang == Language.Indonesian ? Id : En;
    public override string ToString() => Id;
}

public static class Localization
{
    public static Language Current { get; set; } = Language.Indonesian;

    public static string T(string id, string en) => Current == Language.Indonesian ? id : en;
    public static string T(LocalizedText text) => text.Get(Current);

    public static string StudioCredit => T(
        "Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios",
        "Created by Ariana Mischa Fadhila of Syubadubin Studios");

    public static string Tagline => T(
        "Ketika legenda Nusantara bangkit dan kegelapan menguasai negeri, lima pendekar tak terduga menjadi harapan terakhir Indonesia.",
        "When the legends of Nusantara awaken and darkness consumes the archipelago, five unlikely heroes become Indonesia's last hope.");

    public static string StyleRankLabel(StyleRank rank) => rank switch
    {
        StyleRank.D => T("D · PEMULA", "D · ROOKIE"),
        StyleRank.C => T("C · JAGOAN", "C · BRAWLER"),
        StyleRank.B => T("B · PENDEKAR", "B · WARRIOR"),
        StyleRank.A => T("A · JAWARA", "A · CHAMPION"),
        StyleRank.S => T("S · LEGENDA", "S · LEGEND"),
        StyleRank.SS => T("SS · SATRIA", "SS · PARAGON"),
        StyleRank.SSS => T("SSS · GARUDA!", "SSS · GARUDA!"),
        _ => "D"
    };

    public static string ModeTitle(GameModeKind mode) => mode switch
    {
        GameModeKind.StoryCampaign => T("Mode Cerita Nusantara", "Nusantara Story Campaign"),
        GameModeKind.SurvivalArena => T("Arena Bertahan Hidup", "Survival Arena"),
        GameModeKind.BossRush => T("Serbuan Boss (Boss Rush)", "Boss Rush"),
        GameModeKind.RoguelikeExpedition => T("Ekspedisi Roguelike", "Roguelike Expedition"),
        GameModeKind.NewGamePlus => T("New Game Plus (Legenda)", "New Game Plus (Legend)"),
        GameModeKind.CoopMultiplayer => T("Co-op 4 Pemain (LAN/SKUAD)", "4-Player Co-op (LAN/Squad)"),
        GameModeKind.SideScrollingCredits => T("Kredit Side-Scrolling", "Side-Scrolling Credits"),
        _ => mode.ToString()
    };

    public static string ModeDescription(GameModeKind mode) => mode switch
    {
        GameModeKind.StoryCampaign => T(
            "10 Stage epik + 1 Secret Stage Kahyangan Garuda dengan animasi cerita dan transformasi boss.",
            "10 epic stages + 1 Secret Stage Kahyangan Garuda with animated story cinematics and boss transformations."),
        GameModeKind.SurvivalArena => T(
            "Gelombang musuh tanpa henti dengan cuaca dinamis, mount acak, dan skor papan peringkat.",
            "Endless escalating enemy waves with dynamic weather, random mounts, and high-score survival."),
        GameModeKind.BossRush => T(
            "Hadapi seluruh boss Nusantara berturut-turut hingga Maharaja Kala Naga 3 Fase!",
            "Battle every Nusantara boss back-to-back culminating in 3-Phase Maharaja Kala Naga!"),
        GameModeKind.RoguelikeExpedition => T(
            "Pilih 1 dari 3 Pusaka Nusantara terkutuk/suci tiap gelombang untuk membangun kombo sakti!",
            "Draft 1 of 3 blessed/cursed Nusantara Relics after every wave to forge wild combat synergies!"),
        GameModeKind.NewGamePlus => T(
            "Bawa seluruh level, skill, dan pusaka ke tingkat kesulitan Legenda dengan aura emas.",
            "Carry over all hero levels, skills, and relics into empowered Legend difficulty with Golden Aura enemies."),
        GameModeKind.CoopMultiplayer => T(
            "Main hingga 4 pahlawan serentak: Skuad AI, Co-op Lokal, atau jaringan UDP LAN!",
            "Play with up to 4 heroes simultaneously: AI Squad, Local Co-op, or UDP LAN multiplayer!"),
        GameModeKind.SideScrollingCredits => T(
            "Pawai kredit arcade side-scrolling melintasi Nusantara — Ariana Mischa Fadhila, Syubadubin Studios.",
            "Classic arcade side-scrolling credit march across Nusantara — Ariana Mischa Fadhila, Syubadubin Studios."),
        _ => ""
    };
}
