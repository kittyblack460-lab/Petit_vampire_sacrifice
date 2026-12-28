using System;
using UnityEngine;
using static CrimsonCampus.PainterMath;

namespace CrimsonCampus
{
    /// <summary>Transforme un personnage deja agrandi en dessin sur papier. 0 = aucun papier, 1 a 7 = styles.</summary>
    internal static class PaperPainter
    {
        internal const int StyleCount = 8;
        private const int Pencil = 1, Watercolor = 2, Ballpoint = 3, Charcoal = 4, Parchment = 5, CutOut = 6, NoSheet = 7;

        private static readonly Color32 Cream = new Color32(243, 233, 211, 255);
        private static readonly Color32 White = new Color32(250, 247, 240, 255);
        private static readonly Color32 Old = new Color32(219, 188, 134, 255);
        private static readonly Color32 Burnt = new Color32(84, 44, 22, 255);
        private static readonly Color32 PenBlue = new Color32(34, 52, 150, 255);
        private static readonly Color32 PenRed = new Color32(214, 30, 54, 255);
        private static readonly Color32 Coal = new Color32(30, 27, 32, 255);
        private static readonly Color32 Sepia = new Color32(70, 38, 24, 255);
        private static readonly Color32 Shade = new Color32(18, 8, 26, 255);

        /// <param name="px">Un pixel du design d'origine, dans l'image agrandie.</param>
        internal static Color32[] Draw(Color32[] a, int W, int H, int style, float px)
        {
            float u = px / 3f; // les hachures gardent la meme taille sur tous les personnages
            Color32[] hi = new Color32[a.Length];
            bool[] body = new bool[a.Length];
            float wobble = (style == CutOut ? 0f : (style == Watercolor ? 2.4f : 1.7f)) * u;
            for (int y = 0; y < H; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    int sx = Clamp((int)Math.Round(x + (Smooth(x / (11f * u), y / (11f * u), 3) - 0.5f) * 2f * wobble), 0, W - 1);
                    int sy = Clamp((int)Math.Round(y + (Smooth(x / (11f * u), y / (11f * u), 57) - 0.5f) * 2f * wobble), 0, H - 1);
                    Color32 c = a[sy * W + sx];
                    hi[y * W + x] = c;
                    body[y * W + x] = c.a >= BodyAlpha;
                }
            }

