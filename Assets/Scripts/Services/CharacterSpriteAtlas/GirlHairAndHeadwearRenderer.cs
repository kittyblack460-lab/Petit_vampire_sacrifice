using UnityEngine;
using static CrimsonCampus.CharacterSpriteCommon;

namespace CrimsonCampus
{
    /// <summary>
    /// Procedural origin-authentic hair, facial features, and archetype headwear
    /// adapted to Slim / Average / Curvy body metrics on a 44x46 canvas.
    /// </summary>
    internal static class GirlHairAndHeadwearRenderer
    {
        internal static void DrawGirlBackHairLayer(
            Texture2D tex, string archId, GirlOrigin origin, GirlBodyMetrics m, GirlPalette pal,
            int style, int bob, int sway)
        {
            int hx = m.HeadX;
            int hw = m.HeadW;
            int hy = m.HeadY + bob;
            int cx = m.Cx;
            bool isCheer = archId == "cheer" || archId == "cheer_junior";

            // 1. Origin-authentic silhouettes first!
            if (origin == GirlOrigin.Noire)
            {
                if (style == 0)
                {
                    // Lush voluminous Afro halo behind head & shoulders
                    float afroR = hw * 0.5f + 3.4f;
                    PixelDraw.FillEllipse(tex, cx, hy + 8.5f, afroR, 7.6f, pal.HairBase);
                    PixelDraw.FillEllipse(tex, cx, hy + 8.0f, afroR - 1.2f, 6.2f, pal.HairDark);
                    PixelDraw.FillEllipse(tex, cx, hy + 8.8f, afroR - 1.8f, 6.4f, pal.HairBase);
                    // Curly highlight pixels around halo
                    PixelDraw.SetPx(tex, hx - 2, hy + 9, pal.HairHi);
                    PixelDraw.SetPx(tex, hx + hw + 1, hy + 9, pal.HairHi);
                    PixelDraw.SetPx(tex, cx - 4, hy + 14, pal.HairHi);
                    PixelDraw.SetPx(tex, cx + 4, hy + 14, pal.HairHi);
                    return;
                }
                if (style == 1)
                {
                    // Twin high bouncy Afro Puffs with colorful scrunchies
                    PixelDraw.FillCircle(tex, hx - 1.0f, hy + 11.5f, 4.3f, pal.HairBase);
                    PixelDraw.FillCircle(tex, hx + hw + 0.5f, hy + 11.5f, 4.3f, pal.HairBase);
                    PixelDraw.SetPx(tex, hx - 2, hy + 13, pal.HairHi);
                    PixelDraw.SetPx(tex, hx + hw + 1, hy + 13, pal.HairHi);
                    PixelDraw.SetPx(tex, hx - 3, hy + 10, pal.HairDark);
                    PixelDraw.SetPx(tex, hx + hw + 2, hy + 10, pal.HairDark);
                    // Scrunchies
                    PixelDraw.FillRect(tex, hx, hy + 8, 3, 2, pal.AccentBase);
                    PixelDraw.FillRect(tex, hx + hw - 3, hy + 8, 3, 2, pal.AccentBase);
                    return;
                }
                // Style 2: Long Box Braids with golden beads/cuffs!
                int braidLen = 15;
                int bBot = hy + 8 - braidLen;
                PixelDraw.FillRect(tex, hx - 3 + sway, bBot, hw + 6, braidLen, pal.HairBase);
                for (int bx = hx - 3 + sway; bx < hx + hw + 3 + sway; bx += 2)
                {
                    PixelDraw.FillRect(tex, bx, bBot, 1, braidLen, pal.HairDark);
                    PixelDraw.SetPx(tex, bx + 1, bBot + 2, PixelDraw.Hex("#fbbf24"));
                    PixelDraw.SetPx(tex, bx + 1, bBot + 6, PixelDraw.Hex("#fbbf24"));
                }
                return;
            }

            if (origin == GirlOrigin.Metisse)
            {
                // Big voluminous curly/coily chestnut-caramel hair framing shoulders
                int cLen = style == 1 ? 10 : 14;
                PixelDraw.FillEllipse(tex, cx, hy + 6.5f, hw * 0.5f + 3.2f, 7.2f, pal.HairBase);
                PixelDraw.FillRect(tex, hx - 3 + sway, hy + 8 - cLen, hw + 6, cLen, pal.HairBase);
                PixelDraw.FillRect(tex, hx - 3 + sway, hy + 8 - cLen, 2, cLen, pal.HairDark);
                PixelDraw.FillRect(tex, hx + hw + 1 + sway, hy + 8 - cLen, 2, cLen, pal.HairDark);
                // Bouncy curl clusters
                PixelDraw.FillCircle(tex, hx - 2f + sway, hy + 2f, 2.6f, pal.HairBase);
                PixelDraw.FillCircle(tex, hx + hw + 1.5f + sway, hy + 2f, 2.6f, pal.HairBase);
                PixelDraw.SetPx(tex, hx - 2 + sway, hy + 4, pal.HairHi);
                PixelDraw.SetPx(tex, hx + hw + 1 + sway, hy + 4, pal.HairHi);
                PixelDraw.SetPx(tex, hx - 1 + sway, hy - 1, pal.HairHi);
                PixelDraw.SetPx(tex, hx + hw + sway, hy - 1, pal.HairHi);
                if (style == 2)
                {
                    // Half-up curly puffs
                    PixelDraw.FillCircle(tex, hx, hy + 11.5f, 3.4f, pal.HairBase);
                    PixelDraw.FillCircle(tex, hx + hw - 1, hy + 11.5f, 3.4f, pal.HairBase);
                    PixelDraw.SetPx(tex, hx, hy + 13, pal.HairHi);
                    PixelDraw.SetPx(tex, hx + hw - 1, hy + 13, pal.HairHi);
                }
                return;
            }

            if (origin == GirlOrigin.Asiatique && style == 2)
            {
                // Cute twin Odango buns + short sleek back hair
                PixelDraw.FillCircle(tex, hx, hy + 11.5f, 3.2f, pal.HairBase);
                PixelDraw.FillCircle(tex, hx + hw - 1, hy + 11.5f, 3.2f, pal.HairBase);
                PixelDraw.FillRect(tex, hx - 1, hy + 10, 3, 1, pal.AccentBase);
                PixelDraw.FillRect(tex, hx + hw - 2, hy + 10, 3, 1, pal.AccentBase);
                PixelDraw.FillRect(tex, hx - 1, hy + 1, hw + 2, 8, pal.HairBase);
                return;
            }

            // 2. Archetype / general silhouettes for Blanche, Latina, Asiatique, Orientale
            if (archId == "goth" && style == 0)
            {
                // Long gothic twin-tails
                PixelDraw.FillRect(tex, hx - 5 + sway, hy - 10, 4, 15, pal.HairBase);
                PixelDraw.FillRect(tex, hx - 5 + sway, hy - 10, 1, 14, pal.HairDark);
                PixelDraw.SetPx(tex, hx - 3 + sway, hy - 1, pal.HairHi);
                PixelDraw.FillRect(tex, hx + hw + 1 + sway, hy - 10, 4, 15, pal.HairBase);
                PixelDraw.FillRect(tex, hx + hw + 4 + sway, hy - 10, 1, 14, pal.HairDark);
                PixelDraw.SetPx(tex, hx + hw + 2 + sway, hy - 1, pal.HairHi);
                PixelDraw.FillRect(tex, hx - 3, hy + 5, 3, 2, pal.AccentBase);
                PixelDraw.FillRect(tex, hx + hw, hy + 5, 3, 2, pal.AccentBase);
            }
            else if (isCheer && style == 1)
            {
                // Bouncy high cheer pigtails
                PixelDraw.FillRect(tex, hx - 5, hy, 4, 10, pal.HairBase);
                PixelDraw.FillRect(tex, hx - 4, hy + 4, 2, 2, pal.HairHi);
                PixelDraw.FillRect(tex, hx + hw + 1, hy, 4, 10, pal.HairBase);
                PixelDraw.FillRect(tex, hx + hw + 2, hy + 4, 2, 2, pal.HairHi);
                PixelDraw.FillRect(tex, hx - 2, hy + 7, 2, 2, pal.AccentBase);
                PixelDraw.FillRect(tex, hx + hw, hy + 7, 2, 2, pal.AccentBase);
            }
            else if (archId == "queen" || origin == GirlOrigin.Latina || origin == GirlOrigin.Orientale)
            {
                // Flowing voluminous wavy hair behind shoulders
                int len = style == 1 && archId == "queen" ? 9 : 15;
                int topY = hy + 8;
                PixelDraw.FillRect(tex, hx - 2 + sway, topY - len, hw + 4, len, pal.HairBase);
                PixelDraw.FillRect(tex, hx - 2 + sway, topY - len, 2, len, pal.HairDark);
                PixelDraw.FillRect(tex, hx + hw + sway, topY - len, 2, len, pal.HairDark);
                // Soft wave shimmer
                PixelDraw.FillRect(tex, hx - 1 + sway, hy, 2, 3, pal.HairHi);
                PixelDraw.FillRect(tex, hx + hw - 1 + sway, hy, 2, 3, pal.HairHi);
                if (origin == GirlOrigin.Latina)
                {
                    // Extra lush lower waves
                    PixelDraw.FillRect(tex, hx - 3 + sway, topY - len + 2, 2, 5, pal.HairBase);
                    PixelDraw.FillRect(tex, hx + hw + 1 + sway, topY - len + 2, 2, 5, pal.HairBase);
                }
            }
            else if (archId == "barista" && style == 2)
            {
                PixelDraw.FillRect(tex, hx + hw, hy - 4, 4, 10, pal.HairBase);
                PixelDraw.FillRect(tex, hx + hw + 3, hy - 4, 1, 9, pal.HairDark);
                PixelDraw.FillRect(tex, hx + hw - 1, hy + 4, 2, 2, pal.AccentBase);
            }
            else if (archId == "study" && style == 2)
            {
                PixelDraw.FillRect(tex, hx - 1, hy - 7, 3, 12, pal.HairBase);
                PixelDraw.SetPx(tex, hx, hy + 1, pal.HairHi);
                PixelDraw.SetPx(tex, hx, hy - 2, pal.HairDark);
                PixelDraw.SetPx(tex, hx, hy - 5, pal.HairHi);
                PixelDraw.FillRect(tex, hx - 1, hy - 8, 3, 2, pal.AccentBase);
            }
            else
            {
                int hLen = (origin == GirlOrigin.Asiatique && style == 1) || (archId == "study" && style == 1) || (archId == "artist" && style == 1) ? 7 : 12;
                PixelDraw.FillRect(tex, hx - 2, hy + 8 - hLen, hw + 4, hLen, pal.HairBase);
                PixelDraw.FillRect(tex, hx - 2, hy + 8 - hLen, 2, hLen, pal.HairDark);
                PixelDraw.FillRect(tex, hx + hw, hy + 8 - hLen, 2, hLen, pal.HairDark);
            }
        }

