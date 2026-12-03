using UnityEngine;
using static CrimsonCampus.CharacterSpriteCommon;

namespace CrimsonCampus
{
    /// <summary>
    /// Procedural pixel-art sprites and 16x16 UI icons for the Sealed White Rose
    /// live wilting sequence (stage 0 pristine white &amp; gold -> stages 1..3 wilting ->
    /// stage 4 velvety black rose crowned with incandescent blood-red thorns).
    /// Zero external assets, zero emoji.
    /// </summary>
    internal static class SealedRoseVarehimSpriteService
    {
        private readonly struct RosePalette
        {
            public readonly Color PetalDeep, PetalMid, PetalHi, PetalRim;
            public readonly Color CoreDark, CoreMid, CoreHi;
            public readonly Color StemDark, StemMid, LeafDark, LeafHi;
            public readonly Color ThornDark, ThornMid, ThornHi;
            public readonly Color GlowCol, AccentCol;

            public RosePalette(
                Color pDeep, Color pMid, Color pHi, Color pRim,
                Color cDark, Color cMid, Color cHi,
                Color sDark, Color sMid, Color lDark, Color lHi,
                Color tDark, Color tMid, Color tHi,
                Color glow, Color accent)
            {
                PetalDeep = pDeep; PetalMid = pMid; PetalHi = pHi; PetalRim = pRim;
                CoreDark = cDark; CoreMid = cMid; CoreHi = cHi;
                StemDark = sDark; StemMid = sMid; LeafDark = lDark; LeafHi = lHi;
                ThornDark = tDark; ThornMid = tMid; ThornHi = tHi;
                GlowCol = glow; AccentCol = accent;
            }
        }

        private static RosePalette GetPalette(int stage)
        {
            switch (stage)
            {
                case 0:
                    // Pristine pearlescent white & pure gold sealed rose
                    return new RosePalette(
                        PixelDraw.Hex("#cbb59a"), PixelDraw.Hex("#e7d7c4"), PixelDraw.Hex("#f5ebe0"), PixelDraw.Hex("#fffdf7"),
                        PixelDraw.Hex("#ca8a04"), PixelDraw.Hex("#facc15"), PixelDraw.Hex("#fde047"),
                        PixelDraw.Hex("#166534"), PixelDraw.Hex("#22c55e"), PixelDraw.Hex("#15803d"), PixelDraw.Hex("#a3e635"),
                        PixelDraw.Hex("#166534"), PixelDraw.Hex("#84cc16"), PixelDraw.Hex("#fde047"),
                        PixelDraw.Hex("#fde047"), PixelDraw.Hex("#facc15"));
                case 1:
                    // Early wilt: muted ivory-grey petals, tarnished gold, dark thorn buds
                    return new RosePalette(
                        PixelDraw.Hex("#786f7d"), PixelDraw.Hex("#a69ea8"), PixelDraw.Hex("#c9c2cb"), PixelDraw.Hex("#d8d2d8"),
                        PixelDraw.Hex("#786232"), PixelDraw.Hex("#b3964f"), PixelDraw.Hex("#d9c27e"),
                        PixelDraw.Hex("#323f30"), PixelDraw.Hex("#4d5d47"), PixelDraw.Hex("#3a4736"), PixelDraw.Hex("#6d7b63"),
                        PixelDraw.Hex("#381525"), PixelDraw.Hex("#5c1f35"), PixelDraw.Hex("#8a354e"),
                        PixelDraw.Hex("#d6c69c"), PixelDraw.Hex("#b3964f"));
                case 2:
                    // Mid-seduction corruption: grey-purple petals, dark crimson veins & thorns
                    return new RosePalette(
                        PixelDraw.Hex("#25142b"), PixelDraw.Hex("#38223d"), PixelDraw.Hex("#5b3b5c"), PixelDraw.Hex("#7b567a"),
                        PixelDraw.Hex("#5e0d24"), PixelDraw.Hex("#9f1239"), PixelDraw.Hex("#e11d48"),
                        PixelDraw.Hex("#241224"), PixelDraw.Hex("#3d1f3a"), PixelDraw.Hex("#2e182e"), PixelDraw.Hex("#532c4c"),
                        PixelDraw.Hex("#5e0d24"), PixelDraw.Hex("#9f1239"), PixelDraw.Hex("#e11d48"),
                        PixelDraw.Hex("#9f1239"), PixelDraw.Hex("#be123c"));
                case 3:
                    // Advanced wilt: near-black petals, vivid razor-red thorns & rising crimson glow
                    return new RosePalette(
                        PixelDraw.Hex("#110715"), PixelDraw.Hex("#160b1a"), PixelDraw.Hex("#241328"), PixelDraw.Hex("#441f46"),
                        PixelDraw.Hex("#881337"), PixelDraw.Hex("#e11d48"), PixelDraw.Hex("#fb7185"),
                        PixelDraw.Hex("#140918"), PixelDraw.Hex("#26112b"), PixelDraw.Hex("#1b0c20"), PixelDraw.Hex("#3a193f"),
                        PixelDraw.Hex("#881337"), PixelDraw.Hex("#e11d48"), PixelDraw.Hex("#fb7185"),
                        PixelDraw.Hex("#e11d48"), PixelDraw.Hex("#fb7185"));
                default:
                    // Stage 4: Complete velvety Black Rose crowned with incandescent blood-red thorns
                    return new RosePalette(
                        PixelDraw.Hex("#0c0510"), PixelDraw.Hex("#120816"), PixelDraw.Hex("#221029"), PixelDraw.Hex("#4c1d45"),
                        PixelDraw.Hex("#9f1239"), PixelDraw.Hex("#ff2244"), PixelDraw.Hex("#fda4af"),
                        PixelDraw.Hex("#0e0613"), PixelDraw.Hex("#1e0d24"), PixelDraw.Hex("#16091c"), PixelDraw.Hex("#38153b"),
                        PixelDraw.Hex("#9f1239"), PixelDraw.Hex("#ff2244"), PixelDraw.Hex("#fda4af"),
                        PixelDraw.Hex("#ff2244"), PixelDraw.Hex("#be123c"));
            }
        }

