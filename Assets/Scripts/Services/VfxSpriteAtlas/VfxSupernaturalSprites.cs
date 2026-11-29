using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Soul wisp, mini-bat, blood orb and pixel heart sprites.
    /// </summary>
    internal static class VfxSupernaturalSprites
    {
        private static Dictionary<string, Sprite> SpriteCache { get { return VfxSpriteCache.Sprites; } }
        private static Dictionary<string, Texture2D> TextureCache { get { return VfxSpriteCache.Textures; } }

        /// <summary>
        /// Luminous ascending soul flame wisp (10x14).
        /// Neutral bright palette allows clean tinting per girl archetype or ritual state.
        /// </summary>
        public static Sprite GetSoulWispSprite()
        {
            const string cacheKey = "soul_wisp";
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(10, 14, FilterMode.Point);
            Color aura = new Color(1f, 0.78f, 0.90f, 0.48f);
            Color body = new Color(1f, 0.88f, 0.94f, 0.90f);
            Color core = Color.white;

            // Soft outer flame aura
            PixelDraw.AddRadialGlow(tex, 5f, 4.5f, 4.6f, aura, 1.7f);

            // Plump teardrop bulb at bottom
            PixelDraw.FillCircle(tex, 5f, 4.2f, 2.7f, body, true);
            PixelDraw.FillCircle(tex, 5f, 4.4f, 1.6f, core, false);

            // Ascending sinuous flame tail
            PixelDraw.FillRect(tex, 4, 7, 2, 2, body);
            PixelDraw.SetPx(tex, 5, 7, core);
            PixelDraw.SetPx(tex, 4, 9, body);
            PixelDraw.SetPx(tex, 5, 9, PixelDraw.Alpha(body, 0.75f));
            PixelDraw.SetPx(tex, 5, 10, PixelDraw.Alpha(body, 0.70f));
            PixelDraw.SetPx(tex, 5, 11, PixelDraw.Alpha(aura, 0.85f));
            PixelDraw.SetPx(tex, 4, 12, PixelDraw.Alpha(aura, 0.55f));

            // Tiny trailing spark
            PixelDraw.SetPx(tex, 6, 11, PixelDraw.Alpha(core, 0.65f));

            Sprite sp = PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
            return sp;
        }

        /// <summary>
        /// 2-frame flapping mini-bat particle (0..1, 14x10) with dark crimson wings & glowing ruby eyes.
        /// </summary>
        public static Sprite GetMiniBatSprite(int frame)
        {
            int f = ((frame % 2) + 2) % 2;
            string cacheKey = $"mini_bat_{f}";
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(14, 10, FilterMode.Point);
            Color body = PixelDraw.Hex("#1a0724");
            Color wingDark = PixelDraw.Hex("#3b0724");
            Color wingCrimson = PixelDraw.Hex("#be123c");
            Color eyeGlow = PixelDraw.Hex("#ff2a6d");
            Color eyeHot = PixelDraw.Hex("#ffe4e6");

            // Center body & pointed ears
            PixelDraw.FillRect(tex, 5, 3, 4, 4, body);
            PixelDraw.SetPx(tex, 5, 7, body);
            PixelDraw.SetPx(tex, 8, 7, body);
            PixelDraw.SetPx(tex, 6, 2, body);
            PixelDraw.SetPx(tex, 7, 2, body);

            // Glowing eyes
            PixelDraw.SetPx(tex, 6, 5, eyeGlow);
            PixelDraw.SetPx(tex, 7, 5, eyeGlow);
            PixelDraw.SetPx(tex, 6, 6, eyeHot);

            if (f == 0)
            {
                // Wings swept UP
                // Left wing
                PixelDraw.FillRect(tex, 1, 5, 4, 3, wingDark);
                PixelDraw.SetPx(tex, 0, 7, wingDark);
                PixelDraw.SetPx(tex, 0, 8, wingDark);
                PixelDraw.SetPx(tex, 1, 8, wingDark);
                PixelDraw.SetPx(tex, 2, 8, wingCrimson);
                PixelDraw.FillRect(tex, 2, 5, 3, 2, wingCrimson);
                PixelDraw.SetPx(tex, 3, 4, wingDark);
                // Right wing
                PixelDraw.FillRect(tex, 9, 5, 4, 3, wingDark);
                PixelDraw.SetPx(tex, 13, 7, wingDark);
                PixelDraw.SetPx(tex, 13, 8, wingDark);
                PixelDraw.SetPx(tex, 12, 8, wingDark);
                PixelDraw.SetPx(tex, 11, 8, wingCrimson);
                PixelDraw.FillRect(tex, 9, 5, 3, 2, wingCrimson);
                PixelDraw.SetPx(tex, 10, 4, wingDark);
            }
            else
            {
                // Wings swept DOWN
                // Left wing
                PixelDraw.FillRect(tex, 1, 2, 4, 3, wingDark);
                PixelDraw.SetPx(tex, 0, 1, wingDark);
                PixelDraw.SetPx(tex, 0, 2, wingDark);
                PixelDraw.SetPx(tex, 1, 1, wingDark);
                PixelDraw.FillRect(tex, 2, 3, 3, 2, wingCrimson);
                PixelDraw.SetPx(tex, 3, 5, wingDark);
                // Right wing
                PixelDraw.FillRect(tex, 9, 2, 4, 3, wingDark);
                PixelDraw.SetPx(tex, 13, 1, wingDark);
                PixelDraw.SetPx(tex, 13, 2, wingDark);
                PixelDraw.SetPx(tex, 12, 1, wingDark);
                PixelDraw.FillRect(tex, 9, 3, 3, 2, wingCrimson);
                PixelDraw.SetPx(tex, 10, 5, wingDark);
            }

            Sprite sp = PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
            return sp;
        }

        /// <summary>
        /// Rich shaded 10x10 crimson blood orb with specular gleam & dark rim.
        /// </summary>
        public static Sprite GetBloodOrbSprite()
        {
            const string cacheKey = "blood_orb_v2";
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(10, 10, FilterMode.Point);
            Color outerGlow = PixelDraw.Alpha(PixelDraw.Hex("#e11d48"), 0.42f);
            Color rim = PixelDraw.Hex("#4c0519");
            Color deep = PixelDraw.Hex("#9f1239");
            Color mid = PixelDraw.Hex("#e11d48");
            Color bright = PixelDraw.Hex("#fb7185");
            Color glint = PixelDraw.Hex("#fff1f2");

            PixelDraw.AddRadialGlow(tex, 5f, 5f, 4.9f, outerGlow, 1.8f);
            PixelDraw.FillCircle(tex, 5f, 5f, 3.8f, rim, false);
            PixelDraw.FillCircle(tex, 5f, 5f, 3.0f, deep, false);
            PixelDraw.FillCircle(tex, 4.7f, 5.4f, 2.3f, mid, false);
            PixelDraw.FillCircle(tex, 4.2f, 6.0f, 1.3f, bright, false);
            PixelDraw.SetPx(tex, 3, 6, glint);
            PixelDraw.SetPx(tex, 4, 7, glint);
            // Subtle bottom internal reflection
            PixelDraw.SetPx(tex, 6, 3, PixelDraw.Alpha(bright, 0.7f));

            Sprite sp = PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
            return sp;
        }

        /// <summary>
        /// Crisp 9x8 shaded heart using PixelDraw.DrawHeart7x6 + dark 1px outline.
        /// </summary>
        public static Sprite GetPixelHeartSprite(Color col)
        {
            string cacheKey = $"pixel_heart_{ColorUtility.ToHtmlStringRGBA(col)}";
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(9, 8, FilterMode.Point);
            Color mainCol = new Color(col.r, col.g, col.b, 1f);
            Color darkCol = PixelDraw.Shade(mainCol, 0.62f);
            Color glintCol = Color.Lerp(mainCol, Color.white, 0.72f);
            Color outlineCol = new Color(mainCol.r * 0.24f, mainCol.g * 0.14f, mainCol.b * 0.24f, 1f);

            PixelDraw.DrawHeart7x6(tex, 1, 1, mainCol, darkCol, glintCol);
            PixelDraw.AddPixelOutline(tex, outlineCol, 0);

            Sprite sp = PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
            return sp;
        }

        /// <summary>
        /// 3 crisp pixel-art crimson blood droplet variants (0..2, Point).
        /// 0: plump falling teardrop, 1: velocity-stretched splash droplet (+X), 2: glowing micro-bead.
        /// </summary>
        public static Sprite GetBloodDropSprite(int variant)
        {
            int v = ((variant % 3) + 3) % 3;
            string cacheKey = $"blood_drop_{v}";
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached)) return cached;

            Color outline = PixelDraw.Hex("#3b0414");
            Color deep = PixelDraw.Hex("#9f1239");
            Color bright = PixelDraw.Hex("#e11d48");
            Color hot = PixelDraw.Hex("#fb7185");
            Color glint = PixelDraw.Hex("#fff1f2");

            Texture2D tex;
            if (v == 0)
            {
                tex = PixelDraw.CreateBlank(8, 10, FilterMode.Point);
                // Vertical crimson teardrop
                PixelDraw.FillCircle(tex, 4f, 3.2f, 2.3f, deep, false);
                PixelDraw.FillCircle(tex, 3.8f, 3.5f, 1.6f, bright, false);
                PixelDraw.FillRect(tex, 3, 5, 2, 2, bright);
                PixelDraw.SetPx(tex, 3, 7, deep);
                PixelDraw.SetPx(tex, 4, 7, bright);
                PixelDraw.SetPx(tex, 4, 8, hot);
                PixelDraw.SetPx(tex, 3, 4, hot);
                PixelDraw.SetPx(tex, 3, 5, glint);
                PixelDraw.AddPixelOutline(tex, outline, 0);
            }
            else if (v == 1)
            {
                tex = PixelDraw.CreateBlank(12, 6, FilterMode.Point);
                // Directional streak droplet (+X head)
                PixelDraw.SetPx(tex, 1, 3, PixelDraw.Alpha(deep, 0.72f));
                PixelDraw.SetPx(tex, 2, 3, deep);
                PixelDraw.SetPx(tex, 3, 3, deep);
                PixelDraw.FillRect(tex, 4, 2, 4, 2, bright);
                PixelDraw.FillRect(tex, 7, 2, 3, 3, bright);
                PixelDraw.SetPx(tex, 8, 3, hot);
                PixelDraw.SetPx(tex, 9, 3, glint);
                PixelDraw.SetPx(tex, 6, 3, hot);
                PixelDraw.SetPx(tex, 10, 3, deep);
                PixelDraw.AddPixelOutline(tex, outline, 0);
            }
            else
            {
                tex = PixelDraw.CreateBlank(6, 6, FilterMode.Point);
                // Crisp crimson micro-bead
                PixelDraw.FillCircle(tex, 3f, 3f, 1.8f, deep, false);
                PixelDraw.SetPx(tex, 2, 3, bright);
                PixelDraw.SetPx(tex, 3, 3, bright);
                PixelDraw.SetPx(tex, 2, 4, glint);
                PixelDraw.SetPx(tex, 3, 2, deep);
                PixelDraw.AddPixelOutline(tex, outline, 0);
            }

            Sprite sp = PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
            return sp;
        }

        /// <summary>
        /// 4 luminous gothic arcane rune fragments (0..3, 9x9, Point).
        /// Crafted in white-gold neutral tones so SpriteRenderer.color tints cleanly for Altar/Sacrifice/Upgrade.
        /// </summary>
        public static Sprite GetRuneFragmentSprite(int variant)
        {
            int v = ((variant % 4) + 4) % 4;
            string cacheKey = $"rune_fragment_{v}";
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(9, 9, FilterMode.Point);
            Color core = Color.white;
            Color body = new Color(1f, 0.94f, 0.84f, 0.94f);
            Color glow = new Color(1f, 0.84f, 0.72f, 0.42f);

            PixelDraw.AddRadialGlow(tex, 4.5f, 4.5f, 4.2f, glow, 2.0f);

            if (v == 0)
            {
                // Gothic diamond sigil with vertical spine
                PixelDraw.DrawLine(tex, 4, 1, 4, 7, body);
                PixelDraw.SetPx(tex, 3, 2, body);
                PixelDraw.SetPx(tex, 5, 2, body);
                PixelDraw.SetPx(tex, 2, 4, body);
                PixelDraw.SetPx(tex, 6, 4, body);
                PixelDraw.SetPx(tex, 3, 6, body);
                PixelDraw.SetPx(tex, 5, 6, body);
                PixelDraw.SetPx(tex, 4, 4, core);
                PixelDraw.SetPx(tex, 4, 1, core);
                PixelDraw.SetPx(tex, 4, 7, core);
            }
            else if (v == 1)
            {
                // Lunar crescent glyph
                PixelDraw.SetPx(tex, 5, 1, body);
                PixelDraw.SetPx(tex, 4, 1, body);
                PixelDraw.SetPx(tex, 3, 2, core);
                PixelDraw.SetPx(tex, 2, 3, core);
                PixelDraw.SetPx(tex, 2, 4, core);
                PixelDraw.SetPx(tex, 2, 5, core);
                PixelDraw.SetPx(tex, 3, 6, core);
                PixelDraw.SetPx(tex, 4, 7, body);
                PixelDraw.SetPx(tex, 5, 7, body);
                PixelDraw.SetPx(tex, 3, 4, body);
                PixelDraw.SetPx(tex, 6, 4, core);
            }
            else if (v == 2)
            {
                // Arcane inverted fang-chevron rune
                PixelDraw.DrawLine(tex, 2, 7, 4, 1, body);
                PixelDraw.DrawLine(tex, 6, 7, 4, 1, body);
                PixelDraw.DrawLine(tex, 2, 5, 6, 5, body);
                PixelDraw.SetPx(tex, 4, 1, core);
                PixelDraw.SetPx(tex, 4, 5, core);
                PixelDraw.SetPx(tex, 2, 7, core);
                PixelDraw.SetPx(tex, 6, 7, core);
            }
            else
            {
                // Occult cross-star glyph
                PixelDraw.DrawLine(tex, 4, 1, 4, 7, body);
                PixelDraw.DrawLine(tex, 1, 4, 7, 4, body);
                PixelDraw.SetPx(tex, 3, 6, body);
                PixelDraw.SetPx(tex, 5, 6, body);
                PixelDraw.SetPx(tex, 4, 4, core);
                PixelDraw.SetPx(tex, 4, 7, core);
                PixelDraw.SetPx(tex, 1, 4, core);
                PixelDraw.SetPx(tex, 7, 4, core);
            }

            Sprite sp = PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
            TextureCache[cacheKey] = tex;
            SpriteCache[cacheKey] = sp;
            return sp;
        }
    }
}
