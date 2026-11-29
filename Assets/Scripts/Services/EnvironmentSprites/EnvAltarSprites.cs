using System.Collections.Generic;
using UnityEngine;
using static CrimsonCampus.EnvSpriteShared;

namespace CrimsonCampus
{
    /// <summary>Altar base and sigil.</summary>
    internal static class EnvAltarSprites
    {
        // =====================================================================
        // 12. ORNATE OCTAGONAL ALTAR STONE DAIS (144x144, ppu=18)
        // =====================================================================
        public static Sprite GetAltarBaseSprite()
        {
            const string key = "env_altar_base_144";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            const int S = 144;
            Texture2D tex = PixelDraw.CreateBlank(S, S);
            float cx = S * 0.5f;
            float cy = S * 0.5f;

            Color shadow = new Color(0.02f, 0.01f, 0.05f, 0.52f);
            Color stepOuterDark = PixelDraw.Hex("#20182e");
            Color stepOuterMid = PixelDraw.Hex("#332847");
            Color stepOuterLit = PixelDraw.Hex("#554670");
            Color stepInnerMid = PixelDraw.Hex("#271d38");
            Color stepInnerLit = PixelDraw.Hex("#473961");
            Color floorObsidian = PixelDraw.Hex("#181024");
            Color floorSlate = PixelDraw.Hex("#231833");
            Color crimsonVein = PixelDraw.Hex("#be123c");
            Color crimsonGlow = PixelDraw.Hex("#fb7185");

            for (int y = 0; y < S; y++)
            {
                float dy = (y + 0.5f) - cy;
                for (int x = 0; x < S; x++)
                {
                    float dx = (x + 0.5f) - cx;
                    float ax = Mathf.Abs(dx);
                    float ay = Mathf.Abs(dy);
                    // Octagonal distance metric
                    float octDist = Mathf.Max(Mathf.Max(ax, ay), (ax + ay) * 0.70710678f);

                    if (octDist > 69f) continue;

                    if (octDist > 64.5f)
                    {
                        // Outer soft ambient shadow around dais
                        float a = Mathf.Clamp01((69f - octDist) / 4.5f);
                        tex.SetPixel(x, y, PixelDraw.Alpha(shadow, shadow.a * a));
                        continue;
                    }

                    bool topLeft = (dy - dx) > 0f;
                    float angle = Mathf.Atan2(dy, dx);
                    float sector = Mathf.Abs(Mathf.Sin(angle * 4f));

                    if (octDist > 56f)
                    {
                        // Outer stone step tier
                        Color c = stepOuterMid;
                        if (octDist > 63.2f) c = OutlineDark;
                        else if (octDist > 61.5f) c = topLeft ? stepOuterLit : stepOuterDark;
                        else if (sector < 0.045f) c = OutlineDark; // 8 radial masonry joints
                        else if (PixelDraw.Hash01(x / 2, y / 2, 1001) > 0.85f) c = stepOuterDark;
                        tex.SetPixel(x, y, c);
                    }
                    else if (octDist > 48f)
                    {
                        // Inner elevated stone step tier
                        Color c = stepInnerMid;
                        if (octDist > 54.8f) c = OutlineDark;
                        else if (octDist > 53.2f) c = topLeft ? stepInnerLit : OutlineDark;
                        else if (sector < 0.055f) c = OutlineDark;
                        tex.SetPixel(x, y, c);
                    }
                    else
                    {
                        // Sanctuary obsidian floor with carved radial flagstones
                        bool checker = ((Mathf.FloorToInt((x - cx) / 12f) + Mathf.FloorToInt((y - cy) / 12f)) & 1) == 0;
                        Color c = checker ? floorObsidian : floorSlate;
                        if (octDist > 46.5f) c = OutlineDark;
                        else if (Mathf.Abs(octDist - 45.2f) < 0.9f) c = crimsonVein;
                        else if (sector < 0.038f && octDist > 16f)
                        {
                            // Glowing crimson rune inlay cracks radiating to the 8 corners
                            c = (octDist > 34f) ? crimsonGlow : crimsonVein;
                        }
                        tex.SetPixel(x, y, c);
                    }
                }
            }

            // 8 decorative crimson corner medallions at the octagonal vertices
            for (int k = 0; k < 8; k++)
            {
                float a = k * (Mathf.PI / 4f) + (Mathf.PI / 8f);
                float mx = cx + Mathf.Cos(a) * 52f;
                float my = cy + Mathf.Sin(a) * 52f;
                PixelDraw.FillCircle(tex, mx, my, 3.2f, OutlineDark);
                PixelDraw.FillCircle(tex, mx, my, 2.1f, crimsonVein);
                PixelDraw.SetPx(tex, Mathf.RoundToInt(mx), Mathf.RoundToInt(my), crimsonGlow);
            }

            Sprite sp = PixelDraw.ToSprite(tex, 18f, new Vector2(0.5f, 0.5f));
            SpriteCache[key] = sp;
            return sp;
        }