        internal static void DrawGirlFaceFront(
            Texture2D tex, string archId, GirlOrigin origin, GirlBodyMetrics m, GirlPalette pal,
            bool isFollowing, int style, int bob)
        {
            int hy = m.HeadY + bob;
            int cx = m.Cx;
            bool slim = m.Body == GirlBodyType.Slim;

            int heartLX = cx - 8;
            int heartRX = cx + 1;
            int eyeLX = slim ? cx - 5 : cx - 6;
            int eyeRX = slim ? cx + 2 : cx + 3;

            if (isFollowing)
            {
                // Grands coeurs a la place des yeux, par-dessus les lunettes
                Color heartEye = PixelDraw.Hex("#ff2a6d");
                Color heartShade = PixelDraw.Hex("#c81e5a");
                PixelDraw.DrawHeart7x6(tex, heartLX, hy + 1, heartEye, heartShade, CharmHeartEyes.Glint);
                PixelDraw.DrawHeart7x6(tex, heartRX, hy + 1, heartEye, heartShade, CharmHeartEyes.Glint);
                // Rosy blush cheeks
                PixelDraw.FillRect(tex, heartLX, hy + 1, 2, 1, pal.BlushColor);
                PixelDraw.FillRect(tex, heartRX + 5, hy + 1, 2, 1, pal.BlushColor);
                // Happy charmed smile
                PixelDraw.FillRect(tex, cx - 2, hy, 4, 1, pal.LipColor);
                PixelDraw.SetPx(tex, cx - 1, hy - 1, PixelDraw.Tint(pal.LipColor, Color.white, 0.3f));
                PixelDraw.SetPx(tex, cx, hy - 1, PixelDraw.Tint(pal.LipColor, Color.white, 0.3f));
            }
            else
            {
                Color lash = PixelDraw.Hex("#140a1c");

                // Left eye
                PixelDraw.FillRect(tex, eyeLX, hy + 2, 3, 4, pal.IrisColor);
                PixelDraw.FillRect(tex, eyeLX, hy + 5, 3, 1, lash);
                if (pal.HasKohlEyes) PixelDraw.SetPx(tex, eyeLX - 1, hy + 5, lash);
                PixelDraw.SetPx(tex, eyeLX, hy + 4, Color.white);
                PixelDraw.SetPx(tex, eyeLX + 2, hy + 2, PixelDraw.Tint(pal.IrisColor, Color.white, 0.45f));

                // Right eye
                PixelDraw.FillRect(tex, eyeRX, hy + 2, 3, 4, pal.IrisColor);
                PixelDraw.FillRect(tex, eyeRX, hy + 5, 3, 1, lash);
                if (pal.HasKohlEyes) PixelDraw.SetPx(tex, eyeRX + 3, hy + 5, lash);
                PixelDraw.SetPx(tex, eyeRX, hy + 4, Color.white);
                PixelDraw.SetPx(tex, eyeRX + 2, hy + 2, PixelDraw.Tint(pal.IrisColor, Color.white, 0.45f));

                // Cheek blush, optional freckles, and cute mouth
                PixelDraw.BlendPx(tex, eyeLX - 1, hy + 1, pal.BlushColor);
                PixelDraw.BlendPx(tex, eyeRX + 3, hy + 1, pal.BlushColor);
                if (pal.HasFreckles)
                {
                    Color freckle = PixelDraw.Hex("#b45309");
                    PixelDraw.BlendPx(tex, eyeLX, hy + 1, PixelDraw.Alpha(freckle, 0.55f));
                    PixelDraw.BlendPx(tex, eyeRX + 2, hy + 1, PixelDraw.Alpha(freckle, 0.55f));
                }

                PixelDraw.FillRect(tex, cx - 1, hy, 2, 1, pal.LipColor);
                PixelDraw.SetPx(tex, cx, hy + 2, pal.SkinShade);
            }

            // Gold hoop earrings (Latina & selected styles)
            if (pal.HasGoldHoops)
            {
                Color gold = PixelDraw.Hex("#fbbf24");
                Color goldHi = PixelDraw.Hex("#fef08a");
                PixelDraw.SetPx(tex, m.HeadX - 1, hy + 2, goldHi);
                PixelDraw.SetPx(tex, m.HeadX - 1, hy + 1, gold);
                PixelDraw.SetPx(tex, m.HeadX + m.HeadW, hy + 2, goldHi);
                PixelDraw.SetPx(tex, m.HeadX + m.HeadW, hy + 1, gold);
            }

            // Glasses for Study style 0, ALL Geek styles (thick frames!), and Hipster styles 0 & 2 (vintage tortoiseshell)
            bool hasGlasses = (archId == "study" && style == 0)
                || archId == "geek"
                || (archId == "hipster" && (style == 0 || style == 2));
            if (hasGlasses && !isFollowing)
            {
                Color frameCol = archId == "hipster"
                    ? PixelDraw.Hex("#78350f")
                    : (archId == "geek"
                        ? (style == 1 ? PixelDraw.Hex("#6d28d9") : (style == 2 ? PixelDraw.Hex("#92400e") : PixelDraw.Hex("#0f172a")))
                        : PixelDraw.Hex("#1e293b"));
                int gLX = eyeLX - 2;
                int gRX = eyeRX - 2;
                PixelDraw.DrawRectOutline(tex, gLX, hy + 1, 7, 6, frameCol);
                PixelDraw.DrawRectOutline(tex, gRX, hy + 1, 7, 6, frameCol);
                PixelDraw.FillRect(tex, gLX + 7, hy + 4, gRX - (gLX + 7), 1, frameCol);
                if (archId == "geek")
                {
                    PixelDraw.BlendPx(tex, gLX + 1, hy + 5, new Color(1f, 1f, 1f, 0.55f));
                    PixelDraw.BlendPx(tex, gRX + 1, hy + 5, new Color(1f, 1f, 1f, 0.55f));
                }
            }
        }

