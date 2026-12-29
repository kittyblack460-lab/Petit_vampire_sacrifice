using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Dessins du Baiser de Charme (empreinte de levres et coeurs), a la finesse du vampire : 37,5 pixels par unite.</summary>
    internal static class CharmKissSprites
    {
        internal const float Ppu = 37.5f;
        private const int LipsCells = 8;   // 5 tailles, puis 3 images d'effacement
        private const int LipsGrow = 5;
        private const int HeartCells = 7;  // petit, moyen, grand, puis 2 images d'effacement du moyen et du grand

        private static Sprite[] _lips;
        private static Sprite[] _hearts;
        private static Sprite _white;

        /// <param name="t">Avancement de 0 a 1 : pousse vite, tient, puis s'efface.</param>
        internal static Sprite GetLips(float t)
        {
            if (_lips == null) _lips = Slice("FX/Powers/baiser_levres", LipsCells);
            int cell = t < 0.32f
                ? Mathf.Min(LipsGrow - 1, Mathf.FloorToInt(t / 0.32f * LipsGrow))
                : (t < 0.78f ? LipsGrow - 1 : LipsGrow + Mathf.Min(2, Mathf.FloorToInt((t - 0.78f) / 0.22f * 3f)));
            return _lips[cell];
        }

        /// <param name="size">0 = petit, 1 = moyen, 2 = grand.</param>
        internal static Sprite GetHeart(int size, float t)
        {
            if (_hearts == null) _hearts = Slice("FX/Powers/baiser_coeurs", HeartCells);
            size = Mathf.Clamp(size, 0, 2);
            if (t < 0.08f) return _hearts[Mathf.Max(0, size - 1)];
            if (t < 0.76f || size == 0) return _hearts[size];
            return _hearts[(size == 1 ? 3 : 5) + (t < 0.88f ? 0 : 1)];
        }

        /// <summary>Carre de 1 unite, support de l'anneau dessine par le shader.</summary>
        internal static Sprite GetUnitQuad()
        {
            if (_white != null) return _white;
            Texture2D tex = PixelDraw.CreateBlank(4, 4, FilterMode.Point);
            PixelDraw.FillRect(tex, 0, 0, 4, 4, Color.white);
            tex.Apply();
            _white = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f, 0, SpriteMeshType.FullRect);
            return _white;
        }

        private static Sprite[] Slice(string path, int cells)
        {
            Sprite[] result = new Sprite[cells];
            Texture2D tex = PixelArtCache.LoadArtTex(path);
            if (tex == null)
            {
                Debug.LogError("[CharmKiss] Planche introuvable : " + path);
                return result;
            }
            int w = tex.width / cells;
            for (int i = 0; i < cells; i++)
                result[i] = Sprite.Create(tex, new Rect(i * w, 0, w, tex.height), new Vector2(0.5f, 0.5f), Ppu, 0, SpriteMeshType.FullRect);
            return result;
        }
    }
}
