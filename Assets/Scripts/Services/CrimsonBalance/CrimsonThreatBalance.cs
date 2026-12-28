using System;
using UnityEngine;
using static CrimsonCampus.CrimsonMetaBalance;

namespace CrimsonCampus
{
    internal static class CrimsonThreatBalance
    {
        // Puissance d'ameliorations achetees dans la run (hors Voile de Brume qui reduit le risque)
        public static int CalcRunUpgradePower(SaveState s)
        {
            if (s == null) return 0;
            int power = 0;
            if (s.upgrades != null)
            {
                for (int i = 0; i < s.upgrades.Count; i++)
                {
                    string id = s.upgrades[i];
                    if (id == "charm_pulse" || id == "bat_dash") power += 1;
                    else power += 2;
                }
            }
            power += Math.Max(0, s.repGlamour);
            power += Math.Max(0, s.repBoots);
            power += Math.Max(0, s.repParty);
            power += Math.Max(0, s.repLure);
            power += Math.Max(0, s.repRitual);
            power += Math.Max(0, s.repTithe);
            return power;
        }

        // Vitesse joueur amortie (58% au-dessus de la base 7.8 u/s) pour recompenser les bottes tout en gardant une poursuite credible
        public static float CalcDampedPlayerRefSpeed(float nonMoonPlayerSpeed)
        {
            return 7.8f + Mathf.Max(0f, nonMoonPlayerSpeed - 7.8f) * 0.58f;
        }

        // Pression liee a la puissance reelle du joueur (Rang Vampire, achats de run, reliques hors Voile, Sceaux).
        // Amortie a 0 pendant les 45 premieres secondes pour preserver un debut de partie accessible et fun.
        public static float CalcPlayerPowerPressure(SaveState s, bool ignoreEternalNight = false)
        {
            if (s == null || (!ignoreEternalNight && s.eternalNightAchieved)) return 0f;
            float t = Mathf.Max(0f, s.runSurvivalTimeSec);
            float ramp = Mathf.Clamp01((t - 45f) / 60f);
            if (ramp <= 0f) return 0f;

            int rank = CrimsonRankBalance.CalcVampireRank(s);
            int rankTier = Math.Max(0, rank - 1);
            int highRankTier = CrimsonRankBalance.CalcHighRankDifficultyTier(rank);
            int runPower = CalcRunUpgradePower(s);
            int totalMeta = CrimsonProgressionBalance.CalcTotalMetaLevelsBought(s);
            int veilMeta = GetMetaLevel(s, "meta_veil");
            int offensiveMeta = Math.Max(0, totalMeta - veilMeta);
            int seals = Math.Max(0, s.lunarSealsBroken);

            float raw = rankTier * 1.15f
                + runPower * 0.10f
                + Math.Min(4.5f, offensiveMeta * 0.20f)
                + seals * 0.45f;
            float maxPressure = 10f + highRankTier * 1.5f;
            return Mathf.Min(maxPressure, raw) * ramp;
        }

        // Bonus au plafond d'ennemis quand le joueur porte une grosse meute (incite a sacrifier a l'Autel)
        public static int CalcPackExtraEnemyCap(SaveState s, int followers, bool ignoreEternalNight = false)
        {
            if (s != null && !ignoreEternalNight && s.eternalNightAchieved) return 0;
            int thresh = CalcHunterThreshold(s);
            if (followers < thresh) return 0;
            int excess = followers - thresh;
            int rawBonus = 1 + (excess + 1) / 4;
            return Math.Min(7, rawBonus);
        }

        // Loups-Garous supplementaires lies a la taille de la meute (+1 toutes les 4 filles au-dessus du seuil Chasseur, cap +6)
        public static int CalcPackExtraWerewolves(SaveState s, int followers, bool ignoreEternalNight = false)
        {
            if (s != null && !ignoreEternalNight && s.eternalNightAchieved) return 0;
            int thresh = CalcHunterThreshold(s);
            if (followers <= thresh) return 0;
            int excess = followers - thresh;
            return Math.Min(6, Math.Max(1, (excess + 1) / 4));
        }

