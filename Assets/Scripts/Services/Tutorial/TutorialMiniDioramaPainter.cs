using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Mini-dioramas pixel-art animes en temps reel integres au panneau tutoriel :
    /// 1) Vampire + meute complete d'etudiantes sacrifies ensemble a l'Autel -> gerbe de sang -> compteur de Sang.
    /// 2) Ascension & Resurrection n'importe ou (sans Autel) -> Roses Eternelles -> compteur de Roses.
    /// Reutilise 100% des sprites proceduraux du jeu, tourne en Time.unscaledTime et n'utilise aucun emoji.
    /// </summary>
    internal static partial class TutorialMiniDioramaPainter
    {
        private const float SacrificeCycleDur = 5.4f;
        private const float AscensionCycleDur = 5.8f;
        private const double MassSacrificeBloodTotal = 1400.0;

        // Positions relatives des 6 etudiantes en meute derriere le vampire (marche -> rassemblement Autel)
        private static readonly Vector2[] PackWalkOffsets =
        {
            new Vector2(-18f, -5.5f),
            new Vector2(-24f,  4.0f),
            new Vector2(-33f, -4.0f),
            new Vector2(-39f,  5.0f),
            new Vector2(-48f, -3.0f),
            new Vector2(-54f,  3.5f)
        };

        private static readonly Vector2[] PackAltarOffsets =
        {
            new Vector2(-10f, -6.5f),
            new Vector2(  0f, -8.0f),
            new Vector2( 11f, -5.5f),
            new Vector2(-11f,  3.5f),
            new Vector2(  1f,  5.0f),
            new Vector2( 11f,  3.0f)
        };

        private static readonly float[] RoseLaunchMoments = { 0.300f, 0.365f, 0.430f };
        private const float RoseFlightDur = 0.155f;

        private static readonly Color ColStageBg = GameCatalog.Hex("#110818");
        private static readonly Color ColStageMist = GameCatalog.Hex("#241133");
        private static readonly Color ColFloor = GameCatalog.Hex("#1b1126");
        private static readonly Color ColFloorLine = GameCatalog.Hex("#2e1e40");
        private static readonly Color ColCardBg = GameCatalog.Hex("#14091c");
        private static readonly Color ColCrimson = GameCatalog.Hex("#e11d48");
        private static readonly Color ColCrimsonBright = GameCatalog.Hex("#ff4563");
        private static readonly Color ColRosePink = GameCatalog.Hex("#ff8095");
        private static readonly Color ColGold = GameCatalog.Hex("#fde047");
        private static readonly Color ColGoldWarm = GameCatalog.Hex("#f2cc72");
        private static readonly Color ColCream = GameCatalog.Hex("#fff1f2");

        private static GUIStyle _counterStyle;
        private static GUIStyle _floatStyle;
        private static GUIStyle _badgeStyle;

        private static void EnsureStyles(GUIStyle boldRef, GUIStyle smallRef)
        {
            if (_counterStyle == null && boldRef != null)
            {
                _counterStyle = new GUIStyle(boldRef)
                {
                    fontSize = 17,
                    alignment = TextAnchor.MiddleLeft,
                    wordWrap = false,
                    clipping = TextClipping.Overflow,
                    padding = new RectOffset(0, 0, 0, 0),
                    margin = new RectOffset(0, 0, 0, 0)
                };
            }

            if (_floatStyle == null && boldRef != null)
            {
                _floatStyle = new GUIStyle(boldRef)
                {
                    fontSize = 11,
                    alignment = TextAnchor.MiddleCenter,
                    wordWrap = false,
                    clipping = TextClipping.Overflow,
                    padding = new RectOffset(0, 0, 0, 0),
                    margin = new RectOffset(0, 0, 0, 0)
                };
            }

            if (_badgeStyle == null && smallRef != null)
            {
                _badgeStyle = new GUIStyle(smallRef)
                {
                    fontSize = 9,
                    alignment = TextAnchor.MiddleCenter,
                    wordWrap = false,
                    clipping = TextClipping.Clip,
                    padding = new RectOffset(0, 0, 0, 0),
                    margin = new RectOffset(0, 0, 0, 0)
                };
            }
        }

        // =====================================================================
        // 1. MINI-DIORAMA : VAMPIRE + GROUPE DE FILLES -> SACRIFICE DE MASSE -> SANG
        // =====================================================================
        internal static void DrawSacrificeDiorama(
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
            float u = Mathf.Repeat(t / SacrificeCycleDur, 1f);

            float gap = 6f;
            float stageW = Mathf.Round((area.width - gap) * 0.63f);
            float cardW = area.width - gap - stageW;
            Rect stageR = new Rect(area.x, area.y, stageW, area.height);
            Rect cardR = new Rect(stageR.xMax + gap, area.y, cardW, area.height);

            Texture2D glowTex = TutorialInputPromptTextures.GetSoftGlowTex();
            Texture2D ringTex = TutorialInputPromptTextures.GetRingTex();

            // Phases synchronisees du sacrifice de groupe :
            // 0.00 -> 0.42 : Vampire + meute de 6 filles marchent ensemble jusqu'a l'Autel
            // 0.42 -> 0.60 : Grand sacrifice simultane de toutes les filles sur l'Autel
            // 0.48 -> 0.78 : Salve dense de gouttes de sang vers le compteur
            // 0.63 -> 0.82 : Le compteur bondit de 0 -> 1.4K d'un seul grand coup
            float altarFlash = 0f;
            if (u >= 0.40f && u < 0.66f)
            {
                float ft = (u - 0.40f) / 0.26f;
                altarFlash = Mathf.Sin(ft * Mathf.PI);
            }

            double displayBlood = 0.0;
            float bloodPopT = 0f;
            float numFlash = 0f;
            if (u >= 0.63f)
            {
                float surgeT = Mathf.Clamp01((u - 0.63f) / 0.14f);
                displayBlood = MassSacrificeBloodTotal * EaseOutQuad(surgeT);

                float popDt = u - 0.63f;
                if (popDt < 0.19f)
                {
                    float p = 1f - popDt / 0.19f;
                    bloodPopT = p;
                    numFlash = p;
                }
            }

            float loopFade = 1f;
            if (u < 0.05f) loopFade = Mathf.Clamp01(u / 0.05f);
            else if (u > 0.93f) loopFade = Mathf.Clamp01((1f - u) / 0.07f);

            Color prev = GUI.color;

            // --- ZONE GAUCHE : MINI-SCENE PIXEL ART ---
            DrawStageBackdrop(stageR, whiteTex, ColCrimson, 0.45f + 0.42f * altarFlash, alpha);

            Vector2 altarCenter = new Vector2(stageR.xMax - 42f, stageR.yMax - (touchMode ? 28f : 24f));
            float maxRing = touchMode ? InnerDiameter(stageR, altarCenter) : float.PositiveInfinity;
            float altarW = Mathf.Min(touchMode ? maxRing * 0.86f : 56f, stageR.height * 0.82f);
            float altarH = altarW * 0.84f;

            // Halo cramoisi-or sous l'Autel
            DrawSoftCircle(altarCenter, Mathf.Min(maxRing, altarW * (1.28f + 0.55f * altarFlash)), glowTex, whiteTex,
                new Color(
                    Mathf.Lerp(ColCrimsonBright.r, ColGold.r, altarFlash * 0.45f),
                    Mathf.Lerp(ColCrimsonBright.g, ColGold.g, altarFlash * 0.45f),
                    Mathf.Lerp(ColCrimsonBright.b, ColGold.b, altarFlash * 0.45f),
                    (0.22f + 0.52f * altarFlash) * alpha));

            // Base octogonale de l'Autel
            Sprite altarBase = EnvironmentSpriteAtlas.GetAltarBaseSprite();
            if (altarBase != null && altarBase.texture != null)
            {
                GUI.color = new Color(1f, 1f, 1f, alpha);
                GUI.DrawTexture(
                    new Rect(altarCenter.x - altarW * 0.5f, altarCenter.y - altarH * 0.5f, altarW, altarH),
                    altarBase.texture, ScaleMode.ScaleToFit);
            }

            // Pentagramme rituel (s'accelere et brille en or pendant le sacrifice de groupe)
            Sprite altarSigil = EnvironmentSpriteAtlas.GetAltarSigilSprite(true);
            if (altarSigil != null && altarSigil.texture != null)
            {
                float sigS = altarW * (0.86f + 0.14f * altarFlash);
                Color sigCol = Color.Lerp(ColCrimsonBright, ColGold, altarFlash * 0.80f);
                sigCol.a = (0.76f + 0.24f * altarFlash) * alpha;
                Rect sigil = new Rect(altarCenter.x - sigS * 0.5f, altarCenter.y - sigS * 0.5f, sigS, sigS);
                if (touchMode)
                {
                    // Pivot fixe sous la mise à l'échelle et le décalage de la zone sûre.
                    // La lumière suit le sceau à vitesse bornée, sans faire tourner le clip.
                    GUI.color = sigCol;
                    GUI.DrawTexture(sigil, altarSigil.texture, ScaleMode.ScaleToFit);
                    float angle = u * 2f * Mathf.PI;
                    Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (sigS * 0.43f);
                    DrawSoftCircle(altarCenter + offset, 8f, glowTex, whiteTex, sigCol);
                    DrawSoftCircle(altarCenter - offset, 8f, glowTex, whiteTex, sigCol);
                }
                else
                {
                    DrawRotatedTexture(sigil, altarSigil.texture, t * (30f + 75f * altarFlash), sigCol);
                }
            }

            // Double onde de choc synchronisee lors du grand sacrifice de groupe
            if (u >= 0.42f && u < 0.66f && ringTex != null)
            {
                float rt1 = Mathf.Clamp01((u - 0.42f) / 0.18f);
                if (rt1 < 1f)
                {
                    Color c1 = Color.Lerp(ColCream, ColGold, rt1);
                    c1.a = (1f - rt1) * 0.92f * alpha;
                    DrawShockRing(altarCenter, Mathf.Lerp(altarW * 0.45f, Mathf.Min(maxRing, altarW * 1.85f), EaseOutQuad(rt1)), ringTex, c1);
                }

                if (u >= 0.47f)
                {
                    float rt2 = Mathf.Clamp01((u - 0.47f) / 0.19f);
                    Color c2 = Color.Lerp(ColGold, ColCrimsonBright, rt2);
                    c2.a = (1f - rt2) * 0.82f * alpha;
                    DrawShockRing(altarCenter, Mathf.Lerp(altarW * 0.40f, Mathf.Min(maxRing * 0.90f, altarW * 1.65f), EaseOutQuad(rt2)), ringTex, c2);
                }
            }

            // Position du vampire qui mene sa meute jusqu'a l'Autel
            float walkProgress = Mathf.Clamp01(u / 0.40f);
            float vampStartX = stageR.x + 64f;
            float vampAltarX = altarCenter.x - 24f;
            float vampX = Mathf.Lerp(vampStartX, vampAltarX, EaseInOutQuad(walkProgress));
            float vampBaseY = altarCenter.y + 3f;

            // Dessiner le groupe de 6 filles (marche en groupe -> rassemblement -> sacrifice simultane)
            DrawMassSacrificePack(stageR, altarCenter, vampX, vampBaseY, u, t, loopFade, glowTex, whiteTex, alpha);

            // Dessiner notre vampire (apparence actuelle) en tete de meute puis triomphant devant l'Autel
            DrawPackLeaderVampire(
                vampX, vampBaseY, u, t, loopFade, altarFlash,
                vampireAppearance, hasHair, hasEyes, hasFangs, hasCape, hasRose, hasWings, hasKingRegalia,
                glowTex, whiteTex, alpha);

            // --- ZONE DROITE : COMPTEUR DE SANG ANIME ---
            Vector2 bloodIconCenter = DrawBloodCounterCard(
                cardR, whiteTex, glowTex, displayBlood, bloodPopT, numFlash, u, loopFade, alpha, touchMode);

            // --- SALVE DE GOUTTES DE SANG VOLANT ENSEMBLE VERS LE COMPTEUR ---
            DrawMassBloodVolley(altarCenter, bloodIconCenter, u, glowTex, whiteTex, alpha);

            GUI.color = prev;
        }

        private static void DrawPackLeaderVampire(
            float vampX,
            float vampBaseY,
            float u,
            float t,
            float loopFade,
            float altarFlash,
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
            bool isWalking = u < 0.40f;
            bool hasGoldenGothic = appearance.OutfitId == "golden_gothic";
            bool showKingCrown = hasKingRegalia && appearance.ShowCrown;
            int frame = isWalking ? (Mathf.FloorToInt(t * 8.0f) & 3) : (Mathf.FloorToInt(t * 4.0f) & 3);

            Sprite dressed = VampireDressArt.GetPose(appearance, 3, !isWalking, false, t);
            Sprite sp = dressed != null ? dressed : PixelSpriteFactory.GetVampireSprite(
                hasHair, hasEyes, hasFangs, hasCape, hasRose, hasWings, 3, frame, !isWalking,
                showKingCrown, hasKingRegalia, hasGoldenGothic, appearance);
            if (sp == null || sp.texture == null) return;

            float w = 29f;
            float h = 32f;
            float bob = isWalking ? -Mathf.Abs(Mathf.Sin(t * 8.0f)) * 2.0f : Mathf.Sin(t * 4.5f) * 0.7f;
            float vy = vampBaseY - h * (dressed != null ? 0.80f : 0.72f) + bob; // les nouvelles images s'arretent aux pieds

            if (altarFlash > 0.05f)
            {
                DrawSoftCircle(
                    new Vector2(vampX, vy + h * 0.55f),
                    28f + 8f * altarFlash,
                    glowTex, whiteTex,
                    new Color(ColGold.r, ColGold.g, ColGold.b, 0.30f * altarFlash * alpha));
            }

            GUI.color = new Color(1f, 1f, 1f, loopFade * alpha);
            GUI.DrawTexture(new Rect(vampX - w * 0.5f, vy, w, h), sp.texture, ScaleMode.ScaleToFit);
        }

        private static void DrawMassSacrificePack(
            Rect stageR,
            Vector2 altarCenter,
            float vampX,
            float vampBaseY,
            float u,
            float t,
            float loopFade,
            Texture2D glowTex,
            Texture2D whiteTex,
            float alpha)
        {
            GirlArchetype[] types = GameCatalog.GirlTypes;
            if (types == null || types.Length == 0 || u >= 0.62f) return;

            float girlW = 23f;
            float girlH = 25f;

            // Phase 1 : marche en meute derriere le vampire (0.00 -> 0.42), avec convergence finale sur l'Autel (0.30 -> 0.42)
            float gatherT = Mathf.Clamp01((u - 0.30f) / 0.12f);
            float gatherEase = EaseInOutQuad(gatherT);

            // Phase 2 : sacrifice de masse simultane de toutes les 6 filles (0.42 -> 0.60)
            bool sacrificing = u >= 0.42f;
            float sacT = sacrificing ? Mathf.Clamp01((u - 0.42f) / 0.18f) : 0f;

            if (sacrificing)
            {
                // Grand flash central au moment ou tout le groupe s'eleve ensemble
                DrawSoftCircle(
                    altarCenter + new Vector2(0f, -6f - sacT * 8f),
                    Mathf.Lerp(32f, 64f, EaseOutQuad(sacT)),
                    glowTex, whiteTex,
                    new Color(ColCrimsonBright.r, ColCrimsonBright.g, ColCrimsonBright.b, (1f - sacT) * 0.72f * alpha));
            }

            for (int i = 0; i < PackWalkOffsets.Length; i++)
            {
                GirlArchetype arch = types[i % types.Length];
                int variant = (i * 7 + 3) % 36;

                Vector2 walkPos = new Vector2(vampX + PackWalkOffsets[i].x, vampBaseY + PackWalkOffsets[i].y);
                Vector2 altarPos = altarCenter + PackAltarOffsets[i];
                Vector2 pos = Vector2.Lerp(walkPos, altarPos, gatherEase);

                if (pos.x < stageR.x - 10f) continue;
                float edgeFade = Mathf.Clamp01((pos.x - (stageR.x + 2f)) / 14f) * loopFade;

                if (!sacrificing)
                {
                    float bob = -Mathf.Abs(Mathf.Sin(t * 8.2f + i * 1.15f)) * 2.0f;
                    int walkFrame = Mathf.FloorToInt(t * 8.0f + i) & 3;
                    Sprite sp = PixelSpriteFactory.GetGirlSprite(arch, true, 3, walkFrame, variant);
                    if (sp != null && sp.texture != null)
                    {
                        GUI.color = new Color(1f, 1f, 1f, edgeFade * alpha);
                        GUI.DrawTexture(
                            new Rect(pos.x - girlW * 0.5f, pos.y - girlH * 0.68f + bob, girlW, girlH),
                            sp.texture, ScaleMode.ScaleToFit);
                    }
                }
                else
                {
                    // Toutes les filles s'elevent et se dissolvent ENSEMBLE dans un eclat cramoisi-blanc
                    float rise = EaseOutQuad(sacT) * (13f + (i % 3) * 2.5f);
                    float inward = EaseInOutQuad(sacT) * 0.45f;
                    Vector2 drawPos = Vector2.Lerp(altarPos, altarCenter, inward);

                    float scaleX = Mathf.Lerp(1.0f, 0.42f, sacT);
                    float scaleY = Mathf.Lerp(1.0f, 1.32f, sacT);
                    float gw = girlW * scaleX;
                    float gh = girlH * scaleY;

                    Color flashCol = Color.Lerp(ColRosePink, ColCream, sacT);
                    flashCol.a = (1f - sacT * sacT) * alpha;

                    Sprite sp = PixelSpriteFactory.GetGirlSprite(arch, true, 0, 0, variant);
                    if (sp != null && sp.texture != null)
                    {
                        GUI.color = flashCol;
                        GUI.DrawTexture(
                            new Rect(drawPos.x - gw * 0.5f, drawPos.y - girlH * 0.68f - rise, gw, gh),
                            sp.texture, ScaleMode.ScaleToFit);
                    }
                }
            }
        }

        private static void DrawMassBloodVolley(
            Vector2 altarCenter, Vector2 targetCenter, float u, Texture2D glowTex, Texture2D whiteTex, float alpha)
        {
            if (u < 0.47f || u > 0.78f) return;

            Texture2D dropTex = PixelSpriteFactory.GetBloodDropTexture(14f, 0f);
            const int OrbCount = 12;
            const float FlightDur = 0.165f;

            for (int k = 0; k < OrbCount; k++)
            {
                float launchU = 0.475f + (k % 6) * 0.015f + (k / 6) * 0.024f;
                float dt = u - launchU;
                if (dt <= 0f || dt >= FlightDur) continue;

                float f = dt / FlightDur;
                float spreadX = ((k % 5) - 2) * 5.5f;
                float spreadY = ((k % 3) - 1) * 4.0f;
                Vector2 p0 = altarCenter + new Vector2(spreadX, -6f + spreadY);
                Vector2 p2 = targetCenter;
                float arcLift = 16f + (k % 4) * 7.5f;
                Vector2 p1 = Vector2.Lerp(p0, p2, 0.46f) + new Vector2(0f, -arcLift);

                Vector2 pos = QuadBezier(p0, p1, p2, EaseInOutQuad(f));
                float a = Mathf.Sin(f * Mathf.PI) * alpha;

                DrawSoftCircle(pos, (k % 2 == 0 ? 12f : 9f), glowTex, whiteTex,
                    new Color(ColCrimsonBright.r, ColCrimsonBright.g, ColCrimsonBright.b, 0.68f * a));

                if (k % 2 == 0 && dropTex != null)
                {
                    GUI.color = new Color(1f, 0.92f, 0.94f, a);
                    GUI.DrawTexture(new Rect(pos.x - 5.5f, pos.y - 5.5f, 11f, 11f), dropTex, ScaleMode.ScaleToFit);
                }
                else
                {
                    DrawSoftCircle(pos, 5.2f, glowTex, whiteTex,
                        new Color(ColCream.r, ColCream.g, ColCream.b, 0.92f * a));
                }
            }
        }

        private static Vector2 DrawBloodCounterCard(
            Rect cardR,
            Texture2D whiteTex,
            Texture2D glowTex,
            double displayBlood,
            float popT,
            float numFlash,
            float u,
            float resetFade,
            float alpha,
            bool touchMode)
        {
            Color border = Color.Lerp(new Color(ColCrimson.r, ColCrimson.g, ColCrimson.b, 0.65f), ColGold, numFlash * 0.80f);
            border.a = (0.65f + 0.35f * numFlash) * alpha;
            DrawBorderedBox(cardR, whiteTex, new Color(ColCardBg.r, ColCardBg.g, ColCardBg.b, 0.94f * alpha), border, 1.5f);

            if (numFlash > 0.02f)
            {
                DrawSoftCircle(cardR.center, (touchMode ? cardR.height : cardR.width) * 0.90f, glowTex, whiteTex,
                    new Color(ColCrimsonBright.r, ColCrimsonBright.g, ColCrimsonBright.b, 0.28f * numFlash * alpha));
            }

            float dropS = Mathf.Min(32f, cardR.height - 20f);
            Rect dropR = new Rect(cardR.x + 8f, cardR.y + 8f, dropS, dropS);
            HudBloodDropPainter.DrawAnimatedBlood(dropR, whiteTex, alpha, popT, true, numFlash > 0.35f, 0.15f);

            string numTxt = GameCatalog.FormatNumber(displayBlood);
            float popScale = 1f + Mathf.Sin(Mathf.Clamp01(popT) * Mathf.PI) * 0.16f;
            float numX = dropR.xMax + 7f;
            float numW = Mathf.Max(40f, cardR.xMax - numX - 6f);
            Rect numR = new Rect(numX, cardR.y + 8f, numW, 28f);

            Color numCol = Color.Lerp(ColCream, ColGold, numFlash * 0.90f);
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
                GUIUtility.ScaleAroundPivot(new Vector2(popScale, popScale), new Vector2(numR.x + 18f, numR.center.y));
                DrawShadowText(numR, numTxt, _counterStyle, numCol, resetFade * alpha);
                GUI.matrix = prevM;
            }

            // Grand gain flottant "+1.4K" synchronise avec la salve de groupe
            if (_floatStyle != null && u >= 0.63f && u < 0.87f)
            {
                float ft = (u - 0.63f) / 0.24f;
                float fa = (1f - ft * ft) * alpha;
                float fy = cardR.y + 5f - ft * (touchMode ? 4f : 12f);
                Rect fr = new Rect(numX - 4f, fy, numW, 15f);
                Color fc = Color.Lerp(ColGold, ColRosePink, ft * 0.55f);
                fc.a = fa;
                DrawShadowText(fr, "+" + GameCatalog.FormatNumber(MassSacrificeBloodTotal), _floatStyle, fc, fa);
            }

            // Micro-pastille "+50% AUTEL" en bas de la carte
            Rect pillR = new Rect(cardR.x + 8f, cardR.yMax - 19f, cardR.width - 16f, 14f);
            GUI.color = new Color(ColCrimson.r * 0.45f, ColCrimson.g * 0.2f, ColCrimson.b * 0.35f, 0.85f * alpha);
            GUI.DrawTexture(pillR, whiteTex);
            GUI.color = new Color(ColGoldWarm.r, ColGoldWarm.g, ColGoldWarm.b, 0.45f * alpha);
            GUI.DrawTexture(new Rect(pillR.x, pillR.yMax - 1f, pillR.width, 1f), whiteTex);

            if (_badgeStyle != null)
            {
                string tag = "+50%  " + CrimsonLoc.Pick("AUTEL", "ALTAR", "ALTAR");
                DrawShadowText(pillR, tag, _badgeStyle, new Color(ColGoldWarm.r, ColGoldWarm.g, ColGoldWarm.b, alpha), alpha);
            }

            return dropR.center;
        }

        // =====================================================================
        // PRIMITIVES DE RENDU PARTAGEES
        // =====================================================================
        private static void DrawStageBackdrop(Rect r, Texture2D whiteTex, Color accent, float borderAlpha, float alpha)
        {
            DrawBorderedBox(
                r, whiteTex,
                new Color(ColStageBg.r, ColStageBg.g, ColStageBg.b, 0.95f * alpha),
                new Color(accent.r, accent.g, accent.b, borderAlpha * alpha),
                1.2f);

            GUI.color = new Color(ColStageMist.r, ColStageMist.g, ColStageMist.b, 0.45f * alpha);
            GUI.DrawTexture(new Rect(r.x + 1f, r.y + 1f, r.width - 2f, r.height * 0.42f), whiteTex);

            float floorH = Mathf.Min(20f, r.height * 0.34f);
            Rect floorR = new Rect(r.x + 1f, r.yMax - floorH - 1f, r.width - 2f, floorH);
            GUI.color = new Color(ColFloor.r, ColFloor.g, ColFloor.b, 0.92f * alpha);
            GUI.DrawTexture(floorR, whiteTex);

            GUI.color = new Color(ColFloorLine.r, ColFloorLine.g, ColFloorLine.b, 0.65f * alpha);
            GUI.DrawTexture(new Rect(floorR.x, floorR.y, floorR.width, 1f), whiteTex);
        }

        private static void DrawBorderedBox(Rect r, Texture2D whiteTex, Color fill, Color border, float bw)
        {
            GUI.color = fill;
            GUI.DrawTexture(r, whiteTex);
            GUI.color = border;
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, bw), whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.yMax - bw, r.width, bw), whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.y, bw, r.height), whiteTex);
            GUI.DrawTexture(new Rect(r.xMax - bw, r.y, bw, r.height), whiteTex);
        }

        // Un anneau doit rester entier, même lorsque son centre est près du sol.
        private static float InnerDiameter(Rect bounds, Vector2 center)
        {
            float dx = Mathf.Min(center.x - bounds.xMin, bounds.xMax - center.x);
            float dy = Mathf.Min(center.y - bounds.yMin, bounds.yMax - center.y);
            return 2f * Mathf.Max(0f, Mathf.Min(dx, dy) - 2f);
        }

        private static void DrawSoftCircle(Vector2 center, float diameter, Texture2D glowTex, Texture2D whiteTex, Color col)
        {
            if (col.a <= 0.005f || diameter <= 0.5f) return;
            GUI.color = col;
            Texture2D tex = glowTex != null ? glowTex : whiteTex;
            GUI.DrawTexture(new Rect(center.x - diameter * 0.5f, center.y - diameter * 0.5f, diameter, diameter), tex);
        }

        private static void DrawShockRing(Vector2 center, float diameter, Texture2D ringTex, Color col)
        {
            if (ringTex == null || col.a <= 0.005f || diameter <= 0.5f) return;
            GUI.color = col;
            GUI.DrawTexture(new Rect(center.x - diameter * 0.5f, center.y - diameter * 0.5f, diameter, diameter), ringTex);
        }

        private static void DrawRotatedTexture(Rect r, Texture2D tex, float angleDeg, Color col)
        {
            if (tex == null || col.a <= 0.005f) return;
            Matrix4x4 prevM = GUI.matrix;
            Color prevC = GUI.color;
            GUIUtility.RotateAroundPivot(angleDeg, r.center);
            GUI.color = col;
            GUI.DrawTexture(r, tex, ScaleMode.ScaleToFit);
            GUI.matrix = prevM;
            GUI.color = prevC;
        }

        private static void DrawShadowText(Rect r, string text, GUIStyle style, Color col, float alpha)
        {
            if (style == null || string.IsNullOrEmpty(text)) return;
            Color prev = GUI.color;
            GUI.color = new Color(0.03f, 0.01f, 0.05f, 0.88f * alpha);
            GUI.Label(new Rect(r.x + 1f, r.y + 1f, r.width, r.height), text, style);
            GUI.color = col;
            GUI.Label(r, text, style);
            GUI.color = prev;
        }

        private static Vector2 QuadBezier(Vector2 p0, Vector2 p1, Vector2 p2, float t)
        {
            float inv = 1f - t;
            return inv * inv * p0 + 2f * inv * t * p1 + t * t * p2;
        }

        private static float EaseOutQuad(float t)
        {
            t = Mathf.Clamp01(t);
            return 1f - (1f - t) * (1f - t);
        }

        private static float EaseInOutQuad(float t)
        {
            t = Mathf.Clamp01(t);
            return t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) * 0.5f;
        }
    }
}
