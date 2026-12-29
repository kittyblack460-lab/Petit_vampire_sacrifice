using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Battement des coeurs dans les yeux des etudiantes charmees. Leurs images portent les coeurs au repos ;
    /// ici, la meme image avec les gros coeurs, gardee en memoire. Le reflet du premier coeur, d'une couleur unique, donne sa place.
    /// Planche coeurs_yeux.png (tools/persos_v2/commun_filles/coeurs.py) : une ligne par dessin, dans l'ordre de Look.
    /// </summary>
    internal static class CharmHeartEyes
    {
        internal enum Look { V2, Current, Enhanced, Charming, Original, OriginalSide } // 1 a 3 : CharacterDesignArt.Mode

        internal static readonly Color32 Glint = new Color32(255, 255, 254, 255);

        private const string SheetPath = "Characters/V2/coeurs_yeux";
        private const int CellW = 40, CellH = 20;
        private const int GlintX = 10, GlintY = 6; // place du reflet dans une case, depuis le haut a gauche
        private const float Period = 0.95f;

        private static readonly Dictionary<Sprite, Sprite> Cache = new Dictionary<Sprite, Sprite>();
        private static Color32[] _hearts;
        private static int _sheetHeight;
        private static bool _loaded;

        /// <summary>Boum-boum, puis une pause.</summary>
        internal static bool IsBeat(float time)
        {
            float t = Mathf.Repeat(time, Period);
            return t < 0.14f || (t >= 0.27f && t < 0.45f);
        }

        internal static Sprite GetBeat(Sprite rest, Look look, bool left)
        {
            if (rest == null) return null;
            if (Cache.TryGetValue(rest, out Sprite cached) && cached != null) return cached;
            return Cache[rest] = Draw(rest, (int)look, left);
        }

        private static Sprite Draw(Sprite rest, int row, bool left)
        {
            if (!_loaded)
            {
                _loaded = true;
                Texture2D sheet = PixelArtCache.LoadArtTex(SheetPath);
                if (sheet != null && sheet.isReadable && sheet.width == CellW)
                {
                    _hearts = sheet.GetPixels32();
                    _sheetHeight = sheet.height;
                }
                else Debug.LogError("[CharmHeartEyes] Planche introuvable ou illisible : " + SheetPath);
            }
            Texture2D src = rest.texture;
            if (_hearts == null || src == null || !src.isReadable) return rest;

            int w = src.width, h = src.height;
            Color32[] px = src.GetPixels32();
            if (!FindGlint(px, w, h, left, out int gx, out int gy)) return rest; // vue de dos : pas d'yeux

            for (int y = 0; y < CellH; y++)
            {
                int ty = gy + GlintY - y;
                int line = (_sheetHeight - 1 - row * CellH - y) * CellW;
                if (ty < 0 || ty >= h || line < 0) continue;
                for (int x = 0; x < CellW; x++)
                {
                    Color32 c = _hearts[line + x];
                    int tx = left ? gx + GlintX - x : gx - GlintX + x;
                    if (c.a > 0 && tx >= 0 && tx < w) px[ty * w + tx] = c;
                }
            }
            Texture2D tex = PixelDraw.CreateBlank(w, h, FilterMode.Point);
            tex.SetPixels32(px);
            return PixelDraw.ToSprite(tex, rest.pixelsPerUnit, new Vector2(rest.pivot.x / w, rest.pivot.y / h));
        }

        // Pixel de reflet le plus haut, du cote du premier coeur (a droite si l'image est retournee)
        private static bool FindGlint(Color32[] px, int w, int h, bool left, out int gx, out int gy)
        {
            for (gy = h - 1; gy >= 0; gy--)
            {
                for (int i = 0; i < w; i++)
                {
                    gx = left ? w - 1 - i : i;
                    Color32 c = px[gy * w + gx];
                    if (c.r == Glint.r && c.g == Glint.g && c.b == Glint.b && c.a == 255) return true;
                }
            }
            gx = 0;
            return false;
        }
    }
}
