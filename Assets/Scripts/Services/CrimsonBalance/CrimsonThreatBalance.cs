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

        // Vitesse joueur amortie (52% au-dessus de la base 7.8 u/s) pour recompenser les bottes et eviter le pic Lune de Sang
        public static float CalcDampedPlayerRefSpeed(float nonMoonPlayerSpeed)
        {
            return 7.8f + Mathf.Max(0f, nonMoonPlayerSpeed - 7.8f) * 0.52f;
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

        // Plafond global d'ennemis actifs sur 20 min (hors raid / raid)
        public static int CalcMaxTotalEnemies(SaveState s, bool isRaidActive = false)
        {
            if (s != null && s.eternalNightAchieved) return 0;
            float t = s != null ? Mathf.Max(0f, s.runSurvivalTimeSec) : 0f;
            int cap;
            if (t < 40f) cap = 1;
            else if (t < 150f) cap = 2;
            else if (t < 300f) cap = 3;
            else if (t < 480f) cap = isRaidActive ? 6 : 4;
            else if (t < 720f) cap = isRaidActive ? 7 : 5;
            else if (t < 840f) cap = isRaidActive ? 9 : 6;
            else if (t < 960f) cap = isRaidActive ? 9 : 7;
            else if (t < 1080f) cap = isRaidActive ? 11 : 8;
            else if (t < 1200f) cap = isRaidActive ? 11 : 9;
            else cap = isRaidActive ? 13 : Math.Min(12, 10 + (int)Math.Floor((t - 1200f) / 120f));

            if (CrimsonNightPactBalance.HasPact(s, BloodPactFlags.NoShield))
                cap += 1;
            return cap;
        }

        // Palier d'escalade combine : temps de survie + contribution Rang Vampire bornee en debut de run
        public static int CalcUpgradeEnemyStage(SaveState s)
        {
            if (s == null || s.eternalNightAchieved) return 0;
            float t = Math.Max(0f, s.runSurvivalTimeSec);
            int timeStage = Math.Max(0, Math.Min(6, (int)Math.Floor(t / 200f)));
            int rankTier = Math.Max(0, CrimsonRankBalance.CalcVampireRank(s) - 1);
            int cappedRank = Math.Min(rankTier, timeStage + 1);
            return Math.Min(8, Math.Max(timeStage, cappedRank));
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
            float t = s != null ? Math.Max(0f, s.runSurvivalTimeSec) : 0f;
            float timeCurve = CalcTimeDifficultyCurve(t);
            int rankTier = s != null ? Math.Max(0, CrimsonRankBalance.CalcVampireRank(s) - 1) : 0;
            float mult = (1f + timeCurve * 0.45f + rankTier * 0.08f) * (permHunt ? 1.25f : 1f);
            return (4.8f + 2.8f * (followers - threshold)) * mult;
        }

        public static int CalcMaxHunters(int followers, int threshold, SaveState s = null)
        {
            if (s != null && s.eternalNightAchieved) return 0;
            bool permHunt = CrimsonNightPactBalance.HasPact(s, BloodPactFlags.PermanentHunt);
            if (followers < threshold && !permHunt) return 0;

            float t = s != null ? Math.Max(0f, s.runSurvivalTimeSec) : 0f;
            int enragedBonus = CrimsonNightPactBalance.HasPact(s, BloodPactFlags.NoShield) ? 1 : 0;
            if (s != null && t < 150f && !permHunt) return 1;

            int extraFollowers = Math.Max(0, followers - threshold);
            int baseCap = 1 + extraFollowers / 5;
            int timeBonus = (t >= 300f ? 1 : 0) + (t >= 600f ? 1 : 0) + (t >= 960f ? 1 : 0);
            return Math.Min(6 + enragedBonus, baseCap + timeBonus + enragedBonus);
        }

        public static bool ShouldSpawnEliteHunter(int followers, int threshold, SaveState s = null)
        {
            if (s != null && s.runSurvivalTimeSec < 240f) return false;
            if (s != null && s.runSurvivalTimeSec >= 600f)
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

        public static int CalcEffectiveThreatTier(SaveState s, int followers = 0)
        {
            if (s != null && s.eternalNightAchieved) return 0;
            int byBloodOrNight = Math.Max(CalcBloodThreatTier(s), CalcNightThreatTier(s));
            int stage = CalcUpgradeEnemyStage(s);
            int packBonus = followers > 0 ? CrimsonRankBalance.CalcPackThreatBonusTier(followers, CalcHunterThreshold(s)) : 0;
            int tier = Math.Max(byBloodOrNight, stage) + packBonus;
            bool permHunt = CrimsonNightPactBalance.HasPact(s, BloodPactFlags.PermanentHunt);
            if (permHunt)
                tier = Math.Max(1, tier + 1);

            float t = s != null ? Math.Max(0f, s.runSurvivalTimeSec) : 0f;
            int timeCap;
            if (t < 180f) timeCap = 1;
            else if (t < 360f) timeCap = 2;
            else if (t < 600f) timeCap = 3;
            else if (t < 840f) timeCap = 4;
            else if (t < 1080f) timeCap = 5;
            else timeCap = 10;

            if (permHunt)
                return Math.Max(1, Math.Min(Math.Min(10, timeCap + 1), tier));
            return Math.Min(timeCap, Math.Min(10, tier));
        }

        public static int CalcMaxWerewolves(int threatTier, SaveState s = null)
        {
            if (s != null && s.eternalNightAchieved) return 0;
            bool permHunt = CrimsonNightPactBalance.HasPact(s, BloodPactFlags.PermanentHunt);
            float t = s != null ? Math.Max(0f, s.runSurvivalTimeSec) : 0f;
            if (s != null && t < 40f && !permHunt) return 0;

            bool bloodMoonFrenzy = s != null && s.moonTimeLeft > 0f;
            if (threatTier <= 0 && !bloodMoonFrenzy && !permHunt) return 0;

            int timeCap;
            if (s == null) timeCap = 10;
            else if (t < 150f) timeCap = 2;
            else if (t < 300f) timeCap = 3;
            else if (t < 480f) timeCap = 4;
            else if (t < 720f) timeCap = 5;
            else if (t < 960f) timeCap = 6;
            else if (t < 1200f) timeCap = 8;
            else timeCap = 10;

            int desired = Math.Max(1, threatTier);
            if (s != null)
            {
                if (t >= 720f) desired = Math.Max(desired, 4);
                if (t >= 960f) desired = Math.Max(desired, 6);
                if (t >= 1200f) desired = Math.Max(desired, 8);
            }
            if (bloodMoonFrenzy) desired += 1;
            int enragedBonus = CrimsonNightPactBalance.HasPact(s, BloodPactFlags.NoShield) ? 1 : 0;
            desired += enragedBonus;

            return Math.Min(timeCap + enragedBonus, desired);
        }

        public static int CalcTargetAlphaWolves(int threatTier, SaveState s = null)
        {
            if (s != null && s.eternalNightAchieved) return 0;
            if (s != null && s.runSurvivalTimeSec < 480f) return 0;

            int maxWolves = CalcMaxWerewolves(threatTier, s);
            if (maxWolves < 2 || threatTier < 2) return 0;

            float t = s != null ? Math.Max(0f, s.runSurvivalTimeSec) : 960f;
            int target;
            if (t < 720f) target = 1;
            else if (t < 960f) target = threatTier >= 4 ? 2 : 1;
            else target = threatTier >= 5 ? 3 : (threatTier >= 3 ? 2 : 1);

            return Math.Min(Math.Max(0, maxWolves - 1), target);
        }

        // Vitesses d'ennemis guidees par la courbe temporelle 20 min + vitesse joueur amortie (hors Lune de Sang)
        public static float CalcAdaptiveHunterSpeed(float nonMoonPlayerSpeed, bool isElite, int threatTier, int rank = 1, float survivalTimeSec = 0f)
        {
            float refSpeed = CalcDampedPlayerRefSpeed(nonMoonPlayerSpeed);
            float curve = CalcTimeDifficultyCurve(survivalTimeSec);
            float overtime = CalcOvertimeBonus(survivalTimeSec);
            float rankBonus = Mathf.Min(0.06f, Math.Max(0, rank - 1) * 0.015f);
            float ratio = (isElite ? 0.54f : 0.58f) + 0.37f * curve + overtime + rankBonus;
            return refSpeed * ratio;
        }

        public static float CalcAdaptiveWolfSpeed(float nonMoonPlayerSpeed, bool isAlpha, int threatTier, int rank = 1, float survivalTimeSec = 0f)
        {
            float refSpeed = CalcDampedPlayerRefSpeed(nonMoonPlayerSpeed);
            float curve = CalcTimeDifficultyCurve(survivalTimeSec);
            float overtime = CalcOvertimeBonus(survivalTimeSec);
            float rankBonus = Mathf.Min(0.06f, Math.Max(0, rank - 1) * 0.015f);
            float ratio = (isAlpha ? 0.66f : 0.62f) + 0.39f * curve + overtime + rankBonus;
            return refSpeed * ratio;
        }

        // Helpers progressifs pour les bonds de Loups-Garous
        public static float CalcWolfLeapSpeedMult(bool isAlpha, float survivalTimeSec)
        {
            float c = CalcTimeDifficultyCurve(survivalTimeSec);
            return isAlpha ? Mathf.Lerp(1.28f, 1.48f, c) : Mathf.Lerp(1.22f, 1.42f, c);
        }

        public static float CalcWolfLeapTelegraphSec(float survivalTimeSec)
        {
            return Mathf.Lerp(0.55f, 0.38f, CalcTimeDifficultyCurve(survivalTimeSec));
        }

        public static float CalcWolfLeapCooldownSec(float survivalTimeSec)
        {
            return Mathf.Lerp(5.2f, 3.0f, CalcTimeDifficultyCurve(survivalTimeSec));
        }

        public static int CalcMaxSimultaneousWolfLeaps(float survivalTimeSec)
        {
            return survivalTimeSec < 600f ? 1 : (survivalTimeSec < 1020f ? 2 : 3);
        }
    }
}
