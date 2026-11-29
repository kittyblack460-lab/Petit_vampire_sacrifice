using System.Collections.Generic;
using UnityEngine;
using static CrimsonCampus.EnvSpriteShared;

namespace CrimsonCampus
{
    /// <summary>Grass, cobble and kerb tiles.</summary>
    internal static class EnvTerrainSprites
    {
        // =====================================================================
        // 1. SEAMLESS NIGHT-GRASS TILE (128x128, ppu=16)
        // =====================================================================
        public static Sprite GetGrassTileSprite()
        {
            const string key = "env_grass_128";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            const int S = 128;
            Texture2D tex = PixelDraw.CreateBlank(S, S, FilterMode.Point, TextureWrapMode.Repeat);

            Color gDeep = PixelDraw.Hex("#10221e");
            Color gBase = PixelDraw.Hex("#152c25");
            Color gMid = PixelDraw.Hex("#1b372e");
            Color gMoss = PixelDraw.Hex("#214235");
            Color gTeal = PixelDraw.Hex("#142a2c");
            Color bladeLit = PixelDraw.Hex("#2b5645");
            Color bladeDark = PixelDraw.Hex("#0c1a17");
            Color clover = PixelDraw.Hex("#366c55");
            Color flowerWhite = PixelDraw.Hex("#cbd5e1");
            Color flowerLavender = PixelDraw.Hex("#c4b5fd");
            Color petalRed = PixelDraw.Hex("#be123c");
            Color petalPink = PixelDraw.Hex("#fb7185");

            // Seamless layered mossy ground with subtle ordered dithering
            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float nLarge = ValueNoiseWrap(x, y, S, 16, 11);
                    float nMed = ValueNoiseWrap(x, y, S, 8, 29);
                    float nFine = PixelDraw.Hash01(x, y, 47);
                    float v = nLarge * 0.58f + nMed * 0.30f + nFine * 0.12f;
                    bool dither = ((x + y) & 1) == 0;

                    Color col;
                    if (v < 0.34f) col = dither && v > 0.27f ? gBase : gDeep;
                    else if (v < 0.48f) col = dither && nMed > 0.55f ? gTeal : gBase;
                    else if (v < 0.68f) col = dither && v > 0.61f ? gMoss : gMid;
                    else col = dither ? gMoss : gMid;

                    tex.SetPixel(x, y, col);
                }
            }

            // Grass blade tufts (wrapped cleanly across tile boundaries)
            for (int i = 0; i < 110; i++)
            {
                int bx = Mathf.FloorToInt(PixelDraw.Hash01(i, 3, 101) * S);
                int by = Mathf.FloorToInt(PixelDraw.Hash01(i, 7, 101) * S);
                int style = i % 3;

                // Dark root shadow
                SetPxWrap(tex, bx, by, bladeDark);
                SetPxWrap(tex, bx + 1, by, bladeDark);

                if (style == 0)
                {
                    SetPxWrap(tex, bx - 1, by + 1, gMoss);
                    SetPxWrap(tex, bx, by + 1, bladeLit);
                    SetPxWrap(tex, bx + 1, by + 1, gMoss);
                    SetPxWrap(tex, bx - 1, by + 2, bladeLit);
                    SetPxWrap(tex, bx + 2, by + 2, bladeLit);
                }
                else if (style == 1)
                {
                    SetPxWrap(tex, bx, by + 1, bladeLit);
                    SetPxWrap(tex, bx + 1, by + 1, gMoss);
                    SetPxWrap(tex, bx, by + 2, bladeLit);
                    SetPxWrap(tex, bx + 2, by + 1, bladeLit);
                }
                else
                {
                    SetPxWrap(tex, bx - 1, by + 1, bladeLit);
                    SetPxWrap(tex, bx + 1, by + 1, bladeLit);
                    SetPxWrap(tex, bx, by + 2, clover);
                }
            }

            // Occasional tiny moonlit clover & wildflowers
            for (int i = 0; i < 14; i++)
            {
                int fx = Mathf.FloorToInt(PixelDraw.Hash01(i, 13, 211) * S);
                int fy = Mathf.FloorToInt(PixelDraw.Hash01(i, 19, 211) * S);
                SetPxWrap(tex, fx, fy, clover);
                SetPxWrap(tex, fx + 1, fy, gMoss);
                SetPxWrap(tex, fx, fy + 1, (i % 2 == 0) ? flowerLavender : flowerWhite);
            }

            // Scattered tiny fallen crimson sakura petals
            for (int i = 0; i < 11; i++)
            {
                int px = Mathf.FloorToInt(PixelDraw.Hash01(i, 23, 307) * S);
                int py = Mathf.FloorToInt(PixelDraw.Hash01(i, 31, 307) * S);
                SetPxWrap(tex, px, py, petalRed);
                SetPxWrap(tex, px + 1, py + (i % 2), petalPink);
            }