            float[] d = SoftDistance(body, W, H, Math.Max(1, (int)(px * 0.8f)), out int[] _);
            float margin = style == Watercolor ? 3.0f : (style == CutOut ? 1.1f : (style == Ballpoint ? 2.8f : 2.3f));
            Color32[] o = new Color32[a.Length];
            for (int y = 0; y < H; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    float gx = x / u, gy = y / u;
                    float grain = (Hash(x, y, 11) - 0.5f) * 0.05f + (Smooth(gx / 5f, gy / 5f, 23) - 0.5f) * 0.07f;
                    Color32 sheet = Sheet(style, gx, gy, grain);
                    if (body[i])
                    {
                        o[i] = style == Watercolor ? Wash(hi[i], sheet, gx, gy, -d[i] / px)
                            : (style == CutOut ? Cut(hi, i, x, y, W, H, px, grain) : Stroke(style, hi[i], sheet, gx, gy, grain));
                        continue;
                    }
                    if (hi[i].a > 40 && Lum(hi[i]) < 0.15f) // ombre au sol hachuree
                        o[i] = new Color32(Shade.r, Shade.g, Shade.b, (byte)(((int)(gx + gy) % 5 + 5) % 5 < 2 ? 150 : 60));
                    if (style == NoSheet) { if (o[i].a == 0) o[i] = new Color32(Shade.r, Shade.g, Shade.b, 0); continue; }

                    float torn = style == Parchment ? (Smooth(gx / 4f, gy / 4f, 31) - 0.5f) * 1.6f : (style == Watercolor ? (Smooth(gx / 6f, gy / 6f, 31) - 0.5f) * 1.2f : 0f);
                    float dist = Math.Max(0f, d[i]) / px + torn;
                    // Petite ombre portee : la feuille parait posee sur le decor
                    int shift = Math.Max(1, (int)(0.7f * px));
                    int j = Clamp(y + shift, 0, H - 1) * W + Clamp(x - shift, 0, W - 1);
                    o[i] = Over(o[i], Shade, 0.5f * Clamp01((margin + 0.7f - Math.Max(0f, d[j]) / px) / 1.2f));
                    Color32 rim = sheet;
                    float toEdge = margin - dist;
                    if (style == Parchment) rim = Mix(Burnt, sheet, Clamp01(toEdge / 1.5f));
                    else if (toEdge < 0.35f) rim = Scale(sheet, 0.80f);
                    o[i] = Over(o[i], rim, toEdge * px + 0.5f);
                }
            }
            return o;
        }

        private static Color32 Sheet(int style, float x, float y, float grain)
        {
            switch (style)
            {
                case Ballpoint: // feuille de cahier a lignes
                    float line = y - (float)Math.Floor(y / 13f) * 13f;
                    return Scale(line < 1.3f ? new Color32(150, 186, 226, 255) : White, 1f + grain * 0.4f);
                case Watercolor: return Scale(White, 1f + grain * 1.3f);
                case Charcoal: return Scale(new Color32(232, 228, 220, 255), 1f + grain * 1.6f);
                case Parchment:
                    float stain = Smooth(x / 17f, y / 17f, 71);
                    return Scale(Mix(Old, new Color32(176, 134, 82, 255), stain * 0.55f), 1f + grain * 1.6f);
                default: return Scale(Cream, 1f + grain);
            }
        }

        private static bool Hatch(float x, float y, float slope, float every, float width, int seed)
        {
            float v = x + y * slope + Smooth(x / 9f, y / 9f, seed) * 2.2f;
            v -= (float)Math.Floor(v / every) * every;
            return v < width;
        }

        private static bool IsRed(Color32 c) => c.r > 48 && c.r > c.g * 2 && c.r > c.b * 1.45f;

        private static Color32 Stroke(int style, Color32 c, Color32 sheet, float x, float y, float grain)
        {
            float lum = Lum(c);
            switch (style)
            {
                case Ballpoint: // stylo bleu, et rouge pour tout ce qui est rouge
                {
                    Color32 pen = IsRed(c) ? PenRed : PenBlue;
                    float ink = 0.05f;
                    if (lum < DarkLum) ink = Hatch(x, y, 1f, 4.5f, 1.2f, 5) ? 0.55f : 0.93f;
                    else
                    {
                        if (lum < 0.80f && Hatch(x, y, 1f, 4.5f, 1.5f, 5)) ink = 0.72f;
                        if (lum < 0.50f && Hatch(x, y, -1f, 4.5f, 1.5f, 9)) ink = 0.80f;
                        if (lum < 0.30f) ink = Math.Max(ink, 0.45f);
                        if (IsRed(c)) ink = Math.Max(ink, 0.40f);
                    }
                    return Mix(sheet, pen, ink);
                }
                case Charcoal: // noir et blanc, seul le rouge reste en couleur
                {
                    float rough = Smooth(x / 1.6f, y / 1.6f, 41);
                    if (IsRed(c)) return Mix(sheet, Mix(c, PenRed, 0.45f), 0.80f + 0.20f * rough);
                    float ink = Clamp01(1.12f - lum * 1.22f);
                    if (lum >= DarkLum) ink *= Hatch(x, y, 0.7f, 5f, 2.2f, 5) ? 0.95f : 0.62f;
                    ink *= 0.80f + 0.28f * rough;
                    return Mix(sheet, Coal, Clamp01(ink));
                }
                case Parchment: // encre sepia et couleurs passees
                {
                    if (lum < DarkLum) return Mix(sheet, Mix(Scale(c, 1.25f), Sepia, 0.42f), Hatch(x, y, 0.6f, 6f, 0.9f, 5) ? 0.70f : 0.90f);
                    float g = lum * 255f;
                    Color32 faded = Mix(c, new Color32(ToByte(g * 1.05f), ToByte(g * 0.86f), ToByte(g * 0.60f), 255), 0.35f);
                    Color32 r = Mix(sheet, faded, lum > 0.75f ? 0.45f : 0.74f);
                    return lum < 0.45f && Hatch(x, y, 1f, 5f, 1.1f, 9) ? Mix(r, Sepia, 0.45f) : r;
                }
                default: // crayon de couleur, avec ou sans feuille
                {
                    float press = 0.80f + 0.20f * Smooth(x / 3f, y / 3f, 41);
                    if (lum < DarkLum) return Mix(sheet, Mix(c, new Color32(40, 28, 52, 255), 0.5f), Hatch(x, y, 0.5f, 6.5f, 1f, 5) ? 0.80f : 0.96f);
                    float cover = Hatch(x, y, 1f, 5f, 1.2f, 9) ? 0.62f : 0.92f;
                    Color32 vivid = Scale(c, 1.06f);
                    return Scale(Mix(sheet, vivid, cover * press), 1f + grain * 0.5f);
                }
            }
        }

        // Aquarelle : lavis irregulier, pigment plus dense pres des bords
        private static Color32 Wash(Color32 c, Color32 sheet, float x, float y, float depth)
        {
            float lum = Lum(c);
            float pool = Smooth(x / 8f, y / 8f, 61) * 0.65f + Smooth(x / 3f, y / 3f, 67) * 0.35f;
            float density = lum < DarkLum ? 0.74f + 0.24f * pool : 0.50f + 0.45f * pool;
            if (depth < 0.5f) density += 0.16f;
            Color32 pigment = lum < DarkLum ? Mix(c, new Color32(52, 34, 92, 255), 0.55f) : Scale(c, 1.08f);
            return Mix(sheet, pigment, Clamp01(density));
        }

        // Papiers decoupes : aplats de couleur, avec une petite ombre sous chaque morceau
        private static Color32 Cut(Color32[] hi, int i, int x, int y, int W, int H, float px, float grain)
        {
            Color32 c = hi[i];
            Color32 flat = Flat(c);
            int shift = Math.Max(1, (int)(0.6f * px));
            Color32 up = hi[Clamp(y + shift, 0, H - 1) * W + Clamp(x - shift, 0, W - 1)];
            float k = 1f + grain * 1.8f;
            if (up.a >= BodyAlpha)
            {
                float diff = Lum(up) - Lum(c);
                if (diff > 0.14f) k *= 0.72f;       // sous un papier plus clair : ombre
                else if (diff < -0.14f) k *= 1.12f; // bord qui prend la lumiere
            }
            return Scale(flat, k);
        }

        private static Color32 Flat(Color32 c)
        {
            const float step = 34f;
            float lum = Lum(c) * 255f;
            Color32 q = Scale(c, (float)Math.Round(lum / step) * step / Math.Max(1f, lum)); // peu de tons, teinte intacte
            return Lum(q) < 0.10f && !IsRed(c) ? new Color32(44, 30, 62, 255) : Mix(q, Cream, 0.08f);
        }
    }
}
