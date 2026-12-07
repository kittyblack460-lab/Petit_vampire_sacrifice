using UnityEngine;
using static CrimsonCampus.CharacterSpriteCommon;

namespace CrimsonCampus
{
    /// <summary>
    /// Procedural pixel-art overlays for the Vampire King's Royal Crown, Royal Cape gold trim,
    /// and the Golden Gothic Suit (obsidian + crimson + ornate gold filigree).
    /// </summary>
    internal static class VampireSpriteCrown
    {
        internal static void DrawCrownFrontBack(Texture2D tex, int bob, bool isBack, in VampireSpritePalette p)
        {
            int y0 = 38 + bob;

            // Band resting across brow/hairline
            PixelDraw.FillRect(tex, 12, y0, 12, 2, p.GoldMid);
            PixelDraw.FillRect(tex, 12, y0, 12, 1, p.GoldDark);
            PixelDraw.SetPx(tex, 15, y0 + 1, p.GoldHi);
            PixelDraw.SetPx(tex, 20, y0 + 1, p.GoldHi);

            // Three gothic crown spires (left, tall central peak, right)
            // Left peak
            PixelDraw.FillRect(tex, 12, y0 + 2, 3, 2, p.GoldMid);
            PixelDraw.SetPx(tex, 12, y0 + 2, p.GoldDark);
            PixelDraw.SetPx(tex, 13, y0 + 4, p.GoldHi);

            // Right peak
            PixelDraw.FillRect(tex, 21, y0 + 2, 3, 2, p.GoldMid);
            PixelDraw.SetPx(tex, 23, y0 + 2, p.GoldDark);
            PixelDraw.SetPx(tex, 22, y0 + 4, p.GoldHi);

            // Tall central gothic spire
            PixelDraw.FillRect(tex, 16, y0 + 2, 4, 3, p.GoldMid);
            PixelDraw.FillRect(tex, 17, y0 + 5, 2, 1, p.GoldHi);
            PixelDraw.SetPx(tex, 16, y0 + 2, p.GoldDark);
            PixelDraw.SetPx(tex, 19, y0 + 2, p.GoldDark);

            // Crown gems (crimson rubies on front, dark crimson rivets on back)
            if (!isBack)
            {
                PixelDraw.FillRect(tex, 17, y0 + 2, 2, 2, p.RubyMid);
                PixelDraw.SetPx(tex, 17, y0 + 3, p.RubyHi);
                PixelDraw.SetPx(tex, 13, y0 + 2, p.RubyMid);
                PixelDraw.SetPx(tex, 22, y0 + 2, p.RubyMid);
                PixelDraw.SetPx(tex, 18, y0 + 1, p.GoldHi);
            }
            else
            {
                PixelDraw.FillRect(tex, 17, y0 + 2, 2, 2, p.RubyDark);
                PixelDraw.SetPx(tex, 13, y0 + 2, p.RubyDark);
                PixelDraw.SetPx(tex, 22, y0 + 2, p.RubyDark);
            }
        }

        internal static void DrawCrownSide(Texture2D tex, int bob, in VampireSpritePalette p)
        {
            int y0 = 38 + bob;

            // Band angled nicely along side head
            PixelDraw.FillRect(tex, 13, y0, 10, 2, p.GoldMid);
            PixelDraw.FillRect(tex, 13, y0, 10, 1, p.GoldDark);
            PixelDraw.SetPx(tex, 18, y0 + 1, p.GoldHi);

            // Rear, mid, and tall front gothic spikes
            PixelDraw.FillRect(tex, 13, y0 + 2, 2, 2, p.GoldDark);
            PixelDraw.SetPx(tex, 14, y0 + 4, p.GoldMid);

            PixelDraw.FillRect(tex, 17, y0 + 2, 3, 3, p.GoldMid);
            PixelDraw.SetPx(tex, 18, y0 + 5, p.GoldHi);

            PixelDraw.FillRect(tex, 21, y0 + 2, 2, 3, p.GoldMid);
            PixelDraw.SetPx(tex, 22, y0 + 4, p.GoldHi);

            // Glowing front ruby
            PixelDraw.FillRect(tex, 21, y0 + 2, 2, 1, p.RubyMid);
            PixelDraw.SetPx(tex, 22, y0 + 2, p.RubyHi);
            PixelDraw.SetPx(tex, 18, y0 + 2, p.RubyMid);
        }

