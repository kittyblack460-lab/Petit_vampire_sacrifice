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
            power += Math.Max(0, s.repRitual);
            power += Math.Max(0, s.repTithe);
            return power;
        }

        // Palier d'escalade combine : Rang Vampire (tous les 7 achats) ou temps de survie
        public static int CalcUpgradeEnemyStage(SaveState s)
        {
            if (s == null || s.eternalNightAchieved) return 0;
            int rankTier = Math.Max(0, CrimsonRankBalance.CalcVampireRank(s) - 1);
            float t = Math.Max(0f, s.runSurvivalTimeSec);
            int timeStage = Math.Max(0, Math.Min(5, (int)Math.Floor(t / 160f)));
            return Math.Min(8, Math.Max(rankTier, timeStage));
        }

        public static int CalcHunterThreshold(SaveState s)
        {
            int repWard = s != null ? Math.Max(0, s.repWard) : 0;
            return 4 + repWard + GetMetaLevel(s, "meta_veil");
        }

        public static float CalcHunterHeatRate(int followers, int threshold, SaveState s = null)
        {
            bool permHunt = CrimsonNightPactBalance.HasPact(s, BloodPactFlags.PermanentHunt);
            if (followers < threshold)
                return permHunt ? 5.5f : -13f;
            int rankTier = s != null ? Math.Max(0, CrimsonRankBalance.CalcVampireRank(s) - 1) : 0;
            int stage = CalcUpgradeEnemyStage(s);
            float mult = (1f + rankTier * 0.22f + stage * 0.08f) * (permHunt ? 1.25f : 1f);
            return (7.5f + 4.5f * (followers - threshold)) * mult;
        }

        public static int CalcMaxHunters(int followers, int threshold, SaveState s = null)
        {
            bool permHunt = CrimsonNightPactBalance.HasPact(s, BloodPactFlags.PermanentHunt);
            if (followers < threshold && !permHunt) return 0;
            int rankTier = s != null ? Math.Max(0, CrimsonRankBalance.CalcVampireRank(s) - 1) : 0;
            int extraFollowers = Math.Max(0, followers - threshold);
            int baseCap = 1 + extraFollowers / 4; // +1 Chasseur toutes les 4 fideles au-dessus du seuil
            int rankBonus = Math.Min(3, rankTier); // +1 au Rang 2, +2 au Rang 3, +3 au Rang 4+
            int enragedBonus = CrimsonNightPactBalance.HasPact(s, BloodPactFlags.NoShield) ? 1 : 0;
            return Math.Min(7 + enragedBonus, baseCap + rankBonus + enragedBonus);
        }

        public static bool ShouldSpawnEliteHunter(int followers, int threshold, SaveState s = null)
        {
            int rank = s != null ? CrimsonRankBalance.CalcVampireRank(s) : 1;
            if (rank >= 2)
            {
                int eliteOffset = Math.Max(0, 4 - rank);
                return followers >= threshold + eliteOffset;
            }
            return followers >= threshold + 4;
        }

        public static double CalcWerewolfBloodThreshold(SaveState s)
        {
            int repWard = s != null ? Math.Max(0, s.repWard) : 0;
            return 500.0
                * Math.Pow(1.35, GetMetaLevel(s, "meta_veil"))
                * Math.Pow(1.25, repWard);
        }

        public static int CalcBloodThreatTier(SaveState s)
        {
            if (s == null) return 0;
            double threshold = CalcWerewolfBloodThreshold(s);
            if (s.blood < threshold || threshold <= 0.0) return 0;
            double ratio = s.blood / threshold;
            int tier = 1 + (int)Math.Floor(Math.Log(ratio, 3.4));
            return Math.Max(1, Math.Min(10, tier));
        }

        public static int CalcNightThreatTier(SaveState s)
        {
            if (s == null) return 0;
            double nightBase = CalcWerewolfBloodThreshold(s) * 5.0;
            if (s.runBlood < nightBase || nightBase <= 0.0) return 0;
            double ratio = s.runBlood / nightBase;
            int tier = 1 + (int)Math.Floor(Math.Log(ratio, 4.5));
            return Math.Max(1, Math.Min(10, tier));
        }

        public static int CalcEffectiveThreatTier(SaveState s, int followers = 0)
        {
            int byBloodOrNight = Math.Max(CalcBloodThreatTier(s), CalcNightThreatTier(s));
            int stage = CalcUpgradeEnemyStage(s);
            int packBonus = followers > 0 ? CrimsonRankBalance.CalcPackThreatBonusTier(followers, CalcHunterThreshold(s)) : 0;
            int tier = Math.Max(byBloodOrNight, stage) + packBonus;
            if (CrimsonNightPactBalance.HasPact(s, BloodPactFlags.PermanentHunt))
                tier = Math.Max(1, tier + 1);
            return Math.Min(10, tier);
        }

        public static int CalcMaxWerewolves(int threatTier, SaveState s = null)
        {
            bool bloodMoonFrenzy = s != null && s.moonTimeLeft > 0f && !s.eternalNightAchieved;
            int rankTier = s != null ? Math.Max(0, CrimsonRankBalance.CalcVampireRank(s) - 1) : 0;
            if (threatTier <= 0 && !bloodMoonFrenzy && rankTier <= 0) return 0;

            int progress = Math.Max(1, threatTier) + rankTier;
            if (bloodMoonFrenzy) progress += 2;
            if (CrimsonNightPactBalance.HasPact(s, BloodPactFlags.NoShield)) progress += 1;

            if (progress <= 1) return 2;
            if (progress == 2) return 3;
            if (progress == 3) return 4;
            if (progress == 4) return 5;
            if (progress <= 6) return 7;
            if (progress <= 8) return 8;
            return 10;
        }

        public static int CalcTargetAlphaWolves(int threatTier, SaveState s = null)
        {
            int rankTier = s != null ? Math.Max(0, CrimsonRankBalance.CalcVampireRank(s) - 1) : 0;
            if (rankTier < 1 && threatTier < 3) return 0;
            int baseAlphas = threatTier < 2 ? 0 : (threatTier < 4 ? 1 : (threatTier < 6 ? 2 : 3));
            int rankBonus = rankTier >= 2 ? (rankTier / 2) : 0;
            int maxWolves = CalcMaxWerewolves(threatTier, s);
            return Math.Min(Math.Max(0, maxWolves - 1), Math.Min(4, baseAlphas + rankBonus));
        }

        // Vitesses d'ennemis guidees par le Rang Vampire + suivi partiel de la vitesse du joueur
        // Rang 1 reste abordable (~78-82% joueur), Rang 2+ met une vraie pression et force le Bat Dash.
        public static float CalcAdaptiveHunterSpeed(float playerSpeed, bool isElite, int threatTier, int rank = 1)
        {
            int clampedTier = Math.Max(0, Math.Min(8, threatTier));
            int rankTier = Math.Max(0, Math.Min(7, rank - 1));
            float flat = isElite
                ? (5.5f + rankTier * 0.48f + clampedTier * 0.14f)
                : (5.9f + rankTier * 0.56f + clampedTier * 0.16f);
            float adaptiveRatio = isElite
                ? Mathf.Min(0.92f, 0.74f + rankTier * 0.045f)
                : Mathf.Min(0.98f, 0.78f + rankTier * 0.052f);
            return Mathf.Max(flat, playerSpeed * adaptiveRatio);
        }

        public static float CalcAdaptiveWolfSpeed(float playerSpeed, bool isAlpha, int threatTier, int rank = 1)
        {
            int clampedTier = Math.Max(0, Math.Min(8, threatTier));
            int rankTier = Math.Max(0, Math.Min(7, rank - 1));
            float flat = isAlpha
                ? (6.8f + rankTier * 0.65f + clampedTier * 0.18f)
                : (6.2f + rankTier * 0.60f + clampedTier * 0.16f);
            float adaptiveRatio = isAlpha
                ? Mathf.Min(1.10f, 0.86f + rankTier * 0.058f)
                : Mathf.Min(1.04f, 0.82f + rankTier * 0.054f);
            return Mathf.Max(flat, playerSpeed * adaptiveRatio);
        }
    }
}
