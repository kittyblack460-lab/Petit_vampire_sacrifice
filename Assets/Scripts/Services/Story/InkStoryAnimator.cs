using System.Text;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Renders the full-screen illustrated ink-on-parchment storybook strictly in logical UiW x UiH space:
    /// edge-to-edge 100% fullscreen antique parchment folio with double ink borders & corner flourishes,
    /// live-drawn & watercolor-splashed 16:9 illustration filling the folio, seamless parchment wash &
    /// borderless gothic calligraphy inscribed directly onto the parchment below (zero text window/box),
    /// subtle wax-seal pips, and discreet gothic ink controls.
    /// </summary>
    public sealed class InkStoryAnimator
    {
        private static readonly Color DeskLeather = CatalogColors.Hex("#120b09");
        private static readonly Color ParchmentBase = CatalogColors.Hex("#ead9b7");
        private static readonly Color ParchmentEdge = CatalogColors.Hex("#c8ae82");
        private static readonly Color InkDark = CatalogColors.Hex("#21130c");
        private static readonly Color InkMid = CatalogColors.Hex("#563624");
        private static readonly Color InkCrimson = CatalogColors.Hex("#7c121e");
        private static readonly Color CrimsonWax = CatalogColors.Hex("#991426");
        private static readonly Color CrimsonWaxBright = CatalogColors.Hex("#cf2439");
        private static readonly Color AntiqueGold = CatalogColors.Hex("#c69a4b");
        private static readonly Color AntiqueGoldSoft = CatalogColors.Hex("#e6c782");

        private readonly StoryWatercolorFx _watercolorFx = new StoryWatercolorFx();

        private Texture2D _softGlowTex;
        private Texture2D _horizGradTex;
        private Texture2D _vertGradTex;

        private GUIStyle _titleStyle;
        private GUIStyle _bodyStyle;
        private GUIStyle _linkRightStyle;
        private GUIStyle _linkLeftStyle;
        private GUIStyle _romanStyle;
        private readonly StringBuilder _revealBuilder = new StringBuilder(256);

        public void Draw(
            InkStoryCinematic state, float uiW, float uiH, Texture2D whiteTex,
            Font displayFont, Font bodyBoldFont, Font bodyFont, bool usingGamepad)
        {
            if (state == null || whiteTex == null) return;
            EnsureProceduralTextures();

            Color prevColor = GUI.color;
            ComputeFolioLayout(uiW, uiH, out Rect stage, out Rect innerRect, out Rect artRect, out Rect textZone, out float scale);
            EnsureStyles(scale, displayFont, bodyBoldFont, bodyFont);

            // 0. Sur ecran ultrawide (> 16:9), fond bureau cuir sombre / noir pur OLED autour du folio centre
            if (stage.x > 1f)
            {
                GUI.color = CrimsonDisplayProfile.GetBackdropColor(DeskLeather);
                GUI.DrawTexture(new Rect(0f, 0f, uiW, uiH), whiteTex);

                // Ombre portee douce du folio sur le bureau
                GUI.color = new Color(0f, 0f, 0f, 0.52f);
                GUI.DrawTexture(new Rect(stage.x - 10f * scale, stage.y, 10f * scale, stage.height), whiteTex);
                GUI.DrawTexture(new Rect(stage.xMax, stage.y, 10f * scale, stage.height), whiteTex);
                GUI.color = new Color(AntiqueGold.r, AntiqueGold.g, AntiqueGold.b, 0.34f);
                GUI.DrawTexture(new Rect(stage.x - 1.5f, stage.y, 1.5f, stage.height), whiteTex);
                GUI.DrawTexture(new Rect(stage.xMax, stage.y, 1.5f, stage.height), whiteTex);
            }

            // 1. Antique parchment folio base
            GUI.color = ParchmentBase;
            GUI.DrawTexture(stage, whiteTex);

            // 2. Live-drawn & watercolor-splashed illustration filling the full folio with page-turn curl
            DrawIllustrationWithTransition(state, artRect, whiteTex, scale);

            // 3. Soft seamless parchment feather around edges, delicate top mist for header inks & bottom wash for calligraphy
            DrawEdgeGradients(artRect, 16f * scale, new Color(ParchmentBase.r, ParchmentBase.g, ParchmentBase.b, 0.72f));
            if (_vertGradTex != null)
            {
                float topFeather = 44f * scale;
                GUI.color = new Color(ParchmentBase.r, ParchmentBase.g, ParchmentBase.b, 0.74f);
                GUI.DrawTexture(new Rect(artRect.x, artRect.y, artRect.width, topFeather), _vertGradTex);

                float washRampH = 60f * scale;
                float solidTop = Mathf.Min(innerRect.yMax, textZone.y + 18f * scale);
                float rampTop = Mathf.Max(artRect.y, solidTop - washRampH);
                GUI.color = new Color(ParchmentBase.r, ParchmentBase.g, ParchmentBase.b, 0.94f);
                GUI.DrawTextureWithTexCoords(
                    new Rect(innerRect.x, rampTop, innerRect.width, solidTop - rampTop),
                    _vertGradTex,
                    new Rect(0f, 1f, 1f, -1f));
                if (innerRect.yMax > solidTop)
                    GUI.DrawTexture(new Rect(innerRect.x, solidTop, innerRect.width, innerRect.yMax - solidTop), whiteTex);
            }

            // Clean parchment folio outer margin & aged edge patina so zoomed artwork stays neatly framed
            DrawOuterParchmentMargin(stage, innerRect, whiteTex);
            DrawEdgeGradients(stage, 24f * scale, new Color(ParchmentEdge.r, ParchmentEdge.g, ParchmentEdge.b, 0.48f));

            // 4. Subtle flickering candlelight vignette & double ink folio border with corner flourishes
            float candleFlicker = 0.86f + 0.08f * Mathf.Sin(state.TotalElapsed * 5.7f) + 0.06f * Mathf.Sin(state.TotalElapsed * 13.1f + 1.3f);
            DrawEdgeGradients(innerRect, 42f * scale, new Color(0.16f, 0.08f, 0.04f, 0.28f * candleFlicker));
            DrawDoubleInkBorder(stage, innerRect, whiteTex, scale);

            // 5. Discreet borderless gothic header inks (chapter numeral & Auto / Skip)
            DrawHeaderStrip(state, innerRect, whiteTex, scale, usingGamepad, out Rect autoRect, out Rect skipRect);

            // 6. Gothic calligraphy written directly onto the parchment below the illustration (zero text window/box)
            DrawGothicCaptionBelow(state, textZone, whiteTex, scale, usingGamepad, out Rect prevRect, out Rect nextRect);

            // 7. Click anywhere on folio / artwork / text advances or completes live drawing & reveal
            HandleCanvasClick(state, stage, autoRect, skipRect, prevRect, nextRect);

            // 8. Smooth fade-in / fade-out overlay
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
                    state.Chapter,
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
                state.Chapter,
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
                    state.Chapter,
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
            StoryChapterId chapter,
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

            StoryPageDef def = StoryPageCatalog.GetPage(chapter, pageIndex);
            Texture2D tex = StoryPageCatalog.GetPageTexture(chapter, pageIndex);
            float kbT = SmoothStep(Mathf.Clamp01(pageElapsed / Mathf.Max(4f, def.AutoDurationSec)));
            float zoom = Mathf.Lerp(def.StartZoom, def.EndZoom, kbT);
            Vector2 pan = Vector2.Lerp(def.StartPan, def.EndPan, kbT);
            float offX = fullArtRect.x - clipRect.x;
            float offY = fullArtRect.y - clipRect.y;

            // Subtle vertical emergence tremor for Victory Page II (Castle rising from the earth)
            float castleTrembleY = 0f;
            float castleTrembleX = 0f;
            if (!isOutgoing && def.FxKind == StoryPageFxKind.VictoryCastleRise)
            {
                float env = Mathf.Clamp01(1f - pageElapsed / 5.2f) * Mathf.Clamp01(pageElapsed / 0.35f);
                castleTrembleY = Mathf.Sin(globalTime * 29f) * 2.4f * scale * env;
                castleTrembleX = Mathf.Cos(globalTime * 23f + 0.6f) * 1.2f * scale * env;
            }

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
                    float drawX = offX + (fullArtRect.width - drawW) * 0.5f + Mathf.Clamp(pan.x, -1f, 1f) * slackX + castleTrembleX;
                    float drawY = offY + (fullArtRect.height - drawH) * 0.5f + Mathf.Clamp(pan.y, -1f, 1f) * slackY + castleTrembleY;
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
            InkStoryCinematic state, Rect innerRect, Texture2D whiteTex, float scale,
            bool usingGamepad, out Rect autoRect, out Rect skipRect)
        {
            StoryPageDef def = StoryPageCatalog.GetPage(state.Chapter, state.PageIndex);
            float padX = 16f * scale;
            float topY = innerRect.y + 3f * scale;
            float rowH = (Application.isMobilePlatform ? 42f : 22f) * scale;

            // Top-left discreet gothic chapter numeral directly on parchment (zero box)
            Rect badgeRect = new Rect(innerRect.x + padX, topY, 110f * scale, rowH);
            GUI.color = new Color(InkCrimson.r, InkCrimson.g, InkCrimson.b, 0.86f);
            GUI.Label(badgeRect, def.RomanNumeral + " / " + state.PageCount, _linkLeftStyle);

            // Top-right discreet borderless gothic ink links for Auto & Skip
            string skipKey = usingGamepad ? CrimsonGamepadLabels.CancelShort() : CrimsonLoc.Pick("ECHAP", "ESC", "ESC");
            string skipLabel = CrimsonLoc.Pick("Passer", "Skip", "Omitir") + (Application.isMobilePlatform && !usingGamepad ? "" : " [" + skipKey + "]");
            float skipW = 132f * scale;
            skipRect = new Rect(innerRect.xMax - padX - skipW, topY, skipW, rowH);

            string autoState = state.AutoPlay
                ? CrimsonLoc.Pick("Auto : Oui", "Auto: On", "Auto: Si")
                : CrimsonLoc.Pick("Auto : Non", "Auto: Off", "Auto: No");
            string autoKey = usingGamepad ? CrimsonGamepadLabels.North() : "Tab";
            string autoLabel = autoState + (Application.isMobilePlatform && !usingGamepad ? "" : " [" + autoKey + "]");
            float autoW = (usingGamepad ? 148f : 148f) * scale;
            autoRect = new Rect(skipRect.x - 14f * scale - autoW, topY, autoW, rowH);

            if (DrawGothicInkLink(autoRect, autoLabel, true, state.AutoPlay, _linkRightStyle, whiteTex)) state.ToggleAuto();
            if (DrawGothicInkLink(skipRect, skipLabel, true, false, _linkRightStyle, whiteTex)) state.Skip();
        }

        private void DrawGothicCaptionBelow(
            InkStoryCinematic state, Rect textZone, Texture2D whiteTex, float scale, bool usingGamepad,
            out Rect prevRect, out Rect nextRect)
        {
            StoryPageDef def = StoryPageCatalog.GetPage(state.Chapter, state.PageIndex);

            // Delicate centered gothic ink ornament separating artwork from calligraphy (no window/box)
            float ornY = textZone.y + 4f * scale;
            float ornHalfW = Mathf.Min(textZone.width * 0.24f, 150f * scale);
            float cx = textZone.x + textZone.width * 0.5f;
            float diamond = 4.5f * scale;
            GUI.color = new Color(InkMid.r, InkMid.g, InkMid.b, 0.34f);
            GUI.DrawTexture(new Rect(cx - ornHalfW, ornY, ornHalfW - diamond * 2.2f, 1f), whiteTex);
            GUI.DrawTexture(new Rect(cx + diamond * 2.2f, ornY, ornHalfW - diamond * 2.2f, 1f), whiteTex);
            GUI.color = new Color(InkCrimson.r, InkCrimson.g, InkCrimson.b, 0.72f);
            GUI.DrawTexture(new Rect(cx - diamond * 0.5f, ornY - diamond * 0.5f + 0.5f, diamond, diamond), whiteTex);

            // Subtle auto-advance crimson ink thread tucked along the center ornament
            if (state.AutoPlay && state.AutoAdvanceProgress > 0.005f)
            {
                float progW = ornHalfW * 2f * state.AutoAdvanceProgress;
                GUI.color = new Color(CrimsonWaxBright.r, CrimsonWaxBright.g, CrimsonWaxBright.b, 0.65f);
                GUI.DrawTexture(new Rect(cx - ornHalfW, ornY - 0.5f, progW, Mathf.Max(1.5f, 1.8f * scale)), whiteTex);
            }

            float padX = Mathf.Max(26f * scale, textZone.width * 0.06f);
            float contentW = Mathf.Min(Mathf.Max(120f, textZone.width - padX * 2f), 900f * scale);
            float contentX = cx - contentW * 0.5f;

            // Centered gothic chapter title written directly on the antique parchment
            float titleY = ornY + 6f * scale;
            float titleH = 28f * scale;
            string title = def.RomanNumeral + ".  " + def.GetTitle();
            GUI.color = new Color(1f, 0.96f, 0.86f, 0.55f);
            GUI.Label(new Rect(contentX + 1f, titleY + 1f, contentW, titleH), title, _titleStyle);
            GUI.color = InkCrimson;
            GUI.Label(new Rect(contentX, titleY, contentW, titleH), title, _titleStyle);

            // Centered gothic narrative calligraphy inscribed directly onto the parchment (zero text box)
            float footerH = (Application.isMobilePlatform ? 40f : 26f) * scale;
            float bodyY = titleY + titleH + 1f * scale;
            float bodyH = Mathf.Max(38f * scale, textZone.yMax - footerH - bodyY - 2f * scale);
            string revealedText = BuildInkRevealRichText(def.GetCaption(), state.TextRevealProgress);
            GUI.color = new Color(1f, 0.97f, 0.89f, 0.42f);
            GUI.Label(new Rect(contentX + 0.8f, bodyY + 0.8f, contentW, bodyH), revealedText, _bodyStyle);
            GUI.color = InkDark;
            GUI.Label(new Rect(contentX, bodyY, contentW, bodyH), revealedText, _bodyStyle);

            // Discreet bottom gothic ink navigation & wax-seal pips directly on the parchment
            float footerY = textZone.yMax - footerH;
            float navPadX = 16f * scale;

            string prevKey = usingGamepad ? CrimsonGamepadLabels.LeftBumper() : "<-";
            string prevLabel = "< " + CrimsonLoc.Pick("Préc.", "Prev", "Ant.") + (Application.isMobilePlatform && !usingGamepad ? "" : " [" + prevKey + "]");
            prevRect = new Rect(textZone.x + navPadX, footerY, 138f * scale, footerH);
            if (DrawGothicInkLink(prevRect, prevLabel, state.PageIndex > 0, false, _linkLeftStyle, whiteTex)) state.PrevPage();

            bool isLast = state.PageIndex >= state.PageCount - 1;
            string nextKey = usingGamepad ? CrimsonGamepadLabels.Confirm() : CrimsonLoc.Pick("Espace", "Space", "Espacio");
            string lastWord;
            if (state.Chapter == StoryChapterId.Victory)
            {
                lastWord = (state.ReturnToPause || state.IsReplay)
                    ? CrimsonLoc.Pick("Fermer", "Close", "Cerrar")
                    : CrimsonLoc.Pick("Régner", "Reign", "Reinar");
            }
            else
            {
                lastWord = state.ReturnToPause
                    ? CrimsonLoc.Pick("Terminer", "Finish", "Cerrar")
                    : CrimsonLoc.Pick("Commencer", "Begin", "Comenzar");
            }
            string nextWord = !isLast
                ? CrimsonLoc.Pick("Suivant >", "Next >", "Siguiente >")
                : lastWord;
            float nextW = 192f * scale;
            nextRect = new Rect(textZone.xMax - navPadX - nextW, footerY, nextW, footerH);
            if (DrawGothicInkLink(nextRect, nextWord + (Application.isMobilePlatform && !usingGamepad ? "" : " [" + nextKey + "]"), true, true, _linkRightStyle, whiteTex)) state.NextOrReveal();

            DrawWaxSealPips(state, cx, footerY + footerH * 0.5f, whiteTex, scale);
        }

        private void DrawWaxSealPips(InkStoryCinematic state, float centerX, float centerY, Texture2D whiteTex, float scale)
        {
            int count = state.PageCount;
            float spacing = 26f * scale;
            float startX = centerX - (count - 1) * spacing * 0.5f;
            Event ev = Event.current;

            for (int i = 0; i < count; i++)
            {
                bool active = i == state.PageIndex;
                bool visited = i < state.PageIndex;
                float px = startX + i * spacing;
                float size = (active ? 13f : 9.5f) * scale;
                Rect hitRect = new Rect(px - 11f * scale, centerY - 11f * scale, 22f * scale, 22f * scale);
                bool hovered = ev != null && hitRect.Contains(ev.mousePosition);

                if (active && _softGlowTex != null)
                    DrawCenteredGlow(px, centerY, 11f * scale, new Color(CrimsonWaxBright.r, CrimsonWaxBright.g, CrimsonWaxBright.b, 0.36f));

                if (i < count - 1)
                {
                    GUI.color = i < state.PageIndex
                        ? new Color(InkCrimson.r, InkCrimson.g, InkCrimson.b, 0.52f)
                        : new Color(InkMid.r, InkMid.g, InkMid.b, 0.24f);
                    GUI.DrawTexture(new Rect(px + size * 0.5f, centerY - 0.5f, spacing - size, 1.2f), whiteTex);
                }

                Rect pipRect = new Rect(px - size * 0.5f, centerY - size * 0.5f, size, size);
                GUI.color = active ? CrimsonWaxBright
                    : (visited ? (hovered ? CrimsonWaxBright : CrimsonWax)
                    : (hovered ? InkMid : new Color(InkMid.r, InkMid.g, InkMid.b, 0.32f)));
                GUI.DrawTexture(pipRect, whiteTex);
                DrawRectOutline(pipRect, active ? 1.4f : 1f, active ? AntiqueGoldSoft : InkDark, whiteTex);

                if (ev != null && ev.type == EventType.MouseDown && ev.button == 0 && hovered)
                {
                    state.JumpToPage(i);
                    ev.Use();
                }
            }
        }

        private static bool DrawGothicInkLink(
            Rect rect, string label, bool enabled, bool crimsonAccent, GUIStyle style, Texture2D whiteTex)
        {
            Event ev = Event.current;
            bool hovered = enabled && ev != null && rect.Contains(ev.mousePosition);

            if (!enabled)
            {
                GUI.color = new Color(InkMid.r, InkMid.g, InkMid.b, 0.32f);
                GUI.Label(rect, label, style);
                return false;
            }

            GUI.color = crimsonAccent
                ? (hovered ? CrimsonWaxBright : InkCrimson)
                : (hovered ? InkCrimson : InkMid);
            GUI.Label(rect, label, style);

            if (hovered)
            {
                GUI.color = new Color(InkCrimson.r, InkCrimson.g, InkCrimson.b, 0.65f);
                GUI.DrawTexture(new Rect(rect.x, rect.yMax - 2f, rect.width, 1.2f), whiteTex);
            }

            if (ev != null && ev.type == EventType.MouseDown && ev.button == 0 && hovered)
            {
                ev.Use();
                return true;
            }
            return false;
        }

        private static void HandleCanvasClick(
            InkStoryCinematic state, Rect innerRect, Rect autoRect, Rect skipRect,
            Rect prevRect, Rect nextRect)
        {
            Event ev = Event.current;
            if (ev == null || ev.type != EventType.MouseDown || ev.button != 0) return;

            Vector2 pos = ev.mousePosition;
            if (autoRect.Contains(pos) || skipRect.Contains(pos) || prevRect.Contains(pos) || nextRect.Contains(pos))
                return;

            if (innerRect.Contains(pos))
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
            Font gothic = displayFont ?? bodyBoldFont ?? bodyFont ?? fallback;
            FontStyle gothicStyle = gothic != null ? FontStyle.Normal : FontStyle.Bold;

            EnsureLabelStyle(ref _titleStyle, baseLabel, gothic, gothicStyle, Mathf.Clamp(Mathf.RoundToInt(22f * scale), 14, 34), TextAnchor.MiddleCenter, false, false);
            EnsureLabelStyle(ref _bodyStyle, baseLabel, gothic, gothicStyle, Mathf.Clamp(Mathf.RoundToInt((Application.isMobilePlatform ? 22f : 18.5f) * scale), 12, 28), TextAnchor.UpperCenter, true, true);
            EnsureLabelStyle(ref _linkLeftStyle, baseLabel, gothic, gothicStyle, Mathf.Clamp(Mathf.RoundToInt((Application.isMobilePlatform ? 19f : 13.5f) * scale), 10, 20), TextAnchor.MiddleLeft, false, false);
            EnsureLabelStyle(ref _linkRightStyle, baseLabel, gothic, gothicStyle, Mathf.Clamp(Mathf.RoundToInt((Application.isMobilePlatform ? 19f : 13.5f) * scale), 10, 20), TextAnchor.MiddleRight, false, false);
            EnsureLabelStyle(ref _romanStyle, baseLabel, gothic, gothicStyle, Mathf.Clamp(Mathf.RoundToInt(74f * scale), 36, 110), TextAnchor.MiddleCenter, false, false);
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

        private static void DrawOuterParchmentMargin(Rect stage, Rect innerRect, Texture2D whiteTex)
        {
            GUI.color = ParchmentBase;
            float topH = Mathf.Max(0f, innerRect.y - stage.y);
            float botH = Mathf.Max(0f, stage.yMax - innerRect.yMax);
            float leftW = Mathf.Max(0f, innerRect.x - stage.x);
            float rightW = Mathf.Max(0f, stage.xMax - innerRect.xMax);
            if (topH > 0f) GUI.DrawTexture(new Rect(stage.x, stage.y, stage.width, topH), whiteTex);
            if (botH > 0f) GUI.DrawTexture(new Rect(stage.x, innerRect.yMax, stage.width, botH), whiteTex);
            if (leftW > 0f) GUI.DrawTexture(new Rect(stage.x, innerRect.y, leftW, innerRect.height), whiteTex);
            if (rightW > 0f) GUI.DrawTexture(new Rect(innerRect.xMax, innerRect.y, rightW, innerRect.height), whiteTex);
        }

        private static void ComputeFolioLayout(
            float uiW, float uiH,
            out Rect stage, out Rect innerRect, out Rect artRect, out Rect textZone, out float scale)
        {
            if (uiW <= 1f || uiH <= 1f)
            {
                stage = new Rect(0f, 0f, Mathf.Max(1f, uiW), Mathf.Max(1f, uiH));
                innerRect = stage;
                artRect = stage;
                textZone = stage;
                scale = 1f;
                return;
            }

            // Contraint le folio parchemin a un ratio max ~16:9 (1.85:1) sur ecrans ultrawide (21:9 / 32:9)
            // afin que les illustrations aquarelles ne soient jamais etirees ni rognees.
            const float maxFolioAspect = 1.85f;
            float aspect = uiW / uiH;
            if (aspect > maxFolioAspect)
            {
                float folioW = uiH * maxFolioAspect;
                stage = new Rect((uiW - folioW) * 0.5f, 0f, folioW, uiH);
            }
            else
            {
                stage = new Rect(0f, 0f, uiW, uiH);
            }
            scale = Mathf.Clamp(stage.height / 700f, 0.54f, 1.45f);

            float framePad = Mathf.Round(12f * scale);
            innerRect = new Rect(
                stage.x + framePad,
                stage.y + framePad,
                Mathf.Max(32f, stage.width - framePad * 2f),
                Mathf.Max(32f, stage.height - framePad * 2f));

            artRect = innerRect;

            float textH = Application.isMobilePlatform ? 210f * scale : Mathf.Clamp(innerRect.height * 0.225f, 132f * scale, 182f * scale);
            float textY = Mathf.Max(innerRect.y + 36f * scale, innerRect.yMax - textH - 4f * scale);
            textZone = new Rect(
                innerRect.x,
                textY,
                innerRect.width,
                Mathf.Max(60f, innerRect.yMax - textY - 4f * scale));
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