        // Assure au moins un 2e Loup-Garou des que la partie s'intensifie (5+ filles apres 45s ou 2+ sacrifices, ou 3+ sacrifices dans la run)
        public static bool ShouldEnsureSecondWerewolf(SaveState s, int followers, bool ignoreEternalNight = false)
        {
            if (s != null && !ignoreEternalNight && s.eternalNightAchieved) return false;
            float t = s != null ? Mathf.Max(0f, s.runSurvivalTimeSec) : 0f;
            int sacrifices = s != null ? Math.Max(0, s.runSacrificeCount) : 0;
            if (sacrifices >= 3) return true;
            if (followers >= 5 && (t >= 45f || sacrifices >= 2)) return true;
            return false;
        }

        // Le Chef Loup-Garou (Fenrir) est desactive ; seul le Loup-Garou Alpha apparait au-dela de 15 filles portees (> 15, soit 16+).
        public const int AlphaWerewolfMinFollowersExclusive = 15;

        public static bool ShouldSpawnAlphaWerewolf(SaveState s, int followers, bool ignoreEternalNight = false)
        {
            if (s != null && !ignoreEternalNight && s.eternalNightAchieved) return false;
            return followers > AlphaWerewolfMinFollowersExclusive;
        }

        public static bool ShouldSpawnWerewolfBoss(SaveState s, int followers, bool ignoreEternalNight = false)
        {
            return false;
        }

        // Bonus progressif de vitesse ennemie lie a la meute (+0.5% par fille des safeStart, cap +12%, amorti en fin de run)
        public static float CalcPackEnemySpeedBonus(int followers, int hunterThreshold, float survivalTimeSec = 0f)
        {
            int safeStart = Math.Max(4, hunterThreshold - 2);
            if (followers < safeStart) return 0f;
            float raw = Mathf.Min(0.12f, (followers - (safeStart - 1)) * 0.005f);
            float lateDamp = Mathf.Lerp(1.0f, 0.45f, CalcTimeDifficultyCurve(survivalTimeSec));
            return raw * lateDamp;
        }

        // Courbe temporelle convexe sur 20 min (1200 s)
        public static float CalcTimeDifficultyCurve(float survivalTimeSec)
        {
            return Mathf.Pow(Mathf.Clamp01(Mathf.Max(0f, survivalTimeSec) / 1200f), 1.15f);
        }

        // Escalade continue au-dela de 20 min (+1.5%/min, cap +18%)
        public static float CalcOvertimeBonus(float survivalTimeSec)
        {
            return survivalTimeSec > 1200f
                ? Mathf.Min(0.18f, ((survivalTimeSec - 1200f) / 60f) * 0.015f)
                : 0f;
        }

        // Multiplicateur progressif du nombre de Loups-Garous selon la puissance du vampire :
        // +10% par Rang Vampire gagne (tous les 7 achats) ou palier de Reliques (toutes les 8 reliques), plafonne a +30% pour rester equitable.
        public static float CalcPowerWerewolfMultiplier(SaveState s, bool ignoreEternalNight = false)
        {
            if (s == null || (!ignoreEternalNight && s.eternalNightAchieved)) return 1f;
            int rankSteps = Math.Max(0, CrimsonRankBalance.CalcVampireRank(s) - 1);
            int totalMeta = CrimsonProgressionBalance.CalcTotalMetaLevelsBought(s);
            int veilMeta = GetMetaLevel(s, "meta_veil");
            int relicSteps = Math.Max(0, totalMeta - veilMeta) / 8;
            int steps = Math.Min(3, rankSteps + relicSteps);
            return 1f + steps * 0.10f;
        }

