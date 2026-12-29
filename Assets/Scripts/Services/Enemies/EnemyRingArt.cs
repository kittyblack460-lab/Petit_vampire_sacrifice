using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Cercle au sol des ennemis : un trait fin, sans remplissage. Meme diametre que l'ancien disque (46 pixels sur 48).
    /// Le trait est blanc pour prendre la teinte du moment ; le lisere sombre, a l'interieur, le detache du sol.
    /// </summary>
    internal static class EnemyRingArt
    {
        private const int Size = 192;
        private const float Ppu = 96f;              // 2 unites, comme l'ancien anneau
        private const float OuterRadius = 91f;      // 46 / 48 de la largeur, moins le lissage du bord
        private static readonly Color Edge = new Color(0.04f, 0f, 0.02f, 0.80f);
        private static readonly Color Rest = new Color(0.78f, 0.07f, 0.14f, 0.92f);
        private static readonly Color Lit = new Color(1f, 0.16f, 0.22f, 1f);
        private static readonly Color Peak = new Color(1f, 0.34f, 0.30f, 1f);
        private static Sprite _thin;
        private static Sprite _thick;

        internal static Sprite Get(bool boss)
        {
            if (boss) return _thick != null ? _thick : (_thick = Build(7f));
            return _thin != null ? _thin : (_thin = Build(5f));
        }

        /// <summary>level : 0 = au repos, 1 = le coup part.</summary>
        internal static Color Tint(float level)
        {
            return level < 0.8f ? Color.Lerp(Rest, Lit, level / 0.8f) : Color.Lerp(Lit, Peak, (level - 0.8f) / 0.2f);
        }

        private static Sprite Build(float line)
        {
            Texture2D tex = new Texture2D(Size, Size, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp };
            Color[] px = new Color[Size * Size];
            float edge = line * 1.1f;
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float dx = x + 0.5f - Size * 0.5f, dy = y + 0.5f - Size * 0.5f;
                    float depth = OuterRadius - Mathf.Sqrt(dx * dx + dy * dy); // 0 au bord exterieur, positif vers le centre
                    float red = Mathf.Clamp01(depth + 0.5f) * Mathf.Clamp01(line - depth + 0.5f);
                    float dark = Edge.a * Mathf.Clamp01(depth - line + 0.5f) * Mathf.Clamp01((line + edge - depth) / edge);
                    float a = Mathf.Max(red, dark);
                    // Hors du trait : couleur du trait, sinon le lissage ferait un bord noir
                    Color c = depth < line ? Color.white : Color.Lerp(Edge, Color.white, red);
                    px[y * Size + x] = new Color(c.r, c.g, c.b, a);
                }
            tex.SetPixels(px);
            tex.Apply(true);
            return PixelDraw.ToSprite(tex, Ppu, new Vector2(0.5f, 0.5f));
        }
    }
}
