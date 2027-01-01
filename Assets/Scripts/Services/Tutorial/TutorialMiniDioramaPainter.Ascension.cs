using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Partie 2 de TutorialMiniDioramaPainter :
    /// Mini-diorama Ascension & Resurrection n'importe ou (sans Autel) -> Roses Eternelles.
    /// </summary>
    internal static partial class TutorialMiniDioramaPainter
    {
        internal static void DrawAscensionDiorama(
            Rect area,
            Texture2D whiteTex,
            GUIStyle boldRef,
            GUIStyle smallRef,
            VampireAppearance vampireAppearance,
            bool hasHair,
            bool hasEyes,
            bool hasFangs,
            bool hasCape,
            bool hasRose,
            bool hasWings,
            bool hasKingRegalia,
            float alpha,
            bool touchMode)
        {
            if (whiteTex == null || alpha <= 0.02f || area.width < 120f || area.height < 36f)
                return;

            EnsureStyles(boldRef, smallRef);

            float t = Time.unscaledTime;
            float u = Mathf.Repeat(t / AscensionCycleDur, 1f);

            float gap = 6f;
            float stageW = Mathf.Round((area.width - gap) * 0.63f);
            float cardW = area.width - gap - stageW;
            Rect stageR = new Rect(area.x, area.y, stageW, area.height);
            Rect cardR = new Rect(stageR.xMax + gap, area.y, cardW, area.height);

            Texture2D glowTex = TutorialInputPromptTextures.GetSoftGlowTex();
            Texture2D ringTex = TutorialInputPromptTextures.GetRingTex();

            float pillarIntensity = 0f;
            float climaxFlash = 0f;
            float rebornGlow = 0f;
            if (u < 0.28f)
            {
                pillarIntensity = Mathf.Lerp(0.25f, 0.78f, u / 0.28f);
            }
            else if (u < 0.44f)
            {
                float ct = (u - 0.28f) / 0.16f;
                climaxFlash = Mathf.Sin(ct * Mathf.PI);
                pillarIntensity = 0.78f + 0.55f * climaxFlash;
            }
            else if (u < 0.68f)
            {
                pillarIntensity = 0.18f;
            }
            else if (u < 0.80f)
            {
                float rt = (u - 0.68f) / 0.12f;
                pillarIntensity = Mathf.Lerp(0.20f, 0.68f, rt);
                rebornGlow = rt * 0.6f;
            }
            else
            {
                float bt = (u - 0.80f) / 0.20f;
                pillarIntensity = Mathf.Lerp(0.68f, 0.35f, bt);
                rebornGlow = 0.75f + 0.25f * Mathf.Sin(t * 7f);
            }

            int roseCount = 0;
            float rosePopT = 0f;
            float roseFlash = 0f;
            for (int i = 0; i < RoseLaunchMoments.Length; i++)
            {
                float impactU = RoseLaunchMoments[i] + RoseFlightDur;
                if (u >= impactU)
                {
                    roseCount++;
                    float dt = u - impactU;
                    if (dt < 0.11f)
                    {
                        float p = 1f - dt / 0.11f;
                        rosePopT = Mathf.Max(rosePopT, p);
                        roseFlash = Mathf.Max(roseFlash, p);
                    }
                }
            }

            float counterResetFade = u > 0.95f ? Mathf.Clamp01((1f - u) / 0.05f) : 1f;
            if (u < 0.05f) counterResetFade = Mathf.Clamp01(u / 0.05f);

            Color prev = GUI.color;

            // --- ZONE GAUCHE : SOL DU CAMPUS NOCTURNE (SANS AUTEL) ---
            Color stageAccent = Color.Lerp(ColCrimson, ColGold, Mathf.Clamp01(climaxFlash + rebornGlow * 0.8f));
            DrawStageBackdrop(stageR, whiteTex, stageAccent, 0.45f + 0.40f * Mathf.Max(climaxFlash, rebornGlow * 0.5f), alpha);

            Vector2 ritualPos = new Vector2(stageR.x + stageR.width * 0.50f, stageR.yMax - 18f);

            // Pilier de lumiere vertical or & cramoisi qui s'ouvre directement autour du vampire
            DrawAscensionLightPillar(stageR, ritualPos, pillarIntensity, climaxFlash, rebornGlow, whiteTex, alpha);

            // Cercle d'energie invoque aux pieds du vampire (sans Autel)
            Color auraCol = Color.Lerp(ColCrimsonBright, ColGold, Mathf.Clamp01(climaxFlash + rebornGlow * 0.75f));
            float glowSize = touchMode ? InnerDiameter(stageR, ritualPos) : 46f + 22f * climaxFlash + 10f * rebornGlow;
            DrawSoftCircle(ritualPos, glowSize, glowTex, whiteTex,
                new Color(auraCol.r, auraCol.g, auraCol.b, (0.20f + 0.46f * climaxFlash + 0.22f * rebornGlow) * alpha));

            if (ringTex != null)
            {
                float pulseRing = 34f + 4f * Mathf.Sin(t * 5.2f) + 12f * climaxFlash;
                GUI.color = new Color(auraCol.r, auraCol.g, auraCol.b, (0.42f + 0.45f * climaxFlash) * alpha);
                GUI.DrawTexture(
                    new Rect(ritualPos.x - pulseRing * 0.5f, ritualPos.y - pulseRing * 0.22f, pulseRing, pulseRing * 0.44f),
                    ringTex);
            }

            // Onde de choc doree au moment de l'auto-sacrifice
            if (u >= 0.28f && u < 0.46f && ringTex != null)
            {
                float rt = (u - 0.28f) / 0.18f;
                Vector2 center = ritualPos + new Vector2(0f, -6f);
                float rDiam = Mathf.Lerp(20f, touchMode ? InnerDiameter(stageR, center) : 88f, EaseOutQuad(rt));
                Color rc = Color.Lerp(ColCream, ColGold, rt);
                rc.a = (1f - rt) * 0.92f * alpha;
                DrawShockRing(center, rDiam, ringTex, rc);
            }

            // Etincelles ascendantes dans le pilier
            DrawAscensionSparks(stageR, ritualPos, t, pillarIntensity, rebornGlow, whiteTex, alpha);

            // Vampire avec ses vrais sprites d'Ascension & Resurrection
            DrawAscensionVampireActor(
                stageR, ritualPos, u, t,
                vampireAppearance, hasHair, hasEyes, hasFangs, hasCape, hasRose, hasWings, hasKingRegalia,
                glowTex, whiteTex, alpha);

            // --- ZONE DROITE : COMPTEUR DE ROSES ETERNELLES ---
            Vector2 roseIconCenter = DrawRoseCounterCard(
                cardR, whiteTex, glowTex, roseCount, rosePopT, roseFlash, u, counterResetFade, alpha, touchMode);

            // --- 3 ROSES ETERNELLES VOLANT VERS LE COMPTEUR ---
            DrawFlyingEternalRoses(ritualPos + new Vector2(0f, -6f), roseIconCenter, u, glowTex, whiteTex, alpha);

            GUI.color = prev;
        }

        private static void DrawAscensionLightPillar(
            Rect stageR, Vector2 ritualPos, float intensity, float climaxFlash, float rebornGlow, Texture2D whiteTex, float alpha)
        {
            if (intensity <= 0.02f) return;

            float topY = stageR.y + 2f;
            float h = Mathf.Max(12f, ritualPos.y + 4f - topY);
            float outerW = Mathf.Lerp(26f, 48f, Mathf.Clamp01(climaxFlash + rebornGlow * 0.4f));
            float midW = outerW * 0.58f;
            float coreW = outerW * 0.24f;

            Color outerCol = Color.Lerp(ColCrimson, ColGoldWarm, rebornGlow * 0.65f);
            GUI.color = new Color(outerCol.r, outerCol.g, outerCol.b, 0.22f * intensity * alpha);
            GUI.DrawTexture(new Rect(ritualPos.x - outerW * 0.5f, topY, outerW, h), whiteTex);

            GUI.color = new Color(ColGold.r, ColGold.g, ColGold.b, (0.20f + 0.24f * climaxFlash + 0.14f * rebornGlow) * intensity * alpha);
            GUI.DrawTexture(new Rect(ritualPos.x - midW * 0.5f, topY, midW, h), whiteTex);

            GUI.color = new Color(ColCream.r, ColCream.g, ColCream.b, (0.16f + 0.40f * climaxFlash) * intensity * alpha);
            GUI.DrawTexture(new Rect(ritualPos.x - coreW * 0.5f, topY, coreW, h), whiteTex);
        }

        private static void DrawAscensionSparks(
            Rect stageR, Vector2 ritualPos, float t, float intensity, float rebornGlow, Texture2D whiteTex, float alpha)
        {
            if (intensity <= 0.08f) return;
            for (int i = 0; i < 6; i++)
            {
                float p = Mathf.Repeat(t * (0.55f + (i % 3) * 0.16f) + i * 0.17f, 1f);
                float sx = ritualPos.x + Mathf.Sin(t * 2.6f + i * 1.9f) * (10f + (i % 3) * 7f);
                float sy = Mathf.Lerp(ritualPos.y + 2f, stageR.y + 6f, p);
                float sa = Mathf.Sin(p * Mathf.PI) * Mathf.Clamp01(intensity) * 0.85f * alpha;
                Color sc = (i % 2 == 0 || rebornGlow > 0.3f) ? ColGold : ColRosePink;
                GUI.color = new Color(sc.r, sc.g, sc.b, sa);
                GUI.DrawTexture(new Rect(sx - 1f, sy - 1f, 2.2f, 2.2f), whiteTex);
            }
        }

        private static void DrawAscensionVampireActor(
            Rect stageR,
            Vector2 ritualPos,
            float u,
            float t,
            VampireAppearance appearance,
            bool hasHair,
            bool hasEyes,
            bool hasFangs,
            bool hasCape,
            bool hasRose,
            bool hasWings,
            bool hasKingRegalia,
            Texture2D glowTex,
            Texture2D whiteTex,
            float alpha)
        {
            VampireAscensionPose pose;
            int frame;
            float liftY = 0f;
            float scale = 1f;
            Color tint = Color.white;
            bool showRebornCrown = false;

            if (u < 0.28f)
            {
                float lt = u / 0.28f;
                pose = VampireAscensionPose.Levitate;
                frame = Mathf.FloorToInt(t * 7f) % 3;
                liftY = 3f + EaseOutQuad(lt) * 14f + Mathf.Sin(t * 7.5f) * 1.4f;
                tint = Color.Lerp(Color.white, ColGoldWarm, lt * 0.28f);
            }
            else if (u < 0.44f)
            {
                float ct = (u - 0.28f) / 0.16f;
                pose = VampireAscensionPose.SlamDown;
                frame = ct < 0.45f ? 0 : 1;
                liftY = Mathf.Lerp(15f, 0f, EaseInOutQuad(Mathf.Min(1f, ct * 1.6f)));
                tint = Color.Lerp(ColCream, ColGold, Mathf.Sin(ct * Mathf.PI));
                tint.a = Mathf.Lerp(1f, 0.45f, ct * ct);
            }
            else if (u < 0.56f)
            {
                float pt = (u - 0.44f) / 0.12f;
                pose = VampireAscensionPose.BloodPool;
                frame = pt < 0.5f ? 0 : 1;
            }
            else if (u < 0.68f)
            {
                float ht = (u - 0.56f) / 0.12f;
                pose = VampireAscensionPose.BloodRiseHand;
                frame = ht < 0.5f ? 0 : 1;
            }
            else if (u < 0.80f)
            {
                float rt = (u - 0.68f) / 0.12f;
                pose = VampireAscensionPose.BloodReform;
                frame = Mathf.Clamp(Mathf.FloorToInt(rt * 3f), 0, 2);
                tint = Color.Lerp(ColRosePink, ColCream, rt * 0.65f);
            }
            else
            {
                float bt = (u - 0.80f) / 0.20f;
                pose = VampireAscensionPose.RebornStand;
                frame = bt < 0.45f ? 0 : 1;
                scale = 1.0f + 0.08f * Mathf.Sin(Mathf.Min(1f, bt * 2.2f) * Mathf.PI);
                showRebornCrown = true;
            }

            bool hasGoldenGothic = appearance.OutfitId == "golden_gothic";
            bool showKingCrown = hasKingRegalia && appearance.ShowCrown;
            Sprite sp = PixelSpriteFactory.GetVampireAscensionSprite(
                pose, frame, hasHair, hasEyes, hasFangs, hasCape, hasRose, hasWings,
                showKingCrown, hasKingRegalia, hasGoldenGothic, appearance);
            if (sp == null || sp.texture == null) return;

            float w = 36f * scale;
            float h = 39f * scale;
            float vx = ritualPos.x - w * 0.5f;
            float vy = Mathf.Max(stageR.y + 3f, ritualPos.y - h * 0.78f - liftY);

            if (showRebornCrown)
            {
                float pulse = 0.72f + 0.28f * Mathf.Sin(t * 7.5f);
                DrawSoftCircle(
                    new Vector2(ritualPos.x, vy + h * 0.52f),
                    36f + 6f * pulse,
                    glowTex, whiteTex,
                    new Color(ColGold.r, ColGold.g, ColGold.b, 0.42f * pulse * alpha));
            }

            tint.a *= alpha;
            GUI.color = tint;
            GUI.DrawTexture(new Rect(vx, vy, w, h), sp.texture, ScaleMode.ScaleToFit);

            if (showRebornCrown)
            {
                Texture2D crownTex = PixelSpriteFactory.GetUiIcon("crown");
                if (crownTex != null)
                {
                    float bob = Mathf.Sin(t * 7f) * 1.6f;
                    float cs = 12f;
                    GUI.color = new Color(1f, 0.96f, 0.75f, alpha);
                    GUI.DrawTexture(new Rect(ritualPos.x - cs * 0.5f, Mathf.Max(stageR.y + 2f, vy - 10f + bob), cs, cs),
                        crownTex, ScaleMode.ScaleToFit);
                }
            }
        }

        private static void DrawFlyingEternalRoses(
            Vector2 origin, Vector2 targetCenter, float u, Texture2D glowTex, Texture2D whiteTex, float alpha)
        {
            for (int i = 0; i < RoseLaunchMoments.Length; i++)
            {
                float dt = u - RoseLaunchMoments[i];
                if (dt <= 0f || dt >= RoseFlightDur) continue;

                float f = dt / RoseFlightDur;
                Vector2 p0 = origin + new Vector2((i - 1) * 6f, -6f);
                Vector2 p2 = targetCenter;
                float arcLift = 22f + i * 7f;
                Vector2 p1 = Vector2.Lerp(p0, p2, 0.46f) + new Vector2(0f, -arcLift);

                Vector2 pos = QuadBezier(p0, p1, p2, EaseInOutQuad(f));
                float fa = Mathf.Sin(f * Mathf.PI) * alpha;

                DrawSoftCircle(pos, 18f, glowTex, whiteTex,
                    new Color(ColGold.r, ColGold.g, ColGold.b, 0.55f * fa));

                Texture2D roseTex = PixelSpriteFactory.GetEternalRoseTexture(8.5f, i * 0.35f);
                if (roseTex != null)
                {
                    float rs = Mathf.Lerp(14f, 18f, Mathf.Sin(f * Mathf.PI));
                    GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(fa * 1.25f));
                    GUI.DrawTexture(new Rect(pos.x - rs * 0.5f, pos.y - rs * 0.5f, rs, rs), roseTex, ScaleMode.ScaleToFit);
                }
            }
        }

        private static Vector2 DrawRoseCounterCard(
            Rect cardR,
            Texture2D whiteTex,
            Texture2D glowTex,
            int roseCount,
            float popT,
            float flash,
            float u,
            float resetFade,
            float alpha,
            bool touchMode)
        {
            Color border = Color.Lerp(new Color(ColGoldWarm.r, ColGoldWarm.g, ColGoldWarm.b, 0.65f), ColGold, flash * 0.85f);
            border.a = (0.68f + 0.32f * flash) * alpha;
            DrawBorderedBox(cardR, whiteTex, new Color(ColCardBg.r, ColCardBg.g, ColCardBg.b, 0.94f * alpha), border, 1.5f);

            if (flash > 0.02f)
            {
                DrawSoftCircle(cardR.center, (touchMode ? cardR.height : cardR.width) * 0.85f, glowTex, whiteTex,
                    new Color(ColGold.r, ColGold.g, ColGold.b, 0.24f * flash * alpha));
            }

            float roseS = Mathf.Min(32f, cardR.height - 20f);
            Rect roseR = new Rect(cardR.x + 8f, cardR.y + 8f, roseS, roseS);
            HudEternalRosePainter.DrawAnimatedRose(roseR, whiteTex, alpha, popT, true, 0.25f);

            string numTxt = roseCount.ToString();
            float popScale = 1f + Mathf.Sin(Mathf.Clamp01(popT) * Mathf.PI) * 0.16f;
            float numX = roseR.xMax + 8f;
            float numW = Mathf.Max(36f, cardR.xMax - numX - 6f);
            Rect numR = new Rect(numX, cardR.y + 8f, numW, 28f);

            Color numCol = Color.Lerp(ColGoldWarm, ColCream, flash * 0.85f);
            numCol.a = resetFade * alpha;

            if (touchMode)
            {
                // Rebond local sans changer la matrice du HUD ni son découpage.
                numR.y -= (popScale - 1f) * 18f;
                DrawShadowText(numR, numTxt, _counterStyle, numCol, resetFade * alpha);
            }
            else if (_counterStyle != null)
            {
                Matrix4x4 prevM = GUI.matrix;
                GUIUtility.ScaleAroundPivot(new Vector2(popScale, popScale), new Vector2(numR.x + 12f, numR.center.y));
                DrawShadowText(numR, numTxt, _counterStyle, numCol, resetFade * alpha);
                GUI.matrix = prevM;
            }

            if (_floatStyle != null)
            {
                for (int i = 0; i < RoseLaunchMoments.Length; i++)
                {
                    float dt = u - (RoseLaunchMoments[i] + RoseFlightDur);
                    if (dt < 0f || dt > 0.18f) continue;
                    float ft = dt / 0.18f;
                    float fa = (1f - ft * ft) * alpha;
                    float fy = cardR.y + 5f - ft * (touchMode ? 4f : 12f);
                    Rect fr = new Rect(numX - 6f, fy, numW, 15f);
                    Color fc = Color.Lerp(ColCream, ColGold, ft * 0.65f);
                    fc.a = fa;
                    DrawShadowText(fr, "+1", _floatStyle, fc, fa);
                }
            }

            Rect pillR = new Rect(cardR.x + 8f, cardR.yMax - 19f, cardR.width - 16f, 14f);
            GUI.color = new Color(0.24f, 0.14f, 0.08f, 0.88f * alpha);
            GUI.DrawTexture(pillR, whiteTex);
            GUI.color = new Color(ColGold.r, ColGold.g, ColGold.b, 0.50f * alpha);
            GUI.DrawTexture(new Rect(pillR.x, pillR.yMax - 1f, pillR.width, 1f), whiteTex);

            Texture2D crownIc = PixelSpriteFactory.GetUiIcon("crown");
            float textLeft = pillR.x + 4f;
            if (crownIc != null)
            {
                GUI.color = new Color(1f, 0.95f, 0.78f, alpha);
                GUI.DrawTexture(new Rect(pillR.x + 5f, pillR.y + 1.5f, 11f, 11f), crownIc, ScaleMode.ScaleToFit);
                textLeft = pillR.x + 18f;
            }

            if (_badgeStyle != null)
            {
                string tag = CrimsonLoc.Pick("GARDEES +FORT", "KEPT +POWER", "FIJAS +PODER");
                Rect lblR = new Rect(textLeft, pillR.y, Mathf.Max(20f, pillR.xMax - textLeft - 3f), pillR.height);
                DrawShadowText(lblR, tag, _badgeStyle, new Color(ColGold.r, ColGold.g, ColGold.b, alpha), alpha);
            }

            return roseR.center;
        }
    }
}
