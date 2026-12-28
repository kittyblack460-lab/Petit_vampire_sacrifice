using System;
using UnityEngine;
using static CrimsonCampus.PainterMath;

namespace CrimsonCampus
{
    /// <summary>
    /// Dessin pur : remplace le trait noir en escalier d'un personnage par un trait lisse, trois fois plus fin que ses pixels.
    /// Tableaux de pixels ligne par ligne, y = 0 en bas. L'ombre au sol (semi-transparente) n'est jamais cernee.
    /// </summary>
    internal static class ContourPainter
    {
        internal const int StyleCount = 11; // 0 = contour d'origine, 1 a 10 = propositions
        internal const int Fine = 1;
        internal const int Reactive = 3;
        internal const int Gold = 6;
        internal const int Moonlight = 7; // contour par defaut du jeu
        internal const int Blood = 10;

        private static readonly Color32 Ink = new Color32(20, 11, 30, 255);
        private static readonly Color32 Plum = new Color32(52, 24, 70, 255);
        private static readonly Color32 Ivory = new Color32(250, 240, 222, 255);
        private static readonly Color32 Moon = new Color32(196, 204, 255, 255);
        private static readonly Color32 SeduceRed = new Color32(255, 48, 92, 255);
        private static readonly Color32 PowerGold = new Color32(255, 206, 92, 255);
        private static readonly Color32 BloodRed = new Color32(204, 14, 42, 255);
        private static readonly Color32 GoldLight = new Color32(255, 232, 150, 255);
        private static readonly Color32 GoldDark = new Color32(150, 88, 22, 255);

        /// <param name="unit">Pixels de l'image pour un pixel du design d'origine : garde la meme epaisseur sur tous les personnages.</param>
        /// <param name="mood">Contour reactif : 0 = calme, 1 = seduction, 2 = super-pouvoir.</param>
        internal static Color32[] Contour(Color32[] src, int w, int h, int style, int mood, float unit, out int ow, out int oh, out int scale, out int pad)
        {
            pad = (int)Math.Ceiling(5f * unit);
            scale = unit > 2f ? 2 : 3;
            int s = scale, lw = w + pad * 2, lh = h + pad * 2;
            Color32[] a = new Color32[lw * lh];
            for (int y = 0; y < h; y++) Array.Copy(src, y * w, a, (y + pad) * lw + pad, w);
            bool[] low = new bool[a.Length];
            for (int i = 0; i < a.Length; i++) low[i] = a[i].a >= BodyAlpha;
            if (style > 0) a = SoftenOldLine(a, low, lw, lh, style);
            Color32[] edge = style > 0 ? EdgeColors(a, low, lw, lh, (int)Math.Ceiling(2f * unit)) : null;

            int W = lw * s, H = lh * s;
            ow = W;
            oh = H;
            Color32[] o = new Color32[W * H];
            bool[] body = new bool[o.Length];
            for (int y = 0; y < H; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    int k = y / s * lw + x / s;
                    o[y * W + x] = a[k];
                    body[y * W + x] = low[k];
                }
            }
            if (style <= 0) return o;

            float px = unit * s; // un pixel du design d'origine, dans l'image agrandie
            float[] d = SoftDistance(body, W, H, Math.Max(1, (int)(px * 0.7f)), out int[] nearest);
            float[] slope = Blur(d, W, H, Math.Max(1, (int)(px * 0.8f))); // orientation du bord, sans dents de scie
            GetBodyRows(body, W, out int bottom, out int top);