        internal static void DrawRoyalCapeTrimFrontBack(Texture2D tex, int bob, int sway, bool isBack, in VampireSpritePalette p)
        {
            // Gilded royal hem & ruby shoulder clasps along the cape
            int hemY = 9 + bob;
            int cx = 18 + sway;
            PixelDraw.FillRect(tex, cx - 10, hemY, 20, 1, p.GoldMid);
            PixelDraw.SetPx(tex, cx - 8, hemY, p.GoldHi);
            PixelDraw.SetPx(tex, cx, hemY, p.GoldHi);
            PixelDraw.SetPx(tex, cx + 8, hemY, p.GoldHi);

            // Regal golden chain & ruby clasps across shoulders
            PixelDraw.FillRect(tex, 9, 23 + bob, 3, 2, p.GoldMid);
            PixelDraw.SetPx(tex, 10, 24 + bob, p.RubyHi);
            PixelDraw.FillRect(tex, 24, 23 + bob, 3, 2, p.GoldMid);
            PixelDraw.SetPx(tex, 25, 24 + bob, p.RubyHi);

            if (!isBack)
            {
                PixelDraw.SetPx(tex, 12, 23 + bob, p.GoldHi);
                PixelDraw.SetPx(tex, 23, 23 + bob, p.GoldHi);
            }
            else
            {
                // Royal gilded back crest motif on cape center
                PixelDraw.FillRect(tex, cx - 1, 15 + bob, 2, 5, p.GoldMid);
                PixelDraw.FillRect(tex, cx - 3, 17 + bob, 6, 1, p.GoldMid);
                PixelDraw.SetPx(tex, cx, 17 + bob, p.RubyHi);
                PixelDraw.SetPx(tex, cx - 1, 19 + bob, p.GoldHi);
            }
        }

        internal static void DrawGoldenGothicAccentsFrontBack(Texture2D tex, int bob, bool isBack, in VampireSpritePalette p)
        {
            // Ornate gothic golden shoulder pauldrons & coat filigree (preserves dark vampire silhouette)
            PixelDraw.FillRect(tex, 8, 22 + bob, 4, 2, p.GoldMid);
            PixelDraw.SetPx(tex, 9, 23 + bob, p.GoldHi);
            PixelDraw.SetPx(tex, 8, 22 + bob, p.GoldDark);

            PixelDraw.FillRect(tex, 24, 22 + bob, 4, 2, p.GoldMid);
            PixelDraw.SetPx(tex, 26, 23 + bob, p.GoldHi);
            PixelDraw.SetPx(tex, 27, 22 + bob, p.GoldDark);

            // Gilded coat hem & gothic waist trim
            PixelDraw.FillRect(tex, 10, 12 + bob, 6, 1, p.GoldMid);
            PixelDraw.FillRect(tex, 20, 12 + bob, 6, 1, p.GoldMid);
            PixelDraw.SetPx(tex, 12, 12 + bob, p.GoldHi);
            PixelDraw.SetPx(tex, 23, 12 + bob, p.GoldHi);

            if (!isBack)
            {
                // Gilded gothic lapel edges & crimson-gold chest emblem
                PixelDraw.DrawLine(tex, 13, 24 + bob, 15, 19 + bob, p.GoldMid);
                PixelDraw.DrawLine(tex, 22, 24 + bob, 20, 19 + bob, p.GoldMid);
                PixelDraw.SetPx(tex, 13, 23 + bob, p.GoldHi);
                PixelDraw.SetPx(tex, 22, 23 + bob, p.GoldHi);

                // Golden Gothic cuffs
                PixelDraw.FillRect(tex, 7, 14 + bob, 3, 1, p.GoldMid);
                PixelDraw.FillRect(tex, 26, 14 + bob, 3, 1, p.GoldMid);

                // Belt ornate gold gothic buckle
                PixelDraw.FillRect(tex, 15, 16 + bob, 6, 2, p.GoldMid);
                PixelDraw.FillRect(tex, 17, 16 + bob, 2, 2, p.RubyMid);
                PixelDraw.SetPx(tex, 17, 17 + bob, p.RubyHi);
            }
            else
            {
                // Subtle golden spine seam filigree on back coat
                PixelDraw.FillRect(tex, 17, 14 + bob, 2, 8, p.GoldDark);
                PixelDraw.SetPx(tex, 17, 21 + bob, p.GoldHi);
                PixelDraw.SetPx(tex, 18, 17 + bob, p.GoldMid);
            }
        }

        internal static void DrawGoldenGothicAccentsSide(Texture2D tex, int bob, in VampireSpritePalette p)
        {
            // Golden shoulder pauldron
            PixelDraw.FillRect(tex, 15, 22 + bob, 5, 2, p.GoldMid);
            PixelDraw.SetPx(tex, 17, 23 + bob, p.GoldHi);
            PixelDraw.SetPx(tex, 15, 22 + bob, p.GoldDark);

            // Gilded front lapel & hem piping
            PixelDraw.FillRect(tex, 21, 18 + bob, 1, 6, p.GoldMid);
            PixelDraw.SetPx(tex, 21, 22 + bob, p.GoldHi);
            PixelDraw.FillRect(tex, 13, 12 + bob, 9, 1, p.GoldMid);
            PixelDraw.SetPx(tex, 20, 12 + bob, p.GoldHi);
        }
    }
}
