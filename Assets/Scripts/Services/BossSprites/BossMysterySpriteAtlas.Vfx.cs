using UnityEngine;

namespace CrimsonCampus
{
    public static partial class BossMysterySpriteAtlas
    {
        // =====================================================================
        // 3. BOSS RUNE CIRCLE (32x32, ppu=16, pivot=(0.5, 0.5))
        // =====================================================================
        public static Sprite GetBossRuneSprite(bool active)
        {
            string key = active ? "boss_rune_active" : "boss_rune_dormant";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(32, 32, FilterMode.Point);
            float cx = 16f;
            float cy = 16f;

            Color fillCol = active ? PixelDraw.Alpha(PixelDraw.Hex("#dc2626"), 0.24f) : PixelDraw.Alpha(PixelDraw.Hex("#312e81"), 0.20f);
            Color ringOuter = active ? PixelDraw.Hex("#f59e0b") : PixelDraw.Hex("#6366f1");
            Color ringInner = active ? PixelDraw.Hex("#ef4444") : PixelDraw.Hex("#a5b4fc");
            Color runeHi = active ? PixelDraw.Hex("#fef08a") : PixelDraw.Hex("#e0e7ff");

            PixelDraw.FillCircle(tex, cx, cy, 13.5f, fillCol, true);
            DrawRing(tex, cx, cy, 13.5f, 1.2f, ringOuter, true);
            DrawRing(tex, cx, cy, 9.5f, 1.0f, ringInner, true);

            // 8 arcane compass rune nodes between outer and inner ring
            for (int i = 0; i < 8; i++)
            {
                float ang = i * (Mathf.PI * 0.25f);
                int px = Mathf.RoundToInt(cx + Mathf.Cos(ang) * 11.5f);
                int py = Mathf.RoundToInt(cy + Mathf.Sin(ang) * 11.5f);
                PixelDraw.SetPx(tex, px, py, runeHi);
                if (i % 2 == 0)
                {
                    PixelDraw.SetPx(tex, px + 1, py, ringOuter);
                    PixelDraw.SetPx(tex, px - 1, py, ringOuter);
                    PixelDraw.SetPx(tex, px, py + 1, ringOuter);
                    PixelDraw.SetPx(tex, px, py - 1, ringOuter);
                }
            }

            // Central arcane lunar crescent emblem
            for (int y = 9; y <= 22; y++)
            {
                for (int x = 9; x <= 22; x++)
                {
                    float dx1 = (x + 0.5f) - cx;
                    float dy1 = (y + 0.5f) - cy;
                    float d1 = Mathf.Sqrt(dx1 * dx1 + dy1 * dy1);

                    float dx2 = (x + 0.5f) - (cx + 2.4f);
                    float dy2 = (y + 0.5f) - (cy + 1.0f);
                    float d2 = Mathf.Sqrt(dx2 * dx2 + dy2 * dy2);

                    if (d1 <= 5.4f && d2 >= 4.2f)
                    {
                        PixelDraw.SetPx(tex, x, y, runeHi);
                    }
                }
            }

            if (active)
            {
                // Blazing central star glint + radial solar-crimson glow
                PixelDraw.FillRect(tex, 18, 15, 3, 1, Color.white);
                PixelDraw.FillRect(tex, 19, 14, 1, 3, Color.white);
                PixelDraw.AddRadialGlow(tex, cx, cy, 15.5f, PixelDraw.Alpha(PixelDraw.Hex("#f59e0b"), 0.32f), 1.8f);
            }
            else
            {
                PixelDraw.SetPx(tex, 19, 16, runeHi);
            }

            Sprite sp = PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
            SpriteCache[key] = sp;
            return sp;
        }