        internal static void DrawGirlFrontHairAndHeadwear(
            Texture2D tex, string archId, GirlOrigin origin, GirlBodyMetrics m, GirlPalette pal,
            int style, int bob, int f)
        {
            int hx = m.HeadX;
            int hw = m.HeadW;
            int hy = m.HeadY + bob;
            int cx = m.Cx;

            if (origin == GirlOrigin.Noire && style == 0)
            {
                // Textured Afro crown & rounded framing hairline
                PixelDraw.FillRect(tex, hx - 1, hy + 9, hw + 2, 4, pal.HairBase);
                PixelDraw.FillRect(tex, hx + 1, hy + 12, hw - 2, 3, pal.HairBase);
                PixelDraw.FillRect(tex, hx - 2, hy + 4, 3, 6, pal.HairBase);
                PixelDraw.FillRect(tex, hx + hw - 1, hy + 4, 3, 6, pal.HairBase);
                // Curly top highlights
                PixelDraw.SetPx(tex, cx - 4, hy + 12, pal.HairHi);
                PixelDraw.SetPx(tex, cx, hy + 13, pal.HairHi);
                PixelDraw.SetPx(tex, cx + 4, hy + 12, pal.HairHi);
                PixelDraw.SetPx(tex, cx - 2, hy + 10, pal.HairDark);
                PixelDraw.SetPx(tex, cx + 2, hy + 10, pal.HairDark);
            }
            else if (origin == GirlOrigin.Noire && style == 2)
            {
                // Box braids parting + vertical braided side locks
                PixelDraw.FillRect(tex, hx - 1, hy + 9, hw + 2, 4, pal.HairBase);
                PixelDraw.FillRect(tex, hx + 1, hy + 12, hw - 2, 2, pal.HairBase);
                PixelDraw.FillRect(tex, hx - 2, hy + 1, 3, 9, pal.HairBase);
                PixelDraw.FillRect(tex, hx + hw - 1, hy + 1, 3, 9, pal.HairBase);
                for (int px = hx + 1; px < hx + hw - 1; px += 3)
                    PixelDraw.FillRect(tex, px, hy + 9, 1, 4, pal.HairDark);
                // Cute baby-hair / braid edge + gold beads on front locks
                PixelDraw.SetPx(tex, hx - 1, hy + 2, PixelDraw.Hex("#fbbf24"));
                PixelDraw.SetPx(tex, hx + hw, hy + 2, PixelDraw.Hex("#fbbf24"));
            }
            else
            {
                // Standard / wavy / curly / sleek crown & side locks
                PixelDraw.FillRect(tex, hx - 1, hy + 9, hw + 2, 4, pal.HairBase);
                PixelDraw.FillRect(tex, hx + 1, hy + 12, hw - 2, 2, pal.HairBase);
                PixelDraw.FillRect(tex, hx - 2, hy + 3, 3, 7, pal.HairBase);
                PixelDraw.FillRect(tex, hx + hw - 1, hy + 3, 3, 7, pal.HairBase);
                PixelDraw.FillRect(tex, hx - 2, hy + 3, 1, 7, pal.HairDark);
                PixelDraw.FillRect(tex, hx + hw + 1, hy + 3, 1, 7, pal.HairDark);

                if (origin == GirlOrigin.Asiatique && style == 0)
                {
                    // Sleek Hime-cut cheek locks + straight blunt fringe
                    PixelDraw.FillRect(tex, hx - 1, hy, 2, 5, pal.HairBase);
                    PixelDraw.FillRect(tex, hx + hw - 1, hy, 2, 5, pal.HairBase);
                    PixelDraw.FillRect(tex, hx + 1, hy + 7, hw - 2, 2, pal.HairBase);
                }
                else if (origin == GirlOrigin.Noire && style == 1)
                {
                    // Smooth edges pulled into high puffs
                    PixelDraw.FillRect(tex, hx + 2, hy + 9, hw - 4, 2, pal.HairBase);
                    PixelDraw.SetPx(tex, hx + 3, hy + 8, pal.HairDark);
                    PixelDraw.SetPx(tex, hx + hw - 4, hy + 8, pal.HairDark);
                }
                else if (style == 0)
                {
                    PixelDraw.FillRect(tex, hx + 1, hy + 7, hw - 2, 2, pal.HairBase);
                    PixelDraw.SetPx(tex, cx - 3, hy + 6, pal.HairDark);
                    PixelDraw.SetPx(tex, cx + 2, hy + 6, pal.HairDark);
                }
                else if (style == 1)
                {
                    // Side-swept bangs
                    PixelDraw.FillRect(tex, hx + 1, hy + 7, hw - 6, 2, pal.HairBase);
                    PixelDraw.FillRect(tex, hx + 1, hy + 6, 5, 1, pal.HairDark);
                    PixelDraw.FillRect(tex, hx + hw - 4, hy + 8, 3, 1, pal.HairBase);
                }
                else
                {
                    // Center-parted framing bangs
                    PixelDraw.FillRect(tex, hx, hy + 6, 5, 3, pal.HairBase);
                    PixelDraw.FillRect(tex, hx + hw - 5, hy + 6, 5, 3, pal.HairBase);
                    PixelDraw.SetPx(tex, cx - 2, hy + 8, pal.HairDark);
                    PixelDraw.SetPx(tex, cx + 1, hy + 8, pal.HairDark);
                }

                // Glossy hair highlight arc
                PixelDraw.FillRect(tex, hx + 2, hy + 11, 4, 1, pal.HairHi);
                PixelDraw.FillRect(tex, hx + hw - 6, hy + 11, 4, 1, pal.HairHi);
            }

            // Oriental golden hair ornament on temple
            if (origin == GirlOrigin.Orientale)
            {
                PixelDraw.FillRect(tex, hx + hw - 4, hy + 9, 3, 1, PixelDraw.Hex("#fbbf24"));
                PixelDraw.SetPx(tex, cx, hy + 8, PixelDraw.Hex("#fbbf24"));
            }

            // Archetype & style headwear
            DrawGirlHeadwear(tex, archId, origin, m, pal, style, bob, f);
        }

