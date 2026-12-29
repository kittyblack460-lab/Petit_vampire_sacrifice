using UnityEngine;
using static CrimsonCampus.CharacterSpriteCommon;

namespace CrimsonCampus
{
    /// <summary>Procedural side-view sprite rendering for diverse student girls.</summary>
    internal static class GirlSideSpriteRenderer
    {
        internal static void DrawGirlSide(
            Texture2D tex, string archId, GirlOrigin origin, GirlBodyMetrics m, GirlPalette pal,
            bool isFollowing, int f, int style, int bob)
        {
            bool isCheer = archId == "cheer" || archId == "cheer_junior";
            bool isGoth = archId == "goth" || archId == "goth_junior";
            Color shoeCol = isCheer ? PixelDraw.Hex("#f8fafc")
                : (archId == "hipster" ? PixelDraw.Hex("#78350f") : PixelDraw.Hex("#27272a"));
            Color sockCol = isGoth ? PixelDraw.Hex("#27272a")
                : (archId == "geek" ? pal.AccentBase : PixelDraw.Hex("#f8fafc"));
            bool longGown = archId == "queen" || archId == "goth";
            int yOff = m.YOffset;
            int headY = m.HeadY + bob;

            int stride = f == 0 ? 3 : (f == 2 ? -3 : 0);
            int frontLift = f == 1 ? 1 : 0;
            int backLift = f == 3 ? 1 : 0;

            // 1. Back hair trailing behind head (origin-authentic silhouette!)
            DrawSideBackHair(tex, archId, origin, m, pal, style, headY);

            // 2. Legs (scaled by body type)
            int bLegX = m.Cx - 2 - stride - (m.SideLegW > 3 ? 1 : 0);
            int fLegX = m.Cx - 1 + stride;
            int legH = m.LegH;

            PixelDraw.FillRect(tex, bLegX, 7 + backLift, m.SideLegW, legH - backLift, pal.SkinShade);
            PixelDraw.FillRect(tex, bLegX, 7 + backLift, m.SideLegW + 1, 2, PixelDraw.Shade(shoeCol, 0.7f));
            PixelDraw.FillRect(tex, fLegX, 7 + frontLift, m.SideLegW, legH - frontLift, pal.SkinMid);
            PixelDraw.FillRect(tex, fLegX, 9 + frontLift, m.SideLegW, 2, sockCol);
            PixelDraw.FillRect(tex, fLegX, 7 + frontLift, m.SideLegW + 2, 2, shoeCol);

            // 3. Skirt & Bodice side profile
            int skirtBot = (longGown ? 9 : 11) + yOff + bob;
            int skirtH = longGown ? 8 : 6;
            float sBot = longGown ? m.SideLongSkirtBot : m.SideSkirtBot;
            float sTop = longGown ? m.SideLongSkirtTop : m.SideSkirtTop;

            for (int r = 0; r < skirtH; r++)
            {
                int y = skirtBot + r;
                float t = r / (float)Mathf.Max(1, skirtH - 1);
                float curveBoost = m.Body == GirlBodyType.Curvy ? Mathf.Sin(t * Mathf.PI) * 1.4f : 0f;
                int w = Mathf.RoundToInt(Mathf.Lerp(sBot, sTop, t) + curveBoost);
                int x0 = m.Cx - w / 2;
                PixelDraw.FillRect(tex, x0, y, w, 1, pal.DressBase);
                PixelDraw.SetPx(tex, x0, y, pal.DressDark);
                PixelDraw.SetPx(tex, x0 + w - 1, y, pal.DressHi);
            }

            int bodiceY = 17 + yOff + bob;
            PixelDraw.FillRect(tex, m.SideBodiceX, bodiceY, m.SideBodiceW, 7, pal.DressBase);
            PixelDraw.FillRect(tex, m.SideBodiceX, bodiceY, 2, 7, pal.DressDark);
            PixelDraw.FillRect(tex, m.SideBodiceX + m.SideBodiceW - 2, bodiceY + 1, 2, 5, pal.DressHi);

            if (m.Body == GirlBodyType.Curvy)
            {
                // Rounded fuller front curve and soft back hip curve in side profile
                PixelDraw.FillRect(tex, m.SideBodiceX + m.SideBodiceW, bodiceY + 1, 2, 4, pal.DressBase);
                PixelDraw.FillRect(tex, m.SideBodiceX + m.SideBodiceW + 1, bodiceY + 2, 1, 2, pal.DressHi);
                PixelDraw.FillRect(tex, m.SideBodiceX - 1, bodiceY, 1, 4, pal.DressDark);
            }

            // Archetype trim in side profile
            if (archId == "barista")
            {
                int apronX = m.SideBodiceX + m.SideBodiceW - 3;
                PixelDraw.FillRect(tex, apronX, skirtBot + 1, 4, 10, style == 1 ? PixelDraw.Hex("#451a03") : pal.AccentBase);
                PixelDraw.FillRect(tex, m.SideBodiceX - 2, bodiceY - 1, 3, 3, pal.AccentBase);
            }
            else if (isCheer || archId == "study")
            {
                int sw = Mathf.RoundToInt(sBot) - 1;
                PixelDraw.FillRect(tex, m.Cx - sw / 2, skirtBot + 1, sw, 2, pal.AccentBase);
                if (archId == "cheer")
                {
                    PixelDraw.FillRect(tex, m.SideBodiceX + m.SideBodiceW - 3, bodiceY + 3, 2, 2, PixelDraw.Hex("#fef08a"));
                }
            }
            else if (archId == "queen")
            {
                int sw = Mathf.RoundToInt(sBot) - 1;
                PixelDraw.FillRect(tex, m.Cx - sw / 2, skirtBot, sw, 2, pal.AccentBase);
                PixelDraw.FillRect(tex, m.SideBodiceX - 1, bodiceY + 4, m.SideBodiceW + 2, 3, PixelDraw.Hex("#fff1f2"));
            }
            else if (archId == "goth")
            {
                int sw = Mathf.RoundToInt(sBot);
                for (int x = m.Cx - sw / 2; x < m.Cx + sw / 2; x += 2)
                    PixelDraw.SetPx(tex, x, skirtBot, pal.AccentBase);
            }
            else if (archId == "artist")
            {
                PixelDraw.FillRect(tex, m.SideBodiceX, bodiceY + 5, m.SideBodiceW + 1, 2, pal.AccentBase);
                PixelDraw.SetPx(tex, m.Cx + 1, skirtBot + 3, PixelDraw.Hex("#38bdf8"));
                PixelDraw.SetPx(tex, m.Cx - 2, skirtBot + 2, PixelDraw.Hex("#fde047"));
            }
            else if (archId == "geek")
            {
                int sw = Mathf.RoundToInt(sBot) - 1;
                PixelDraw.FillRect(tex, m.Cx - sw / 2, skirtBot + 1, sw, 1, pal.AccentBase);
                PixelDraw.FillRect(tex, m.SideBodiceX - 1, bodiceY + 4, 3, 3, pal.DressDark); // folded hood on back
                PixelDraw.SetPx(tex, m.SideBodiceX + m.SideBodiceW - 2, bodiceY + 3, pal.AccentBase);
            }
            else if (archId == "goth_junior")
            {
                int sw = Mathf.RoundToInt(sBot);
                for (int x = m.Cx - sw / 2; x < m.Cx + sw / 2; x += 2)
                    PixelDraw.SetPx(tex, x, skirtBot + 1, pal.AccentBase);
                for (int x = m.SideBodiceX; x < m.SideBodiceX + m.SideBodiceW; x += 2)
                    PixelDraw.SetPx(tex, x, bodiceY, PixelDraw.Hex("#cbd5e1")); // silver chain belt
            }
            else if (archId == "hipster")
            {
                int sw = Mathf.RoundToInt(sBot) - 1;
                PixelDraw.FillRect(tex, m.Cx - sw / 2, skirtBot + 1, sw, 4, PixelDraw.Hex("#1e3a8a")); // denim skirt
                PixelDraw.FillRect(tex, m.SideBodiceX, bodiceY, m.SideBodiceW, 1, PixelDraw.Hex("#451a03")); // leather belt
                for (int py = bodiceY + 2; py < bodiceY + 7; py += 2)
                    for (int px = m.SideBodiceX + 1; px < m.SideBodiceX + m.SideBodiceW - 1; px += 2)
                        PixelDraw.SetPx(tex, px, py, pal.DressDark); // plaid pattern
            }

            // 4. Swinging side arm + held prop
            int armSwing = f == 0 ? -2 : (f == 2 ? 2 : 0);
            int armX = m.Cx - m.SideArmW / 2 + armSwing;
            int armY = 15 + yOff + bob;
            Color sleeveCol = (archId == "barista" || isCheer) ? pal.AccentBase : pal.DressBase;
            PixelDraw.FillRect(tex, armX, armY + 2, m.SideArmW, 5, sleeveCol);
            PixelDraw.FillRect(tex, armX + 1, armY, Mathf.Max(2, m.SideArmW - 1), 2, pal.SkinMid);

            int propX = armX + m.SideArmW;
            DrawSideProp(tex, archId, pal, f, style, bob, propX, armY, m.Cx);

            // 5. Side Head
            PixelDraw.FillRect(tex, m.Cx - 2, 23 + yOff + bob, 4, 2, pal.SkinShade);
            DrawRoundedHead(tex, m.SideHeadX, headY, m.SideHeadW, 11, pal.SkinMid, pal.SkinShade, pal.SkinHi);
            int noseX = m.SideHeadX + m.SideHeadW;
            PixelDraw.SetPx(tex, noseX, headY + 3, pal.SkinMid); // cute nose

            // Side Eye
            int eyeX = m.SideHeadX + m.SideHeadW - 4;
            if (isFollowing)
            {
                PixelDraw.DrawHeart7x6(tex, eyeX - 3, headY + 1, PixelDraw.Hex("#ff2a6d"), PixelDraw.Hex("#c81e5a"), CharmHeartEyes.Glint);
                PixelDraw.FillRect(tex, eyeX - 3, headY + 1, 2, 1, pal.BlushColor);
                PixelDraw.FillRect(tex, eyeX + 1, headY, 2, 1, pal.LipColor);
            }
            else
            {
                PixelDraw.FillRect(tex, eyeX, headY + 2, 3, 4, pal.IrisColor);
                if (pal.HasKohlEyes) PixelDraw.FillRect(tex, eyeX - 1, headY + 5, 4, 1, PixelDraw.Hex("#140a1c"));
                PixelDraw.SetPx(tex, eyeX, headY + 4, Color.white);
                PixelDraw.FillRect(tex, eyeX + 1, headY, 2, 1, pal.LipColor);
                if (pal.HasFreckles) PixelDraw.SetPx(tex, eyeX - 1, headY + 1, PixelDraw.Shade(pal.SkinMid, 0.75f));
            }

            // Gold hoop earring in side profile (Latina / Metisse / Noire style)
            if (pal.HasGoldHoops)
            {
                int earX = m.SideHeadX + 4;
                PixelDraw.DrawRectOutline(tex, earX, headY, 3, 3, PixelDraw.Hex("#fbbf24"));
            }

            // 6. Side Hair crown, origin texture & headwear accents
            DrawSideFrontHairAndHeadwear(tex, archId, origin, m, pal, style, headY, f);
        }

