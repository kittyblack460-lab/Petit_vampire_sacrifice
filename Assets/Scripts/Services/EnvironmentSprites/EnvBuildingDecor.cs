using UnityEngine;
using static CrimsonCampus.EnvSpriteShared;

namespace CrimsonCampus
{
    /// <summary>Shared architectural drawing helpers for campus buildings.</summary>
    internal static class EnvBuildingDecor
    {
        internal static void DrawStoneWallCourses(Texture2D tex, int x, int y, int w, int h, Color wallBase, int courseH, int blockW, int seed)
        {
            Color mortar = PixelDraw.Shade(wallBase, 0.56f);
            Color wallLight = PixelDraw.Tint(wallBase, Color.white, 0.14f);
            Color wallDark = PixelDraw.Shade(wallBase, 0.82f);

            PixelDraw.FillRect(tex, x, y, w, h, wallBase);

            int rows = Mathf.CeilToInt(h / (float)courseH);
            for (int r = 0; r < rows; r++)
            {
                int ry = y + r * courseH;
                int offset = (r % 2 == 0) ? 0 : blockW / 2;
                int cols = Mathf.CeilToInt((w + blockW) / (float)blockW);

                for (int c = -1; c < cols; c++)
                {
                    int bx = x + c * blockW + offset;
                    float rnd = PixelDraw.Hash01(c + 30, r + 10, seed);
                    Color bCol = rnd < 0.30f ? wallDark : (rnd > 0.72f ? wallLight : wallBase);

                    int x0 = Mathf.Max(x, bx);
                    int x1 = Mathf.Min(x + w, bx + blockW - 1);
                    int y0 = Mathf.Max(y, ry);
                    int y1 = Mathf.Min(y + h, ry + courseH - 1);
                    if (x1 > x0 && y1 > y0)
                    {
                        PixelDraw.FillRect(tex, x0, y0, x1 - x0, y1 - y0, bCol);
                        // Subtle top moonlit bevel
                        PixelDraw.FillRect(tex, x0, y1 - 1, x1 - x0, 1, PixelDraw.Tint(bCol, Color.white, 0.08f));
                    }

                    // Vertical mortar seam
                    int seamX = bx + blockW - 1;
                    if (seamX >= x && seamX < x + w)
                        PixelDraw.FillRect(tex, seamX, y0, 1, Mathf.Max(0, y1 - y0), mortar);
                }

                // Horizontal mortar seam
                if (ry >= y && ry < y + h)
                    PixelDraw.FillRect(tex, x, ry, w, 1, mortar);
            }
        }

        internal static void DrawRoofShingles(Texture2D tex, int x, int y, int w, int h, Color roofBase, Color ridgeColor, int seed)
        {
            Color roofDark = PixelDraw.Shade(roofBase, 0.62f);
            Color roofLit = PixelDraw.Tint(roofBase, PixelDraw.Hex("#94a3b8"), 0.22f);

            for (int py = y; py < y + h; py++)
            {
                float t = (py - y) / (float)Mathf.Max(1, h - 1);
                Color rowBase = Color.Lerp(roofDark, roofLit, t * 0.75f);
                int row = (py - y) / 5;
                int localY = (py - y) % 5;
                int xShift = (row % 2 == 0) ? 0 : 4;

                for (int px = x; px < x + w; px++)
                {
                    int localX = Mod(px - x + xShift, 8);
                    Color col = rowBase;
                    if (localY == 0) col = roofDark;
                    else if (localX == 0) col = PixelDraw.Shade(rowBase, 0.78f);
                    else if (localY == 4) col = PixelDraw.Tint(rowBase, Color.white, 0.09f);
                    else if (PixelDraw.Hash01((px + xShift) / 8, row, seed) > 0.72f)
                        col = PixelDraw.Tint(rowBase, Color.white, 0.06f);

                    PixelDraw.SetPx(tex, px, py, col);
                }
            }

            // Roof ridge highlight
            PixelDraw.FillRect(tex, x, y + h - 3, w, 2, ridgeColor);
            PixelDraw.FillRect(tex, x, y + h - 1, w, 1, OutlineDark);
        }

