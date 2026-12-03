using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Shared constants and helpers for the 5 Seal Boss procedural pixel-art renderers (64x64 @ 30 ppu).</summary>
    internal static class BossSpriteShared
    {
        internal const int CanvasW = 64;
        internal const int CanvasH = 64;
        internal const float BossPpu = 30f;
        internal static readonly Vector2 BossPivot = new Vector2(0.5f, 0.08f);

        internal static readonly Color OutlineCol = PixelDraw.Hex("#0b0412");
        internal static readonly Color ShadowCol = new Color(0.05f, 0.01f, 0.10f, 1f);

        internal static int Wrap4(int frame)
        {
            int m = frame % 4;
            return m < 0 ? m + 4 : m;
        }

        internal static void DrawGroundShadow(Texture2D tex, float cx, float cy, float rx, float ry, float alpha = 0.46f)
        {
            PixelDraw.FillEllipse(tex, cx, cy, rx, ry, PixelDraw.Alpha(ShadowCol, alpha * 0.50f), true);
            PixelDraw.FillEllipse(tex, cx, cy, rx * 0.70f, ry * 0.70f, PixelDraw.Alpha(ShadowCol, alpha * 0.68f), true);
        }

        internal static void DrawGlowingEye(Texture2D tex, int x, int y, Color core, Color mid, Color halo, bool flare)
        {
            PixelDraw.BlendPx(tex, x - 1, y, PixelDraw.Alpha(halo, flare ? 0.65f : 0.35f));
            PixelDraw.BlendPx(tex, x + 2, y, PixelDraw.Alpha(halo, flare ? 0.65f : 0.35f));
            PixelDraw.FillRect(tex, x, y, 2, 2, mid);
            PixelDraw.SetPx(tex, x, y + 1, flare ? Color.white : core);
            if (flare)
            {
                PixelDraw.BlendPx(tex, x, y + 2, PixelDraw.Alpha(core, 0.55f));
                PixelDraw.BlendPx(tex, x + 1, y - 1, PixelDraw.Alpha(halo, 0.45f));
            }
        }
    }
}