        internal static void DrawGirlFullBackHairAndHeadwear(
            Texture2D tex, string archId, GirlOrigin origin, GirlBodyMetrics m, GirlPalette pal,
            int style, int bob, int f)
        {
            int hx = m.HeadX;
            int hw = m.HeadW;
            int hy = m.HeadY + bob;

            PixelDraw.FillRect(tex, hx - 1, hy, hw + 2, 13, pal.HairBase);
            PixelDraw.FillRect(tex, hx + 1, hy + 12, hw - 2, 2, pal.HairBase);
            PixelDraw.FillRect(tex, hx - 1, hy, 2, 12, pal.HairDark);
            PixelDraw.FillRect(tex, hx + hw - 1, hy, 2, 12, pal.HairDark);
            PixelDraw.FillRect(tex, hx + 1, hy, hw - 2, 2, pal.HairDark);
            PixelDraw.FillRect(tex, hx + 2, hy + 10, hw - 4, 1, pal.HairHi);
            PixelDraw.FillRect(tex, hx + 3, hy + 5, hw - 6, 1, pal.HairHi);

            if (origin == GirlOrigin.Noire && style == 2)
            {
                for (int bx = hx; bx < hx + hw; bx += 2)
                    PixelDraw.FillRect(tex, bx, hy, 1, 12, pal.HairDark);
            }

            DrawGirlHeadwear(tex, archId, origin, m, pal, style, bob, f);
        }