        // =====================================================================
        // 1. SEALED WHITE -> BLACK ROSE ANIMATION (28x32, 5 stages x 4 frames)
        // =====================================================================
        public static Sprite GetSealedRoseSprite(int wiltStage, int animFrame)
        {
            int stage = Mathf.Clamp(wiltStage, 0, 4);
            int f = WrapIndex(animFrame, 4);
            string key = $"sealed_rose_{stage}_{f}";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(28, 32);
            RosePalette pal = GetPalette(stage);

            // Subtle living sway/bob and progressive wilt droop (rises proud & menacing at stage 4)
            float sway = f == 1 ? 0.45f : (f == 3 ? -0.45f : 0f);
            int bob = (stage == 0 || stage == 4) ? ((f == 1 || f == 2) ? 1 : 0) : 0;
            float droopX = stage == 1 ? 0.7f : (stage == 2 ? 1.5f : (stage == 3 ? 1.0f : 0f));
            float bx = 14f + droopX + sway * (stage == 4 ? 0.5f : 1f);
            float by = (stage == 0 ? 21.6f : (stage == 1 ? 20.6f : (stage == 2 ? 19.6f : (stage == 3 ? 20.0f : 21.4f)))) + bob;

            // Soft translucent pre-outline ambient halo (alpha < 0.75 so outline ignores it)
            DrawBackAura(tex, pal, stage, f, bx, by);

            // Solid rose anatomy
            DrawStemAndLeaves(tex, pal, stage, f, bx, by);
            DrawThornsAndCalyx(tex, pal, stage, f, bx, by);
            DrawRoseBlossom(tex, pal, stage, f, bx, by);
            DrawFallingAndFloatingPetals(tex, pal, stage, f);

            // Crisp gothic 1px outline around all opaque pixels
            PixelDraw.AddPixelOutline(tex, OutlineCol, 0);

            // Post-outline glows, golden sparkles, pulsing crimson ember core & floating sparks
            DrawPostOutlineVfx(tex, pal, stage, f, bx, by);

            Sprite sp = PixelDraw.ToSprite(tex, 28f, new Vector2(0.5f, 0.25f));
            SpriteCache[key] = sp;
            return sp;
        }

        private static void DrawBackAura(Texture2D tex, in RosePalette p, int stage, int f, float bx, float by)
        {
            float pulse = (f == 1 || f == 2) ? 1f : 0.72f;
            if (stage == 0)
            {
                PixelDraw.AddRadialGlow(tex, bx, by, 10.5f, PixelDraw.Alpha(p.GlowCol, 0.28f * pulse), 1.9f);
                if (f == 1 || f == 2)
                    PixelArtShapes.DrawRing(tex, bx, by, 8.6f + (f == 2 ? 0.5f : 0f), 0.7f, PixelDraw.Alpha(p.CoreHi, 0.26f), true);
            }
            else if (stage == 1)
            {
                PixelDraw.AddRadialGlow(tex, bx, by, 8.0f, PixelDraw.Alpha(p.GlowCol, 0.14f * pulse), 2.1f);
            }
            else if (stage == 2)
            {
                PixelDraw.AddRadialGlow(tex, bx, by, 8.2f, PixelDraw.Alpha(p.GlowCol, 0.18f * pulse), 2.0f);
            }
            else if (stage == 3)
            {
                PixelDraw.AddRadialGlow(tex, bx, by, 9.5f, PixelDraw.Alpha(p.GlowCol, 0.25f * pulse), 1.8f);
            }
            else
            {
                // Sinister dark-violet void shadow + pulsing crimson aura behind the Black Rose
                PixelDraw.AddRadialGlow(tex, bx, by - 0.5f, 12.2f, PixelDraw.Alpha(PixelDraw.Hex("#3b0724"), 0.42f), 1.6f);
                PixelDraw.AddRadialGlow(tex, bx, by, 10.6f, PixelDraw.Alpha(p.GlowCol, 0.34f * pulse), 1.8f);
                if (f == 1 || f == 2)
                    PixelArtShapes.DrawRing(tex, bx, by, 9.2f, 0.8f, PixelDraw.Alpha(p.AccentCol, 0.32f), true);
            }
        }

