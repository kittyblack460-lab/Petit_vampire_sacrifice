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
    }
}
