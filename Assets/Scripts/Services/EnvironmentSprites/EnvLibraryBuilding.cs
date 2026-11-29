using UnityEngine;
using static CrimsonCampus.EnvSpriteShared;
using static CrimsonCampus.EnvBuildingDecor;

namespace CrimsonCampus
{
    /// <summary>Gothic library building sprite renderer.</summary>
    internal static class EnvLibraryBuilding
    {
        internal static void DrawLibraryBuilding(Texture2D tex, int w, int h, BuildingData b)
        {
            int wallTop = 76;
            int roofH = h - wallTop;
            int cx = w / 2;

            // Foundation plinth & gothic ashlar stone facade
            DrawStoneWallCourses(tex, 4, 4, w - 8, wallTop - 4, b.WallColor, 9, 18, 101);
            PixelDraw.FillRect(tex, 2, 0, w - 4, 6, PixelDraw.Hex("#2e1a3d"));
            PixelDraw.FillRect(tex, 2, 5, w - 4, 2, PixelDraw.Hex("#6f4d85"));

            // Corner stone buttresses / quoins
            Color quoinMid = PixelDraw.Hex("#704e85");
            Color quoinDark = PixelDraw.Hex("#3a224a");
            for (int qy = 6; qy < wallTop; qy += 8)
            {
                int qw = ((qy / 8) % 2 == 0) ? 8 : 6;
                PixelDraw.FillRect(tex, 4, qy, qw, 7, quoinMid);
                PixelDraw.FillRect(tex, 4, qy, qw, 1, quoinDark);
                PixelDraw.FillRect(tex, w - 4 - qw, qy, qw, 7, quoinMid);
                PixelDraw.FillRect(tex, w - 4 - qw, qy, qw, 1, quoinDark);
            }

            // Steep pitched violet shingle roof
            DrawRoofShingles(tex, 1, wallTop, w - 2, roofH - 6, b.RoofColor, b.TrimColor, 111);
            // Roof eaves overhang & cast shadow
            PixelDraw.FillRect(tex, 0, wallTop - 4, w, 4, new Color(0.05f, 0.02f, 0.10f, 0.55f));
            PixelDraw.FillRect(tex, 0, wallTop, w, 3, b.TrimColor);
            PixelDraw.FillRect(tex, 0, wallTop - 1, w, 1, OutlineDark);

            // Central pointed gothic clock-tower gable rising above roof
            int gableHalf = 36;
            for (int gy = 0; gy < 46; gy++)
            {
                int halfSpan = Mathf.RoundToInt(gableHalf * (1f - gy / 46f));
                int y = wallTop - 6 + gy;
                if (y >= h - 2) break;
                PixelDraw.FillRect(tex, cx - halfSpan, y, halfSpan * 2, 1, PixelDraw.Hex("#4b285c"));
                // Golden gothic bargeboard trim on edges
                PixelDraw.FillRect(tex, cx - halfSpan - 2, y, 3, 1, b.TrimColor);
                PixelDraw.FillRect(tex, cx + halfSpan - 1, y, 3, 1, b.TrimColor);
                PixelDraw.SetPx(tex, cx - halfSpan - 3, y, OutlineDark);
                PixelDraw.SetPx(tex, cx + halfSpan + 2, y, OutlineDark);
            }
            // Gable finial spire
            PixelDraw.FillRect(tex, cx - 1, h - 10, 2, 10, b.TrimColor);
            PixelDraw.FillRect(tex, cx - 3, h - 6, 6, 2, b.TrimColor);

            // Illuminated Gothic Clock Face inside gable
            int clockY = wallTop + 14;
            PixelDraw.FillCircle(tex, cx, clockY, 10.5f, OutlineDark);
            PixelDraw.FillCircle(tex, cx, clockY, 9.2f, b.TrimColor);
            PixelDraw.FillCircle(tex, cx, clockY, 7.6f, PixelDraw.Hex("#fef3c7"));
            PixelDraw.FillCircle(tex, cx, clockY, 6.2f, PixelDraw.Hex("#fffbeb"));
            // Hour ticks & midnight clock hands (near 12:00!)
            for (int k = 0; k < 12; k++)
            {
                float a = k * Mathf.PI / 6f;
                PixelDraw.SetPx(tex, cx + Mathf.RoundToInt(Mathf.Cos(a) * 6.2f), clockY + Mathf.RoundToInt(Mathf.Sin(a) * 6.2f), OutlineDark);
            }
            PixelDraw.DrawLine(tex, cx, clockY, cx, clockY + 5, OutlineDark, 1);
            PixelDraw.DrawLine(tex, cx, clockY, cx + 3, clockY + 3, PixelDraw.Hex("#be123c"), 1);
            PixelDraw.AddRadialGlow(tex, cx, clockY, 15f, new Color(1f, 0.85f, 0.45f, 0.22f), 2f);

            // Ornate Rose Stained-Glass Window above entrance
            int roseY = 56;
            PixelDraw.FillCircle(tex, cx, roseY, 13.5f, OutlineDark);
            PixelDraw.FillCircle(tex, cx, roseY, 12.2f, PixelDraw.Hex("#6d4c82"));
            PixelDraw.FillCircle(tex, cx, roseY, 10.2f, PixelDraw.Hex("#9f1239"));
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI / 4f;
                int px = cx + Mathf.RoundToInt(Mathf.Cos(a) * 6.5f);
                int py = roseY + Mathf.RoundToInt(Mathf.Sin(a) * 6.5f);
                PixelDraw.FillCircle(tex, px, py, 2.3f, (k % 2 == 0) ? PixelDraw.Hex("#fbbf24") : PixelDraw.Hex("#c084fc"));
                PixelDraw.DrawLine(tex, cx, roseY, cx + Mathf.RoundToInt(Mathf.Cos(a) * 10f), roseY + Mathf.RoundToInt(Mathf.Sin(a) * 10f), OutlineDark);
            }
            PixelDraw.FillCircle(tex, cx, roseY, 3.2f, PixelDraw.Hex("#fef08a"));
            PixelDraw.AddRadialGlow(tex, cx, roseY, 18f, new Color(0.96f, 0.55f, 0.35f, 0.24f), 2.1f);

