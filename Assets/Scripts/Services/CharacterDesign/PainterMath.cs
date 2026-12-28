using System;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Outils communs aux contours et aux papiers. Aucun appel au moteur : utilisable hors du fil principal.</summary>
    internal static class PainterMath
    {
        internal const int BodyAlpha = 200;
        internal const float DarkLum = 0.17f;

        internal static float Lum(Color32 c) => c.a < 8 ? 0f : (0.30f * c.r + 0.59f * c.g + 0.11f * c.b) / 255f;
        internal static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
        internal static int Clamp(int v, int lo, int hi) => v < lo ? lo : (v > hi ? hi : v);
        internal static byte ToByte(float v) => (byte)(v < 0f ? 0f : (v > 255f ? 255f : v));
        internal static Color32 Scale(Color32 c, float f) => new Color32(ToByte(c.r * f), ToByte(c.g * f), ToByte(c.b * f), 255);

        internal static Color32 Mix(Color32 a, Color32 b, float t)
        {
            return new Color32(ToByte(a.r + (b.r - a.r) * t), ToByte(a.g + (b.g - a.g) * t), ToByte(a.b + (b.b - a.b) * t), 255);
        }

        /// <summary>Pose une couleur transparente par-dessus une autre.</summary>
        internal static Color32 Over(Color32 below, Color32 above, float alpha)
        {
            alpha = Clamp01(alpha);
            if (alpha <= 0f && below.a > 0) return below;
            float ba = below.a / 255f;
            float oa = alpha + ba * (1f - alpha);
            if (oa <= 0.001f) return new Color32(above.r, above.g, above.b, 0);
            float k = alpha / oa;
            Color32 m = Mix(below, above, k);
            m.a = ToByte(oa * 255f);
            return m;
        }

        internal static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint n = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
                n = (n ^ (n >> 13)) * 1274126177u;
                return ((n ^ (n >> 16)) & 0xffff) / 65535f;
            }
        }

        internal static float Smooth(float x, float y, int seed)
        {
            int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            float bas = Hash(ix, iy, seed) + (Hash(ix + 1, iy, seed) - Hash(ix, iy, seed)) * fx;
            float haut = Hash(ix, iy + 1, seed) + (Hash(ix + 1, iy + 1, seed) - Hash(ix, iy + 1, seed)) * fx;
            return bas + (haut - bas) * fy;
        }

        /// <summary>Distance arrondie jusqu'au pixel "plein" le plus proche, et l'indice de ce pixel.</summary>
        internal static float[] Distance(bool[] solid, int w, int h, out int[] nearest)
        {
            float[] d = new float[solid.Length];
            int[] n = new int[solid.Length];
            for (int i = 0; i < d.Length; i++) { d[i] = solid[i] ? 0f : 9999f; n[i] = solid[i] ? i : -1; }
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (x > 0) Relax(d, n, x, y, w, -1, 0);
                    if (y > 0) Relax(d, n, x, y, w, 0, -1);
                    if (x > 0 && y > 0) Relax(d, n, x, y, w, -1, -1);
                    if (x < w - 1 && y > 0) Relax(d, n, x, y, w, 1, -1);
                }
                for (int x = w - 2; x >= 0; x--) Relax(d, n, x, y, w, 1, 0);
            }
            for (int y = h - 1; y >= 0; y--)
            {
                for (int x = w - 1; x >= 0; x--)
                {
                    if (x < w - 1) Relax(d, n, x, y, w, 1, 0);
                    if (y < h - 1) Relax(d, n, x, y, w, 0, 1);
                    if (x < w - 1 && y < h - 1) Relax(d, n, x, y, w, 1, 1);
                    if (x > 0 && y < h - 1) Relax(d, n, x, y, w, -1, 1);
                }
                for (int x = 1; x < w; x++) Relax(d, n, x, y, w, -1, 0);
            }
            nearest = n;
            return d;
        }

        private static void Relax(float[] d, int[] n, int x, int y, int w, int dx, int dy)
        {
            int src = n[(y + dy) * w + x + dx];
            if (src < 0) return;
            float ex = x - src % w, ey = y - src / w;
            float dist = (float)Math.Sqrt(ex * ex + ey * ey);
            int i = y * w + x;
            if (dist < d[i]) { d[i] = dist; n[i] = src; }
        }

        /// <summary>Flou carre applique deux fois : arrondit les escaliers des bords.</summary>
        internal static float[] Blur(float[] v, int w, int h, int r)
        {
            float[] a = v;
            for (int pass = 0; pass < 4; pass++)
            {
                bool horizontal = pass % 2 == 0;
                float[] b = new float[a.Length];
                int lines = horizontal ? h : w, len = horizontal ? w : h;
                int step = horizontal ? 1 : w, jump = horizontal ? w : 1;
                for (int l = 0; l < lines; l++)
                {
                    float sum = 0f;
                    for (int k = -r; k <= r; k++) sum += a[l * jump + Clamp(k, 0, len - 1) * step];
                    for (int k = 0; k < len; k++)
                    {
                        b[l * jump + k * step] = sum / (2 * r + 1);
                        sum += a[l * jump + Clamp(k + r + 1, 0, len - 1) * step] - a[l * jump + Clamp(k - r, 0, len - 1) * step];
                    }
                }
                a = b;
            }
            return a;
        }

        /// <summary>Distance au corps depuis l'exterieur, aux bords adoucis.</summary>
        internal static float[] SoftDistance(bool[] body, int w, int h, int soften, out int[] nearest)
        {
            float[] d = Distance(body, w, h, out nearest);
            for (int i = 0; i < d.Length; i++) d[i] = Math.Min(d[i], 200f);
            // Distance a l'interieur en negatif, pour que l'adoucissement ne gonfle pas la silhouette
            bool[] empty = new bool[body.Length];
            for (int i = 0; i < body.Length; i++) empty[i] = !body[i];
            float[] inside = Distance(empty, w, h, out int[] _);
            for (int i = 0; i < d.Length; i++) if (body[i]) d[i] = 1f - Math.Min(inside[i], 200f);
            return Blur(d, w, h, soften);
        }
    }
}
