using System;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Core Vampire Rank progression (every 7 run upgrades -> Rank 2, Rank 3, ...)
    /// and Pack-size threat / reward scaling formulas.
    /// </summary>
    internal static class CrimsonRankBalance
    {
        public const int UpgradesPerRank = 7;

        /// <summary>Total run upgrades purchased (Active Powers + Look + all Repeatable levels).</summary>
        public static int CalcRunUpgradesCount(SaveState s)
        {
            if (s == null) return 0;
            int count = s.upgrades != null ? s.upgrades.Count : 0;
            count += Math.Max(0, s.repGlamour);
            count += Math.Max(0, s.repBoots);
            count += Math.Max(0, s.repParty);
            count += Math.Max(0, s.repLure);
            count += Math.Max(0, s.repRitual);
            count += Math.Max(0, s.repWard);
            count += Math.Max(0, s.repTithe);
            return count;
        }

        /// <summary>Current run Vampire Rank (starts at 1; +1 every 7 run upgrades).</summary>
        public static int CalcVampireRank(SaveState s)
        {
            return 1 + CalcRunUpgradesCount(s) / UpgradesPerRank;
        }

        /// <summary>Number of upgrades bought inside the current Rank (0..6).</summary>
        public static int CalcRankProgressCount(SaveState s)
        {
            return CalcRunUpgradesCount(s) % UpgradesPerRank;
        }

        /// <summary>Normalized 0..1 fill toward the next Rank.</summary>
        public static float CalcRankProgress01(SaveState s)
        {
            return (float)CalcRankProgressCount(s) / UpgradesPerRank;
        }

        /// <summary>Enemy attack/lunge/cast cooldown multiplier per Rank (lower = faster attacks).</summary>
        public static float CalcRankEnemyAttackIntervalMult(int rank)
        {
            int tier = Math.Max(0, rank - 1);
            return Mathf.Max(0.72f, Mathf.Pow(0.95f, tier));
        }

        /// <summary>Silver bolt projectile velocity scaled by Vampire Rank.</summary>
        public static float CalcRankSilverBoltSpeed(int rank)
        {
            int tier = Math.Max(0, rank - 1);
            return Mathf.Min(16.5f, 11.5f + tier * 0.85f);
        }

        /// <summary>Extra Blood risk bonus granted by surviving higher Ranks (+8% per Rank above 1).</summary>
        public static double CalcRankBloodRiskBonus(int rank)
        {
            return Math.Max(0, rank - 1) * 0.08;
        }

        /// <summary>Bonus threat tier triggered when carrying a huge follower pack.</summary>
        public static int CalcPackThreatBonusTier(int followers, int hunterThreshold)
        {
            if (followers < hunterThreshold + 4) return 0;
            if (followers < hunterThreshold + 9) return 1;
            if (followers < hunterThreshold + 15) return 2;
            return 3;
        }

        /// <summary>Checks whether the current run meets the required Rank threshold.</summary>
        public static bool IsRankUnlocked(SaveState s, int requiredRank)
        {
            if (requiredRank <= 1) return true;
            return CalcVampireRank(s) >= requiredRank;
        }

        /// <summary>Short localized summary of newly unlocked shop items for a given Rank.</summary>
        public static string GetRankUnlockSummary(int newRank)
        {
            if (newRank == 2)
                return CrimsonLoc.Pick(
                    "DEBLOQUE : Double Dash, Onde+, Invisibilite & Voile !",
                    "UNLOCKED: Double Dash, Wave+, Invisibility & Veil!",
                    "DESBLOQUEADO: Doble Dash, Onda+, Invisibilidad y Velo!");
            if (newRank == 3)
                return CrimsonLoc.Pick(
                    "DEBLOQUE : Super Temps Ralenti & Dime de Sang !",
                    "UNLOCKED: Super Slow Time & Blood Tithe!",
                    "DESBLOQUEADO: Super Tiempo Lento y Diezmo!");
            if (newRank == 4)
                return CrimsonLoc.Pick(
                    "DEBLOQUE : Super Forme Sanglante & Ailes Nocturnes !",
                    "UNLOCKED: Super Blood Form & Nocturnal Wings!",
                    "DESBLOQUEADO: Super Forma Sangrienta y Alas!");
            return "";
        }

        /// <summary>Distinct gothic accent color for the current Rank.</summary>
        public static Color GetRankAccentColor(int rank)
        {
            if (rank >= 5) return GameCatalog.Hex("#ff2a55");
            if (rank == 4) return GameCatalog.Hex("#f2cc72");
            if (rank == 3) return GameCatalog.Hex("#fb923c");
            if (rank == 2) return GameCatalog.Hex("#c084fc");
            return GameCatalog.Hex("#e11d48");
        }
    }
}
