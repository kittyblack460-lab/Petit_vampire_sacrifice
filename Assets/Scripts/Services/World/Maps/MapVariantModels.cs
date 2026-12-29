using System;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Ground surface patch (cobble road, plaza, marble ballroom, crimson carpet, pond, gravel, sidewalk, etc.).
    /// </summary>
    [Serializable]
    public class MapSurfaceRect
    {
        public string Name;
        public Vector2 Center;
        public Vector2 Size;
        public string SurfaceKind;
        public Color Tint = Color.white;
        public int SortingOrder = -9990;
    }

    /// <summary>
    /// Rectangular architectural or environmental obstacle (hedges, cloister walls, balustrades, ponds, mausoleums, patio walls).
    /// </summary>
    [Serializable]
    public class MapObstacleRect
    {
        public string Id;
        public string DisplayName;
        public Rect Bounds;
        public string VisualKind;
        public Color PrimaryColor = Color.white;
        public Color AccentColor = Color.gray;
        public Color TrimColor = Color.white;
        public bool BlocksMovement = true;
        public bool DrawOnMinimap = true;
        public Color MinimapColor = new Color(0.24f, 0.14f, 0.28f, 1f);
        public int SortingOrderOffset;
    }

    /// <summary>
    /// Named zone rectangle for HUD zone readout and orientation.
    /// </summary>
    [Serializable]
    public class MapZoneLabel
    {
        public Rect Bounds;
        public string NameFr;
        public string NameEn;
        public string NameEs;
        public string NameDe; // facultatifs : sans eux, CrimsonLoc.Pick
        public string NameIt;
        public string NamePt;
    }

    /// <summary>
    /// Signature challenge modifier attached to each map variant (1 distinct extra challenge per extra map):
    /// - Map 1 (classic): Main Story courtyard (Altar stays open outside Morgana's Final Duel)
    /// - Map 2 (cloister): Lethal Holy Water Fountains
    /// - Map 3 (alleys): Lethal Floor Wooden Spikes
    /// - Map 4 (ballroom): Lethal Solar Rays descending from the sky
    /// </summary>
    public enum NgPlusScenarioKind
    {
        VarehimAltar = 0,
        HolyFountains = 1,
        HunterSpikes = 2,
        SolarRays = 3
    }

    /// <summary>
    /// Complete data-driven definition for a Crimson Campus map variant (same 103.95 x 75.075 world footprint).
    /// </summary>
    [Serializable]
    public class MapVariantDefinition
    {
        public string Id;
        public NgPlusScenarioKind NgPlusScenario = NgPlusScenarioKind.VarehimAltar;
        public string NgPlusBadgeFr = "NORMAL";
        public string NgPlusBadgeEn = "NORMAL";
        public string NgPlusBadgeEs = "NORMAL";
        public string NgPlusFeatureFr = "";
        public string NgPlusFeatureEn = "";
        public string NgPlusFeatureEs = "";

        public string DisplayNameFr;
        public string DisplayNameEn;
        public string DisplayNameEs;
        public string TaglineFr;
        public string TaglineEn;
        public string TaglineEs;
        public string VibeTagsFr;
        public string VibeTagsEn;
        public string VibeTagsEs;

        public Color AccentColor = new Color(0.88f, 0.16f, 0.34f, 1f);
        public Color CameraBgColor = new Color(0.03f, 0.015f, 0.05f, 1f);
        public string BaseGroundKind = "grass";
        public Color BaseGroundTint = Color.white;
        public Color FenceTint = Color.white;
        public Color LampGlowColor = new Color(1f, 0.76f, 0.42f, 0.34f);
        public Color AltarGlowColor = new Color(0.95f, 0.14f, 0.32f, 0.42f);

        public bool UseClassicCrossLayout;
        public bool ShowPerimeterFence = true;
        public bool EnableTrees;
        public float NorthSouthGateGap = 6.2f;

        public Vector2 AltarPos = WorldConfig.AltarPos;
        public Vector2 PlayerStartPos = WorldConfig.PlayerStartPos;
        public string DefaultZoneFr = "COUR CENTRALE";
        public string DefaultZoneEn = "CENTRAL COURTYARD";
        public string DefaultZoneEs = "PATIO CENTRAL";

        public BuildingData[] Buildings = Array.Empty<BuildingData>();
        public MapSurfaceRect[] Surfaces = Array.Empty<MapSurfaceRect>();
        public MapObstacleRect[] RectObstacles = Array.Empty<MapObstacleRect>();
        public CampusSceneryData.ExtraTree[] Trees = Array.Empty<CampusSceneryData.ExtraTree>();
        public Vector2[] Lamps = Array.Empty<Vector2>();
        /// <summary>Rayon solide au pied des lampadaires ; 0 = on passe a travers.</summary>
        public float LampRadius;
        public CampusSceneryData.PropPlacement[] Props = Array.Empty<CampusSceneryData.PropPlacement>();
        public Vector2[] BloodSpots = Array.Empty<Vector2>();
        public MapZoneLabel[] Zones = Array.Empty<MapZoneLabel>();

        public string GetLocalizedName()
        {
            return CrimsonLoc.Pick(DisplayNameFr, DisplayNameEn, DisplayNameEs);
        }

        public string GetLocalizedTagline()
        {
            return CrimsonLoc.Pick(TaglineFr, TaglineEn, TaglineEs);
        }

        public string GetLocalizedVibeTags()
        {
            return CrimsonLoc.Pick(VibeTagsFr, VibeTagsEn, VibeTagsEs);
        }

        public string GetLocalizedNgPlusBadge()
        {
            return CrimsonLoc.Pick(NgPlusBadgeFr, NgPlusBadgeEn, NgPlusBadgeEs);
        }

        public string GetLocalizedNgPlusFeature()
        {
            return CrimsonLoc.Pick(NgPlusFeatureFr, NgPlusFeatureEn, NgPlusFeatureEs);
        }

        /// <summary>Carte v2 : images Blender, couche de lumiere et composition de <see cref="WorldV2Layout"/>. Null = carte dessinee par le code.</summary>
        public WorldV2Layout V2;
        public bool IsArtV2 => V2 != null;

        public bool IsNgPlus => NgPlusScenario != NgPlusScenarioKind.VarehimAltar;
    }
}
