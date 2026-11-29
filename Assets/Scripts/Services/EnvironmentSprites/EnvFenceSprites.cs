using System.Collections.Generic;
using UnityEngine;
using static CrimsonCampus.EnvSpriteShared;

namespace CrimsonCampus
{
    /// <summary>Fences, pillar and campus gate.</summary>
    internal static class EnvFenceSprites
    {
        // =====================================================================
        // 4. GOTHIC WROUGHT-IRON FENCE (32x24 horiz / 16x32 vert, ppu=16)
        // =====================================================================
        public static Sprite GetFenceSegmentSprite(bool horizontal)
        {
            string key = horizontal ? "env_fence_h" : "env_fence_v";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            int w = horizontal ? 32 : 16;
            int h = horizontal ? 24 : 32;
            Texture2D tex = PixelDraw.CreateBlank(w, h, FilterMode.Point, TextureWrapMode.Repeat);

            Color plinthDark = PixelDraw.Hex("#261e35");
            Color plinthMid = PixelDraw.Hex("#3d3252");
            Color plinthLit = PixelDraw.Hex("#62547d");
            Color ironDark = PixelDraw.Hex("#120a1c");
            Color ironMid = PixelDraw.Hex("#251a36");
            Color ironHighlight = PixelDraw.Hex("#5a4d75");
            Color goldTip = PixelDraw.Hex("#a78bfa");

            if (horizontal)
            {
                // Ground shadow
                PixelDraw.FillRect(tex, 0, 0, w, 2, ShadowSoft);
                // Carved stone plinth base
                PixelDraw.FillRect(tex, 0, 2, w, 5, plinthMid);
                PixelDraw.FillRect(tex, 0, 2, w, 1, OutlineDark);
                PixelDraw.FillRect(tex, 0, 3, w, 1, plinthDark);
                PixelDraw.FillRect(tex, 0, 6, w, 1, plinthLit);
                for (int x = 0; x < w; x += 16)
                    PixelDraw.FillRect(tex, x, 2, 1, 5, OutlineDark);

                // Lower & upper horizontal wrought-iron rails
                PixelDraw.FillRect(tex, 0, 8, w, 2, ironDark);
                PixelDraw.FillRect(tex, 0, 9, w, 1, ironHighlight);
                PixelDraw.FillRect(tex, 0, 17, w, 2, ironDark);
                PixelDraw.FillRect(tex, 0, 18, w, 1, ironHighlight);

                // Vertical spear pickets every 8px (x = 4, 12, 20, 28)
                for (int x = 4; x < w; x += 8)
                {
                    PixelDraw.FillRect(tex, x - 1, 7, 2, 13, ironDark);
                    PixelDraw.FillRect(tex, x - 1, 7, 1, 13, ironMid);
                    // Gothic spear finial
                    PixelDraw.FillRect(tex, x - 2, 19, 4, 2, ironDark);
                    PixelDraw.SetPx(tex, x - 1, 20, ironHighlight);
                    PixelDraw.FillRect(tex, x - 1, 21, 2, 2, ironMid);
                    PixelDraw.SetPx(tex, x - 1, 22, goldTip);
                    PixelDraw.SetPx(tex, x, 23, goldTip);
                }

                // Decorative gothic scrollwork diamond rings between pickets
                for (int x = 0; x < w; x += 8)
                {
                    SetPxWrap(tex, x, 13, ironHighlight);
                    SetPxWrap(tex, x - 1, 12, ironDark);
                    SetPxWrap(tex, x + 1, 12, ironDark);
                    SetPxWrap(tex, x - 1, 14, ironDark);
                    SetPxWrap(tex, x + 1, 14, ironDark);
                    SetPxWrap(tex, x, 11, ironMid);
                    SetPxWrap(tex, x, 15, ironMid);
                }
            }
            else
            {
                // Side-wall vertical stone kerb + wrought-iron railing
                PixelDraw.FillRect(tex, 10, 0, 4, h, ShadowSoft);
                PixelDraw.FillRect(tex, 3, 0, 7, h, plinthMid);
                PixelDraw.FillRect(tex, 3, 0, 1, h, OutlineDark);
                PixelDraw.FillRect(tex, 4, 0, 1, h, plinthLit);
                PixelDraw.FillRect(tex, 8, 0, 1, h, plinthDark);
                PixelDraw.FillRect(tex, 9, 0, 1, h, OutlineDark);

                // Vertical iron rail running along top of stone plinth
                PixelDraw.FillRect(tex, 5, 0, 3, h, ironDark);
                PixelDraw.FillRect(tex, 5, 0, 1, h, ironHighlight);

                // Stone joints & repeating spear finials along vertical fence
                for (int y = 0; y < h; y += 8)
                {
                    PixelDraw.FillRect(tex, 3, y, 7, 1, OutlineDark);
                    // Finial posts
                    PixelDraw.FillRect(tex, 4, y + 3, 5, 3, ironDark);
                    PixelDraw.FillRect(tex, 5, y + 4, 2, 2, ironMid);
                    PixelDraw.SetPx(tex, 5, y + 5, goldTip);
                    PixelDraw.SetPx(tex, 6, y + 6, ironHighlight);
                }
            }

            Sprite sp = PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
            SpriteCache[key] = sp;
            return sp;
        }