        // =====================================================================
        // 4. SOLAR BEAM PROJECTILE (32x16, ppu=20, pivot=(0.5, 0.5))
        // =====================================================================
        public static Sprite GetSolarBeamSprite()
        {
            const string key = "solar_beam";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(32, 16, FilterMode.Point);

            Color outerRed = PixelDraw.Hex("#dc2626");
            Color midOrange = PixelDraw.Hex("#f97316");
            Color brightGold = PixelDraw.Hex("#fde047");
            Color coreWhite = Color.white;

            // Soft fiery wake
            PixelDraw.AddRadialGlow(tex, 21f, 8f, 9.5f, PixelDraw.Alpha(midOrange, 0.50f), 1.7f);

            // Tapered solar lance pointing right (+X)
            for (int x = 3; x <= 30; x++)
            {
                float t = (x - 3f) / 27f;
                // Widest near x=22, tapers cleanly to sharp spearhead at x=30 and tail at x=3
                float halfH = t < 0.72f
                    ? Mathf.Lerp(1.0f, 4.6f, t / 0.72f)
                    : Mathf.Lerp(4.6f, 0.5f, (t - 0.72f) / 0.28f);

                int y0 = Mathf.RoundToInt(8f - halfH);
                int y1 = Mathf.RoundToInt(8f + halfH);
                for (int y = y0; y <= y1; y++)
                {
                    float distCenter = Mathf.Abs((y + 0.5f) - 8f) / Mathf.Max(0.5f, halfH);
                    Color c;
                    if (distCenter < 0.30f && x >= 11 && x <= 29)
                        c = coreWhite;
                    else if (distCenter < 0.62f && x >= 7)
                        c = brightGold;
                    else if (distCenter < 0.85f)
                        c = midOrange;
                    else
                        c = PixelDraw.Alpha(outerRed, 0.88f);

                    PixelDraw.BlendPx(tex, x, y, c);
                }
            }

            // Crisp spearhead glint & trailing ember sparks
            PixelDraw.FillRect(tex, 28, 7, 3, 2, coreWhite);
            PixelDraw.SetPx(tex, 31, 8, brightGold);
            PixelDraw.SetPx(tex, 1, 7, midOrange);
            PixelDraw.SetPx(tex, 2, 10, brightGold);
            PixelDraw.SetPx(tex, 4, 4, outerRed);
            PixelDraw.SetPx(tex, 6, 12, midOrange);

            Sprite sp = PixelDraw.ToSprite(tex, 20f, new Vector2(0.5f, 0.5f));
            SpriteCache[key] = sp;
            return sp;
        }

        // =====================================================================
        // 5. SOLAR PILLAR TELEGRAPH (48x48, ppu=16, pivot=(0.5, 0.5))
        // =====================================================================
        public static Sprite GetSolarPillarTelegraphSprite()
        {
            const string key = "solar_pillar_telegraph";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(48, 48, FilterMode.Point);
            float cx = 24f;
            float cy = 24f;

            Color dangerFill = PixelDraw.Hex("#dc2626");
            Color rimOrange = PixelDraw.Hex("#f97316");
            Color rimGold = PixelDraw.Hex("#fde047");

            // Translucent crimson-amber danger interior
            for (int y = 0; y < 48; y++)
            {
                float dy = (y + 0.5f) - cy;
                for (int x = 0; x < 48; x++)
                {
                    float dx = (x + 0.5f) - cx;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d <= 21.0f)
                    {
                        float norm = d / 21.0f;
                        float a = 0.14f + 0.22f * norm * norm;
                        Color c = Color.Lerp(dangerFill, rimOrange, norm * 0.55f);
                        PixelDraw.SetPx(tex, x, y, PixelDraw.Alpha(c, a));
                    }
                }
            }

            // Crisp outer warning rings
            DrawRing(tex, cx, cy, 21.5f, 1.2f, PixelDraw.Alpha(dangerFill, 0.85f), true);
            DrawRing(tex, cx, cy, 20.0f, 1.3f, PixelDraw.Alpha(rimGold, 0.95f), true);

            // Dashed inner warning ring (16 segments)
            for (int y = 0; y < 48; y++)
            {
                float dy = (y + 0.5f) - cy;
                for (int x = 0; x < 48; x++)
                {
                    float dx = (x + 0.5f) - cx;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (Mathf.Abs(d - 14.0f) <= 0.85f)
                    {
                        float ang = Mathf.Atan2(dy, dx);
                        if (ang < 0f) ang += Mathf.PI * 2f;
                        int seg = Mathf.FloorToInt((ang / (Mathf.PI * 2f)) * 32f);
                        if ((seg & 1) == 0)
                        {
                            PixelDraw.BlendPx(tex, x, y, PixelDraw.Alpha(rimGold, 0.80f));
                        }
                    }
                }
            }