        // Plafond global d'ennemis actifs : temps + puissance du joueur + meute + 2 rangs d'escalade (Rang 5 / Rang 6+)
        public static int CalcMaxTotalEnemies(SaveState s, bool isRaidActive = false, int followers = 0, bool ignoreEternalNight = false)
        {
            if (s != null && !ignoreEternalNight && s.eternalNightAchieved) return 0;
            float t = s != null ? Mathf.Max(0f, s.runSurvivalTimeSec) : 0f;
            int baseCap;
            if (t < 40f) baseCap = 1;
            else if (t < 90f) baseCap = 2;
            else if (t < 180f) baseCap = 3;
            else if (t < 300f) baseCap = isRaidActive ? 6 : 4;
            else if (t < 480f) baseCap = isRaidActive ? 8 : 5;
            else if (t < 720f) baseCap = isRaidActive ? 9 : 6;
            else if (t < 960f) baseCap = isRaidActive ? 11 : 8;
            else if (t < 1200f) baseCap = isRaidActive ? 12 : 9;
            else baseCap = isRaidActive ? 14 : Math.Min(13, 10 + (int)Math.Floor((t - 1200f) / 120f));

            int rank = s != null ? CrimsonRankBalance.CalcVampireRank(s) : 1;
            int highRankTier = t >= 45f ? CrimsonRankBalance.CalcHighRankDifficultyTier(rank) : 0;
            int highRankBonus = highRankTier * 2; // +2 au Rang 5, +4 au Rang 6+
            int powerBonus = Mathf.FloorToInt(CalcPlayerPowerPressure(s, ignoreEternalNight) * 0.65f);
            int packBonus = CalcPackExtraEnemyCap(s, followers, ignoreEternalNight);
            int pactBonus = CrimsonNightPactBalance.HasPact(s, BloodPactFlags.NoShield) ? 1 : 0;
            bool ensureSecondWolf = ShouldEnsureSecondWerewolf(s, followers, ignoreEternalNight);
            bool alphaWolfActive = ShouldSpawnAlphaWerewolf(s, followers, ignoreEternalNight);
            int alphaBonus = alphaWolfActive ? 1 : 0;
            float powerWolfMult = CalcPowerWerewolfMultiplier(s, ignoreEternalNight);
            int powerWolfExtraCap = powerWolfMult > 1.001f ? Math.Min(3, Mathf.RoundToInt((powerWolfMult - 1f) * 10f)) : 0;
            int minTotal = alphaWolfActive ? 3 : (ensureSecondWolf ? 2 : 1);

            int hardCap = (isRaidActive ? 20 : 18) + highRankBonus + alphaBonus + powerWolfExtraCap;
            return Math.Min(hardCap, Math.Max(minTotal, baseCap + powerBonus + packBonus + highRankBonus + pactBonus + alphaBonus + powerWolfExtraCap));
        }

        // Palier d'escalade combine : temps de survie + puissance joueur reelle (debridee apres 45s)
        public static int CalcUpgradeEnemyStage(SaveState s, bool ignoreEternalNight = false)
        {
            if (s == null || (!ignoreEternalNight && s.eternalNightAchieved)) return 0;
            float t = Math.Max(0f, s.runSurvivalTimeSec);
            int timeStage = Math.Max(0, Math.Min(6, (int)Math.Floor(t / 180f)));
            int powerStage = Mathf.FloorToInt(CalcPlayerPowerPressure(s, ignoreEternalNight) * 0.72f);
            return Math.Min(9, Math.Max(timeStage, powerStage));
        }

        public static int CalcHunterThreshold(SaveState s)
        {
            int repWard = s != null ? Math.Max(0, s.repWard) : 0;
            return 6 + repWard + GetMetaLevel(s, "meta_veil");
        }

