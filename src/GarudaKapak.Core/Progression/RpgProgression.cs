using System.Text.Json;
using GarudaKapak.Core.Data;

namespace GarudaKapak.Core.Progression;

public sealed class HeroProgressData
{
    public int Level { get; set; } = 1;
    public int Xp { get; set; }
    public int SkillPoints { get; set; } = 1;
    public int AttackRank { get; set; }
    public int VitalityRank { get; set; }
    public int ChiRank { get; set; }
    public int AgilityRank { get; set; }
    public int UltimateRank { get; set; }
}

public sealed class RpgSaveData
{
    public int Gold { get; set; } = 350;
    public int HighestUnlockedStage { get; set; } = 10; // All 10 stages selectable for instant showcase; stage 11 unlocks on clear or high rank!
    public bool SecretStageUnlocked { get; set; } = true;
    public bool NewGamePlusUnlocked { get; set; }
    public int CampaignClears { get; set; }
    public int BestSurvivalScore { get; set; }
    public int BestBossRushSeconds { get; set; }
    public int BestRoguelikeWave { get; set; }
    public int HighestComboRecord { get; set; }
    public Dictionary<int, int> StageBestStars { get; set; } = new();
    public Dictionary<HeroId, HeroProgressData> Heroes { get; set; } = new();
    public List<string> DiscoveredEnemies { get; set; } = new();
}

public sealed class RpgProgressionManager
{
    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };
    private readonly string? _savePath;

    public RpgSaveData Data { get; private set; }

    public RpgProgressionManager(bool enableDiskPersistence = true)
    {
        if (enableDiskPersistence)
        {
            string dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "SyubadubinStudios", "GarudaKapak");
            _savePath = Path.Combine(dir, "save.json");
        }

        Data = LoadOrCreate();
        EnsureAllHeroesExist();
    }

    private RpgSaveData LoadOrCreate()
    {
        if (_savePath != null && File.Exists(_savePath))
        {
            try
            {
                string json = File.ReadAllText(_savePath);
                var loaded = JsonSerializer.Deserialize<RpgSaveData>(json, JsonOpts);
                if (loaded != null) return loaded;
            }
            catch
            {
                // Ignore corrupted save and fall back cleanly
            }
        }
        return new RpgSaveData();
    }

    private void EnsureAllHeroesExist()
    {
        foreach (HeroDef h in HeroCatalog.All)
        {
            if (!Data.Heroes.ContainsKey(h.Id))
                Data.Heroes[h.Id] = new HeroProgressData();
        }
    }

    public HeroProgressData GetHero(HeroId id)
    {
        EnsureAllHeroesExist();
        return Data.Heroes[id];
    }

    public static int XpRequiredForNextLevel(int level) => 120 + (level - 1) * 85;

    public bool AwardXpAndGold(HeroId heroId, int xp, int gold, out bool leveledUp)
    {
        leveledUp = false;
        var h = GetHero(heroId);
        h.Xp += Math.Max(0, xp);
        Data.Gold += Math.Max(0, gold);

        while (h.Xp >= XpRequiredForNextLevel(h.Level) && h.Level < 50)
        {
            h.Xp -= XpRequiredForNextLevel(h.Level);
            h.Level++;
            h.SkillPoints += 2;
            leveledUp = true;
        }
        return leveledUp;
    }

    public bool TryUpgradeStat(HeroId heroId, string statKey, out string reason)
    {
        var h = GetHero(heroId);
        int currentRank = statKey switch
        {
            "ATK" => h.AttackRank,
            "HP" => h.VitalityRank,
            "MP" => h.ChiRank,
            "SPD" => h.AgilityRank,
            "ULT" => h.UltimateRank,
            _ => 99
        };

        if (currentRank >= 10)
        {
            reason = Localization.T("Level maksimal tercapai!", "Maximum rank reached!");
            return false;
        }

        int goldCost = 75 + currentRank * 55;
        if (h.SkillPoints <= 0 && Data.Gold < goldCost)
        {
            reason = Localization.T($"Butuh 1 SP atau {goldCost} Emas.", $"Requires 1 SP or {goldCost} Gold.");
            return false;
        }

        if (h.SkillPoints > 0)
            h.SkillPoints--;
        else
            Data.Gold -= goldCost;

        switch (statKey)
        {
            case "ATK": h.AttackRank++; break;
            case "HP": h.VitalityRank++; break;
            case "MP": h.ChiRank++; break;
            case "SPD": h.AgilityRank++; break;
            case "ULT": h.UltimateRank++; break;
        }

        Save();
        reason = Localization.T("Upgrade Pusaka berhasil!", "Pusaka upgrade forged!");
        return true;
    }

    public void RecordStageClear(int stageNumber, StyleRank rank, int comboRecord)
    {
        int stars = rank >= StyleRank.S ? 3 : rank >= StyleRank.B ? 2 : 1;
        if (!Data.StageBestStars.TryGetValue(stageNumber, out int existing) || stars > existing)
            Data.StageBestStars[stageNumber] = stars;

        if (stageNumber >= Data.HighestUnlockedStage && stageNumber < 10)
            Data.HighestUnlockedStage = stageNumber + 1;

        if (stageNumber == 10)
        {
            Data.CampaignClears++;
            Data.NewGamePlusUnlocked = true;
            Data.SecretStageUnlocked = true;
        }

        if (comboRecord > Data.HighestComboRecord)
            Data.HighestComboRecord = comboRecord;

        Save();
    }

    public void RecordEnemyEncounter(EnemyId id)
    {
        string key = id.ToString();
        if (!Data.DiscoveredEnemies.Contains(key))
            Data.DiscoveredEnemies.Add(key);
    }

    public float GetHeroMaxHp(HeroId id)
    {
        var def = HeroCatalog.Get(id);
        var p = GetHero(id);
        return def.BaseHp + (p.Level - 1) * 14f + p.VitalityRank * 18f;
    }

    public float GetHeroMaxMp(HeroId id)
    {
        var def = HeroCatalog.Get(id);
        var p = GetHero(id);
        return def.BaseMp + (p.Level - 1) * 6f + p.ChiRank * 14f;
    }

    public float GetHeroAttack(HeroId id)
    {
        var def = HeroCatalog.Get(id);
        var p = GetHero(id);
        return def.BaseAttack + (p.Level - 1) * 2.4f + p.AttackRank * 3.5f;
    }

    public float GetHeroMoveSpeed(HeroId id)
    {
        var def = HeroCatalog.Get(id);
        var p = GetHero(id);
        return def.MoveSpeed + p.AgilityRank * 5.5f;
    }

    public float GetHeroUltChargeMult(HeroId id)
    {
        var p = GetHero(id);
        return 1f + p.UltimateRank * 0.12f;
    }

    public void Save()
    {
        if (_savePath == null) return;
        try
        {
            string? dir = Path.GetDirectoryName(_savePath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(_savePath, JsonSerializer.Serialize(Data, JsonOpts));
        }
        catch
        {
            // Non-fatal in sandboxed / read-only environments
        }
    }
}
