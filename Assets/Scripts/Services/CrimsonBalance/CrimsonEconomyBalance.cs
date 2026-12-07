using System;
using UnityEngine;
using static CrimsonCampus.CrimsonMetaBalance;

namespace CrimsonCampus
{
    internal static class CrimsonEconomyBalance
    {
        public static double CalcStartBlood(SaveState s)
        {
            int lvl = GetMetaLevel(s, "meta_heritage");
            return lvl <= 0 ? 0.0 : 100.0 * Math.Pow(4.0, lvl - 1);
        }

        public static int CalcStartAllureBonus(SaveState s)
        {
            return GetMetaLevel(s, "meta_heritage") * 3;
        }

        public static int CalcStartShields(SaveState s)
        {
            return 0;
        }

        // =====================================================================
        // ECONOMIE & CHARME (CALIBRE 20 MIN VERS L'ASCENSION FINALE)
        // =====================================================================
        public static int CalcAllure(SaveState s)
        {
            if (s == null) return 1;
            int a = 1 + CalcStartAllureBonus(s) + CrimsonProgressionBalance.CalcLunarSealAllureBonus(s);

            if (s.upgrades != null)
            {
                for (int i = 0; i < GameCatalog.SexyUpgrades.Length; i++)
                {
                    SexyUpgrade u = GameCatalog.SexyUpgrades[i];
                    if (s.upgrades.Contains(u.Id))
                        a += u.Allure;
                }
            }

            a += Math.Max(0, s.repGlamour) * 2;

            int runSacrificed = 0;
            if (s.sacrificedCounts != null)
            {
                for (int i = 0; i < s.sacrificedCounts.Length; i++)
                    runSacrificed += Math.Max(0, s.sacrificedCounts[i]);
            }
            a += runSacrificed / 22;
            a += Math.Min(10, Math.Max(0, s.lifetimeSacrificed) / 50);

            return a;
        }

        public static double CalcBloodMultiplier(SaveState s)
        {
            if (s == null) return 1.0;

            int allure = CalcAllure(s);
            double m = 1.0 + allure * 0.020;

            if (s.upgrades != null)
            {
                for (int i = 0; i < GameCatalog.SexyUpgrades.Length; i++)
                {
                    SexyUpgrade u = GameCatalog.SexyUpgrades[i];
                    if (u.BloodMult > 0 && s.upgrades.Contains(u.Id))
                        m *= u.BloodMult;
                }
            }

            m *= Math.Pow(1.11, Math.Max(0, Math.Min(20, s.repGlamour)));
            m *= Math.Pow(1.25, GetMetaLevel(s, "meta_blood"));
            m *= CrimsonProgressionBalance.CalcRoseBloodMult(s);
            m *= CrimsonProgressionBalance.CalcLunarSealBloodMult(s);
            m *= CrimsonProgressionBalance.CalcMissionBloodMult(s);

            if (s.nightmareUnlocked) m *= 1.05;
            if (s.moonTimeLeft > 0f) m *= 2.0;

            return m;
        }

        public static double CalcCrowdComboMult(SaveState s, int followers)
        {
            if (followers <= 1) return 1.0;
            double f = followers - 1;
            double capped = Math.Min(f, 25.0);
            double extra = 0.16 * capped + 0.015 * Math.Pow(capped, 1.35);
            if (f > 25.0)
                extra += 0.08 * (f - 25.0);
            int metaCourt = GetMetaLevel(s, "meta_court");
            int repRitual = s != null ? Math.Max(0, s.repRitual) : 0;
            double amp = 1.0 + 0.15 * metaCourt + 0.10 * repRitual;
            return 1.0 + extra * amp;
        }

        public static double CalcPassiveBloodPerSec(SaveState s, double bloodMult)
        {
            if (s == null || s.girlCounts == null) return 0.0;

            // REGLE CRITIQUE : 0.0 strict tant que l'amelioration temporaire rep_tithe n'est pas achetee dans la run
            int lvlTithe = Math.Max(0, Math.Min(6, s.repTithe));
            if (lvlTithe <= 0) return 0.0;

            double baseVal = 0.0;
            int len = Math.Min(s.girlCounts.Length, GameCatalog.GirlTypes.Length);
            for (int i = 0; i < len; i++)
            {
                int count = s.girlCounts[i];
                if (count > 0)
                    baseVal += count * GameCatalog.GirlTypes[i].SacrificeBlood;
            }
            if (baseVal <= 0.0) return 0.0;

            int repRitual = Math.Max(0, s.repRitual);
            // Note : bloodMult provient de CalcBloodMultiplier(s), qui inclut deja meta_blood (1.25^lvl)
            return baseVal * (0.035 * lvlTithe) * Math.Max(0.0, bloodMult) * (1.0 + 0.12 * repRitual);
        }
    }
}
