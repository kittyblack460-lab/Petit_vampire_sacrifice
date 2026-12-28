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

        public static float CalcMaxCharmUpgradeBonus()
        {
            float maxBonus = 0f;
            for (int i = 0; i < GameCatalog.MetaUpgrades.Length; i++)
            {
                if (GameCatalog.MetaUpgrades[i].Id == "meta_magnet")
                {
                    maxBonus += GameCatalog.MetaUpgrades[i].MaxLevel * 0.22f;
                    break;
                }
            }
            for (int i = 0; i < GameCatalog.SexyUpgrades.Length; i++)
            {
                if (GameCatalog.SexyUpgrades[i].CharmSpeedBonus > 0f)
                    maxBonus += GameCatalog.SexyUpgrades[i].CharmSpeedBonus;
            }
            return Mathf.Max(0.01f, maxBonus);
        }

        public static float CalcCharmPowerProgress01(SaveState s)
        {
            if (s == null) return 0f;
            float bonus = GetMetaLevel(s, "meta_magnet") * 0.22f;
            if (s.upgrades != null)
            {
                for (int i = 0; i < GameCatalog.SexyUpgrades.Length; i++)
                {
                    SexyUpgrade u = GameCatalog.SexyUpgrades[i];
                    if (u.CharmSpeedBonus > 0f && s.upgrades.Contains(u.Id))
                        bonus += u.CharmSpeedBonus;
                }
            }
            float maxBonus = CalcMaxCharmUpgradeBonus();
            float effectiveBonus = bonus;
            if (s.moonTimeLeft > 0f)
            {
                effectiveBonus = ((1f + bonus) * 1.8f) - 1f;
            }
            return Mathf.Clamp01(effectiveBonus / maxBonus);
        }

        public const float BatEntourageSpeedBonus = 0.03f;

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
            if (s.batEntourageUnlocked) m *= (1f + BatEntourageSpeedBonus);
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

        public static float CalcSuperPowerCooldown(SaveState s)
        {
            int lvl = Mathf.Clamp(GetMetaLevel(s, "meta_super_cd"), 0, 5);
            return Mathf.Max(60f, 90f - lvl * 6f);
        }

        public static int CalcMaxRoamingGirls(SaveState s)
        {
            if (s == null) return 18;
            return 18
                + Math.Max(0, s.repParty) * 3
                + GetMetaLevel(s, "meta_court") * 3
                + GetMetaLevel(s, "meta_bloom") * 4;
        }

        public static float CalcGirlSpawnInterval(SaveState s)
        {
            int repParty = s != null ? Math.Max(0, s.repParty) : 0;
            int metaBloom = GetMetaLevel(s, "meta_bloom");
            float baseInterval = Mathf.Max(0.38f, 1.15f - repParty * 0.06f);
            float bloomMult = 1f + metaBloom * 0.25f;
            float minInterval = metaBloom > 0 ? 0.20f : 0.38f;
            return Mathf.Max(minInterval, baseInterval / bloomMult);
        }

        public static float CalcGirlExtraSpawnChance(SaveState s)
        {
            int metaBloom = GetMetaLevel(s, "meta_bloom");
            return Mathf.Clamp01(metaBloom * 0.15f);
        }

        public const int GirlCliqueMinSize = 5;
        public const int GirlCliqueMaxSize = 10;
        public const int GirlCliqueMaxSoftOverflow = 4;

        private static readonly float[] GirlCliqueIntervalsByLevel = { 0f, 55f, 46f, 38f, 32f, 26f, 21f };

        public static float CalcGirlCliqueIntervalSec(SaveState s)
        {
            int lvl = Mathf.Clamp(GetMetaLevel(s, "meta_cliques"), 0, GirlCliqueIntervalsByLevel.Length - 1);
            return GirlCliqueIntervalsByLevel[lvl];
        }

        public static float CalcGirlCliqueInitialDelaySec(SaveState s)
        {
            float interval = CalcGirlCliqueIntervalSec(s);
            return interval > 0f ? interval * 0.45f : 0f;
        }

        public static float CalcGirlAttractionSpeed(SaveState s)
        {
            if (s == null || s.repLure <= 0) return 0f;
            int lvl = Math.Min(5, s.repLure);
            float spd = 1.35f + lvl * 0.45f;
            if (s.moonTimeLeft > 0f) spd *= 1.30f;
            return spd;
        }

        public const int RadarMaxLevel = 4;
        public const float RadarBaseCameraHalfHeight = 9.8f;

        public static bool IsRadarFullMap(SaveState s)
        {
            return GetMetaLevel(s, "meta_radar") >= RadarMaxLevel;
        }

        public static float CalcRadarRadiusForLevel(int level)
        {
            if (level <= 0) return RadarBaseCameraHalfHeight * 1.5f; // 14.7u (1.5x demi-hauteur d'ecran)
            if (level == 1) return 24.5f;
            if (level == 2) return 36.0f;
            if (level == 3) return 50.0f;
            return float.PositiveInfinity; // Niveau 4 : toute la carte revelee
        }

        public static float CalcRadarRadius(SaveState s)
        {
            return CalcRadarRadiusForLevel(GetMetaLevel(s, "meta_radar"));
        }

        public const int FovMaxLevel = 5;
        public const float FovBonusPerLevel = 0.07f; // 5 paliers x +7% = +35% FOV max

        public static float CalcCameraFovMultForLevel(int level)
        {
            int clamped = Mathf.Clamp(level, 0, FovMaxLevel);
            return 1f + clamped * FovBonusPerLevel;
        }

        public static float CalcCameraFovMult(SaveState s)
        {
            return CalcCameraFovMultForLevel(GetMetaLevel(s, "meta_fov"));
        }
    }
}
