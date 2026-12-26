using System;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Facade : delegue aux services dans Services/CrimsonBalance/.</summary>
    public static class CrimsonBalance
    {
        // META-UPGRADES
        public static int GetMetaLevel(SaveState s, string id) => CrimsonMetaBalance.GetMetaLevel(s, id);
        public static void SetMetaLevel(SaveState s, string id, int level) => CrimsonMetaBalance.SetMetaLevel(s, id, level);
        public static int GetMetaUpgradeCost(MetaUpgradeDef def, int currentLevel) => CrimsonMetaBalance.GetMetaUpgradeCost(def, currentLevel);

        // ECONOMIE
        public static double CalcStartBlood(SaveState s) => CrimsonEconomyBalance.CalcStartBlood(s);
        public static int CalcStartAllureBonus(SaveState s) => CrimsonEconomyBalance.CalcStartAllureBonus(s);
        public static int CalcStartShields(SaveState s) => CrimsonEconomyBalance.CalcStartShields(s);
        public static int CalcAllure(SaveState s) => CrimsonEconomyBalance.CalcAllure(s);
        public static double CalcBloodMultiplier(SaveState s) => CrimsonEconomyBalance.CalcBloodMultiplier(s);
        public static double CalcCrowdComboMult(SaveState s, int followers) => CrimsonEconomyBalance.CalcCrowdComboMult(s, followers);
        public static double CalcPassiveBloodPerSec(SaveState s, double bloodMult) => CrimsonEconomyBalance.CalcPassiveBloodPerSec(s, bloodMult);

        // MOUVEMENT
        public static float CalcCharmAuraRadius(SaveState s) => CrimsonMovementBalance.CalcCharmAuraRadius(s);
        public static float CalcCharmSpeedMult(SaveState s, int followers) => CrimsonMovementBalance.CalcCharmSpeedMult(s, followers);
        public static float CalcCharmPowerProgress01(SaveState s) => CrimsonMovementBalance.CalcCharmPowerProgress01(s);
        public static float CalcPlayerSpeedWithoutBloodMoon(SaveState s) => CrimsonMovementBalance.CalcPlayerSpeedWithoutBloodMoon(s);
        public static float CalcPlayerSpeed(SaveState s) => CrimsonMovementBalance.CalcPlayerSpeed(s);
        public static float CalcDashCooldown(SaveState s, float baseCd, float wingsCd) => CrimsonMovementBalance.CalcDashCooldown(s, baseCd, wingsCd);
        public static float CalcDashInvulnBonus(SaveState s) => CrimsonMovementBalance.CalcDashInvulnBonus(s);
        public static float CalcSuperPowerCooldown(SaveState s) => CrimsonMovementBalance.CalcSuperPowerCooldown(s);
        public static int CalcMaxRoamingGirls(SaveState s) => CrimsonMovementBalance.CalcMaxRoamingGirls(s);
        public static float CalcGirlSpawnInterval(SaveState s) => CrimsonMovementBalance.CalcGirlSpawnInterval(s);
        public static float CalcGirlExtraSpawnChance(SaveState s) => CrimsonMovementBalance.CalcGirlExtraSpawnChance(s);
        public const int GirlCliqueMinSize = CrimsonMovementBalance.GirlCliqueMinSize;
        public const int GirlCliqueMaxSize = CrimsonMovementBalance.GirlCliqueMaxSize;
        public const int GirlCliqueMaxSoftOverflow = CrimsonMovementBalance.GirlCliqueMaxSoftOverflow;
        public static float CalcGirlCliqueIntervalSec(SaveState s) => CrimsonMovementBalance.CalcGirlCliqueIntervalSec(s);
        public static float CalcGirlCliqueInitialDelaySec(SaveState s) => CrimsonMovementBalance.CalcGirlCliqueInitialDelaySec(s);
        public static float CalcGirlAttractionSpeed(SaveState s) => CrimsonMovementBalance.CalcGirlAttractionSpeed(s);
        public const int RadarMaxLevel = CrimsonMovementBalance.RadarMaxLevel;
        public static bool IsRadarFullMap(SaveState s) => CrimsonMovementBalance.IsRadarFullMap(s);
        public static float CalcRadarRadiusForLevel(int level) => CrimsonMovementBalance.CalcRadarRadiusForLevel(level);
        public static float CalcRadarRadius(SaveState s) => CrimsonMovementBalance.CalcRadarRadius(s);
        public const int FovMaxLevel = CrimsonMovementBalance.FovMaxLevel;
        public static float CalcCameraFovMultForLevel(int level) => CrimsonMovementBalance.CalcCameraFovMultForLevel(level);
        public static float CalcCameraFovMult(SaveState s) => CrimsonMovementBalance.CalcCameraFovMult(s);

        // RANG VAMPIRE (7 AMELIORATIONS = +1 RANG, MAX 9)
        public const int UpgradesPerRank = CrimsonRankBalance.UpgradesPerRank;
        public const int MaxRank = CrimsonRankBalance.MaxRank;
        public static int CalcRunUpgradesCount(SaveState s) => CrimsonRankBalance.CalcRunUpgradesCount(s);
        public static int CalcVampireRank(SaveState s) => CrimsonRankBalance.CalcVampireRank(s);
        public static int CalcRankProgressCount(SaveState s) => CrimsonRankBalance.CalcRankProgressCount(s);
        public static float CalcRankProgress01(SaveState s) => CrimsonRankBalance.CalcRankProgress01(s);
        public static int CalcHighRankDifficultyTier(int rank) => CrimsonRankBalance.CalcHighRankDifficultyTier(rank);
        public static float CalcRankEnemyAttackIntervalMult(int rank) => CrimsonRankBalance.CalcRankEnemyAttackIntervalMult(rank);
        public static float CalcRankSilverBoltSpeed(int rank) => CrimsonRankBalance.CalcRankSilverBoltSpeed(rank);
        public static double CalcRankBloodRiskBonus(int rank) => CrimsonRankBalance.CalcRankBloodRiskBonus(rank);
        public static int CalcPackThreatBonusTier(int followers, int hunterThreshold) => CrimsonRankBalance.CalcPackThreatBonusTier(followers, hunterThreshold);
        public static bool IsRankUnlocked(SaveState s, int requiredRank) => CrimsonRankBalance.IsRankUnlocked(s, requiredRank);
        public static string GetRankUnlockSummary(int newRank) => CrimsonRankBalance.GetRankUnlockSummary(newRank);
        public static Color GetRankAccentColor(int rank) => CrimsonRankBalance.GetRankAccentColor(rank);

        // MENACES
        public static float CalcDampedPlayerRefSpeed(float nonMoonPlayerSpeed) => CrimsonThreatBalance.CalcDampedPlayerRefSpeed(nonMoonPlayerSpeed);
        public static float CalcPlayerPowerPressure(SaveState s, bool ignoreEternalNight = false) => CrimsonThreatBalance.CalcPlayerPowerPressure(s, ignoreEternalNight);
        public static int CalcPackExtraEnemyCap(SaveState s, int followers, bool ignoreEternalNight = false) => CrimsonThreatBalance.CalcPackExtraEnemyCap(s, followers, ignoreEternalNight);
        public static int CalcPackExtraWerewolves(SaveState s, int followers, bool ignoreEternalNight = false) => CrimsonThreatBalance.CalcPackExtraWerewolves(s, followers, ignoreEternalNight);
        public static bool ShouldEnsureSecondWerewolf(SaveState s, int followers, bool ignoreEternalNight = false) => CrimsonThreatBalance.ShouldEnsureSecondWerewolf(s, followers, ignoreEternalNight);
        public static bool ShouldSpawnAlphaWerewolf(SaveState s, int followers, bool ignoreEternalNight = false) => CrimsonThreatBalance.ShouldSpawnAlphaWerewolf(s, followers, ignoreEternalNight);
        public static bool ShouldSpawnWerewolfBoss(SaveState s, int followers, bool ignoreEternalNight = false) => CrimsonThreatBalance.ShouldSpawnWerewolfBoss(s, followers, ignoreEternalNight);
        public static float CalcPackEnemySpeedBonus(int followers, int hunterThreshold, float survivalTimeSec = 0f) => CrimsonThreatBalance.CalcPackEnemySpeedBonus(followers, hunterThreshold, survivalTimeSec);
        public static float CalcTimeDifficultyCurve(float survivalTimeSec) => CrimsonThreatBalance.CalcTimeDifficultyCurve(survivalTimeSec);
        public static float CalcOvertimeBonus(float survivalTimeSec) => CrimsonThreatBalance.CalcOvertimeBonus(survivalTimeSec);
        public static int CalcMaxTotalEnemies(SaveState s, bool isRaidActive = false, int followers = 0, bool ignoreEternalNight = false) => CrimsonThreatBalance.CalcMaxTotalEnemies(s, isRaidActive, followers, ignoreEternalNight);
        public static int CalcSacrificeRetreatCount(int activeEnemies, int sacrificedCount, bool atAltar, bool permHunt) => CrimsonThreatBalance.CalcSacrificeRetreatCount(activeEnemies, sacrificedCount, atAltar, permHunt);
        public static int CalcUpgradeEnemyStage(SaveState s, bool ignoreEternalNight = false) => CrimsonThreatBalance.CalcUpgradeEnemyStage(s, ignoreEternalNight);
        public static int CalcHunterThreshold(SaveState s) => CrimsonThreatBalance.CalcHunterThreshold(s);
        public static float CalcHunterHeatRate(int followers, int threshold, SaveState s = null) => CrimsonThreatBalance.CalcHunterHeatRate(followers, threshold, s);
        public static int CalcMaxHunters(int followers, int threshold, SaveState s = null, bool ignoreEternalNight = false) => CrimsonThreatBalance.CalcMaxHunters(followers, threshold, s, ignoreEternalNight);
        public static bool ShouldSpawnEliteHunter(int followers, int threshold, SaveState s = null) => CrimsonThreatBalance.ShouldSpawnEliteHunter(followers, threshold, s);
        public static double CalcWerewolfBloodThreshold(SaveState s) => CrimsonThreatBalance.CalcWerewolfBloodThreshold(s);
        public static int CalcBloodThreatTier(SaveState s) => CrimsonThreatBalance.CalcBloodThreatTier(s);
        public static int CalcNightThreatTier(SaveState s) => CrimsonThreatBalance.CalcNightThreatTier(s);
        public static int CalcEffectiveThreatTier(SaveState s, int followers = 0, bool ignoreEternalNight = false) => CrimsonThreatBalance.CalcEffectiveThreatTier(s, followers, ignoreEternalNight);
        public static int CalcMaxWerewolves(int threatTier, SaveState s = null, bool ignoreEternalNight = false, int followers = 0) => CrimsonThreatBalance.CalcMaxWerewolves(threatTier, s, ignoreEternalNight, followers);
        public static float CalcPowerWerewolfMultiplier(SaveState s, bool ignoreEternalNight = false) => CrimsonThreatBalance.CalcPowerWerewolfMultiplier(s, ignoreEternalNight);
        public static int CalcTargetAlphaWolves(int threatTier, SaveState s = null, bool ignoreEternalNight = false, int followers = 0) => CrimsonThreatBalance.CalcTargetAlphaWolves(threatTier, s, ignoreEternalNight, followers);
        public static float CalcAdaptiveHunterSpeed(float nonMoonPlayerSpeed, bool isElite, int threatTier, int rank = 1, float survivalTimeSec = 0f, float packSpeedBonus = 0f, bool isNgPlus = false) => CrimsonThreatBalance.CalcAdaptiveHunterSpeed(nonMoonPlayerSpeed, isElite, threatTier, rank, survivalTimeSec, packSpeedBonus, isNgPlus);
        public static float CalcAdaptiveWolfSpeed(float nonMoonPlayerSpeed, bool isAlpha, int threatTier, int rank = 1, float survivalTimeSec = 0f, float packSpeedBonus = 0f, bool isNgPlus = false) => CrimsonThreatBalance.CalcAdaptiveWolfSpeed(nonMoonPlayerSpeed, isAlpha, threatTier, rank, survivalTimeSec, packSpeedBonus, isNgPlus);
        public static float ApplyBaseModeWolfBossSpeedCap(float rawSpeed, float nonMoonPlayerSpeed) => CrimsonThreatBalance.ApplyBaseModeWolfBossSpeedCap(rawSpeed, nonMoonPlayerSpeed);
        public static float CalcAdaptiveHoundSpeed(float nonMoonPlayerSpeed, int threatTier, int rank = 1, float survivalTimeSec = 0f, float packSpeedBonus = 0f, bool isNgPlus = false) => CrimsonNightPactBalance.CalcAdaptiveHoundSpeed(nonMoonPlayerSpeed, threatTier, rank, survivalTimeSec, packSpeedBonus, isNgPlus);
        public static float CalcAdaptiveExorcistSpeed(float nonMoonPlayerSpeed, int threatTier, int rank = 1, float survivalTimeSec = 0f, float packSpeedBonus = 0f, bool isNgPlus = false) => CrimsonNightPactBalance.CalcAdaptiveExorcistSpeed(nonMoonPlayerSpeed, threatTier, rank, survivalTimeSec, packSpeedBonus, isNgPlus);
        public static float CalcVarehimSpeed(SaveState s, float nonMoonPlayerSpeed, bool bloodMoonFrenzy) => CrimsonThreatBalance.CalcVarehimSpeed(s, nonMoonPlayerSpeed, bloodMoonFrenzy);
        public static float CalcWolfLeapSpeedMult(bool isAlpha, float survivalTimeSec, bool isNgPlus = false) => CrimsonThreatBalance.CalcWolfLeapSpeedMult(isAlpha, survivalTimeSec, isNgPlus);
        public static float CalcWolfLeapTelegraphSec(float survivalTimeSec) => CrimsonThreatBalance.CalcWolfLeapTelegraphSec(survivalTimeSec);
        public static float CalcWolfLeapCooldownSec(float survivalTimeSec) => CrimsonThreatBalance.CalcWolfLeapCooldownSec(survivalTimeSec);
        public static int CalcMaxSimultaneousWolfLeaps(float survivalTimeSec, int rank = 1, int followers = 0, int hunterThreshold = 6) => CrimsonThreatBalance.CalcMaxSimultaneousWolfLeaps(survivalTimeSec, rank, followers, hunterThreshold);

        // PALIERS DE NUIT, BATTUES & PACTES DE SANG
        public static bool HasPact(SaveState s, BloodPactFlags flag) => CrimsonNightPactBalance.HasPact(s, flag);
        public static bool HasPendingPact(SaveState s, BloodPactFlags flag) => CrimsonNightPactBalance.HasPendingPact(s, flag);
        public static int CalcBloodPactBonusPct(int pactMask) => CrimsonNightPactBalance.CalcBloodPactBonusPct(pactMask);
        public static double CalcBloodPactRoseMult(SaveState s) => CrimsonNightPactBalance.CalcBloodPactRoseMult(s);
        public static int CountActivePacts(int pactMask) => CrimsonNightPactBalance.CountActivePacts(pactMask);
        public static int CalcNightPhase(SaveState s) => CrimsonNightPactBalance.CalcNightPhase(s);
        public static float CalcNightAttackIntervalMult(int nightPhase) => CrimsonNightPactBalance.CalcNightAttackIntervalMult(nightPhase);
        public static float CalcInquisitionRaidCooldown(int nightPhase, bool fastDawn, bool permHunt) => CrimsonNightPactBalance.CalcInquisitionRaidCooldown(nightPhase, fastDawn, permHunt);
        public static string GetNightPhaseShortLabel(int phase) => CrimsonNightPactBalance.GetNightPhaseShortLabel(phase);
        public static string GetNightPhaseFullLabel(int phase) => CrimsonNightPactBalance.GetNightPhaseFullLabel(phase);

        // RISQUE-RECOMPENSE & PRESTIGE
        public static double CalcRiskBloodMultiplier(SaveState s, int activeHunters, int activeWolves, int threatTier) => CrimsonPrestigeBalance.CalcRiskBloodMultiplier(s, activeHunters, activeWolves, threatTier);
        public static double CalcDeathSalvageRatio(SaveState s) => CrimsonPrestigeBalance.CalcDeathSalvageRatio(s);
        public static int CalcRunPrestigePoints(SaveState s, bool atAltar, bool isDeath) => CrimsonPrestigeBalance.CalcRunPrestigePoints(s, atAltar, isDeath);
        public static double CalcNextRoseBloodTarget(SaveState s) => CrimsonPrestigeBalance.CalcNextRoseBloodTarget(s);

        // V4 : OBJECTIF SANG 10T, MISSIONS & PROGRESSION
        public const double BloodGoalTarget = CrimsonProgressionBalance.BloodGoalTarget;
        public const double EternalMoonFinalTarget = CrimsonProgressionBalance.EternalMoonFinalTarget;
        public static float CalcBloodGoalProgress01(double runBlood) => CrimsonProgressionBalance.CalcBloodGoalProgress01(runBlood);
        public static double CalcLunarSealBloodMult(SaveState s) => CrimsonProgressionBalance.CalcLunarSealBloodMult(s);
        public static int CalcLunarSealAllureBonus(SaveState s) => CrimsonProgressionBalance.CalcLunarSealAllureBonus(s);
        public static double CalcMissionBloodMult(SaveState s) => CrimsonProgressionBalance.CalcMissionBloodMult(s);
        public static double CalcRoseBloodMult(SaveState s) => CrimsonProgressionBalance.CalcRoseBloodMult(s);
        public static float CalcMoonChargePerSacrifice(SaveState s) => CrimsonProgressionBalance.CalcMoonChargePerSacrifice(s);
        public static double GetCurrentSealBloodCap(SaveState s) => CrimsonProgressionBalance.GetCurrentSealBloodCap(s);
        public static int CalcBossSacrificeDamage(int bossMaxHp, int sacrificedCount, bool atAltar) => CrimsonProgressionBalance.CalcBossSacrificeDamage(bossMaxHp, sacrificedCount, atAltar);
        public static int CalcTotalMetaLevelsBought(SaveState s) => CrimsonProgressionBalance.CalcTotalMetaLevelsBought(s);
    }
}