        private static void DrawStemAndLeaves(Texture2D tex, in RosePalette p, int stage, int f, float bx, float by)
        {
            float baseX = 14f;
            float baseY = 3.5f;
            float midX = stage == 0 ? 13.4f : (stage == 1 ? 13.6f : (stage == 2 ? 12.8f : (stage == 3 ? 13.0f : 13.2f)));
            float midY = 10.0f;
            float topX = bx - (stage == 2 ? 0.6f : 0f);
            float topY = by - 4.8f;

            // Lower & upper stem segments with shaded edge
            PixelArtShapes.DrawTaperedLine(tex, baseX, baseY, midX, midY, 1.35f, 1.15f, p.StemDark);
            PixelArtShapes.DrawTaperedLine(tex, midX, midY, topX, topY, 1.15f, 1.0f, p.StemDark);
            PixelArtShapes.DrawTaperedLine(tex, baseX - 0.4f, baseY + 0.5f, midX - 0.4f, midY, 0.65f, 0.6f, p.StemMid);
            PixelArtShapes.DrawTaperedLine(tex, midX - 0.3f, midY, topX - 0.3f, topY, 0.6f, 0.55f, p.StemMid);

            // Stage-specific leaves (lush -> drooping -> withered -> bramble curls)
            if (stage == 0)
            {
                // Perky emerald-gold leaves curving upward
                PixelArtShapes.FillTriangle(tex, midX - 0.5f, 9.0f, midX - 5.8f, 12.5f, midX - 1.5f, 12.2f, p.LeafDark);
                PixelArtShapes.DrawTaperedLine(tex, midX - 1.0f, 10.2f, midX - 5.2f, 12.4f, 0.9f, 0.45f, p.LeafHi);
                PixelDraw.SetPx(tex, Mathf.RoundToInt(midX - 5f), 12, p.CoreHi);

                PixelArtShapes.FillTriangle(tex, midX + 0.6f, 10.5f, midX + 6.0f, 14.0f, midX + 1.5f, 13.6f, p.LeafDark);
                PixelArtShapes.DrawTaperedLine(tex, midX + 1.0f, 11.6f, midX + 5.4f, 13.8f, 0.9f, 0.45f, p.LeafHi);
                PixelDraw.SetPx(tex, Mathf.RoundToInt(midX + 5f), 14, p.CoreHi);
            }
            else if (stage == 1)
            {
                // Slightly drooping desaturated leaves
                PixelArtShapes.FillTriangle(tex, midX - 0.6f, 9.8f, midX - 5.4f, 9.2f, midX - 2.0f, 11.6f, p.LeafDark);
                PixelArtShapes.DrawTaperedLine(tex, midX - 1.0f, 10.3f, midX - 4.8f, 9.6f, 0.7f, 0.4f, p.LeafHi);

                PixelArtShapes.FillTriangle(tex, midX + 0.6f, 11.2f, midX + 5.4f, 10.8f, midX + 2.0f, 13.0f, p.LeafDark);
                PixelArtShapes.DrawTaperedLine(tex, midX + 1.0f, 11.6f, midX + 4.8f, 11.2f, 0.7f, 0.4f, p.LeafHi);
            }
            else if (stage == 2)
            {
                // Wilted curling leaves hanging downward
                PixelArtShapes.DrawTaperedLine(tex, midX - 0.5f, 10.2f, midX - 4.2f, 7.6f, 1.0f, 0.45f, p.LeafDark);
                PixelDraw.SetPx(tex, Mathf.RoundToInt(midX - 3f), 9, p.LeafHi);
                PixelArtShapes.DrawTaperedLine(tex, midX + 0.5f, 11.5f, midX + 4.4f, 8.8f, 1.0f, 0.45f, p.LeafDark);
                PixelDraw.SetPx(tex, Mathf.RoundToInt(midX + 3f), 10, p.LeafHi);
            }
            else
            {
                // Stages 3 & 4: Gnarled dark bramble vines curling outward from the stem
                float curlBoost = stage == 4 ? 1.2f : 0.7f;
                float vineAnim = (f == 1 || f == 2) ? 0.4f : 0f;
                PixelArtShapes.DrawArc(tex, midX - 2.4f, 10.8f, 2.8f * curlBoost, 3.0f, 110f, 255f, p.StemMid, 0.75f, false);
                PixelArtShapes.DrawArc(tex, midX + 2.8f, 11.8f, 2.8f * curlBoost, 3.0f, -75f, 75f, p.StemMid, 0.75f, false);
                if (stage == 4)
                {
                    // Secondary upper thorn-vine tendrils framing the black blossom
                    PixelArtShapes.DrawArc(tex, bx - 4.6f, by - 1.2f + vineAnim, 3.4f, 4.4f, 115f, 245f, p.StemMid, 0.75f, false);
                    PixelArtShapes.DrawArc(tex, bx + 4.6f, by - 1.2f - vineAnim, 3.4f, 4.4f, -65f, 65f, p.StemMid, 0.75f, false);
                }
            }
        }