        public static float CalcHunterHeatRate(int followers, int threshold, SaveState s = null)
        {
            bool permHunt = CrimsonNightPactBalance.HasPact(s, BloodPactFlags.PermanentHunt);
            if (followers < threshold)
                return permHunt ? 4.5f : -14f;
            float t = s != null ? Mathf.Max(0f, s.runSurvivalTimeSec) : 0f;
            float timeCurve = CalcTimeDifficultyCurve(t);
            float powerPressure = CalcPlayerPowerPressure(s);
            int highRankTier = s != null && t >= 45f ? CrimsonRankBalance.CalcHighRankDifficultyTier(CrimsonRankBalance.CalcVampireRank(s)) : 0;
            float mult = (1f + timeCurve * 0.45f + powerPressure * 0.08f + highRankTier * 0.16f) * (permHunt ? 1.25f : 1f);
            return (5.8f + 3.6f * (followers - threshold)) * mult;
        }

        public static int CalcMaxHunters(int followers, int threshold, SaveState s = null, bool ignoreEternalNight = false)
        {
            if (s != null && !ignoreEternalNight && s.eternalNightAchieved) return 0;
            bool permHunt = CrimsonNightPactBalance.HasPact(s, BloodPactFlags.PermanentHunt);
            if (followers < threshold && !permHunt) return 0;

            float t = s != null ? Mathf.Max(0f, s.runSurvivalTimeSec) : 0f;
            int enragedBonus = CrimsonNightPactBalance.HasPact(s, BloodPactFlags.NoShield) ? 1 : 0;
            int extraFollowers = Math.Max(0, followers - threshold);
            if (s != null && t < 50f && !permHunt && extraFollowers < 5) return 1;

            int baseCap = 1 + extraFollowers / 3;
            int timeBonus = (t >= 240f ? 1 : 0) + (t >= 540f ? 1 : 0) + (t >= 900f ? 1 : 0);
            int powerBonus = Mathf.FloorToInt(CalcPlayerPowerPressure(s) * 0.30f);
            int highRankBonus = s != null && t >= 45f ? CrimsonRankBalance.CalcHighRankDifficultyTier(CrimsonRankBalance.CalcVampireRank(s)) : 0;
            return Math.Min(8 + highRankBonus + enragedBonus, baseCap + timeBonus + powerBonus + highRankBonus + enragedBonus);
        }

        public static bool ShouldSpawnEliteHunter(int followers, int threshold, SaveState s = null)
        {
            float t = s != null ? Mathf.Max(0f, s.runSurvivalTimeSec) : 240f;
            int rank = s != null ? CrimsonRankBalance.CalcVampireRank(s) : 1;
            int excess = Math.Max(0, followers - threshold);
            bool unlocked = t >= 210f || (t >= 75f && (rank >= 2 || excess >= 5));
            if (!unlocked) return false;
            if (t >= 540f || rank >= 3)
                return followers >= threshold + 1;
            return followers >= threshold + 2;
        }

        public static double CalcWerewolfBloodThreshold(SaveState s)
        {
            int repWard = s != null ? Math.Max(0, s.repWard) : 0;
            return 1000.0
                * Math.Pow(1.40, GetMetaLevel(s, "meta_veil"))
                * Math.Pow(1.30, repWard);
        }

        public static int CalcBloodThreatTier(SaveState s)
        {
            if (s == null) return 0;
            double threshold = CalcWerewolfBloodThreshold(s);
            if (s.blood < threshold || threshold <= 0.0) return 0;
            double ratio = s.blood / threshold;
            int tier = 1 + (int)Math.Floor(Math.Log(ratio, 5.0));
            return Math.Max(1, Math.Min(10, tier));
        }

        public static int CalcNightThreatTier(SaveState s)
        {
            if (s == null) return 0;
            double nightBase = CalcWerewolfBloodThreshold(s) * 5.0;
            if (s.runBlood < nightBase || nightBase <= 0.0) return 0;
            double ratio = s.runBlood / nightBase;
            int tier = 1 + (int)Math.Floor(Math.Log(ratio, 6.5));
            return Math.Max(1, Math.Min(10, tier));
        }