        private static void DrawSideBackHair(
            Texture2D tex, string archId, GirlOrigin origin, GirlBodyMetrics m, GirlPalette pal, int style, int headY)
        {
            int backX = m.SideHeadX - 4;

            if (origin == GirlOrigin.Noire)
            {
                if (style == 0)
                {
                    // Big rounded Afro halo behind & above head
                    PixelDraw.FillCircle(tex, m.SideHeadX + 3f, headY + 7.5f, 7.2f, pal.HairBase);
                    PixelDraw.FillCircle(tex, m.SideHeadX + 1.5f, headY + 7.0f, 5.2f, pal.HairDark);
                    PixelDraw.FillCircle(tex, m.SideHeadX + 3.5f, headY + 8.0f, 5.6f, pal.HairBase);
                    PixelDraw.SetPx(tex, m.SideHeadX + 1, headY + 11, pal.HairHi);
                    PixelDraw.SetPx(tex, m.SideHeadX + 4, headY + 12, pal.HairHi);
                    PixelDraw.SetPx(tex, m.SideHeadX - 1, headY + 8, pal.HairHi);
                }
                else if (style == 1)
                {
                    // High Afro Puff at back-top of head + scrunchie
                    PixelDraw.FillCircle(tex, m.SideHeadX + 1f, headY + 11.5f, 4.4f, pal.HairBase);
                    PixelDraw.SetPx(tex, m.SideHeadX + 1, headY + 13, pal.HairHi);
                    PixelDraw.SetPx(tex, m.SideHeadX - 1, headY + 11, pal.HairDark);
                    PixelDraw.FillRect(tex, m.SideHeadX + 2, headY + 8, 3, 2, pal.AccentBase);
                }
                else
                {
                    // Long textured Box Braids with gold cuffs
                    PixelDraw.FillRect(tex, backX, headY - 6, 7, 15, pal.HairBase);
                    for (int bx = backX; bx < backX + 7; bx += 2)
                    {
                        PixelDraw.FillRect(tex, bx, headY - 6, 1, 15, pal.HairDark);
                        PixelDraw.SetPx(tex, bx + 1, headY - 2, PixelDraw.Hex("#fbbf24"));
                        PixelDraw.SetPx(tex, bx + 1, headY - 5, PixelDraw.Hex("#fbbf24"));
                    }
                }
                return;
            }

            if (origin == GirlOrigin.Metisse)
            {
                // Big bouncy curly cascade behind head
                PixelDraw.FillCircle(tex, m.SideHeadX + 1f, headY + 6f, 6.2f, pal.HairBase);
                PixelDraw.FillCircle(tex, m.SideHeadX - 1f, headY + 1f, 4.8f, pal.HairBase);
                PixelDraw.SetPx(tex, m.SideHeadX - 2, headY + 5, pal.HairHi);
                PixelDraw.SetPx(tex, m.SideHeadX - 1, headY + 1, pal.HairHi);
                PixelDraw.SetPx(tex, m.SideHeadX + 1, headY + 9, pal.HairHi);
                return;
            }

            if (origin == GirlOrigin.Asiatique && style == 1)
            {
                // Sleek chin-length bob
                PixelDraw.FillRect(tex, backX + 1, headY, 5, 9, pal.HairBase);
                PixelDraw.FillRect(tex, backX + 1, headY, 2, 9, pal.HairDark);
                return;
            }

            int hairTrail = (archId == "queen" || archId == "goth" || origin == GirlOrigin.Latina || origin == GirlOrigin.Orientale) ? 15 : 10;
            PixelDraw.FillRect(tex, backX, headY + 9 - hairTrail, 6, hairTrail, pal.HairBase);
            PixelDraw.FillRect(tex, backX, headY + 9 - hairTrail, 2, hairTrail, pal.HairDark);
            if (origin == GirlOrigin.Latina || origin == GirlOrigin.Orientale)
            {
                // Voluminous wavy bottom edge
                PixelDraw.FillRect(tex, backX - 1, headY + 9 - hairTrail + 2, 2, 5, pal.HairBase);
                PixelDraw.SetPx(tex, backX + 2, headY + 2, pal.HairHi);
            }
        }