        private static void DrawThornsAndCalyx(Texture2D tex, in RosePalette p, int stage, int f, float bx, float by)
        {
            float calyxY = by - 4.6f;

            // Calyx sepals cradling the base of the rose
            Color sepalCol = stage == 0 ? p.LeafDark : (stage <= 2 ? p.StemMid : p.StemDark);
            Color sepalTip = stage == 0 ? p.CoreHi : (stage == 1 ? p.LeafHi : p.ThornMid);
            PixelArtShapes.FillShadedEllipse(tex, bx, calyxY, 2.6f, 1.6f, p.StemDark, sepalCol, p.LeafHi);
            PixelArtShapes.FillTriangle(tex, bx - 1.4f, calyxY - 0.2f, bx - 4.5f, calyxY + 1.4f, bx - 2.2f, calyxY + 1.8f, sepalCol);
            PixelArtShapes.FillTriangle(tex, bx + 1.4f, calyxY - 0.2f, bx + 4.5f, calyxY + 1.4f, bx + 2.2f, calyxY + 1.8f, sepalCol);
            PixelDraw.SetPx(tex, Mathf.RoundToInt(bx - 4.2f), Mathf.RoundToInt(calyxY + 1.3f), sepalTip);
            PixelDraw.SetPx(tex, Mathf.RoundToInt(bx + 4.2f), Mathf.RoundToInt(calyxY + 1.3f), sepalTip);

            if (stage == 0)
            {
                // Golden chalice trim under pristine white bloom
                PixelDraw.SetPx(tex, Mathf.RoundToInt(bx - 2f), Mathf.RoundToInt(calyxY + 1f), p.CoreMid);
                PixelDraw.SetPx(tex, Mathf.RoundToInt(bx + 2f), Mathf.RoundToInt(calyxY + 1f), p.CoreMid);
                PixelDraw.SetPx(tex, Mathf.RoundToInt(bx), Mathf.RoundToInt(calyxY + 0.5f), p.CoreHi);
                return;
            }

            if (stage == 1)
            {
                // Two tiny budding dark thorn-nubs along the stem
                DrawThorn(tex, 13.0f, 7.2f, 11.2f, 8.2f, p.ThornDark, p.ThornMid);
                DrawThorn(tex, 14.2f, 12.2f, 16.0f, 13.2f, p.ThornDark, p.ThornMid);
                return;
            }

            if (stage == 2)
            {
                // Sharp dark-crimson thorns growing along the stem
                DrawThorn(tex, 13.2f, 6.2f, 10.6f, 7.6f, p.ThornDark, p.ThornMid);
                DrawThorn(tex, 14.0f, 9.2f, 16.8f, 10.4f, p.ThornDark, p.ThornMid);
                DrawThorn(tex, 13.2f, 12.6f, 10.4f, 14.0f, p.ThornDark, p.ThornHi);
                return;
            }

            // Stages 3 & 4: Vivid blood-red thorns arming the stem AND crowning the calyx
            bool peak = (f == 1 || f == 2);
            Color tipCol = (stage == 4 && peak) ? Color.white : p.ThornHi;

            // Stem thorns
            DrawThorn(tex, 13.2f, 5.6f, 9.8f, 7.2f, p.ThornDark, p.ThornMid, tipCol);
            DrawThorn(tex, 14.2f, 8.2f, 17.8f, 9.6f, p.ThornDark, p.ThornMid, tipCol);
            DrawThorn(tex, 13.0f, 11.4f, 9.4f, 13.2f, p.ThornDark, p.ThornMid, tipCol);
            DrawThorn(tex, 14.4f, 13.6f, 18.2f, 15.0f, p.ThornDark, p.ThornMid, tipCol);

            // Calyx red thorn spikes
            DrawThorn(tex, bx - 3.2f, calyxY + 0.8f, bx - 6.8f, calyxY + 3.2f, p.ThornDark, p.ThornMid, tipCol);
            DrawThorn(tex, bx + 3.2f, calyxY + 0.8f, bx + 6.8f, calyxY + 3.2f, p.ThornDark, p.ThornMid, tipCol);

            if (stage == 4)
            {
                // Full incandescent crimson crown of thorns flanking & arching around the Black Rose
                float thShift = peak ? 0.5f : 0f;
                DrawThorn(tex, bx - 5.4f, by - 0.8f, bx - 9.2f - thShift, by + 1.2f, p.ThornDark, p.ThornMid, tipCol);
                DrawThorn(tex, bx + 5.4f, by - 0.8f, bx + 9.2f + thShift, by + 1.2f, p.ThornDark, p.ThornMid, tipCol);
                DrawThorn(tex, bx - 5.0f, by + 2.4f, bx - 8.4f, by + 5.6f + thShift, p.ThornDark, p.ThornMid, tipCol);
                DrawThorn(tex, bx + 5.0f, by + 2.4f, bx + 8.4f, by + 5.6f + thShift, p.ThornDark, p.ThornMid, tipCol);
                DrawThorn(tex, bx - 2.2f, by + 4.2f, bx - 4.0f, by + 6.8f + thShift, p.ThornDark, p.ThornMid, tipCol);
                DrawThorn(tex, bx + 2.2f, by + 4.2f, bx + 4.0f, by + 6.8f + thShift, p.ThornDark, p.ThornMid, tipCol);
            }
        }

        private static void DrawThorn(
            Texture2D tex, float x0, float y0, float x1, float y1,
            Color baseCol, Color midCol, Color? tipCol = null)
        {
            float mx = Mathf.Lerp(x0, x1, 0.55f);
            float my = Mathf.Lerp(y0, y1, 0.55f);
            PixelArtShapes.DrawTaperedLine(tex, x0, y0, mx, my, 1.05f, 0.7f, baseCol);
            PixelArtShapes.DrawTaperedLine(tex, mx, my, x1, y1, 0.7f, 0.45f, midCol);
            if (tipCol.HasValue)
                PixelDraw.SetPx(tex, Mathf.RoundToInt(x1), Mathf.RoundToInt(y1), tipCol.Value);
        }

