using System.Text;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Renders the full-screen illustrated ink-on-parchment storybook strictly in logical UiW x UiH space:
    /// dark leather desk backdrop, centered 16:9 aged parchment stage with double ink borders & corner flourishes,
    /// Ken Burns living artwork, scene-specific procedural ink/light overlays, 0.65s page-turn curl wipe,
    /// flickering candlelight vignette, illuminated manuscript vellum caption ribbon, wax-seal pips,
    /// and interactive Prev / Next / Auto / Skip controls.
    /// </summary>
    public sealed class InkStoryAnimator
    {
        private const float TargetAspect = 16f / 9f;

        private static readonly Color DeskLeather = CatalogColors.Hex("#120b09");
        private static readonly Color DeskGlow = CatalogColors.Hex("#261610");
        private static readonly Color ParchmentBase = CatalogColors.Hex("#ead9b7");
        private static readonly Color ParchmentEdge = CatalogColors.Hex("#c8ae82");
        private static readonly Color InkDark = CatalogColors.Hex("#24150e");
        private static readonly Color InkMid = CatalogColors.Hex("#4d3020");
        private static readonly Color InkCrimson = CatalogColors.Hex("#7c121e");
        private static readonly Color CrimsonWax = CatalogColors.Hex("#991426");
        private static readonly Color CrimsonWaxBright = CatalogColors.Hex("#cf2439");
        private static readonly Color AntiqueGold = CatalogColors.Hex("#c69a4b");
        private static readonly Color AntiqueGoldSoft = CatalogColors.Hex("#e6c782");
        private static readonly Color VellumRibbon = CatalogColors.Hex("#f2e4c7");

        private readonly StoryWatercolorFx _watercolorFx = new StoryWatercolorFx();

        private Texture2D _softGlowTex;
        private Texture2D _horizGradTex;
        private Texture2D _vertGradTex;

        private GUIStyle _titleStyle;
        private GUIStyle _bodyStyle;
        private GUIStyle _pillStyle;
        private GUIStyle _romanStyle;
        private GUIStyle _hintStyle;
        private readonly StringBuilder _revealBuilder = new StringBuilder(256);

        public void Draw(
            InkStoryCinematic state, float uiW, float uiH, Texture2D whiteTex,
            Font displayFont, Font bodyBoldFont, Font bodyFont, bool usingGamepad)
        {
            if (state == null || whiteTex == null) return;
            EnsureProceduralTextures();

            Color prevColor = GUI.color;
            Rect stage = ComputeStageRect(uiW, uiH);
            float scale = Mathf.Clamp(stage.height / 720f, 0.52f, 1.45f);
            EnsureStyles(scale, displayFont, bodyBoldFont, bodyFont);

            // 1. Dark leather desk backdrop with warm flickering candle pool
            GUI.color = DeskLeather;
            GUI.DrawTexture(new Rect(0f, 0f, uiW, uiH), whiteTex);
            if (_softGlowTex != null)
            {
                float flicker = 0.88f + 0.08f * Mathf.Sin(state.TotalElapsed * 4.9f) + 0.04f * Mathf.Sin(state.TotalElapsed * 11.7f);
                GUI.color = new Color(DeskGlow.r, DeskGlow.g, DeskGlow.b, 0.72f * flicker);
                GUI.DrawTexture(new Rect(stage.x - stage.width * 0.14f, stage.y - stage.height * 0.14f, stage.width * 1.28f, stage.height * 1.28f), _softGlowTex);
            }

            // 2. Parchment drop shadow, aged parchment sheet & edge patina
            float shadowPad = 12f * scale;
            GUI.color = new Color(0.03f, 0.01f, 0.01f, 0.65f);
            GUI.DrawTexture(new Rect(stage.x - shadowPad * 0.4f, stage.y + shadowPad * 0.55f, stage.width + shadowPad * 0.8f, stage.height + shadowPad * 0.55f), whiteTex);
            GUI.color = ParchmentBase;
            GUI.DrawTexture(stage, whiteTex);
            DrawEdgeGradients(stage, 16f * scale, new Color(ParchmentEdge.r, ParchmentEdge.g, ParchmentEdge.b, 0.45f));

            // 3. Inner artwork viewport inside double ink borders
            float framePad = Mathf.Round(14f * scale);
            Rect artRect = new Rect(
                stage.x + framePad, stage.y + framePad,
                Mathf.Max(32f, stage.width - framePad * 2f),
                Mathf.Max(32f, stage.height - framePad * 2f));

            // 4. Ken Burns living illustration, 0.65s page-turn curl & scene-specific FX
            DrawIllustrationWithTransition(state, artRect, whiteTex, scale);

            // 5. Flickering candlelight vignette & double ink border with corner flourishes
            float candleFlicker = 0.86f + 0.08f * Mathf.Sin(state.TotalElapsed * 5.7f) + 0.06f * Mathf.Sin(state.TotalElapsed * 13.1f + 1.3f);
            DrawEdgeGradients(artRect, 48f * scale, new Color(0.16f, 0.08f, 0.04f, 0.36f * candleFlicker));
            DrawDoubleInkBorder(stage, artRect, whiteTex, scale);

            // 6. Top header medallion + Auto / Skip pills
            DrawHeaderStrip(state, artRect, whiteTex, scale, usingGamepad, out Rect autoRect, out Rect skipRect);

            // 7. Bottom illuminated manuscript vellum ribbon + wax-seal pips + Prev / Next
            DrawCaptionAndFooter(state, artRect, whiteTex, scale, usingGamepad, out Rect ribbonRect, out Rect prevRect, out Rect nextRect);

            // 8. Click on artwork / caption advances or finishes text reveal
            HandleCanvasClick(state, artRect, autoRect, skipRect, ribbonRect, prevRect, nextRect);

            // 9. Smooth fade-in / fade-out overlay
            float fadeAlpha = state.FadeOverlayAlpha;
            if (fadeAlpha > 0.004f)
            {
                GUI.color = new Color(DeskLeather.r, DeskLeather.g, DeskLeather.b, fadeAlpha);
                GUI.DrawTexture(new Rect(0f, 0f, uiW, uiH), whiteTex);
            }

            GUI.color = prevColor;
        }

        private void DrawIllustrationWithTransition(InkStoryCinematic state, Rect artRect, Texture2D whiteTex, float scale)
        {
            if (!state.IsTurning || state.OutgoingPageIndex < 0)
            {
                DrawSinglePageClipped(
                    artRect,
                    state.PageIndex,
                    state.PageElapsed,
                    state.PaintElapsed,
                    state.TotalElapsed,
                    1f,
                    false,
                    whiteTex,
                    scale,
                    artRect);
                return;
            }

            float u = SmoothStep(state.TurnProgress);
            bool forward = state.TurnDirection >= 0;
            float curlX = forward ? Mathf.Lerp(artRect.width, 0f, u) : Mathf.Lerp(0f, artRect.width, u);

            // Incoming page revealed beneath the turning sheet with soft sepia lift
            DrawSinglePageClipped(
                artRect,
                state.PageIndex,
                state.PageElapsed,
                state.PaintElapsed,
                state.TotalElapsed,
                Mathf.Lerp(0.84f, 1.0f, u),
                false,
                whiteTex,
                scale,
                artRect);

            // Outgoing page clipped to remaining un-turned portion (stays fully painted during curl)
            Rect outClip = forward
                ? new Rect(artRect.x, artRect.y, Mathf.Max(0f, curlX), artRect.height)
                : new Rect(artRect.x + curlX, artRect.y, Mathf.Max(0f, artRect.width - curlX), artRect.height);
            if (outClip.width > 1.5f)
            {
                DrawSinglePageClipped(
                    outClip,
                    state.OutgoingPageIndex,
                    state.OutgoingPageElapsed,
                    state.OutgoingPaintElapsed,
                    state.TotalElapsed,
                    Mathf.Lerp(1.0f, 0.86f, u),
                    true,
                    whiteTex,
                    scale,
                    artRect);
            }

            // Sweeping parchment curl shadow + warm highlight edge
            float wave = Mathf.Sin(u * Mathf.PI);
            float foldW = Mathf.Clamp(artRect.width * 0.11f, 34f, 115f) * wave;
            if (foldW <= 1f) return;

            GUI.BeginGroup(artRect);
            try
            {
                if (_horizGradTex != null)
                {
                    float shadowW = foldW * 1.15f;
                    Rect shadowRect = forward ? new Rect(curlX, 0f, shadowW, artRect.height) : new Rect(curlX - shadowW, 0f, shadowW, artRect.height);
                    GUI.color = new Color(0.10f, 0.05f, 0.03f, 0.56f * wave);
                    if (forward) GUI.DrawTexture(shadowRect, _horizGradTex);
                    else GUI.DrawTextureWithTexCoords(shadowRect, _horizGradTex, new Rect(1f, 0f, -1f, 1f));
                }

                float lipW = foldW * 0.42f;
                Rect lipRect = forward ? new Rect(curlX - lipW, 0f, lipW, artRect.height) : new Rect(curlX, 0f, lipW, artRect.height);
                GUI.color = new Color(0.96f, 0.90f, 0.76f, 0.62f * wave);
                if (_horizGradTex != null)
                {
                    if (forward) GUI.DrawTextureWithTexCoords(lipRect, _horizGradTex, new Rect(1f, 0f, -1f, 1f));
                    else GUI.DrawTexture(lipRect, _horizGradTex);
                }
                else GUI.DrawTexture(lipRect, whiteTex);

                GUI.color = new Color(InkMid.r, InkMid.g, InkMid.b, 0.55f * wave);
                GUI.DrawTexture(new Rect(curlX - 1f, 0f, 2f, artRect.height), whiteTex);
            }
            finally { GUI.EndGroup(); }
        }

        private void DrawSinglePageClipped(
            Rect clipRect,
            int pageIndex,
            float pageElapsed,
            float paintElapsed,
            float globalTime,
            float brightness,
            bool isOutgoing,
            Texture2D whiteTex,
            float scale,
            Rect fullArtRect)
        {
            if (clipRect.width <= 1f || clipRect.height <= 1f) return;

            StoryPageDef def = StoryPageCatalog.GetPage(pageIndex);
            Texture2D tex = StoryPageCatalog.GetPageTexture(pageIndex);
            float kbT = SmoothStep(Mathf.Clamp01(pageElapsed / Mathf.Max(4f, def.AutoDurationSec)));
            float zoom = Mathf.Lerp(def.StartZoom, def.EndZoom, kbT);
            Vector2 pan = Vector2.Lerp(def.StartPan, def.EndPan, kbT);
            float offX = fullArtRect.x - clipRect.x;
            float offY = fullArtRect.y - clipRect.y;

            float sketchProgress = InkStoryCinematic.ComputeSketchProgress(paintElapsed);
            float washProgress = InkStoryCinematic.ComputeWashProgress(paintElapsed);
            float paintCompleteBlend = SmoothStep(washProgress);

            GUI.BeginGroup(clipRect);
            try
            {
                if (tex != null)
                {
                    float imgAspect = (float)tex.width / Mathf.Max(1, tex.height);
                    float viewAspect = fullArtRect.width / Mathf.Max(1f, fullArtRect.height);
                    float baseW = viewAspect >= imgAspect ? fullArtRect.width : fullArtRect.height * imgAspect;
                    float baseH = viewAspect >= imgAspect ? baseW / imgAspect : fullArtRect.height;

                    float drawW = baseW * zoom;
                    float drawH = baseH * zoom;
                    float slackX = Mathf.Max(0f, (drawW - fullArtRect.width) * 0.5f);
                    float slackY = Mathf.Max(0f, (drawH - fullArtRect.height) * 0.5f);
                    float drawX = offX + (fullArtRect.width - drawW) * 0.5f + Mathf.Clamp(pan.x, -1f, 1f) * slackX;
                    float drawY = offY + (fullArtRect.height - drawH) * 0.5f + Mathf.Clamp(pan.y, -1f, 1f) * slackY;
                    Rect drawRect = new Rect(drawX, drawY, drawW, drawH);

                    _watercolorFx.DrawLiveIllustratedPage(
                        drawRect,
                        tex,
                        def.FxKind,
                        sketchProgress,
                        washProgress,
                        globalTime,
                        brightness,
                        isOutgoing,
                        whiteTex);

                    _watercolorFx.DrawLivePaintingOverlay(
                        drawRect,
                        def.FxKind,
                        sketchProgress,
                        washProgress,
                        globalTime,
                        brightness,
                        _softGlowTex,
                        whiteTex,
                        scale);
                }
                else
                {
                    DrawMissingPageFallback(offX, offY, fullArtRect.width, fullArtRect.height, def, whiteTex, brightness);
                }

                _watercolorFx.DrawKineticSceneFx(
                    def.FxKind,
                    offX,
                    offY,
                    fullArtRect.width,
                    fullArtRect.height,
                    pageElapsed,
                    globalTime,
                    paintCompleteBlend,
                    brightness,
                    _softGlowTex,
                    whiteTex,
                    scale);
            }
            finally { GUI.EndGroup(); }
        }

        private void DrawMissingPageFallback(float ox, float oy, float w, float h, StoryPageDef def, Texture2D whiteTex, float brightness)
        {
            GUI.color = new Color(ParchmentBase.r * brightness, ParchmentBase.g * brightness, ParchmentBase.b * brightness, 1f);
            GUI.DrawTexture(new Rect(ox, oy, w, h), whiteTex);
            GUI.color = new Color(InkMid.r, InkMid.g, InkMid.b, 0.14f);
            for (int i = 1; i < 6; i++)
                GUI.DrawTexture(new Rect(ox + w * 0.12f, oy + h * (0.14f * i), w * 0.76f, 1f), whiteTex);
            if (_romanStyle != null)
            {
                GUI.color = new Color(InkCrimson.r, InkCrimson.g, InkCrimson.b, 0.28f);
                GUI.Label(new Rect(ox, oy + h * 0.24f, w, h * 0.26f), def.RomanNumeral, _romanStyle);
            }
        }

        private void DrawCenteredGlow(float cx, float cy, float radius, Color c)
        {
            GUI.color = c;
            GUI.DrawTexture(new Rect(cx - radius, cy - radius, radius * 2f, radius * 2f), _softGlowTex);
        }

        private void DrawEdgeGradients(Rect r, float edge, Color tint)
        {
            if (_vertGradTex != null)
            {
                GUI.color = tint;
                GUI.DrawTexture(new Rect(r.x, r.y, r.width, edge), _vertGradTex);
                GUI.DrawTextureWithTexCoords(new Rect(r.x, r.yMax - edge, r.width, edge), _vertGradTex, new Rect(0f, 1f, 1f, -1f));
            }
            if (_horizGradTex != null)
            {
                GUI.color = tint;
                GUI.DrawTexture(new Rect(r.x, r.y, edge, r.height), _horizGradTex);
                GUI.DrawTextureWithTexCoords(new Rect(r.xMax - edge, r.y, edge, r.height), _horizGradTex, new Rect(1f, 0f, -1f, 1f));
            }
        }

        private void DrawDoubleInkBorder(Rect stage, Rect artRect, Texture2D whiteTex, float scale)
        {
            DrawRectOutline(new Rect(stage.x + 5f * scale, stage.y + 5f * scale, stage.width - 10f * scale, stage.height - 10f * scale), Mathf.Max(1.5f, 2.2f * scale), InkDark, whiteTex);
            DrawRectOutline(artRect, Mathf.Max(1f, 1.3f * scale), InkMid, whiteTex);

            float fLen = 18f * scale;
            float fPad = 8f * scale;
            DrawCornerFlourish(stage.x + fPad, stage.y + fPad, 1f, 1f, fLen, whiteTex, scale);
            DrawCornerFlourish(stage.xMax - fPad, stage.y + fPad, -1f, 1f, fLen, whiteTex, scale);
            DrawCornerFlourish(stage.x + fPad, stage.yMax - fPad, 1f, -1f, fLen, whiteTex, scale);
            DrawCornerFlourish(stage.xMax - fPad, stage.yMax - fPad, -1f, -1f, fLen, whiteTex, scale);
        }

        private static void DrawCornerFlourish(float cx, float cy, float dx, float dy, float len, Texture2D whiteTex, float scale)
        {
            float t = Mathf.Max(1.5f, 2f * scale);
            GUI.color = InkCrimson;
            GUI.DrawTexture(new Rect(dx > 0 ? cx : cx - len, cy - t * 0.5f, len, t), whiteTex);
            GUI.DrawTexture(new Rect(cx - t * 0.5f, dy > 0 ? cy : cy - len, t, len), whiteTex);
            float dot = 4.5f * scale;
            GUI.color = AntiqueGold;
            GUI.DrawTexture(new Rect(cx + dx * (dot * 0.9f) - dot * 0.5f, cy + dy * (dot * 0.9f) - dot * 0.5f, dot, dot), whiteTex);
        }

        private void DrawHeaderStrip(
            InkStoryCinematic state, Rect artRect, Texture2D whiteTex, float scale,
            bool usingGamepad, out Rect autoRect, out Rect skipRect)
        {
            StoryPageDef def = StoryPageCatalog.GetPage(state.PageIndex);
            float pad = 12f * scale;
            float pillH = 28f * scale;

            // Top-left Roman numeral badge
            Rect badgeRect = new Rect(artRect.x + pad, artRect.y + pad, 92f * scale, pillH);
            GUI.color = new Color(VellumRibbon.r, VellumRibbon.g, VellumRibbon.b, 0.86f);
            GUI.DrawTexture(badgeRect, whiteTex);
            DrawRectOutline(badgeRect, 1.2f, InkMid, whiteTex);
            GUI.color = InkCrimson;
            GUI.Label(badgeRect, def.RomanNumeral + "  -  " + (state.PageIndex + 1) + "/" + StoryPageCatalog.PageCount, _pillStyle);

            // Top-right Skip & Auto pills
            string skipKey = usingGamepad ? CrimsonGamepadLabels.CancelShort() : CrimsonLoc.Pick("ECHAP", "ESC", "ESC");
            string skipLabel = CrimsonLoc.Pick("PASSER", "SKIP", "OMITIR") + " [" + skipKey + "]";
            float skipW = 136f * scale;
            skipRect = new Rect(artRect.xMax - pad - skipW, artRect.y + pad, skipW, pillH);

            string autoState = state.AutoPlay
                ? CrimsonLoc.Pick("AUTO: OUI", "AUTO: ON", "AUTO: SI")
                : CrimsonLoc.Pick("AUTO: NON", "AUTO: OFF", "AUTO: NO");
            string autoLabel = usingGamepad ? autoState : autoState + " [TAB]";
            float autoW = (usingGamepad ? 104f : 148f) * scale;
            autoRect = new Rect(skipRect.x - 8f * scale - autoW, artRect.y + pad, autoW, pillH);

            if (DrawParchmentPillButton(autoRect, autoLabel, state.AutoPlay, false, whiteTex)) state.ToggleAuto();
            if (DrawParchmentPillButton(skipRect, skipLabel, false, true, whiteTex)) state.Skip();
        }

        private void DrawCaptionAndFooter(
            InkStoryCinematic state, Rect artRect, Texture2D whiteTex, float scale, bool usingGamepad,
            out Rect ribbonRect, out Rect prevRect, out Rect nextRect)
        {
            StoryPageDef def = StoryPageCatalog.GetPage(state.PageIndex);
            float ribbonH = Mathf.Clamp(artRect.height * 0.265f, 134f * scale, 198f * scale);
            ribbonRect = new Rect(artRect.x, artRect.yMax - ribbonH, artRect.width, ribbonH);

            float featherH = 26f * scale;
            if (_vertGradTex != null)
            {
                GUI.color = new Color(VellumRibbon.r, VellumRibbon.g, VellumRibbon.b, 0.88f);
                GUI.DrawTextureWithTexCoords(new Rect(ribbonRect.x, ribbonRect.y - featherH, ribbonRect.width, featherH), _vertGradTex, new Rect(0f, 1f, 1f, -1f));
            }

            GUI.color = new Color(VellumRibbon.r, VellumRibbon.g, VellumRibbon.b, 0.92f);
            GUI.DrawTexture(ribbonRect, whiteTex);
            GUI.color = InkCrimson;
            GUI.DrawTexture(new Rect(ribbonRect.x, ribbonRect.y, ribbonRect.width, Mathf.Max(1.5f, 2f * scale)), whiteTex);
            GUI.color = AntiqueGold;
            GUI.DrawTexture(new Rect(ribbonRect.x + 14f * scale, ribbonRect.y + 4f * scale, ribbonRect.width - 28f * scale, 1f), whiteTex);

            if (state.AutoPlay && state.AutoAdvanceProgress > 0.005f)
            {
                GUI.color = new Color(CrimsonWaxBright.r, CrimsonWaxBright.g, CrimsonWaxBright.b, 0.72f);
                GUI.DrawTexture(new Rect(ribbonRect.x, ribbonRect.y, ribbonRect.width * state.AutoAdvanceProgress, Mathf.Max(2f, 2.5f * scale)), whiteTex);
            }

            float padX = 24f * scale;
            float contentX = ribbonRect.x + padX + 10f * scale;
            float contentW = ribbonRect.width - padX * 2f - 10f * scale;
            float titleY = ribbonRect.y + 10f * scale;
            float titleH = 30f * scale;

            GUI.color = InkCrimson;
            GUI.DrawTexture(new Rect(ribbonRect.x + padX, titleY + 3f * scale, 3.5f * scale, ribbonH - 54f * scale), whiteTex);

            string title = def.RomanNumeral + ".  " + def.GetTitle();
            GUI.color = new Color(1f, 0.97f, 0.88f, 0.7f);
            GUI.Label(new Rect(contentX + 1f, titleY + 1f, contentW, titleH), title, _titleStyle);
            GUI.color = InkCrimson;
            GUI.Label(new Rect(contentX, titleY, contentW, titleH), title, _titleStyle);

            float bodyY = titleY + titleH + 2f * scale;
            float footerH = 36f * scale;
            float bodyH = Mathf.Max(34f * scale, ribbonRect.yMax - footerH - bodyY - 4f * scale);
            GUI.color = InkDark;
            GUI.Label(new Rect(contentX, bodyY, contentW, bodyH), BuildInkRevealRichText(def.GetCaption(), state.TextRevealProgress), _bodyStyle);

            float footerY = ribbonRect.yMax - footerH - 4f * scale;
            float btnH = 29f * scale;

            string prevKey = usingGamepad ? CrimsonGamepadLabels.LeftBumper() : "<-";
            string prevLabel = "< " + CrimsonLoc.Pick("PREC.", "PREV", "ANT.") + " [" + prevKey + "]";
            prevRect = new Rect(ribbonRect.x + padX, footerY, 132f * scale, btnH);
            if (DrawParchmentNavButton(prevRect, prevLabel, state.PageIndex > 0, false, whiteTex)) state.PrevPage();

            bool isLast = state.PageIndex >= StoryPageCatalog.PageCount - 1;
            string nextKey = usingGamepad ? CrimsonGamepadLabels.Confirm() : CrimsonLoc.Pick("ESPACE", "SPACE", "ESPACIO");
            string nextWord = !isLast
                ? CrimsonLoc.Pick("SUIVANT >", "NEXT >", "SIGUIENTE >")
                : (state.ReturnToPause ? CrimsonLoc.Pick("TERMINER", "FINISH", "CERRAR") : CrimsonLoc.Pick("COMMENCER", "BEGIN", "COMENZAR"));
            float nextW = 196f * scale;
            nextRect = new Rect(ribbonRect.xMax - padX - nextW, footerY, nextW, btnH);
            if (DrawParchmentNavButton(nextRect, nextWord + " [" + nextKey + "]", true, true, whiteTex)) state.NextOrReveal();

            DrawWaxSealPips(state, ribbonRect.x + ribbonRect.width * 0.5f, footerY + btnH * 0.5f, whiteTex, scale);
        }

        private void DrawWaxSealPips(InkStoryCinematic state, float centerX, float centerY, Texture2D whiteTex, float scale)
        {
            int count = StoryPageCatalog.PageCount;
            float spacing = 28f * scale;
            float startX = centerX - (count - 1) * spacing * 0.5f;
            Event ev = Event.current;

            for (int i = 0; i < count; i++)
            {
                bool active = i == state.PageIndex;
                bool visited = i < state.PageIndex;
                float px = startX + i * spacing;
                float size = (active ? 15f : 11f) * scale;
                Rect hitRect = new Rect(px - 12f * scale, centerY - 12f * scale, 24f * scale, 24f * scale);
                bool hovered = ev != null && hitRect.Contains(ev.mousePosition);

                if (active && _softGlowTex != null)
                    DrawCenteredGlow(px, centerY, 12f * scale, new Color(CrimsonWaxBright.r, CrimsonWaxBright.g, CrimsonWaxBright.b, 0.42f));

                if (i < count - 1)
                {
                    GUI.color = i < state.PageIndex
                        ? new Color(InkCrimson.r, InkCrimson.g, InkCrimson.b, 0.55f)
                        : new Color(InkMid.r, InkMid.g, InkMid.b, 0.25f);
                    GUI.DrawTexture(new Rect(px + size * 0.5f, centerY - 0.75f, spacing - size, 1.5f), whiteTex);
                }

                Rect pipRect = new Rect(px - size * 0.5f, centerY - size * 0.5f, size, size);
                GUI.color = active ? CrimsonWaxBright
                    : (visited ? (hovered ? CrimsonWaxBright : CrimsonWax)
                    : (hovered ? InkMid : new Color(InkMid.r, InkMid.g, InkMid.b, 0.34f)));
                GUI.DrawTexture(pipRect, whiteTex);
                DrawRectOutline(pipRect, active ? 1.5f : 1f, active ? AntiqueGoldSoft : InkDark, whiteTex);

                if (ev != null && ev.type == EventType.MouseDown && ev.button == 0 && hovered)
                {
                    state.JumpToPage(i);
                    ev.Use();
                }
            }
        }

        private bool DrawParchmentPillButton(Rect rect, string label, bool active, bool crimsonAccent, Texture2D whiteTex)
        {
            Event ev = Event.current;
            bool hovered = ev != null && rect.Contains(ev.mousePosition);

            GUI.color = active
                ? (hovered ? new Color(0.60f, 0.14f, 0.20f, 0.94f) : new Color(0.50f, 0.10f, 0.16f, 0.90f))
                : (crimsonAccent && hovered
                    ? new Color(0.54f, 0.12f, 0.18f, 0.92f)
                    : (hovered ? new Color(0.96f, 0.90f, 0.76f, 0.95f) : new Color(VellumRibbon.r, VellumRibbon.g, VellumRibbon.b, 0.84f)));
            GUI.DrawTexture(rect, whiteTex);
            DrawRectOutline(rect, 1.2f, active ? AntiqueGold : (hovered ? InkCrimson : InkMid), whiteTex);
            GUI.color = (active || (crimsonAccent && hovered)) ? new Color(0.98f, 0.93f, 0.84f, 1f) : InkDark;
            GUI.Label(rect, label, _pillStyle);

            if (ev != null && ev.type == EventType.MouseDown && ev.button == 0 && hovered)
            {
                ev.Use();
                return true;
            }
            return false;
        }

        private bool DrawParchmentNavButton(Rect rect, string label, bool enabled, bool primaryCrimson, Texture2D whiteTex)
        {
            Event ev = Event.current;
            bool hovered = enabled && ev != null && rect.Contains(ev.mousePosition);

            if (!enabled)
            {
                GUI.color = new Color(ParchmentEdge.r, ParchmentEdge.g, ParchmentEdge.b, 0.42f);
                GUI.DrawTexture(rect, whiteTex);
                DrawRectOutline(rect, 1f, new Color(InkMid.r, InkMid.g, InkMid.b, 0.35f), whiteTex);
                GUI.color = new Color(InkMid.r, InkMid.g, InkMid.b, 0.45f);
                GUI.Label(rect, label, _hintStyle);
                return false;
            }

            GUI.color = primaryCrimson
                ? (hovered ? CrimsonWaxBright : CrimsonWax)
                : (hovered ? new Color(0.96f, 0.90f, 0.78f, 0.96f) : new Color(ParchmentBase.r, ParchmentBase.g, ParchmentBase.b, 0.88f));
            GUI.DrawTexture(rect, whiteTex);
            DrawRectOutline(rect, primaryCrimson ? 1.5f : 1.2f, primaryCrimson ? (hovered ? AntiqueGoldSoft : AntiqueGold) : (hovered ? InkCrimson : InkMid), whiteTex);
            GUI.color = primaryCrimson ? new Color(0.99f, 0.95f, 0.86f, 1f) : InkDark;
            GUI.Label(rect, label, _hintStyle);

            if (ev != null && ev.type == EventType.MouseDown && ev.button == 0 && hovered)
            {
                ev.Use();
                return true;
            }
            return false;
        }

        private static void HandleCanvasClick(
            InkStoryCinematic state, Rect artRect, Rect autoRect, Rect skipRect,
            Rect footerPanelRect, Rect prevRect, Rect nextRect)
        {
            Event ev = Event.current;
            if (ev == null || ev.type != EventType.MouseDown || ev.button != 0) return;

            Vector2 pos = ev.mousePosition;
            if (autoRect.Contains(pos) || skipRect.Contains(pos) || prevRect.Contains(pos) || nextRect.Contains(pos))
                return;

            if (artRect.Contains(pos) || footerPanelRect.Contains(pos))
            {
                state.NextOrReveal();
                ev.Use();
            }
        }

        private string BuildInkRevealRichText(string fullText, float progress)
        {
            if (string.IsNullOrEmpty(fullText) || progress >= 0.995f) return fullText ?? string.Empty;

            int len = fullText.Length;
            int visible = Mathf.Clamp(Mathf.FloorToInt(progress * (len + 4)), 0, len);
            _revealBuilder.Length = 0;
            if (visible > 0) _revealBuilder.Append(fullText, 0, visible);

            // Use white + alpha tags so multiplying by GUI.color (InkDark) preserves exact sepia hue
            int featherEnd = Mathf.Min(len, visible + 3);
            string[] alphas = { "bb", "70", "30" };
            for (int i = visible; i < featherEnd; i++)
            {
                _revealBuilder.Append("<color=#ffffff");
                _revealBuilder.Append(alphas[i - visible]);
                _revealBuilder.Append('>');
                _revealBuilder.Append(fullText[i]);
                _revealBuilder.Append("</color>");
            }

            if (featherEnd < len)
            {
                _revealBuilder.Append("<color=#ffffff00>");
                _revealBuilder.Append(fullText, featherEnd, len - featherEnd);
                _revealBuilder.Append("</color>");
            }
            return _revealBuilder.ToString();
        }

        private void EnsureStyles(float scale, Font displayFont, Font bodyBoldFont, Font bodyFont)
        {
            GUIStyle baseLabel = GUI.skin != null ? GUI.skin.label : GUIStyle.none;
            Font fallback = baseLabel != null ? baseLabel.font : null;
            Font disp = displayFont ?? bodyBoldFont ?? fallback;
            Font bold = bodyBoldFont ?? displayFont ?? fallback;
            Font body = bodyFont ?? bodyBoldFont ?? fallback;

            EnsureLabelStyle(ref _titleStyle, baseLabel, disp, disp != null ? FontStyle.Normal : FontStyle.Bold, Mathf.Clamp(Mathf.RoundToInt(23f * scale), 14, 34), TextAnchor.MiddleLeft, false, false);
            EnsureLabelStyle(ref _bodyStyle, baseLabel, body, FontStyle.Normal, Mathf.Clamp(Mathf.RoundToInt(17f * scale), 12, 26), TextAnchor.UpperLeft, true, true);
            EnsureLabelStyle(ref _pillStyle, baseLabel, bold, bold != null ? FontStyle.Normal : FontStyle.Bold, Mathf.Clamp(Mathf.RoundToInt(12.5f * scale), 10, 18), TextAnchor.MiddleCenter, false, false);
            EnsureLabelStyle(ref _hintStyle, baseLabel, bold, bold != null ? FontStyle.Normal : FontStyle.Bold, Mathf.Clamp(Mathf.RoundToInt(13f * scale), 10, 19), TextAnchor.MiddleCenter, false, false);
            EnsureLabelStyle(ref _romanStyle, baseLabel, disp, disp != null ? FontStyle.Normal : FontStyle.Bold, Mathf.Clamp(Mathf.RoundToInt(74f * scale), 36, 110), TextAnchor.MiddleCenter, false, false);
        }

        private static void EnsureLabelStyle(
            ref GUIStyle style, GUIStyle baseLabel, Font font, FontStyle fontStyle,
            int fontSize, TextAnchor align, bool wrap, bool rich)
        {
            if (style == null)
            {
                style = new GUIStyle(baseLabel)
                {
                    alignment = align,
                    wordWrap = wrap,
                    richText = rich,
                    clipping = wrap ? TextClipping.Overflow : TextClipping.Clip
                };
                style.normal.textColor = Color.white;
            }
            style.font = font;
            style.fontStyle = fontStyle;
            style.fontSize = fontSize;
        }

        private void EnsureProceduralTextures()
        {
            if (_softGlowTex == null)
            {
                const int s = 64;
                _softGlowTex = MakeSmoothTex(s, s);
                float half = (s - 1) * 0.5f;
                for (int y = 0; y < s; y++)
                    for (int x = 0; x < s; x++)
                    {
                        float d = Mathf.Sqrt(((x - half) / half) * ((x - half) / half) + ((y - half) / half) * ((y - half) / half));
                        float a = SmoothStep(1f - d);
                        _softGlowTex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                _softGlowTex.Apply();
            }

            if (_horizGradTex == null)
            {
                const int w = 64;
                _horizGradTex = MakeSmoothTex(w, 2);
                for (int x = 0; x < w; x++)
                {
                    float t = 1f - (float)x / (w - 1);
                    Color c = new Color(1f, 1f, 1f, t * t);
                    _horizGradTex.SetPixel(x, 0, c);
                    _horizGradTex.SetPixel(x, 1, c);
                }
                _horizGradTex.Apply();
            }

            if (_vertGradTex == null)
            {
                const int h = 64;
                _vertGradTex = MakeSmoothTex(2, h);
                for (int y = 0; y < h; y++)
                {
                    float t = (float)y / (h - 1);
                    Color c = new Color(1f, 1f, 1f, t * t);
                    _vertGradTex.SetPixel(0, y, c);
                    _vertGradTex.SetPixel(1, y, c);
                }
                _vertGradTex.Apply();
            }
        }

        private static Texture2D MakeSmoothTex(int w, int h)
        {
            return new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
        }

        private static Rect ComputeStageRect(float uiW, float uiH)
        {
            if (uiW <= 1f || uiH <= 1f) return new Rect(0f, 0f, Mathf.Max(1f, uiW), Mathf.Max(1f, uiH));
            float maxW = uiW * 0.955f;
            float maxH = uiH * 0.945f;
            float w = maxW;
            float h = w / TargetAspect;
            if (h > maxH) { h = maxH; w = h * TargetAspect; }
            return new Rect((uiW - w) * 0.5f, (uiH - h) * 0.5f, w, h);
        }

        private static void DrawRectOutline(Rect r, float thickness, Color c, Texture2D whiteTex)
        {
            GUI.color = c;
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, thickness), whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.yMax - thickness, r.width, thickness), whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.y, thickness, r.height), whiteTex);
            GUI.DrawTexture(new Rect(r.xMax - thickness, r.y, thickness, r.height), whiteTex);
        }

        private static float SmoothStep(float t)
        {
            float c = Mathf.Clamp01(t);
            return c * c * (3f - 2f * c);
        }
    }
}
