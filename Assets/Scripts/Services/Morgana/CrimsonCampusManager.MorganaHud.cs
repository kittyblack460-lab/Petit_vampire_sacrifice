using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // HUD GOTHIQUE VIOLET DE MORGANA (100% RESPONSIVE UiW / UiH, ZERO EMOJI)
        // - Letterbox cinematique & Boite de Punchline d'intro 10s
        // - Barre gothique violette 6 ou 12 Sceaux en 3 Actes (III | II | I)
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
        private GUIStyle _morganaSealCounterStyle;
        private GUIStyle _morganaActRomanStyle;
        private GUIStyle _morganaAnchorSubStyle;
        private GUIStyle _morganaBannerKickerStyle;
        private GUIStyle _morganaBannerTitleStyle;
        private GUIStyle _morganaBannerSubStyle;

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
                fontSize = 11,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                clipping = TextClipping.Clip
            };

            _morganaBossTitleStyle = new GUIStyle(_boldStyle)
            {
                fontSize = 13,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                clipping = TextClipping.Clip
            };

            _morganaPhaseBadgeStyle = new GUIStyle(_boldStyle)
            {
                fontSize = 10,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false
            };

            _morganaSealCounterStyle = new GUIStyle(_boldStyle)
            {
                fontSize = 11,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false
            };

            _morganaActRomanStyle = new GUIStyle(_boldStyle)
            {
                fontSize = 9,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false
            };

            _morganaAnchorSubStyle = new GUIStyle(_smallStyle)
            {
                fontSize = 9,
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
        }

        private void DrawMorganaHud()
        {
            if (_isDead || _showVictoryOverlay || IsVictorySequenceActive() || _whiteTex == null) return;
            EnsureMorganaHudStyles();

            GetMorganaThemeColors(out Color primary, out _, out Color accent);

            if (_morganaIntroLetterboxBlend > 0.005f)
                MorganaGothicBarPainter.DrawIntroLetterbox(UiW, UiH, _morganaIntroLetterboxBlend, _whiteTex, primary, accent);

            if (IsMorganaVisibleInWorld())
                DrawMorganaWorldTag();

            if (IsMorganaDuelActive())
                DrawMorganaAnchorWorldTags();

            if (IsMorganaIntroLocked())
            {
                if (_morganaIntroDialogueAlpha > 0.01f)
                    DrawMorganaIntroDialogueBox();
            }
            else if (_morganaDialogueTimer > 0.01f && !string.IsNullOrEmpty(_morganaDialogueText))
            {
                DrawMorganaDialogueBanner();
            }

            if (_morganaBannerTimer > 0.01f && !string.IsNullOrEmpty(_morganaBannerTitle))
                DrawMorganaCinematicTitleCard();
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
                _morganaIntroSubtitle,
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
            if (_cam == null) return;
            Vector2 uiPt = WorldToUiPoint(new Vector3(_morganaPos.x, _morganaPos.y + 2.50f, 0f));
            if (uiPt.x < -90f || uiPt.x > UiW + 90f || uiPt.y < -40f || uiPt.y > UiH + 40f) return;

            bool invuln = _morganaMode == MorganaMode.DuelIntro || _morganaMode == MorganaMode.PhaseTransition;
            bool stunned = _morganaStunTimer > 0f;
            float w = invuln ? 174f : (stunned ? 168f : 138f);
            float h = 20f;
            Rect r = new Rect(uiPt.x - w * 0.5f, uiPt.y - h * 0.5f, w, h);

            Color prev = GUI.color;
            GetMorganaThemeColors(out Color primary, out Color secondary, out Color accent);
            Color rim = stunned ? accent : ((_morganaDuelPhase >= 3 || _morganaActiveTauntStage >= 3) ? secondary : primary);
            GUI.color = new Color(0.08f, 0.02f, 0.15f, 0.88f);
            GUI.DrawTexture(r, _whiteTex);
            GUI.color = new Color(rim.r, rim.g, rim.b, 0.92f);
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, 1.5f), _whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.yMax - 1.5f, r.width, 1.5f), _whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.y, 1.5f, r.height), _whiteTex);
            GUI.DrawTexture(new Rect(r.xMax - 1.5f, r.y, 1.5f, r.height), _whiteTex);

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

            GUI.color = stunned ? accent : GameCatalog.Hex("#f5d0fe");
            GUI.Label(r, tag, _centerBoldStyle);
            GUI.color = prev;
        }

        private void DrawMorganaAnchorWorldTags()
        {
            if (_cam == null || _morganaMode != MorganaMode.DuelActive) return;
            GetMorganaThemeColors(out Color primary, out _, out Color accent);
            Color prev = GUI.color;
            Color gold = GameCatalog.Hex("#fde047");
            float t = Time.unscaledTime;

            string orbTitle = CrimsonLoc.Pick6(
                "ORBE D'ECLIPSE",
                "ECLIPSE ORB",
                "ORBE DE ECLIPSE",
                "FINSTERNIS-ORB",
                "SFERA ECLISSI",
                "ORBE DO ECLIPSE");
            string breakHint = CrimsonLoc.Pick6(
                "BRISE-LE !",
                "BREAK IT!",
                "ROMPELO!",
                "BRICH ES!",
                "SPEZZALO!",
                "QUEBRE-O!");
            string nearHint = CrimsonLoc.Pick6(
                "DASH / 0.55s",
                "DASH / 0.55s",
                "DASH / 0.55s",
                "DASH / 0.55s",
                "SCATTO / 0.55s",
                "DASH / 0.55s");

            for (int i = 0; i < _morganaAnchors.Count; i++)
            {
                MorganaEclipseAnchor a = _morganaAnchors[i];
                if (a == null || !a.Active) continue;

                Vector2 uiPt = WorldToUiPoint(new Vector3(a.Pos.x, a.Pos.y + 1.75f, 0f));
                if (uiPt.x < -80f || uiPt.x > UiW + 80f || uiPt.y < -36f || uiPt.y > UiH + 36f) continue;

                float prog = Mathf.Clamp01(a.CaptureTimer / MorganaAnchorStandDuration);
                float dist = Vector2.Distance(a.Pos, _playerPos);
                float pulse = 0.5f + 0.5f * Mathf.Sin(t * 6f + a.PulsePhase);

                float w = 114f;
                float h = 29f;
                Rect r = new Rect(uiPt.x - w * 0.5f, uiPt.y - h * 0.5f, w, h);

                // Outer golden-violet halo
                Color rimCol = Color.Lerp(gold, primary, 0.25f * (1f - pulse));
                GUI.color = new Color(rimCol.r, rimCol.g, rimCol.b, 0.20f + 0.14f * pulse);
                GUI.DrawTexture(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), _whiteTex);

                // Dark obsidian-violet pill body
                GUI.color = new Color(0.08f, 0.02f, 0.15f, 0.90f);
                GUI.DrawTexture(r, _whiteTex);

                // Live golden capture progress fill bar along bottom
                if (prog > 0.02f)
                {
                    Rect progBg = new Rect(r.x + 2f, r.yMax - 6f, r.width - 4f, 4f);
                    GUI.color = new Color(0.18f, 0.07f, 0.28f, 0.95f);
                    GUI.DrawTexture(progBg, _whiteTex);
                    GUI.color = Color.Lerp(gold, Color.white, 0.25f * pulse);
                    GUI.DrawTexture(new Rect(progBg.x, progBg.y, progBg.width * prog, progBg.height), _whiteTex);
                }

                // Crisp gothic gold-violet frame
                GUI.color = new Color(rimCol.r, rimCol.g, rimCol.b, 0.92f);
                GUI.DrawTexture(new Rect(r.x, r.y, r.width, 1.4f), _whiteTex);
                GUI.DrawTexture(new Rect(r.x, r.yMax - 1.4f, r.width, 1.4f), _whiteTex);
                GUI.DrawTexture(new Rect(r.x, r.y, 1.4f, r.height), _whiteTex);
                GUI.DrawTexture(new Rect(r.xMax - 1.4f, r.y, 1.4f, r.height), _whiteTex);

                // Line 1: ORBE D'ECLIPSE
                GUI.color = Color.Lerp(gold, GameCatalog.Hex("#fdf4ff"), 0.35f);
                GUI.Label(new Rect(r.x + 2f, r.y + 1f, r.width - 4f, 14f), orbTitle, _morganaHintStyle);

                // Line 2: Micro action hint or live capture percentage
                string subTxt = prog > 0.02f
                    ? $"{Mathf.RoundToInt(prog * 100f)}%"
                    : (dist > 8.5f ? breakHint : nearHint);
                GUI.color = prog > 0.02f ? Color.white : Color.Lerp(accent, GameCatalog.Hex("#e9d5ff"), 0.55f);
                GUI.Label(new Rect(r.x + 2f, r.y + 14f, r.width - 4f, 12f), subTxt, _morganaAnchorSubStyle);
            }

            GUI.color = prev;
        }

        private void DrawMorganaCinematicTitleCard()
        {
            float age = _morganaBannerDuration - _morganaBannerTimer;
            float fadeIn = EaseOutCubic(Mathf.Clamp01(age * 3.8f));
            float fadeOut = Mathf.Clamp01(_morganaBannerTimer * 2.2f);
            float alpha = fadeIn * fadeOut;
            if (alpha <= 0.01f) return;

            GetMorganaThemeColors(out Color primary, out Color secondary, out Color accent);
            Color rim = _morganaBannerPhase >= 3 ? secondary : primary;
            Color prev = GUI.color;

            float bandH = 114f;
            float bandY = UiH * 0.34f - bandH * 0.5f;
            Rect bandR = new Rect(0f, bandY, UiW, bandH);

            GUI.color = new Color(0.04f, 0.01f, 0.08f, 0.84f * alpha);
            GUI.DrawTexture(bandR, _whiteTex);

            float lineW = UiW * EaseOutCubic(Mathf.Clamp01(age * 2.6f));
            float lineX = (UiW - lineW) * 0.5f;
            GUI.color = new Color(rim.r, rim.g, rim.b, 0.95f * alpha);
            GUI.DrawTexture(new Rect(lineX, bandR.y, lineW, 2.5f), _whiteTex);
            GUI.DrawTexture(new Rect(lineX, bandR.yMax - 2.5f, lineW, 2.5f), _whiteTex);

            GUI.color = new Color(accent.r, accent.g, accent.b, 0.50f * alpha);
            GUI.DrawTexture(new Rect(lineX + 40f, bandR.y + 5f, Mathf.Max(0f, lineW - 80f), 1f), _whiteTex);
            GUI.DrawTexture(new Rect(lineX + 40f, bandR.yMax - 6f, Mathf.Max(0f, lineW - 80f), 1f), _whiteTex);

            float slideY = (1f - fadeIn) * 14f;

            GUI.color = new Color(accent.r, accent.g, accent.b, alpha);
            GUI.Label(new Rect(20f, bandR.y + 12f + slideY * 0.5f, UiW - 40f, 22f), _morganaBannerKicker, _morganaBannerKickerStyle);

            Rect titleR = new Rect(20f, bandR.y + 34f + slideY, UiW - 40f, 44f);
            GUI.color = new Color(0.02f, 0.00f, 0.04f, 0.90f * alpha);
            GUI.Label(new Rect(titleR.x + 2f, titleR.y + 2f, titleR.width, titleR.height), _morganaBannerTitle, _morganaBannerTitleStyle);
            GUI.color = Color.Lerp(GameCatalog.Hex("#fdf4ff"), accent, 0.25f) * new Color(1f, 1f, 1f, alpha);
            GUI.Label(titleR, _morganaBannerTitle, _morganaBannerTitleStyle);

            if (!string.IsNullOrEmpty(_morganaBannerSub))
            {
                GUI.color = new Color(0.94f, 0.86f, 0.98f, 0.92f * alpha);
                GUI.Label(new Rect(20f, bandR.y + 80f + slideY * 0.4f, UiW - 40f, 22f), _morganaBannerSub, _morganaBannerSubStyle);
            }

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
            float cx = Mathf.Lerp(UiW * 0.5f, (UiW - shopW) * 0.5f, EaseOutCubic(_drawerAnimT));
            float w = Mathf.Min(576f, UiW - 36f);
            float h = 104f;
            float x = cx - w * 0.5f;
            float y = 74f + slideOffsetY;
            Rect panelR = new Rect(x, y, w, h);

            GetMorganaThemeColors(out Color primary, out Color secondary, out Color accent);

            bool isDefeated = _morganaMode == MorganaMode.DuelDefeat;
            bool isInvuln = _morganaMode == MorganaMode.DuelIntro || _morganaMode == MorganaMode.PhaseTransition;
            string phaseBadge;
            if (isDefeated)
            {
                phaseBadge = CrimsonLoc.Pick6(
                    "VAINCUE !", "DEFEATED!", "DERROTADA!", "BESIEGT!", "SCONFITTA!", "DERROTADA!");
            }
            else if (isInvuln)
            {
                phaseBadge = CrimsonLoc.Pick6(
                    "INVULNERABLE", "INVULNERABLE", "INVULNERABLE", "UNVERWUNDBAR", "INVULNERABILE", "INVULNERAVEL");
            }
            else if (_morganaDuelPhase >= 3)
            {
                phaseBadge = CrimsonLoc.Pick6(
                    "ACTE III", "ACT III", "ACTO III", "AKT III", "ATTO III", "ATO III");
            }
            else if (_morganaDuelPhase == 2)
            {
                phaseBadge = CrimsonLoc.Pick6(
                    "ACTE II", "ACT II", "ACTO II", "AKT II", "ATTO II", "ATO II");
            }
            else
            {
                phaseBadge = CrimsonLoc.Pick6(
                    "ACTE I", "ACT I", "ACTO I", "AKT I", "ATTO I", "ATO I");
            }

            int maxSeals = Mathf.Max(3, _morganaShieldMaxSeals);
            int shownSeals = isDefeated ? 0 : Mathf.Clamp(_morganaShieldSeals, 0, maxSeals);
            string sealsCountText = $"{shownSeals} / {maxSeals}";

            string objective;
            Color objColor;
            BuildMorganaDuelObjective(out objective, out objColor);

            Color prev = GUI.color;
            GUI.color = new Color(prev.r, prev.g, prev.b, prev.a * introAlpha);

            MorganaGothicBarPainter.DrawGothicVioletBossBar(
                panelR,
                _whiteTex,
                GetMorganaBossTitle(),
                phaseBadge,
                sealsCountText,
                objective,
                objColor,
                shownSeals,
                maxSeals,
                _morganaPrevSealsForGhost,
                _morganaSealDamageGhostTimer,
                _morganaDuelPhase,
                _morganaHitFlashTimer,
                isInvuln,
                isDefeated,
                primary,
                secondary,
                accent,
                _morganaBossTitleStyle,
                _morganaPhaseBadgeStyle,
                _morganaSealCounterStyle,
                _morganaActRomanStyle,
                _morganaHintStyle);

            GUI.color = prev;
        }

        private void BuildMorganaDuelObjective(out string objective, out Color objColor)
        {
            int activeAnchors = CountActiveMorganaAnchors();
            int haveGirls = GetTotalGirls();
            int effectiveGirls = GetMorganaEffectiveRitualFollowers();
            int minReq = GetMorganaMinRitualFollowers();
            int critReq = GetMorganaCritRitualFollowers();

            if (_morganaMode == MorganaMode.DuelDefeat)
            {
                objective = CrimsonLoc.Pick6(
                    "L'ECLIPSE S'EFFONDRE ! VICTOIRE IMMINENTE !",
                    "THE ECLIPSE SHATTERS! VICTORY IMMINENT!",
                    "EL ECLIPSE SE DERRUMBA! VICTORIA INMINENTE!",
                    "DIE FINSTERNIS ZERBRICHT! SIEG STEHT BEVOR!",
                    "L'ECLISSI SI SPEZZA! VITTORIA IMMINENTE!",
                    "O ECLIPSE DESABA! VITORIA IMINENTE!");
                objColor = GameCatalog.Hex("#fde047");
            }
            else if (_morganaMode == MorganaMode.DuelIntro || _morganaMode == MorganaMode.PhaseTransition)
            {
                objective = CrimsonLoc.Pick6(
                    "MORGANA INVULNERABLE - ESQUIVE L'ONDE ET PREPARE-TOI !",
                    "MORGANA INVULNERABLE - DODGE THE WAVE AND GET READY!",
                    "MORGANA INVULNERABLE - ESQUIVA LA ONDA Y PREPARATE!",
                    "MORGANA UNVERWUNDBAR - WEICHE DER WELLE AUS!",
                    "MORGANA INVULNERABILE - SCHIVA L'ONDA E PREPARATI!",
                    "MORGANA INVULNERAVEL - DESVIE DA ONDA E PREPARE-SE!");
                objColor = GameCatalog.Hex("#e9d5ff");
            }
            else if (activeAnchors > 0 || IsAltarSealedByMorganaAnchors())
            {
                objective = CrimsonLoc.Pick6(
                    $"AUTEL SCELLE : BRISE {activeAnchors} ORBE(S) (Dash / Onde <= 7.5u / 0.55s)",
                    $"ALTAR SEALED: BREAK {activeAnchors} ORB(S) (Dash / Wave <= 7.5u / 0.55s)",
                    $"ALTAR SELLADO: ROMPE {activeAnchors} ORBE(S) (Dash / Onda <= 7.5u / 0.55s)",
                    $"ALTAR VERSIEGELT: BRICH {activeAnchors} ORB(S) (Dash / Welle <= 7.5u / 0.55s)",
                    $"ALTARE SIGILLATO: SPEZZA {activeAnchors} SFERE (Scatto / Onda <= 7.5u / 0.55s)",
                    $"ALTAR SELADO: QUEBRE {activeAnchors} ORBE(S) (Dash / Onda <= 7.5u / 0.55s)");
                objColor = GameCatalog.Hex("#fde047");
            }
            else if (effectiveGirls < minReq)
            {
                string bonusTxt = _morganaCounterStacks > 0
                    ? CrimsonLoc.Pick6(
                        $" (+{_morganaCounterStacks * 4} Contre)",
                        $" (+{_morganaCounterStacks * 4} Counter)",
                        $" (+{_morganaCounterStacks * 4} Contra)",
                        $" (+{_morganaCounterStacks * 4} Konter)",
                        $" (+{_morganaCounterStacks * 4} Contro)",
                        $" (+{_morganaCounterStacks * 4} Contra)")
                    : "";
                objective = CrimsonLoc.Pick6(
                    $"AUTEL LIBERE ! CORTEGE : {haveGirls}{bonusTxt} / {minReq} FIDELES (Critique : {critReq}+)",
                    $"ALTAR OPEN! COVEN: {haveGirls}{bonusTxt} / {minReq} FOLLOWERS (Critical: {critReq}+)",
                    $"ALTAR ABIERTO! SEQUITO: {haveGirls}{bonusTxt} / {minReq} FIELES (Critico: {critReq}+)",
                    $"ALTAR OFFEN! GEFOLGE: {haveGirls}{bonusTxt} / {minReq} ANHAENGER (Krit: {critReq}+)",
                    $"ALTARE LIBERO! CORTEO: {haveGirls}{bonusTxt} / {minReq} FEDELI (Critico: {critReq}+)",
                    $"ALTAR ABERTO! CORTEJO: {haveGirls}{bonusTxt} / {minReq} FIEIS (Critico: {critReq}+)");
                objColor = GameCatalog.Hex("#f9a8d4");
            }
            else
            {
                string sacKey = GetActionHint("sacrifice");
                bool critReady = effectiveGirls >= critReq;
                objective = critReady
                    ? CrimsonLoc.Pick6(
                        $"FRAPPE CRITIQUE (-2 SCEAUX) ! SACRIFIE A L'AUTEL [{sacKey}] ({effectiveGirls})",
                        $"CRITICAL STRIKE (-2 SEALS)! SACRIFICE AT ALTAR [{sacKey}] ({effectiveGirls})",
                        $"GOLPE CRITICO (-2 SELLOS)! SACRIFICA EN ALTAR [{sacKey}] ({effectiveGirls})",
                        $"KRIT-SCHLAG (-2 SIEGEL)! OPFERE AM ALTAR [{sacKey}] ({effectiveGirls})",
                        $"COLPO CRITICO (-2 SIGILLI)! SACRIFICA ALL'ALTARE [{sacKey}] ({effectiveGirls})",
                        $"GOLPE CRITICO (-2 SELOS)! SACRIFIQUE NO ALTAR [{sacKey}] ({effectiveGirls})")
                    : CrimsonLoc.Pick6(
                        $"FRAPPE PRETE ! REJOINS L'AUTEL [{sacKey}] ({effectiveGirls}/{minReq} | Crit {critReq}+)",
                        $"STRIKE READY! RETURN TO ALTAR [{sacKey}] ({effectiveGirls}/{minReq} | Crit {critReq}+)",
                        $"GOLPE LISTO! VE AL ALTAR [{sacKey}] ({effectiveGirls}/{minReq} | Crit {critReq}+)",
                        $"SCHLAG BEREIT! ZUM ALTAR [{sacKey}] ({effectiveGirls}/{minReq} | Krit {critReq}+)",
                        $"COLPO PRONTO! VAI ALL'ALTARE [{sacKey}] ({effectiveGirls}/{minReq} | Crit {critReq}+)",
                        $"GOLPE PRONTO! VOLTE AO ALTAR [{sacKey}] ({effectiveGirls}/{minReq} | Crit {critReq}+)");
                objColor = GameCatalog.Hex("#86efac");
            }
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
