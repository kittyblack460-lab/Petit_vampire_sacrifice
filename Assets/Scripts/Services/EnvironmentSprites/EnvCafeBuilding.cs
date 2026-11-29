using UnityEngine;
using static CrimsonCampus.EnvSpriteShared;
using static CrimsonCampus.EnvBuildingDecor;

namespace CrimsonCampus
{
    /// <summary>Campus cafe building sprite renderer.</summary>
    internal static class EnvCafeBuilding
    {
        internal static void DrawCafeBuilding(Texture2D tex, int w, int h, BuildingData b)
        {
            int wallTop = 78;
            int roofH = h - wallTop;
            int cx = w / 2;

            // Warm dark-brick lower wall & timber-framed upper facade
            DrawStoneWallCourses(tex, 4, 4, w - 8, 42, b.WallColor, 6, 12, 201);
            DrawStoneWallCourses(tex, 4, 46, w - 8, wallTop - 46, PixelDraw.Hex("#6e213e"), 8, 16, 209);
            PixelDraw.FillRect(tex, 2, 0, w - 4, 5, PixelDraw.Hex("#3a1524"));

            // Warm dark timber beams & half-timber framing
            Color timber = PixelDraw.Hex("#381520");
            Color timberLit = PixelDraw.Hex("#5c2635");
            PixelDraw.FillRect(tex, 4, 44, w - 8, 4, timber);
            PixelDraw.FillRect(tex, 4, 47, w - 8, 1, timberLit);
            for (int bx = 4; bx <= w - 8; bx += 38)
            {
                PixelDraw.FillRect(tex, bx, 4, 4, wallTop - 4, timber);
                PixelDraw.FillRect(tex, bx, 4, 1, wallTop - 4, timberLit);
            }

            // Cozy deep-plum bistro roof with shingles
            DrawRoofShingles(tex, 1, wallTop, w - 2, roofH - 4, b.RoofColor, b.TrimColor, 221);
            PixelDraw.FillRect(tex, 0, wallTop - 3, w, 3, new Color(0.05f, 0.01f, 0.06f, 0.55f));
            PixelDraw.FillRect(tex, 0, wallTop, w, 3, b.TrimColor);

            // Warm golden arched bistro windows with crimson curtains
            int[] winXs = { 16, 52, w - 82, w - 46 };
            foreach (int wx in winXs)
            {
                DrawGothicWindow(tex, wx, 14, 28, 28, timber, PixelDraw.Hex("#c08497"),
                    PixelDraw.Hex("#fb923c"), PixelDraw.Hex("#fff7ed"), true, true);
            }

            // Grand Cafe Entrance
            DrawGrandEntrance(tex, cx, 26, 28, timber, PixelDraw.Hex("#4c1629"), PixelDraw.Hex("#fde68a"), true, true);

            // Iconic Red-and-Cream Striped Scalloped Cafe Awning stretching across front!
            int awY = 44;
            int awH = 14;
            Color stripeRed = PixelDraw.Hex("#be123c");
            Color stripeRedDark = PixelDraw.Hex("#881337");
            Color stripeCream = PixelDraw.Hex("#fff1f2");
            Color stripeCreamShade = PixelDraw.Hex("#fecdd3");
            PixelDraw.FillRectBlend(tex, 6, awY - 4, w - 12, 4, new Color(0.04f, 0.01f, 0.06f, 0.45f));
            for (int ax = 6; ax < w - 6; ax++)
            {
                int stripeIdx = (ax - 6) / 8;
                bool isRed = (stripeIdx % 2 == 0);
                int localX = (ax - 6) % 8;
                int scallop = (localX == 0 || localX == 7) ? 1 : 0;
                for (int dy = scallop; dy < awH; dy++)
                {
                    float shade = dy / (float)awH;
                    Color c = isRed
                        ? Color.Lerp(stripeRedDark, stripeRed, shade)
                        : Color.Lerp(stripeCreamShade, stripeCream, shade);
                    if (dy == scallop) c = OutlineDark;
                    if (dy == awH - 1) c = PixelDraw.Tint(c, Color.white, 0.15f);
                    PixelDraw.SetPx(tex, ax, awY + dy, c);
                }
            }
            PixelDraw.FillRect(tex, 5, awY + awH, w - 10, 2, timber);

            // Glowing Neon-Style Crescent Moon & Teacup Sign on Roof/Upper Facade
            int signW = 78;
            int signH = 26;
            int sx = cx - signW / 2;
            int sy = wallTop - 4;
            PixelDraw.FillRect(tex, sx - 2, sy - 2, signW + 4, signH + 4, OutlineDark);
            PixelDraw.FillRect(tex, sx, sy, signW, signH, PixelDraw.Hex("#1e0b29"));
            PixelDraw.DrawRectOutline(tex, sx + 1, sy + 1, signW - 2, signH - 2, PixelDraw.Hex("#fb7185"));
            PixelDraw.DrawRectOutline(tex, sx + 2, sy + 2, signW - 4, signH - 4, PixelDraw.Hex("#fda4af"));

            // Glowing Crescent Moon (left of sign)
            int moonX = sx + 22;
            int moonY = sy + 13;
            PixelDraw.FillCircle(tex, moonX, moonY, 7.5f, PixelDraw.Hex("#fde68a"));
            PixelDraw.FillCircle(tex, moonX + 3.2f, moonY + 1.2f, 6.2f, PixelDraw.Hex("#1e0b29"));
            PixelDraw.AddRadialGlow(tex, moonX - 1f, moonY, 12f, new Color(1f, 0.90f, 0.50f, 0.34f), 2f);

            // Glowing Teacup & rising steam curls (right of sign)
            int cupX = sx + 48;
            int cupY = sy + 6;
            PixelDraw.FillRect(tex, cupX, cupY, 14, 9, PixelDraw.Hex("#fda4af"));
            PixelDraw.FillRect(tex, cupX + 1, cupY + 1, 12, 7, PixelDraw.Hex("#fff1f2"));
            PixelDraw.FillRect(tex, cupX - 2, cupY - 1, 18, 2, PixelDraw.Hex("#fb7185"));
            // Handle
            PixelDraw.DrawRectOutline(tex, cupX + 14, cupY + 2, 4, 5, PixelDraw.Hex("#fda4af"));
            // Steam wisps
            PixelDraw.SetPx(tex, cupX + 4, cupY + 11, PixelDraw.Hex("#ffedd5"));
            PixelDraw.SetPx(tex, cupX + 5, cupY + 12, PixelDraw.Hex("#ffedd5"));
            PixelDraw.SetPx(tex, cupX + 4, cupY + 14, PixelDraw.Hex("#fda4af"));
            PixelDraw.SetPx(tex, cupX + 9, cupY + 11, PixelDraw.Hex("#ffedd5"));
            PixelDraw.SetPx(tex, cupX + 10, cupY + 13, PixelDraw.Hex("#ffedd5"));
            PixelDraw.SetPx(tex, cupX + 9, cupY + 15, PixelDraw.Hex("#fda4af"));
            PixelDraw.AddRadialGlow(tex, cupX + 7f, cupY + 6f, 13f, new Color(1f, 0.55f, 0.72f, 0.30f), 2f);

            // Warm Festoon String Lights draped across upper eaves!
            for (int seg = 0; seg < 4; seg++)
            {
                int xA = 8 + seg * ((w - 16) / 4);
                int xB = 8 + (seg + 1) * ((w - 16) / 4);
                int span = xB - xA;
                for (int dx = 0; dx <= span; dx++)
                {
                    float u = (dx / (float)span) * 2f - 1f;
                    int ly = (wallTop - 4) - Mathf.RoundToInt((1f - u * u) * 7f);
                    PixelDraw.SetPx(tex, xA + dx, ly, OutlineDark);
                    if (dx > 3 && dx < span - 3 && dx % 9 == 0)
                    {
                        Color bulb = ((seg + dx) % 2 == 0) ? PixelDraw.Hex("#fef08a") : PixelDraw.Hex("#fda4af");
                        PixelDraw.FillRect(tex, xA + dx - 1, ly - 2, 3, 3, bulb);
                        PixelDraw.SetPx(tex, xA + dx, ly - 1, Color.white);
                        PixelDraw.AddRadialGlow(tex, xA + dx, ly - 1, 6f, new Color(bulb.r, bulb.g, bulb.b, 0.30f), 2f);
                    }
                }
            }

            PixelDraw.DrawRectOutline(tex, 4, 0, w - 8, wallTop, OutlineDark);
        }

    }
}
