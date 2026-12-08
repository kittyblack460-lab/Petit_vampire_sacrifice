using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Procedural pixel-art sprite library for Morgana's Eclipse Anchor duel:
    /// radiant Anchor Relics, rune capture rings, beacons, hostile projectiles,
    /// gothic arena pillars, floor mandala, and the sealed Altar Eclipse Cage.
    /// All sprites are cached on first request (zero per-frame allocations).
    /// </summary>
    internal static class MorganaAnchorSprites
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>(64);
        private static readonly Dictionary<ulong, Sprite> AnchorOrbCache = new Dictionary<ulong, Sprite>(16);

        private static Sprite _pointerArrowCache;
        private static Sprite _beadCache;
        private static Sprite _beamPillarCache;

        private static bool _paletteReady;
        private static Color _outline, _goldDark, _goldMid, _goldBright, _ivoryCore, _cyanPrism, _amethystDark, _amethystMid;

        private static void EnsurePalette()
        {
            if (_paletteReady) return;
            _outline = PixelDraw.Hex("#09040e");
            _goldDark = PixelDraw.Hex("#b45309");
            _goldMid = PixelDraw.Hex("#f2cc72");
            _goldBright = PixelDraw.Hex("#fef08a");
            _ivoryCore = PixelDraw.Hex("#fffbeb");
            _cyanPrism = PixelDraw.Hex("#67e8f9");
            _amethystDark = PixelDraw.Hex("#2e1065");
            _amethystMid = PixelDraw.Hex("#7c3aed");
            _paletteReady = true;
        }

        public static Sprite GetAnchorOrbSprite(int frame, Color primary, Color accent)
        {
            int f = frame & 3;
            ulong key = PackOrbKey(f, primary, accent);
            if (AnchorOrbCache.TryGetValue(key, out Sprite cached) && cached != null) return cached;
            EnsurePalette();
            Sprite sprite = BuildAnchorOrb(f, primary, accent);
            AnchorOrbCache[key] = sprite;
            return sprite;
        }

        public static Sprite GetAnchorRuneRingSprite(string themeKey, Color primary, Color accent)
        {
            string key = "rune_ring:" + (themeKey ?? "default");
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;
            EnsurePalette();
            return Cache[key] = BuildAnchorRuneRing(primary, accent);
        }

        public static Sprite GetAnchorPointerArrowSprite()
        {
            if (_pointerArrowCache != null) return _pointerArrowCache;
            EnsurePalette();
            return Cache["pointer_arrow"] = _pointerArrowCache = BuildPointerArrow();
        }

        public static Sprite GetAnchorBeadSprite()
        {
            if (_beadCache != null) return _beadCache;
            EnsurePalette();
            return Cache["anchor_bead"] = _beadCache = BuildAnchorBead();
        }

        public static Sprite GetAnchorBeamPillarSprite()
        {
            if (_beamPillarCache != null) return _beamPillarCache;
            EnsurePalette();
            return Cache["anchor_beam_pillar"] = _beamPillarCache = BuildAnchorBeamPillar();
        }

        public static Sprite GetShieldCrystalSprite(string themeKey, Color primary, Color accent)
        {
            string key = "shield_crystal:" + (themeKey ?? "default");
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;
            EnsurePalette();
            return Cache[key] = BuildShieldCrystal(primary, accent);
        }

        public static Sprite GetHostileOrbSprite(string themeKey, Color core, Color rim)
        {
            string key = "hostile_orb:" + (themeKey ?? "default");
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;
            EnsurePalette();
            return Cache[key] = BuildHostileOrb(core, rim);
        }

        public static Sprite GetHostileLanceSprite(string themeKey, Color core, Color rim)
        {
            string key = "hostile_lance:" + (themeKey ?? "default");
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;
            EnsurePalette();
            return Cache[key] = BuildHostileLance(core, rim);
        }

        public static Sprite GetArenaPillarSprite(string themeKey, Color primary, Color accent)
        {
            string key = "arena_pillar:" + (themeKey ?? "default");
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;
            EnsurePalette();
            return Cache[key] = BuildArenaPillar(primary, accent);
        }

        public static Sprite GetArenaMandalaSprite(string themeKey, Color primary, Color secondary)
        {
            string key = "arena_mandala:" + (themeKey ?? "default");
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;
            EnsurePalette();
            return Cache[key] = BuildArenaMandala(primary, secondary);
        }

        public static Sprite GetAltarEclipseCageSprite(string themeKey, Color primary, Color accent)
        {
            string key = "altar_cage:" + (themeKey ?? "default");
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;
            EnsurePalette();
            return Cache[key] = BuildAltarEclipseCage(primary, accent);
        }

        private static ulong PackOrbKey(int f, Color primary, Color accent)
        {
            Color32 p = primary;
            Color32 a = accent;
            return (ulong)(uint)(f & 3)
                 | ((ulong)p.r << 4) | ((ulong)p.g << 12) | ((ulong)p.b << 20)
                 | ((ulong)a.r << 28) | ((ulong)a.g << 36) | ((ulong)a.b << 44);
        }

        private static Sprite BuildAnchorOrb(int f, Color primary, Color accent)
        {
            Texture2D tex = PixelDraw.CreateBlank(40, 48, FilterMode.Point);
            Color cageViolet = PixelDraw.Tint(_amethystMid, primary, 0.35f);
            Color cageDark = PixelDraw.Tint(_amethystDark, PixelDraw.Shade(primary, 0.45f), 0.35f);
            Color cageGold = PixelDraw.Tint(_goldMid, accent, 0.25f);
            Color amberRim = PixelDraw.Hex("#f59e0b");
            Color radiantGold = PixelDraw.Hex("#fde047");

            int bob = f == 1 ? 1 : (f == 3 ? -1 : 0);
            float cx = 19.5f;
            float cy = 24.5f + bob;
            int icy = Mathf.RoundToInt(cy);

            // Soft golden-amethyst ground reflection beneath floating relic
            PixelDraw.FillEllipse(tex, cx, 6.5f, 9.0f, 2.5f, PixelDraw.Alpha(cageViolet, 0.28f), true);
            PixelDraw.FillEllipse(tex, cx, 6.5f, 5.5f, 1.5f, PixelDraw.Alpha(_goldBright, 0.36f), true);

            // Top and bottom gothic astrolabe finial spires
            PixelDraw.FillRect(tex, 18, icy + 11, 3, 4, cageDark);
            PixelDraw.FillRect(tex, 19, icy + 12, 1, 5, cageGold);
            PixelDraw.SetPx(tex, 19, icy + 17, _goldBright);
            PixelDraw.FillRect(tex, 18, icy - 15, 3, 4, cageDark);
            PixelDraw.FillRect(tex, 19, icy - 17, 1, 5, cageGold);
            PixelDraw.SetPx(tex, 19, icy - 17, _goldBright);

            // Rotating gothic amethyst-and-gold astrolabe rings (back half)
            float rot = f * Mathf.PI * 0.25f;
            DrawAstrolabeRing(tex, cx, cy, 11.8f, 5.2f, rot, cageDark, cageViolet, false);
            DrawAstrolabeRing(tex, cx, cy, 11.8f, 5.2f, rot + Mathf.PI * 0.5f, cageDark, cageGold, false);
            DrawCircleOutline(tex, cx, cy, 11.4f, 1.4f, cageViolet, false);
            DrawCircleOutline(tex, cx, cy, 10.6f, 0.9f, cageGold, false);

            for (int k = 0; k < 4; k++)
            {
                float a = k * Mathf.PI * 0.5f;
                PixelDraw.FillRect(tex, Mathf.RoundToInt(cx + Mathf.Cos(a) * 11.0f) - 1, Mathf.RoundToInt(cy + Mathf.Sin(a) * 11.0f) - 1, 2, 2, _goldBright);
            }

            // Luminous radiant amber-ivory / golden-cyan core sphere (unmistakably friendly!)
            PixelDraw.FillCircle(tex, cx, cy, 7.0f, amberRim);
            PixelDraw.FillCircle(tex, cx, cy, 5.8f, radiantGold);
            PixelDraw.FillCircle(tex, cx, cy, 4.4f, _goldBright);
            PixelDraw.FillCircle(tex, cx - 0.5f, cy + 0.5f, 3.1f, _ivoryCore);
            PixelDraw.FillCircle(tex, cx - 1.2f, cy + 1.4f, 1.8f, _cyanPrism);
            PixelDraw.FillRect(tex, 18, icy + 1, 2, 2, Color.white);

            // Front astrolabe meridian + 4 orbiting golden-cyan crescent points
            DrawAstrolabeRing(tex, cx, cy, 11.8f, 5.2f, rot, cageGold, _goldBright, true);
            for (int k = 0; k < 4; k++)
            {
                float a = f * 0.3927f + k * (Mathf.PI * 0.5f);
                int ox = Mathf.RoundToInt(cx + Mathf.Cos(a) * 15.2f);
                int oy = Mathf.RoundToInt(cy + Mathf.Sin(a) * 13.5f);
                Color ptCol = (k & 1) == 0 ? _goldBright : _cyanPrism;
                PixelDraw.SetPx(tex, ox, oy, Color.white);
                PixelDraw.SetPx(tex, ox + 1, oy, ptCol);
                PixelDraw.SetPx(tex, ox - 1, oy, ptCol);
                PixelDraw.SetPx(tex, ox, oy + 1, ptCol);
            }

            PixelDraw.AddPixelOutline(tex, _outline, 10);
            PixelDraw.AddRadialGlow(tex, cx, cy, 14.0f, PixelDraw.Alpha(radiantGold, 0.34f), 1.8f);
            PixelDraw.AddRadialGlow(tex, cx, cy, 7.5f, PixelDraw.Alpha(_cyanPrism, 0.24f), 1.6f);
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.35f));
        }

        private static void DrawAstrolabeRing(Texture2D tex, float cx, float cy, float rx, float ry, float angle, Color colA, Color colB, bool frontOnly)
        {
            float cosA = Mathf.Cos(angle), sinA = Mathf.Sin(angle);
            for (int i = 0; i < 48; i++)
            {
                float t = i * (Mathf.PI * 2f / 48f);
                float sinT = Mathf.Sin(t);
                if (frontOnly ? sinT < 0f : sinT >= 0f) continue;
                float lx = Mathf.Cos(t) * rx, ly = sinT * ry;
                PixelDraw.SetPx(tex, Mathf.RoundToInt(cx + lx * cosA - ly * sinA), Mathf.RoundToInt(cy + lx * sinA + ly * cosA), (i & 3) == 0 ? colB : colA);
            }
        }

        private static Sprite BuildAnchorRuneRing(Color primary, Color accent)
        {
            Texture2D tex = PixelDraw.CreateBlank(64, 64, FilterMode.Point);
            const float c = 31.5f;
            Color goldRim = PixelDraw.Tint(_goldMid, accent, 0.4f);
            Color violetRim = PixelDraw.Tint(_amethystMid, primary, 0.5f);

            PixelDraw.FillCircle(tex, c, c, 28.5f, PixelDraw.Alpha(violetRim, 0.10f), true);
            DrawCircleOutline(tex, c, c, 29.6f, 1.3f, PixelDraw.Alpha(goldRim, 0.92f), true);
            DrawCircleOutline(tex, c, c, 27.4f, 1.1f, PixelDraw.Alpha(violetRim, 0.85f), true);

            DrawPolygon(tex, c, c, 26.8f, 4, 0f, PixelDraw.Alpha(goldRim, 0.62f));
            DrawPolygon(tex, c, c, 26.8f, 4, Mathf.PI * 0.25f, PixelDraw.Alpha(violetRim, 0.65f));

            // Inner dashed capture guide ring
            for (int i = 0; i < 64; i++)
            {
                if ((i % 4) >= 2) continue;
                float a = i * (Mathf.PI * 2f / 64f);
                PixelDraw.BlendPx(tex, Mathf.RoundToInt(c + Mathf.Cos(a) * 20.5f), Mathf.RoundToInt(c + Mathf.Sin(a) * 20.5f), PixelDraw.Alpha(_goldBright, 0.85f));
            }

            // 8 cardinal & intercardinal rune ticks
            for (int k = 0; k < 8; k++)
            {
                float a = k * (Mathf.PI * 0.25f);
                bool card = (k & 1) == 0;
                PixelDraw.DrawLine(
                    tex,
                    Mathf.RoundToInt(c + Mathf.Cos(a) * (card ? 22.5f : 25.0f)),
                    Mathf.RoundToInt(c + Mathf.Sin(a) * (card ? 22.5f : 25.0f)),
                    Mathf.RoundToInt(c + Mathf.Cos(a) * 30.8f),
                    Mathf.RoundToInt(c + Mathf.Sin(a) * 30.8f),
                    card ? _goldBright : violetRim,
                    1,
                    true
                );
                if (card)
                    PixelDraw.FillCircle(tex, c + Mathf.Cos(a) * 27.5f, c + Mathf.Sin(a) * 27.5f, 1.6f, _ivoryCore, true);
            }

            return PixelDraw.ToSprite(tex, 32f, new Vector2(0.5f, 0.5f));
        }

        private static Sprite BuildPointerArrow()
        {
            Texture2D tex = PixelDraw.CreateBlank(20, 24, FilterMode.Point);

            for (int dy = -2; dy <= 2; dy++)
            {
                int half = 2 - Mathf.Abs(dy);
                PixelDraw.FillRect(tex, 9 - half, 19 + dy, half * 2 + 2, 1, dy >= 0 ? _goldBright : _goldMid);
            }
            PixelDraw.FillRect(tex, 9, 19, 2, 2, _cyanPrism);
            PixelDraw.SetPx(tex, 9, 20, Color.white);

            // Downward gothic chevron arrowhead pointing clearly down to y=3
            for (int row = 0; row < 12; row++)
            {
                int y = 3 + row;
                int half = Mathf.Min(6, (row + 1) / 2);
                Color c = row < 4 ? _goldBright : (row < 9 ? _goldMid : _goldDark);
                PixelDraw.FillRect(tex, 9 - half, y, half * 2 + 2, 1, c);
                if (row >= 8)
                {
                    int notch = row - 7;
                    PixelDraw.FillRect(tex, 10 - notch, y, notch * 2, 1, Color.clear);
                }
            }
            PixelDraw.FillRect(tex, 9, 4, 2, 7, _ivoryCore);
            PixelDraw.SetPx(tex, 9, 3, Color.white);
            PixelDraw.SetPx(tex, 10, 3, Color.white);

            PixelDraw.AddPixelOutline(tex, _outline, 0);
            PixelDraw.AddRadialGlow(tex, 9.5f, 11.5f, 9.0f, PixelDraw.Alpha(_goldBright, 0.34f), 1.8f);
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
        }

        private static Sprite BuildAnchorBead()
        {
            Texture2D tex = PixelDraw.CreateBlank(12, 12, FilterMode.Point);
            PixelDraw.AddRadialGlow(tex, 5.5f, 5.5f, 5.6f, PixelDraw.Alpha(_amethystMid, 0.55f), 1.8f);
            PixelDraw.FillCircle(tex, 5.5f, 5.5f, 3.2f, _goldMid, true);
            PixelDraw.FillCircle(tex, 5.5f, 5.5f, 2.2f, _goldBright, true);
            PixelDraw.FillCircle(tex, 5.5f, 5.5f, 1.3f, _ivoryCore, true);
            PixelDraw.SetPx(tex, 5, 6, Color.white);
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
        }

        private static Sprite BuildAnchorBeamPillar()
        {
            const int W = 24, H = 64;
            Texture2D tex = PixelDraw.CreateBlank(W, H, FilterMode.Bilinear);
            Color violetOuter = PixelDraw.Hex("#a855f7");
            Color goldMid = PixelDraw.Hex("#fde047");
            const float cx = 11.5f;

            for (int y = 0; y < H; y++)
            {
                float ty = y / (float)(H - 1);
                float vFade = Mathf.Pow(1f - ty, 1.45f) * Mathf.Clamp01((y + 1.5f) / 4.5f);
                for (int x = 0; x < W; x++)
                {
                    float dx = Mathf.Abs(x - cx) / 12f;
                    if (dx >= 1f) continue;
                    float outerFall = Mathf.Pow(1f - dx, 2.0f);
                    float coreFall = Mathf.Pow(Mathf.Clamp01(1f - dx * 2.1f), 2.2f);
                    float shimmer = 0.88f + 0.12f * Mathf.Sin(dx * 12f + ty * 6f);
                    Color col = Color.Lerp(Color.Lerp(violetOuter, goldMid, Mathf.Clamp01(outerFall * 1.35f)), _ivoryCore, coreFall * 0.85f);
                    tex.SetPixel(x, y, PixelDraw.Alpha(col, Mathf.Clamp01((outerFall * 0.34f + coreFall * 0.44f) * vFade * shimmer)));
                }
            }
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.0f));
        }

        private static Sprite BuildShieldCrystal(Color primary, Color accent)
        {
            Texture2D tex = PixelDraw.CreateBlank(24, 28, FilterMode.Point);
            Color darkFace = PixelDraw.Shade(primary, 0.45f);
            Color midFace = PixelDraw.Tint(_amethystMid, primary, 0.6f);
            Color hiFace = PixelDraw.Tint(midFace, Color.white, 0.55f);
            Color goldCol = PixelDraw.Tint(_goldMid, accent, 0.35f);
            const float cx = 11.5f, cy = 13.5f;

            for (int y = 3; y <= 24; y++)
            {
                float ny = Mathf.Abs(y - cy) / 10.8f;
                if (ny > 1f) continue;
                int halfW = Mathf.RoundToInt((1f - ny) * 6.8f);
                for (int x = Mathf.RoundToInt(cx - halfW); x <= Mathf.RoundToInt(cx + halfW); x++)
                    PixelDraw.SetPx(tex, x, y, (x < cx && y >= cy) ? hiFace : ((x >= cx && y < cy) ? darkFace : midFace));
            }

            PixelDraw.DrawLine(tex, 8, 15, 11, 21, Color.white, 1);
            PixelDraw.SetPx(tex, 10, 17, _ivoryCore);
            PixelDraw.FillRect(tex, 10, 2, 4, 2, goldCol);
            PixelDraw.FillRect(tex, 10, 24, 4, 2, goldCol);
            PixelDraw.FillRect(tex, 4, 13, 3, 2, goldCol);
            PixelDraw.FillRect(tex, 17, 13, 3, 2, goldCol);
            PixelDraw.SetPx(tex, 11, 25, _goldBright);
            PixelDraw.SetPx(tex, 11, 2, _goldBright);

            PixelDraw.AddPixelOutline(tex, _outline, 0);
            PixelDraw.AddRadialGlow(tex, cx, cy, 9.0f, PixelDraw.Alpha(midFace, 0.30f), 1.8f);
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
        }

        private static Sprite BuildHostileOrb(Color core, Color rim)
        {
            Texture2D tex = PixelDraw.CreateBlank(28, 28, FilterMode.Point);
            const float c = 13.5f;
            Color voidCore = PixelDraw.Tint(PixelDraw.Hex("#140212"), PixelDraw.Shade(core, 0.25f), 0.4f);
            Color crimsonHot = PixelDraw.Tint(PixelDraw.Hex("#ff1744"), rim, 0.55f);
            Color magentaFlare = PixelDraw.Hex("#ff5c8a");

            for (int k = 0; k < 8; k++)
            {
                float a = k * (Mathf.PI * 0.25f);
                float len = (k & 1) == 0 ? 12.2f : 10.2f;
                int x1 = Mathf.RoundToInt(c + Mathf.Cos(a) * len);
                int y1 = Mathf.RoundToInt(c + Mathf.Sin(a) * len);
                PixelDraw.DrawLine(tex, Mathf.RoundToInt(c + Mathf.Cos(a) * 4.5f), Mathf.RoundToInt(c + Mathf.Sin(a) * 4.5f), x1, y1, crimsonHot, (k & 1) == 0 ? 2 : 1);
                PixelDraw.SetPx(tex, x1, y1, magentaFlare);
            }

            PixelDraw.FillCircle(tex, c, c, 7.6f, crimsonHot);
            PixelDraw.FillCircle(tex, c, c, 5.8f, magentaFlare);
            PixelDraw.FillCircle(tex, c, c, 4.5f, voidCore);
            DrawCrescent(tex, c + 0.6f, c, 3.6f, 3.0f, -1.5f, 0f, crimsonHot);
            PixelDraw.SetPx(tex, 16, 14, Color.white);

            PixelDraw.AddPixelOutline(tex, _outline, 0);
            PixelDraw.AddRadialGlow(tex, c, c, 12.0f, PixelDraw.Alpha(crimsonHot, 0.38f), 1.8f);
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
        }

        private static Sprite BuildHostileLance(Color core, Color rim)
        {
            Texture2D tex = PixelDraw.CreateBlank(32, 14, FilterMode.Point);
            Color shaftDark = PixelDraw.Tint(PixelDraw.Hex("#2b061e"), PixelDraw.Shade(core, 0.45f), 0.4f);
            Color crimsonEdge = PixelDraw.Tint(PixelDraw.Hex("#ff1744"), rim, 0.55f);
            Color tipHot = PixelDraw.Hex("#ff9e44");

            PixelDraw.DrawLine(tex, 2, 3, 9, 6, crimsonEdge, 1);
            PixelDraw.DrawLine(tex, 2, 10, 9, 7, crimsonEdge, 1);
            PixelDraw.FillRect(tex, 4, 6, 18, 2, shaftDark);
            PixelDraw.FillRect(tex, 6, 6, 16, 1, crimsonEdge);

            for (int x = 15; x <= 29; x++)
            {
                int halfH = x < 20
                    ? Mathf.RoundToInt(Mathf.Lerp(5.0f, 3.5f, (x - 15f) / 5f))
                    : Mathf.RoundToInt(Mathf.Lerp(3.5f, 0.4f, (x - 20f) / 9f));
                Color bladeCol = x >= 26 ? tipHot : (x >= 22 ? crimsonEdge : shaftDark);
                PixelDraw.FillRect(tex, x, 6 - halfH, 1, halfH * 2 + 2, bladeCol);
                if (x >= 16 && x <= 25)
                {
                    PixelDraw.SetPx(tex, x, 6 - halfH, crimsonEdge);
                    PixelDraw.SetPx(tex, x, 7 + halfH, crimsonEdge);
                }
            }

            PixelDraw.FillRect(tex, 15, 5, 3, 4, shaftDark);
            PixelDraw.FillRect(tex, 18, 6, 9, 2, crimsonEdge);
            PixelDraw.FillRect(tex, 26, 6, 4, 2, _goldBright);
            PixelDraw.SetPx(tex, 30, 6, Color.white);
            PixelDraw.SetPx(tex, 30, 7, Color.white);

            PixelDraw.AddPixelOutline(tex, _outline, 0);
            PixelDraw.AddRadialGlow(tex, 28.5f, 6.5f, 5.2f, PixelDraw.Alpha(crimsonEdge, 0.44f), 1.6f);
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
        }

        private static Sprite BuildArenaPillar(Color primary, Color accent)
        {
            Texture2D tex = PixelDraw.CreateBlank(24, 48, FilterMode.Point);
            Color stoneDark = PixelDraw.Hex("#1a1426");
            Color stoneMid = PixelDraw.Hex("#2e2442");
            Color stoneHi = PixelDraw.Hex("#4c3e66");
            Color runeGlow = PixelDraw.Tint(_amethystMid, primary, 0.55f);
            Color goldTrim = PixelDraw.Tint(_goldMid, accent, 0.35f);

            PixelDraw.FillEllipse(tex, 11.5f, 3.0f, 8.5f, 2.2f, new Color(0.04f, 0.01f, 0.08f, 0.52f), true);

            // Stepped plinth + fluted obelisk shaft
            PixelDraw.FillRect(tex, 4, 4, 16, 3, stoneDark);
            PixelDraw.FillRect(tex, 5, 5, 14, 2, stoneMid);
            PixelDraw.FillRect(tex, 5, 7, 14, 3, stoneDark);
            PixelDraw.FillRect(tex, 6, 8, 12, 2, stoneMid);
            PixelDraw.FillRect(tex, 5, 7, 14, 1, stoneHi);
            PixelDraw.FillRect(tex, 6, 10, 12, 23, stoneDark);
            PixelDraw.FillRect(tex, 7, 10, 10, 23, stoneMid);
            PixelDraw.FillRect(tex, 8, 11, 2, 21, stoneHi);
            PixelDraw.FillRect(tex, 14, 11, 2, 21, stoneDark);

            for (int ry = 13; ry <= 29; ry += 4)
            {
                PixelDraw.FillRect(tex, 11, ry, 2, 2, runeGlow);
                PixelDraw.SetPx(tex, 10, ry + 1, goldTrim);
                PixelDraw.SetPx(tex, 13, ry + 1, goldTrim);
            }

            // Pointed arch cap + mounted glowing amethyst crystal
            PixelDraw.FillRect(tex, 4, 33, 16, 2, stoneDark);
            PixelDraw.FillRect(tex, 5, 34, 14, 2, stoneHi);
            PixelDraw.FillRect(tex, 6, 35, 12, 1, goldTrim);
            PixelDraw.FillRect(tex, 7, 36, 10, 2, stoneMid);
            PixelDraw.FillRect(tex, 8, 38, 2, 3, goldTrim);
            PixelDraw.FillRect(tex, 14, 38, 2, 3, goldTrim);

            for (int dy = 0; dy <= 7; dy++)
            {
                int half = dy < 3 ? (1 + dy) : Mathf.Max(0, 6 - dy);
                PixelDraw.FillRect(tex, 11 - half, 38 + dy, half * 2 + 2, 1, dy >= 4 ? PixelDraw.Tint(runeGlow, Color.white, 0.45f) : runeGlow);
            }
            PixelDraw.SetPx(tex, 11, 42, Color.white);
            PixelDraw.SetPx(tex, 11, 43, _ivoryCore);

            PixelDraw.AddPixelOutline(tex, _outline, 4);
            PixelDraw.AddRadialGlow(tex, 11.5f, 41.5f, 7.2f, PixelDraw.Alpha(runeGlow, 0.48f), 1.8f);
            PixelDraw.AddRadialGlow(tex, 11.5f, 21.0f, 5.5f, PixelDraw.Alpha(runeGlow, 0.20f), 2.0f);
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.08f));
        }

        private static Sprite BuildArenaMandala(Color primary, Color secondary)
        {
            Texture2D tex = PixelDraw.CreateBlank(128, 128, FilterMode.Point);
            const float c = 63.5f;
            Color pCol = PixelDraw.Alpha(primary, 0.55f);
            Color sCol = PixelDraw.Alpha(secondary, 0.62f);

            PixelDraw.FillCircle(tex, c, c, 58f, PixelDraw.Alpha(primary, 0.07f), true);
            DrawCircleOutline(tex, c, c, 60.0f, 1.5f, sCol, true);
            DrawCircleOutline(tex, c, c, 52.0f, 1.3f, pCol, true);
            DrawCircleOutline(tex, c, c, 27.5f, 1.4f, sCol, true);
            DrawCircleOutline(tex, c, c, 10.5f, 1.0f, PixelDraw.Alpha(secondary, 0.45f), true);

            for (int i = 0; i < 24; i++)
            {
                float a = i * (Mathf.PI * 2f / 24f);
                PixelDraw.DrawLine(
                    tex,
                    Mathf.RoundToInt(c + Mathf.Cos(a) * 52.5f),
                    Mathf.RoundToInt(c + Mathf.Sin(a) * 52.5f),
                    Mathf.RoundToInt(c + Mathf.Cos(a) * 59.5f),
                    Mathf.RoundToInt(c + Mathf.Sin(a) * 59.5f),
                    (i % 3 == 0) ? sCol : pCol,
                    1,
                    true
                );
            }

            DrawPolygon(tex, c, c, 51.0f, 4, 0f, PixelDraw.Alpha(primary, 0.34f));
            DrawPolygon(tex, c, c, 51.0f, 4, Mathf.PI * 0.25f, PixelDraw.Alpha(secondary, 0.34f));

            for (int k = 0; k < 8; k++)
            {
                float a = k * (Mathf.PI * 0.25f);
                bool major = (k & 1) == 0;
                float rEnd = major ? 56.5f : 44.0f;
                PixelDraw.DrawLine(
                    tex,
                    Mathf.RoundToInt(c + Mathf.Cos(a) * 11.5f),
                    Mathf.RoundToInt(c + Mathf.Sin(a) * 11.5f),
                    Mathf.RoundToInt(c + Mathf.Cos(a) * rEnd),
                    Mathf.RoundToInt(c + Mathf.Sin(a) * rEnd),
                    major ? sCol : PixelDraw.Alpha(primary, 0.42f),
                    1,
                    true
                );
            }

            Color glyphCol = PixelDraw.Alpha(secondary, 0.80f);
            DrawCrescent(tex, c, c + 39f, 5.5f, 4.4f, 0f, 2.2f, glyphCol);
            DrawCrescent(tex, c, c - 39f, 5.5f, 4.4f, 0f, -2.2f, glyphCol);
            DrawCrescent(tex, c + 39f, c, 5.5f, 4.4f, 2.2f, 0f, glyphCol);
            DrawCrescent(tex, c - 39f, c, 5.5f, 4.4f, -2.2f, 0f, glyphCol);
            return PixelDraw.ToSprite(tex, 64f, new Vector2(0.5f, 0.5f));
        }

        private static Sprite BuildAltarEclipseCage(Color primary, Color accent)
        {
            Texture2D tex = PixelDraw.CreateBlank(96, 96, FilterMode.Point);
            const float c = 47.5f;
            Color chainDark = PixelDraw.Hex("#1e1033");
            Color chainViolet = PixelDraw.Tint(_amethystMid, primary, 0.55f);
            Color goldSeal = PixelDraw.Tint(_goldMid, accent, 0.4f);

            PixelDraw.FillCircle(tex, c, c, 41.5f, PixelDraw.Alpha(chainViolet, 0.12f), true);
            DrawCircleOutline(tex, c, c, 41.8f, 2.2f, PixelDraw.Alpha(chainDark, 0.88f), true);
            DrawCircleOutline(tex, c, c, 41.8f, 1.1f, PixelDraw.Alpha(chainViolet, 0.85f), true);
            DrawCircleOutline(tex, c, c, 32.5f, 1.2f, PixelDraw.Alpha(goldSeal, 0.72f), true);

            for (int i = 0; i < 24; i++)
            {
                float a = i * (Mathf.PI * 2f / 24f);
                PixelDraw.FillCircle(tex, c + Mathf.Cos(a) * 41.8f, c + Mathf.Sin(a) * 41.8f, 1.4f, (i & 1) == 0 ? goldSeal : chainViolet, true);
            }

            DrawPolygon(tex, c, c, 40.0f, 3, -Mathf.PI * 0.5f, PixelDraw.Alpha(chainViolet, 0.76f));
            DrawPolygon(tex, c, c, 40.0f, 3, Mathf.PI * 0.5f, PixelDraw.Alpha(goldSeal, 0.72f));

            for (int k = 0; k < 4; k++)
            {
                float a = k * (Mathf.PI * 0.5f);
                DrawLockSigil(tex, Mathf.RoundToInt(c + Mathf.Cos(a) * 41.5f), Mathf.RoundToInt(c + Mathf.Sin(a) * 41.5f), chainViolet, goldSeal);
            }

            return PixelDraw.ToSprite(tex, 48f, new Vector2(0.5f, 0.5f));
        }

        private static void DrawLockSigil(Texture2D tex, int cx, int cy, Color violet, Color gold)
        {
            for (int dy = -4; dy <= 4; dy++)
            {
                int half = 4 - Mathf.Abs(dy);
                PixelDraw.FillRect(tex, cx - half, cy + dy, half * 2 + 1, 1, _outline);
                if (half > 0) PixelDraw.FillRect(tex, cx - (half - 1), cy + dy, (half - 1) * 2 + 1, 1, gold);
                if (half > 1) PixelDraw.FillRect(tex, cx - (half - 2), cy + dy, (half - 2) * 2 + 1, 1, violet);
            }
            PixelDraw.SetPx(tex, cx, cy, _ivoryCore);
            PixelDraw.AddRadialGlow(tex, cx, cy, 6.5f, PixelDraw.Alpha(violet, 0.45f), 1.8f);
        }

        private static void DrawCircleOutline(Texture2D tex, float cx, float cy, float radius, float thickness, Color c, bool blend)
        {
            float halfT = thickness * 0.5f;
            float rMin = radius - halfT, rMax = radius + halfT;
            int x0 = Mathf.Clamp(Mathf.FloorToInt(cx - rMax - 1), 0, tex.width - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt(cx + rMax + 1), 0, tex.width - 1);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(cy - rMax - 1), 0, tex.height - 1);
            int y1 = Mathf.Clamp(Mathf.CeilToInt(cy + rMax + 1), 0, tex.height - 1);

            for (int y = y0; y <= y1; y++)
            {
                float dy = (y + 0.5f) - cy;
                for (int x = x0; x <= x1; x++)
                {
                    float dx = (x + 0.5f) - cx;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d >= rMin && d <= rMax)
                    {
                        if (blend) PixelDraw.BlendPx(tex, x, y, c);
                        else PixelDraw.SetPx(tex, x, y, c);
                    }
                }
            }
        }

        private static void DrawPolygon(Texture2D tex, float cx, float cy, float radius, int sides, float angleOffset, Color c)
        {
            for (int i = 0; i < sides; i++)
            {
                float a0 = angleOffset + i * (Mathf.PI * 2f / sides);
                float a1 = angleOffset + ((i + 1) % sides) * (Mathf.PI * 2f / sides);
                PixelDraw.DrawLine(
                    tex,
                    Mathf.RoundToInt(cx + Mathf.Cos(a0) * radius),
                    Mathf.RoundToInt(cy + Mathf.Sin(a0) * radius),
                    Mathf.RoundToInt(cx + Mathf.Cos(a1) * radius),
                    Mathf.RoundToInt(cy + Mathf.Sin(a1) * radius),
                    c,
                    1,
                    true
                );
            }
        }

        private static void DrawCrescent(Texture2D tex, float cx, float cy, float outerR, float innerR, float cutOffX, float cutOffY, Color c)
        {
            int x0 = Mathf.Clamp(Mathf.FloorToInt(cx - outerR - 1), 0, tex.width - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt(cx + outerR + 1), 0, tex.width - 1);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(cy - outerR - 1), 0, tex.height - 1);
            int y1 = Mathf.Clamp(Mathf.CeilToInt(cy + outerR + 1), 0, tex.height - 1);

            for (int y = y0; y <= y1; y++)
            {
                float dy = (y + 0.5f) - cy, cdy = (y + 0.5f) - (cy + cutOffY);
                for (int x = x0; x <= x1; x++)
                {
                    float dx = (x + 0.5f) - cx, cdx = (x + 0.5f) - (cx + cutOffX);
                    if (dx * dx + dy * dy <= outerR * outerR && cdx * cdx + cdy * cdy > innerR * innerR)
                        PixelDraw.BlendPx(tex, x, y, c);
                }
            }
        }
    }
}
