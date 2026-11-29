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

        // Palier d'escalade temporel (0..5) sur une run de 15 minutes (1 palier / 3 min)
        // Acheter des ameliorations NE renforce plus les ennemis : le defi vient du temps et du sang non depense.
        public static int CalcUpgradeEnemyStage(SaveState s)
        {
            if (s == null || s.eternalNightAchieved) return 0;
            float t = Math.Max(0f, s.runSurvivalTimeSec);
            return Math.Max(0, Math.Min(5, (int)Math.Floor(t / 180f)));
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
            int stage = CalcUpgradeEnemyStage(s);
            float mult = (1f + stage * 0.15f) * (permHunt ? 1.25f : 1f);
            return (6f + 3.2f * (followers - threshold)) * mult;
        }

        public static int CalcMaxHunters(int followers, int threshold, SaveState s = null)
        {
            bool permHunt = CrimsonNightPactBalance.HasPact(s, BloodPactFlags.PermanentHunt);
            if (followers < threshold && !permHunt) return 0;
            int stage = CalcUpgradeEnemyStage(s);
            int baseCap = followers >= threshold + 10 ? 2 : 1;
            int upgradeBonus = stage / 2; // +1 aux paliers 2-3, +2 aux paliers 4-5, +3 au palier 6
            int enragedBonus = CrimsonNightPactBalance.HasPact(s, BloodPactFlags.NoShield) ? 1 : 0;
            return Math.Min(5 + enragedBonus, baseCap + upgradeBonus + enragedBonus);
        }

        public static bool ShouldSpawnEliteHunter(int followers, int threshold, SaveState s = null)
        {
            int stage = CalcUpgradeEnemyStage(s);
            int eliteOffset = Math.Max(1, 6 - stage);
            return followers >= threshold + eliteOffset;
        }

        public static double CalcWerewolfBloodThreshold(SaveState s)
        {
            int repWard = s != null ? Math.Max(0, s.repWard) : 0;
            return 850.0
                * Math.Pow(1.35, GetMetaLevel(s, "meta_veil"))
                * Math.Pow(1.25, repWard);
        }

        public static int CalcBloodThreatTier(SaveState s)
        {
            if (s == null) return 0;
            double threshold = CalcWerewolfBloodThreshold(s);
            if (s.blood < threshold || threshold <= 0.0) return 0;
            double ratio = s.blood / threshold;
            int tier = 1 + (int)Math.Floor(Math.Log(ratio, 3.8));
            return Math.Max(1, Math.Min(10, tier));
        }

        public static int CalcNightThreatTier(SaveState s)
        {
            if (s == null) return 0;
            double nightBase = CalcWerewolfBloodThreshold(s) * 6.0;
            if (s.runBlood < nightBase || nightBase <= 0.0) return 0;
            double ratio = s.runBlood / nightBase;
            int tier = 1 + (int)Math.Floor(Math.Log(ratio, 5.0));
            return Math.Max(1, Math.Min(10, tier));
        }

        public static int CalcEffectiveThreatTier(SaveState s)
        {
            int byBloodOrNight = Math.Max(CalcBloodThreatTier(s), CalcNightThreatTier(s));
            int tier = Math.Max(byBloodOrNight, CalcUpgradeEnemyStage(s));
            if (CrimsonNightPactBalance.HasPact(s, BloodPactFlags.PermanentHunt))
                tier = Math.Max(1, tier + 1);
            return Math.Min(10, tier);
        }

        public static int CalcMaxWerewolves(int threatTier, SaveState s = null)
        {
            bool bloodMoonFrenzy = s != null && s.moonTimeLeft > 0f && !s.eternalNightAchieved;
            if (threatTier <= 0 && !bloodMoonFrenzy) return 0;

            // Progression progressive et equilibree : 3 au debut -> 5 au milieu -> jusqu'a 8 max
            int timeStage = CalcUpgradeEnemyStage(s);
            int progress = Math.Max(1, threatTier) + timeStage;
            if (bloodMoonFrenzy) progress += 1;
            if (CrimsonNightPactBalance.HasPact(s, BloodPactFlags.NoShield)) progress += 1;

            if (progress <= 2) return 3;
            if (progress <= 5) return 5;
            if (progress == 6) return 6;
            if (progress == 7) return 7;
            return 8;
        }

        public static int CalcTargetAlphaWolves(int threatTier, SaveState s = null)
        {
            int timeStage = CalcUpgradeEnemyStage(s);
            if (timeStage < 1 && threatTier < 4) return 0;
            int baseAlphas = threatTier < 3 ? 0 : (threatTier < 5 ? 1 : (threatTier < 7 ? 2 : 3));
            int bonus = threatTier >= 4 ? timeStage / 3 : 0;
            int maxWolves = CalcMaxWerewolves(threatTier, s);
            return Math.Min(Math.Max(0, maxWolves - 2), Math.Min(3, baseAlphas + bonus));
        }

        // Vitesses d'ennemis entierement decouplees de la vitesse du vampire :
        // ameliorer la vitesse du vampire creuse reellement l'ecart de vitesse.
        public static float CalcAdaptiveHunterSpeed(float playerSpeed, bool isElite, int threatTier)
        {
            int clampedTier = Math.Max(0, Math.Min(6, threatTier));
            return isElite
                ? (5.2f + clampedTier * 0.14f)
                : (5.6f + clampedTier * 0.16f);
        }

        public static float CalcAdaptiveWolfSpeed(float playerSpeed, bool isAlpha, int threatTier)
        {
            int clampedTier = Math.Max(0, Math.Min(6, threatTier));
            return isAlpha
                ? (6.4f + clampedTier * 0.20f)
                : (5.8f + clampedTier * 0.18f);
        }
    }
}
