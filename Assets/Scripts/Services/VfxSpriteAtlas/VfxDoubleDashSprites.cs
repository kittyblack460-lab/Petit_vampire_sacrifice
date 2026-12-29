using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Images du second Dash (amethyste) : petites chauves-souris dessinees au pixel, et versions violettes
    /// calculees a partir de n'importe quelle image de chauve-souris (aucune taille supposee). Le style neon a sa propre palette.
    /// </summary>
    internal static class VfxDoubleDashSprites
    {
        internal const float Ppu = 37.5f;
        internal const int BatFrames = 4;

        private static readonly Dictionary<Sprite, Sprite> Recolored = new Dictionary<Sprite, Sprite>();
        private static readonly Dictionary<Sprite, Sprite> Ghosts = new Dictionary<Sprite, Sprite>();
        private static readonly Sprite[] MiniBats = new Sprite[BatFrames];
        private static readonly Sprite[] NeonMiniBats = new Sprite[BatFrames];

        // Demi-dessins : colonne 0 = axe du corps, le reste est mis en miroir (23 x 14 px).
        // o contour, b corps, c ventre, m membrane, d membrane sombre, l lisere de lune, w oeil
        private static readonly string[][] BatArt =
        {
            new[] { "..........o.", ".........olo", "........oldo", ".......olmdo", "..o...olmmdo", ".obo.olmdmdo", "obbbolmmdmo.",
                    "bwbbbmmdmdo.", "bbbbbmdmdo..", "cbbbbododo..", "cbbbo.o.o...", "bbbo........", "obo.........", ".o.........." },
            new[] { "............", "............", "..o.........", ".obo........", ".bbo..oooo..", "obbbooolllo.", "bwbbbllmmmlo",
                    "bbbbbmmdmmdo", "cbbbbmmdmdo.", "cbbbodmdodo.", "bbbo.odo.o..", "bbo...o.....", "obo.........", "............" },
            new[] { "............", "............", "..o.........", ".obo........", ".bbo........", "obbbooo.....", "bwbbbllooo..",
                    "bbbbbmmlllo.", "cbbbbmdmmmlo", "cbbbomddmmdo", "bbbo.omddmdo", "bbo...omoddo", "obo....o.odo", "..........o." },
            new[] { "............", "..o.........", ".obo........", ".bbo..oo....", "obbbooolo...", "bwbbblllmo..", "bbbbbmmmmo..",
                    "cbbbbmdmmdo.", "cbbbomddmdo.", "bbbo.oddodo.", "bbo...oo.o..", "obo.........", "............", "............" }
        };

        // Rampe amethyste, du plus sombre au plus clair
        private static readonly Color32[] Ramp =
        {
            new Color32(27, 10, 53, 255), new Color32(67, 28, 138, 255), new Color32(112, 56, 214, 255),
            new Color32(158, 104, 246, 255), new Color32(201, 167, 255, 255), new Color32(243, 234, 255, 255)
        };
        private static readonly Color32[] NeonRamp =
        {
            new Color32(18, 9, 38, 255), new Color32(48, 22, 104, 255), new Color32(92, 40, 200, 255),
            new Color32(139, 74, 255, 255), new Color32(186, 140, 255, 255), new Color32(238, 228, 255, 255)
        };

        internal static Sprite GetMiniBat(int frame, bool neon)
        {
            int f = ((frame % BatFrames) + BatFrames) % BatFrames;
            Sprite[] cache = neon ? NeonMiniBats : MiniBats;
            if (cache[f] != null) return cache[f];

            // Gothique : le modele du Dash en amethyste. Neon (ou planche absente) : le dessin au pixel ci-dessous
            Sprite[] mini = neon ? null : BatDashSpriteService.GetMiniBatFrames();
            if (mini != null && mini.Length == BatFrames)
            {
                cache[f] = GetAmethyst(mini[f], false);
                return cache[f];
            }

            string[] art = BatArt[f];
            const int mid = 11;
            Texture2D tex = PixelDraw.CreateBlank(mid * 2 + 1, art.Length);
            for (int row = 0; row < art.Length; row++)
            {
                for (int x = 0; x <= mid; x++)
                {
                    char ch = art[row][x];
                    if (ch == '.') continue;
                    Color c = neon ? NeonBatColor(ch) : BatColor(ch);
                    PixelDraw.SetPx(tex, mid + x, art.Length - 1 - row, c);
                    PixelDraw.SetPx(tex, mid - x, art.Length - 1 - row, c);
                }
            }
            cache[f] = PixelDraw.ToSprite(tex, Ppu, new Vector2(0.5f, 0.5f));
            return cache[f];
        }

        private static Color BatColor(char ch)
        {
            switch (ch)
            {
                case 'o': return new Color32(27, 10, 53, 255);
                case 'b': return new Color32(52, 21, 95, 255);
                case 'c': return new Color32(91, 42, 155, 255);
                case 'm': return new Color32(139, 79, 240, 255);
                case 'd': return new Color32(90, 38, 184, 255);
                case 'l': return new Color32(217, 196, 255, 255);
                default: return new Color32(255, 246, 216, 255);
            }
        }

        private static Color NeonBatColor(char ch)
        {
            switch (ch)
            {
                case 'o': return new Color32(12, 7, 22, 255);
                case 'b': return new Color32(29, 16, 51, 255);
                case 'c': return new Color32(45, 23, 72, 255);
                case 'm': return new Color32(58, 28, 122, 255);
                case 'd': return new Color32(34, 17, 74, 255);
                case 'l': return new Color32(160, 100, 255, 255);
                default: return new Color32(170, 244, 255, 255);
            }
        }

        /// <summary>Meme dessin, ou les rouges et roses deviennent amethyste. Les autres couleurs ne bougent pas.</summary>
        internal static Sprite GetAmethyst(Sprite src, bool neon)
        {
            if (src == null) return null;
            if (Recolored.TryGetValue(src, out Sprite done) && done != null) return done;
            Color32[] px = ReadPixels(src, out int w, out int h);
            for (int i = 0; i < px.Length; i++)
            {
                Color32 c = px[i];
                if (c.a == 0) continue;
                Color.RGBToHSV(c, out float hue, out float sat, out float val);
                if (sat < 0.28f || (hue > (neon ? 0.12f : 0.07f) && hue < 0.82f)) continue;
                float tone = val * val * 0.62f + val * 0.20f + (1f - sat) * 0.18f;
                // Neon : les surfaces sombres restent presque noires, seuls les tubes deviennent vifs
                if (neon) tone = val < 0.45f ? val * 0.55f : val * 0.86f + (1f - sat) * 0.25f;
                Color32 v = SampleRamp(neon ? NeonRamp : Ramp, Mathf.Clamp01(tone));
                v.a = c.a;
                px[i] = v;
            }
            Sprite sp = Build(src, px, w, h);
            Recolored[src] = sp;
            return sp;
        }

        /// <summary>
        /// Image fantome, sans l'ombre au sol. Gothique : bord clair net, interieur translucide en deux tons.
        /// Neon : seuls les tubes restent allumes, le corps n'est plus qu'une ombre violette.
        /// </summary>
        internal static Sprite GetGhost(Sprite src, bool neon)
        {
            if (src == null) return null;
            if (Ghosts.TryGetValue(src, out Sprite done) && done != null) return done;
            Color32[] px = ReadPixels(src, out int w, out int h);
            Color32[] o = new Color32[px.Length];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    if (px[i].a < 140) continue;
                    if (neon)
                    {
                        int top = Mathf.Max(px[i].r, Mathf.Max(px[i].g, px[i].b));
                        bool cyan = top > 100 && px[i].g > px[i].r;
                        o[i] = top <= 100 ? new Color32(46, 22, 104, 96)
                            : cyan ? new Color32(54, 211, 240, 255)
                            : top > 200 ? new Color32(160, 100, 255, 255) : new Color32(92, 40, 200, 255);
                        continue;
                    }
                    bool edge = x == 0 || y == 0 || x == w - 1 || y == h - 1
                        || px[i - 1].a < 140 || px[i + 1].a < 140 || px[i - w].a < 140 || px[i + w].a < 140;
                    if (edge) { o[i] = new Color32(201, 167, 255, 255); continue; }
                    int lum = (px[i].r * 3 + px[i].g * 6 + px[i].b) / 10;
                    o[i] = lum > 52 ? new Color32(139, 79, 240, 205) : new Color32(74, 32, 150, 205);
                }
            }
            Sprite sp = Build(src, o, w, h);
            Ghosts[src] = sp;
            return sp;
        }

        private static Color32 SampleRamp(Color32[] ramp, float t)
        {
            float f = t * (ramp.Length - 1);
            int i = Mathf.Min(ramp.Length - 2, (int)f);
            return Color32.Lerp(ramp[i], ramp[i + 1], f - i);
        }

        private static Sprite Build(Sprite src, Color32[] px, int w, int h)
        {
            Texture2D tex = PixelDraw.CreateBlank(w, h);
            tex.SetPixels32(px);
            return PixelDraw.ToSprite(tex, src.pixelsPerUnit, new Vector2(src.pivot.x / w, src.pivot.y / h));
        }

        private static Color32[] ReadPixels(Sprite src, out int w, out int h)
        {
            Rect r = src.rect;
            int x0 = (int)r.x, y0 = (int)r.y;
            w = (int)r.width;
            h = (int)r.height;
            Texture2D tex = src.texture;
            Color32[] px = new Color32[w * h];
            Texture2D copy = null;
            if (!tex.isReadable)
            {
                // Image importee non lisible : copie par la carte graphique
                RenderTexture rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32);
                RenderTexture prev = RenderTexture.active;
                Graphics.Blit(tex, rt);
                RenderTexture.active = rt;
                copy = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, false);
                copy.ReadPixels(new Rect(0, 0, tex.width, tex.height), 0, 0);
                copy.Apply();
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
                tex = copy;
            }
            Color32[] all = tex.GetPixels32();
            for (int y = 0; y < h; y++)
                System.Array.Copy(all, (y0 + y) * tex.width + x0, px, y * w, w);
            if (copy != null) Object.Destroy(copy);
            return px;
        }
    }
}
