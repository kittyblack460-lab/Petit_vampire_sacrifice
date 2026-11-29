using UnityEngine;
using static CrimsonCampus.EnvSpriteShared;
using static CrimsonCampus.EnvBuildingDecor;

namespace CrimsonCampus
{
    /// <summary>Campus dorms building sprite renderer.</summary>
    internal static class EnvDormsBuilding
    {
        internal static void DrawDormsBuilding(Texture2D tex, int w, int h, BuildingData b)
        {
            int wallTop = 82;
            int roofH = h - wallTop;
            int cx = w / 2;

            // Ornate Crimson Victorian Brick Mansion facade
            DrawStoneWallCourses(tex, 4, 5, w - 8, wallTop - 5, b.WallColor, 7, 14, 301);
            PixelDraw.FillRect(tex, 2, 0, w - 4, 6, PixelDraw.Hex("#451019"));
            PixelDraw.FillRect(tex, 2, 5, w - 4, 2, b.TrimColor);

            // White-blush Victorian decorative pilasters (columns)
            Color colBase = PixelDraw.Hex("#f5d0d6");
            Color colShade = PixelDraw.Hex("#b87b88");
            int[] colXs = { 6, 62, cx - 22, cx + 16, w - 68, w - 12 };
            foreach (int px in colXs)
            {
                PixelDraw.FillRect(tex, px, 6, 6, wallTop - 6, colBase);
                PixelDraw.FillRect(tex, px + 4, 6, 2, wallTop - 6, colShade);
                PixelDraw.FillRect(tex, px - 1, wallTop - 5, 8, 3, colBase);
                PixelDraw.FillRect(tex, px - 1, 6, 8, 2, colShade);
            }

            // Horizontal cornice molding separating ground & upper floor
            PixelDraw.FillRect(tex, 4, 42, w - 8, 3, colBase);
            PixelDraw.FillRect(tex, 4, 41, w - 8, 1, OutlineDark);

            // Mansard Slate Roof with curved Victorian profile & wrought-iron cresting
            Color mansardBase = PixelDraw.Hex("#3d162a");
            DrawRoofShingles(tex, 2, wallTop, w - 4, roofH - 8, mansardBase, b.TrimColor, 317);
            // Tapered mansard corners
            for (int dy = 0; dy < roofH - 8; dy++)
            {
                int trim = dy / 3;
                PixelDraw.FillRect(tex, 0, wallTop + dy, trim, 1, Color.clear);
                PixelDraw.FillRect(tex, w - trim, wallTop + dy, trim, 1, Color.clear);
                PixelDraw.SetPx(tex, trim, wallTop + dy, b.TrimColor);
                PixelDraw.SetPx(tex, w - 1 - trim, wallTop + dy, b.TrimColor);
            }
            // Wrought-iron Victorian rooftop cresting
            int crestY = h - 8;
            int crestInset = (roofH - 8) / 3;
            PixelDraw.FillRect(tex, crestInset, crestY, w - crestInset * 2, 2, OutlineDark);
            for (int x = crestInset + 2; x < w - crestInset - 2; x += 6)
            {
                PixelDraw.FillRect(tex, x, crestY + 2, 2, 4, OutlineDark);
                PixelDraw.SetPx(tex, x, crestY + 6, b.TrimColor);
            }

            // 3 Cute Gabled Dormer Windows along the mansard roof!
            int[] dormerXs = { w / 4, cx, (w * 3) / 4 };
            foreach (int dx in dormerXs)
            {
                int dy = wallTop + 6;
                PixelDraw.FillRect(tex, dx - 11, dy, 22, 18, colBase);
                PixelDraw.FillRect(tex, dx - 11, dy, 22, 1, OutlineDark);
                DrawGothicWindow(tex, dx - 6, dy + 2, 12, 14, PixelDraw.Hex("#3b0d1b"), colShade,
                    PixelDraw.Hex("#fbbf24"), PixelDraw.Hex("#fef08a"), false, true);
                // Pointed gable cap on dormer
                FillTriangle(tex, dx - 14, dy + 18, dx + 14, dy + 18, dx, dy + 29, b.RoofColor);
                PixelDraw.DrawLine(tex, dx - 14, dy + 18, dx, dy + 29, b.TrimColor, 2);
                PixelDraw.DrawLine(tex, dx + 14, dy + 18, dx, dy + 29, b.TrimColor, 2);
            }

            // Upper & lower glowing Victorian curtained windows
            int[] winXs = { 22, 74, w - 92, w - 40 };
            foreach (int wx in winXs)
            {
                // Ground floor
                DrawGothicWindow(tex, wx, 14, 18, 22, PixelDraw.Hex("#3b0d1b"), colBase,
                    PixelDraw.Hex("#f59e0b"), PixelDraw.Hex("#fef08a"), false, true);
                // Upper floor
                DrawGothicWindow(tex, wx, 50, 18, 24, PixelDraw.Hex("#3b0d1b"), colBase,
                    PixelDraw.Hex("#fbbf24"), PixelDraw.Hex("#fef9c3"), false, true);

                // Decorative wrought-iron Juliet balcony under each upper window!
                int by = 45;
                PixelDraw.FillRect(tex, wx - 4, by, 26, 2, OutlineDark);
                PixelDraw.FillRect(tex, wx - 4, by + 9, 26, 2, OutlineDark);
                PixelDraw.FillRect(tex, wx - 3, by + 10, 24, 1, PixelDraw.Hex("#64748b"));
                for (int rx = wx - 3; rx <= wx + 20; rx += 4)
                    PixelDraw.FillRect(tex, rx, by + 2, 1, 7, OutlineDark);
            }

            // Grand double mansion doors with illuminated fanlight transom
            DrawGrandEntrance(tex, cx, 30, 32, colBase, PixelDraw.Hex("#3d0b18"), PixelDraw.Hex("#fde68a"), true, true);
            // Upper center balcony window above entrance
            DrawGothicWindow(tex, cx - 10, 50, 20, 24, PixelDraw.Hex("#3b0d1b"), colBase,
                PixelDraw.Hex("#fb7185"), PixelDraw.Hex("#fef08a"), true, true);
            // Center ornate balcony
            PixelDraw.FillRect(tex, cx - 16, 45, 32, 2, OutlineDark);
            PixelDraw.FillRect(tex, cx - 16, 54, 32, 2, OutlineDark);
            for (int rx = cx - 14; rx <= cx + 14; rx += 4)
                PixelDraw.FillRect(tex, rx, 47, 1, 7, OutlineDark);

            // Climbing crimson rose vines around mansion columns!
            DrawIvyCluster(tex, 9, wallTop - 4, 68, 11, true);
            DrawIvyCluster(tex, cx - 19, wallTop - 4, 64, 12, true);
            DrawIvyCluster(tex, cx + 19, wallTop - 4, 64, 13, true);
            DrawIvyCluster(tex, w - 10, wallTop - 4, 68, 14, true);

            // Eaves cornice
            PixelDraw.FillRect(tex, 2, wallTop - 2, w - 4, 3, colBase);
            PixelDraw.DrawRectOutline(tex, 4, 0, w - 8, wallTop, OutlineDark);
        }

    }
}
