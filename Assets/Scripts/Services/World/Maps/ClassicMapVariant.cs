using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Exact representation of the original Crimson Campus layout (map 0).
    /// </summary>
    internal static class ClassicMapVariant
    {
        private static MapVariantDefinition _cached;

        public static MapVariantDefinition Get()
        {
            if (_cached != null) return _cached;

            _cached = new MapVariantDefinition
            {
                Id = "classic",
                NgPlusScenario = NgPlusScenarioKind.VarehimAltar,
                NgPlusBadgeFr = "MODE NORMAL",
                NgPlusBadgeEn = "NORMAL MODE",
                NgPlusBadgeEs = "MODO NORMAL",
                NgPlusFeatureFr = "Jeu normal (sans Varehim a l'Autel). En New Game+ (apres la fin) : Varehim bloque l'Autel 15s/30s.",
                NgPlusFeatureEn = "Normal game (no Varehim at the Altar). In New Game+ (after beating the game): Varehim seals the Altar 15s/30s.",
                NgPlusFeatureEs = "Juego normal (sin Varehim en el Altar). En New Game+ (al terminar): Varehim bloquea el Altar 15s/30s.",
                DisplayNameFr = "Campus Cramoisi",
                DisplayNameEn = "Crimson Campus",
                DisplayNameEs = "Campus Carmesi",
                TaglineFr = "La cour classique en croix avec ses 4 grands batiments gothiques.",
                TaglineEn = "The classic cross-shaped courtyard with 4 grand gothic buildings.",
                TaglineEs = "El patio clasico en cruz con sus 4 grandes edificios goticos.",
                VibeTagsFr = "Symetrique  |  Espaces ouverts  |  Original",
                VibeTagsEn = "Symmetrical  |  Open grounds  |  Original",
                VibeTagsEs = "Simetrico  |  Espacios abiertos  |  Original",
                AccentColor = CatalogColors.Hex("#e11d48"),
                CameraBgColor = CatalogColors.Hex("#08040c"),
                BaseGroundKind = "grass",
                BaseGroundTint = Color.white,
                FenceTint = Color.white,
                LampGlowColor = new Color(1f, 0.76f, 0.42f, 0.34f),
                AltarGlowColor = new Color(0.95f, 0.14f, 0.32f, 0.42f),
                UseClassicCrossLayout = true,
                ShowPerimeterFence = true,
                EnableTrees = WorldConfig.TreesEnabled,
                NorthSouthGateGap = 6.2f,
                AltarPos = WorldConfig.AltarPos,
                PlayerStartPos = WorldConfig.PlayerStartPos,
                DefaultZoneFr = "COUR CENTRALE",
                DefaultZoneEn = "CENTRAL COURTYARD",
                DefaultZoneEs = "PATIO CENTRAL",
                Buildings = CampusLayoutCatalog.Buildings,
                Lamps = CampusLayoutCatalog.Lamps,
                Props = CampusSceneryData.Props,
                BloodSpots = new Vector2[]
                {
                    new Vector2(47.93f, 41.35f), new Vector2(56.13f, 40.66f),
                    new Vector2(48.74f, 33.26f), new Vector2(55.90f, 33.96f),
                    new Vector2(51.98f, 44.47f), new Vector2(52.21f, 30.26f),
                    new Vector2(41.58f, 37.42f), new Vector2(62.60f, 37.77f),
                    new Vector2(20.21f, 53.71f), new Vector2(83.16f, 53.36f),
                    new Vector2(20.21f, 21.02f), new Vector2(83.16f, 21.02f)
                },
                Zones = new MapZoneLabel[]
                {
                    new MapZoneLabel { Bounds = new Rect(0f, 38f, 34f, 38f), NameFr = "BIBLIOTHEQUE", NameEn = "LIBRARY", NameEs = "BIBLIOTECA" },
                    new MapZoneLabel { Bounds = new Rect(56f, 38f, 48f, 38f), NameFr = "CAFE LUNAIRE", NameEn = "LUNAR CAFE", NameEs = "CAFE LUNAR" },
                    new MapZoneLabel { Bounds = new Rect(0f, 0f, 34f, 27f), NameFr = "SORORITE", NameEn = "SORORITY", NameEs = "HERMANDAD" },
                    new MapZoneLabel { Bounds = new Rect(56f, 0f, 48f, 27f), NameFr = "OBSERVATOIRE", NameEn = "OBSERVATORY", NameEs = "OBSERVATORIO" }
                }
            };

            return _cached;
        }
    }
}