            // 8 solar warning spikes around perimeter
            for (int i = 0; i < 8; i++)
            {
                float ang = i * (Mathf.PI * 0.25f);
                int x0 = Mathf.RoundToInt(cx + Mathf.Cos(ang) * 16.5f);
                int y0 = Mathf.RoundToInt(cy + Mathf.Sin(ang) * 16.5f);
                int x1 = Mathf.RoundToInt(cx + Mathf.Cos(ang) * 23.0f);
                int y1 = Mathf.RoundToInt(cy + Mathf.Sin(ang) * 23.0f);
                PixelDraw.DrawLine(tex, x0, y0, x1, y1, rimGold, 1, true);
            }

            // Central sunburst target cross
            PixelDraw.FillRect(tex, 23, 18, 2, 12, PixelDraw.Alpha(rimGold, 0.85f));
            PixelDraw.FillRect(tex, 18, 23, 12, 2, PixelDraw.Alpha(rimGold, 0.85f));
            PixelDraw.FillCircle(tex, cx, cy, 2.8f, rimOrange);
            PixelDraw.FillCircle(tex, cx, cy, 1.5f, Color.white);

            Sprite sp = PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
            SpriteCache[key] = sp;
            return sp;
        }

        // =====================================================================
        // 7. GOLDEN ARROW POINTER (24x24, ppu=24, pivot=(0.5, 0.5), points +X)
        // =====================================================================
        public static Sprite GetArrowPointerSprite()
        {
            const string key = "arrow_pointer_right";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(24, 24, FilterMode.Point);

            Color goldDark = PixelDraw.Hex("#b45309");
            Color goldMid = PixelDraw.Hex("#f59e0b");
            Color goldHi = PixelDraw.Hex("#fef08a");
            Color rubyCol = PixelDraw.Hex("#e11d48");

            // Ornate notched shaft (x=3..12, y=9..14)
            PixelDraw.FillRect(tex, 4, 9, 9, 6, goldMid);
            PixelDraw.FillRect(tex, 4, 9, 9, 2, goldDark);
            PixelDraw.FillRect(tex, 4, 13, 9, 2, goldHi);
            // Swallow-tail notch on left
            PixelDraw.FillRect(tex, 2, 13, 2, 2, goldHi);
            PixelDraw.FillRect(tex, 2, 9, 2, 2, goldDark);

            // Bold gothic arrowhead pointing right (+X) from x=11 to tip x=21
            for (int dx = 0; dx <= 10; dx++)
            {
                int x = 11 + dx;
                int half = Mathf.Max(0, 7 - Mathf.FloorToInt(dx * 0.72f));
                int yBot = 11 - half;
                int yTop = 12 + half;
                for (int y = yBot; y <= yTop; y++)
                {
                    Color c;
                    if (y >= 12 + Mathf.Max(0, half - 1))
                        c = goldHi;
                    else if (y <= 11 - Mathf.Max(0, half - 1))
                        c = goldDark;
                    else
                        c = goldMid;
                    PixelDraw.SetPx(tex, x, y, c);
                }
            }
            // Bright specular ridge along upper arrowhead
            PixelDraw.DrawLine(tex, 12, 17, 20, 12, Color.white);
            PixelDraw.SetPx(tex, 21, 11, goldHi);
            PixelDraw.SetPx(tex, 21, 12, Color.white);

            // Inset crimson ruby gem at center
            PixelDraw.FillRect(tex, 11, 11, 3, 2, rubyCol);
            PixelDraw.SetPx(tex, 12, 12, PixelDraw.Hex("#fda4af"));

            PixelDraw.AddPixelOutline(tex, OutlineCol, 0);
            PixelDraw.AddRadialGlow(tex, 19f, 12f, 5.5f, PixelDraw.Alpha(goldHi, 0.35f), 2.0f);

            Sprite sp = PixelDraw.ToSprite(tex, 24f, new Vector2(0.5f, 0.5f));
            SpriteCache[key] = sp;
            return sp;
        }
    }
}