        private static void DrawRoseBlossom(Texture2D tex, in RosePalette p, int stage, int f, float bx, float by)
        {
            // Blossom fullness contracts during wilting (1..3) then unfurls sharper & gothic at stage 4
            float scale = stage == 0 ? 1.0f : (stage == 1 ? 0.92f : (stage == 2 ? 0.84f : (stage == 3 ? 0.86f : 1.02f)));

            // 1. Back / upper outer petals
            PixelArtShapes.FillShadedEllipse(tex, bx - 2.6f * scale, by + 2.4f * scale, 3.0f * scale, 2.7f * scale, p.PetalDeep, p.PetalMid, p.PetalHi);
            PixelArtShapes.FillShadedEllipse(tex, bx + 2.6f * scale, by + 2.2f * scale, 3.0f * scale, 2.7f * scale, p.PetalDeep, p.PetalMid, p.PetalHi);
            PixelArtShapes.FillShadedEllipse(tex, bx, by + 3.2f * scale, 3.2f * scale, 2.6f * scale, p.PetalDeep, p.PetalHi, p.PetalRim);

            // 2. Side sweeping outer petals (stage 4 gets sharper sculpted gothic outer tips)
            if (stage == 4)
            {
                PixelArtShapes.FillTriangle(tex, bx - 2.5f, by - 1.5f, bx - 7.0f, by + 0.4f, bx - 4.5f, by + 3.6f, p.PetalMid);
                PixelArtShapes.FillTriangle(tex, bx + 2.5f, by - 1.5f, bx + 7.0f, by + 0.4f, bx + 4.5f, by + 3.6f, p.PetalMid);
                PixelArtShapes.FillTriangle(tex, bx - 2.4f, by + 2.8f, bx, by + 6.4f, bx + 2.4f, by + 2.8f, p.PetalHi);
            }
            PixelArtShapes.FillShadedEllipse(tex, bx - 3.6f * scale, by - 0.1f, 2.8f * scale, 3.1f * scale, p.PetalDeep, p.PetalMid, p.PetalHi);
            PixelArtShapes.FillShadedEllipse(tex, bx + 3.6f * scale, by - 0.3f, 2.8f * scale, 3.1f * scale, p.PetalDeep, p.PetalMid, p.PetalHi);

            // 3. Lower cupping petals
            PixelArtShapes.FillShadedEllipse(tex, bx - 1.8f * scale, by - 2.2f * scale, 3.0f * scale, 2.4f * scale, p.PetalDeep, p.PetalMid, p.PetalHi);
            PixelArtShapes.FillShadedEllipse(tex, bx + 1.8f * scale, by - 2.2f * scale, 3.0f * scale, 2.4f * scale, p.PetalDeep, p.PetalMid, p.PetalHi);

            // 4. Mid sculpted spiral bowl
            PixelArtShapes.FillShadedEllipse(tex, bx, by + 0.3f, 4.1f * scale, 3.6f * scale, p.PetalDeep, p.PetalHi, p.PetalRim);

            // Stage-specific petal rim accents & corruption veins
            if (stage == 0)
            {
                // Luminous pure-gold liseré rim along upper white petals
                PixelArtShapes.DrawArc(tex, bx, by + 0.8f, 5.4f, 4.7f, 28f, 152f, p.CoreMid, 0.55f, false);
                PixelArtShapes.DrawArc(tex, bx, by + 0.5f, 3.8f, 3.2f, 200f, 340f, p.CoreDark, 0.5f, false);
                PixelDraw.SetPx(tex, Mathf.RoundToInt(bx - 2f), Mathf.RoundToInt(by + 5f), p.CoreHi);
                PixelDraw.SetPx(tex, Mathf.RoundToInt(bx + 2f), Mathf.RoundToInt(by + 5f), p.CoreHi);
            }
            else if (stage == 1)
            {
                // Slightly loosening outer petal crease on right + dulled gold rim
                PixelArtShapes.DrawArc(tex, bx, by + 0.5f, 4.6f, 4.0f, 35f, 145f, p.CoreMid, 0.5f, false);
                PixelDraw.SetPx(tex, Mathf.RoundToInt(bx + 4f), Mathf.RoundToInt(by - 2f), p.PetalDeep);
            }
            else if (stage == 2)
            {
                // Dark crimson corruption veins creeping across withered grey-purple petals
                int ix = Mathf.RoundToInt(bx);
                int iy = Mathf.RoundToInt(by);
                PixelDraw.DrawLine(tex, ix, iy, ix - 4, iy + 2, p.CoreMid, 1);
                PixelDraw.DrawLine(tex, ix, iy, ix + 4, iy + 1, p.CoreMid, 1);
                PixelDraw.DrawLine(tex, ix, iy, ix - 2, iy - 3, p.CoreDark, 1);
                PixelDraw.DrawLine(tex, ix, iy, ix + 2, iy + 3, p.CoreDark, 1);
            }
            else if (stage == 3)
            {
                // Velvet dark edge highlights & crimson-stained curled tips
                PixelArtShapes.DrawArc(tex, bx, by + 0.6f, 4.7f, 4.0f, 25f, 155f, p.PetalRim, 0.55f, false);
                PixelDraw.SetPx(tex, Mathf.RoundToInt(bx - 4.5f), Mathf.RoundToInt(by + 1.5f), p.CoreMid);
                PixelDraw.SetPx(tex, Mathf.RoundToInt(bx + 4.5f), Mathf.RoundToInt(by + 1.0f), p.CoreMid);
                PixelDraw.SetPx(tex, Mathf.RoundToInt(bx), Mathf.RoundToInt(by + 4.6f), p.CoreHi);
            }
            else
            {
                // Stage 4: Velvet obsidian rim-sheen (#4c1d45) carving layered gothic petals
                PixelArtShapes.DrawArc(tex, bx, by + 0.6f, 5.5f, 4.7f, 22f, 158f, p.PetalRim, 0.6f, false);
                PixelArtShapes.DrawArc(tex, bx, by + 0.2f, 3.9f, 3.3f, 200f, 340f, p.PetalRim, 0.55f, false);
                PixelArtShapes.DrawArc(tex, bx, by + 0.4f, 2.7f, 2.3f, 20f, 165f, p.PetalRim, 0.5f, false);
                // Subtle crimson glint on upper dark petal tips
                PixelDraw.SetPx(tex, Mathf.RoundToInt(bx), Mathf.RoundToInt(by + 6f), p.AccentCol);
                PixelDraw.SetPx(tex, Mathf.RoundToInt(bx - 6f), Mathf.RoundToInt(by + 0.5f), p.AccentCol);
                PixelDraw.SetPx(tex, Mathf.RoundToInt(bx + 6f), Mathf.RoundToInt(by + 0.5f), p.AccentCol);
            }

            // 5. Inner rose spiral heart (golden in stage 0, fading in 1, igniting blood-ember in 2..4)
            bool pulseBright = (f == 1 || f == 2);
            float coreR = stage == 4 ? (pulseBright ? 2.3f : 1.9f) : 1.9f * scale;
            PixelDraw.FillCircle(tex, bx, by + 0.4f, coreR + 0.5f, p.PetalDeep);
            PixelArtShapes.FillShadedEllipse(tex, bx, by + 0.5f, coreR, coreR * 0.88f, p.CoreDark, p.CoreMid, p.CoreHi);

            int cx = Mathf.RoundToInt(bx);
            int cy = Mathf.RoundToInt(by + 0.5f);
            // Crisp spiral swirl pixel motif inside heart
            PixelDraw.SetPx(tex, cx - 1, cy + 1, p.CoreHi);
            PixelDraw.SetPx(tex, cx + 1, cy, p.CoreDark);
            if (stage == 0)
            {
                PixelDraw.SetPx(tex, cx, cy + 1, pulseBright ? Color.white : p.CoreHi);
                PixelDraw.SetPx(tex, cx - 2, cy + 2, p.PetalRim);
            }
            else if (stage == 4)
            {
                PixelDraw.SetPx(tex, cx, cy, pulseBright ? Color.white : p.CoreHi);
                PixelDraw.SetPx(tex, cx, cy + 1, p.CoreHi);
            }
            else if (stage == 3 && pulseBright)
            {
                PixelDraw.SetPx(tex, cx, cy, p.CoreHi);
            }
        }