            for (int y = 0; y < H; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    if (body[i] || nearest[i] < 0) continue;
                    int near = nearest[i];
                    float nx = slope[y * W + Clamp(x + 1, 0, W - 1)] - slope[y * W + Clamp(x - 1, 0, W - 1)];
                    float ny = slope[Clamp(y + 1, 0, H - 1) * W + x] - slope[Clamp(y - 1, 0, H - 1) * W + x];
                    float len = Math.Max(0.01f, (float)Math.Sqrt(nx * nx + ny * ny));
                    float light = (nx + ny) / (len * 1.4142f); // 1 = cote eclaire (haut droite), -1 = cote ombre
                    float low01 = 1f - Clamp01((y - bottom) / (float)Math.Max(1, top - bottom));
                    Color32 local = edge[near / W / s * lw + near % W / s];
                    o[i] = Paint(o[i], Math.Max(0f, d[i]) / px, 1f / px, style, mood, light, low01, local);
                }
            }
            if (style == Blood) Drip(o, body, W, H, bottom, top, px);
            return o;
        }

        // dist et aa en pixels du design d'origine
        private static Color32 Paint(Color32 below, float dist, float aa, int style, int mood, float light, float low01, Color32 local)
        {
            Color32 c = below;
            switch (style)
            {
                case Fine:
                    return Band(c, Mix(Scale(local, 0.30f), Plum, 0.25f), dist, 0.62f, aa);
                case 2: // sans trait : juste un bord fondu dans la couleur de la zone
                    return Band(c, Scale(local, 0.62f), dist, 0.30f, aa);
                case Reactive:
                    if (mood > 0)
                    {
                        Color32 col = mood == 1 ? SeduceRed : PowerGold;
                        c = Glow(c, col, dist, 4.4f, 0.75f);
                        c = Band(c, col, dist, 1.15f, aa);
                        return Band(c, Scale(col, 0.32f), dist, 0.45f, aa);
                    }
                    return Band(c, Ink, dist, 0.62f, aa);
                case 4: // plume : plein du cote de l'ombre, delie du cote de la lumiere
                    float wide = 0.95f - 0.75f * light;
                    return Band(c, Ink, dist, Math.Max(0.28f, wide), aa);
                case 5: // bande dessinee
                    return Band(c, Ink, dist, 1.75f, aa);
                case Gold:
                    c = Band(c, Ink, dist, 1.65f, aa);
                    return Band(c, light > 0f ? Mix(PowerGold, GoldLight, light) : Mix(PowerGold, GoldDark, -light), dist, 1.10f, aa);
                case Moonlight: // lune : halo froid cote lumiere, trait fin
                    c = Glow(c, Moon, dist, 3.4f, 0.62f * Clamp01(light + 0.25f));
                    return Band(c, Mix(Ink, Moon, 0.85f * Clamp01(light * 1.4f)), dist, 0.60f, aa);
                case 8: // aura : lueur de la couleur du personnage
                    float top = Math.Max(local.r, Math.Max(local.g, local.b));
                    Color32 vivid = Scale(local, 235f / Math.Max(60f, top));
                    c = Glow(c, vivid, dist, 4.6f, 0.80f);
                    return Band(c, Ink, dist, 0.50f, aa);
                case 9: // autocollant
                    c = Glow(c, Ink, dist, 3.6f, 0.95f);
                    c = Band(c, Ivory, dist, 2.10f, aa);
                    return Band(c, Ink, dist, 0.45f, aa);
                case Blood:
                    float t = Clamp01((low01 - 0.15f) / 0.6f);
                    return Band(c, Mix(Ink, BloodRed, t), dist, 0.60f + 0.75f * t, aa);
                default: return c;
            }
        }

        private static Color32 Band(Color32 below, Color32 col, float dist, float width, float aa)
        {
            // Loin du trait, on ne teinte rien : sinon la couleur deborde sur l'ombre au sol
            return dist > width + 2f * aa ? below : Over(below, col, (width - dist) / aa + 0.5f);
        }

        private static Color32 Glow(Color32 below, Color32 col, float dist, float width, float strength)
        {
            if (dist > width) return below;
            float k = Clamp01(1f - dist / width);
            return Over(below, col, k * k * strength);
        }

        // L'ancien trait noir devient une ombre coloree ; yeux, sourcils et sourire restent intacts
        private static Color32[] SoftenOldLine(Color32[] a, bool[] body, int w, int h, int style)
        {
            Color32[] o = (Color32[])a.Clone();
            for (int y = 1; y < h - 1; y++)
            {
                for (int x = 1; x < w - 1; x++)
                {
                    int i = y * w + x;
                    if (!body[i]) continue;
                    bool border = !body[i - 1] || !body[i + 1] || !body[i - w] || !body[i + w];
                    if (Lum(a[i]) < DarkLum)
                    {
                        if (!LightNeighbour(a, body, i, w, out Color32 near)) continue;
                        bool face = Lum(near) > 0.62f;
                        if (border) o[i] = Mix(Scale(near, face ? 0.84f : 0.60f), Plum, face ? 0.10f : 0.18f);
                        else if (!face && IsInnerLine(a, i, w)) o[i] = Mix(Scale(near, 0.42f), Plum, 0.25f);
                    }
                    if (style == Moonlight && border && (!body[i + 1] || !body[i + w])) o[i] = Mix(o[i], Moon, 0.62f);
                }
            }
            return o;
        }

        private static bool LightNeighbour(Color32[] a, bool[] body, int i, int w, out Color32 near)
        {
            int r = 0, g = 0, b = 0, n = 0;
            for (int k = 0; k < 4; k++)
            {
                int j = k == 0 ? i - 1 : (k == 1 ? i + 1 : (k == 2 ? i - w : i + w));
                if (!body[j] || Lum(a[j]) < DarkLum) continue;
                r += a[j].r; g += a[j].g; b += a[j].b; n++;
            }
            near = n > 0 ? new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), 255) : Plum;
            return n > 0;
        }

        // Trait interieur : pixel sombre pris entre deux zones plus claires
        private static bool IsInnerLine(Color32[] a, int i, int w)
        {
            float l = Lum(a[i]) + 0.12f;
            return (Lum(a[i - 1]) > l && Lum(a[i + 1]) > l) || (Lum(a[i - w]) > l && Lum(a[i + w]) > l);
        }

        // Couleur moyenne de la zone, au bord du corps : evite un trait qui change de couleur a chaque pixel
        private static Color32[] EdgeColors(Color32[] a, bool[] body, int w, int h, int radius)
        {
            Color32[] o = new Color32[a.Length];
            for (int y = 1; y < h - 1; y++)
            {
                for (int x = 1; x < w - 1; x++)
                {
                    int i = y * w + x;
                    if (!body[i] || (body[i - 1] && body[i + 1] && body[i - w] && body[i + w])) continue;
                    int r = 0, g = 0, b = 0, n = 0;
                    for (int v = Math.Max(0, y - radius); v <= Math.Min(h - 1, y + radius); v++)
                    {
                        for (int u = Math.Max(0, x - radius); u <= Math.Min(w - 1, x + radius); u++)
                        {
                            int k = v * w + u;
                            if (!body[k]) continue;
                            int weight = Lum(a[k]) < DarkLum ? 1 : 3;
                            r += a[k].r * weight; g += a[k].g * weight; b += a[k].b * weight; n += weight;
                        }
                    }
                    o[i] = new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), 255);
                }
            }
            return o;
        }

        // Gouttes arrondies sous la cape et les mains, jamais sous les pieds
        private static void Drip(Color32[] o, bool[] body, int w, int h, int bottom, int top, float px)
        {
            int minY = bottom + (int)Math.Max(4f * px, (top - bottom) / 9f);
            int maxY = top - (top - bottom) / 3;
            float next = 0f;
            for (int x = 2; x < w - 2; x++)
            {
                if (x < next) continue;
                for (int y = minY; y < maxY; y++)
                {
                    int i = y * w + x;
                    if (!body[i] || body[i - w]) continue;
                    float len = (1.8f + 2.2f * Hash((int)(x / px), 3, 5)) * px;
                    float cy = Math.Max(bottom + 1.5f * px, y - len);
                    if (y - cy < px) break;
                    float r = 0.75f * px;
                    for (int v = (int)(cy - r) - 1; v < y; v++)
                    {
                        for (int u = x - (int)r - 1; u <= x + (int)r + 1; u++)
                        {
                            if (u < 0 || u >= w || v < 0 || body[v * w + u]) continue;
                            float half = v <= cy ? (float)Math.Sqrt(Math.Max(0f, r * r - (v - cy) * (v - cy))) : r * (1f - 0.55f * (v - cy) / (y - cy));
                            Color32 col = u - x == -(int)(r * 0.4f) && Math.Abs(v - cy) < r * 0.5f ? new Color32(255, 130, 140, 255) : BloodRed;
                            o[v * w + u] = Over(o[v * w + u], col, half + 0.5f - Math.Abs(u - x));
                        }
                    }
                    next = x + (3.5f + 3f * Hash((int)(x / px), 9, 5)) * px;
                    break;
                }
            }
        }

        private static void GetBodyRows(bool[] body, int w, out int bottom, out int top)
        {
            int first = Array.IndexOf(body, true);
            bottom = first < 0 ? 0 : first / w;
            top = first < 0 ? 1 : Array.LastIndexOf(body, true) / w;
        }
    }
}
