using UnityEngine;
using static CrimsonCampus.CharacterSpriteCommon;

namespace CrimsonCampus
{
    /// <summary>Vampire bat wings drawing (front/side).</summary>
    internal static class VampireSpriteWings
    {
        internal static void DrawVampireWingsFront(Texture2D tex, int bob, int wingPhase, bool isIdle)
        {
            Color boneDark = PixelDraw.Hex("#200516");
            Color boneMid = PixelDraw.Hex("#470d30");
            Color boneHi = PixelDraw.Hex("#70194d");
            Color memDark = PixelDraw.Hex("#5c0922");
            Color memMid = PixelDraw.Hex("#8f1236");
            Color memHi = PixelDraw.Hex("#be1b49");

            int lift;
            int spread;
            if (isIdle)
            {
                lift = wingPhase == 1 ? 2 : 0;
                spread = wingPhase == 1 ? 1 : 0;
            }
            else
            {
                lift = wingPhase == 1 ? 4 : (wingPhase == 3 ? -2 : 1);
                spread = wingPhase == 1 ? 1 : (wingPhase == 3 ? -1 : 0);
            }

            // Draw symmetric left (-1) and right (+1) articulated wings
            for (int side = -1; side <= 1; side += 2)
            {
                int shoulderX = side < 0 ? 12 : 23;
                int shoulderY = 22 + bob;
                int elbowX = shoulderX + side * (5 + spread);
                int elbowY = 26 + bob + lift;
                int tipX = Mathf.Clamp(shoulderX + side * (10 + spread), 1, 34);
                int tipY = Mathf.Clamp(23 + bob + lift, 14, 38);

                // Membrane fill between shoulder, elbow, tip and scalloped bottom
                int minX = Mathf.Min(shoulderX, tipX);
                int maxX = Mathf.Max(shoulderX, tipX);
                for (int px = minX; px <= maxX; px++)
                {
                    float u = Mathf.Abs(px - shoulderX) / (float)Mathf.Max(1, Mathf.Abs(tipX - shoulderX));
                    int topY = u < 0.55f
                        ? Mathf.RoundToInt(Mathf.Lerp(shoulderY, elbowY, u / 0.55f))
                        : Mathf.RoundToInt(Mathf.Lerp(elbowY, tipY, (u - 0.55f) / 0.45f));

                    // Scalloped bat-wing arches along bottom edge
                    float scallop = Mathf.Sin(u * Mathf.PI * 2f);
                    int botY = Mathf.RoundToInt(Mathf.Lerp(15 + bob, 14 + bob + lift / 2, u) + (scallop > 0f ? 2.2f * scallop : 0f));

                    for (int py = botY; py <= topY; py++)
                    {
                        Color mc = py == topY ? boneMid : (py > topY - 2 ? memHi : (py < botY + 2 ? memDark : memMid));
                        PixelDraw.SetPx(tex, px, py, mc);
                    }
                }

                // Bone struts & upper wing ridge
                PixelDraw.DrawLine(tex, shoulderX, shoulderY, elbowX, elbowY, boneDark);
                PixelDraw.DrawLine(tex, elbowX, elbowY, tipX, tipY, boneDark);
                PixelDraw.SetPx(tex, elbowX, elbowY + 1, boneHi); // claw thumb spike on wing joint
                // Inner finger rib
                int midBotX = shoulderX + side * 6;
                int midBotY = 15 + bob + lift / 3;
                PixelDraw.DrawLine(tex, elbowX, elbowY, midBotX, midBotY, boneMid);
            }
        }

        internal static void DrawVampireWingSide(Texture2D tex, int bob, int wingPhase, bool isIdle)
        {
            Color boneDark = PixelDraw.Hex("#200516");
            Color boneHi = PixelDraw.Hex("#70194d");
            Color memDark = PixelDraw.Hex("#5c0922");
            Color memMid = PixelDraw.Hex("#8f1236");
            Color memHi = PixelDraw.Hex("#be1b49");

            int lift = isIdle
                ? (wingPhase == 1 ? 2 : 0)
                : (wingPhase == 1 ? 4 : (wingPhase == 3 ? -2 : 1));

            int sx = 14;
            int sy = 22 + bob;
            int ex = 7;
            int ey = 27 + bob + lift;
            int tx = 2;
            int ty = 22 + bob + lift;

            for (int px = tx; px <= sx; px++)
            {
                float u = (sx - px) / (float)(sx - tx);
                int topY = u < 0.55f
                    ? Mathf.RoundToInt(Mathf.Lerp(sy, ey, u / 0.55f))
                    : Mathf.RoundToInt(Mathf.Lerp(ey, ty, (u - 0.55f) / 0.45f));
                float scallop = Mathf.Sin(u * Mathf.PI * 2f);
                int botY = Mathf.RoundToInt(Mathf.Lerp(15 + bob, 14 + bob + lift / 2, u) + (scallop > 0f ? 2.2f * scallop : 0f));
                for (int py = botY; py <= topY; py++)
                {
                    Color c = py > topY - 2 ? memHi : (py < botY + 2 ? memDark : memMid);
                    PixelDraw.SetPx(tex, px, py, c);
                }
            }
            PixelDraw.DrawLine(tex, sx, sy, ex, ey, boneDark);
            PixelDraw.DrawLine(tex, ex, ey, tx, ty, boneDark);
            PixelDraw.SetPx(tex, ex, ey + 1, boneHi);
            PixelDraw.DrawLine(tex, ex, ey, 8, 15 + bob + lift / 3, boneDark);
        }
    }
}
