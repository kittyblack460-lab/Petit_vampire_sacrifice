using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Procedural pixel-art accessories worn by the vampire in all 4 directions:
    /// Neck (Bat Necklace, Crimson Scarf, Black Rose Brooch),
    /// Face (Gothic Glasses, Gold Monocle, Masquerade Mask),
    /// Head (Victorian Top Hat, Pointed Gothic Witch Hat, Plumed Aristocrat Hat).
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
                case "crimson_scarf":
                    if (!isBack) DrawCrimsonScarfFront(tex, bob, in p);
                    else DrawCrimsonScarfBack(tex, bob, in p);
                    break;
                case "black_rose_brooch":
                    if (!isBack) DrawBlackRoseBroochFront(tex, bob, in p);
                    else DrawBlackRoseBroochBack(tex, bob, in p);
                    break;
                case "gothic_glasses":
                    if (!isBack) DrawGlassesFront(tex, bob, in p);
                    break;
                case "gold_monocle":
                    if (!isBack) DrawGoldMonocleFront(tex, bob, in p);
                    break;
                case "masquerade_mask":
                    if (!isBack) DrawMasqueradeMaskFront(tex, bob, in p);
                    else DrawMasqueradeMaskBack(tex, bob, in p);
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
                case "crimson_scarf":
                    DrawCrimsonScarfSide(tex, bob, in p);
                    break;
                case "black_rose_brooch":
                    DrawBlackRoseBroochSide(tex, bob, in p);
                    break;
                case "gothic_glasses":
                    DrawGlassesSide(tex, bob, in p);
                    break;
                case "gold_monocle":
                    DrawGoldMonocleSide(tex, bob, in p);
                    break;
                case "masquerade_mask":
                    DrawMasqueradeMaskSide(tex, bob, in p);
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

        // =====================================================================
        // 6. GOLD MONOCLE (Monocle d'Or - round gold lens on right eye + chain)
        // =====================================================================
        private static void DrawGoldMonocleFront(Texture2D tex, int bob, in VampireSpritePalette p)
        {
            Color rimDark = p.GoldDark;
            Color rim = p.GoldMid;
            Color rimHi = p.GoldHi;
            Color lens = PixelDraw.Alpha(PixelDraw.Hex("#fcd34d"), 0.42f);
            Color shine = new Color(1f, 0.98f, 0.88f, 0.94f);
            Color shineSoft = PixelDraw.Alpha(Color.white, 0.45f);

            // Round gold rim around right eye (x=19..23, y=28..32)
            PixelDraw.FillRect(tex, 20, 32 + bob, 3, 1, rim);
            PixelDraw.SetPx(tex, 21, 32 + bob, rimHi);
            PixelDraw.FillRect(tex, 20, 28 + bob, 3, 1, rim);
            PixelDraw.SetPx(tex, 22, 28 + bob, rimDark);
            PixelDraw.FillRect(tex, 19, 29 + bob, 1, 3, rim);
            PixelDraw.FillRect(tex, 23, 29 + bob, 1, 3, rim);
            PixelDraw.SetPx(tex, 24, 30 + bob, rimHi); // chain clasp lug

            // Warm gold-tinted transparent glass + bright reflection
            for (int y = 29; y <= 31; y++)
                for (int x = 20; x <= 22; x++)
                    PixelDraw.BlendPx(tex, x, y + bob, lens);
            PixelDraw.SetPx(tex, 20, 31 + bob, shine);
            PixelDraw.BlendPx(tex, 21, 31 + bob, shineSoft);

            // Fine aristocratic gold chain draping down cheek to collar
            PixelDraw.SetPx(tex, 24, 29 + bob, rim);
            PixelDraw.SetPx(tex, 24, 28 + bob, rimHi);
            PixelDraw.SetPx(tex, 23, 27 + bob, rim);
            PixelDraw.SetPx(tex, 23, 26 + bob, rimDark);
            PixelDraw.SetPx(tex, 22, 25 + bob, rim);
            PixelDraw.SetPx(tex, 21, 24 + bob, rimHi);
            PixelDraw.SetPx(tex, 20, 23 + bob, rimDark);
        }

        private static void DrawGoldMonocleSide(Texture2D tex, int bob, in VampireSpritePalette p)
        {
            Color rimDark = p.GoldDark;
            Color rim = p.GoldMid;
            Color rimHi = p.GoldHi;
            Color lens = PixelDraw.Alpha(PixelDraw.Hex("#fcd34d"), 0.44f);
            Color shine = new Color(1f, 0.98f, 0.88f, 0.94f);

            // Round gold rim around profile eye (x=19..23, y=28..32)
            PixelDraw.FillRect(tex, 20, 32 + bob, 3, 1, rim);
            PixelDraw.SetPx(tex, 21, 32 + bob, rimHi);
            PixelDraw.FillRect(tex, 20, 28 + bob, 3, 1, rim);
            PixelDraw.FillRect(tex, 19, 29 + bob, 1, 3, rim);
            PixelDraw.FillRect(tex, 23, 29 + bob, 1, 3, rim);

            // Tinted glass lens + specular glint
            for (int y = 29; y <= 31; y++)
                for (int x = 20; x <= 22; x++)
                    PixelDraw.BlendPx(tex, x, y + bob, lens);
            PixelDraw.SetPx(tex, 21, 31 + bob, shine);

            // Fine chain trailing down cheek toward neck
            PixelDraw.SetPx(tex, 18, 29 + bob, rimHi);
            PixelDraw.SetPx(tex, 18, 28 + bob, rim);
            PixelDraw.SetPx(tex, 18, 27 + bob, rimDark);
            PixelDraw.SetPx(tex, 19, 26 + bob, rim);
            PixelDraw.SetPx(tex, 19, 25 + bob, rimHi);
            PixelDraw.SetPx(tex, 20, 24 + bob, rim);
            PixelDraw.SetPx(tex, 20, 23 + bob, rimDark);
        }

        // =====================================================================
        // 7. MASQUERADE MASK (Masque de Bal - Venetian crimson & gold half-mask)
        // =====================================================================
        private static void DrawMasqueradeMaskFront(Texture2D tex, int bob, in VampireSpritePalette p)
        {
            Color maskDark = PixelDraw.Hex("#4a0618");
            Color maskMid = PixelDraw.Hex("#881337");
            Color maskHi = PixelDraw.Hex("#be123c");
            Color goldDark = p.GoldDark;
            Color gold = p.GoldMid;
            Color goldHi = p.GoldHi;

            // Winged Venetian temple points (y = 33 + bob)
            PixelDraw.SetPx(tex, 10, 33 + bob, goldHi);
            PixelDraw.SetPx(tex, 11, 33 + bob, gold);
            PixelDraw.SetPx(tex, 12, 33 + bob, maskHi);
            PixelDraw.SetPx(tex, 23, 33 + bob, maskHi);
            PixelDraw.SetPx(tex, 24, 33 + bob, gold);
            PixelDraw.SetPx(tex, 25, 33 + bob, goldHi);

            // Upper brow arch (y = 32 + bob)
            PixelDraw.FillRect(tex, 11, 32 + bob, 14, 1, maskMid);
            PixelDraw.FillRect(tex, 13, 32 + bob, 3, 1, maskHi);
            PixelDraw.FillRect(tex, 20, 32 + bob, 3, 1, maskHi);
            PixelDraw.SetPx(tex, 11, 32 + bob, gold);
            PixelDraw.SetPx(tex, 12, 32 + bob, goldHi);
            PixelDraw.SetPx(tex, 14, 32 + bob, gold);
            PixelDraw.SetPx(tex, 16, 32 + bob, gold);
            PixelDraw.SetPx(tex, 17, 32 + bob, maskHi);
            PixelDraw.SetPx(tex, 18, 32 + bob, maskHi);
            PixelDraw.SetPx(tex, 19, 32 + bob, gold);
            PixelDraw.SetPx(tex, 21, 32 + bob, gold);
            PixelDraw.SetPx(tex, 23, 32 + bob, goldHi);
            PixelDraw.SetPx(tex, 24, 32 + bob, gold);

            // Mid rows (y = 29..31 + bob): carefully framing around eyes (13..15 and 20..22)
            // Left outer edge (x = 11..12)
            PixelDraw.SetPx(tex, 11, 31 + bob, maskDark);
            PixelDraw.SetPx(tex, 12, 31 + bob, maskMid);
            PixelDraw.SetPx(tex, 11, 30 + bob, maskDark);
            PixelDraw.SetPx(tex, 12, 30 + bob, maskHi);
            PixelDraw.SetPx(tex, 11, 29 + bob, goldDark);
            PixelDraw.SetPx(tex, 12, 29 + bob, maskMid);

            // Right outer edge (x = 23..24)
            PixelDraw.SetPx(tex, 23, 31 + bob, maskMid);
            PixelDraw.SetPx(tex, 24, 31 + bob, maskDark);
            PixelDraw.SetPx(tex, 23, 30 + bob, maskHi);
            PixelDraw.SetPx(tex, 24, 30 + bob, maskDark);
            PixelDraw.SetPx(tex, 23, 29 + bob, maskMid);
            PixelDraw.SetPx(tex, 24, 29 + bob, goldDark);

            // Central nasal bridge (x = 16..19) with ruby centerpiece
            PixelDraw.SetPx(tex, 16, 31 + bob, maskMid);
            PixelDraw.SetPx(tex, 17, 31 + bob, gold);
            PixelDraw.SetPx(tex, 18, 31 + bob, gold);
            PixelDraw.SetPx(tex, 19, 31 + bob, maskMid);
            PixelDraw.SetPx(tex, 16, 30 + bob, maskDark);
            PixelDraw.SetPx(tex, 17, 30 + bob, p.RubyHi);
            PixelDraw.SetPx(tex, 18, 30 + bob, p.RubyMid);
            PixelDraw.SetPx(tex, 19, 30 + bob, maskDark);
            PixelDraw.SetPx(tex, 16, 29 + bob, maskMid);
            PixelDraw.SetPx(tex, 17, 29 + bob, maskDark);
            PixelDraw.SetPx(tex, 18, 29 + bob, maskDark);
            PixelDraw.SetPx(tex, 19, 29 + bob, maskMid);

            // Lower scalloped cheek border under eyes (y = 28 + bob)
            PixelDraw.SetPx(tex, 12, 28 + bob, maskDark);
            PixelDraw.SetPx(tex, 13, 28 + bob, gold);
            PixelDraw.SetPx(tex, 14, 28 + bob, maskMid);
            PixelDraw.SetPx(tex, 15, 28 + bob, maskDark);
            PixelDraw.SetPx(tex, 16, 28 + bob, goldDark);

            PixelDraw.SetPx(tex, 19, 28 + bob, goldDark);
            PixelDraw.SetPx(tex, 20, 28 + bob, maskDark);
            PixelDraw.SetPx(tex, 21, 28 + bob, maskMid);
            PixelDraw.SetPx(tex, 22, 28 + bob, gold);
            PixelDraw.SetPx(tex, 23, 28 + bob, maskDark);
        }

        private static void DrawMasqueradeMaskBack(Texture2D tex, int bob, in VampireSpritePalette p)
        {
            Color ribbonDark = PixelDraw.Hex("#2e0612");
            Color ribbonMid = PixelDraw.Hex("#7a102e");
            Color ribbonHi = PixelDraw.Hex("#be123c");

            // Discreet velvet ribbon tied behind hair at y = 30 + bob
            PixelDraw.FillRect(tex, 12, 30 + bob, 12, 1, ribbonDark);
            PixelDraw.SetPx(tex, 17, 30 + bob, ribbonHi);
            PixelDraw.SetPx(tex, 18, 30 + bob, ribbonMid);
            PixelDraw.SetPx(tex, 16, 29 + bob, ribbonMid);
            PixelDraw.SetPx(tex, 19, 29 + bob, ribbonMid);
            PixelDraw.SetPx(tex, 15, 28 + bob, ribbonDark);
            PixelDraw.SetPx(tex, 20, 28 + bob, ribbonDark);
        }

        private static void DrawMasqueradeMaskSide(Texture2D tex, int bob, in VampireSpritePalette p)
        {
            Color maskDark = PixelDraw.Hex("#4a0618");
            Color maskMid = PixelDraw.Hex("#881337");
            Color maskHi = PixelDraw.Hex("#be123c");
            Color goldDark = p.GoldDark;
            Color gold = p.GoldMid;
            Color goldHi = p.GoldHi;

            // Winged temple flair sweeping toward ear
            PixelDraw.SetPx(tex, 17, 33 + bob, goldHi);
            PixelDraw.SetPx(tex, 18, 33 + bob, gold);
            PixelDraw.SetPx(tex, 19, 33 + bob, maskHi);

            // Brow arch above eye (y = 32 + bob)
            PixelDraw.FillRect(tex, 18, 32 + bob, 6, 1, maskMid);
            PixelDraw.SetPx(tex, 18, 32 + bob, gold);
            PixelDraw.SetPx(tex, 21, 32 + bob, goldHi);
            PixelDraw.SetPx(tex, 23, 32 + bob, gold);

            // Mask sides framing eye (eye is x = 20..22, y = 29..31 -> left open)
            PixelDraw.SetPx(tex, 18, 31 + bob, maskMid);
            PixelDraw.SetPx(tex, 19, 31 + bob, maskHi);
            PixelDraw.SetPx(tex, 18, 30 + bob, maskDark);
            PixelDraw.SetPx(tex, 19, 30 + bob, maskMid);
            PixelDraw.SetPx(tex, 19, 29 + bob, maskDark);

            PixelDraw.SetPx(tex, 23, 31 + bob, maskMid);
            PixelDraw.SetPx(tex, 23, 30 + bob, p.RubyHi);
            PixelDraw.SetPx(tex, 23, 29 + bob, maskDark);

            // Lower cheek border under eye (y = 28 + bob)
            PixelDraw.SetPx(tex, 19, 28 + bob, goldDark);
            PixelDraw.SetPx(tex, 20, 28 + bob, maskDark);
            PixelDraw.SetPx(tex, 21, 28 + bob, gold);
            PixelDraw.SetPx(tex, 22, 28 + bob, maskMid);

            // Dark ribbon extending back and tied behind head
            PixelDraw.FillRect(tex, 13, 30 + bob, 5, 1, PixelDraw.Hex("#2e0612"));
            PixelDraw.SetPx(tex, 13, 30 + bob, maskMid);
            PixelDraw.SetPx(tex, 12, 29 + bob, PixelDraw.Hex("#2e0612"));
        }

        // =====================================================================
        // 8. CRIMSON SCARF (Foulard Cramoisi - draped burgundy velvet scarf)
        // =====================================================================
        private static void DrawCrimsonScarfFront(Texture2D tex, int bob, in VampireSpritePalette p)
        {
            Color dark = PixelDraw.Hex("#58081c");
            Color mid = PixelDraw.Hex("#9f1239");
            Color hi = PixelDraw.Hex("#e11d48");
            Color spec = PixelDraw.Hex("#fb7185");
            Color fringe = p.GoldMid;
            Color fringeHi = p.GoldHi;

            // Plush velvet wrap around neck (y = 23..25 + bob)
            PixelDraw.FillRect(tex, 13, 23 + bob, 10, 3, mid);
            PixelDraw.FillRect(tex, 14, 25 + bob, 8, 1, hi);
            PixelDraw.SetPx(tex, 15, 25 + bob, spec);
            PixelDraw.SetPx(tex, 20, 25 + bob, spec);
            PixelDraw.FillRect(tex, 13, 23 + bob, 10, 1, dark);
            // Draped fold creases
            PixelDraw.SetPx(tex, 15, 24 + bob, dark);
            PixelDraw.SetPx(tex, 16, 24 + bob, hi);
            PixelDraw.SetPx(tex, 19, 24 + bob, dark);
            PixelDraw.SetPx(tex, 20, 24 + bob, hi);

            // Overlapping knot & sweeping chest drape on left side
            PixelDraw.FillRect(tex, 14, 21 + bob, 4, 2, hi);
            PixelDraw.FillRect(tex, 14, 21 + bob, 1, 2, dark);
            PixelDraw.FillRect(tex, 13, 18 + bob, 3, 3, mid);
            PixelDraw.FillRect(tex, 13, 18 + bob, 1, 3, dark);
            PixelDraw.SetPx(tex, 15, 20 + bob, hi);
            PixelDraw.SetPx(tex, 14, 19 + bob, hi);
            // Gold fringe tips
            PixelDraw.SetPx(tex, 13, 17 + bob, fringe);
            PixelDraw.SetPx(tex, 14, 17 + bob, fringeHi);
            PixelDraw.SetPx(tex, 15, 17 + bob, fringe);

            // Secondary shorter fold on right chest
            PixelDraw.FillRect(tex, 19, 21 + bob, 3, 2, mid);
            PixelDraw.SetPx(tex, 21, 21 + bob, dark);
            PixelDraw.SetPx(tex, 20, 20 + bob, fringe);
        }

        private static void DrawCrimsonScarfBack(Texture2D tex, int bob, in VampireSpritePalette p)
        {
            Color dark = PixelDraw.Hex("#58081c");
            Color mid = PixelDraw.Hex("#9f1239");
            Color hi = PixelDraw.Hex("#e11d48");
            Color fringe = p.GoldMid;
            Color fringeHi = p.GoldHi;

            // Neck wrap from behind
            PixelDraw.FillRect(tex, 13, 23 + bob, 10, 3, mid);
            PixelDraw.FillRect(tex, 14, 25 + bob, 8, 1, hi);
            PixelDraw.FillRect(tex, 13, 23 + bob, 10, 1, dark);

            // Rear draped tail hanging over shoulder blade
            PixelDraw.FillRect(tex, 19, 19 + bob, 3, 4, mid);
            PixelDraw.FillRect(tex, 21, 19 + bob, 1, 4, dark);
            PixelDraw.SetPx(tex, 20, 21 + bob, hi);
            PixelDraw.SetPx(tex, 19, 18 + bob, fringe);
            PixelDraw.SetPx(tex, 20, 18 + bob, fringeHi);
            PixelDraw.SetPx(tex, 21, 18 + bob, fringe);
        }

        private static void DrawCrimsonScarfSide(Texture2D tex, int bob, in VampireSpritePalette p)
        {
            Color dark = PixelDraw.Hex("#58081c");
            Color mid = PixelDraw.Hex("#9f1239");
            Color hi = PixelDraw.Hex("#e11d48");
            Color spec = PixelDraw.Hex("#fb7185");
            Color fringe = p.GoldMid;
            Color fringeHi = p.GoldHi;

            // Wrapped around side neck
            PixelDraw.FillRect(tex, 15, 23 + bob, 8, 3, mid);
            PixelDraw.FillRect(tex, 16, 25 + bob, 6, 1, hi);
            PixelDraw.FillRect(tex, 15, 23 + bob, 8, 1, dark);
            PixelDraw.SetPx(tex, 21, 24 + bob, spec);

            // Front chest tuck
            PixelDraw.FillRect(tex, 20, 21 + bob, 3, 2, mid);
            PixelDraw.SetPx(tex, 22, 22 + bob, hi);

            // Trailing tail fluttering behind shoulder
            PixelDraw.FillRect(tex, 13, 21 + bob, 3, 2, mid);
            PixelDraw.FillRect(tex, 11, 20 + bob, 3, 2, mid);
            PixelDraw.SetPx(tex, 12, 21 + bob, hi);
            PixelDraw.SetPx(tex, 13, 20 + bob, dark);
            PixelDraw.SetPx(tex, 11, 19 + bob, dark);
            PixelDraw.SetPx(tex, 10, 20 + bob, fringeHi);
            PixelDraw.SetPx(tex, 10, 19 + bob, fringe);
        }

        // =====================================================================
        // 9. BLACK ROSE BROOCH (Broche Rose Noire - obsidian rose & ruby core)
        // =====================================================================
        private static void DrawBlackRoseBroochFront(Texture2D tex, int bob, in VampireSpritePalette p)
        {
            Color roseDark = PixelDraw.Hex("#09040d");
            Color roseMid = PixelDraw.Hex("#231533");
            Color roseHi = PixelDraw.Hex("#473063");
            Color leafDark = PixelDraw.Hex("#0f2e22");
            Color leafHi = PixelDraw.Hex("#1e5940");
            Color metal = p.Silver;
            Color gold = p.GoldHi;

            // Collar ribbon & clasps
            PixelDraw.FillRect(tex, 15, 24 + bob, 6, 1, roseDark);
            PixelDraw.SetPx(tex, 15, 24 + bob, metal);
            PixelDraw.SetPx(tex, 20, 24 + bob, metal);

            // Tiny dark gothic leaves flanking the rose
            PixelDraw.SetPx(tex, 15, 22 + bob, leafDark);
            PixelDraw.SetPx(tex, 15, 21 + bob, leafHi);
            PixelDraw.SetPx(tex, 21, 22 + bob, leafDark);
            PixelDraw.SetPx(tex, 21, 21 + bob, leafHi);

            // Sculpted black rose petals (x = 16..20, y = 21..23 + bob)
            PixelDraw.FillRect(tex, 16, 21 + bob, 5, 3, roseDark);
            PixelDraw.SetPx(tex, 17, 23 + bob, roseHi);
            PixelDraw.SetPx(tex, 19, 23 + bob, roseMid);
            PixelDraw.SetPx(tex, 16, 21 + bob, roseMid);
            PixelDraw.SetPx(tex, 20, 21 + bob, roseMid);
            PixelDraw.SetPx(tex, 17, 21 + bob, roseHi);
            PixelDraw.SetPx(tex, 19, 21 + bob, roseHi);

            // Silver/gold bezel glints around the rose
            PixelDraw.SetPx(tex, 18, 24 + bob, metal);
            PixelDraw.SetPx(tex, 16, 22 + bob, metal);
            PixelDraw.SetPx(tex, 20, 22 + bob, metal);
            PixelDraw.SetPx(tex, 18, 20 + bob, gold);

            // Glowing ruby heart at rose center
            PixelDraw.SetPx(tex, 18, 22 + bob, p.RubyHi);
            PixelDraw.SetPx(tex, 17, 22 + bob, p.RubyMid);
            PixelDraw.SetPx(tex, 19, 22 + bob, p.RubyDark);
            PixelDraw.SetPx(tex, 18, 23 + bob, p.RubyMid);
        }

        private static void DrawBlackRoseBroochBack(Texture2D tex, int bob, in VampireSpritePalette p)
        {
            // Discreet collar band & metallic clasp at back of neck
            PixelDraw.FillRect(tex, 15, 24 + bob, 6, 1, PixelDraw.Hex("#09040d"));
            PixelDraw.SetPx(tex, 17, 24 + bob, p.Silver);
            PixelDraw.SetPx(tex, 18, 24 + bob, p.GoldHi);
        }

        private static void DrawBlackRoseBroochSide(Texture2D tex, int bob, in VampireSpritePalette p)
        {
            Color roseDark = PixelDraw.Hex("#09040d");
            Color roseMid = PixelDraw.Hex("#231533");
            Color roseHi = PixelDraw.Hex("#473063");
            Color leafDark = PixelDraw.Hex("#0f2e22");
            Color leafHi = PixelDraw.Hex("#1e5940");

            // Collar ribbon along side neck
            PixelDraw.FillRect(tex, 16, 24 + bob, 6, 1, roseDark);

            // Leaf tucked behind rose
            PixelDraw.SetPx(tex, 19, 22 + bob, leafDark);
            PixelDraw.SetPx(tex, 19, 21 + bob, leafHi);

            // Sculpted rose brooch on front collar (x = 20..22, y = 21..24 + bob)
            PixelDraw.FillRect(tex, 20, 21 + bob, 3, 3, roseDark);
            PixelDraw.SetPx(tex, 21, 24 + bob, p.Silver);
            PixelDraw.SetPx(tex, 22, 24 + bob, p.Silver);
            PixelDraw.SetPx(tex, 20, 23 + bob, roseHi);
            PixelDraw.SetPx(tex, 21, 21 + bob, roseMid);
            PixelDraw.SetPx(tex, 22, 23 + bob, roseHi);
            PixelDraw.SetPx(tex, 22, 22 + bob, p.RubyHi);
            PixelDraw.SetPx(tex, 21, 22 + bob, p.RubyMid);
            PixelDraw.SetPx(tex, 22, 20 + bob, p.GoldHi);
        }
    }
}
