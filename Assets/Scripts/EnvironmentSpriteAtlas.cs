using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Procedural nocturnal gothic pixel-art atlas for the Crimson Campus environment:
    /// seamless terrain & cobble tiles, kerbs, wrought-iron fences & gates, 4 bespoke buildings,
    /// 6 tree varieties, 3 bush styles, Victorian lamps, animated props, and the Crimson Altar.
    /// Zero external assets; all sprites are generated once and cached.
    /// </summary>
    public static class EnvironmentSpriteAtlas
    {
        public static Sprite GetGrassTileSprite() { return EnvTerrainSprites.GetGrassTileSprite(); }

        public static Sprite GetGroundTileSprite(string kind) { return EnvMapVariantTiles.GetGroundTileSprite(kind); }

        public static Sprite GetRectObstacleSprite(MapObstacleRect obs) { return EnvMapVariantTiles.GetRectObstacleSprite(obs); }

        public static Sprite GetCobbleTileSprite(bool isPlaza = false) { return EnvTerrainSprites.GetCobbleTileSprite(isPlaza); }

        public static Sprite GetPathBorderSprite(bool horizontal) { return EnvTerrainSprites.GetPathBorderSprite(horizontal); }

        public static Sprite GetFenceSegmentSprite(bool horizontal) { return EnvFenceSprites.GetFenceSegmentSprite(horizontal); }

        public static Sprite GetFencePillarSprite() { return EnvFenceSprites.GetFencePillarSprite(); }

        public static Sprite GetCampusGateSprite() { return EnvFenceSprites.GetCampusGateSprite(); }

        public static Sprite GetBuildingSprite(BuildingData b) { return EnvBuildingSprites.GetBuildingSprite(b); }

        public static Sprite GetTreeSprite(int treeStyle) { return EnvVegetationSprites.GetTreeSprite(treeStyle); }

        public static Sprite GetBushSprite(int style) { return EnvVegetationSprites.GetBushSprite(style); }

        public static Sprite GetLampSprite() { return EnvPropSprites.GetLampSprite(); }

        public static Sprite GetPropSprite(string propKind, int animFrame = 0) { return EnvPropSprites.GetPropSprite(propKind, animFrame); }

        public static Sprite GetAltarBaseSprite() { return EnvAltarSprites.GetAltarBaseSprite(); }

        public static Sprite GetAltarSigilSprite(bool isRitual = false) { return EnvAltarSprites.GetAltarSigilSprite(isRitual); }

        public static Sprite GetAltarColdStoneBaseSprite() { return EnvAltarEvolutionSprites.GetAltarColdStoneBaseSprite(); }

        public static Sprite GetAltarCandleSprite(int frame) { return EnvAltarEvolutionSprites.GetAltarCandleSprite(frame); }

        public static Sprite GetAltarFissuresOverlaySprite() { return EnvAltarEvolutionSprites.GetAltarFissuresOverlaySprite(); }

        public static Sprite GetAltarEclipseHaloSprite() { return EnvAltarEvolutionSprites.GetAltarEclipseHaloSprite(); }

        public static Sprite GetAltarInnerCrownSprite() { return EnvAltarEvolutionSprites.GetAltarInnerCrownSprite(); }

        public static Sprite GetSatelliteNodeOuterSprite(int tierKind) { return EnvAltarEvolutionSprites.GetSatelliteNodeOuterSprite(tierKind); }

        public static Sprite GetSatelliteNodeInnerSprite(int tierKind) { return EnvAltarEvolutionSprites.GetSatelliteNodeInnerSprite(tierKind); }

        public static Sprite GetLeyLineSegmentSprite() { return EnvAltarEvolutionSprites.GetLeyLineSegmentSprite(); }

        public static Sprite GetLeyEnergyPulseSprite() { return EnvAltarEvolutionSprites.GetLeyEnergyPulseSprite(); }

        public static Sprite GetGroundMemorySprite(int kind, int variant) { return EnvAltarEvolutionSprites.GetGroundMemorySprite(kind, variant); }
    }
}
