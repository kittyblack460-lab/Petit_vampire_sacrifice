namespace CrimsonCampus
{
    /// <summary>Compact 1-2 word labels for active predator chips.</summary>
    public static class HudThreatBannerText
    {
        public static string Hunters(int activeHunters, int activeElites, int activeHounds = 0, int activeExorcists = 0)
        {
            if (activeElites > 0 && activeHunters > activeElites)
                return $"INQ. x{activeElites} + {activeHunters - activeElites}";
            if (activeElites > 0)
                return activeElites > 1 ? $"INQUISITEURS x{activeElites}" : "INQUISITEUR";
            if (activeExorcists > 0 && activeExorcists == activeHunters)
                return activeExorcists > 1 ? $"EXORCISTES x{activeExorcists}" : "EXORCISTE";
            if (activeHounds > 0 && activeHounds == activeHunters)
                return activeHounds > 1 ? $"LIMIERS x{activeHounds}" : "LIMIER";
            if (activeExorcists > 0 || activeHounds > 0)
                return $"INQUISITION x{activeHunters}";
            return activeHunters > 1 ? $"CHASSEURS x{activeHunters}" : "CHASSEUR";
        }

        public static string Wolves(int activeWolves, int activeAlphas, int activeWolfBosses = 0)
        {
            if (activeWolfBosses > 0)
            {
                int others = activeWolves - activeWolfBosses;
                string bossLabel = CrimsonLoc.Pick6("BOSS LOUP", "WOLF BOSS", "JEFE LOBO", "WOLF-BOSS", "BOSS LUPO", "CHEFE LOBO");
                if (others > 0)
                    return $"{bossLabel} +{others}";
                return activeWolfBosses > 1 ? $"{bossLabel} x{activeWolfBosses}" : bossLabel;
            }
            if (activeAlphas > 0 && activeWolves > activeAlphas)
                return $"ALPHA x{activeAlphas} + {activeWolves - activeAlphas}";
            if (activeAlphas > 0)
                return activeAlphas > 1 ? $"ALPHAS x{activeAlphas}" : CrimsonLoc.Pick6("LOUP ALPHA", "ALPHA WOLF", "LOBO ALFA", "ALPHA-WOLF", "LUPO ALFA", "LOBO ALFA");
            return activeWolves > 1
                ? $"{CrimsonLoc.Pick6("LOUPS", "WOLVES", "LOBOS", "WOLFE", "LUPI", "LOBOS")} x{activeWolves}"
                : CrimsonLoc.Pick6("LOUP-GAROU", "WEREWOLF", "HOMBRE LOBO", "WERWOLF", "LUPO MANNARO", "LOBISOMEM");
        }
    }
}