        private static void DrawSideProp(
            Texture2D tex, string archId, GirlPalette pal, int f, int style, int bob, int propX, int armY, int cx)
        {
            if (archId == "study")
            {
                Color bookCol = style == 0 ? PixelDraw.Hex("#dc2626") : (style == 1 ? PixelDraw.Hex("#059669") : PixelDraw.Hex("#4f46e5"));
                PixelDraw.FillRect(tex, propX - 1, armY, 4, 6, bookCol);
                PixelDraw.FillRect(tex, propX - 1, armY, 1, 6, PixelDraw.Hex("#fef3c7"));
            }
            else if (archId == "barista")
            {
                PixelDraw.FillRect(tex, propX, armY, 4, 5, PixelDraw.Hex("#f8fafc"));
                PixelDraw.FillRect(tex, propX, armY + 1, 4, 2, PixelDraw.Hex("#92400e"));
                PixelDraw.BlendPx(tex, propX + 1, armY + 6 + (f & 1), new Color(1f, 1f, 1f, 0.7f));
            }
            else if (archId == "artist")
            {
                PixelDraw.FillRect(tex, propX - 1, armY, 5, 4, PixelDraw.Hex("#b45309"));
                PixelDraw.SetPx(tex, propX, armY + 2, PixelDraw.Hex("#ef4444"));
                PixelDraw.SetPx(tex, propX + 2, armY + 2, PixelDraw.Hex("#38bdf8"));
            }
            else if (archId == "goth")
            {
                if (style == 1)
                {
                    PixelDraw.DrawLine(tex, propX - 1, armY, propX + 2, armY + 4, PixelDraw.Hex("#166534"));
                    PixelDraw.FillRect(tex, propX + 1, armY + 4, 3, 3, PixelDraw.Hex("#be123c"));
                }
                else
                {
                    PixelDraw.DrawLine(tex, propX - 1, armY + 1, cx - 2, 33 + bob, PixelDraw.Hex("#27272a"));
                    PixelDraw.FillRect(tex, cx - 8, 33 + bob, 11, 3, PixelDraw.Hex("#4c0519"));
                    PixelDraw.FillRect(tex, cx - 7, 35 + bob, 9, 2, PixelDraw.Hex("#9f1239"));
                }
            }
            else if (archId == "cheer" || archId == "cheer_junior")
            {
                int bounce = (f == 1 || f == 3) ? 2 : 0;
                Color pomMain = archId == "cheer" ? PixelDraw.Hex("#fbbf24") : pal.DressBase;
                Color pomHi = archId == "cheer" ? PixelDraw.Hex("#fef08a") : Color.white;
                Color pomDot = archId == "cheer" ? PixelDraw.Hex("#e11d48") : pal.AccentBase;
                PixelDraw.FillCircle(tex, propX + 1.5f, armY + 1f + bounce, 3.0f, pomMain);
                PixelDraw.SetPx(tex, propX + 1, armY + 2 + bounce, pomHi);
                PixelDraw.SetPx(tex, propX + 2, armY + bounce, pomDot);
            }
            else if (archId == "queen")
            {
                PixelDraw.FillRect(tex, propX, armY, 2, 7, pal.AccentBase);
                PixelDraw.FillRect(tex, propX - 1, armY + 7, 4, 2, PixelDraw.Hex("#fef08a"));
                PixelDraw.SetPx(tex, propX, armY + 8, PixelDraw.Hex("#f43f5e"));
            }
            else if (archId == "geek")
            {
                Color cover = style == 0 ? PixelDraw.Hex("#1d4ed8")
                    : (style == 1 ? PixelDraw.Hex("#9333ea") : PixelDraw.Hex("#b91c1c"));
                PixelDraw.FillRect(tex, propX - 1, armY - 1, 5, 7, cover);
                PixelDraw.FillRect(tex, propX - 1, armY, 1, 6, PixelDraw.Hex("#fef3c7"));
                PixelDraw.SetPx(tex, propX + 1, armY + 2, pal.AccentBase);
                PixelDraw.SetPx(tex, propX + 2, armY - 2, PixelDraw.Hex("#fde047"));
            }
            else if (archId == "goth_junior")
            {
                if (style == 1)
                {
                    PixelDraw.DrawLine(tex, propX - 1, armY, propX + 2, armY + 4, PixelDraw.Hex("#14532d"));
                    PixelDraw.FillRect(tex, propX + 1, armY + 4, 3, 3, PixelDraw.Hex("#4c0519"));
                }
                else
                {
                    PixelDraw.FillRect(tex, propX - 1, armY, 5, 5, PixelDraw.Hex("#18181b"));
                    PixelDraw.SetPx(tex, propX + 1, armY + 2, pal.AccentBase);
                }
            }
            else if (archId == "hipster")
            {
                if (style == 0)
                {
                    PixelDraw.FillRect(tex, propX - 1, armY, 5, 5, PixelDraw.Hex("#f59e0b"));
                    PixelDraw.FillCircle(tex, propX + 3.5f, armY + 2.5f, 2.2f, PixelDraw.Hex("#18181b"));
                }
                else if (style == 1)
                {
                    PixelDraw.FillRect(tex, propX - 1, armY, 5, 4, PixelDraw.Hex("#292524"));
                    PixelDraw.FillRect(tex, propX + 1, armY + 1, 2, 2, PixelDraw.Hex("#38bdf8"));
                }
                else
                {
                    PixelDraw.FillRect(tex, propX, armY, 4, 5, PixelDraw.Hex("#86efac"));
                    PixelDraw.DrawLine(tex, propX + 2, armY + 5, propX + 3, armY + 7, PixelDraw.Hex("#15803d"));
                }
            }
        }