        // =====================================================================
        // 13. HIGH-DETAIL GLOWING ALTAR PENTAGRAM SIGIL (144x144, ppu=18)
        // =====================================================================
        public static Sprite GetAltarSigilSprite(bool isRitual = false)
        {
            string key = isRitual ? "env_altar_sigil_ritual" : "env_altar_sigil_idle";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            const int S = 144;
            Texture2D tex = PixelDraw.CreateBlank(S, S);
            float cx = S * 0.5f;
            float cy = S * 0.5f;
            float rOuter = 61f;
            float rMid = 52f;
            float rInner = 21f;

            Color mainCol = isRitual ? PixelDraw.Hex("#ff2a6d") : PixelDraw.Hex("#e11d48");
            Color accentCol = isRitual ? PixelDraw.Hex("#fde047") : PixelDraw.Hex("#fda4af");
            Color coreCol = isRitual ? Color.white : PixelDraw.Hex("#ffe4e6");
            Color glowCol = isRitual ? new Color(1f, 0.65f, 0.25f, 0.28f) : new Color(0.92f, 0.15f, 0.35f, 0.18f);

            // Soft arcane interior radiance
            PixelDraw.AddRadialGlow(tex, cx, cy, rOuter + 5f, glowCol, 1.8f);

            // Concentric rune circles
            for (int y = 0; y < S; y++)
            {
                float dy = (y + 0.5f) - cy;
                for (int x = 0; x < S; x++)
                {
                    float dx = (x + 0.5f) - cx;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (Mathf.Abs(d - rOuter) < 1.6f)
                        tex.SetPixel(x, y, mainCol);
                    else if (Mathf.Abs(d - (rOuter - 2.2f)) < 0.9f)
                        PixelDraw.BlendPx(tex, x, y, PixelDraw.Alpha(accentCol, 0.85f));
                    else if (Mathf.Abs(d - rMid) < 1.4f)
                        tex.SetPixel(x, y, accentCol);
                    else if (Mathf.Abs(d - rInner) < 1.1f)
                        PixelDraw.BlendPx(tex, x, y, PixelDraw.Alpha(mainCol, 0.85f));
                }
            }

            // 24 radial gothic rune-ticks & arcane dots between outer & mid rings
            for (int i = 0; i < 24; i++)
            {
                float a = i * (Mathf.PI * 2f / 24f);
                int x0 = Mathf.RoundToInt(cx + Mathf.Cos(a) * (rMid + 2f));
                int y0 = Mathf.RoundToInt(cy + Mathf.Sin(a) * (rMid + 2f));
                int x1 = Mathf.RoundToInt(cx + Mathf.Cos(a) * (rOuter - 2.5f));
                int y1 = Mathf.RoundToInt(cy + Mathf.Sin(a) * (rOuter - 2.5f));
                PixelDraw.DrawLine(tex, x0, y0, x1, y1, (i % 2 == 0) ? accentCol : mainCol, 1);

                // Small glyph dot mid-arc
                float aDot = a + (Mathf.PI / 24f);
                int dx = Mathf.RoundToInt(cx + Mathf.Cos(aDot) * ((rMid + rOuter) * 0.5f));
                int dy = Mathf.RoundToInt(cy + Mathf.Sin(aDot) * ((rMid + rOuter) * 0.5f));
                PixelDraw.FillRect(tex, dx, dy, 2, 2, coreCol);
            }

            // Sharp 5-pointed pentagram star with glowing outer stroke + bright inner core
            Vector2[] pts = new Vector2[5];
            for (int i = 0; i < 5; i++)
            {
                float a = Mathf.PI * 0.5f + i * (Mathf.PI * 2f / 5f);
                pts[i] = new Vector2(cx + Mathf.Cos(a) * rMid, cy + Mathf.Sin(a) * rMid);
            }
            for (int i = 0; i < 5; i++)
            {
                Vector2 pA = pts[i];
                Vector2 pB = pts[(i + 2) % 5];
                PixelDraw.DrawLine(tex, Mathf.RoundToInt(pA.x), Mathf.RoundToInt(pA.y),
                    Mathf.RoundToInt(pB.x), Mathf.RoundToInt(pB.y), PixelDraw.Alpha(mainCol, 0.55f), 5, true);
                PixelDraw.DrawLine(tex, Mathf.RoundToInt(pA.x), Mathf.RoundToInt(pA.y),
                    Mathf.RoundToInt(pB.x), Mathf.RoundToInt(pB.y), mainCol, 3);
                PixelDraw.DrawLine(tex, Mathf.RoundToInt(pA.x), Mathf.RoundToInt(pA.y),
                    Mathf.RoundToInt(pB.x), Mathf.RoundToInt(pB.y), isRitual ? coreCol : accentCol, 1);
            }

            // Star-point luminous nodes
            for (int i = 0; i < 5; i++)
            {
                PixelDraw.AddRadialGlow(tex, pts[i].x, pts[i].y, 7f, PixelDraw.Alpha(accentCol, 0.55f), 2f);
                PixelDraw.FillCircle(tex, pts[i].x, pts[i].y, 2.8f, accentCol);
                PixelDraw.FillCircle(tex, pts[i].x, pts[i].y, 1.3f, coreCol);
            }

            // Ornate inner crimson rose core
            PixelDraw.AddRadialGlow(tex, cx, cy, 18f, PixelDraw.Alpha(isRitual ? accentCol : mainCol, 0.45f), 1.8f);
            for (int p = 0; p < 6; p++)
            {
                float a = p * (Mathf.PI / 3f);
                PixelDraw.FillCircle(tex, cx + Mathf.Cos(a) * 6.5f, cy + Mathf.Sin(a) * 6.5f, 4.2f, mainCol);
                PixelDraw.FillCircle(tex, cx + Mathf.Cos(a) * 5.2f, cy + Mathf.Sin(a) * 5.2f, 2.4f, accentCol);
            }
            PixelDraw.FillCircle(tex, cx, cy, 4.5f, accentCol);
            PixelDraw.DrawHeart7x6(tex, Mathf.RoundToInt(cx) - 3, Mathf.RoundToInt(cy) - 3, mainCol, PixelDraw.Hex("#881337"), coreCol);

            Sprite sp = PixelDraw.ToSprite(tex, 18f, new Vector2(0.5f, 0.5f));
            SpriteCache[key] = sp;
            return sp;
        }
    }
}
