using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Charm aura ring sprite.
    /// </summary>
    internal static class VfxCharmAuraSprites
    {
        private static Dictionary<string, Sprite> SpriteCache { get { return VfxSpriteCache.Sprites; } }
        private static Dictionary<string, Texture2D> TextureCache { get { return VfxSpriteCache.Textures; } }

        private const int AuraPowerSteps = 20;
        private static readonly Sprite[] VeilByStep = new Sprite[AuraPowerSteps + 1];

        /// <summary>
        /// Voile de l'aura de charme : une lueur douce, serree contre l'anneau de ronces.
        /// L'anneau lui-meme est dessine en vrais pixels par CharmAuraRing.
        /// ppu = rayon dans l'image, pivot au centre : localScale = Vector3.one * rayon donne la taille exacte.
        /// </summary>
        public static Sprite GetCharmAuraSprite(bool bloodMoon)
        {
            return GetCharmAuraSprite(bloodMoon ? 1f : 0f);
        }

        public static Sprite GetCharmAuraSprite(float power01)
        {
            int step = Mathf.RoundToInt(Mathf.Clamp01(power01) * AuraPowerSteps);
            Sprite cached = VeilByStep[step];
            if (cached != null) return cached;

            string cacheKey = "charm_aura_p" + step;
            float t = step / (float)AuraPowerSteps;

            const int size = 96;
            const float half = size * 0.5f;
            const float rEdge = 45f;

            Color32 tint = CharmAuraPalette.Sample(t, false).C[CharmAuraPalette.Veil];
            // Plus l'aura est grande, plus la lueur se resserre et s'efface : le sol garde ses couleurs
            float inner = Mathf.Lerp(0.55f, 0.92f, Mathf.Sqrt(t));
            float peak = Mathf.Lerp(0.12f, 0.06f, t);
            float wash = Mathf.Lerp(0.014f, 0.004f, t);

            Color32[] px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float dy = y + 0.5f - half;
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > rEdge + 1.5f) { px[y * size + x] = new Color32(tint.r, tint.g, tint.b, 0); continue; }
                    float k = Mathf.Clamp01((d / rEdge - inner) / (1f - inner));
                    float a = wash + peak * k * k;
                    a *= 1f - Mathf.Clamp01((d - rEdge + 0.5f) / 1.5f);
                    px[y * size + x] = new Color32(tint.r, tint.g, tint.b, (byte)Mathf.RoundToInt(a * 255f));
                }
            }

            Texture2D tex = PixelDraw.CreateBlank(size, size, FilterMode.Bilinear);
            tex.SetPixels32(px);
            Sprite sp = PixelDraw.ToSprite(tex, rEdge, new Vector2(0.5f, 0.5f));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
            VeilByStep[step] = sp;
            return sp;
        }

        /// <summary>
        /// Ornate 160x160 protective sanctuary aura &amp; sacrifice-zone contour around the Crimson Altar.
        /// ppu = 80f, pivot (0.5, 0.5) so localScale = Vector3.one * WorldConfig.AltarSanctuaryRadius matches 1:1.
        /// </summary>
        public static Sprite GetAltarSanctuaryAuraSprite()
        {
            const string cacheKey = "altar_sanctuary_aura";
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached)) return cached;

            const int size = 160;
            Texture2D tex = PixelDraw.CreateBlank(size, size, FilterMode.Bilinear);
            float cx = size * 0.5f;
            float cy = size * 0.5f;
            float rOuter = 76.5f;
            float rInner = 68.5f;
            float rRune = 72.5f;

            Color wardWash = PixelDraw.Hex("#be123c");
            Color goldRim = PixelDraw.Hex("#f2cc72");
            Color crimsonRim = PixelDraw.Hex("#fb7185");
            Color paleGold = PixelDraw.Hex("#fef08a");

            for (int y = 0; y < size; y++)
            {
                float dy = (y + 0.5f) - cy;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) - cx;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > 79.5f) continue;

                    Color acc = Color.clear;

                    // Subtle protective barrier sheen concentrated near the outer rim
                    if (d < rOuter)
                    {
                        float norm = d / rOuter;
                        float sheen = 0.02f + 0.14f * Mathf.Pow(norm, 4.2f);
                        acc = new Color(wardWash.r, wardWash.g, wardWash.b, sheen);
                    }

                    // Soft outer protective glow halo
                    float distOuter = Mathf.Abs(d - rOuter);
                    if (distOuter < 4.5f)
                    {
                        float g = Mathf.Pow(1f - distOuter / 4.5f, 2.0f);
                        Color halo = new Color(crimsonRim.r, crimsonRim.g, crimsonRim.b, g * 0.48f);
                        acc = AlphaOver(acc, halo);
                    }

                    // Crisp luminous golden-crimson outer contour marking the sacrifice & sanctuary boundary
                    if (distOuter < 1.85f)
                    {
                        float edge = Mathf.Clamp01(1f - distOuter / 1.85f);
                        Color rim = Color.Lerp(goldRim, Color.white, edge * 0.42f);
                        rim.a = edge * 0.96f;
                        acc = AlphaOver(acc, rim);
                    }

                    // Secondary inner ward ring
                    float distInner = Mathf.Abs(d - rInner);
                    if (distInner < 1.25f)
                    {
                        float edge = 1f - distInner / 1.25f;
                        acc = AlphaOver(acc, new Color(crimsonRim.r, crimsonRim.g, crimsonRim.b, edge * 0.62f));
                    }

                    // 12 sacred diamond ward sigils + 36 arcane perimeter ticks between inner & outer rings
                    float radDist = Mathf.Abs(d - rRune);
                    if (radDist < 2.8f)
                    {
                        float ang = Mathf.Atan2(dy, dx);
                        if (ang < 0f) ang += Mathf.PI * 2f;

                        float majorStep = (Mathf.PI * 2f) / 12f;
                        float majorPhase = Mathf.Abs(((ang + majorStep * 0.5f) % majorStep) - majorStep * 0.5f);
                        float majorArc = majorPhase * rRune;

                        float tickStep = (Mathf.PI * 2f) / 36f;
                        float tickPhase = Mathf.Abs(((ang + tickStep * 0.5f) % tickStep) - tickStep * 0.5f);
                        float tickArc = tickPhase * rRune;

                        if (majorArc + radDist < 2.8f)
                        {
                            float pip = Mathf.Clamp01(1f - (majorArc + radDist) / 2.8f);
                            Color pipCol = Color.Lerp(goldRim, Color.white, pip * 0.55f);
                            pipCol.a = pip * 0.94f;
                            acc = AlphaOver(acc, pipCol);
                        }
                        else if (tickArc < 1.0f && radDist < 1.8f)
                        {
                            float tick = (1f - tickArc / 1.0f) * (1f - radDist / 1.8f);
                            acc = AlphaOver(acc, new Color(paleGold.r, paleGold.g, paleGold.b, tick * 0.62f));
                        }
                    }

                    if (acc.a > 0.001f)
                        tex.SetPixel(x, y, acc);
                }
            }

            Sprite sp = PixelDraw.ToSprite(tex, 80f, new Vector2(0.5f, 0.5f));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
            return sp;
        }

        private static Color AlphaOver(Color dst, Color src)
        {
            return VfxSpriteCache.AlphaOver(dst, src);
        }
    }
}