        private static void DrawGirlHeadwear(
            Texture2D tex, string archId, GirlOrigin origin, GirlBodyMetrics m, GirlPalette pal,
            int style, int bob, int f)
        {
            int hx = m.HeadX;
            int hw = m.HeadW;
            int hy = m.HeadY + bob;
            int cx = m.Cx;
            int bounce = (f == 1 || f == 3) ? 1 : 0;
            int topBoost = (origin == GirlOrigin.Noire && style == 0) ? 2 : 0;

            switch (archId)
            {
                case "study":
                    if (style == 1)
                    {
                        PixelDraw.FillRect(tex, hx, hy + 11 + topBoost, hw, 2, pal.AccentBase);
                        PixelDraw.FillRect(tex, hx + hw - 4, hy + 12 + topBoost, 4, 2, PixelDraw.Hex("#f43f5e"));
                    }
                    else if (style == 2)
                    {
                        PixelDraw.FillRect(tex, hx + 1, hy + 9, 3, 1, pal.AccentBase);
                    }
                    break;

                case "barista":
                    if (style == 0 && origin != GirlOrigin.Noire)
                    {
                        PixelDraw.FillRect(tex, cx - 4, hy + 13, 8, 4, pal.HairBase);
                        PixelDraw.FillRect(tex, cx - 3, hy + 15, 5, 1, pal.HairHi);
                        PixelDraw.DrawLine(tex, cx - 5, hy + 14, cx + 5, hy + 16, PixelDraw.Hex("#d97706"));
                    }
                    else if (style == 1)
                    {
                        Color cap = PixelDraw.Hex("#292524");
                        PixelDraw.FillRect(tex, hx, hy + 11 + topBoost, hw, 4, cap);
                        PixelDraw.FillRect(tex, hx + 2, hy + 14 + topBoost, hw - 4, 2, PixelDraw.Hex("#44403c"));
                        PixelDraw.FillRect(tex, hx - 1, hy + 10 + topBoost, hw + 2, 1, pal.AccentBase);
                    }
                    break;

                case "artist":
                    if (style == 0)
                    {
                        PixelDraw.FillRect(tex, hx - 2, hy + 11 + topBoost, hw + 1, 4, pal.AccentBase);
                        PixelDraw.FillRect(tex, hx, hy + 14 + topBoost, hw - 4, 2, PixelDraw.Tint(pal.AccentBase, Color.white, 0.2f));
                        PixelDraw.FillRect(tex, hx - 2, hy + 11 + topBoost, hw + 1, 1, pal.AccentDark);
                        PixelDraw.SetPx(tex, cx - 2, hy + 16 + topBoost, pal.AccentDark);
                    }
                    else if (style == 1)
                    {
                        PixelDraw.FillRect(tex, hx + hw - 4, hy + 8, 2, 4, PixelDraw.Hex("#38bdf8"));
                        PixelDraw.FillRect(tex, hx + 1, hy + 9, 2, 3, PixelDraw.Hex("#fde047"));
                    }
                    else
                    {
                        PixelDraw.FillRect(tex, hx, hy + 11 + topBoost, hw, 2, pal.AccentBase);
                        PixelDraw.FillRect(tex, cx - 2, hy + 13 + topBoost, 4, 2, pal.AccentBase);
                    }
                    break;

                case "goth":
                    if (style == 1)
                    {
                        PixelDraw.FillRect(tex, hx + hw - 5, hy + 10, 4, 2, PixelDraw.Hex("#e2e8f0"));
                        PixelDraw.SetPx(tex, hx + hw - 4, hy + 11, PixelDraw.Hex("#18181b"));
                    }
                    else if (style == 2)
                    {
                        PixelDraw.FillRect(tex, hx, hy + 12 + topBoost, hw, 2, PixelDraw.Hex("#18181b"));
                        for (int x = hx; x < hx + hw; x += 2)
                            PixelDraw.SetPx(tex, x, hy + 14 + topBoost, PixelDraw.Hex("#f1f5f9"));
                    }
                    break;

                case "cheer":
                case "cheer_junior":
                {
                    bool isCaptain = archId == "cheer";
                    if (style == 0 || isCaptain)
                    {
                        // High cheer ponytail + giant cheerleader ribbon bow!
                        if (origin != GirlOrigin.Noire)
                            PixelDraw.FillRect(tex, cx - 4, hy + 13 + bounce, 8, 3, pal.HairBase);
                        PixelDraw.FillRect(tex, cx - 7, hy + 12 + topBoost, 14, 3, pal.AccentBase);
                        PixelDraw.FillRect(tex, cx - 2, hy + 12 + topBoost, 4, 3, isCaptain ? PixelDraw.Hex("#fef08a") : pal.DressBase);
                        PixelDraw.SetPx(tex, cx - 6, hy + 14 + topBoost, pal.AccentDark);
                        PixelDraw.SetPx(tex, cx + 5, hy + 14 + topBoost, pal.AccentDark);
                    }
                    else if (style == 2)
                    {
                        PixelDraw.FillRect(tex, hx, hy + 11 + topBoost, hw, 2, pal.AccentBase);
                        PixelDraw.FillRect(tex, hx, hy + 12 + topBoost, hw, 1, pal.DressBase);
                    }
                    break;
                }

                case "queen":
                {
                    Color gold = PixelDraw.Hex("#f59e0b");
                    Color goldHi = PixelDraw.Hex("#fef08a");
                    Color ruby = PixelDraw.Hex("#f43f5e");
                    Color gem = style == 2 ? PixelDraw.Hex("#38bdf8") : ruby;
                    int cy = hy + 12 + topBoost;
                    PixelDraw.FillRect(tex, cx - 6, cy, 12, 2, gold);
                    PixelDraw.FillRect(tex, cx - 5, cy + 1, 10, 1, goldHi);
                    PixelDraw.FillRect(tex, cx - 6, cy + 2, 2, 2, gold);
                    PixelDraw.FillRect(tex, cx - 1, cy + 2, 2, 3, goldHi);
                    PixelDraw.FillRect(tex, cx + 4, cy + 2, 2, 2, gold);
                    PixelDraw.SetPx(tex, cx - 1, cy + 2, gem);
                    PixelDraw.SetPx(tex, cx, cy + 2, gem);
                    if (style == 1 && origin != GirlOrigin.Noire)
                    {
                        PixelDraw.FillRect(tex, cx - 4, cy + 2, 8, 2, pal.HairDark);
                    }
                    break;
                }

                case "geek":
                {
                    if (style == 1)
                    {
                        // Gaming headphones band + glowing earcups!
                        Color band = PixelDraw.Hex("#1e293b");
                        PixelDraw.FillRect(tex, hx, hy + 12 + topBoost, hw, 2, band);
                        PixelDraw.FillRect(tex, hx - 2, hy + 3, 3, 5, band);
                        PixelDraw.FillRect(tex, hx + hw - 1, hy + 3, 3, 5, band);
                        PixelDraw.FillRect(tex, hx - 1, hy + 4, 1, 3, pal.AccentBase);
                        PixelDraw.FillRect(tex, hx + hw, hy + 4, 1, 3, pal.AccentBase);
                    }
                    else if (style == 2)
                    {
                        // Pencil tucked diagonally in hair + cute pixel hairclip
                        PixelDraw.DrawLine(tex, cx - 3, hy + 12 + topBoost, cx + 6, hy + 15 + topBoost, PixelDraw.Hex("#facc15"));
                        PixelDraw.SetPx(tex, cx + 6, hy + 15 + topBoost, PixelDraw.Hex("#fb7185")); // eraser
                        PixelDraw.FillRect(tex, hx + 2, hy + 9, 3, 1, pal.AccentBase);
                    }
                    else
                    {
                        // Cute dual pastel hairclips
                        PixelDraw.FillRect(tex, hx + 1, hy + 9, 3, 1, pal.AccentBase);
                        PixelDraw.FillRect(tex, hx + hw - 4, hy + 9, 3, 1, PixelDraw.Hex("#fde047"));
                    }
                    break;
                }

                case "goth_junior":
                {
                    Color dark = PixelDraw.Hex("#18181b");
                    Color silver = PixelDraw.Hex("#e2e8f0");
                    if (style == 0)
                    {
                        // Bat-wing hairclips on both temples
                        PixelDraw.FillRect(tex, hx, hy + 10, 4, 2, dark);
                        PixelDraw.SetPx(tex, hx + 1, hy + 11, pal.AccentBase);
                        PixelDraw.FillRect(tex, hx + hw - 4, hy + 10, 4, 2, dark);
                        PixelDraw.SetPx(tex, hx + hw - 2, hy + 11, pal.AccentBase);
                    }
                    else if (style == 1)
                    {
                        // Spiked gothic headband
                        PixelDraw.FillRect(tex, hx, hy + 11 + topBoost, hw, 2, dark);
                        for (int sx = hx + 2; sx < hx + hw - 1; sx += 3)
                            PixelDraw.SetPx(tex, sx, hy + 13 + topBoost, silver);
                    }
                    else
                    {
                        // Slouchy black goth beanie with silver safety pin
                        PixelDraw.FillRect(tex, hx - 1, hy + 10 + topBoost, hw + 2, 4, dark);
                        PixelDraw.FillRect(tex, hx + 1, hy + 14 + topBoost, hw - 2, 2, PixelDraw.Hex("#27272a"));
                        PixelDraw.FillRect(tex, hx + hw - 5, hy + 11 + topBoost, 3, 1, silver);
                    }
                    break;
                }

                case "hipster":
                {
                    if (style == 2)
                    {
                        // Wide-brim vintage felt hipster hat
                        Color felt = PixelDraw.Hex("#451a03");
                        Color feltHi = PixelDraw.Hex("#78350f");
                        PixelDraw.FillRect(tex, hx - 3, hy + 11 + topBoost, hw + 6, 2, felt);
                        PixelDraw.FillRect(tex, hx + 1, hy + 13 + topBoost, hw - 2, 4, feltHi);
                        PixelDraw.FillRect(tex, hx + 1, hy + 13 + topBoost, hw - 2, 1, pal.AccentBase);
                    }
                    else
                    {
                        // Iconic slouchy knit hipster beanie (mustard / burgundy / forest)
                        Color beanie = pal.AccentBase;
                        Color beanieDark = pal.AccentDark;
                        Color beanieHi = PixelDraw.Tint(beanie, Color.white, 0.22f);
                        PixelDraw.FillRect(tex, hx - 1, hy + 10 + topBoost, hw + 2, 3, beanieDark); // ribbed cuff
                        for (int rx = hx; rx < hx + hw; rx += 2)
                            PixelDraw.SetPx(tex, rx, hy + 11 + topBoost, beanie);
                        PixelDraw.FillRect(tex, hx, hy + 13 + topBoost, hw, 3, beanie);
                        PixelDraw.FillRect(tex, hx + 2, hy + 16 + topBoost, hw - 4, 2, beanieHi);
                    }
                    break;
                }
            }
        }
    }
}
