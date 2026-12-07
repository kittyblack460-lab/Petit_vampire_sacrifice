using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Procedural pixel-art textures for the Gothic Castle Wardrobe chamber:
    /// weathered stone brick walls, flagstone floor, layered moonlit arched gothic window
    /// (sky + moon + drifting clouds + stone/iron mullion overlay), carved stone pedestal,
    /// gently swaying crimson banners, 6-frame animated wall torches, 4-frame castle bats,
    /// smooth radial light halos, and feathered moonbeam shafts.
    /// Zero imported assets, zero emoji.
    /// </summary>
    internal static class WardrobeCastleBackdrop
    {
        public const int TorchFrameCount = 6;
        public const int BatFrameCount = 4;
        public const int BannerFrameCount = 4;

        private static Texture2D _brickWallTex;
        private static Texture2D _floorTileTex;
        private static Texture2D _archWindowTex;
        private static Texture2D _archWindowSkyTex;
        private static Texture2D _archWindowFrameTex;
        private static Texture2D _windowCloudTex;
        private static Texture2D _radialLightTex;
        private static Texture2D _moonbeamTex;
        private static Texture2D _pedestalTex;
        private static Texture2D[] _bannerFrames;
        private static Texture2D[] _torchFrames;
        private static Texture2D[] _batFrames;
        private static Texture2D[] _windowBatFrames;

        public static Texture2D GetBrickWallTile()
        {
            if (_brickWallTex != null) return _brickWallTex;
            const int w = 64;
            const int h = 64;
            Texture2D tex = PixelDraw.CreateBlank(w, h);
            tex.wrapMode = TextureWrapMode.Repeat;

            Color mortar = PixelDraw.Hex("#0d0814");
            Color bDark = PixelDraw.Hex("#1b1326");
            Color bMid = PixelDraw.Hex("#271c36");
            Color bWarm = PixelDraw.Hex("#301f3a");
            Color bHi = PixelDraw.Hex("#3d2b4d");
            Color crack = PixelDraw.Hex("#130d1d");

            PixelDraw.FillRect(tex, 0, 0, w, h, mortar);

            int rowH = 8;
            int brickW = 16;
            for (int row = 0; row < h / rowH; row++)
            {
                int y = row * rowH;
                int xOffset = (row % 2 == 0) ? 0 : brickW / 2;
                for (int col = -1; col <= w / brickW; col++)
                {
                    int x = col * brickW + xOffset;
                    int hash = (row * 31 + col * 17) & 7;
                    Color baseCol = hash < 2 ? bDark : (hash < 5 ? bMid : bWarm);
                    FillWrappedRect(tex, w, h, x + 1, y + 1, brickW - 2, rowH - 2, baseCol);
                    FillWrappedRect(tex, w, h, x + 1, y + rowH - 2, brickW - 3, 1, bHi);
                    FillWrappedRect(tex, w, h, x + 2, y + 1, brickW - 3, 1, bDark);
                    if (hash == 1 || hash == 6)
                    {
                        SetWrappedPx(tex, w, h, x + 5, y + 3, crack);
                        SetWrappedPx(tex, w, h, x + 6, y + 4, crack);
                        SetWrappedPx(tex, w, h, x + 6, y + 2, crack);
                    }
                    else if (hash == 4)
                    {
                        SetWrappedPx(tex, w, h, x + 11, y + 4, bHi);
                        SetWrappedPx(tex, w, h, x + 10, y + 3, crack);
                    }
                }
            }

            tex.Apply();
            _brickWallTex = tex;
            return _brickWallTex;
        }

        public static Texture2D GetFloorTile()
        {
            if (_floorTileTex != null) return _floorTileTex;
            const int w = 48;
            const int h = 24;
            Texture2D tex = PixelDraw.CreateBlank(w, h);
            tex.wrapMode = TextureWrapMode.Repeat;

            Color mortar = PixelDraw.Hex("#09050e");
            Color sDark = PixelDraw.Hex("#160e20");
            Color sMid = PixelDraw.Hex("#20152e");
            Color sHi = PixelDraw.Hex("#2e2040");

            PixelDraw.FillRect(tex, 0, 0, w, h, mortar);
            PixelDraw.FillRect(tex, 1, 1, 22, 10, sMid);
            PixelDraw.FillRect(tex, 1, 10, 22, 1, sHi);
            PixelDraw.FillRect(tex, 25, 1, 22, 10, sDark);
            PixelDraw.FillRect(tex, 25, 10, 22, 1, sMid);

            PixelDraw.FillRect(tex, 1, 13, 10, 10, sDark);
            PixelDraw.FillRect(tex, 13, 13, 22, 10, sMid);
            PixelDraw.FillRect(tex, 13, 22, 22, 1, sHi);
            PixelDraw.FillRect(tex, 37, 13, 10, 10, sDark);

            tex.Apply();
            _floorTileTex = tex;
            return _floorTileTex;
        }

        /// <summary>
        /// Returns the half-width (in normalized 0..0.5 coordinates of the 68x104 window rect)
        /// of the transparent gothic glass interior at GUI vertical position vGui (0 = top, 1 = bottom).
        /// </summary>
        public static float GetWindowGlassHalfWidthNorm(float vGui)
        {
            const float w = 68f;
            const float h = 104f;
            float texY = (1f - vGui) * h;
            if (texY < 8f || texY >= h - 5f) return 0f;
            float halfSpan = GetArchHalfSpan(texY);
            return Mathf.Max(0f, (halfSpan - 1f) / w);
        }

        private static float GetArchHalfSpan(float texY)
        {
            if (texY < 64f) return 24f;
            float t = (texY - 64f) / 36f;
            if (t >= 1f) return 0f;
            return Mathf.Max(0f, 24f * Mathf.Sqrt(Mathf.Max(0f, 1f - t * t)) * (1f - t * 0.25f));
        }

        /// <summary>
        /// Back layer of the gothic window: night sky gradient + glowing full moon inside the lancet arch.
        /// Animated stars, drifting clouds, and outside bats draw on top of this layer,
        /// then GetGothicWindowFrameOverlay() draws stone arch + iron mullions over them.
        /// </summary>
        public static Texture2D GetGothicWindowSky()
        {
            if (_archWindowSkyTex != null) return _archWindowSkyTex;
            const int w = 68;
            const int h = 104;
            Texture2D tex = PixelDraw.CreateBlank(w, h);

            Color skyTop = PixelDraw.Hex("#0b0820");
            Color skyMid = PixelDraw.Hex("#1c1133");
            Color skyBot = PixelDraw.Hex("#35143c");
            Color moonGlow = PixelDraw.Hex("#6e1b3c");
            Color moonOuter = PixelDraw.Hex("#f5c26b");
            Color moonCore = PixelDraw.Hex("#fde68a");
            Color moonHi = PixelDraw.Hex("#fffbeb");
            Color crater = PixelDraw.Hex("#e5b567");

            int cx = w / 2;
            for (int y = 8; y < h - 4; y++)
            {
                float halfSpan = GetArchHalfSpan(y);
                int innerL = Mathf.RoundToInt(cx - halfSpan);
                int innerR = Mathf.RoundToInt(cx + halfSpan);

                for (int x = innerL; x <= innerR; x++)
                {
                    if (x < 0 || x >= w) continue;
                    float gradT = Mathf.Clamp01((y - 8f) / 90f);
                    Color sky = gradT < 0.45f
                        ? Color.Lerp(skyBot, skyMid, gradT / 0.45f)
                        : Color.Lerp(skyMid, skyTop, (gradT - 0.45f) / 0.55f);

                    // Distant misty mountain / spire silhouette along bottom of window
                    int spireH = 12 + Mathf.RoundToInt(Mathf.Sin(x * 0.24f) * 3f + Mathf.Cos(x * 0.52f) * 2f);
                    if (x >= 18 && x <= 23) spireH = Mathf.Max(spireH, 20 - Mathf.Abs(x - 20) * 2);
                    if (x >= 46 && x <= 52) spireH = Mathf.Max(spireH, 18 - Mathf.Abs(x - 49) * 2);

                    if (y < spireH)
                    {
                        sky = PixelDraw.Hex("#11091c");
                    }
                    else
                    {
                        // Full moon centered slightly upper-right inside the lancet arch
                        float dx = x - (cx + 6f);
                        float dy = y - 73f;
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        if (dist < 9.2f)
                        {
                            sky = dist < 5.6f ? moonHi : (dist < 8.0f ? moonCore : moonOuter);
                            // Subtle lunar mare texture
                            if ((x == cx + 4 && y == 74) || (x == cx + 5 && y == 75) ||
                                (x == cx + 9 && y == 71) || (x == cx + 8 && y == 72) ||
                                (x == cx + 3 && y == 70))
                            {
                                sky = crater;
                            }
                        }
                        else if (dist < 22f)
                        {
                            float g = Mathf.Clamp01(1f - (dist - 9.2f) / 12.8f);
                            sky = Color.Lerp(sky, moonGlow, g * g * 0.72f);
                        }
                    }

                    tex.SetPixel(x, y, sky);
                }
            }

            tex.Apply();
            _archWindowSkyTex = tex;
            return _archWindowSkyTex;
        }

        /// <summary>
        /// Foreground layer of the gothic window: carved stone arch, sill, wrought-iron mullions,
        /// pointed gothic tracery, and subtle translucent glass sheen. Interior glass is transparent
        /// so animated clouds, stars, and bats visibly pass BEHIND the iron window bars!
        /// </summary>
        public static Texture2D GetGothicWindowFrameOverlay()
        {
            if (_archWindowFrameTex != null) return _archWindowFrameTex;
            const int w = 68;
            const int h = 104;
            Texture2D tex = PixelDraw.CreateBlank(w, h);

            Color stoneDark = PixelDraw.Hex("#181022");
            Color stoneMid = PixelDraw.Hex("#342645");
            Color stoneHi = PixelDraw.Hex("#56436e");
            Color iron = PixelDraw.Hex("#110a18");
            Color ironHi = PixelDraw.Hex("#2e2040");
            Color glassSheen = new Color(0.76f, 0.72f, 0.96f, 0.08f);

            int cx = w / 2;
            for (int y = 4; y < h - 4; y++)
            {
                float halfSpan = GetArchHalfSpan(y);
                int outerL = Mathf.RoundToInt(cx - halfSpan - 5f);
                int outerR = Mathf.RoundToInt(cx + halfSpan + 5f);
                int innerL = Mathf.RoundToInt(cx - halfSpan);
                int innerR = Mathf.RoundToInt(cx + halfSpan);

                for (int x = outerL; x <= outerR; x++)
                {
                    if (x < 0 || x >= w) continue;
                    bool inGlass = x > innerL && x < innerR && y >= 8;
                    if (inGlass)
                    {
                        // Subtle diagonal moonlit glass reflection streaks
                        int diag = x + y;
                        if (diag == 88 || diag == 89 || diag == 112)
                            tex.SetPixel(x, y, glassSheen);
                    }
                    else
                    {
                        bool edge = x == outerL || x == outerR || x == innerL || x == innerR;
                        Color st = edge ? stoneDark : ((y % 7 == 0) ? stoneDark : (x < cx ? stoneHi : stoneMid));
                        tex.SetPixel(x, y, st);
                    }
                }
            }

            // Gothic iron mullions (vertical & horizontal tracery bars)
            PixelDraw.FillRect(tex, cx - 1, 8, 2, 88, iron);
            PixelDraw.FillRect(tex, cx, 8, 1, 86, ironHi);
            PixelDraw.FillRect(tex, 11, 34, 46, 2, iron);
            PixelDraw.FillRect(tex, 11, 60, 46, 2, iron);
            PixelDraw.FillRect(tex, 11, 35, 46, 1, ironHi);
            PixelDraw.FillRect(tex, 11, 61, 46, 1, ironHi);

            // Gothic diamond/rose tracery near top of lancet arch
            for (int a = 0; a < 16; a++)
            {
                float ang = a * (Mathf.PI * 2f / 16f);
                int rx = Mathf.RoundToInt(cx + Mathf.Cos(ang) * 7f);
                int ry = Mathf.RoundToInt(74f + Mathf.Sin(ang) * 7f);
                PixelDraw.SetPx(tex, rx, ry, iron);
            }

            // Carved stone sill at bottom
            PixelDraw.FillRect(tex, 4, 2, w - 8, 6, stoneMid);
            PixelDraw.FillRect(tex, 4, 7, w - 8, 1, stoneHi);
            PixelDraw.FillRect(tex, 4, 2, w - 8, 2, stoneDark);

            tex.Apply();
            _archWindowFrameTex = tex;
            return _archWindowFrameTex;
        }

        /// <summary>
        /// Complete static gothic window (used by WardrobePreviewExporter).
        /// </summary>
        public static Texture2D GetGothicArchWindow()
        {
            if (_archWindowTex != null) return _archWindowTex;
            Texture2D sky = GetGothicWindowSky();
            Texture2D frame = GetGothicWindowFrameOverlay();
            const int w = 68;
            const int h = 104;
            Texture2D tex = PixelDraw.CreateBlank(w, h);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Color c = sky.GetPixel(x, y);
                    if (c.a > 0.001f) tex.SetPixel(x, y, c);
                }
            }
            int[] starX = { 18, 25, 48, 22, 44, 29, 50 };
            int[] starY = { 84, 62, 58, 42, 36, 78, 47 };
            for (int i = 0; i < starX.Length; i++)
                PixelDraw.SetPx(tex, starX[i], starY[i], new Color(0.95f, 0.90f, 1f, 0.85f));

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Color fc = frame.GetPixel(x, y);
                    if (fc.a > 0.001f) PixelDraw.BlendPx(tex, x, y, fc);
                }
            }

            tex.Apply();
            _archWindowTex = tex;
            return _archWindowTex;
        }

        public static Texture2D GetWindowCloudTex()
        {
            if (_windowCloudTex != null) return _windowCloudTex;
            const int w = 48;
            const int h = 18;
            Texture2D tex = PixelDraw.CreateBlank(w, h, FilterMode.Bilinear, TextureWrapMode.Clamp);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float d1 = EllipDist(x, y, 16f, 8.5f, 12f, 5.5f);
                    float d2 = EllipDist(x, y, 25f, 10.5f, 13f, 6.2f);
                    float d3 = EllipDist(x, y, 34f, 8.0f, 10f, 4.8f);
                    float d = Mathf.Min(d1, Mathf.Min(d2, d3));
                    float a = d < 1f ? Mathf.Pow(1f - d, 1.55f) * 0.72f : 0f;
                    if (a > 0.005f)
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }

            tex.Apply();
            _windowCloudTex = tex;
            return _windowCloudTex;
        }

        /// <summary>
        /// Smooth bilinear radial falloff circle (64x64) for realistic flickering torchlight,
        /// wall firelight washes, floor reflections, moonlight pools, and equip sparkles.
        /// </summary>
        public static Texture2D GetRadialLightTexture()
        {
            if (_radialLightTex != null) return _radialLightTex;
            const int size = 64;
            Texture2D tex = PixelDraw.CreateBlank(size, size, FilterMode.Bilinear, TextureWrapMode.Clamp);
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                float dy = (y + 0.5f - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist < 1f)
                    {
                        float f = 1f - dist;
                        float a = f * f * (0.65f + 0.35f * f);
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                }
            }
            tex.Apply();
            _radialLightTex = tex;
            return _radialLightTex;
        }

        /// <summary>
        /// Soft feathered tapered shaft for animated gothic window moonlight beams.
        /// </summary>
        public static Texture2D GetMoonbeamTexture()
        {
            if (_moonbeamTex != null) return _moonbeamTex;
            const int w = 64;
            const int h = 128;
            Texture2D tex = PixelDraw.CreateBlank(w, h, FilterMode.Bilinear, TextureWrapMode.Clamp);
            for (int y = 0; y < h; y++)
            {
                // tex y = h-1 is top (window), tex y = 0 is bottom (floor)
                float vFromTop = 1f - (y + 0.5f) / h;
                float halfW = Mathf.Lerp(0.26f, 0.50f, vFromTop);
                float vertFade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(vFromTop / 0.14f))
                               * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - vFromTop) / 0.28f));

                for (int x = 0; x < w; x++)
                {
                    float nx = Mathf.Abs((x + 0.5f) / w - 0.5f);
                    if (nx >= halfW) continue;
                    float horizFade = Mathf.Pow(1f - nx / halfW, 1.85f);
                    float a = vertFade * horizFade;
                    if (a > 0.002f)
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            _moonbeamTex = tex;
            return _moonbeamTex;
        }

        public static Texture2D GetCastlePedestal()
        {
            if (_pedestalTex != null) return _pedestalTex;
            const int w = 112;
            const int h = 42;
            Texture2D tex = PixelDraw.CreateBlank(w, h);

            Color stDark = PixelDraw.Hex("#181122");
            Color stMid = PixelDraw.Hex("#2c213b");
            Color stHi = PixelDraw.Hex("#4c3c63");
            Color goldDark = PixelDraw.Hex("#92400e");
            Color goldMid = PixelDraw.Hex("#f59e0b");
            Color goldHi = PixelDraw.Hex("#fef08a");
            Color carpetDark = PixelDraw.Hex("#5c0920");
            Color carpetMid = PixelDraw.Hex("#9f1239");
            Color carpetHi = PixelDraw.Hex("#e11d48");

            PixelDraw.FillEllipse(tex, 56f, 5f, 52f, 4.5f, new Color(0f, 0f, 0f, 0.55f));

            PixelDraw.FillRect(tex, 6, 4, 100, 9, stMid);
            PixelDraw.FillRect(tex, 6, 4, 100, 2, stDark);
            PixelDraw.FillRect(tex, 6, 12, 100, 1, stHi);
            PixelDraw.FillRect(tex, 6, 4, 3, 9, stDark);
            PixelDraw.FillRect(tex, 103, 4, 3, 9, stDark);

            PixelDraw.FillRect(tex, 16, 13, 80, 14, stMid);
            PixelDraw.FillRect(tex, 16, 13, 80, 2, stDark);
            PixelDraw.FillRect(tex, 16, 26, 80, 1, stHi);
            for (int x = 22; x <= 88; x += 8)
            {
                PixelDraw.FillRect(tex, x, 15, 2, 10, stDark);
                PixelDraw.FillRect(tex, x + 2, 15, 1, 10, stHi);
            }

            PixelDraw.FillRect(tex, 12, 27, 88, 10, stMid);
            PixelDraw.FillRect(tex, 12, 36, 88, 2, stHi);
            PixelDraw.FillRect(tex, 12, 27, 88, 2, stDark);
            PixelDraw.FillRect(tex, 14, 35, 84, 1, goldMid);
            PixelDraw.FillRect(tex, 20, 35, 16, 1, goldHi);
            PixelDraw.FillRect(tex, 76, 35, 16, 1, goldHi);

            PixelDraw.FillRect(tex, 38, 5, 36, 33, carpetMid);
            PixelDraw.FillRect(tex, 38, 5, 2, 33, goldDark);
            PixelDraw.FillRect(tex, 72, 5, 2, 33, goldDark);
            PixelDraw.FillRect(tex, 40, 5, 1, 33, goldMid);
            PixelDraw.FillRect(tex, 71, 5, 1, 33, goldMid);
            PixelDraw.FillRect(tex, 41, 28, 30, 8, carpetHi);
            PixelDraw.FillRect(tex, 41, 12, 30, 2, carpetDark);
            PixelDraw.FillRect(tex, 54, 17, 4, 6, goldMid);
            PixelDraw.FillRect(tex, 52, 19, 8, 2, goldMid);
            PixelDraw.SetPx(tex, 55, 20, goldHi);
            PixelDraw.SetPx(tex, 56, 20, goldHi);
            for (int x = 40; x <= 70; x += 3)
                PixelDraw.FillRect(tex, x, 3, 2, 2, goldMid);

            tex.Apply();
            _pedestalTex = tex;
            return _pedestalTex;
        }

        public static Texture2D GetGothicBanner() => GetGothicBannerAnimated(0);

        public static Texture2D GetGothicBannerAnimated(int frame)
        {
            if (_bannerFrames == null)
            {
                _bannerFrames = new Texture2D[BannerFrameCount];
                for (int f = 0; f < BannerFrameCount; f++)
                {
                    _bannerFrames[f] = BuildBannerFrame(f);
                }
            }
            return _bannerFrames[Mathf.Abs(frame) % BannerFrameCount];
        }

        private static Texture2D BuildBannerFrame(int frame)
        {
            const int w = 24;
            const int h = 58;
            Texture2D tex = PixelDraw.CreateBlank(w, h);

            Color rod = PixelDraw.Hex("#475569");
            Color gold = PixelDraw.Hex("#f59e0b");
            Color goldHi = PixelDraw.Hex("#fef08a");
            Color dark = PixelDraw.Hex("#450616");
            Color mid = PixelDraw.Hex("#880e2b");
            Color hi = PixelDraw.Hex("#be123c");

            PixelDraw.FillRect(tex, 1, h - 4, w - 2, 2, rod);
            PixelDraw.FillRect(tex, 0, h - 5, 2, 4, gold);
            PixelDraw.FillRect(tex, w - 2, h - 5, 2, 4, gold);

            float phase = frame * (Mathf.PI * 0.5f);
            for (int y = 4; y < h - 4; y++)
            {
                // Lower part of banner ripples subtly in the castle draft
                float swayAmt = Mathf.Clamp01((h - 10f - y) / (h - 14f));
                int xShift = Mathf.RoundToInt(Mathf.Sin(phase + y * 0.22f) * swayAmt * 1.15f);
                int cut = y < 14 ? (14 - y) / 2 : 0;

                for (int x = 3; x < w - 3; x++)
                {
                    if (y < 14 && Mathf.Abs(x - w / 2) < cut) continue;
                    bool border = x == 3 || x == w - 4 || y == h - 5;
                    int fold = (x + xShift) % 10;
                    Color c = border
                        ? gold
                        : (x < 7 || x > w - 8 ? dark : (fold < 4 ? hi : mid));
                    PixelDraw.SetPx(tex, x + xShift, y, c);
                }
            }

            int sigShift = frame == 1 ? 1 : (frame == 3 ? -1 : 0);
            PixelDraw.FillRect(tex, 10 + sigShift, 28, 4, 8, gold);
            PixelDraw.FillRect(tex, 8 + sigShift, 30, 8, 4, gold);
            PixelDraw.FillRect(tex, 11 + sigShift, 31, 2, 2, goldHi);

            tex.Apply();
            return tex;
        }

        /// <summary>
        /// 6-frame animated pixel-art medieval wall torch with wrought-iron sconce,
        /// glowing coals, multi-layered dancing flames, and rising spark pixels.
        /// </summary>
        public static Texture2D GetWallTorch(int frame)
        {
            if (_torchFrames == null)
            {
                _torchFrames = new Texture2D[TorchFrameCount];
                for (int f = 0; f < TorchFrameCount; f++)
                {
                    _torchFrames[f] = BuildTorchFrame(f);
                }
            }
            return _torchFrames[Mathf.Abs(frame) % _torchFrames.Length];
        }

        private static Texture2D BuildTorchFrame(int f)
        {
            const int w = 28;
            const int h = 52;
            Texture2D tex = PixelDraw.CreateBlank(w, h);

            Color ironDark = PixelDraw.Hex("#151020");
            Color ironMid = PixelDraw.Hex("#2c223c");
            Color ironHi = PixelDraw.Hex("#5c4a75");
            Color ironWarm = PixelDraw.Hex("#9a5b32");
            Color woodDark = PixelDraw.Hex("#361a0c");
            Color woodMid = PixelDraw.Hex("#592c14");
            Color coalGlow = PixelDraw.Hex("#dc2626");
            Color flameCrimson = PixelDraw.Hex("#c2250c");
            Color flameOut = PixelDraw.Hex("#f97316");
            Color flameMid = PixelDraw.Hex("#fbbf24");
            Color flameCore = PixelDraw.Hex("#fef9c3");
            Color flameHot = PixelDraw.Hex("#ffffff");

            // Wall iron mount plate & ring bracket
            PixelDraw.FillRect(tex, 11, 6, 6, 12, ironDark);
            PixelDraw.FillRect(tex, 12, 7, 4, 10, ironMid);
            PixelDraw.FillRect(tex, 12, 16, 4, 1, ironHi);
            PixelDraw.FillRect(tex, 8, 12, 12, 2, ironDark);
            PixelDraw.FillRect(tex, 9, 13, 10, 1, ironHi);

            // Wooden torch handle tapering down
            PixelDraw.FillRect(tex, 12, 3, 4, 17, woodMid);
            PixelDraw.FillRect(tex, 12, 3, 1, 17, woodDark);
            PixelDraw.FillRect(tex, 13, 2, 2, 2, woodDark);

            // Ornate iron sconce basket cup catching warm firelight
            PixelDraw.FillRect(tex, 9, 19, 10, 3, ironDark);
            PixelDraw.FillRect(tex, 8, 21, 12, 3, ironMid);
            PixelDraw.FillRect(tex, 7, 23, 14, 2, ironWarm);
            PixelDraw.FillRect(tex, 9, 20, 2, 4, ironDark);
            PixelDraw.FillRect(tex, 17, 20, 2, 4, ironDark);
            // Glowing ember coals in the cup
            PixelDraw.FillRect(tex, 10, 24, 8, 2, coalGlow);
            PixelDraw.FillRect(tex, 11, 25, 6, 1, flameOut);

            // Animated dancing flame parameters per frame (0..5)
            float[] sways = { 0.0f, 1.3f, 2.0f, 0.4f, -1.4f, -1.9f };
            float[] heights = { 0.0f, 2.2f, 3.6f, 1.4f, 2.8f, 0.8f };
            float[] widths = { 1.0f, 0.94f, 0.88f, 1.06f, 0.96f, 1.04f };
            float sway = sways[f];
            float extraH = heights[f];
            float wMul = widths[f];

            // Outer deep crimson-red flame aura
            PixelDraw.FillEllipse(tex, 14f + sway * 0.45f, 32f + extraH * 0.25f, 6.2f * wMul, 8.2f + extraH * 0.45f, flameCrimson);
            // Main orange fire body
            PixelDraw.FillEllipse(tex, 14f + sway * 0.6f, 31.5f + extraH * 0.2f, 4.8f * wMul, 7.0f + extraH * 0.4f, flameOut);
            // Secondary side tongue lick (dances left/right)
            float lickSide = (f % 2 == 0) ? -2.4f : 2.4f;
            PixelDraw.FillEllipse(tex, 14f + lickSide + sway * 0.5f, 35.5f + extraH * 0.35f, 2.1f, 3.8f, flameOut);
            // Bright amber-gold mid-flame
            PixelDraw.FillEllipse(tex, 14f + sway * 0.5f, 30.2f + extraH * 0.15f, 3.4f * wMul, 5.2f + extraH * 0.3f, flameMid);
            // Pointed upper flame tip
            int tipX = Mathf.RoundToInt(14f + sway * 1.15f);
            int tipY = Mathf.RoundToInt(39f + extraH);
            PixelDraw.FillRect(tex, tipX - 1, tipY - 3, 3, 4, flameOut);
            PixelDraw.FillRect(tex, tipX, tipY - 1, 2, 3, flameMid);
            PixelDraw.SetPx(tex, tipX + (sway >= 0f ? 1 : -1), tipY + 2, flameMid);
            // Incandescent core
            PixelDraw.FillEllipse(tex, 14f + sway * 0.2f, 28.2f, 2.0f, 3.2f, flameCore);
            PixelDraw.FillRect(tex, 13, 26, 2, 3, flameHot);

            // Detached dancing spark pixels rising off the flame tip
            int sp1X = Mathf.Clamp(tipX + ((f % 3) - 1) * 2, 4, w - 5);
            int sp1Y = Mathf.Min(h - 3, tipY + 4 + (f % 2) * 2);
            PixelDraw.SetPx(tex, sp1X, sp1Y, flameCore);
            int sp2X = Mathf.Clamp(14 + ((f * 5) % 7) - 3, 4, w - 5);
            int sp2Y = Mathf.Min(h - 2, tipY + 7 - (f % 3));
            PixelDraw.SetPx(tex, sp2X, sp2Y, flameMid);

            tex.Apply();
            return tex;
        }

        /// <summary>
        /// 4-frame crisp flapping castle bat (interior chamber bats with glowing ruby eyes).
        /// </summary>
        public static Texture2D GetCastleBat(int frame)
        {
            if (_batFrames == null)
            {
                _batFrames = new Texture2D[BatFrameCount];
                for (int f = 0; f < BatFrameCount; f++)
                    _batFrames[f] = BuildBatFrame(f, silhouetteOnly: false);
            }
            return _batFrames[Mathf.Abs(frame) % _batFrames.Length];
        }

        /// <summary>
        /// 4-frame nocturnal silhouette bat for bats gliding outside the gothic window across the moon.
        /// </summary>
        public static Texture2D GetWindowSilhouetteBat(int frame)
        {
            if (_windowBatFrames == null)
            {
                _windowBatFrames = new Texture2D[BatFrameCount];
                for (int f = 0; f < BatFrameCount; f++)
                    _windowBatFrames[f] = BuildBatFrame(f, silhouetteOnly: true);
            }
            return _windowBatFrames[Mathf.Abs(frame) % _windowBatFrames.Length];
        }

        private static Texture2D BuildBatFrame(int f, bool silhouetteOnly)
        {
            const int w = 24;
            const int h = 14;
            Texture2D tex = PixelDraw.CreateBlank(w, h);
            Color dark = silhouetteOnly ? PixelDraw.Hex("#090411") : PixelDraw.Hex("#0d0616");
            Color mid = silhouetteOnly ? PixelDraw.Hex("#160a24") : PixelDraw.Hex("#2b1542");
            Color eye = PixelDraw.Hex("#ff3d68");

            // Body & pointed ears
            PixelDraw.FillRect(tex, 10, 5, 4, 4, dark);
            PixelDraw.SetPx(tex, 10, 9, dark);
            PixelDraw.SetPx(tex, 13, 9, dark);
            PixelDraw.SetPx(tex, 11, 4, dark);
            PixelDraw.SetPx(tex, 12, 4, dark);
            if (!silhouetteOnly)
            {
                PixelDraw.SetPx(tex, 11, 7, eye);
                PixelDraw.SetPx(tex, 12, 7, eye);
            }

            switch (f)
            {
                case 0: // Wings high upstroke
                    PixelDraw.FillRect(tex, 4, 7, 6, 3, dark);
                    PixelDraw.FillRect(tex, 2, 9, 5, 3, dark);
                    PixelDraw.SetPx(tex, 1, 11, dark);
                    PixelDraw.FillRect(tex, 5, 8, 4, 1, mid);

                    PixelDraw.FillRect(tex, 14, 7, 6, 3, dark);
                    PixelDraw.FillRect(tex, 17, 9, 5, 3, dark);
                    PixelDraw.SetPx(tex, 22, 11, dark);
                    PixelDraw.FillRect(tex, 15, 8, 4, 1, mid);
                    break;

                case 1: // Wide horizontal glide
                    PixelDraw.FillRect(tex, 2, 6, 8, 3, dark);
                    PixelDraw.FillRect(tex, 1, 7, 3, 2, dark);
                    PixelDraw.FillRect(tex, 4, 7, 5, 1, mid);

                    PixelDraw.FillRect(tex, 14, 6, 8, 3, dark);
                    PixelDraw.FillRect(tex, 20, 7, 3, 2, dark);
                    PixelDraw.FillRect(tex, 15, 7, 5, 1, mid);
                    break;

                case 2: // Deep downstroke
                    PixelDraw.FillRect(tex, 4, 4, 6, 3, dark);
                    PixelDraw.FillRect(tex, 2, 2, 5, 3, dark);
                    PixelDraw.SetPx(tex, 1, 1, dark);
                    PixelDraw.FillRect(tex, 5, 5, 4, 1, mid);

                    PixelDraw.FillRect(tex, 14, 4, 6, 3, dark);
                    PixelDraw.FillRect(tex, 17, 2, 5, 3, dark);
                    PixelDraw.SetPx(tex, 22, 1, dark);
                    PixelDraw.FillRect(tex, 15, 5, 4, 1, mid);
                    break;

                default: // Mid-upstroke recovery
                    PixelDraw.FillRect(tex, 3, 6, 7, 2, dark);
                    PixelDraw.FillRect(tex, 2, 8, 4, 2, dark);
                    PixelDraw.FillRect(tex, 5, 7, 4, 1, mid);

                    PixelDraw.FillRect(tex, 14, 6, 7, 2, dark);
                    PixelDraw.FillRect(tex, 18, 8, 4, 2, dark);
                    PixelDraw.FillRect(tex, 15, 7, 4, 1, mid);
                    break;
            }

            tex.Apply();
            return tex;
        }

        private static float EllipDist(float x, float y, float cx, float cy, float rx, float ry)
        {
            float dx = (x - cx) / rx;
            float dy = (y - cy) / ry;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        private static void FillWrappedRect(Texture2D tex, int w, int h, int x, int y, int rw, int rh, Color c)
        {
            for (int dy = 0; dy < rh; dy++)
            {
                int py = (y + dy) % h;
                if (py < 0) py += h;
                for (int dx = 0; dx < rw; dx++)
                {
                    int px = (x + dx) % w;
                    if (px < 0) px += w;
                    tex.SetPixel(px, py, c);
                }
            }
        }

        private static void SetWrappedPx(Texture2D tex, int w, int h, int x, int y, Color c)
        {
            int px = x % w;
            if (px < 0) px += w;
            int py = y % h;
            if (py < 0) py += h;
            tex.SetPixel(px, py, c);
        }
    }
}