        internal static void DrawGothicWindow(Texture2D tex, int x, int y, int w, int h, Color frameCol, Color sillCol, Color glowBottom, Color glowTop, bool pointedArch = true, bool hasCurtains = false)
        {
            // Outer dark casing
            PixelDraw.FillRect(tex, x - 2, y - 2, w + 4, h + 3, OutlineDark);
            PixelDraw.FillRect(tex, x - 1, y - 1, w + 2, h + 1, frameCol);

            // Warm interior glass gradient
            int archStart = pointedArch ? (h * 2) / 3 : h;
            for (int dy = 0; dy < h; dy++)
            {
                float t = dy / (float)Mathf.Max(1, h - 1);
                Color glassCol = Color.Lerp(glowBottom, glowTop, t);
                int inset = 0;
                if (pointedArch && dy >= archStart)
                {
                    float at = (dy - archStart) / (float)Mathf.Max(1, h - archStart);
                    inset = Mathf.FloorToInt(at * at * (w * 0.5f));
                }
                for (int dx = inset; dx < w - inset; dx++)
                {
                    Color c = glassCol;
                    if (hasCurtains && (dx < 2 || dx >= w - 2) && dy > 2)
                        c = PixelDraw.Hex("#7f1d1d");
                    else if (hasCurtains && (dx == 2 || dx == w - 3) && dy > h / 2)
                        c = PixelDraw.Hex("#991b1b");
                    PixelDraw.SetPx(tex, x + dx, y + dy, c);
                }
            }

            // Window mullions (cross panes)
            int midX = x + w / 2;
            PixelDraw.FillRect(tex, midX, y, 1, h - (pointedArch ? 2 : 0), frameCol);
            PixelDraw.FillRect(tex, x, y + h / 3, w, 1, frameCol);
            PixelDraw.FillRect(tex, x, y + (h * 2) / 3, w, 1, frameCol);

            // Subtle glass specular sparkle
            PixelDraw.SetPx(tex, x + 2, y + h / 2 + 1, Color.white);
            PixelDraw.SetPx(tex, x + 3, y + h / 2 + 2, new Color(1f, 1f, 1f, 0.7f));

            // Carved stone sill
            PixelDraw.FillRect(tex, x - 3, y - 3, w + 6, 3, sillCol);
            PixelDraw.FillRect(tex, x - 3, y - 3, w + 6, 1, OutlineDark);
            PixelDraw.FillRect(tex, x - 2, y - 1, w + 4, 1, PixelDraw.Tint(sillCol, Color.white, 0.25f));

            // Soft outer window light bleed
            PixelDraw.AddRadialGlow(tex, x + w * 0.5f, y + h * 0.45f, Mathf.Max(w, h) * 0.85f, new Color(glowBottom.r, glowBottom.g, glowBottom.b, 0.16f), 2.2f);
        }

