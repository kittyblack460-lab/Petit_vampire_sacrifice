using System;
using UnityEngine;

namespace CrimsonCampus
{
    internal static class CrimsonMetaBalance
    {
        public static int GetMetaLevel(SaveState s, string id)
        {
            if (s == null || s.metaUpgrades == null || string.IsNullOrEmpty(id)) return 0;
            for (int i = 0; i < s.metaUpgrades.Count; i++)
            {
                MetaUpgradeLevel entry = s.metaUpgrades[i];
                if (entry != null && entry.Id == id)
                    return Math.Max(0, entry.Level);
            }
            return 0;
        }

        public static void SetMetaLevel(SaveState s, string id, int level)
        {
            if (s == null || string.IsNullOrEmpty(id)) return;
            s.EnsureValid();
            int clamped = Math.Max(0, level);
            for (int i = 0; i < s.metaUpgrades.Count; i++)
            {
                MetaUpgradeLevel entry = s.metaUpgrades[i];
                if (entry != null && entry.Id == id)
                {
                    entry.Level = clamped;
                    return;
                }
            }
            s.metaUpgrades.Add(new MetaUpgradeLevel { Id = id, Level = clamped });
        }

        public static int GetMetaUpgradeCost(MetaUpgradeDef def, int currentLevel)
        {
            if (def == null) return 0;
            int lvl = Math.Max(0, currentLevel);
            return Math.Max(1, (int)Math.Floor(def.BaseCost * Math.Pow(def.CostMult, lvl)));
        }
    }
}
