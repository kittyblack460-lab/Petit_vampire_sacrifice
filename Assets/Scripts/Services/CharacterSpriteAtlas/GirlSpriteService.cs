using System.Collections.Generic;
using UnityEngine;
using static CrimsonCampus.CharacterSpriteCommon;

namespace CrimsonCampus
{
    /// <summary>
    /// Procedural student girl sprites per archetype & diversity profile.
    /// 7 Archetypes x 6 Origins x 3 Body Types x 3 Style Variants = 378 unique student designs!
    /// </summary>
    internal static class GirlSpriteService
    {
        private static readonly Dictionary<long, Sprite> GirlCache = new Dictionary<long, Sprite>();
        private static readonly Vector2 GirlPivot = new Vector2(0.5f, 3.5f / GirlDiversity.CanvasH);

        // =====================================================================
        // GIRL SPRITE (44x46, ppu=26, pivot=(0.5, 3.5/46))
        // =====================================================================
        public static Sprite GetGirlSprite(GirlArchetype type, bool isFollowing, int dir, int frame, int variant = 0)
        {
            GirlArchetype arch = type ?? GameCatalog.GirlTypes[0];
            int d = WrapIndex(dir, 4);
            int f = WrapIndex(frame, 4);
            int v = WrapIndex(variant, GirlDiversity.TotalVariantCount);

            long cacheKey = ((((long)arch.Index * 2L + (isFollowing ? 1L : 0L)) * 4L + d) * 4L + f) * 64L + v;
            if (GirlCache.TryGetValue(cacheKey, out Sprite cached)) return cached;

            GirlDiversity.UnpackVariant(v, out GirlOrigin origin, out GirlBodyType body, out int style);
            GirlBodyMetrics m = GirlDiversity.GetMetrics(body);
            GirlPalette pal = GirlDiversity.ResolvePalette(arch, origin, style);

            Texture2D tex = PixelDraw.CreateBlank(GirlDiversity.CanvasW, GirlDiversity.CanvasH);
            bool mirrorLeft = d == 2;
            int renderDir = mirrorLeft ? 3 : d;

            int bob = (f == 1 || f == 3) ? 1 : 0;
            int skirtSway = f == 1 ? 1 : (f == 3 ? -1 : 0);

            // Soft ground shadow scaled to body silhouette
            float shadowRx = renderDir == 3 ? m.ShadowRxSide : m.ShadowRxFront;
            DrawGroundShadow(tex, m.Cx, 3.2f, shadowRx, body == GirlBodyType.Curvy ? 2.4f : 2.0f, 0.38f);

            if (renderDir == 0 || renderDir == 1)
            {
                DrawGirlFrontOrBack(tex, arch.Id, origin, m, pal, isFollowing, renderDir == 1, f, style, bob, skirtSway);
            }
            else
            {
                GirlSideSpriteRenderer.DrawGirlSide(tex, arch.Id, origin, m, pal, isFollowing, f, style, bob);
            }

            if (mirrorLeft)
            {
                FlipHorizontal(tex);
            }

            PixelDraw.AddPixelOutline(tex, OutlineCol, 6);
            Sprite sp = PixelDraw.ToSprite(tex, 26f, GirlPivot);
            GirlCache[cacheKey] = sp;
            return sp;
        }

