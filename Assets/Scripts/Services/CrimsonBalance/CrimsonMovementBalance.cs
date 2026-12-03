using System;
using UnityEngine;
using static CrimsonCampus.CrimsonMetaBalance;

namespace CrimsonCampus
{
    internal static class CrimsonMovementBalance
    {
        public static float CalcCharmAuraRadius(SaveState s)
        {
            if (s == null) return 3.3f;
            float r = 3.3f + GetMetaLevel(s, "meta_magnet") * 0.5f;
            if (s.upgrades != null)
            {
                for (int i = 0; i < GameCatalog.SexyUpgrades.Length; i++)
                {
                    SexyUpgrade u = GameCatalog.SexyUpgrades[i];
                    if (s.upgrades.Contains(u.Id))
                        r += u.AuraBonus;
                }
            }
            r += Math.Max(0, s.repBoots) * 0.5f;
            if (s.moonTimeLeft > 0f) r += 1.4f;
            return r;
        }

        public static float CalcCharmSpeedMult(SaveState s, int followers)
        {
            if (s == null) return 1f;
            float speed = 1f + GetMetaLevel(s, "meta_magnet") * 0.22f;
            if (s.upgrades != null)
            {
                for (int i = 0; i < GameCatalog.SexyUpgrades.Length; i++)
                {
                    SexyUpgrade u = GameCatalog.SexyUpgrades[i];
                    if (s.upgrades.Contains(u.Id))
                        speed += u.CharmSpeedBonus;
                }
            }
            if (followers >= 20) speed += 0.20f;
            else if (followers >= 12) speed += 0.10f;
            if (s.moonTimeLeft > 0f) speed *= 1.8f;
            return speed;
        }

        public static float CalcPlayerSpeedWithoutBloodMoon(SaveState s)
        {
            if (s == null) return 7.8f;
            float m = 1f;
            if (s.upgrades != null)
            {
                for (int i = 0; i < GameCatalog.SexyUpgrades.Length; i++)
                {
                    SexyUpgrade u = GameCatalog.SexyUpgrades[i];
                    if (s.upgrades.Contains(u.Id))
                        m += u.SpeedBonus;
                }
            }
            m += Math.Max(0, s.repBoots) * 0.10f;
            m += GetMetaLevel(s, "meta_shield") * 0.08f;
            if (s.eternalNightAchieved) m *= 1.25f;
            return 7.8f * m;
        }

        public static float CalcPlayerSpeed(SaveState s)
        {
            float speed = CalcPlayerSpeedWithoutBloodMoon(s);
            if (s != null && s.moonTimeLeft > 0f) speed *= 1.3f;
            return speed;
        }

        public static float CalcDashCooldown(SaveState s, float baseCd, float wingsCd)
        {
            bool hasWings = s != null && s.upgrades != null && s.upgrades.Contains("wings");
            float cd = hasWings ? wingsCd : baseCd;
            int reflex = GetMetaLevel(s, "meta_reflex");
            int ward = s != null ? Math.Max(0, s.repWard) : 0;
            cd *= Mathf.Pow(0.89f, reflex) * Mathf.Pow(0.91f, ward);
            return Mathf.Max(0.80f, cd);
        }

        public static float CalcDashInvulnBonus(SaveState s)
        {
            return Mathf.Min(0.20f, GetMetaLevel(s, "meta_reflex") * 0.04f);
        }

        public static int CalcMaxRoamingGirls(SaveState s)
        {
            if (s == null) return 18;
            return 18 + Math.Max(0, s.repParty) * 3 + GetMetaLevel(s, "meta_court") * 3;
        }

        public static float CalcGirlAttractionSpeed(SaveState s)
        {
            if (s == null || s.repLure <= 0) return 0f;
            int lvl = Math.Min(5, s.repLure);
            float spd = 1.35f + lvl * 0.45f;
            if (s.moonTimeLeft > 0f) spd *= 1.30f;
            return spd;
        }
    }
}
