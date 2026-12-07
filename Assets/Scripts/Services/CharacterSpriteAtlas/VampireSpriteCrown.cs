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
            Color ruby = PixelDraw.Hex("#ef1d42");
            Color rubyHi = PixelDraw.Hex("#ff8fa3");
            Color emerald = PixelDraw.Hex("#10b981");
            Color emeraldHi = PixelDraw.Hex("#6ee7b7");
            Color sapphire = PixelDraw.Hex("#2563eb");
            Color sapphireHi = PixelDraw.Hex("#93c5fd");
            Color amethyst = PixelDraw.Hex("#9333ea");
            Color amethystHi = PixelDraw.Hex("#e9d5ff");

            // Gleaming golden shoulder pauldrons encrusted with emerald & sapphire gems
            PixelDraw.FillRect(tex, 8, 22 + bob, 4, 2, p.GoldHi);
            PixelDraw.SetPx(tex, 9, 23 + bob, emerald);
            PixelDraw.SetPx(tex, 10, 23 + bob, emeraldHi);

            PixelDraw.FillRect(tex, 24, 22 + bob, 4, 2, p.GoldHi);
            PixelDraw.SetPx(tex, 25, 23 + bob, sapphire);
            PixelDraw.SetPx(tex, 26, 23 + bob, sapphireHi);

            // Gleaming golden belt & hem trim studded with colorful gemstones
            PixelDraw.FillRect(tex, 10, 16 + bob, 16, 2, p.GoldDark);
            PixelDraw.FillRect(tex, 10, 12 + bob, 16, 1, p.GoldHi);
            PixelDraw.SetPx(tex, 11, 13 + bob, sapphire);
            PixelDraw.SetPx(tex, 14, 13 + bob, emerald);
            PixelDraw.SetPx(tex, 21, 13 + bob, amethyst);
            PixelDraw.SetPx(tex, 24, 13 + bob, ruby);

            if (!isBack)
            {
                // Full golden chest & bright gilded lapels
                PixelDraw.FillRect(tex, 15, 19 + bob, 6, 5, p.GoldMid);
                PixelDraw.DrawLine(tex, 13, 24 + bob, 15, 19 + bob, p.GoldHi);
                PixelDraw.DrawLine(tex, 22, 24 + bob, 20, 19 + bob, p.GoldHi);

                // Central radiant ruby brooch at throat
                PixelDraw.FillRect(tex, 17, 21 + bob, 2, 3, ruby);
                PixelDraw.SetPx(tex, 17, 23 + bob, rubyHi);

                // Multicolored gemstones inlaid across the golden coat front
                PixelDraw.FillRect(tex, 12, 20 + bob, 2, 2, sapphire);
                PixelDraw.SetPx(tex, 12, 21 + bob, sapphireHi);
                PixelDraw.FillRect(tex, 22, 20 + bob, 2, 2, emerald);
                PixelDraw.SetPx(tex, 22, 21 + bob, emeraldHi);
                PixelDraw.SetPx(tex, 13, 18 + bob, amethystHi);
                PixelDraw.SetPx(tex, 22, 18 + bob, rubyHi);

                // Jeweled golden cuffs
                PixelDraw.FillRect(tex, 7, 14 + bob, 3, 1, p.GoldHi);
                PixelDraw.SetPx(tex, 8, 14 + bob, amethyst);
                PixelDraw.FillRect(tex, 26, 14 + bob, 3, 1, p.GoldHi);
                PixelDraw.SetPx(tex, 27, 14 + bob, emerald);

                // Ornate jeweled golden waist buckle (large ruby flanked by sapphires)
                PixelDraw.FillRect(tex, 14, 16 + bob, 8, 2, p.GoldHi);
                PixelDraw.FillRect(tex, 17, 16 + bob, 2, 2, ruby);
                PixelDraw.SetPx(tex, 17, 17 + bob, rubyHi);
                PixelDraw.SetPx(tex, 15, 17 + bob, sapphireHi);
                PixelDraw.SetPx(tex, 20, 17 + bob, emeraldHi);
            }
            else
            {
                // Sparkling gemstone constellation inlaid across the golden cape back
                PixelDraw.FillRect(tex, 17, 14 + bob, 2, 8, p.GoldHi);
                PixelDraw.FillRect(tex, 17, 20 + bob, 2, 2, ruby);
                PixelDraw.SetPx(tex, 17, 21 + bob, rubyHi);
                PixelDraw.FillRect(tex, 13, 17 + bob, 2, 2, emerald);
                PixelDraw.SetPx(tex, 13, 18 + bob, emeraldHi);
                PixelDraw.FillRect(tex, 21, 17 + bob, 2, 2, sapphire);
                PixelDraw.SetPx(tex, 21, 18 + bob, sapphireHi);
                PixelDraw.FillRect(tex, 17, 14 + bob, 2, 2, amethyst);
                PixelDraw.SetPx(tex, 17, 15 + bob, amethystHi);
                PixelDraw.SetPx(tex, 11, 12 + bob, rubyHi);
                PixelDraw.SetPx(tex, 24, 12 + bob, emeraldHi);
            }
        }

        internal static void DrawGoldenGothicAccentsSide(Texture2D tex, int bob, in VampireSpritePalette p)
        {
            Color ruby = PixelDraw.Hex("#ef1d42");
            Color emerald = PixelDraw.Hex("#10b981");
            Color sapphire = PixelDraw.Hex("#2563eb");
            Color amethyst = PixelDraw.Hex("#9333ea");

            // Jeweled golden shoulder pauldron
            PixelDraw.FillRect(tex, 15, 22 + bob, 5, 2, p.GoldHi);
            PixelDraw.SetPx(tex, 17, 23 + bob, emerald);

            // Full gold front trim & inlaid gemstones
            PixelDraw.FillRect(tex, 21, 18 + bob, 2, 6, p.GoldHi);
            PixelDraw.SetPx(tex, 22, 22 + bob, ruby);
            PixelDraw.SetPx(tex, 22, 19 + bob, sapphire);
            PixelDraw.FillRect(tex, 13, 16 + bob, 10, 2, p.GoldDark);
            PixelDraw.SetPx(tex, 21, 17 + bob, ruby);
            PixelDraw.SetPx(tex, 17, 17 + bob, amethyst);
            PixelDraw.FillRect(tex, 13, 12 + bob, 9, 1, p.GoldHi);
            PixelDraw.SetPx(tex, 15, 13 + bob, sapphire);
            PixelDraw.SetPx(tex, 19, 13 + bob, emerald);
        }
    }
}