        // =====================================================================
        // 5. CARVED GOTHIC FENCE PILLAR WITH GLOWING ORB (24x38, ppu=16)
        // =====================================================================
        public static Sprite GetFencePillarSprite()
        {
            const string key = "env_fence_pillar";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(24, 38);
            DrawSoftOvalShadow(tex, 12f, 4f, 9f, 3.2f, 0.42f);

            Color stoneDark = PixelDraw.Hex("#261f36");
            Color stoneMid = PixelDraw.Hex("#3f3554");
            Color stoneLit = PixelDraw.Hex("#675a82");
            Color stoneCap = PixelDraw.Hex("#8476a3");
            Color ironDark = PixelDraw.Hex("#181024");
            Color orbOuter = PixelDraw.Hex("#be123c");
            Color orbMid = PixelDraw.Hex("#fb7185");
            Color orbCore = PixelDraw.Hex("#fff1f2");

            // Stepped base plinth
            PixelDraw.FillRect(tex, 4, 4, 16, 4, stoneMid);
            PixelDraw.FillRect(tex, 4, 4, 16, 1, stoneDark);
            PixelDraw.FillRect(tex, 4, 7, 16, 1, stoneLit);
            PixelDraw.FillRect(tex, 5, 8, 14, 2, stoneDark);

            // Carved fluted shaft
            PixelDraw.FillRect(tex, 6, 10, 12, 14, stoneMid);
            PixelDraw.FillRect(tex, 6, 10, 2, 14, stoneLit);
            PixelDraw.FillRect(tex, 16, 10, 2, 14, stoneDark);
            // Recessed gothic arch panel on front
            PixelDraw.FillRect(tex, 9, 12, 6, 10, stoneDark);
            PixelDraw.FillRect(tex, 10, 13, 4, 8, PixelDraw.Hex("#312744"));
            PixelDraw.SetPx(tex, 11, 20, stoneLit);
            PixelDraw.SetPx(tex, 12, 20, stoneLit);

            // Flared capital
            PixelDraw.FillRect(tex, 4, 24, 16, 3, stoneMid);
            PixelDraw.FillRect(tex, 4, 26, 16, 1, stoneCap);
            PixelDraw.FillRect(tex, 5, 24, 14, 1, stoneDark);

            // Wrought-iron cradle
            PixelDraw.FillRect(tex, 8, 27, 8, 2, ironDark);
            PixelDraw.SetPx(tex, 7, 29, ironDark);
            PixelDraw.SetPx(tex, 16, 29, ironDark);

            // Glowing crimson-moonstone orb
            PixelDraw.FillCircle(tex, 12f, 32f, 4.0f, orbOuter);
            PixelDraw.FillCircle(tex, 11.5f, 32.5f, 2.7f, orbMid);
            PixelDraw.FillCircle(tex, 11f, 33.2f, 1.3f, orbCore);

            PixelDraw.AddPixelOutline(tex, OutlineDark, 5);

            // Soft crimson aura halo added after outline
            PixelDraw.AddRadialGlow(tex, 12f, 32f, 8.5f, new Color(0.96f, 0.25f, 0.45f, 0.34f), 2.1f);

            Sprite sp = PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.12f));
            SpriteCache[key] = sp;
            return sp;
        }

        // =====================================================================
        // 6. GRAND GOTHIC CAMPUS ENTRANCE GATE (96x56, ppu=16)
        // =====================================================================
        public static Sprite GetCampusGateSprite()
        {
            const string key = "env_campus_gate";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(96, 56);

            Color stoneDark = PixelDraw.Hex("#261e36");
            Color stoneMid = PixelDraw.Hex("#3e3354");
            Color stoneLit = PixelDraw.Hex("#665882");
            Color stoneCap = PixelDraw.Hex("#8778a6");
            Color ironDark = PixelDraw.Hex("#130b1f");
            Color ironMid = PixelDraw.Hex("#2b1f40");
            Color ironLit = PixelDraw.Hex("#5c4e78");
            Color crimson = PixelDraw.Hex("#be123c");
            Color roseGold = PixelDraw.Hex("#fbbf24");
            Color lanternGlow = PixelDraw.Hex("#fde68a");
            Color lanternCore = PixelDraw.Hex("#fffbeb");

            // Shadows under left & right grand piers
            DrawSoftOvalShadow(tex, 13f, 5f, 11f, 3.8f, 0.45f);
            DrawSoftOvalShadow(tex, 83f, 5f, 11f, 3.8f, 0.45f);

            // Twin stone piers (left x=6..20, right x=76..90)
            int[] pierXs = { 6, 76 };
            foreach (int px in pierXs)
            {
                // Stepped base
                PixelDraw.FillRect(tex, px - 1, 5, 16, 4, stoneMid);
                PixelDraw.FillRect(tex, px - 1, 8, 16, 1, stoneLit);
                PixelDraw.FillRect(tex, px - 1, 5, 16, 1, stoneDark);

                // Pier shaft with stone masonry courses
                PixelDraw.FillRect(tex, px, 9, 14, 26, stoneMid);
                PixelDraw.FillRect(tex, px, 9, 2, 26, stoneLit);
                PixelDraw.FillRect(tex, px + 12, 9, 2, 26, stoneDark);
                for (int sy = 14; sy < 34; sy += 6)
                    PixelDraw.FillRect(tex, px, sy, 14, 1, stoneDark);

                // Recessed crimson crest panel
                PixelDraw.FillRect(tex, px + 4, 15, 6, 12, stoneDark);
                PixelDraw.FillRect(tex, px + 5, 16, 4, 10, PixelDraw.Hex("#302545"));
                PixelDraw.FillRect(tex, px + 6, 19, 2, 4, crimson);

                // Ornate capital & pointed stone finial
                PixelDraw.FillRect(tex, px - 2, 35, 18, 3, stoneMid);
                PixelDraw.FillRect(tex, px - 2, 37, 18, 1, stoneCap);
                PixelDraw.FillRect(tex, px + 2, 38, 10, 3, stoneMid);
                PixelDraw.FillRect(tex, px + 4, 41, 6, 3, stoneLit);
                FillTriangle(tex, px + 3, 44, px + 11, 44, px + 7, 51, stoneLit);
                FillTriangle(tex, px + 7, 44, px + 11, 44, px + 7, 51, stoneDark);
            }

            // Sweeping gothic wrought-iron arch connecting piers
            for (int x = 18; x <= 78; x++)
            {
                float t = (x - 48f) / 30f; // -1..1
                float archY = 47f - t * t * 11f;
                int yOuter = Mathf.RoundToInt(archY);
                int yInner = yOuter - 6;

                // Outer & inner arch iron ribs
                PixelDraw.FillRect(tex, x, yOuter - 1, 1, 3, ironDark);
                PixelDraw.SetPx(tex, x, yOuter + 1, ironLit);
                PixelDraw.FillRect(tex, x, yInner, 1, 2, ironDark);
                PixelDraw.SetPx(tex, x, yInner + 1, ironMid);

                // Vertical decorative bars & spear cresting
                if ((x - 18) % 5 == 0)
                {
                    PixelDraw.FillRect(tex, x, yInner, 1, yOuter - yInner + 1, ironMid);
                    PixelDraw.FillRect(tex, x, yOuter + 2, 1, 3, ironDark);
                    PixelDraw.SetPx(tex, x, yOuter + 5, ironLit);
                }
                else if ((x - 18) % 5 == 2 || (x - 18) % 5 == 3)
                {
                    // Scrollwork wave inside arch band
                    int sy = (yInner + yOuter) / 2 + (((x - 18) % 5 == 2) ? 1 : -1);
                    PixelDraw.SetPx(tex, x, sy, ironLit);
                }
            }

            // Central gothic crest & crescent-rose emblem at arch apex (48, 45)
            PixelDraw.FillCircle(tex, 48f, 45f, 6.5f, ironDark);
            PixelDraw.FillCircle(tex, 48f, 45f, 5.2f, ironMid);
            PixelDraw.FillCircle(tex, 48f, 45f, 3.8f, crimson);
            // Tiny golden crescent moon emblem
            PixelDraw.FillCircle(tex, 47.5f, 45f, 2.3f, roseGold);
            PixelDraw.FillCircle(tex, 48.8f, 45.4f, 2.0f, crimson);
            // Apex spire
            PixelDraw.FillRect(tex, 47, 51, 2, 4, ironDark);
            PixelDraw.SetPx(tex, 48, 54, roseGold);

            // Partially open wrought-iron gate leaves tucked neatly beside each pier
            for (int side = 0; side < 2; side++)
            {
                int gx0 = side == 0 ? 20 : 69;
                PixelDraw.FillRect(tex, gx0, 12, 7, 2, ironDark);
                PixelDraw.FillRect(tex, gx0, 26, 7, 2, ironDark);
                for (int dx = 1; dx <= 6; dx += 2)
                {
                    PixelDraw.FillRect(tex, gx0 + dx, 10, 1, 20, ironMid);
                    PixelDraw.SetPx(tex, gx0 + dx, 30, ironLit);
                }
            }

            // Twin glowing hanging lanterns on inner brackets of the stone piers
            int[] lanternXs = { 23, 73 };
            foreach (int lx in lanternXs)
            {
                int dir = lx < 48 ? -1 : 1;
                // Curved iron bracket from pier to lantern
                PixelDraw.DrawLine(tex, lx + dir * 3, 33, lx, 33, ironDark, 2);
                PixelDraw.DrawLine(tex, lx + dir * 3, 29, lx + dir, 33, ironMid, 1);
                // Lantern cap & housing
                PixelDraw.FillRect(tex, lx - 2, 31, 5, 2, ironDark);
                PixelDraw.FillRect(tex, lx - 2, 25, 5, 6, lanternGlow);
                PixelDraw.FillRect(tex, lx - 1, 26, 3, 4, lanternCore);
                PixelDraw.FillRect(tex, lx - 2, 24, 5, 1, ironDark);
                PixelDraw.SetPx(tex, lx, 23, ironDark);
            }

            PixelDraw.AddPixelOutline(tex, OutlineDark, 6);

            // Soft golden radial lantern glows after outline
            foreach (int lx in lanternXs)
                PixelDraw.AddRadialGlow(tex, lx, 28f, 10f, new Color(1f, 0.80f, 0.38f, 0.36f), 2.0f);
            PixelDraw.AddRadialGlow(tex, 48f, 45f, 9f, new Color(0.95f, 0.22f, 0.42f, 0.25f), 2.0f);

            Sprite sp = PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.12f));
            SpriteCache[key] = sp;
            return sp;
        }

    }
}
