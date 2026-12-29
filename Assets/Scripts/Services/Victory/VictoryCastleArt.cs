using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Images Blender du chateau du couronnement (sources : tools/decor_v2/chateau_couronnement et chateau_faille).
    /// Le chateau sort de terre vitres eteintes, puis le calque _lumiere les allume.
    /// Si un PNG manque, Available est faux et la scene garde l'ancien dessin.
    /// </summary>
    internal static class VictoryCastleArt
    {
        private const string Folder = "World/V2/";
        private const int RiseSteps = 60;
        private const float FissureFootPx = 30f; // ligne du sol dans l'image de la faille

        private static readonly Sprite[] Rise = new Sprite[RiseSteps];
        private static Sprite _lights;
        private static Sprite _fissure;

        internal static bool Available =>
            Tex("chateau_couronnement") != null && Tex("chateau_couronnement_lumiere") != null && Tex("chateau_faille") != null;

        /// <summary>Haut du chateau deja sorti de terre (0 a 1), pied toujours au ras du sol.</summary>
        internal static Sprite GetRise(float progress01)
        {
            int step = Mathf.Clamp(Mathf.CeilToInt(progress01 * RiseSteps), 1, RiseSteps);
            if (Rise[step - 1] != null) return Rise[step - 1];
            Texture2D tex = Tex("chateau_couronnement");
            int visible = Mathf.Max(8, Mathf.RoundToInt(tex.height * step / (float)RiseSteps));
            return Rise[step - 1] = Cut(tex, visible, EnvArtV2.FootPx);
        }

        /// <summary>Fenetres, vitraux et porte allumes, a poser sur le chateau entier.</summary>
        internal static Sprite GetLights()
        {
            if (_lights == null) _lights = Cut(Tex("chateau_couronnement_lumiere"), 0, EnvArtV2.FootPx);
            return _lights;
        }

        /// <summary>Sol eventre au pied du chateau : cache la coupe pendant qu'il monte.</summary>
        internal static Sprite GetFissure()
        {
            if (_fissure == null) _fissure = Cut(Tex("chateau_faille"), 0, FissureFootPx);
            return _fissure;
        }

        private static Texture2D Tex(string file) => PixelArtCache.LoadArtTex(Folder + file);

        /// <summary>Garde les "visible" lignes du haut (0 = tout), pivot a footPx du bas de la decoupe.</summary>
        private static Sprite Cut(Texture2D tex, int visible, float footPx)
        {
            int h = visible > 0 ? visible : tex.height;
            return Sprite.Create(tex, new Rect(0, tex.height - h, tex.width, h), new Vector2(0.5f, footPx / h), EnvArtV2.Ppu, 0, SpriteMeshType.FullRect);
        }
    }
}
