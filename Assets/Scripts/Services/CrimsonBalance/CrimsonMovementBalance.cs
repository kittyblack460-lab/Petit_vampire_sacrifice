using System;
using UnityEngine;
using static CrimsonCampus.CrimsonMetaBalance;

namespace CrimsonCampus
{
    internal static class CrimsonMovementBalance
    {
        public static float CalcCharmAuraRadius(SaveState s)
        {
            if (s == null) return 2.9f;
            float r = 2.9f + GetMetaLevel(s, "meta_magnet") * 0.4f;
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
            float speed = 1f + GetMetaLevel(s, "meta_magnet") * 0.18f;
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

        public static float CalcPlayerSpeed(SaveState s)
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
            m += Math.Max(0, s.repBoots) * 0.15f;
            m += GetMetaLevel(s, "meta_shield") * 0.06f;
            if (s.moonTimeLeft > 0f) m *= 1.3f;
            if (s.eternalNightAchieved) m *= 1.25f;
            return 7.8f * m;
        }

        public static float CalcDashCooldown(SaveState s, float baseCd, float wingsCd)
        {
            bool hasWings = s != null && s.upgrades != null && s.upgrades.Contains("wings");
            float cd = hasWings ? wingsCd : baseCd;
            int reflex = GetMetaLevel(s, "meta_reflex");
            int ward = s != null ? Math.Max(0, s.repWard) : 0;
            cd *= Mathf.Pow(0.90f, reflex) * Mathf.Pow(0.92f, ward);
            return Mathf.Max(0.90f, cd);
        }

        public static float CalcDashInvulnBonus(SaveState s)
        {
            return Mathf.Min(0.15f, GetMetaLevel(s, "meta_reflex") * 0.03f);
        }

        public static int CalcMaxRoamingGirls(SaveState s)
        {
            if (s == null) return 16;
            return 16 + Math.Max(0, s.repParty) * 4 + GetMetaLevel(s, "meta_court") * 3;
        }
    }
}
