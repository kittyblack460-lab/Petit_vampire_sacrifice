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

        /// <summary>
        /// Ornate 128x128 translucent charm aura ring with subtle glowing edge,
        /// inner dotted rune-ring ticks, and soft radial sheen.
        /// ppu = 64f, pivot (0.5, 0.5) so localScale = Vector3.one * radius matches world radius 1:1.
        /// </summary>
        public static Sprite GetCharmAuraSprite(bool bloodMoon)
        {
            string cacheKey = bloodMoon ? "charm_aura_bloodmoon" : "charm_aura_normal";
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached)) return cached;

            const int size = 128;
            Texture2D tex = PixelDraw.CreateBlank(size, size, FilterMode.Bilinear);
            float cx = size * 0.5f;
            float cy = size * 0.5f;
            float rOuter = 61.5f;
            float rInner = 54.0f;
            float rRune = 57.6f;

            Color fillTint = bloodMoon ? PixelDraw.Hex("#e11d48") : PixelDraw.Hex("#ec4899");
            Color rimMain = bloodMoon ? PixelDraw.Hex("#fde047") : PixelDraw.Hex("#fb7185");
            Color rimGlow = bloodMoon ? PixelDraw.Hex("#f43f5e") : PixelDraw.Hex("#f43f5e");
            Color runeCol = bloodMoon ? PixelDraw.Hex("#fef08a") : PixelDraw.Hex("#fda4af");

            for (int y = 0; y < size; y++)
            {
                float dy = (y + 0.5f) - cy;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) - cx;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > 63.5f) continue;

                    float norm = d / rOuter;
                    Color acc = Color.clear;

                    // Soft radial sheen inside the aura (very translucent center, subtly brighter near rim)
                    if (d < rOuter)
                    {
                        float sheen = 0.045f + 0.105f * Mathf.Pow(norm, 2.6f);
                        acc = new Color(fillTint.r, fillTint.g, fillTint.b, sheen);
                    }

                    // Soft glow halo hugging the outer edge
                    float distOuter = Mathf.Abs(d - rOuter);
                    if (distOuter < 3.6f)
                    {
                        float g = Mathf.Pow(1f - distOuter / 3.6f, 2f);
                        Color halo = new Color(rimGlow.r, rimGlow.g, rimGlow.b, g * 0.42f);
                        acc = AlphaOver(acc, halo);
                    }

                    // Crisp glowing primary outer border
                    if (distOuter < 1.45f)
                    {
                        float edge = Mathf.Clamp01(1f - distOuter / 1.45f);
                        Color rim = Color.Lerp(rimMain, Color.white, edge * 0.35f);
                        rim.a = edge * 0.88f;
                        acc = AlphaOver(acc, rim);
                    }

                    // Delicate inner concentric ring
                    float distInner = Mathf.Abs(d - rInner);
                    if (distInner < 1.0f)
                    {
                        float edge = 1f - distInner;
                        acc = AlphaOver(acc, new Color(runeCol.r, runeCol.g, runeCol.b, edge * 0.46f));
                    }

                    // Ornate dotted rune-ring ticks (32 ticks + 8 cardinal/ordinal diamond pips)
                    if (Mathf.Abs(d - rRune) < 2.1f)
                    {
                        float ang = Mathf.Atan2(dy, dx);
                        if (ang < 0f) ang += Mathf.PI * 2f;

                        // 32 delicate radial rune ticks
                        float tickStep = (Mathf.PI * 2f) / 32f;
                        float tickPhase = Mathf.Abs(((ang + tickStep * 0.5f) % tickStep) - tickStep * 0.5f);
                        float arcDist = tickPhase * rRune;
                        float radDist = Mathf.Abs(d - rRune);

                        // Check if this is one of the 8 major compass ornaments
                        float majorStep = (Mathf.PI * 2f) / 8f;
                        float majorPhase = Mathf.Abs(((ang + majorStep * 0.5f) % majorStep) - majorStep * 0.5f);
                        float majorArc = majorPhase * rRune;

                        if (majorArc + radDist < 2.2f)
                        {
                            float pip = Mathf.Clamp01(1f - (majorArc + radDist) / 2.2f);
                            Color pipCol = Color.Lerp(runeCol, Color.white, 0.5f);
                            pipCol.a = pip * 0.85f;
                            acc = AlphaOver(acc, pipCol);
                        }
                        else if (arcDist < 1.05f && radDist < 1.35f)
                        {
                            float dot = (1f - arcDist / 1.05f) * (1f - radDist / 1.35f);
                            acc = AlphaOver(acc, new Color(runeCol.r, runeCol.g, runeCol.b, dot * 0.65f));
                        }
                    }

                    if (acc.a > 0.001f)
                        tex.SetPixel(x, y, acc);
                }
            }

            Sprite sp = PixelDraw.ToSprite(tex, 64f, new Vector2(0.5f, 0.5f));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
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