        private static void DrawFallingAndFloatingPetals(Texture2D tex, in RosePalette p, int stage, int f)
        {
            if (stage == 0) return;

            if (stage == 1)
            {
                // 1 ivory-grey petal detaching on the right and drifting gently downward
                int[] px = { 19, 21, 20, 22 };
                int[] py = { 18, 14, 10, 6 };
                DrawMiniPetal(tex, px[f], py[f], p.PetalMid, p.PetalHi, f % 2 == 0);
            }
            else if (stage == 2)
            {
                // 2 staggered withered petals falling on both sides
                int[] px1 = { 19, 21, 20, 22 };
                int[] py1 = { 16, 12, 8, 4 };
                DrawMiniPetal(tex, px1[f], py1[f], p.PetalMid, p.CoreMid, f % 2 == 0);

                int f2 = (f + 2) % 4;
                int[] px2 = { 9, 7, 8, 6 };
                int[] py2 = { 17, 13, 9, 5 };
                DrawMiniPetal(tex, px2[f2], py2[f2], p.PetalDeep, p.PetalHi, f2 % 2 == 1);
            }
            else if (stage == 3)
            {
                // 2 crimson-stained dark petals swirling downward + 1 detaching bud-petal
                int[] px1 = { 20, 22, 20, 23 };
                int[] py1 = { 16, 12, 8, 4 };
                DrawMiniPetal(tex, px1[f], py1[f], p.PetalHi, p.CoreMid, true);

                int f2 = (f + 2) % 4;
                int[] px2 = { 8, 6, 7, 5 };
                int[] py2 = { 15, 11, 7, 4 };
                DrawMiniPetal(tex, px2[f2], py2[f2], p.PetalMid, p.CoreHi, false);

                if (f == 0 || f == 2)
                    DrawMiniPetal(tex, 18, 24 - f, p.PetalHi, p.CoreMid, false);
            }
            else
            {
                // Stage 4: Suspended black & crimson petals hovering ominously around the rose
                int[] lx = { 5, 4, 5, 6 };
                int[] ly = { 24, 26, 27, 25 };
                DrawMiniPetal(tex, lx[f], ly[f], p.PetalHi, p.PetalRim, f % 2 == 0);

                int[] rx = { 22, 23, 22, 21 };
                int[] ry = { 15, 17, 18, 16 };
                DrawMiniPetal(tex, rx[f], ry[f], p.CoreDark, p.CoreMid, f % 2 == 1);

                int[] bxP = { 7, 8, 7, 6 };
                int[] byP = { 8, 10, 11, 9 };
                DrawMiniPetal(tex, bxP[f], byP[f], p.PetalMid, p.CoreMid, true);
            }
        }

        private static void DrawMiniPetal(Texture2D tex, int x, int y, Color darkCol, Color hiCol, bool tiltRight)
        {
            PixelDraw.SetPx(tex, x, y, darkCol);
            PixelDraw.SetPx(tex, x + 1, y, hiCol);
            PixelDraw.SetPx(tex, tiltRight ? x + 1 : x, y + 1, hiCol);
            PixelDraw.SetPx(tex, tiltRight ? x : x + 1, y - 1, darkCol);
        }

