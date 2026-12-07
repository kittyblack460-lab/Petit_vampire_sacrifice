using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Procedural pixel-art accessories worn by the vampire in all 4 directions:
    /// Bat Necklace, Gothic Glasses, Victorian Top Hat, Pointed Gothic Witch Hat, and Plumed Aristocrat Hat.
    /// </summary>
    internal static class VampireSpriteAccessories
    {
        internal static bool NeedsTallCanvas(string accessoryId)
        {
            return accessoryId == "top_hat"
                || accessoryId == "witch_hat"
                || accessoryId == "plumed_hat"
                || accessoryId == "royal_crown";
        }

        internal static void DrawFrontBack(
            Texture2D tex, int bob, bool isBack,
            string accessoryId, in VampireSpritePalette p)
        {
            if (string.IsNullOrEmpty(accessoryId) || accessoryId == "none" || accessoryId == "royal_crown")
                return;

            switch (accessoryId)
            {
                case "bat_necklace":
                    if (!isBack) DrawBatNecklaceFront(tex, bob, in p);
                    else DrawChokerBack(tex, bob, in p);
                    break;
                case "gothic_glasses":
                    if (!isBack) DrawGlassesFront(tex, bob, in p);
                    break;
                case "top_hat":
                    DrawTopHatFrontBack(tex, bob, isBack, in p);
                    break;
                case "witch_hat":
                    DrawWitchHatFrontBack(tex, bob, isBack, in p);
                    break;
                case "plumed_hat":
                    DrawPlumedHatFrontBack(tex, bob, isBack, in p);
                    break;
            }
        }

        internal static void DrawSide(
            Texture2D tex, int bob,
            string accessoryId, in VampireSpritePalette p)
        {
            if (string.IsNullOrEmpty(accessoryId) || accessoryId == "none" || accessoryId == "royal_crown")
                return;

            switch (accessoryId)
            {
                case "bat_necklace":
                    DrawBatNecklaceSide(tex, bob, in p);
                    break;
                case "gothic_glasses":
                    DrawGlassesSide(tex, bob, in p);
                    break;
                case "top_hat":
                    DrawTopHatSide(tex, bob, in p);
                    break;
                case "witch_hat":
                    DrawWitchHatSide(tex, bob, in p);
                    break;
                case "plumed_hat":
                    DrawPlumedHatSide(tex, bob, in p);
                    break;
            }
        }

        // =====================================================================
        // 1. BAT NECKLACE (Collar de Murcielago)
        // =====================================================================
        private static void DrawBatNecklaceFront(Texture2D tex, int bob, in VampireSpritePalette p)
        {
            Color batDark = PixelDraw.Hex("#0a0510");
            Color batMid = PixelDraw.Hex("#261538");
            Color chain = p.Silver;
            // Choker band around neck
            PixelDraw.FillRect(tex, 14, 24 + bob, 8, 1, batDark);
            PixelDraw.SetPx(tex, 15, 24 + bob, chain);
            PixelDraw.SetPx(tex, 20, 24 + bob, chain);
            // Winged bat pendant hanging on upper chest
            PixelDraw.FillRect(tex, 17, 21 + bob, 2, 3, batDark); // body
            PixelDraw.FillRect(tex, 13, 22 + bob, 4, 2, batDark); // left wing
            PixelDraw.SetPx(tex, 13, 21 + bob, batDark);
            PixelDraw.SetPx(tex, 15, 23 + bob, batMid);
            PixelDraw.FillRect(tex, 19, 22 + bob, 4, 2, batDark); // right wing
            PixelDraw.SetPx(tex, 22, 21 + bob, batDark);
            PixelDraw.SetPx(tex, 20, 23 + bob, batMid);
            // Glowing ruby heart gem in center of bat
            PixelDraw.SetPx(tex, 17, 22 + bob, p.RubyHi);
            PixelDraw.SetPx(tex, 18, 22 + bob, p.RubyMid);
            PixelDraw.SetPx(tex, 17, 21 + bob, p.RubyDark);
        }

        private static void DrawChokerBack(Texture2D tex, int bob, in VampireSpritePalette p)
        {
            PixelDraw.FillRect(tex, 15, 24 + bob, 6, 1, PixelDraw.Hex("#0a0510"));
            PixelDraw.SetPx(tex, 17, 24 + bob, p.Silver);
            PixelDraw.SetPx(tex, 18, 24 + bob, p.Silver);
        }

        private static void DrawBatNecklaceSide(Texture2D tex, int bob, in VampireSpritePalette p)
        {
            Color batDark = PixelDraw.Hex("#0a0510");
            PixelDraw.FillRect(tex, 16, 24 + bob, 6, 1, batDark);
            PixelDraw.SetPx(tex, 19, 24 + bob, p.Silver);
            PixelDraw.FillRect(tex, 20, 21 + bob, 3, 2, batDark);
            PixelDraw.SetPx(tex, 22, 22 + bob, p.RubyHi);
        }

        // =====================================================================
        // 2. GOTHIC GLASSES (Lentes Goticos - round gold frames, ruby tint)
        // =====================================================================
        private static void DrawGlassesFront(Texture2D tex, int bob, in VampireSpritePalette p)
        {
            Color rim = p.GoldMid;
            Color rimHi = p.GoldHi;
            Color lens = PixelDraw.Alpha(PixelDraw.Hex("#e11d48"), 0.58f);
            Color shine = new Color(1f, 0.92f, 0.96f, 0.92f);

            // Left round frame (x=12..16, y=28..32)
            PixelDraw.FillRect(tex, 13, 32 + bob, 3, 1, rim);
            PixelDraw.FillRect(tex, 13, 28 + bob, 3, 1, rim);
            PixelDraw.FillRect(tex, 12, 29 + bob, 1, 3, rim);
            PixelDraw.FillRect(tex, 16, 29 + bob, 1, 3, rim);
            for (int y = 29; y <= 31; y++)
                for (int x = 13; x <= 15; x++)
                    PixelDraw.BlendPx(tex, x, y + bob, lens);
            PixelDraw.SetPx(tex, 13, 31 + bob, shine);
            PixelDraw.SetPx(tex, 14, 32 + bob, rimHi);

            // Nose bridge
            PixelDraw.FillRect(tex, 17, 30 + bob, 2, 1, rimHi);

            // Right round frame (x=19..23, y=28..32)
            PixelDraw.FillRect(tex, 20, 32 + bob, 3, 1, rim);
            PixelDraw.FillRect(tex, 20, 28 + bob, 3, 1, rim);
            PixelDraw.FillRect(tex, 19, 29 + bob, 1, 3, rim);
            PixelDraw.FillRect(tex, 23, 29 + bob, 1, 3, rim);
            for (int y = 29; y <= 31; y++)
                for (int x = 20; x <= 22; x++)
                    PixelDraw.BlendPx(tex, x, y + bob, lens);
            PixelDraw.SetPx(tex, 20, 31 + bob, shine);
            PixelDraw.SetPx(tex, 21, 32 + bob, rimHi);

            // Temple arms
            PixelDraw.SetPx(tex, 11, 30 + bob, rim);
            PixelDraw.SetPx(tex, 24, 30 + bob, rim);
        }

        private static void DrawGlassesSide(Texture2D tex, int bob, in VampireSpritePalette p)
        {
            Color rim = p.GoldMid;
            Color lens = PixelDraw.Alpha(PixelDraw.Hex("#e11d48"), 0.62f);
            // Round profile lens over eye (x=20..23, y=28..32)
            PixelDraw.FillRect(tex, 20, 32 + bob, 3, 1, rim);
            PixelDraw.FillRect(tex, 20, 28 + bob, 3, 1, rim);
            PixelDraw.FillRect(tex, 19, 29 + bob, 1, 3, rim);
            PixelDraw.FillRect(tex, 23, 29 + bob, 1, 3, rim);
            for (int y = 29; y <= 31; y++)
                for (int x = 20; x <= 22; x++)
                    PixelDraw.BlendPx(tex, x, y + bob, lens);
            PixelDraw.SetPx(tex, 21, 31 + bob, Color.white);
            // Gold arm back to ear
            PixelDraw.FillRect(tex, 15, 30 + bob, 4, 1, p.GoldHi);
        }

        // =====================================================================
        // 3. GOTHIC TOP HAT (Sombrero de Copa)
        // =====================================================================
        private static void DrawTopHatFrontBack(Texture2D tex, int bob, bool isBack, in VampireSpritePalette p)
        {
            Color dark = PixelDraw.Hex("#0c0712");
            Color mid = PixelDraw.Hex("#1e162b");
            Color hi = PixelDraw.Hex("#3b2d52");

            int y0 = 37 + bob;
            // Wide upturned brim
            PixelDraw.FillRect(tex, 8, y0, 20, 2, dark);
            PixelDraw.FillRect(tex, 9, y0 + 1, 18, 1, mid);
            PixelDraw.SetPx(tex, 8, y0 + 1, hi);
            PixelDraw.SetPx(tex, 27, y0 + 1, hi);

            // Tall stovepipe crown (y0+2 .. y0+9)
            PixelDraw.FillRect(tex, 12, y0 + 2, 12, 8, mid);
            PixelDraw.FillRect(tex, 11, y0 + 7, 14, 3, mid); // slight Victorian flare at top
            PixelDraw.FillRect(tex, 12, y0 + 2, 2, 8, dark);
            PixelDraw.FillRect(tex, 22, y0 + 2, 2, 8, dark);
            PixelDraw.FillRect(tex, 14, y0 + 4, 2, 5, hi);
            PixelDraw.FillRect(tex, 11, y0 + 9, 14, 1, hi);

            // Crimson velvet ribbon band & gold buckle
            PixelDraw.FillRect(tex, 12, y0 + 2, 12, 2, p.RubyMid);
            PixelDraw.FillRect(tex, 12, y0 + 2, 12, 1, p.RubyDark);
            if (!isBack)
            {
                PixelDraw.FillRect(tex, 16, y0 + 2, 4, 2, p.GoldMid);
                PixelDraw.SetPx(tex, 17, y0 + 3, p.GoldHi);
                PixelDraw.SetPx(tex, 18, y0 + 2, p.RubyHi);
            }
        }

        private static void DrawTopHatSide(Texture2D tex, int bob, in VampireSpritePalette p)
        {
            Color dark = PixelDraw.Hex("#0c0712");
            Color mid = PixelDraw.Hex("#1e162b");
            Color hi = PixelDraw.Hex("#3b2d52");

            int y0 = 37 + bob;
            PixelDraw.FillRect(tex, 9, y0, 18, 2, dark);
            PixelDraw.FillRect(tex, 10, y0 + 1, 16, 1, mid);
            PixelDraw.FillRect(tex, 13, y0 + 2, 10, 8, mid);
            PixelDraw.FillRect(tex, 12, y0 + 7, 12, 3, mid);
            PixelDraw.FillRect(tex, 13, y0 + 2, 2, 8, dark);
            PixelDraw.FillRect(tex, 19, y0 + 4, 2, 5, hi);
            PixelDraw.FillRect(tex, 12, y0 + 9, 12, 1, hi);
            PixelDraw.FillRect(tex, 13, y0 + 2, 10, 2, p.RubyMid);
            PixelDraw.FillRect(tex, 20, y0 + 2, 2, 2, p.GoldMid);
            PixelDraw.SetPx(tex, 21, y0 + 3, p.GoldHi);
        }

        // =====================================================================
        // 4. POINTED GOTHIC WITCH HAT (Sombrero Gotico)
        // =====================================================================
        private static void DrawWitchHatFrontBack(Texture2D tex, int bob, bool isBack, in VampireSpritePalette p)
        {
            Color dark = PixelDraw.Hex("#10061c");
            Color mid = PixelDraw.Hex("#261242");
            Color hi = PixelDraw.Hex("#4c287a");

            int y0 = 37 + bob;
            // Broad dramatic gothic brim
            PixelDraw.FillRect(tex, 6, y0, 24, 2, dark);
            PixelDraw.FillRect(tex, 8, y0 + 1, 20, 1, mid);
            PixelDraw.SetPx(tex, 6, y0 - 1, dark);
            PixelDraw.SetPx(tex, 29, y0 - 1, dark);

            // Tapered pointed cone leaning charmingly to the right
            PixelDraw.FillRect(tex, 11, y0 + 2, 14, 2, mid);
            PixelDraw.FillRect(tex, 12, y0 + 4, 12, 2, mid);
            PixelDraw.FillRect(tex, 14, y0 + 6, 9, 2, mid);
            PixelDraw.FillRect(tex, 17, y0 + 8, 6, 1, dark);
            PixelDraw.FillRect(tex, 20, y0 + 9, 4, 1, dark);
            PixelDraw.SetPx(tex, 23, y0 + 8, hi);

            // Shading & highlights
            PixelDraw.FillRect(tex, 11, y0 + 2, 2, 4, dark);
            PixelDraw.FillRect(tex, 15, y0 + 4, 2, 3, hi);
            PixelDraw.SetPx(tex, 18, y0 + 7, hi);

            // Crimson-violet band & silver crescent buckle
            PixelDraw.FillRect(tex, 11, y0 + 2, 14, 2, p.RubyMid);
            PixelDraw.FillRect(tex, 11, y0 + 2, 14, 1, p.RubyDark);
            if (!isBack)
            {
                PixelDraw.FillRect(tex, 16, y0 + 2, 4, 2, p.Silver);
                PixelDraw.SetPx(tex, 17, y0 + 3, Color.white);
                PixelDraw.SetPx(tex, 18, y0 + 2, p.RubyHi);
            }
        }

        private static void DrawWitchHatSide(Texture2D tex, int bob, in VampireSpritePalette p)
        {
            Color dark = PixelDraw.Hex("#10061c");
            Color mid = PixelDraw.Hex("#261242");
            Color hi = PixelDraw.Hex("#4c287a");

            int y0 = 37 + bob;
            PixelDraw.FillRect(tex, 7, y0, 22, 2, dark);
            PixelDraw.FillRect(tex, 9, y0 + 1, 18, 1, mid);
            PixelDraw.FillRect(tex, 12, y0 + 2, 12, 2, mid);
            PixelDraw.FillRect(tex, 12, y0 + 4, 10, 2, mid);
            PixelDraw.FillRect(tex, 11, y0 + 6, 8, 2, mid);
            PixelDraw.FillRect(tex, 9, y0 + 8, 6, 1, dark);
            PixelDraw.FillRect(tex, 8, y0 + 9, 3, 1, dark);
            PixelDraw.FillRect(tex, 16, y0 + 4, 2, 3, hi);
            PixelDraw.FillRect(tex, 12, y0 + 2, 12, 2, p.RubyMid);
            PixelDraw.FillRect(tex, 20, y0 + 2, 2, 2, p.Silver);
        }

        // =====================================================================
        // 5. PLUMED ARISTOCRAT HAT (Sombrero con Pluma)
        // =====================================================================
        private static void DrawPlumedHatFrontBack(Texture2D tex, int bob, bool isBack, in VampireSpritePalette p)
        {
            Color dark = PixelDraw.Hex("#120916");
            Color mid = PixelDraw.Hex("#2b1630");
            Color hi = PixelDraw.Hex("#4d2a57");

            int y0 = 37 + bob;
            // Cavalier upturned wide brim
            PixelDraw.FillRect(tex, 7, y0, 22, 2, dark);
            PixelDraw.FillRect(tex, 8, y0 + 1, 20, 2, mid);
            PixelDraw.FillRect(tex, 7, y0 + 2, 3, 2, hi);
            PixelDraw.FillRect(tex, 26, y0 + 2, 3, 2, hi);

            // Low rounded aristocrat crown
            PixelDraw.FillRect(tex, 11, y0 + 2, 14, 5, mid);
            PixelDraw.FillRect(tex, 13, y0 + 7, 10, 1, hi);
            PixelDraw.FillRect(tex, 11, y0 + 2, 2, 4, dark);
            PixelDraw.FillRect(tex, 23, y0 + 2, 2, 4, dark);

            // Gold sash band
            PixelDraw.FillRect(tex, 11, y0 + 2, 14, 1, p.GoldMid);
            if (!isBack) PixelDraw.SetPx(tex, 18, y0 + 2, p.GoldHi);

            // Sweeping crimson feather plume on right side
            PixelDraw.FillRect(tex, 22, y0 + 4, 5, 3, p.RubyMid);
            PixelDraw.FillRect(tex, 25, y0 + 6, 5, 3, p.RubyHi);
            PixelDraw.FillRect(tex, 28, y0 + 5, 3, 3, p.RubyMid);
            PixelDraw.SetPx(tex, 30, y0 + 4, p.RubyDark);
            PixelDraw.SetPx(tex, 26, y0 + 8, Color.white);
        }

        private static void DrawPlumedHatSide(Texture2D tex, int bob, in VampireSpritePalette p)
        {
            Color dark = PixelDraw.Hex("#120916");
            Color mid = PixelDraw.Hex("#2b1630");
            Color hi = PixelDraw.Hex("#4d2a57");

            int y0 = 37 + bob;
            PixelDraw.FillRect(tex, 8, y0, 20, 2, dark);
            PixelDraw.FillRect(tex, 9, y0 + 1, 18, 2, mid);
            PixelDraw.FillRect(tex, 12, y0 + 2, 12, 5, mid);
            PixelDraw.FillRect(tex, 14, y0 + 7, 8, 1, hi);
            PixelDraw.FillRect(tex, 12, y0 + 2, 12, 1, p.GoldMid);
            // Flowing crimson plume trailing behind head
            PixelDraw.FillRect(tex, 9, y0 + 4, 6, 3, p.RubyMid);
            PixelDraw.FillRect(tex, 6, y0 + 6, 6, 3, p.RubyHi);
            PixelDraw.FillRect(tex, 4, y0 + 5, 4, 3, p.RubyMid);
            PixelDraw.SetPx(tex, 3, y0 + 4, p.RubyDark);
        }
    }
}
