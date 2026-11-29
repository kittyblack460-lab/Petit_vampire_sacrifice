using UnityEngine;
using static CrimsonCampus.EnvSpriteShared;
using static CrimsonCampus.EnvBuildingDecor;

namespace CrimsonCampus
{
    /// <summary>Campus observatory building sprite renderer.</summary>
    internal static class EnvObservatoryBuilding
    {
        internal static void DrawObservatoryBuilding(Texture2D tex, int w, int h, BuildingData b)
        {
            int wallTop = 66;
            int cx = w / 2;

            // Midnight-slate ashlar stone lower observatory rotunda/wing
            DrawStoneWallCourses(tex, 6, 4, w - 12, wallTop - 4, b.WallColor, 9, 18, 401);
            PixelDraw.FillRect(tex, 4, 0, w - 8, 5, PixelDraw.Hex("#111827"));
            PixelDraw.FillRect(tex, 4, 5, w - 8, 2, b.TrimColor);

            // Silver-slate stone pilasters & upper parapet cornice
            Color silverTrim = PixelDraw.Hex("#93c5fd");
            Color steelMid = PixelDraw.Hex("#334155");
            Color steelDark = PixelDraw.Hex("#1e293b");
            Color steelLit = PixelDraw.Hex("#64748b");
            int[] pilXs = { 8, 46, w - 52, w - 14 };
            foreach (int px in pilXs)
            {
                PixelDraw.FillRect(tex, px, 6, 6, wallTop - 6, steelLit);
                PixelDraw.FillRect(tex, px, 6, 1, wallTop - 6, silverTrim);
                PixelDraw.FillRect(tex, px + 5, 6, 1, wallTop - 6, OutlineDark);
            }

            // Parapet stone balustrade & silver rim above wall
            PixelDraw.FillRect(tex, 4, wallTop - 3, w - 8, 5, steelMid);
            PixelDraw.FillRect(tex, 4, wallTop + 1, w - 8, 2, silverTrim);
            PixelDraw.FillRect(tex, 4, wallTop - 3, w - 8, 1, OutlineDark);

            // Side flat wings with brass celestial railings
            for (int rx = 10; rx < 56; rx += 5)
            {
                PixelDraw.FillRect(tex, rx, wallTop + 3, 2, 6, steelLit);
                PixelDraw.FillRect(tex, w - rx - 2, wallTop + 3, 2, 6, steelLit);
            }
            PixelDraw.FillRect(tex, 8, wallTop + 9, 48, 2, silverTrim);
            PixelDraw.FillRect(tex, w - 56, wallTop + 9, 48, 2, silverTrim);

            // Majestic Rounded Metallic Blue-Steel Observatory Dome rising across the top!
            float domeRx = 62f;
            float domeRy = 58f;
            float domeCy = wallTop + 2f;
            for (int py = wallTop + 2; py < h - 2; py++)
            {
                float dy = (py - domeCy) / domeRy;
                if (dy < 0f || dy > 1f) continue;
                float halfW = Mathf.Sqrt(1f - dy * dy) * domeRx;
                int x0 = Mathf.RoundToInt(cx - halfW);
                int x1 = Mathf.RoundToInt(cx + halfW);

                for (int px = x0; px <= x1; px++)
                {
                    float nx = (px - cx) / Mathf.Max(1f, halfW);
                    // Metallic curved moonlight specular from top-left
                    float light = (-nx * 0.65f + dy * 0.55f);
                    Color domeCol;
                    if (light > 0.45f) domeCol = PixelDraw.Hex("#60a5fa");
                    else if (light > 0.15f) domeCol = PixelDraw.Hex("#3b5b8c");
                    else if (light > -0.25f) domeCol = PixelDraw.Hex("#253858");
                    else domeCol = PixelDraw.Hex("#141e33");

                    // Vertical dome panel ribs
                    if (Mathf.Abs(nx) < 0.03f || Mathf.Abs(Mathf.Abs(nx) - 0.35f) < 0.025f || Mathf.Abs(Mathf.Abs(nx) - 0.70f) < 0.025f)
                        domeCol = PixelDraw.Shade(domeCol, 0.72f);

                    // Horizontal riveted ring seams
                    if ((py - wallTop) % 16 == 0)
                        domeCol = PixelDraw.Tint(domeCol, silverTrim, 0.25f);

                    // Dome outer outline
                    if (px == x0 || px == x1 || py >= h - 4)
                        domeCol = OutlineDark;

                    PixelDraw.SetPx(tex, px, py, domeCol);
                }
            }

            // Open Observatory Shutter Slit + Angled Brass Telescope Barrel Protruding!
            int slitX = cx + 8;
            for (int py = wallTop + 8; py < h - 6; py++)
            {
                float dy = (py - domeCy) / domeRy;
                if (dy > 0.96f) break;
                int sx = slitX + Mathf.RoundToInt(dy * 8f);
                PixelDraw.FillRect(tex, sx - 5, py, 11, 1, PixelDraw.Hex("#070b14"));
                PixelDraw.SetPx(tex, sx - 6, py, silverTrim);
                PixelDraw.SetPx(tex, sx + 6, py, steelLit);
            }

            // Brass telescope barrel angling up-right out of the shutter slit
            Color brassDark = PixelDraw.Hex("#92400e");
            Color brassMid = PixelDraw.Hex("#d97706");
            Color brassLit = PixelDraw.Hex("#fde68a");
            Color lensCyan = PixelDraw.Hex("#38bdf8");
            int tx0 = slitX + 2;
            int ty0 = wallTop + 26;
            int tx1 = slitX + 34;
            int ty1 = wallTop + 56;
            PixelDraw.DrawLine(tex, tx0, ty0, tx1, ty1, OutlineDark, 9);
            PixelDraw.DrawLine(tex, tx0, ty0, tx1, ty1, brassDark, 7);
            PixelDraw.DrawLine(tex, tx0 - 1, ty0 + 1, tx1 - 1, ty1 + 1, brassMid, 4);
            PixelDraw.DrawLine(tex, tx0 - 2, ty0 + 2, tx1 - 2, ty1 + 2, brassLit, 1);
            // Brass rings & gleaming cyan objective lens
            PixelDraw.FillCircle(tex, tx1, ty1, 4.5f, brassLit);
            PixelDraw.FillCircle(tex, tx1 + 1, ty1 + 1, 3.0f, lensCyan);
            PixelDraw.SetPx(tex, tx1 + 1, ty1 + 2, Color.white);
            PixelDraw.AddRadialGlow(tex, tx1 + 1, ty1 + 1, 10f, new Color(0.45f, 0.85f, 1f, 0.35f), 2f);

            // Glowing Cyan Celestial Arched Windows
            int[] winXs = { 20, 62, w - 78, w - 36 };
            foreach (int wx in winXs)
            {
                DrawGothicWindow(tex, wx, 18, 16, 34, steelDark, silverTrim,
                    PixelDraw.Hex("#38bdf8"), PixelDraw.Hex("#e0f2fe"), true, false);
            }

            // Carved Silver Star & Constellation Stone Reliefs on wall piers
            int[] starXs = { 32, w - 32 };
            foreach (int sx in starXs)
            {
                PixelDraw.DrawLine(tex, sx - 4, 57, sx + 4, 57, silverTrim);
                PixelDraw.DrawLine(tex, sx, 53, sx, 61, silverTrim);
                PixelDraw.SetPx(tex, sx, 57, Color.white);
                PixelDraw.SetPx(tex, sx - 8, 55, PixelDraw.Hex("#bae6fd"));
                PixelDraw.SetPx(tex, sx + 7, 59, PixelDraw.Hex("#bae6fd"));
            }

            // Heavy iron-bound Observatory Double Doors
            DrawGrandEntrance(tex, cx, 26, 28, silverTrim, PixelDraw.Hex("#1e293b"), PixelDraw.Hex("#7dd3fc"), true, true);

            PixelDraw.DrawRectOutline(tex, 6, 0, w - 12, wallTop, OutlineDark);
        }

    }
}