        private static void DrawGirlFrontOrBack(
            Texture2D tex, string archId, GirlOrigin origin, GirlBodyMetrics m, GirlPalette pal,
            bool isFollowing, bool isBack, int f, int style, int bob, int skirtSway)
        {
            bool isCheer = archId == "cheer" || archId == "cheer_junior";
            bool isGoth = archId == "goth" || archId == "goth_junior";
            Color shoeCol = isCheer ? PixelDraw.Hex("#f8fafc")
                : (isGoth ? PixelDraw.Hex("#18181b")
                : (archId == "hipster" ? PixelDraw.Hex("#78350f")
                : (archId == "geek" ? PixelDraw.Hex("#1e293b") : PixelDraw.Hex("#27272a"))));
            Color shoeShade = PixelDraw.Shade(shoeCol, 0.65f);
            Color sockCol = isGoth ? PixelDraw.Hex("#27272a")
                : (archId == "geek" ? pal.AccentBase
                : (archId == "hipster" ? PixelDraw.Hex("#fef3c7") : PixelDraw.Hex("#f8fafc")));

            // 1. Back hair drape behind shoulders (drawn first so torso overlaps cleanly)
            GirlHairAndHeadwearRenderer.DrawGirlBackHairLayer(tex, archId, origin, m, pal, style, bob, skirtSway);

            // 2. Legs, socks & shoes (y >= 7)
            int lFootY = f == 1 ? 8 : 7;
            int rFootY = f == 3 ? 8 : 7;
            bool longGown = archId == "queen" || archId == "goth";
            int lLegH = m.LegH - (lFootY - 7);
            int rLegH = m.LegH - (rFootY - 7);

            // Left leg
            PixelDraw.FillRect(tex, m.LeftLegX, lFootY, m.LegW, lLegH, pal.SkinMid);
            PixelDraw.FillRect(tex, m.LeftLegX, lFootY, 1, lLegH, pal.SkinShade);
            PixelDraw.FillRect(tex, m.LeftLegX, lFootY + 2, m.LegW, 2, sockCol);
            PixelDraw.FillRect(tex, m.LeftShoeX, lFootY, m.ShoeW, 2, shoeCol);
            PixelDraw.SetPx(tex, m.LeftShoeX, lFootY, shoeShade);
            // Right leg
            PixelDraw.FillRect(tex, m.RightLegX, rFootY, m.LegW, rLegH, pal.SkinMid);
            PixelDraw.FillRect(tex, m.RightLegX + m.LegW - 1, rFootY, 1, rLegH, pal.SkinShade);
            PixelDraw.FillRect(tex, m.RightLegX, rFootY + 2, m.LegW, 2, sockCol);
            PixelDraw.FillRect(tex, m.RightShoeX, rFootY, m.ShoeW, 2, shoeCol);
            PixelDraw.SetPx(tex, m.RightShoeX + m.ShoeW - 1, rFootY, shoeShade);

            // 3. Morphologically adapted Skirt & Bodice
            int yOff = m.YOffset;
            int skirtBot = (longGown ? 9 : 11) + yOff + bob;
            int skirtH = longGown ? 8 : 6;
            float halfBot = longGown ? m.LongSkirtHalfBot : m.SkirtHalfBot;
            float halfTop = longGown ? m.LongSkirtHalfTop : m.SkirtHalfTop;

            for (int r = 0; r < skirtH; r++)
            {
                int y = skirtBot + r;
                float t = r / (float)Mathf.Max(1, skirtH - 1);
                // Add fuller rounded hip curve for Curvy body type
                float curveBoost = m.Body == GirlBodyType.Curvy ? Mathf.Sin(t * Mathf.PI) * 0.9f : 0f;
                int halfW = Mathf.RoundToInt(Mathf.Lerp(halfBot, halfTop, t) + curveBoost);
                int cx = m.Cx + Mathf.RoundToInt(skirtSway * (1f - t));
                PixelDraw.FillRect(tex, cx - halfW, y, halfW * 2, 1, pal.DressBase);
                PixelDraw.SetPx(tex, cx - halfW, y, pal.DressDark);
                PixelDraw.SetPx(tex, cx + halfW - 1, y, pal.DressDark);
                if (m.Body == GirlBodyType.Curvy && halfW >= 8)
                {
                    PixelDraw.SetPx(tex, cx - halfW + 1, y, pal.DressDark);
                    PixelDraw.SetPx(tex, cx + halfW - 2, y, pal.DressDark);
                }
                if (r == skirtH - 1) PixelDraw.FillRect(tex, cx - halfW + 1, y, halfW * 2 - 2, 1, pal.DressHi);
            }

            // Pleat shading on skirt
            int pleatSpread = m.Body == GirlBodyType.Curvy ? 6 : (m.Body == GirlBodyType.Slim ? 2 : 4);
            PixelDraw.FillRect(tex, m.Cx - pleatSpread, skirtBot + 1, 1, skirtH - 2, pal.DressDark);
            PixelDraw.FillRect(tex, m.Cx, skirtBot + 1, 1, skirtH - 2, pal.DressHi);
            PixelDraw.FillRect(tex, m.Cx + pleatSpread - 1, skirtBot + 1, 1, skirtH - 2, pal.DressDark);
            if (m.Body == GirlBodyType.Curvy)
            {
                PixelDraw.FillRect(tex, m.Cx - 3, skirtBot + 1, 1, skirtH - 2, pal.DressHi);
                PixelDraw.FillRect(tex, m.Cx + 3, skirtBot + 1, 1, skirtH - 2, pal.DressDark);
            }

            // Bodice (y = 17..23 + yOff + bob)
            int bodiceY = 17 + yOff + bob;
            if (m.Body == GirlBodyType.Slim)
            {
                // Slender silhouette with cinched waist
                PixelDraw.FillRect(tex, m.BodiceX + 1, bodiceY, m.BodiceW - 2, 2, pal.DressBase);
                PixelDraw.SetPx(tex, m.BodiceX + 1, bodiceY, pal.DressDark);
                PixelDraw.SetPx(tex, m.BodiceX + m.BodiceW - 2, bodiceY, pal.DressDark);
                PixelDraw.FillRect(tex, m.BodiceX, bodiceY + 2, m.BodiceW, 5, pal.DressBase);
                PixelDraw.FillRect(tex, m.BodiceX, bodiceY + 2, 1, 5, pal.DressDark);
                PixelDraw.FillRect(tex, m.BodiceX + m.BodiceW - 1, bodiceY + 2, 1, 5, pal.DressDark);
                PixelDraw.FillRect(tex, m.BodiceX + 2, bodiceY + 5, m.BodiceW - 4, 2, pal.DressHi);
            }
            else if (m.Body == GirlBodyType.Curvy)
            {
                // Full-figured, soft rounded torso & bust/hips
                PixelDraw.FillRect(tex, m.BodiceX - 1, bodiceY, m.BodiceW + 2, 4, pal.DressBase);
                PixelDraw.FillRect(tex, m.BodiceX - 1, bodiceY, 2, 4, pal.DressDark);
                PixelDraw.FillRect(tex, m.BodiceX + m.BodiceW - 1, bodiceY, 2, 4, pal.DressDark);

                PixelDraw.FillRect(tex, m.BodiceX, bodiceY + 4, m.BodiceW, 2, pal.DressBase);
                PixelDraw.FillRect(tex, m.BodiceX, bodiceY + 4, 2, 2, pal.DressDark);
                PixelDraw.FillRect(tex, m.BodiceX + m.BodiceW - 2, bodiceY + 4, 2, 2, pal.DressDark);

                // Rounded shoulders top row
                PixelDraw.FillRect(tex, m.BodiceX + 1, bodiceY + 6, m.BodiceW - 2, 1, pal.DressBase);
                // Soft curved front highlights
                PixelDraw.FillRect(tex, m.BodiceX + 3, bodiceY + 4, m.BodiceW - 6, 2, pal.DressHi);
                if (!isBack)
                {
                    PixelDraw.FillRect(tex, m.BodiceX + 2, bodiceY + 3, 4, 1, pal.DressHi);
                    PixelDraw.FillRect(tex, m.BodiceX + m.BodiceW - 6, bodiceY + 3, 4, 1, pal.DressHi);
                    PixelDraw.FillRect(tex, m.BodiceX + 3, bodiceY + 2, m.BodiceW - 6, 1, pal.DressDark);
                }
            }
            else
            {
                // Standard Average bodice
                PixelDraw.FillRect(tex, m.BodiceX, bodiceY, m.BodiceW, 7, pal.DressBase);
                PixelDraw.FillRect(tex, m.BodiceX, bodiceY, 2, 7, pal.DressDark);
                PixelDraw.FillRect(tex, m.BodiceX + m.BodiceW - 2, bodiceY, 2, 7, pal.DressDark);
                PixelDraw.FillRect(tex, m.BodiceX + 2, bodiceY + 5, m.BodiceW - 4, 2, pal.DressHi);
            }

            // Archetype outfit details
            GirlOutfitAndPropsRenderer.DrawGirlOutfitDetailsFrontBack(
                tex, archId, m, pal, isBack, style, bob, skirtBot, skirtSway);

            // 4. Arms & Held Archetype Props
            int lArmY = 16 + yOff + bob + (f == 3 ? 1 : 0);
            int rArmY = 16 + yOff + bob + (f == 1 ? 1 : 0);
            Color sleeveCol = (archId == "barista" || isCheer) ? pal.AccentBase : pal.DressBase;
            Color sleeveDark = PixelDraw.Shade(sleeveCol, 0.72f);

            // Left arm
            PixelDraw.FillRect(tex, m.LeftArmX, lArmY + 2, m.ArmW, 5, sleeveCol);
            PixelDraw.FillRect(tex, m.LeftArmX, lArmY + 2, 1, 5, sleeveDark);
            PixelDraw.FillRect(tex, m.LeftArmX, lArmY, m.ArmW, 2, pal.SkinMid);
            // Right arm
            PixelDraw.FillRect(tex, m.RightArmX, rArmY + 2, m.ArmW, 5, sleeveCol);
            PixelDraw.FillRect(tex, m.RightArmX + m.ArmW - 1, rArmY + 2, 1, 5, sleeveDark);
            PixelDraw.FillRect(tex, m.RightArmX, rArmY, m.ArmW, 2, pal.SkinMid);

            // Held props
            GirlOutfitAndPropsRenderer.DrawGirlPropFrontBack(
                tex, archId, m, pal, isBack, f, style, bob, lArmY, rArmY);

            // 5. Neck & Rounded Head
            int neckY = 23 + yOff + bob;
            PixelDraw.FillRect(tex, m.NeckX, neckY, m.NeckW, 2, pal.SkinShade);
            if (isGoth)
            {
                PixelDraw.FillRect(tex, m.NeckX - 1, neckY + 1, m.NeckW + 2, 1, PixelDraw.Hex("#18181b"));
                if (!isBack) PixelDraw.SetPx(tex, m.Cx, neckY + 1, archId == "goth_junior" ? pal.AccentBase : PixelDraw.Hex("#f43f5e"));
            }

            int headY = m.HeadY + bob;
            DrawRoundedHead(tex, m.HeadX, headY, m.HeadW, 11, pal.SkinMid, pal.SkinShade, pal.SkinHi);
            if (m.Body == GirlBodyType.Curvy)
            {
                // Softer, fuller rounded cheeks on curvy head
                PixelDraw.FillRect(tex, m.HeadX + 1, headY + 1, m.HeadW - 2, 1, pal.SkinMid);
                PixelDraw.SetPx(tex, m.HeadX + 1, headY + 1, pal.SkinShade);
                PixelDraw.SetPx(tex, m.HeadX + m.HeadW - 2, headY + 1, pal.SkinShade);
            }

            // 6. Face or Back Hair
            if (!isBack)
            {
                GirlHairAndHeadwearRenderer.DrawGirlFaceFront(tex, archId, origin, m, pal, isFollowing, style, bob);
                GirlHairAndHeadwearRenderer.DrawGirlFrontHairAndHeadwear(tex, archId, origin, m, pal, style, bob, f);
            }
            else
            {
                GirlHairAndHeadwearRenderer.DrawGirlFullBackHairAndHeadwear(tex, archId, origin, m, pal, style, bob, f);
            }
        }
    }
}
