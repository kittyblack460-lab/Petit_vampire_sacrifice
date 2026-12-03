using UnityEngine;
namespace CrimsonCampus
{
    public static class WorldConfig
    {
        // Conversion 1 unite Unity = 16 pixels (carte etendue +10% : 99 x 71.5)
        public const float WorldW = 99f;
        public const float WorldH = 71.5f;
        public const float BorderPad = 1.8f;

        // Autel Cramoisi au centre de la cour (+50% sang & zone sanctuaire protectrice)
        public static readonly Vector2 AltarPos = new Vector2(49.5f, 35.75f);
        public const float AltarRadius = 4.0f;
        public const float AltarSanctuaryRadius = AltarRadius + 0.6f;
        public const bool AltarSanctuaryEnabled = false;
        public const bool SacrificeOutsideAltarEnabled = false;
        public static readonly bool TreesEnabled = false;

        // Point de depart du joueur
        public static readonly Vector2 PlayerStartPos = new Vector2(49.5f, 28.05f);

        public const string SaveKey = "crimson_campus_unity_v4";
        public const string LegacySaveKeyV3 = "crimson_campus_unity_v3";
        public const string LegacySaveKeyV2 = "crimson_campus_unity_v2";
    }
}