        public static int CalcEffectiveThreatTier(SaveState s, int followers = 0, bool ignoreEternalNight = false)
        {
            if (s != null && !ignoreEternalNight && s.eternalNightAchieved) return 0;
            int byBloodOrNight = Math.Max(CalcBloodThreatTier(s), CalcNightThreatTier(s));
            int stage = CalcUpgradeEnemyStage(s, ignoreEternalNight);
            int packBonus = followers > 0 ? CrimsonRankBalance.CalcPackThreatBonusTier(followers, CalcHunterThreshold(s)) : 0;
            int tier = Math.Max(byBloodOrNight, stage) + packBonus;
            bool permHunt = CrimsonNightPactBalance.HasPact(s, BloodPactFlags.PermanentHunt);
            if (permHunt)
                tier = Math.Max(1, tier + 1);

            float t = s != null ? Mathf.Max(0f, s.runSurvivalTimeSec) : 0f;
            if (t < 45f && !permHunt)
                return Math.Min(1 + packBonus, Math.Min(10, tier));

            int timeCap;
            if (t < 150f) timeCap = 1;
            else if (t < 300f) timeCap = 2;
            else if (t < 540f) timeCap = 3;
            else if (t < 780f) timeCap = 4;
            else if (t < 1020f) timeCap = 5;
            else timeCap = 10;

            int powerCapBoost = Mathf.FloorToInt(CalcPlayerPowerPressure(s) * 0.55f);
            int effectiveCap = Math.Min(10, timeCap + powerCapBoost + packBonus + (permHunt ? 1 : 0));

            if (permHunt)
                return Math.Max(1, Math.Min(effectiveCap, tier));
            return Math.Min(effectiveCap, Math.Min(10, tier));
        }

        public static int CalcMaxWerewolves(int threatTier, SaveState s = null, bool ignoreEternalNight = false, int followers = 0)
        {
            if (s != null && !ignoreEternalNight && s.eternalNightAchieved) return 0;
            bool permHunt = CrimsonNightPactBalance.HasPact(s, BloodPactFlags.PermanentHunt);
            float t = s != null ? Mathf.Max(0f, s.runSurvivalTimeSec) : 0f;
            int packWolfBonus = followers > 0 ? CalcPackExtraWerewolves(s, followers, ignoreEternalNight) : 0;
            bool ensureSecondWolf = ShouldEnsureSecondWerewolf(s, followers, ignoreEternalNight);
            bool alphaWolfActive = ShouldSpawnAlphaWerewolf(s, followers, ignoreEternalNight);
            int minWolves = alphaWolfActive ? 3 : (ensureSecondWolf ? 2 : 1);

            if (s != null && t < 45f && !permHunt && !ensureSecondWolf && !alphaWolfActive) return 1 + packWolfBonus;

            bool bloodMoonFrenzy = s != null && s.moonTimeLeft > 0f;
            if (threatTier <= 0 && !bloodMoonFrenzy && !permHunt && packWolfBonus <= 0 && !ensureSecondWolf && !alphaWolfActive) return 1;

            int timeCap;
            if (s == null) timeCap = 10;
            else if (t < 120f) timeCap = 2;
            else if (t < 240f) timeCap = 3;
            else if (t < 420f) timeCap = 4;
            else if (t < 660f) timeCap = 5;
            else if (t < 900f) timeCap = 6;
            else if (t < 1140f) timeCap = 8;
            else timeCap = 10;

            int powerWolfCap = s != null ? Mathf.FloorToInt(CalcPlayerPowerPressure(s) * 0.50f) : 0;
            int desired = Math.Max(1, threatTier);
            if (s != null)
            {
                if (t >= 660f) desired = Math.Max(desired, 4);
                if (t >= 900f) desired = Math.Max(desired, 6);
                if (t >= 1140f) desired = Math.Max(desired, 8);
            }
            desired += packWolfBonus;
            if (alphaWolfActive) desired += 1;
            desired = Math.Max(minWolves, desired);
            if (bloodMoonFrenzy) desired += 1;
            int enragedBonus = CrimsonNightPactBalance.HasPact(s, BloodPactFlags.NoShield) ? 1 : 0;
            desired += enragedBonus;

            int highRankBonus = s != null && t >= 45f ? CrimsonRankBalance.CalcHighRankDifficultyTier(CrimsonRankBalance.CalcVampireRank(s)) : 0;
            desired += highRankBonus;
            int alphaCapBonus = alphaWolfActive ? 1 : 0;
            int finalCap = Math.Min(
                7 + highRankBonus + enragedBonus + alphaCapBonus,
                Math.Max(minWolves, timeCap + powerWolfCap + packWolfBonus + highRankBonus + enragedBonus + alphaCapBonus));
            int baseWolves = Math.Min(finalCap, desired);
            float powerMult = CalcPowerWerewolfMultiplier(s, ignoreEternalNight);
            if (powerMult <= 1.001f || baseWolves <= 1) return baseWolves;
            int scaledWolves = Mathf.RoundToInt(baseWolves * powerMult);
            if (baseWolves >= 3 && scaledWolves <= baseWolves) scaledWolves = baseWolves + 1;
            int maxWithPower = 11 + enragedBonus + alphaCapBonus;
            return Math.Min(maxWithPower, scaledWolves);
        }