        internal static void DrawGrandEntrance(Texture2D tex, int centerX, int doorW, int doorH, Color frameCol, Color doorCol, Color trimCol, bool arched = true, bool hasTransom = false)
        {
            int x0 = centerX - doorW / 2;
            // Stone steps at bottom
            PixelDraw.FillRect(tex, x0 - 6, 0, doorW + 12, 3, PixelDraw.Hex("#3b304f"));
            PixelDraw.FillRect(tex, x0 - 6, 2, doorW + 12, 1, PixelDraw.Hex("#6b5c87"));
            PixelDraw.FillRect(tex, x0 - 4, 3, doorW + 8, 3, PixelDraw.Hex("#4b3e63"));
            PixelDraw.FillRect(tex, x0 - 4, 5, doorW + 8, 1, PixelDraw.Hex("#7e6f9c"));

            int baseY = 6;
            // Heavy carved door surround
            PixelDraw.FillRect(tex, x0 - 4, baseY, doorW + 8, doorH + 4, OutlineDark);
            PixelDraw.FillRect(tex, x0 - 3, baseY, doorW + 6, doorH + 3, frameCol);
            PixelDraw.FillRect(tex, x0 - 3, baseY, 2, doorH + 3, PixelDraw.Tint(frameCol, Color.white, 0.18f));

            // Door wood leaves
            Color doorDark = PixelDraw.Shade(doorCol, 0.65f);
            Color doorLit = PixelDraw.Tint(doorCol, Color.white, 0.12f);
            for (int dy = 0; dy < doorH; dy++)
            {
                int inset = 0;
                if (arched && dy > doorH - 8)
                {
                    float t = (dy - (doorH - 8)) / 8f;
                    inset = Mathf.FloorToInt(t * t * (doorW * 0.4f));
                }
                for (int dx = inset; dx < doorW - inset; dx++)
                {
                    Color c = ((dx % 4) == 0) ? doorDark : doorCol;
                    if (dx == inset || dx == doorW - inset - 1) c = doorDark;
                    PixelDraw.SetPx(tex, x0 + dx, baseY + dy, c);
                }
            }

            // Double-door center seam & recessed wood panels
            PixelDraw.FillRect(tex, centerX, baseY, 1, doorH - 2, OutlineDark);
            int panelW = (doorW / 2) - 4;
            if (panelW >= 3)
            {
                PixelDraw.DrawRectOutline(tex, x0 + 2, baseY + 3, panelW, 8, doorLit);
                PixelDraw.DrawRectOutline(tex, centerX + 2, baseY + 3, panelW, 8, doorLit);
                PixelDraw.DrawRectOutline(tex, x0 + 2, baseY + 13, panelW, 8, doorLit);
                PixelDraw.DrawRectOutline(tex, centerX + 2, baseY + 13, panelW, 8, doorLit);
            }

            // Brass / gold ring handles
            PixelDraw.FillRect(tex, centerX - 3, baseY + 11, 2, 2, trimCol);
            PixelDraw.FillRect(tex, centerX + 2, baseY + 11, 2, 2, trimCol);

            // Illuminated fanlight transom above door
            if (hasTransom)
            {
                int ty = baseY + doorH - 6;
                for (int dy = 0; dy < 6; dy++)
                {
                    int span = Mathf.RoundToInt(Mathf.Sqrt(Mathf.Max(0f, 1f - (dy / 6f) * (dy / 6f))) * (doorW * 0.45f));
                    for (int dx = -span; dx <= span; dx++)
                    {
                        Color g = Color.Lerp(PixelDraw.Hex("#fef08a"), PixelDraw.Hex("#f59e0b"), dy / 6f);
                        PixelDraw.SetPx(tex, centerX + dx, ty + dy, g);
                    }
                }
                PixelDraw.DrawLine(tex, centerX, ty, centerX, ty + 5, frameCol);
                PixelDraw.DrawLine(tex, centerX, ty, centerX - 5, ty + 4, frameCol);
                PixelDraw.DrawLine(tex, centerX, ty, centerX + 5, ty + 4, frameCol);
            }
        }

        internal static void DrawIvyCluster(Texture2D tex, int x, int y, int length, int seed, bool withRoses = false)
        {
            Color vine = PixelDraw.Hex("#14532d");
            Color leafDark = PixelDraw.Hex("#166534");
            Color leafLit = PixelDraw.Hex("#22c55e");
            Color rose = PixelDraw.Hex("#e11d48");
            Color roseLit = PixelDraw.Hex("#fda4af");

            int cx = x;
            for (int i = 0; i < length; i++)
            {
                int cy = y - i;
                if (i % 4 == 0) cx += (PixelDraw.Hash01(i, seed, 701) > 0.5f) ? 1 : -1;
                PixelDraw.SetPx(tex, cx, cy, vine);
                if (i % 2 == 0)
                {
                    int side = (i % 4 == 0) ? -1 : 1;
                    PixelDraw.FillRect(tex, cx + side, cy, 2, 2, leafDark);
                    PixelDraw.SetPx(tex, cx + side, cy + 1, leafLit);
                }
                if (withRoses && i % 9 == 4)
                {
                    PixelDraw.FillRect(tex, cx - 1, cy, 3, 2, rose);
                    PixelDraw.SetPx(tex, cx, cy + 1, roseLit);
                }
            }
        }
    }
}
