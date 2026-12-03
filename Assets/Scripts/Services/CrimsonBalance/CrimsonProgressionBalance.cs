using System;
using UnityEngine;

namespace CrimsonCampus
{
    internal static class CrimsonProgressionBalance
    {
        public const double BloodGoalTarget = 10000000000000.0; // 10 T Sang (objectif final de run)
        public const double EternalMoonFinalTarget = BloodGoalTarget;

        public static float CalcBloodGoalProgress01(double runBlood)
        {
            if (runBlood <= 0.0 || double.IsNaN(runBlood)) return 0f;
            if (runBlood >= BloodGoalTarget) return 1f;

            // 5 segments egaux : 0 -> 1K -> 1M -> 1B -> 1T -> 10T (interpolation logarithmique lisse)
            if (runBlood <= 1e3)
                return Mathf.Clamp01((float)(0.20 * (Math.Log10(1.0 + runBlood) / Math.Log10(1001.0))));
            if (runBlood <= 1e6)
                return Mathf.Clamp01((float)(0.20 + 0.20 * ((Math.Log10(runBlood) - 3.0) / 3.0)));
            if (runBlood <= 1e9)
                return Mathf.Clamp01((float)(0.40 + 0.20 * ((Math.Log10(runBlood) - 6.0) / 3.0)));
            if (runBlood <= 1e12)
                return Mathf.Clamp01((float)(0.60 + 0.20 * ((Math.Log10(runBlood) - 9.0) / 3.0)));
            return Mathf.Clamp01((float)(0.80 + 0.20 * (Math.Log10(runBlood) - 12.0)));
        }

        public static double CalcLunarSealBloodMult(SaveState s)
        {
            if (s == null) return 1.0;
            double m = 1.0;
            int broken = Math.Max(0, Math.Min(GameCatalog.LunarSeals.Length, s.lunarSealsBroken));
            for (int i = 0; i < broken; i++)
                m *= GameCatalog.LunarSeals[i].BloodMultBonus;
            if (s.eternalNightAchieved)
                m *= 2.0;
            return m;
        }

        public static int CalcLunarSealAllureBonus(SaveState s)
        {
            if (s == null) return 0;
            int bonus = 0;
            int broken = Math.Max(0, Math.Min(GameCatalog.LunarSeals.Length, s.lunarSealsBroken));
            for (int i = 0; i < broken; i++)
                bonus += GameCatalog.LunarSeals[i].StartAllureBonus;
            return bonus;
        }

        public static double CalcMissionBloodMult(SaveState s)
        {
            if (s == null) return 1.0;
            int done = Math.Max(0, Math.Min(GameCatalog.StoryMissions.Length, s.completedStoryMissions));
            return 1.0 + 0.03 * done;
        }

        public static double CalcRoseBloodMult(SaveState s)
        {
            if (s == null) return 1.0;
            int eff = Math.Max(0, Math.Max(s.lifetimeRoses, s.roses));
            if (eff <= 50) return 1.0 + 0.04 * eff;
            return 3.0 + 0.22 * Math.Sqrt(eff - 50.0);
        }

        public static float CalcMoonChargePerSacrifice(SaveState s)
        {
            float baseCharge = 7f;
            if (s != null && s.lunarSealsBroken >= 2) baseCharge *= 1.15f;
            return baseCharge;
        }

        public static double GetCurrentSealBloodCap(SaveState s)
        {
            if (s == null) return GameCatalog.LunarSeals[0].BloodReq;
            int idx = Math.Max(0, Math.Min(GameCatalog.LunarSeals.Length - 1, s.lunarSealsBroken));
            return GameCatalog.LunarSeals[idx].BloodReq;
        }

        public static int CalcBossSacrificeDamage(int bossMaxHp, int sacrificedCount, bool atAltar)
        {
            if (bossMaxHp <= 0 || sacrificedCount <= 0) return 0;
            float perGirl = atAltar ? 0.085f : 0.06f;
            float pct = Mathf.Clamp(sacrificedCount * perGirl, 0.06f, 0.45f);
            return Math.Max(1, Mathf.RoundToInt(bossMaxHp * pct));
        }

        public static int CalcTotalMetaLevelsBought(SaveState s)
        {
            if (s == null || s.metaUpgrades == null) return 0;
            int sum = 0;
            for (int i = 0; i < s.metaUpgrades.Count; i++)
                if (s.metaUpgrades[i] != null) sum += Math.Max(0, s.metaUpgrades[i].Level);
            return sum;
        }
    }
}
