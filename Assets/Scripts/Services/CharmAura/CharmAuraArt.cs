using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Images de l'Aura de Charme rendues dans Blender (Resources/GothicArt/FX/Powers/aura_*.png, 37,5 px par unite).
    /// Sources : Builds/sprites/pouvoirs/aura. Ronces et roses y sont codees : rouge = numero de ton x 8 (CharmAuraPalette),
    /// le jeu y met les couleurs du palier.
    /// </summary>
    internal static class CharmAuraArt
    {
        internal const byte Empty = 255;

        // Bande de ronces : 4 richesses cote a cote, 16 eclairages l'un sous l'autre
        internal const int StripLength = 128;
        internal const int StripHeight = 48;
        internal const int StripTiers = 4;
        internal const int StripLights = 16;

        internal const int RoseCell = 36;
        internal const int RoseFrames = 7;   // 0 bouton, 5 fleur ouverte, 6 eclat

        private static byte[] _strips;
        private static byte[] _roses;

        /// <summary>Tons ranges de haut en bas, comme dans l'image. Null si le fichier manque.</summary>
        internal static byte[] Strips
        {
            get { return _strips ?? (_strips = LoadTones("FX/Powers/aura_ronces", StripLength * StripTiers, StripHeight * StripLights)); }
        }

        internal static byte[] Roses
        {
            get { return _roses ?? (_roses = LoadTones("FX/Powers/aura_roses", RoseCell * RoseFrames, RoseCell * 2)); }
        }

        private static byte[] LoadTones(string path, int w, int h)
        {
            Texture2D tex = PixelArtCache.LoadArtTex(path);
            if (tex == null || tex.width != w || tex.height != h || !tex.isReadable)
            {
                Debug.LogError("[CharmAura] Image absente ou illisible : " + path);
                byte[] none = new byte[w * h];
                for (int i = 0; i < none.Length; i++) none[i] = Empty;
                return none;
            }
            Color32[] px = tex.GetPixels32();
            byte[] tones = new byte[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Color32 c = px[(h - 1 - y) * w + x];
                    tones[y * w + x] = c.a < 128 ? Empty : (byte)Mathf.Min(CharmAuraPalette.Count - 1, (c.r + 4) / 8);
                }
            }
            return tones;
        }
    }
}
