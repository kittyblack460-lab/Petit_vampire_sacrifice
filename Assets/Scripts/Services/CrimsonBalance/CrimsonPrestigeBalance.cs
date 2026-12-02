using System;
using UnityEngine;
using static CrimsonCampus.CrimsonMetaBalance;

namespace CrimsonCampus
{
    internal static class CrimsonPrestigeBalance
    {
        private static readonly double[] DeathSalvageTable = { 0.0, 0.20, 0.40, 0.60, 0.75, 0.90 };

        public static double CalcRiskBloodMultiplier(SaveState s, int activeHunters, int activeWolves, int threatTier)
        {
            int hunters = Math.Max(0, activeHunters);
            int wolves = Math.Max(0, activeWolves);
            int tier = Math.Max(0, threatTier);
            int rank = s != null ? CrimsonRankBalance.CalcVampireRank(s) : 1;
            double rankBonus = CrimsonRankBalance.CalcRankBloodRiskBonus(rank);

            if (hunters == 0 && wolves == 0 && tier == 0 && rankBonus <= 0.0) return 1.0;

            double threatBonus = tier * 0.08;
            double huntBonus = hunters * 0.25 + wolves * 0.12;
            double adrenalineMult = 1.0 + 0.20 * GetMetaLevel(s, "meta_adrenaline");

            return 1.0 + (threatBonus + huntBonus + rankBonus) * adrenalineMult;
        }

        public static double CalcDeathSalvageRatio(SaveState s)
        {
            // REGLE CRITIQUE : 0.0 strict tant que meta_testament == 0
            int lvl = GetMetaLevel(s, "meta_testament");
            if (lvl <= 0) return 0.0;
            if (lvl >= DeathSalvageTable.Length)
                return DeathSalvageTable[DeathSalvageTable.Length - 1];
            return DeathSalvageTable[lvl];
        }

        private static double CalcPrestigeMultiplier(SaveState s, bool atAltar)
        {
            if (s == null) return atAltar ? 1.10 : 1.0;

            double adrenalineMult = 1.0 + 0.20 * GetMetaLevel(s, "meta_adrenaline");
            double threatBonus = Math.Max(0, s.runMaxThreatTier) * 0.05;
            double huntedBonus = Math.Min(0.60, Math.Max(0, s.runHuntedSacrifices) * 0.04);
            double dodgeBonus = Math.Min(0.40, Math.Max(0, s.runPerfectDodges) * 0.03);

            double riskFactor = 1.0 + (threatBonus + huntedBonus + dodgeBonus) * adrenalineMult;
            double chaliceFactor = 1.0 + 0.15 * GetMetaLevel(s, "meta_chalice");
            double sealRoseFactor = s.lunarSealsBroken >= 4 ? 1.20 : 1.0;
            double altarFactor = atAltar ? 1.10 : 1.0;
            double pactFactor = CrimsonNightPactBalance.CalcBloodPactRoseMult(s);

            return riskFactor * chaliceFactor * sealRoseFactor * altarFactor * pactFactor;
        }

        public static int CalcRunPrestigePoints(SaveState s, bool atAltar, bool isDeath)
        {
            if (s == null || s.runBlood < 350.0) return 0;

            double mult = CalcPrestigeMultiplier(s, atAltar);
            double raw = Math.Pow(s.runBlood / 350.0, 0.27) * mult;

            if (isDeath)
            {
                double salvage = CalcDeathSalvageRatio(s);
                if (salvage <= 0.0) return 0;
                raw *= salvage;
            }

            return Math.Max(0, (int)Math.Floor(raw));
        }

        public static double CalcNextRoseBloodTarget(SaveState s)
        {
            if (s == null) return 350.0;
            int current = CalcRunPrestigePoints(s, false, false);
            int nextRoses = current + 1;
            double mult = CalcPrestigeMultiplier(s, false);
            if (mult <= 0.0) mult = 1.0;

            double target = 350.0 * Math.Pow(nextRoses / mult, 1.0 / 0.27);
            if (nextRoses <= 1)
                target = Math.Max(350.0, target);

            return Math.Ceiling(target);
        }
    }
}