            Sprite sp = PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
            SpriteCache[key] = sp;
            return sp;
        }

        // =====================================================================
        // 2. SEAMLESS GOTHIC COBBLE & PLAZA MOSAIC TILE (64x64, ppu=16)
        // =====================================================================
        public static Sprite GetCobbleTileSprite(bool isPlaza = false)
        {
            string key = isPlaza ? "env_cobble_plaza" : "env_cobble_path";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            const int S = 64;
            Texture2D tex = PixelDraw.CreateBlank(S, S, FilterMode.Point, TextureWrapMode.Repeat);

            Color mortar = PixelDraw.Hex("#181224");
            Color stoneDark = PixelDraw.Hex("#282038");
            Color stoneMid = PixelDraw.Hex("#362c49");
            Color stoneLight = PixelDraw.Hex("#473b5e");
            Color bevelLit = PixelDraw.Hex("#63557e");
            Color moss = PixelDraw.Hex("#224938");
            Color crimsonSlate = PixelDraw.Hex("#4a223b");
            Color crimsonLit = PixelDraw.Hex("#6d3154");

            PixelDraw.FillRect(tex, 0, 0, S, S, mortar);

            if (!isPlaza)
            {
                // 8 staggered rows of weathered gothic cobblestones (each 8px tall, widths 16/12/20)
                int[] rowWidthsA = { 16, 16, 16, 16 };
                int[] rowWidthsB = { 14, 18, 16, 16 };
                for (int row = 0; row < 8; row++)
                {
                    int y0 = row * 8;
                    int[] widths = (row % 2 == 0) ? rowWidthsA : rowWidthsB;
                    int offset = (row % 2 == 0) ? 0 : 8;
                    int xCur = offset;
                    for (int colIdx = 0; colIdx < widths.Length; colIdx++)
                    {
                        int bw = widths[colIdx];
                        int bh = 8;
                        float h = PixelDraw.Hash01(colIdx + row * 7, row, 503);
                        Color baseStone = h < 0.33f ? stoneDark : (h < 0.74f ? stoneMid : stoneLight);
                        Color topBevel = PixelDraw.Tint(baseStone, bevelLit, 0.55f);
                        Color botShade = PixelDraw.Shade(baseStone, 0.78f);

                        for (int dy = 1; dy < bh; dy++)
                        {
                            for (int dx = 1; dx < bw; dx++)
                            {
                                // Rounded stone corners
                                if ((dx == 1 || dx == bw - 1) && (dy == 1 || dy == bh - 1))
                                    continue;

                                Color pxCol = baseStone;
                                if (dy == bh - 1 || dx == 1) pxCol = topBevel;
                                else if (dy == 1 || dx == bw - 1) pxCol = botShade;
                                else if (PixelDraw.Hash01(xCur + dx, y0 + dy, 521) > 0.86f)
                                    pxCol = PixelDraw.Shade(baseStone, 0.90f);

                                SetPxWrap(tex, xCur + dx, y0 + dy, pxCol);
                            }
                        }

                        // Occasional tiny crack
                        if (h > 0.78f)
                        {
                            SetPxWrap(tex, xCur + bw / 2, y0 + 4, mortar);
                            SetPxWrap(tex, xCur + bw / 2 + 1, y0 + 3, mortar);
                        }
                        // Occasional moss speck in mortar
                        if (h < 0.24f)
                        {
                            SetPxWrap(tex, xCur, y0 + 1, moss);
                            SetPxWrap(tex, xCur + 1, y0, moss);
                        }

                        xCur += bw;
                    }
                }
            }
            else
            {
                // Ornate courtyard flagstone & diamond mosaic (2x2 grid of 32x32 gothic motifs)
                for (int ty = 0; ty < 2; ty++)
                {
                    for (int tx = 0; tx < 2; tx++)
                    {
                        int ox = tx * 32;
                        int oy = ty * 32;

                        // Outer 32x32 chamfered flagstone border
                        for (int dy = 1; dy < 31; dy++)
                        {
                            for (int dx = 1; dx < 31; dx++)
                            {
                                int cx = Mathf.Abs(dx - 15);
                                int cy = Mathf.Abs(dy - 15);
                                int manhattan = cx + cy;

                                Color col;
                                if (manhattan == 9 || manhattan == 10)
                                {
                                    col = mortar;
                                }
                                else if (manhattan < 9)
                                {
                                    // Central gothic crimson-slate diamond inset
                                    bool isBorder = (manhattan == 8);
                                    bool isCore = (manhattan <= 2);
                                    col = isCore ? bevelLit : (isBorder ? crimsonLit : crimsonSlate);
                                    if (dx < 15 && dy > 15 && manhattan == 7) col = PixelDraw.Tint(crimsonLit, bevelLit, 0.4f);
                                }
                                else if (cx == 15 || cy == 15)
                                {
                                    // Cross joints between corner slabs
                                    col = mortar;
                                }
                                else
                                {
                                    bool checker = ((tx + ty + (dx > 15 ? 1 : 0) + (dy > 15 ? 1 : 0)) & 1) == 0;
                                    col = checker ? stoneMid : stoneLight;
                                    // Subtle top-left bevels on each sub-slab
                                    if (dy == 30 || dx == 1 || (dy == 14 && manhattan > 10) || (dx == 16 && manhattan > 10))
                                        col = bevelLit;
                                    else if (dy == 1 || dx == 30 || (dy == 16 && manhattan > 10) || (dx == 14 && manhattan > 10))
                                        col = stoneDark;
                                    else if (PixelDraw.Hash01(ox + dx, oy + dy, 613) > 0.90f)
                                        col = PixelDraw.Shade(col, 0.88f);
                                }

                                tex.SetPixel(ox + dx, oy + dy, col);
                            }
                        }

                        // Tiny corner diamond studs where 4 flagstones meet
                        for (int dy = -2; dy <= 2; dy++)
                        {
                            for (int dx = -2; dx <= 2; dx++)
                            {
                                if (Mathf.Abs(dx) + Mathf.Abs(dy) <= 2)
                                {
                                    Color c = (Mathf.Abs(dx) + Mathf.Abs(dy) <= 1) ? crimsonLit : mortar;
                                    SetPxWrap(tex, ox + dx, oy + dy, c);
                                }
                            }
                        }
                    }
                }
            }

            Sprite sp = PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
            SpriteCache[key] = sp;
            return sp;
        }

        // =====================================================================
        // 3. STONE KERB PATH BORDER (32x8 horiz / 8x32 vert, ppu=16)
        // =====================================================================
        public static Sprite GetPathBorderSprite(bool horizontal)
        {
            string key = horizontal ? "env_kerb_h" : "env_kerb_v";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            int w = horizontal ? 32 : 8;
            int h = horizontal ? 8 : 32;
            Texture2D tex = PixelDraw.CreateBlank(w, h, FilterMode.Point, TextureWrapMode.Repeat);

            Color edgeDark = PixelDraw.Hex("#140e1f");
            Color kerbDark = PixelDraw.Hex("#3a2f4d");
            Color kerbMid = PixelDraw.Hex("#54466b");
            Color kerbLit = PixelDraw.Hex("#7c6c96");
            Color moss = PixelDraw.Hex("#254f3c");

            if (horizontal)
            {
                PixelDraw.FillRect(tex, 0, 0, w, 1, new Color(0.03f, 0.01f, 0.06f, 0.5f));
                PixelDraw.FillRect(tex, 0, 1, w, 1, edgeDark);
                PixelDraw.FillRect(tex, 0, 2, w, 2, kerbDark);
                PixelDraw.FillRect(tex, 0, 4, w, 2, kerbMid);
                PixelDraw.FillRect(tex, 0, 6, w, 1, kerbLit);
                PixelDraw.FillRect(tex, 0, 7, w, 1, edgeDark);

                // Stone joints every 8px
                for (int x = 0; x < w; x += 8)
                {
                    PixelDraw.FillRect(tex, x, 1, 1, 6, edgeDark);
                    PixelDraw.SetPx(tex, x + 1, 6, PixelDraw.Tint(kerbLit, Color.white, 0.18f));
                }
                PixelDraw.SetPx(tex, 15, 2, moss);
                PixelDraw.SetPx(tex, 16, 1, moss);
            }
            else
            {
                PixelDraw.FillRect(tex, 0, 0, 1, h, edgeDark);
                PixelDraw.FillRect(tex, 1, 0, 1, h, kerbLit);
                PixelDraw.FillRect(tex, 2, 0, 2, h, kerbMid);
                PixelDraw.FillRect(tex, 4, 0, 2, h, kerbDark);
                PixelDraw.FillRect(tex, 6, 0, 1, h, edgeDark);
                PixelDraw.FillRect(tex, 7, 0, 1, h, new Color(0.03f, 0.01f, 0.06f, 0.5f));

                for (int y = 0; y < h; y += 8)
                {
                    PixelDraw.FillRect(tex, 1, y, 6, 1, edgeDark);
                    PixelDraw.SetPx(tex, 1, y + 7, PixelDraw.Tint(kerbLit, Color.white, 0.18f));
                }
                PixelDraw.SetPx(tex, 5, 16, moss);
                PixelDraw.SetPx(tex, 6, 17, moss);
            }

            Sprite sp = PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
            SpriteCache[key] = sp;
            return sp;
        }

    }
}
