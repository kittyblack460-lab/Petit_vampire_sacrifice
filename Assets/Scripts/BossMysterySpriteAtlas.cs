using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Procedural dark gothic pixel-art sprite & texture atlas for the 5 Seal Bosses,
    /// 6 Mystery NPCs, Boss/Mystery VFX, Tutorial Arrow & Gamepad Diagram, and extended 16x16 UI icons.
    /// Zero external assets; all textures are crisp RGBA32 (FilterMode.Point) cached in static Dictionaries.
    /// </summary>
    public static partial class BossMysterySpriteAtlas
    {
        private static readonly Dictionary<string, Sprite> SpriteCache = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, Texture2D> IconCache = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<int, Texture2D> GamepadCache = new Dictionary<int, Texture2D>();

        private static readonly Color OutlineCol = PixelDraw.Hex("#0d0514");
        private static readonly Color ShadowCol = new Color(0.05f, 0.01f, 0.10f, 1f);

        // =====================================================================
        // 1. SEAL BOSS SPRITES (64x64, ppu=30, pivot=(0.5, 0.08), 4 frames)
        // Delegated to Services/BossSprites/Boss*Sprite.cs
        // =====================================================================
        public static Sprite GetBossSprite(int bossIndex, int frame, bool attacking)
        {
            int idx = WrapIndex(bossIndex, 5);
            int f = BossSpriteShared.Wrap4(frame);
            string key = $"boss_{idx}_{f}_{attacking}";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(BossSpriteShared.CanvasW, BossSpriteShared.CanvasH, FilterMode.Point);

            switch (idx)
            {
                case 0:
                    BossValenSprite.Draw(tex, f, attacking);
                    break;
                case 1:
                    BossFenrirSprite.Draw(tex, f, attacking);
                    break;
                case 2:
                    BossSeraphinaSprite.Draw(tex, f, attacking);
                    break;
                case 3:
                    BossSolariusSprite.Draw(tex, f, attacking);
                    break;
                default:
                    BossAvatarSprite.Draw(tex, f, attacking);
                    break;
            }

            Sprite sp = PixelDraw.ToSprite(tex, BossSpriteShared.BossPpu, BossSpriteShared.BossPivot);
            SpriteCache[key] = sp;
            return sp;
        }

        // =====================================================================
        // SHARED DRAWING HELPERS
        // =====================================================================
        private static int WrapIndex(int value, int count)
        {
            if (count <= 0) return 0;
            int m = value % count;
            return m < 0 ? m + count : m;
        }

        private static void DrawGroundShadow(Texture2D tex, float cx, float cy, float rx, float ry, float alpha)
        {
            PixelDraw.FillEllipse(tex, cx, cy, rx, ry, PixelDraw.Alpha(ShadowCol, alpha * 0.55f), true);
            PixelDraw.FillEllipse(tex, cx, cy, rx * 0.72f, ry * 0.72f, PixelDraw.Alpha(ShadowCol, alpha * 0.65f), true);
        }

        private static void DrawRing(Texture2D tex, float cx, float cy, float radius, float thickness, Color c, bool blend = true)
        {
            float halfT = Mathf.Max(0.5f, thickness * 0.5f);
            int x0 = Mathf.Clamp(Mathf.FloorToInt(cx - radius - halfT - 1), 0, tex.width - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt(cx + radius + halfT + 1), 0, tex.width - 1);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(cy - radius - halfT - 1), 0, tex.height - 1);
            int y1 = Mathf.Clamp(Mathf.CeilToInt(cy + radius + halfT + 1), 0, tex.height - 1);

            for (int y = y0; y <= y1; y++)
            {
                float dy = (y + 0.5f) - cy;
                for (int x = x0; x <= x1; x++)
                {
                    float dx = (x + 0.5f) - cx;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (Mathf.Abs(d - radius) <= halfT)
                    {
                        if (blend) PixelDraw.BlendPx(tex, x, y, c);
                        else PixelDraw.SetPx(tex, x, y, c);
                    }
                }
            }
        }

        private static void DrawPixelText(Texture2D tex, string text, int x, int y, Color col, int spacing = 1)
        {
            int curX = x;
            for (int i = 0; i < text.Length; i++)
            {
                DrawPixelGlyph(tex, text[i], curX, y, col);
                curX += 3 + spacing;
            }
        }

        /// <summary>
        /// Draws a crisp 3x5 pixel-art uppercase glyph at bottom-left (x, y) in Unity's bottom-up Texture2D coordinates.
        /// Row index 0 is the top row of the letter (y + 4); row index 4 is the bottom row (y + 0).
        /// </summary>
        private static void DrawPixelGlyph(Texture2D tex, char ch, int x, int y, Color col)
        {
            byte[] rows;
            switch (ch)
            {
                case 'A': rows = new byte[] { 2, 5, 7, 5, 5 }; break;
                case 'B': rows = new byte[] { 6, 5, 6, 5, 6 }; break;
                case 'E': rows = new byte[] { 7, 4, 6, 4, 7 }; break;
                case 'L': rows = new byte[] { 4, 4, 4, 4, 7 }; break;
                case 'R': rows = new byte[] { 6, 5, 6, 5, 5 }; break;
                case 'S': rows = new byte[] { 3, 4, 2, 1, 6 }; break;
                case 'T': rows = new byte[] { 7, 2, 2, 2, 2 }; break;
                case 'X': rows = new byte[] { 5, 5, 2, 5, 5 }; break;
                case 'Y': rows = new byte[] { 5, 5, 2, 2, 2 }; break;
                default: return;
            }

            for (int r = 0; r < 5; r++)
            {
                byte bits = rows[r];
                int py = y + (4 - r);
                if ((bits & 4) != 0) PixelDraw.SetPx(tex, x, py, col);
                if ((bits & 2) != 0) PixelDraw.SetPx(tex, x + 1, py, col);
                if ((bits & 1) != 0) PixelDraw.SetPx(tex, x + 2, py, col);
            }
        }
    }
}