            // Grand arched oak double doors
            DrawGrandEntrance(tex, cx, 28, 30, PixelDraw.Hex("#6d4c82"), PixelDraw.Hex("#3b1d2a"), b.TrimColor, true, false);

            // Tall arched glowing amber lancet windows (3 left, 3 right)
            int[] winXs = { 20, 48, 76, w - 92, w - 64, w - 36 };
            foreach (int wx in winXs)
            {
                DrawGothicWindow(tex, wx, 18, 16, 40, PixelDraw.Hex("#2e183d"), PixelDraw.Hex("#7e5d94"),
                    PixelDraw.Hex("#f59e0b"), PixelDraw.Hex("#fef3c7"), true, false);
            }

            // Creeping emerald ivy vines along walls & corners
            DrawIvyCluster(tex, 12, wallTop - 2, 54, 1, false);
            DrawIvyCluster(tex, 16, wallTop - 4, 38, 2, false);
            DrawIvyCluster(tex, 42, wallTop - 2, 30, 3, false);
            DrawIvyCluster(tex, w - 14, wallTop - 2, 58, 4, false);
            DrawIvyCluster(tex, w - 19, wallTop - 3, 36, 5, false);
            DrawIvyCluster(tex, cx - 26, wallTop - 4, 24, 6, false);
            DrawIvyCluster(tex, cx + 26, wallTop - 4, 26, 7, false);

            // Architectural border outline
            PixelDraw.DrawRectOutline(tex, 4, 0, w - 8, wallTop, OutlineDark);
        }

    }
}
