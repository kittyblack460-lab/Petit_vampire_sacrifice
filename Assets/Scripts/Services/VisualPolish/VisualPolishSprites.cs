using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Sprites proceduraux du jardin gothique : petits decors, brume au sol, halos trames, zone de danger.</summary>
    internal static class VisualPolishSprites
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>(24);

        private static readonly float[] Bayer =
        {
            0f, 8f, 2f, 10f,
            12f, 4f, 14f, 6f,
            3f, 11f, 1f, 9f,
            15f, 7f, 13f, 5f
        };

        // Lignes de haut en bas ; une lettre = une couleur de la palette ci-dessous
        private static readonly Dictionary<string, string[]> Garden = new Dictionary<string, string[]>
        {
            { "tomb", new[] {
                "...kkkkkk...", "..kccccbbk..", ".kcbbbbbaak.", ".kcbbkkbaak.", ".kbbkkkkaak.", ".kbbbkkbaak.", ".kbbbkkbaak.",
                ".kbbbbbbadk.", ".kbbkbbaadk.", ".kbbbkbaadk.", "kkbbbbaaadkk", "kaaaaaadddkG", "gkkkkkkkkkkg", "G.g..G.g..gG" } },
            { "cross", new[] {
                "....kkkk....", "....kcbk....", "....kbak....", ".kkkkbakkkk.", ".kcbbbbaaak.", ".kbaabaaadk.", ".kkkkbakkkk.",
                "....kbak....", "....kbak....", "...kkbakkk..", "..kbbbaaadk.", "g.kkkkkkkkkG", ".G.g..g..G.g" } },
            { "rose_a", new[] { ".kkk..", "kRRrk.", "krRrk.", ".kkgk.", "...g..", ".Gg...", "..gG..", "...g.." } },
            { "rose_b", new[] { ".kkk..", "kRrkg.", "krrk.g", ".kk.Gg", "....g.", ".gG.g.", "...gg." } },
            { "shroom", new[] { "..kkk...", ".kMmmk..", "kMmMmmk.", ".kkwkkkk", "..kwkMmk", "g.kwkwkG" } },
            { "tuft_a", new[] { "..G...G.", "G.G..G..", ".GgG.g.G", ".gGg.gG.", "..ggggg." } },
            { "tuft_b", new[] { ".G..G.", "..G.gG", "G.gGg.", ".gggg." } },
            { "root", new[] { ".....nn........", "..nnnNNnn...nn.", "nnNkkkkNNnnnNkn", "kk......kNNkk..", ".........kk...." } }
        };

        private static Color Ink(char c)
        {
            switch (c)
            {
                case 'k': return new Color32(14, 8, 22, 255);
                case 'a': return new Color32(62, 58, 84, 255);
                case 'b': return new Color32(88, 84, 116, 255);
                case 'c': return new Color32(122, 116, 150, 255);
                case 'd': return new Color32(42, 38, 62, 255);
                case 'r': return new Color32(140, 24, 50, 255);
                case 'R': return new Color32(190, 46, 72, 255);
                case 'g': return new Color32(42, 84, 64, 255);
                case 'G': return new Color32(66, 122, 90, 255);
                case 'w': return new Color32(180, 170, 190, 255);
                case 'n': return new Color32(70, 50, 54, 255);
                case 'N': return new Color32(104, 76, 78, 255);
                case 'm': return new Color32(118, 88, 138, 255);
                case 'M': return new Color32(166, 134, 184, 255);
                default: return Color.clear;
            }
        }

        private static float Threshold(int x, int y)
        {
            return Bayer[(y & 3) * 4 + (x & 3)] / 16f;
        }

        /// <summary>Tous les decors partagent une seule texture : un seul lot de rendu.</summary>
        public static Sprite GetGardenSprite(string kind)
        {
            string key = "garden_" + kind;
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            const int cell = 18;
            Texture2D tex = PixelDraw.CreateBlank(cell * Garden.Count, cell);
            int col = 0;
            foreach (KeyValuePair<string, string[]> entry in Garden)
            {
                string[] rows = entry.Value;
                for (int j = 0; j < rows.Length; j++)
                    for (int i = 0; i < rows[j].Length; i++)
                        if (rows[j][i] != '.')
                            tex.SetPixel(col * cell + 1 + i, rows.Length - j, Ink(rows[j][i]));
                col++;
            }
            tex.Apply(false, false);

            col = 0;
            foreach (KeyValuePair<string, string[]> entry in Garden)
            {
                float w = entry.Value[0].Length + 2;
                float h = entry.Value.Length + 2;
                Cache["garden_" + entry.Key] = Sprite.Create(tex, new Rect(col * cell, 0f, w, h),
                    new Vector2(0.5f, 0.12f), 18f, 0, SpriteMeshType.FullRect);
                col++;
            }
            return Cache.TryGetValue(key, out Sprite made) ? made : null;
        }

        /// <summary>Nappe de brume tramee, raccordable dans les deux axes.</summary>
        public static Sprite GetGroundMistTile()
        {
            const string key = "ground_mist";
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;
            const int w = 256;
            const int h = 128;
            Texture2D tex = PixelDraw.CreateBlank(w, h, FilterMode.Point, TextureWrapMode.Repeat);
            float ux = Mathf.PI * 2f / w;
            float uy = Mathf.PI * 2f / h;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float n = Mathf.Sin(x * ux + 2f * Mathf.Sin(y * uy + 0.7f))
                            + 0.7f * Mathf.Sin(2f * y * uy + 1.4f * Mathf.Sin(x * ux + 2.1f))
                            + 0.45f * Mathf.Sin(3f * x * ux - 2f * y * uy + 0.4f);
                    float v = Mathf.Clamp01((n - 0.15f) / 1.9f);
                    float step = Mathf.Min(4f, Mathf.Floor(v * 4f + Threshold(x, y))) / 4f;
                    if (step > 0f) tex.SetPixel(x, y, new Color(0.42f, 0.45f, 0.60f, step * 0.26f));
                }
            }
            Sprite sp = PixelDraw.ToSprite(tex, 18f, new Vector2(0.5f, 0.5f));
            Cache[key] = sp;
            return sp;
        }

        /// <summary>Halo au sol en paliers trames (rayon 1 unite).</summary>
        public static Sprite GetLightPool(string key, Color color)
        {
            string cacheKey = "pool_" + key;
            if (Cache.TryGetValue(cacheKey, out Sprite cached) && cached != null) return cached;
            const int size = 96;
            Texture2D tex = PixelDraw.CreateBlank(size, size);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - size * 0.5f) / (size * 0.5f);
                    float dy = (y + 0.5f - size * 0.5f) / (size * 0.5f);
                    float v = 1f - Mathf.Sqrt(dx * dx + dy * dy);
                    if (v <= 0f) continue;
                    float step = Mathf.Min(5f, Mathf.Floor(v * 5f + Threshold(x, y))) / 5f;
                    if (step > 0f) tex.SetPixel(x, y, new Color(color.r, color.g, color.b, color.a * step));
                }
            }
            Sprite sp = PixelDraw.ToSprite(tex, size * 0.5f, new Vector2(0.5f, 0.5f));
            Cache[cacheKey] = sp;
            return sp;
        }

        /// <summary>
        /// Anneau ennemi rempli. Le coeur dense (72 % du rayon) correspond a la zone ou le contact blesse vraiment.
        /// </summary>
        public static Sprite GetDangerZone(string key, Color border, float fillAlpha, float thickness)
        {
            string cacheKey = "danger_" + key;
            if (Cache.TryGetValue(cacheKey, out Sprite cached) && cached != null) return cached;
            const int size = 48;
            float r = size * 0.48f;
            Color fill = Color.Lerp(border, new Color(0.84f, 0.10f, 0.08f), 0.65f);
            Texture2D tex = PixelDraw.CreateBlank(size, size);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - size * 0.5f;
                    float dy = y + 0.5f - size * 0.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > r) continue;
                    if (d >= r - thickness)
                    {
                        tex.SetPixel(x, y, border);
                        continue;
                    }
                    float a = d <= r * 0.72f ? fillAlpha : fillAlpha * 0.5f;
                    if (((x + y) & 1) == 0) a *= 1.35f;
                    tex.SetPixel(x, y, new Color(fill.r, fill.g, fill.b, a));
                }
            }
            Sprite sp = PixelDraw.ToSprite(tex, size / 2f, new Vector2(0.5f, 0.5f));
            Cache[cacheKey] = sp;
            return sp;
        }
    }
}
