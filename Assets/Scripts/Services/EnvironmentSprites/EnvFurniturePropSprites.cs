using UnityEngine;
using static CrimsonCampus.EnvSpriteShared;

namespace CrimsonCampus
{
    /// <summary>Procedural campus furniture props (benches, cafe tables, notice boards).</summary>
    internal static class EnvFurniturePropSprites
    {
        internal static Sprite CreateBenchHorizontal()
        {
            Texture2D tex = PixelDraw.CreateBlank(36, 22);
            DrawSoftOvalShadow(tex, 18f, 3.2f, 15.5f, 2.8f, 0.38f);

            Color woodDark = PixelDraw.Hex("#3b1a16");
            Color woodMid = PixelDraw.Hex("#632d22");
            Color woodLit = PixelDraw.Hex("#8c4435");
            Color ironDark = PixelDraw.Hex("#181024");
            Color ironLit = PixelDraw.Hex("#4c3f66");

            // Ornate wrought-iron legs & scroll armrests
            PixelDraw.FillRect(tex, 4, 3, 3, 14, ironDark);
            PixelDraw.FillRect(tex, 29, 3, 3, 14, ironDark);
            PixelDraw.FillRect(tex, 4, 10, 1, 6, ironLit);
            PixelDraw.FillRect(tex, 29, 10, 1, 6, ironLit);

            // Wooden seat slats
            PixelDraw.FillRect(tex, 5, 7, 26, 4, woodMid);
            PixelDraw.FillRect(tex, 5, 10, 26, 1, woodLit);
            PixelDraw.FillRect(tex, 5, 7, 26, 1, woodDark);

            // Backrest wooden slats with gap
            PixelDraw.FillRect(tex, 5, 12, 26, 3, woodMid);
            PixelDraw.FillRect(tex, 5, 14, 26, 1, woodLit);
            PixelDraw.FillRect(tex, 5, 16, 26, 3, woodMid);
            PixelDraw.FillRect(tex, 5, 18, 26, 1, woodLit);

            // Decorative iron center brace & curved arms
            PixelDraw.FillRect(tex, 17, 7, 2, 12, ironDark);
            PixelDraw.FillRect(tex, 3, 11, 3, 2, ironLit);
            PixelDraw.FillRect(tex, 30, 11, 3, 2, ironLit);

            PixelDraw.AddPixelOutline(tex, OutlineDark, 4);
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.12f));
        }

        internal static Sprite CreateBenchVertical()
        {
            Texture2D tex = PixelDraw.CreateBlank(20, 32);
            DrawSoftOvalShadow(tex, 10f, 4.2f, 7.5f, 3.0f, 0.38f);

            Color woodDark = PixelDraw.Hex("#3b1a16");
            Color woodMid = PixelDraw.Hex("#632d22");
            Color woodLit = PixelDraw.Hex("#8c4435");
            Color ironDark = PixelDraw.Hex("#181024");
            Color ironLit = PixelDraw.Hex("#4c3f66");

            // Iron end frames
            PixelDraw.FillRect(tex, 4, 4, 12, 3, ironDark);
            PixelDraw.FillRect(tex, 4, 25, 12, 3, ironDark);
            PixelDraw.FillRect(tex, 4, 6, 12, 1, ironLit);
            PixelDraw.FillRect(tex, 4, 27, 12, 1, ironLit);

            // Vertical wooden backrest & seat planks
            PixelDraw.FillRect(tex, 5, 6, 4, 20, woodDark);
            PixelDraw.FillRect(tex, 6, 6, 2, 20, woodLit);
            PixelDraw.FillRect(tex, 10, 6, 5, 20, woodMid);
            PixelDraw.FillRect(tex, 11, 6, 2, 20, woodLit);
            PixelDraw.FillRect(tex, 14, 6, 1, 20, woodDark);

            // Center iron strap
            PixelDraw.FillRect(tex, 5, 15, 10, 2, ironDark);

            PixelDraw.AddPixelOutline(tex, OutlineDark, 4);
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.12f));
        }


        internal static Sprite CreateCafeTable()
        {
            Texture2D tex = PixelDraw.CreateBlank(32, 28);
            DrawSoftOvalShadow(tex, 16f, 4.2f, 13.5f, 3.6f, 0.40f);

            Color ironDark = PixelDraw.Hex("#160e24");
            Color ironLit = PixelDraw.Hex("#473a61");
            Color clothDark = PixelDraw.Hex("#881337");
            Color clothMid = PixelDraw.Hex("#be123c");
            Color clothLit = PixelDraw.Hex("#f43f5e");
            Color trimCream = PixelDraw.Hex("#ffe4e6");

            // Two wrought-iron patio chairs flanking left & right
            for (int side = 0; side < 2; side++)
            {
                int cx = side == 0 ? 5 : 23;
                PixelDraw.FillRect(tex, cx, 4, 4, 7, ironDark);
                PixelDraw.FillRect(tex, cx, 10, 5, 2, ironLit);
                int backX = side == 0 ? cx : cx + 3;
                PixelDraw.FillRect(tex, backX, 10, 2, 10, ironDark);
                PixelDraw.SetPx(tex, backX, 19, ironLit);
            }

            // Table iron pedestal leg
            PixelDraw.FillRect(tex, 15, 4, 2, 9, ironDark);
            PixelDraw.FillRect(tex, 12, 4, 8, 2, ironDark);

            // Round bistro table with draped crimson cloth & cream trim
            PixelDraw.FillRect(tex, 9, 10, 14, 7, clothDark);
            PixelDraw.FillRect(tex, 10, 10, 12, 6, clothMid);
            PixelDraw.FillRect(tex, 9, 10, 14, 1, trimCream);
            PixelDraw.FillEllipse(tex, 16f, 17.5f, 7.5f, 4.2f, clothMid);
            PixelDraw.FillEllipse(tex, 15.5f, 18.0f, 6.2f, 3.2f, clothLit);

            // Tiny saucer & glowing golden candle on table center
            PixelDraw.FillRect(tex, 14, 17, 4, 1, trimCream);
            PixelDraw.FillRect(tex, 15, 18, 2, 3, Color.white);
            PixelDraw.SetPx(tex, 15, 21, PixelDraw.Hex("#f97316"));
            PixelDraw.SetPx(tex, 16, 22, PixelDraw.Hex("#fef08a"));

            PixelDraw.AddPixelOutline(tex, OutlineDark, 4);
            PixelDraw.AddRadialGlow(tex, 16f, 21f, 6.5f, new Color(1f, 0.80f, 0.40f, 0.34f), 2.0f);
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.12f));
        }

        internal static Sprite CreateNoticeBoard()
        {
            Texture2D tex = PixelDraw.CreateBlank(30, 34);
            DrawSoftOvalShadow(tex, 15f, 3.8f, 11.5f, 2.8f, 0.40f);

            Color woodDark = PixelDraw.Hex("#361813");
            Color woodMid = PixelDraw.Hex("#5c2a1e");
            Color woodLit = PixelDraw.Hex("#823e2d");
            Color cork = PixelDraw.Hex("#78482c");
            Color roofCol = PixelDraw.Hex("#3b1c4a");
            Color roofLit = PixelDraw.Hex("#5b2f70");

            // Twin timber posts
            PixelDraw.FillRect(tex, 6, 4, 3, 24, woodMid);
            PixelDraw.FillRect(tex, 6, 4, 1, 24, woodLit);
            PixelDraw.FillRect(tex, 21, 4, 3, 24, woodMid);
            PixelDraw.FillRect(tex, 23, 4, 1, 24, woodDark);

            // Framed cork bulletin board
            PixelDraw.FillRect(tex, 4, 12, 22, 16, woodDark);
            PixelDraw.FillRect(tex, 5, 13, 20, 14, woodLit);
            PixelDraw.FillRect(tex, 6, 14, 18, 12, cork);

            // Colorful pixel campus flyers & pins
            PixelDraw.FillRect(tex, 7, 19, 5, 6, PixelDraw.Hex("#fef3c7"));
            PixelDraw.FillRect(tex, 8, 22, 3, 1, PixelDraw.Hex("#991b1b"));
            PixelDraw.SetPx(tex, 9, 24, PixelDraw.Hex("#e11d48")); // red pin

            PixelDraw.FillRect(tex, 13, 18, 5, 7, PixelDraw.Hex("#fda4af"));
            PixelDraw.FillRect(tex, 14, 21, 3, 2, PixelDraw.Hex("#881337"));
            PixelDraw.SetPx(tex, 15, 24, PixelDraw.Hex("#fef08a"));

            PixelDraw.FillRect(tex, 19, 20, 4, 5, PixelDraw.Hex("#bae6fd"));
            PixelDraw.FillRect(tex, 8, 15, 6, 3, PixelDraw.Hex("#e9d5ff"));
            PixelDraw.FillRect(tex, 16, 15, 6, 4, PixelDraw.Hex("#fde68a"));

            // Pitched shingle roof cap
            PixelDraw.FillRect(tex, 2, 27, 26, 3, roofCol);
            PixelDraw.FillRect(tex, 4, 30, 22, 2, roofLit);
            PixelDraw.FillRect(tex, 7, 32, 16, 1, PixelDraw.Hex("#8b5cf6"));

            PixelDraw.AddPixelOutline(tex, OutlineDark, 4);
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.12f));
        }

    }
}