        private static void DrawPostOutlineVfx(Texture2D tex, in RosePalette p, int stage, int f, float bx, float by)
        {
            int cx = Mathf.RoundToInt(bx);
            int cy = Mathf.RoundToInt(by);

            if (stage == 0)
            {
                // Radiant golden heart bloom + orbiting pristine sparkles
                PixelDraw.AddRadialGlow(tex, bx, by + 0.5f, 5.2f, PixelDraw.Alpha(p.CoreHi, 0.34f), 1.9f);
                if (f == 0)
                {
                    PixelArtShapes.DrawSparkle(tex, cx - 7, cy + 5, 2, Color.white, p.CoreHi);
                    PixelArtShapes.DrawSparkle(tex, cx + 7, cy - 2, 1, Color.white, p.CoreMid);
                }
                else if (f == 1)
                {
                    PixelArtShapes.DrawSparkle(tex, cx + 6, cy + 6, 2, Color.white, p.CoreHi);
                    PixelArtShapes.DrawSparkle(tex, cx - 7, cy - 1, 1, Color.white, p.CoreMid);
                    PixelArtShapes.DrawSparkle(tex, cx, cy + 1, 1, Color.white, p.CoreHi);
                }
                else if (f == 2)
                {
                    PixelArtShapes.DrawSparkle(tex, cx, cy + 8, 2, Color.white, p.CoreHi);
                    PixelArtShapes.DrawSparkle(tex, cx + 8, cy + 2, 1, Color.white, p.CoreMid);
                }
                else
                {
                    PixelArtShapes.DrawSparkle(tex, cx - 6, cy + 6, 1, Color.white, p.CoreHi);
                    PixelArtShapes.DrawSparkle(tex, cx + 6, cy + 5, 2, Color.white, p.CoreMid);
                }
            }
            else if (stage == 1)
            {
                // Dimming faint golden shimmer
                if (f == 0 || f == 2)
                    PixelDraw.BlendPx(tex, cx - 5, cy + 5, PixelDraw.Alpha(p.CoreHi, 0.65f));
            }
            else if (stage == 2)
            {
                // Subtle creeping crimson core glow
                PixelDraw.AddRadialGlow(tex, bx, by, 3.8f, PixelDraw.Alpha(p.GlowCol, 0.24f), 2.0f);
            }
            else if (stage == 3)
            {
                // Emerging crimson glow around heart & sharpest thorn tips
                float a = (f == 1 || f == 2) ? 0.42f : 0.28f;
                PixelDraw.AddRadialGlow(tex, bx, by + 0.5f, 4.8f, PixelDraw.Alpha(p.GlowCol, a), 1.8f);
                int sx = f % 2 == 0 ? cx - 6 : cx + 6;
                int sy = f < 2 ? cy - 2 : cy + 4;
                PixelArtShapes.DrawSparkle(tex, sx, sy, 1, p.CoreHi, p.GlowCol);
            }
            else
            {
                // Stage 4: Pulsing blood-ember core + sinister crimson sparkles & rising embers
                bool peak = (f == 1 || f == 2);
                PixelDraw.AddRadialGlow(tex, bx, by + 0.4f, peak ? 6.2f : 4.8f, PixelDraw.Alpha(p.GlowCol, peak ? 0.55f : 0.36f), 1.7f);
                if (peak)
                    PixelArtShapes.DrawSparkle(tex, cx, cy, 2, Color.white, p.GlowCol);

                // Incandescent thorn-tip glints & rising crimson embers
                int[][] embers =
                {
                    new[] { cx - 8, cy + 1, cx + 7, cy + 7 },
                    new[] { cx + 8, cy + 1, cx - 6, cy + 8 },
                    new[] { cx - 7, cy + 6, cx + 8, cy - 3 },
                    new[] { cx + 7, cy + 6, cx - 8, cy - 3 }
                };
                int[] e = embers[f];
                PixelArtShapes.DrawSparkle(tex, e[0], e[1], 1, p.CoreHi, p.GlowCol);
                PixelDraw.BlendPx(tex, e[2], e[3], PixelDraw.Alpha(p.CoreHi, 0.90f));
                PixelDraw.BlendPx(tex, e[2], e[3] - 1, PixelDraw.Alpha(p.GlowCol, 0.55f));
            }
        }

        // =====================================================================
        // 2. 16x16 UI ICONS ("sealed_rose", "sealed_rose_wilting", "sealed_rose_dark")
        // =====================================================================
        public static bool TryDrawUiIcon(string iconKey, Texture2D tex)
        {
            switch (iconKey)
            {
                case "sealed_rose":
                    DrawSealedRoseIcon(tex);
                    return true;
                case "sealed_rose_wilting":
                    DrawWiltingRoseIcon(tex);
                    return true;
                case "sealed_rose_dark":
                    DrawDarkRoseIcon(tex);
                    return true;
                default:
                    return false;
            }
        }

