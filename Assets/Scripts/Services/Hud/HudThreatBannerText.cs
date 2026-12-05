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
                return activeWolfBosses > 1 ? $"BOSS LOUPS x{activeWolfBosses}" : "BOSS LOUP";
            if (activeAlphas > 0 && activeWolves > activeAlphas)
                return $"ALPHA x{activeAlphas} + {activeWolves - activeAlphas}";
            if (activeAlphas > 0)
                return activeAlphas > 1 ? $"ALPHAS x{activeAlphas}" : "LOUP ALPHA";
            return activeWolves > 1 ? $"LOUPS x{activeWolves}" : "LOUP-GAROU";
        }
    }
}
