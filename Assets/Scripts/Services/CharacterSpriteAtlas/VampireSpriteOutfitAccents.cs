using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Procedural pixel-art accents for customizable wardrobe outfits
    /// (Campus Uniform, Crimson Aristocrat, Ivory Prince, Amethyst Gothic,
    /// Cloister Sovereign, and Black Rose Lord).
    /// </summary>
    internal static class VampireSpriteOutfitAccents
    {
        internal static void DrawFrontBack(
            Texture2D tex, int bob, bool isBack,
            string outfitId, in VampireSpritePalette p)
        {
            switch (outfitId)
            {
                case "campus":
                    DrawCampusFrontBack(tex, bob, isBack, in p);
                    break;
                case "crimson_noble":
                    DrawCrimsonNobleFrontBack(tex, bob, isBack, in p);
                    break;
                case "ivory_prince":
                    DrawIvoryPrinceFrontBack(tex, bob, isBack, in p);
                    break;
                case "amethyst_goth":
                    DrawAmethystFrontBack(tex, bob, isBack, in p);
                    break;
                case "cloister_sovereign":
                    DrawCloisterSovereignFrontBack(tex, bob, isBack, in p);
                    break;
                case "black_rose_lord":
                    DrawBlackRoseLordFrontBack(tex, bob, isBack, in p);
                    break;
            }
        }

        internal static void DrawSide(
            Texture2D tex, int bob,
            string outfitId, in VampireSpritePalette p)
        {
            switch (outfitId)
            {
                case "campus":
                    PixelDraw.FillRect(tex, 20, 21 + bob, 2, 2, p.Silver);
                    PixelDraw.SetPx(tex, 21, 22 + bob, p.GoldHi);
                    break;
                case "crimson_noble":
                    PixelDraw.FillRect(tex, 21, 18 + bob, 1, 5, p.GoldMid);
                    PixelDraw.SetPx(tex, 21, 21 + bob, p.GoldHi);
                    break;
                case "ivory_prince":
                    PixelDraw.FillRect(tex, 13, 16 + bob, 10, 2, p.RubyMid);
                    PixelDraw.SetPx(tex, 22, 17 + bob, p.GoldHi);
                    break;
                case "amethyst_goth":
                    PixelDraw.FillRect(tex, 21, 18 + bob, 1, 5, PixelDraw.Hex("#c084fc"));
                    PixelDraw.FillRect(tex, 13, 12 + bob, 9, 1, PixelDraw.Hex("#a855f7"));
                    break;
                case "cloister_sovereign":
                case "black_rose_lord":
                    // Full solid emerald or dark purple torso + crisp crimson neck bow visible in profile
                    PixelDraw.FillRect(tex, 13, 16 + bob, 10, 2, p.CoatDark);
                    PixelDraw.FillRect(tex, 20, 19 + bob, 3, 5, p.CoatMid);
                    DrawCrimsonNeckBowSide(tex, bob, in p);
                    break;
            }
        }

        private static void DrawCampusFrontBack(Texture2D tex, int bob, bool isBack, in VampireSpritePalette p)
        {
            // Neat white collar edging & academy crest on left chest
            if (!isBack)
            {
                PixelDraw.FillRect(tex, 14, 23 + bob, 2, 2, p.CravatLight);
                PixelDraw.FillRect(tex, 20, 23 + bob, 2, 2, p.CravatLight);
                // Academy crest badge
                PixelDraw.FillRect(tex, 21, 20 + bob, 3, 3, p.GoldMid);
                PixelDraw.SetPx(tex, 22, 21 + bob, p.RubyMid);
                PixelDraw.SetPx(tex, 22, 22 + bob, p.GoldHi);
                // Crisp blazer hem stripe
                PixelDraw.FillRect(tex, 10, 13 + bob, 16, 1, p.Silver);
            }
        }

        private static void DrawCrimsonNobleFrontBack(Texture2D tex, int bob, bool isBack, in VampireSpritePalette p)
        {
            if (!isBack)
            {
                // Gold aristocratic frogging across chest
                PixelDraw.FillRect(tex, 12, 21 + bob, 3, 1, p.GoldMid);
                PixelDraw.FillRect(tex, 21, 21 + bob, 3, 1, p.GoldMid);
                PixelDraw.FillRect(tex, 12, 19 + bob, 3, 1, p.GoldMid);
                PixelDraw.FillRect(tex, 21, 19 + bob, 3, 1, p.GoldMid);
                PixelDraw.SetPx(tex, 13, 21 + bob, p.GoldHi);
                PixelDraw.SetPx(tex, 22, 21 + bob, p.GoldHi);
            }
            // Gold cuffs
            PixelDraw.FillRect(tex, 7, 14 + bob, 3, 1, p.GoldMid);
            PixelDraw.FillRect(tex, 26, 14 + bob, 3, 1, p.GoldMid);
        }

        private static void DrawIvoryPrinceFrontBack(Texture2D tex, int bob, bool isBack, in VampireSpritePalette p)
        {
            // Vivid crimson sash & obsidian trim on ivory coat
            PixelDraw.FillRect(tex, 10, 16 + bob, 16, 2, p.RubyMid);
            PixelDraw.FillRect(tex, 10, 12 + bob, 16, 1, p.GoldMid);
            if (!isBack)
            {
                PixelDraw.FillRect(tex, 16, 16 + bob, 4, 2, p.GoldMid);
                PixelDraw.SetPx(tex, 17, 17 + bob, p.GoldHi);
                PixelDraw.DrawLine(tex, 13, 24 + bob, 15, 19 + bob, p.GoldMid);
                PixelDraw.DrawLine(tex, 22, 24 + bob, 20, 19 + bob, p.GoldMid);
            }
        }

        private static void DrawAmethystFrontBack(Texture2D tex, int bob, bool isBack, in VampireSpritePalette p)
        {
            Color vioHi = PixelDraw.Hex("#c084fc");
            Color vioMid = PixelDraw.Hex("#9333ea");
            PixelDraw.FillRect(tex, 10, 12 + bob, 16, 1, vioMid);
            if (!isBack)
            {
                PixelDraw.DrawLine(tex, 13, 24 + bob, 15, 19 + bob, vioHi);
                PixelDraw.DrawLine(tex, 22, 24 + bob, 20, 19 + bob, vioHi);
                // Amethyst crystal brooch at throat
                PixelDraw.FillRect(tex, 17, 22 + bob, 2, 2, vioMid);
                PixelDraw.SetPx(tex, 17, 23 + bob, vioHi);
                PixelDraw.FillRect(tex, 7, 14 + bob, 3, 1, vioHi);
                PixelDraw.FillRect(tex, 26, 14 + bob, 3, 1, vioHi);
            }
        }

        private static void DrawCloisterSovereignFrontBack(Texture2D tex, int bob, bool isBack, in VampireSpritePalette p)
        {
            DrawMonochromeWithCrimsonBowFrontBack(tex, bob, isBack, in p);
        }

        private static void DrawBlackRoseLordFrontBack(Texture2D tex, int bob, bool isBack, in VampireSpritePalette p)
        {
            DrawMonochromeWithCrimsonBowFrontBack(tex, bob, isBack, in p);
        }

        /// <summary>
        /// Renders a full monochrome emerald or dark-purple vampire suit with subtle tonal lapels,
        /// matching dark waist sash, and an unmistakable crimson-red bow at the neck.
        /// </summary>
        private static void DrawMonochromeWithCrimsonBowFrontBack(Texture2D tex, int bob, bool isBack, in VampireSpritePalette p)
        {
            // Keep belt & hem completely in the suit's own emerald / dark-purple tones
            PixelDraw.FillRect(tex, 10, 16 + bob, 16, 2, p.CoatDark);
            PixelDraw.FillRect(tex, 10, 12 + bob, 16, 1, p.CoatDark);
            PixelDraw.FillRect(tex, 7, 14 + bob, 3, 1, p.CoatHi);
            PixelDraw.FillRect(tex, 26, 14 + bob, 3, 1, p.CoatHi);

            if (!isBack)
            {
                // Solid tonal chest & subtle tailored lapels so the crimson neck bow pops cleanly
                PixelDraw.FillRect(tex, 14, 18 + bob, 8, 7, p.CoatMid);
                PixelDraw.FillRect(tex, 17, 18 + bob, 2, 5, p.CoatDark);
                PixelDraw.DrawLine(tex, 13, 24 + bob, 15, 19 + bob, p.CoatHi);
                PixelDraw.DrawLine(tex, 22, 24 + bob, 20, 19 + bob, p.CoatHi);
                PixelDraw.SetPx(tex, 13, 20 + bob, p.CoatHi);
                PixelDraw.SetPx(tex, 22, 20 + bob, p.CoatHi);
                PixelDraw.FillRect(tex, 16, 16 + bob, 4, 2, p.CoatHi);

                // Bold crimson-red bow (mono rojo) tied right at the neck!
                DrawCrimsonNeckBowFront(tex, bob, in p);
            }
            else
            {
                // Clean monochrome cape back with tonal center seam & hem
                PixelDraw.FillRect(tex, 17, 14 + bob, 2, 9, p.CapeOuterDark);
                PixelDraw.FillRect(tex, 9, 10 + bob, 18, 1, p.CapeInMid);
                // Small crimson collar ribbon peeking at the nape
                PixelDraw.FillRect(tex, 16, 24 + bob, 4, 1, p.RubyMid);
            }
        }

        private static void DrawCrimsonNeckBowFront(Texture2D tex, int bob, in VampireSpritePalette p)
        {
            // Left bow wing (x=13..16, y=21..24)
            PixelDraw.FillRect(tex, 13, 22 + bob, 4, 3, p.RubyMid);
            PixelDraw.SetPx(tex, 13, 24 + bob, p.RubyHi);
            PixelDraw.SetPx(tex, 14, 23 + bob, p.RubyHi);
            PixelDraw.SetPx(tex, 13, 22 + bob, p.RubyDark);
            PixelDraw.SetPx(tex, 15, 22 + bob, p.RubyDark);

            // Right bow wing (x=19..22, y=21..24)
            PixelDraw.FillRect(tex, 19, 22 + bob, 4, 3, p.RubyMid);
            PixelDraw.SetPx(tex, 22, 24 + bob, p.RubyHi);
            PixelDraw.SetPx(tex, 21, 23 + bob, p.RubyHi);
            PixelDraw.SetPx(tex, 22, 22 + bob, p.RubyDark);
            PixelDraw.SetPx(tex, 20, 22 + bob, p.RubyDark);

            // Center knot (x=17..18, y=22..24)
            PixelDraw.FillRect(tex, 17, 22 + bob, 2, 3, p.RubyDark);
            PixelDraw.FillRect(tex, 17, 23 + bob, 2, 1, p.RubyHi);

            // Two dainty hanging red ribbon tails below the knot
            PixelDraw.FillRect(tex, 15, 19 + bob, 2, 3, p.RubyMid);
            PixelDraw.SetPx(tex, 15, 19 + bob, p.RubyDark);
            PixelDraw.FillRect(tex, 19, 19 + bob, 2, 3, p.RubyMid);
            PixelDraw.SetPx(tex, 20, 19 + bob, p.RubyDark);
        }

        private static void DrawCrimsonNeckBowSide(Texture2D tex, int bob, in VampireSpritePalette p)
        {
            // Crimson neck bow jutting cleanly at the throat in side profile
            PixelDraw.FillRect(tex, 20, 22 + bob, 4, 3, p.RubyMid);
            PixelDraw.SetPx(tex, 23, 24 + bob, p.RubyHi);
            PixelDraw.SetPx(tex, 22, 23 + bob, p.RubyHi);
            PixelDraw.SetPx(tex, 20, 22 + bob, p.RubyDark);
            PixelDraw.FillRect(tex, 21, 20 + bob, 2, 2, p.RubyMid);
            PixelDraw.SetPx(tex, 22, 20 + bob, p.RubyDark);
        }
    }
}