        private static void DrawSealedRoseIcon(Texture2D tex)
        {
            Color stem = PixelDraw.Hex("#15803d");
            Color leaf = PixelDraw.Hex("#22c55e");
            Color leafHi = PixelDraw.Hex("#a3e635");
            Color pShade = PixelDraw.Hex("#d6c2a8");
            Color pMid = PixelDraw.Hex("#f5ebe0");
            Color pHi = PixelDraw.Hex("#fffdf7");
            Color goldDark = PixelDraw.Hex("#ca8a04");
            Color goldMid = PixelDraw.Hex("#facc15");
            Color goldHi = PixelDraw.Hex("#fde047");

            // Stem & emerald-gold leaves
            PixelDraw.FillRect(tex, 7, 1, 2, 6, stem);
            PixelDraw.FillRect(tex, 4, 3, 3, 2, leaf);
            PixelDraw.SetPx(tex, 4, 4, leafHi);
            PixelDraw.FillRect(tex, 9, 4, 3, 2, leaf);
            PixelDraw.SetPx(tex, 11, 5, leafHi);

            // Layered pearlescent white bloom
            PixelDraw.FillCircle(tex, 8f, 10.2f, 4.3f, pShade);
            PixelDraw.FillRect(tex, 5, 8, 6, 5, pMid);
            PixelDraw.FillRect(tex, 5, 10, 6, 3, pHi);
            PixelDraw.FillRect(tex, 6, 13, 4, 1, goldMid); // golden crown liseré
            PixelDraw.SetPx(tex, 5, 12, goldMid);
            PixelDraw.SetPx(tex, 10, 12, goldMid);

            // Radiant golden heart swirl
            PixelDraw.FillRect(tex, 7, 9, 2, 3, goldDark);
            PixelDraw.FillRect(tex, 7, 10, 2, 2, goldMid);
            PixelDraw.SetPx(tex, 7, 11, goldHi);
            PixelDraw.SetPx(tex, 6, 12, Color.white);
        }

        private static void DrawWiltingRoseIcon(Texture2D tex)
        {
            Color stem = PixelDraw.Hex("#3b2238");
            Color leaf = PixelDraw.Hex("#52334c");
            Color pDeep = PixelDraw.Hex("#2e1b33");
            Color pMid = PixelDraw.Hex("#5b3b5c");
            Color pHi = PixelDraw.Hex("#a69ea8");
            Color redDark = PixelDraw.Hex("#9f1239");
            Color redHi = PixelDraw.Hex("#e11d48");

            // Slightly bent dark stem + tiny crimson thorns
            PixelDraw.FillRect(tex, 7, 1, 2, 3, stem);
            PixelDraw.FillRect(tex, 8, 4, 2, 3, stem);
            PixelDraw.FillRect(tex, 5, 3, 2, 1, leaf);
            PixelDraw.SetPx(tex, 6, 4, redDark);
            PixelDraw.SetPx(tex, 10, 5, redDark);

            // Drooping withered grey-purple bloom
            PixelDraw.FillCircle(tex, 8.3f, 10.0f, 3.8f, pDeep);
            PixelDraw.FillRect(tex, 5, 8, 6, 4, pMid);
            PixelDraw.FillRect(tex, 6, 11, 4, 2, pHi);
            // Crimson corruption core & vein
            PixelDraw.FillRect(tex, 7, 9, 2, 2, redDark);
            PixelDraw.SetPx(tex, 8, 10, redHi);
            PixelDraw.SetPx(tex, 10, 9, redDark);

            // Falling detached petal on lower right
            PixelDraw.SetPx(tex, 12, 4, pMid);
            PixelDraw.SetPx(tex, 13, 4, pHi);
            PixelDraw.SetPx(tex, 12, 3, redDark);
        }

        private static void DrawDarkRoseIcon(Texture2D tex)
        {
            Color stem = PixelDraw.Hex("#16091c");
            Color pDeep = PixelDraw.Hex("#120816");
            Color pMid = PixelDraw.Hex("#221029");
            Color pRim = PixelDraw.Hex("#4c1d45");
            Color thornDark = PixelDraw.Hex("#be123c");
            Color thornRed = PixelDraw.Hex("#ff2244");
            Color thornTip = PixelDraw.Hex("#fda4af");

            // Blackened stem & vivid blood-red thorns
            PixelDraw.FillRect(tex, 7, 1, 2, 6, stem);
            PixelDraw.FillRect(tex, 4, 3, 3, 1, thornDark);
            PixelDraw.SetPx(tex, 3, 4, thornRed);
            PixelDraw.FillRect(tex, 9, 4, 3, 1, thornDark);
            PixelDraw.SetPx(tex, 12, 5, thornRed);

            // Crown of sharp red thorns cradling the black bloom
            PixelDraw.SetPx(tex, 4, 7, thornDark);
            PixelDraw.SetPx(tex, 3, 8, thornRed);
            PixelDraw.SetPx(tex, 2, 9, thornTip);
            PixelDraw.SetPx(tex, 11, 7, thornDark);
            PixelDraw.SetPx(tex, 12, 8, thornRed);
            PixelDraw.SetPx(tex, 13, 9, thornTip);
            PixelDraw.SetPx(tex, 4, 13, thornRed);
            PixelDraw.SetPx(tex, 11, 13, thornRed);

            // Velvety obsidian-black layered rose petals
            PixelDraw.FillCircle(tex, 8f, 10.2f, 4.2f, pDeep);
            PixelDraw.FillRect(tex, 5, 8, 6, 5, pMid);
            PixelDraw.FillRect(tex, 6, 12, 4, 1, pRim);
            PixelDraw.SetPx(tex, 5, 11, pRim);
            PixelDraw.SetPx(tex, 10, 11, pRim);
            PixelDraw.SetPx(tex, 7, 13, pRim);
            PixelDraw.SetPx(tex, 8, 13, pRim);

            // Incandescent pulsing crimson ember heart
            PixelDraw.FillRect(tex, 7, 9, 2, 3, thornDark);
            PixelDraw.FillRect(tex, 7, 10, 2, 2, thornRed);
            PixelDraw.SetPx(tex, 7, 11, thornTip);
        }
    }
}