        private static void DrawSideFrontHairAndHeadwear(
            Texture2D tex, string archId, GirlOrigin origin, GirlBodyMetrics m, GirlPalette pal, int style, int headY, int f)
        {
            int hx = m.SideHeadX;
            int hw = m.SideHeadW;
            int topY = headY + 9;

            // Side Hair crown & bangs
            PixelDraw.FillRect(tex, hx - 2, headY + 4, 7, 8, pal.HairBase);
            PixelDraw.FillRect(tex, hx - 1, topY, hw + 1, 4, pal.HairBase);
            PixelDraw.FillRect(tex, hx + 1, topY + 3, hw - 2, 2, pal.HairBase);
            PixelDraw.FillRect(tex, hx + hw - 3, headY + 7, 3, 3, pal.HairBase);
            PixelDraw.FillRect(tex, hx + 2, topY + 2, 6, 1, pal.HairHi);

            if (origin == GirlOrigin.Asiatique && style == 2)
            {
                // Odango bun on top-back
                PixelDraw.FillCircle(tex, hx + 2f, topY + 4f, 3.0f, pal.HairBase);
                PixelDraw.FillRect(tex, hx + 1, topY + 3, 3, 1, pal.AccentBase);
            }

            // Side headwear accents
            int crownTop = origin == GirlOrigin.Noire && style == 0 ? topY + 5 : topY + 4;
            if (archId == "queen")
            {
                PixelDraw.FillRect(tex, hx + 2, crownTop, 8, 2, PixelDraw.Hex("#f59e0b"));
                PixelDraw.FillRect(tex, hx + 5, crownTop + 2, 2, 2, PixelDraw.Hex("#fef08a"));
                PixelDraw.SetPx(tex, hx + 8, crownTop + 1, PixelDraw.Hex("#f43f5e"));
            }
            else if (archId == "artist" && style == 0)
            {
                PixelDraw.FillRect(tex, hx - 3, topY + 2, 13, 4, pal.AccentBase);
                PixelDraw.FillRect(tex, hx - 2, topY + 5, 9, 2, PixelDraw.Tint(pal.AccentBase, Color.white, 0.2f));
            }
            else if (archId == "barista" && style == 1)
            {
                PixelDraw.FillRect(tex, hx - 1, topY + 2, 14, 4, PixelDraw.Hex("#292524"));
                PixelDraw.FillRect(tex, hx + hw - 3, topY + 1, 5, 1, pal.AccentBase);
            }
            else if (archId == "barista" && style == 0 && origin != GirlOrigin.Noire)
            {
                PixelDraw.FillRect(tex, hx - 1, topY + 4, 6, 4, pal.HairBase);
                PixelDraw.SetPx(tex, hx + 1, topY + 6, pal.HairHi);
            }
            else if ((archId == "cheer" || archId == "cheer_junior") && style != 2)
            {
                int bounce = (f == 1 || f == 3) ? 1 : 0;
                if (origin != GirlOrigin.Noire)
                    PixelDraw.FillRect(tex, hx - 4, topY + bounce, 5, 5, pal.HairBase);
                PixelDraw.FillRect(tex, hx - 1, topY + 3, 5, 3, pal.AccentBase);
                if (archId == "cheer") PixelDraw.SetPx(tex, hx + 1, topY + 4, PixelDraw.Hex("#fef08a"));
            }
            else if (archId == "study" && style == 0)
            {
                int gx = hx + hw - 7;
                PixelDraw.DrawRectOutline(tex, gx, headY + 1, 7, 6, PixelDraw.Hex("#1e293b"));
                PixelDraw.DrawLine(tex, gx - 2, headY + 4, gx, headY + 4, PixelDraw.Hex("#1e293b"));
            }
            else if (archId == "study" && style == 1)
            {
                PixelDraw.FillRect(tex, hx + 2, topY + 2, 5, 2, pal.AccentBase);
            }
            else if (archId == "goth" && style == 2)
            {
                PixelDraw.FillRect(tex, hx - 2, topY + 3, 11, 2, PixelDraw.Hex("#18181b"));
                PixelDraw.SetPx(tex, hx, topY + 5, PixelDraw.Hex("#f1f5f9"));
                PixelDraw.SetPx(tex, hx + 4, topY + 5, PixelDraw.Hex("#f1f5f9"));
            }
            else if (archId == "geek")
            {
                Color frame = style == 1 ? PixelDraw.Hex("#6d28d9") : PixelDraw.Hex("#0f172a");
                int gx = hx + hw - 7;
                PixelDraw.DrawRectOutline(tex, gx, headY + 1, 7, 6, frame);
                PixelDraw.DrawLine(tex, gx - 2, headY + 4, gx, headY + 4, frame);
                if (style == 1)
                {
                    // Side gaming headphones
                    PixelDraw.FillRect(tex, hx + 3, headY + 3, 4, 5, PixelDraw.Hex("#1e293b"));
                    PixelDraw.FillRect(tex, hx + 4, headY + 4, 2, 3, pal.AccentBase);
                    PixelDraw.FillRect(tex, hx + 4, topY + 3, 2, 3, PixelDraw.Hex("#1e293b"));
                }
            }
            else if (archId == "goth_junior")
            {
                if (style == 2)
                {
                    PixelDraw.FillRect(tex, hx - 2, topY + 2, hw + 2, 4, PixelDraw.Hex("#18181b"));
                    PixelDraw.FillRect(tex, hx - 3, topY + 4, 4, 2, PixelDraw.Hex("#27272a"));
                }
                else
                {
                    PixelDraw.FillRect(tex, hx, topY + 2, hw - 1, 2, PixelDraw.Hex("#18181b"));
                    PixelDraw.SetPx(tex, hx + 3, topY + 4, PixelDraw.Hex("#e2e8f0"));
                    PixelDraw.SetPx(tex, hx + 7, topY + 4, pal.AccentBase);
                }
            }
            else if (archId == "hipster")
            {
                if (style == 0 || style == 2)
                {
                    int gx = hx + hw - 7;
                    PixelDraw.DrawRectOutline(tex, gx, headY + 1, 7, 6, PixelDraw.Hex("#78350f"));
                    PixelDraw.DrawLine(tex, gx - 2, headY + 4, gx, headY + 4, PixelDraw.Hex("#78350f"));
                }
                if (style == 2)
                {
                    PixelDraw.FillRect(tex, hx - 4, topY + 2, hw + 8, 2, PixelDraw.Hex("#451a03"));
                    PixelDraw.FillRect(tex, hx, topY + 4, hw, 3, PixelDraw.Hex("#78350f"));
                    PixelDraw.FillRect(tex, hx, topY + 4, hw, 1, pal.AccentBase);
                }
                else
                {
                    // Slouchy knit hipster beanie extending slightly behind crown
                    PixelDraw.FillRect(tex, hx - 1, topY + 1, hw + 2, 3, pal.AccentDark);
                    PixelDraw.FillRect(tex, hx - 3, topY + 4, hw + 3, 3, pal.AccentBase);
                    PixelDraw.FillRect(tex, hx - 4, topY + 5, 4, 2, pal.AccentDark);
                }
            }
        }
    }
}
