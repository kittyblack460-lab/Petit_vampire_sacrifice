using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Volume de verre tire d'une image du vampire, quel que soit son dessin (tenues, poses, chauve-souris) :
    /// normale (rouge, vert), distance au bord (bleu, 1/16 de pixel) et traits du dessin a garder en memoire (alpha).
    /// Une case de la carte = un pixel du dessin d'origine. Calcule une fois par image, puis garde.
    /// </summary>
    internal sealed class InvisGlassMap
    {
        internal const int Pad = 2;
        private const int MaxSourceSize = 200; // comme CharacterContour
        private const int MaxMaps = 160;
        private const float Bevel = 9f;        // epaisseur du bord arrondi, en pixels a 37,5 par unite

        internal Sprite Map;
        internal float Bottom;
        internal float Top;

        private static readonly Dictionary<Sprite, InvisGlassMap> Maps = new Dictionary<Sprite, InvisGlassMap>();

        /// <summary>Null si l'image n'est pas lisible.</summary>
        internal static InvisGlassMap Get(Sprite src)
        {
            if (src == null) return null;
            if (Maps.TryGetValue(src, out InvisGlassMap known)) return known;
            if (Maps.Count >= MaxMaps) Clear();
            Color32[] px = ReadPixels(src, out int w, out int h);
            InvisGlassMap map = px != null ? Build(src, px, w, h) : null;
            Maps[src] = map;
            return map;
        }

        private static void Clear()
        {
            foreach (InvisGlassMap m in Maps.Values)
            {
                if (m == null || m.Map == null) continue;
                Object.Destroy(m.Map.texture);
                Object.Destroy(m.Map);
            }
            Maps.Clear();
        }

        internal static Color32[] ReadPixels(Sprite src, out int w, out int h)
        {
            Rect r = src.rect;
            w = (int)r.width;
            h = (int)r.height;
            Texture2D tex = src.texture;
            if (tex == null || !tex.isReadable || w > MaxSourceSize || h > MaxSourceSize) return null;
            Color[] c = tex.GetPixels((int)r.x, (int)r.y, w, h);
            Color32[] px = new Color32[c.Length];
            for (int i = 0; i < c.Length; i++) px[i] = c[i];
            return px;
        }

        private static InvisGlassMap Build(Sprite src, Color32[] px, int w, int h)
        {
            float unit = src.pixelsPerUnit / InvisVeilArt.Ppu; // pixels du dessin par pixel de reference
            int W = w + Pad * 2, H = h + Pad * 2;
            float[] mask = new float[W * H];
            float[] lum = new float[W * H];
            float[] dist = new float[W * H];
            int bottom = h, top = -1;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Color32 c = px[y * w + x];
                    if (c.a < PainterMath.BodyAlpha) continue;
                    int i = (y + Pad) * W + x + Pad;
                    mask[i] = 1f;
                    dist[i] = 1000f;
                    // Le rouge compte pour lui-meme : la cape et le col restent reperables
                    lum[i] = (c.r * 0.42f + c.g * 0.42f + c.b * 0.16f) / 255f;
                    if (y < bottom) bottom = y;
                    top = y;
                }
            }
            if (top < bottom) return null;

            Distance(dist, W, H);
            float[] soft = Blur(Blur(mask, W, H, Mathf.Max(1, Mathf.RoundToInt(2f * unit))), W, H, Mathf.Max(1, Mathf.RoundToInt(3f * unit)));

            Color32[] o = new Color32[W * H];
            for (int y = 1; y < H - 1; y++)
            {
                for (int x = 1; x < W - 1; x++)
                {
                    int i = y * W + x;
                    if (mask[i] < 0.5f) continue;
                    float d = dist[i] / unit;

                    // Bord arrondi : la normale penche vers l'exterieur, de moins en moins vers le milieu
                    Vector2 n = new Vector2(soft[i - 1] - soft[i + 1], soft[i - W] - soft[i + W]);
                    float slope = Mathf.Clamp01(1f - (d - 1f) / Bevel);
                    n = n.sqrMagnitude > 1e-8f ? n.normalized * (slope * slope) : Vector2.zero;

                    // Relief leger des traits interieurs, et force de ces traits
                    float feature = 0f;
                    if (d > 1.6f)
                    {
                        float gx = Diff(mask, lum, i, 1), gy = Diff(mask, lum, i, W);
                        n += new Vector2(-gx, -gy) * 0.30f;
                        // Couleur vive (cape, col, or) : trait garde des deux cotes. Sinon, seul le cote sombre reste : yeux, sourcils.
                        Color32 c = px[(y - Pad) * w + x - Pad];
                        bool vivid = Mathf.Max(c.r, Mathf.Max(c.g, c.b)) - Mathf.Min(c.r, Mathf.Min(c.g, c.b)) > 70;
                        float edge = Mathf.Max(
                            Mathf.Max(Step(mask, lum, i, -1, vivid), Step(mask, lum, i, 1, vivid)),
                            Mathf.Max(Step(mask, lum, i, -W, vivid), Step(mask, lum, i, W, vivid)));
                        feature = Mathf.Clamp01((edge - 0.06f) / 0.34f);
                    }
                    n = Vector2.ClampMagnitude(n, 1f);
                    o[i] = new Color32(
                        (byte)Mathf.RoundToInt((n.x * 0.5f + 0.5f) * 255f),
                        (byte)Mathf.RoundToInt((n.y * 0.5f + 0.5f) * 255f),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(d * 16f), 1, 255),
                        (byte)Mathf.RoundToInt(feature * 255f));
                }
            }

            Texture2D tex = new Texture2D(W, H, TextureFormat.RGBA32, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(o);
            tex.Apply(false);
            Vector2 pivot = new Vector2((src.pivot.x + Pad) / W, (src.pivot.y + Pad) / H);
            Sprite map = Sprite.Create(tex, new Rect(0, 0, W, H), pivot, src.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            return new InvisGlassMap { Map = map, Bottom = bottom, Top = top };
        }

        private static float Diff(float[] mask, float[] lum, int i, int step)
        {
            if (mask[i - step] < 0.5f || mask[i + step] < 0.5f) return 0f;
            return lum[i + step] - lum[i - step];
        }

        private static float Step(float[] mask, float[] lum, int i, int step, bool both)
        {
            if (mask[i + step] < 0.5f) return 0f;
            float gap = lum[i + step] - lum[i];
            return both ? Mathf.Abs(gap) : Mathf.Max(0f, gap);
        }

        // Distance au bord en deux passages (1 en ligne droite, 1,4 en diagonale)
        private static void Distance(float[] d, int W, int H)
        {
            for (int y = 1; y < H - 1; y++)
            {
                for (int x = 1; x < W - 1; x++)
                {
                    int i = y * W + x;
                    if (d[i] <= 0f) continue;
                    d[i] = Mathf.Min(Mathf.Min(d[i], Mathf.Min(d[i - 1], d[i - W]) + 1f), Mathf.Min(d[i - W - 1], d[i - W + 1]) + 1.4f);
                }
            }
            for (int y = H - 2; y > 0; y--)
            {
                for (int x = W - 2; x > 0; x--)
                {
                    int i = y * W + x;
                    if (d[i] <= 0f) continue;
                    d[i] = Mathf.Min(Mathf.Min(d[i], Mathf.Min(d[i + 1], d[i + W]) + 1f), Mathf.Min(d[i + W + 1], d[i + W - 1]) + 1.4f);
                }
            }
        }

        private static float[] Blur(float[] a, int W, int H, int r)
        {
            float[] b = new float[a.Length], c = new float[a.Length];
            float k = 1f / (r * 2 + 1);
            for (int y = 0; y < H; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    float s = 0f;
                    for (int q = Mathf.Max(0, x - r); q <= Mathf.Min(W - 1, x + r); q++) s += a[y * W + q];
                    b[y * W + x] = s * k;
                }
            }
            for (int y = 0; y < H; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    float s = 0f;
                    for (int q = Mathf.Max(0, y - r); q <= Mathf.Min(H - 1, y + r); q++) s += b[q * W + x];
                    c[y * W + x] = s * k;
                }
            }
            return c;
        }
    }
}
