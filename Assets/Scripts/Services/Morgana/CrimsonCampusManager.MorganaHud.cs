using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // HUD GOTHIQUE VIOLET DE MORGANA (100% RESPONSIVE UiW / UiH, ZERO EMOJI)
        // - Letterbox cinematique & Boite de Punchline d'intro 10s
        // - Barre d'un cristal par case en 3 actes + bandeau du but (MorganaObjective.cs)
        // - Dialogue de combat sans chevauchement avec portrait anime
        // - Etiquettes monde (Morgana + Orbes d'Eclipse) & marqueurs minimap
        // =====================================================================
        private bool _morganaHudStylesInit;
        private GUIStyle _morganaSpeakerStyle;
        private GUIStyle _morganaQuoteStyle;
        private GUIStyle _morganaIntroQuoteStyle;
        private GUIStyle _morganaSubStyle;
        private GUIStyle _morganaHintStyle;
        private GUIStyle _morganaBossTitleStyle;
        private GUIStyle _morganaPhaseBadgeStyle;
        private GUIStyle _morganaBannerKickerStyle;
        private GUIStyle _morganaBannerTitleStyle;
        private GUIStyle _morganaBannerSubStyle;
        private GUIStyle _morganaBubbleSpeakerStyle;
        private GUIStyle _morganaBubbleQuoteStyle;

        private void EnsureMorganaHudStyles()
        {
            if (_morganaHudStylesInit || !_stylesInit) return;
            _morganaHudStylesInit = true;

            _morganaSpeakerStyle = new GUIStyle(_boldStyle)
            {
                fontSize = 12,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                clipping = TextClipping.Clip
            };

            _morganaQuoteStyle = new GUIStyle(_boldStyle)
            {
                fontSize = 13,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = true
            };
            _morganaQuoteStyle.normal.textColor = GameCatalog.Hex("#fdf4ff");

            _morganaIntroQuoteStyle = new GUIStyle(_boldStyle)
            {
                fontSize = 14,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = true
            };
            _morganaIntroQuoteStyle.normal.textColor = GameCatalog.Hex("#fdf4ff");

            _morganaSubStyle = new GUIStyle(_keyStyle)
            {
                fontSize = 10,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                clipping = TextClipping.Clip
            };

            _morganaHintStyle = new GUIStyle(_smallStyle)
            {
                fontSize = 9,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                clipping = TextClipping.Clip
            };

            _morganaBossTitleStyle = new GUIStyle(_boldStyle)
            {
                fontSize = 16,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                clipping = TextClipping.Clip
            };

            _morganaPhaseBadgeStyle = new GUIStyle(_boldStyle)
            {
                fontSize = 12,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false
            };

            _morganaBannerKickerStyle = new GUIStyle(_boldStyle)
            {
                fontSize = 14,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false
            };

            _morganaBannerTitleStyle = new GUIStyle(_titleStyle)
            {
                fontSize = 30,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false
            };

            _morganaBannerSubStyle = new GUIStyle(_boldStyle)
            {
                fontSize = 13,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false
            };

            _morganaBubbleSpeakerStyle = new GUIStyle(_boldStyle)
            {
                fontSize = _touchMode ? 17 : 10,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                clipping = TextClipping.Clip
            };

            _morganaBubbleQuoteStyle = new GUIStyle(_boldStyle)
            {
                fontSize = _touchMode ? 21 : 13,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
            _morganaBubbleQuoteStyle.normal.textColor = GameCatalog.Hex("#fdf4ff");
        }

        private void DrawMorganaHud()
        {
            if (_isDead || _showVictoryOverlay || IsVictorySequenceActive() || _whiteTex == null) return;
            EnsureMorganaHudStyles();

            GetMorganaThemeColors(out Color primary, out _, out Color accent);

            if (_morganaIntroLetterboxBlend > 0.005f)
                MorganaGothicBarPainter.DrawIntroLetterbox(UiW, UiH, _morganaIntroLetterboxBlend, _whiteTex, primary, accent);

            bool isCampusVisit = IsMorganaCampusVisitActive();

            if (IsMorganaVisibleInWorld() && !isCampusVisit && !(_morganaMode == MorganaMode.DuelIntro && _morganaModeElapsed < 1.35f))
                DrawMorganaWorldTag();

            if (IsMorganaIntroLocked())
            {
                if (_morganaIntroDialogueAlpha > 0.01f)
                    DrawMorganaIntroDialogueBox();
            }
            else if (isCampusVisit && !string.IsNullOrEmpty(_morganaDialogueText))
            {
                // Le reste du HUD est desactive pendant le gel : la bulle doit rester pleinement lisible
                bool prevEnabled = GUI.enabled;
                GUI.enabled = !_paused;
                DrawMorganaWorldSpeechBubble();
                DrawMorganaVisitContinueButton();
                GUI.enabled = prevEnabled;
            }
            else if (!IsMorganaDuelActive() && _morganaDialogueTimer > 0.01f && !string.IsNullOrEmpty(_morganaDialogueText))
            {
                DrawMorganaDialogueBanner();
            }

            if (_morganaBannerTimer > 0.01f && !string.IsNullOrEmpty(_morganaBannerTitle))
                DrawMorganaCinematicTitleCard();

            DrawMorganaHowToCard();
        }

        private void DrawMorganaIntroDialogueBox()
        {
            GetMorganaThemeColors(out Color primary, out Color secondary, out Color accent);

            float alpha = Mathf.Clamp01(_morganaIntroDialogueAlpha);
            float ease = EaseOutCubic(alpha);
            float w = Mathf.Min(660f, UiW - 56f);
            float h = 112f;
            float x = (UiW - w) * 0.5f;
            float y = (UiH - 166f) + (1f - ease) * 18f;

            Rect panelR = new Rect(x, y, w, h);
            Texture2D portraitTex = MorganaDuelSpriteAtlas.GetPortraitTexture(GetCurrentMorganaAnimPose(), _morganaAnimFrame, false);

            MorganaGothicBarPainter.DrawGothicVioletDialogueBox(
                panelR,
                _whiteTex,
                portraitTex,
                GetMorganaBossTitle(),
                (_morganaIntroSubtitle ?? "").Split('|')[0].Trim(),
                _morganaIntroQuoteLine1,
                _morganaIntroQuoteLine2,
                _morganaIntroDialogueReveal01,
                alpha,
                GetMorganaIntroProgress01(),
                false,
                primary,
                secondary,
                accent,
                _morganaSpeakerStyle,
                _morganaSubStyle,
                _morganaIntroQuoteStyle);
        }

        private void DrawMorganaWorldTag()
        {
            if (_cam == null || _morganaMode == MorganaMode.DuelDefeat || _morganaMode == MorganaMode.PhaseTransition) return;
            Vector2 uiPt = WorldToUiPoint(new Vector3(_morganaPos.x, _morganaPos.y + GetMorganaHeadHeight() + 0.55f, 0f));
            if (uiPt.x < -90f || uiPt.x > UiW + 90f || uiPt.y < -40f || uiPt.y > UiH + 40f) return;

            bool invuln = _morganaMode == MorganaMode.DuelIntro || _morganaMode == MorganaMode.PhaseTransition;
            bool stunned = _morganaStunTimer > 0f;
            string tag = stunned
                ? CrimsonLoc.Pick6(
                    "MORGANA (ETOURDIE)",
                    "MORGANA (STUNNED)",
                    "MORGANA (ATURDIDA)",
                    "MORGANA (BETAEUBT)",
                    "MORGANA (STORDITA)",
                    "MORGANA (ATORDOADA)")
                : (invuln
                    ? CrimsonLoc.Pick6(
                        "MORGANA (INVULNERABLE)",
                        "MORGANA (INVULNERABLE)",
                        "MORGANA (INVULNERABLE)",
                        "MORGANA (UNVERWUNDBAR)",
                        "MORGANA (INVULNERABILE)",
                        "MORGANA (INVULNERAVEL)")
                    : "MORGANA");
            float w = Mathf.Max(138f, MeasureMorganaCardText(tag, _morganaBannerSubStyle) + 24f);
            float h = 20f;
            Rect r = new Rect(uiPt.x - w * 0.5f, uiPt.y - h * 0.5f, w, h);
            // La barre et le bandeau du but occupent le haut : jamais d'etiquette dessous
            if (_morganaMode != MorganaMode.DuelIntro && r.y < MorganaHudTopPad) return;

            Color prev = GUI.color;
            GetMorganaThemeColors(out Color primary, out Color secondary, out Color accent);
            Color rim = stunned ? accent : ((_morganaDuelPhase >= 3 || _morganaActiveTauntStage >= 2) ? secondary : primary);
            GUI.color = new Color(0.08f, 0.02f, 0.15f, 0.88f);
            GUI.DrawTexture(r, _whiteTex);
            GUI.color = new Color(rim.r, rim.g, rim.b, 0.92f);
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, 1.5f), _whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.yMax - 1.5f, r.width, 1.5f), _whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.y, 1.5f, r.height), _whiteTex);
            GUI.DrawTexture(new Rect(r.xMax - 1.5f, r.y, 1.5f, r.height), _whiteTex);

            GUI.color = stunned ? accent : GameCatalog.Hex("#f5d0fe");
            GUI.Label(r, tag, _morganaBannerSubStyle);
            GUI.color = prev;
        }

        private void DrawMorganaWorldSpeechBubble()
        {
            if (_cam == null) return;
            float alpha = GetMorganaVisitBubbleAlpha();
            if (alpha <= 0.01f) return;

            GetMorganaThemeColors(out Color primary, out Color secondary, out Color accent);
            bool tense = _morganaDialogueFurious || _morganaActiveTauntStage >= 2;
            Color rimCol = tense ? Color.Lerp(secondary, primary, 0.35f) : Color.Lerp(primary, accent, 0.20f);

            float hoverY = Mathf.Sin(_morganaAnimT * 3.4f) * 0.16f;
            Vector2 headUi = WorldToUiPoint(new Vector3(_morganaPos.x, _morganaPos.y + 2.55f + hoverY, 0f));

            GUIContent quoteContent = new GUIContent(_morganaDialogueText);
            Vector2 singleLineSize = _morganaBubbleQuoteStyle.CalcSize(quoteContent);
            float maxBubbleW = Mathf.Min(_touchMode ? 580f : 330f, UiW - 36f);
            float bubbleW = Mathf.Clamp(singleLineSize.x + 28f, 176f, maxBubbleW);
            float textH = _morganaBubbleQuoteStyle.CalcHeight(quoteContent, bubbleW - 20f);
            float speakerH = _touchMode ? 31f : 20f;
            float bubbleH = Mathf.Max(46f, speakerH + textH + 10f);

            float lift = (1f - alpha) * 8f;
            float bx = Mathf.Clamp(headUi.x - bubbleW * 0.5f, 16f, UiW - bubbleW - 16f);
            float by = Mathf.Clamp(headUi.y - bubbleH - 10f + lift, 74f, UiH - bubbleH - 18f);
            Rect r = new Rect(bx, by, bubbleW, bubbleH);

            Color prev = GUI.color;

            // Ombre portee legere + lueur violette douce
            GUI.color = new Color(0.02f, 0.005f, 0.05f, 0.65f * alpha);
            GUI.DrawTexture(new Rect(r.x - 2f, r.y + 2f, r.width + 4f, r.height + 3f), _whiteTex);
            GUI.color = new Color(rimCol.r, rimCol.g, rimCol.b, 0.18f * alpha);
            GUI.DrawTexture(new Rect(r.x - 3f, r.y - 2f, r.width + 6f, r.height + 4f), _whiteTex);

            // Fond obsidienne-violet compact (sans bloquer la vue autour)
            GUI.color = new Color(0.065f, 0.018f, 0.125f, 0.92f * alpha);
            GUI.DrawTexture(r, _whiteTex);

            // Bordure gothique fine
            GUI.color = new Color(rimCol.r, rimCol.g, rimCol.b, 0.92f * alpha);
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, 1.6f), _whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.yMax - 1.6f, r.width, 1.6f), _whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.y, 1.6f, r.height), _whiteTex);
            GUI.DrawTexture(new Rect(r.xMax - 1.6f, r.y, 1.6f, r.height), _whiteTex);

            // Pointe de bulle dirigee vers Morgana
            float tailX = Mathf.Clamp(headUi.x, r.x + 18f, r.xMax - 18f);
            GUI.color = new Color(0.065f, 0.018f, 0.125f, 0.92f * alpha);
            GUI.DrawTexture(new Rect(tailX - 6f, r.yMax - 1f, 12f, 4f), _whiteTex);
            GUI.DrawTexture(new Rect(tailX - 3.5f, r.yMax + 3f, 7f, 3.5f), _whiteTex);
            GUI.color = new Color(rimCol.r, rimCol.g, rimCol.b, 0.92f * alpha);
            GUI.DrawTexture(new Rect(tailX - 2f, r.yMax + 6.5f, 4f, 2f), _whiteTex);

            // Nom compact + filet lumineux
            GUI.color = new Color(accent.r, accent.g, accent.b, 0.95f * alpha);
            GUI.Label(new Rect(r.x + 8f, r.y + 3f, r.width - 16f, speakerH - 6f), "MORGANA", _morganaBubbleSpeakerStyle);
            GUI.color = new Color(rimCol.r, rimCol.g, rimCol.b, 0.40f * alpha);
            GUI.DrawTexture(new Rect(r.x + 14f, r.y + speakerH - 2f, r.width - 28f, 1f), _whiteTex);

            // Phrase tres courte, lisible d'un coup d'oeil
            Rect qR = new Rect(r.x + 10f, r.y + speakerH, r.width - 20f, r.height - speakerH - 4f);
            GUI.color = new Color(0.02f, 0f, 0.04f, 0.85f * alpha);
            GUI.Label(new Rect(qR.x + 1f, qR.y + 1f, qR.width, qR.height), _morganaDialogueText, _morganaBubbleQuoteStyle);
            GUI.color = new Color(0.99f, 0.96f, 1f, alpha);
            GUI.Label(qR, _morganaDialogueText, _morganaBubbleQuoteStyle);

            GUI.color = prev;
        }

        private void DrawMorganaDialogueBanner()
        {
            float age = _morganaDialogueDuration - _morganaDialogueTimer;
            float fadeIn = EaseOutCubic(Mathf.Clamp01(age * 4.5f));
            float fadeOut = Mathf.Clamp01(_morganaDialogueTimer * 1.6f);
            float alpha = fadeIn * fadeOut;
            if (alpha <= 0.01f) return;

            float shopW = GetDrawerWidth();
            float cx = Mathf.Lerp(UiW * 0.5f, (UiW - shopW) * 0.5f, EaseOutCubic(_drawerAnimT));
            float w = Mathf.Min(566f, UiW - 44f);
            float h = 82f;
            float x = cx - w * 0.5f;
            float baseY = IsMorganaDuelActive() ? 194f : 76f;
            float slide = (1f - fadeIn) * -14f;
            Rect panelR = new Rect(x, baseY + slide, w, h);

            GetMorganaThemeColors(out Color primary, out Color secondary, out Color accent);
            Texture2D portraitTex = MorganaDuelSpriteAtlas.GetPortraitTexture(
                GetCurrentMorganaAnimPose(),
                _morganaAnimFrame,
                _morganaDuelPhase >= 3);

            string speaker = IsMorganaDuelActive()
                ? GetMorganaBossTitle()
                : CrimsonLoc.Pick6(
                    "MORGANA - SORCIERE LUNAIRE",
                    "MORGANA - LUNAR WITCH",
                    "MORGANA - BRUJA LUNAR",
                    "MORGANA - MONDHEXE",
                    "MORGANA - STREGA LUNARE",
                    "MORGANA - BRUXA LUNAR");

            float reveal01 = Mathf.Clamp01(age * 5.0f);

            MorganaGothicBarPainter.DrawGothicVioletDialogueBox(
                panelR,
                _whiteTex,
                portraitTex,
                speaker,
                _morganaDialogueSub,
                _morganaDialogueText,
                "",
                reveal01,
                alpha,
                -1f,
                _morganaDialogueFurious,
                primary,
                secondary,
                accent,
                _morganaSpeakerStyle,
                _morganaSubStyle,
                _morganaQuoteStyle);
        }

        private void DrawMorganaDuelBar()
        {
            if (!IsMorganaDuelActive() || _isDead || _whiteTex == null) return;
            EnsureMorganaHudStyles();

            float introAlpha = 1f;
            float slideOffsetY = 0f;
            if (IsMorganaIntroLocked())
            {
                float introProg = GetMorganaIntroProgress01();
                if (introProg <= 0.88f) return;
                float slideT = EaseOutCubic(Mathf.Clamp01((introProg - 0.88f) / 0.12f));
                introAlpha = slideT;
                slideOffsetY = (1f - slideT) * -42f;
            }

            float shopW = GetDrawerWidth();
            float drawerEase = EaseOutCubic(_drawerAnimT);
            float cx = Mathf.Lerp(HudCenterX, HudLeft + (HudSafeW - shopW) * 0.5f, drawerEase);

            float minX = GetTopLeftHudRect().xMax + 12f;
            float toolsLeft = HudRight - 154f;
            float drawerLeft = Mathf.Min(HudRight - shopW * drawerEase - 16f, GetMinimapRect().x - 10f);
            float maxRight = Mathf.Lerp(toolsLeft, drawerLeft, drawerEase) - 12f;
            float availW = Mathf.Max(220f, maxRight - minX);

            float w = Mathf.Min(560f, availW);
            float h = MorganaDuelBarPainter.Height;
            float x = cx - w * 0.5f;
            if (minX + w <= maxRight)
                x = Mathf.Clamp(x, minX, maxRight - w);
            else
                x = Mathf.Max(HudLeft + 14f, maxRight - w);
            float y = 14f + slideOffsetY;
            Rect panelR = new Rect(x, y, w, h);

            bool isDefeated = _morganaMode == MorganaMode.DuelDefeat;
            string actLabel = isDefeated
                ? CrimsonLoc.Pick6("VAINCUE !", "DEFEATED!", "DERROTADA!", "BESIEGT!", "SCONFITTA!", "DERROTADA!")
                : GetMorganaPhaseName(_morganaDuelPhase);

            Color prev = GUI.color;
            GUI.color = new Color(prev.r, prev.g, prev.b, prev.a * introAlpha);
            MorganaDuelBarPainter.Draw(
                panelR,
                _whiteTex,
                _panelStyle,
                GetMorganaFaceIcon(),
                "MORGANA",
                actLabel,
                _morganaIsNgPlusDuel ? MorganaActCrystalsNgPlus : MorganaActCrystalsNormal,
                isDefeated ? 0 : _morganaShieldSeals,
                _morganaPrevSealsForGhost,
                Mathf.Clamp01(_morganaSealDamageGhostTimer / 0.90f),
                _morganaDuelPhase,
                _morganaMode == MorganaMode.PhaseTransition,
                _morganaBossTitleStyle,
                _morganaPhaseBadgeStyle);
            GUI.color = prev;

            DrawMorganaObjectiveBanner(panelR.center.x, panelR.yMax + 7f, Mathf.Max(availW, w));
        }

        private void DrawMorganaMinimapMarker(float ix, float iy, float ih, float sx, float sy, float alphaMult)
        {
            if (_whiteTex == null) return;
            Color prev = GUI.color;

            // Marqueurs minimap des Orbes d'Eclipse actifs (visibles partout pendant le duel)
            if (IsMorganaDuelActive() && _morganaAnchors.Count > 0)
            {
                float aWave = Mathf.Repeat(Time.unscaledTime * 2.6f, 1f);
                Color gold = GameCatalog.Hex("#fde047");
                for (int i = 0; i < _morganaAnchors.Count; i++)
                {
                    MorganaEclipseAnchor a = _morganaAnchors[i];
                    if (a == null || !a.Active) continue;
                    float ax = ix + a.Pos.x * sx;
                    float ay = iy + ih - a.Pos.y * sy;
                    float aping = 5f + aWave * 10f;
                    GUI.color = new Color(gold.r, gold.g, gold.b, (1f - aWave) * 0.85f * alphaMult);
                    GUI.DrawTexture(new Rect(ax - aping * 0.5f, ay - aping * 0.5f, aping, aping), _whiteTex);
                    GUI.color = new Color(gold.r, gold.g, gold.b, alphaMult);
                    GUI.DrawTexture(new Rect(ax - 3.5f, ay - 3.5f, 7f, 7f), _whiteTex);
                }
            }

            if (!IsMorganaVisibleInWorld())
            {
                GUI.color = prev;
                return;
            }

            float mx = ix + _morganaPos.x * sx;
            float my = iy + ih - _morganaPos.y * sy;
            float wave = Mathf.Repeat(Time.unscaledTime * 2.1f, 1f);
            float ping = 6f + wave * 12f;

            GetMorganaThemeColors(out Color primary, out _, out Color accent);
            GUI.color = new Color(primary.r, primary.g, primary.b, (1f - wave) * 0.80f * alphaMult);
            GUI.DrawTexture(new Rect(mx - ping * 0.5f, my - ping * 0.5f, ping, ping), _whiteTex);

            GUI.color = new Color(primary.r, primary.g, primary.b, alphaMult);
            GUI.DrawTexture(new Rect(mx - 4f, my - 4f, 8f, 8f), _whiteTex);
            GUI.color = new Color(accent.r, accent.g, accent.b, alphaMult);
            GUI.DrawTexture(new Rect(mx - 2f, my - 2f, 4f, 4f), _whiteTex);
            GUI.color = prev;
        }
    }
}