        public static int CalcTargetAlphaWolves(int threatTier, SaveState s = null, bool ignoreEternalNight = false, int followers = 0)
        {
            if (!ShouldSpawnAlphaWerewolf(s, followers, ignoreEternalNight)) return 0;
            return 1;
        }

        // Vitesses d'ennemis guidees par temps + puissance joueur (amortie avant 45s) + 2 rangs d'escalade (Rang 5 / 6+)
        private static float CalcPowerSpeedBonus(int threatTier, int rank, float survivalTimeSec)
        {
            float ramp = Mathf.Clamp01((survivalTimeSec - 45f) / 75f);
            int highRankTier = CrimsonRankBalance.CalcHighRankDifficultyTier(rank);
            float raw = Math.Max(0, rank - 1) * 0.032f + Math.Max(0, threatTier - 1) * 0.010f;
            float cap = 0.15f + highRankTier * 0.035f; // 0.15 (R1-4), 0.185 (R5), 0.22 (R6+)
            return Mathf.Min(cap, raw) * ramp;
        }

        // Plafonds mid/late game dedies au mode de base (le mode New Game+ conserve les vitesses debridees)
        public const float BaseWolfMaxRelPlayer = 0.78f;
        public const float BaseWolfMaxAbsSpeed = 16.2f;
        public const float BaseAlphaMaxRelPlayer = 0.82f;
        public const float BaseAlphaMaxAbsSpeed = 17.2f;
        public const float BaseWolfBossMaxRelPlayer = 0.85f;
        public const float BaseWolfBossMaxAbsSpeed = 18.0f;
        public const float BaseHunterMaxRelPlayer = 0.76f;
        public const float BaseHunterMaxAbsSpeed = 15.5f;
        public const float BaseEliteMaxRelPlayer = 0.73f;
        public const float BaseEliteMaxAbsSpeed = 14.6f;
        public const float BaseHoundMaxRelPlayer = 0.80f;
        public const float BaseHoundMaxAbsSpeed = 16.8f;
        public const float BaseExorcistMaxRelPlayer = 0.71f;
        public const float BaseExorcistMaxAbsSpeed = 14.2f;

