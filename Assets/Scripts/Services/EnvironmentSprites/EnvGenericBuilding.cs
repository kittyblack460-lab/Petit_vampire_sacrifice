using UnityEngine;
using static CrimsonCampus.EnvSpriteShared;
using static CrimsonCampus.EnvBuildingDecor;

namespace CrimsonCampus
{
    /// <summary>Generic gothic campus building sprite renderer.</summary>
    internal static class EnvGenericBuilding
    {
        internal static void DrawGenericGothicBuilding(Texture2D tex, int w, int h, BuildingData b)
        {
            int wallTop = (h * 3) / 5;
            DrawStoneWallCourses(tex, 4, 4, w - 8, wallTop - 4, b.WallColor, 8, 16, 501);
            DrawRoofShingles(tex, 1, wallTop, w - 2, h - wallTop - 2, b.RoofColor, b.TrimColor, 509);
            DrawGrandEntrance(tex, w / 2, 26, 28, b.TrimColor, PixelDraw.Shade(b.WallColor, 0.5f), b.TrimColor, true, false);
            for (int wx = 18; wx < w - 30; wx += 34)
            {
                if (Mathf.Abs((wx + 8) - w / 2) < 24) continue;
                DrawGothicWindow(tex, wx, 18, 16, 32, OutlineDark, b.TrimColor, b.WindowColor, Color.white, true, false);
            }
            PixelDraw.DrawRectOutline(tex, 4, 0, w - 8, wallTop, OutlineDark);
        }
    }
}
