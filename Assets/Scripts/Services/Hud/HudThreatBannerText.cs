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
                return activeElites > 1
                    ? CrimsonLoc.Pick6("INQUISITEURS", "INQUISITORS", "INQUISIDORES", "INQUISITOREN", "INQUISITORI", "INQUISIDORES") + $" x{activeElites}"
                    : CrimsonLoc.Pick6("INQUISITEUR", "INQUISITOR", "INQUISIDOR", "INQUISITOR", "INQUISITORE", "INQUISIDOR");
            if (activeExorcists > 0 && activeExorcists == activeHunters)
                return activeExorcists > 1
                    ? CrimsonLoc.Pick6("EXORCISTES", "EXORCISTS", "EXORCISTAS", "EXORZISTEN", "ESORCISTI", "EXORCISTAS") + $" x{activeExorcists}"
                    : CrimsonLoc.Pick6("EXORCISTE", "EXORCIST", "EXORCISTA", "EXORZIST", "ESORCISTA", "EXORCISTA");
            if (activeHounds > 0 && activeHounds == activeHunters)
                return activeHounds > 1
                    ? CrimsonLoc.Pick6("LIMIERS", "HOUNDS", "SABUESOS", "BLUTHUNDE", "SEGUGI", "SABUJOS") + $" x{activeHounds}"
                    : CrimsonLoc.Pick6("LIMIER", "HOUND", "SABUESO", "BLUTHUND", "SEGUGIO", "SABUJO");
            if (activeExorcists > 0 || activeHounds > 0)
                return CrimsonLoc.Pick6("INQUISITION", "INQUISITION", "INQUISICION", "INQUISITION", "INQUISIZIONE", "INQUISICAO") + $" x{activeHunters}";
            return activeHunters > 1
                ? CrimsonLoc.Pick6("CHASSEURS", "HUNTERS", "CAZADORES", "JAGER", "CACCIATORI", "CACADORES") + $" x{activeHunters}"
                : CrimsonLoc.Pick6("CHASSEUR", "HUNTER", "CAZADOR", "JAGER", "CACCIATORE", "CACADOR");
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
            string alpha = CrimsonLoc.Pick6("ALPHA", "ALPHA", "ALFA", "ALPHA", "ALFA", "ALFA");
            if (activeAlphas > 0 && activeWolves > activeAlphas)
                return $"{alpha} x{activeAlphas} + {activeWolves - activeAlphas}";
            if (activeAlphas > 0)
                return activeAlphas > 1 ? CrimsonLoc.Pick6("ALPHAS", "ALPHAS", "ALFAS", "ALPHAS", "ALFA", "ALFAS") + $" x{activeAlphas}" : CrimsonLoc.Pick6("LOUP ALPHA", "ALPHA WOLF", "LOBO ALFA", "ALPHA-WOLF", "LUPO ALFA", "LOBO ALFA");
            return activeWolves > 1
                ? $"{CrimsonLoc.Pick6("LOUPS", "WOLVES", "LOBOS", "WOLFE", "LUPI", "LOBOS")} x{activeWolves}"
                : CrimsonLoc.Pick6("LOUP-GAROU", "WEREWOLF", "HOMBRE LOBO", "WERWOLF", "LUPO MANNARO", "LOBISOMEM");
        }
    }
}