        internal static float ApplyBaseModeEnemySpeedCap(float rawSpeed, float nonMoonPlayerSpeed, float maxRelPlayer, float maxAbsSpeed)
        {
            float safePlayerSpd = Mathf.Max(7.8f, nonMoonPlayerSpeed);
            float relCap = safePlayerSpd * maxRelPlayer;
            return Mathf.Min(rawSpeed, Mathf.Min(relCap, maxAbsSpeed));
        }

        public static float ApplyBaseModeWolfBossSpeedCap(float rawSpeed, float nonMoonPlayerSpeed)
        {
            return ApplyBaseModeEnemySpeedCap(rawSpeed, nonMoonPlayerSpeed, BaseWolfBossMaxRelPlayer, BaseWolfBossMaxAbsSpeed);
        }

        public static float CalcAdaptiveHunterSpeed(float nonMoonPlayerSpeed, bool isElite, int threatTier, int rank = 1, float survivalTimeSec = 0f, float packSpeedBonus = 0f, bool isNgPlus = false)
        {
            float refSpeed = CalcDampedPlayerRefSpeed(nonMoonPlayerSpeed);
            float curve = CalcTimeDifficultyCurve(survivalTimeSec);
            float overtime = CalcOvertimeBonus(survivalTimeSec);
            float powerBonus = CalcPowerSpeedBonus(threatTier, rank, survivalTimeSec);
            float ratio = (isElite ? 0.55f : 0.59f) + 0.36f * curve + overtime + powerBonus + Mathf.Max(0f, packSpeedBonus);
            float rawSpeed = refSpeed * ratio;
            if (isNgPlus) return rawSpeed;
            return ApplyBaseModeEnemySpeedCap(
                rawSpeed,
                nonMoonPlayerSpeed,
                isElite ? BaseEliteMaxRelPlayer : BaseHunterMaxRelPlayer,
                isElite ? BaseEliteMaxAbsSpeed : BaseHunterMaxAbsSpeed);
        }

        public static float CalcAdaptiveWolfSpeed(float nonMoonPlayerSpeed, bool isAlpha, int threatTier, int rank = 1, float survivalTimeSec = 0f, float packSpeedBonus = 0f, bool isNgPlus = false)
        {
            float refSpeed = CalcDampedPlayerRefSpeed(nonMoonPlayerSpeed);
            float curve = CalcTimeDifficultyCurve(survivalTimeSec);
            float overtime = CalcOvertimeBonus(survivalTimeSec);
            float powerBonus = CalcPowerSpeedBonus(threatTier, rank, survivalTimeSec);
            float baseRatio = isAlpha ? 0.67f : 0.63f;
            if (!isAlpha)
            {
                float earlyRamp = Mathf.Clamp01(survivalTimeSec / 45f);
                if (threatTier <= 0)
                    baseRatio = Mathf.Lerp(0.42f, 0.54f, earlyRamp);
                else if (threatTier == 1)
                    baseRatio = Mathf.Lerp(0.45f, 0.57f, earlyRamp);
                else if (threatTier == 2)
                    baseRatio = Mathf.Lerp(0.48f, 0.60f, earlyRamp);
                else
                    baseRatio = Mathf.Lerp(0.51f, 0.63f, earlyRamp);
            }
            float ratio = baseRatio + 0.38f * curve + overtime + powerBonus + Mathf.Max(0f, packSpeedBonus);
            float rawSpeed = refSpeed * ratio;
            if (isNgPlus) return rawSpeed;
            return ApplyBaseModeEnemySpeedCap(
                rawSpeed,
                nonMoonPlayerSpeed,
                isAlpha ? BaseAlphaMaxRelPlayer : BaseWolfMaxRelPlayer,
                isAlpha ? BaseAlphaMaxAbsSpeed : BaseWolfMaxAbsSpeed);
        }

