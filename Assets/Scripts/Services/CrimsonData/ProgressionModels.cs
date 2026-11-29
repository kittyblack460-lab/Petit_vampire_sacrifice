using System;
using UnityEngine;

namespace CrimsonCampus
{
    public enum MissionTargetType
    {
        SacrificeCount,
        CharmCount,
        SexyUpgradesOwned,
        PerfectDodges,
        Ascensions,
        MysteryEncounters,
        AltarSacrificePackSize,
        BloodMoonsTriggered,
        EternalMoonBlood,
        SealsBroken,
        MetaUpgradesBought,
        HuntedSacrifices,
        AllureReached,
        UniqueMysteries,
        MaxThreatTierReached,
        TitheLevelReached,
        WingsAndQueenOwned,
        LifetimeRoses,
        BestSingleSacrifice,
        EternalNightAchieved
    }

    public enum MissionEventType
    {
        GirlCharmed,
        SacrificeDone,
        PerfectDodge,
        UpgradeBought,
        MetaUpgradeBought,
        AscensionDone,
        BloodMoonStarted,
        MysteryInteracted,
        EternalMoonOffered,
        BossDefeated,
        ThreatChanged
    }

    [Serializable]
    public class LunarSealDef
    {
        public int Index; // 0..4
        public string Id;
        public string Name;
        public string Subtitle;
        public double BloodReq;
        public int BossIndex;
        public double BloodMultBonus;
        public int StartAllureBonus;
        public string PerkDescription;
        public Color AccentColor;
    }

    [Serializable]
    public class BossDef
    {
        public int Index; // 0..4
        public string Id;
        public string Name;
        public string Title;
        public int MaxHp;
        public float BaseSpeed;
        public Color AuraColor;
        public Color ProjectileColor;
        public string PatternHint;
        public int RewardRoses;
    }

    [Serializable]
    public class MysteryNpcDef
    {
        public string Id;
        public string Name;
        public string Title;
        public int MinSealsBroken;
        public Color AuraColor;
        public string Greeting;
        public string LoreEntry;
    }

    [Serializable]
    public class MissionDef
    {
        public int Index; // 0..29
        public int Chapter; // 1..6
        public string ChapterTitle;
        public string Title;
        public string Description;
        public MissionTargetType TargetType;
        public double TargetValue;
        public double RewardBlood;
        public int RewardRoses;
        public string IconKey;
    }
}
