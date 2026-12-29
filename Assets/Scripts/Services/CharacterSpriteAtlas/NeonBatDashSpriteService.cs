using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Chauve-souris neon du Dash (37,5 pixels par unite) : corps presque noir dessine par ses tubes de lumiere, vol de cote, de face
    /// et de dos, cape, mini chauves-souris, etincelle, et le halo de chaque image. Meme decoupage que BatDashSpriteService.
    /// </summary>
    internal static class NeonBatDashSpriteService
    {
        internal const int FlightFrames = 10;
        internal const int BurstFrame = 10;   // jaillit de la cape, ailes levees
        internal const int FoldFrame = 11;    // replie ses ailes avant de redevenir vampire
        internal const int FormFrames = 12;
        internal const float BodyRise = 30f;  // hauteur du corps en vol au-dessus des pieds du vampire, en pixels
        private const int SparkFrames = 4;
        private const float GroundRow = 7f;   // rang du sol dans les planches de 144 px
        private const float FlightRow = 72f - BodyRise;
        private const string CapeSheet = "Characters/Designs/dash_neon_cape";

        private static readonly string[] FormSheets =
        {
            "Characters/Designs/dash_neon_cote",
            "Characters/Designs/dash_neon_face",
            "Characters/Designs/dash_neon_dos"
        };

        // Cles a part de celles de la chauve-souris gothique, dans la meme memoire
        private const int FormKey = 20000;
        private const int CapeKey = 21000;
        private const int FormHaloKey = 22000;
        private const int CapeHaloKey = 23000;

        private static Sprite[] _miniFrames;
        private static Sprite[] _sparkFrames;
        private static Sprite[] _sparkHaloFrames;

        /// <param name="frame">0 a 9 = battement d'ailes, puis BurstFrame et FoldFrame.</param>
        public static Sprite GetBatDashSprite(BatDashView view, int frame)
        {
            int f = Mathf.Clamp(frame, 0, FormFrames - 1);
            return BatDashSpriteService.GetReadableCell(FormKey + (int)view * 100 + f, FormSheets[(int)view], f, false, FlightRow);
        }

        public static Sprite GetCapeSprite(int frame)
        {
            int f = Mathf.Clamp(frame, 0, BatDashSpriteService.CapeFrames - 1);
            return BatDashSpriteService.GetReadableCell(CapeKey + f, CapeSheet, f, false, GroundRow);
        }

        /// <summary>Lumiere douce autour des tubes, alignee sur GetBatDashSprite. A dessiner en additif.</summary>
        public static Sprite GetBatDashHalo(BatDashView view, int frame)
        {
            int f = Mathf.Clamp(frame, 0, FormFrames - 1);
            return BatDashSpriteService.GetReadableCell(FormHaloKey + (int)view * 100 + f, FormSheets[(int)view] + "_halo", f, false, FlightRow);
        }

        public static Sprite GetCapeHalo(int frame)
        {
            int f = Mathf.Clamp(frame, 0, BatDashSpriteService.CapeFrames - 1);
            return BatDashSpriteService.GetReadableCell(CapeHaloKey + f, CapeSheet + "_halo", f, false, GroundRow);
        }

        /// <summary>Etincelle de depart et d'arrivee, couchee dans le sens du dash (null si la planche manque).</summary>
        public static Sprite[] GetSparkFrames(bool halo)
        {
            if (halo)
            {
                if (_sparkHaloFrames == null || _sparkHaloFrames[0] == null)
                    _sparkHaloFrames = BatDashSpriteService.SliceRow("FX/Powers/dash_neon_etincelle_halo", SparkFrames, 0, 1);
                return _sparkHaloFrames;
            }
            if (_sparkFrames == null || _sparkFrames[0] == null)
                _sparkFrames = BatDashSpriteService.SliceRow("FX/Powers/dash_neon_etincelle", SparkFrames, 0, 1);
            return _sparkFrames;
        }

        /// <summary>Battement d'une mini chauve-souris neon (null si la planche manque).</summary>
        public static Sprite[] GetMiniBatFrames()
        {
            if (_miniFrames == null || _miniFrames[0] == null)
                _miniFrames = BatDashSpriteService.SliceRow("FX/Powers/dash_neon_mini", BatDashSpriteService.MiniFlapFrames, 0, 1);
            return _miniFrames;
        }
    }
}