        // Vitesse de Varehim calibree sur le Bat Dash :
        // garde toujours +2.60..+4.30 u/s au-dessus de la marche (Bat Dash indispensable du debut a la fin),
        // recompense la relique Roses "Vitesse Nocturne" (-0.24 u/s par niv.) et plafonne la vitesse brute pour rester lisible.
        public static float CalcVarehimSpeed(SaveState s, float nonMoonPlayerSpeed, bool bloodMoonFrenzy)
        {
            const float baseSpeed = 7.8f;
            int metaSpeedLvl = GetMetaLevel(s, "meta_shield");
            float speedGain = Mathf.Max(0f, nonMoonPlayerSpeed - baseSpeed);
            float closingGap = 2.90f + speedGain * 0.12f - metaSpeedLvl * 0.24f;
            closingGap = Mathf.Clamp(closingGap, 2.60f, 4.30f);

            float spd = nonMoonPlayerSpeed + closingGap;
            if (bloodMoonFrenzy)
                spd = Mathf.Max(spd * 1.06f, nonMoonPlayerSpeed + 2.40f);
            float maxSpd = bloodMoonFrenzy ? 26.5f : 24.8f;
            return Mathf.Min(maxSpd, spd);
        }

        // Nombre d'ennemis actifs qui quittent le campus apres un sacrifice (incite a sacrifier pour calmer la traque)
        public static int CalcSacrificeRetreatCount(int activeEnemies, int sacrificedCount, bool atAltar, bool permHunt)
        {
            if (activeEnemies <= 0 || sacrificedCount <= 0) return 0;

            float ratio;
            int minRetreat;
            if (sacrificedCount >= 10) { ratio = 0.75f; minRetreat = 3; }
            else if (sacrificedCount >= 6) { ratio = 0.60f; minRetreat = 2; }
            else if (sacrificedCount >= 3) { ratio = 0.45f; minRetreat = 1; }
            else { ratio = 0.35f; minRetreat = atAltar ? 1 : 0; }

            int count = Mathf.RoundToInt(activeEnemies * ratio);
            if (count < minRetreat) count = minRetreat;
            if (atAltar && activeEnemies > count) count += 1;

            if (permHunt)
                count = activeEnemies >= 2 ? Math.Max(1, Mathf.FloorToInt(count * 0.65f)) : 0;

            return Math.Max(0, Math.Min(activeEnemies, count));
        }

        // Helpers progressifs pour les bonds de Loups-Garous (mode de base legerement adouci en mid/late ; NG+ conserve la courbe complete)
        public static float CalcWolfLeapSpeedMult(bool isAlpha, float survivalTimeSec, bool isNgPlus = false)
        {
            float c = CalcTimeDifficultyCurve(survivalTimeSec);
            if (isNgPlus)
                return isAlpha ? Mathf.Lerp(1.28f, 1.48f, c) : Mathf.Lerp(1.22f, 1.42f, c);
            return isAlpha ? Mathf.Lerp(1.28f, 1.40f, c) : Mathf.Lerp(1.22f, 1.34f, c);
        }

        public static float CalcWolfLeapTelegraphSec(float survivalTimeSec)
        {
            return Mathf.Lerp(0.55f, 0.38f, CalcTimeDifficultyCurve(survivalTimeSec));
        }

        public static float CalcWolfLeapCooldownSec(float survivalTimeSec)
        {
            return Mathf.Lerp(5.2f, 3.0f, CalcTimeDifficultyCurve(survivalTimeSec));
        }

        public static int CalcMaxSimultaneousWolfLeaps(float survivalTimeSec, int rank = 1, int followers = 0, int hunterThreshold = 6)
        {
            int byTime = survivalTimeSec < 600f ? 1 : (survivalTimeSec < 1020f ? 2 : 3);
            if (followers >= hunterThreshold + 10)
                byTime = Math.Max(2, byTime);
            int highRankTier = survivalTimeSec >= 60f ? CrimsonRankBalance.CalcHighRankDifficultyTier(rank) : 0;
            if (highRankTier >= 2) return 3;
            if (highRankTier == 1) return Math.Max(2, byTime);
            return byTime;
        }
    }
}
