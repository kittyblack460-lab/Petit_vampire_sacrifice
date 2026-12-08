using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // HUD GOTHIQUE DE MORGANA (100% RESPONSIVE UiW / UiH, ZERO EMOJI)
        // - Carte-titre plein ecran BOSS FINAL & Bannieres d'Actes (Phase II / III)
        // - Barre adaptative 6 ou 12 Sceaux groupes en 3 Actes (I | II | III)
        // - Ligne d'objectif dynamique (Ancres / Cortege / Frappe prete)
        // - Etiquettes monde (Morgana + Ancres) & marqueurs minimap
        // =====================================================================
        private bool _morganaHudStylesInit;
        private GUIStyle _morganaSpeakerStyle;
        private GUIStyle _morganaQuoteStyle;
        private GUIStyle _morganaSubStyle;
        private GUIStyle _morganaHintStyle;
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
                wordWrap = false
            };

            _morganaQuoteStyle = new GUIStyle(_boldStyle)
            {
                fontSize = 13,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = true
            };
            _morganaQuoteStyle.normal.textColor = GameCatalog.Hex("#fdf4ff");

            _morganaSubStyle = new GUIStyle(_keyStyle)
            {
                fontSize = 10,
                alignment = TextAnchor.MiddleRight,
                wordWrap = false
            };

            _morganaHintStyle = new GUIStyle(_smallStyle)
            {
                fontSize = 11,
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

            if (IsMorganaVisibleInWorld())
                DrawMorganaWorldTag();

            if (IsMorganaDuelActive())
                DrawMorganaAnchorWorldTags();

            if (_morganaDialogueTimer > 0.01f && !string.IsNullOrEmpty(_morganaDialogueText))
                DrawMorganaDialogueBanner();

            if (_morganaBannerTimer > 0.01f && !string.IsNullOrEmpty(_morganaBannerTitle))
                DrawMorganaCinematicTitleCard();
        }

        private void DrawMorganaWorldTag()
        {
            if (_cam == null) return;
            Vector2 uiPt = WorldToUiPoint(new Vector3(_morganaPos.x, _morganaPos.y + 2.50f, 0f));
            if (uiPt.x < -80f || uiPt.x > UiW + 80f || uiPt.y < -40f || uiPt.y > UiH + 40f) return;

            bool invuln = _morganaMode == MorganaMode.DuelIntro || _morganaMode == MorganaMode.PhaseTransition;
            bool stunned = _morganaStunTimer > 0f;
            float w = invuln ? 168f : 140f;
            float h = 20f;
            Rect r = new Rect(uiPt.x - w * 0.5f, uiPt.y - h * 0.5f, w, h);

            Color prev = GUI.color;
            GetMorganaThemeColors(out Color primary, out Color secondary, out Color accent);
            Color rim = stunned ? accent : ((_morganaDuelPhase >= 3 || _morganaActiveTauntStage >= 3) ? secondary : primary);
            GUI.color = new Color(0.08f, 0.02f, 0.14f, 0.86f);
            GUI.DrawTexture(r, _whiteTex);
            GUI.color = new Color(rim.r, rim.g, rim.b, 0.92f);
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, 1.5f), _whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.yMax - 1.5f, r.width, 1.5f), _whiteTex);

            string tag = stunned
                ? CrimsonLoc.Pick("MORGANA (ETOURDIE)", "MORGANA (STUNNED)", "MORGANA (ATURDIDA)")
                : (invuln
                    ? CrimsonLoc.Pick("MORGANA (INVULNERABLE)", "MORGANA (INVULNERABLE)", "MORGANA (INVULNERABLE)")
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

            for (int i = 0; i < _morganaAnchors.Count; i++)
            {
                MorganaEclipseAnchor a = _morganaAnchors[i];
                if (a == null || !a.Active) continue;

                Vector2 uiPt = WorldToUiPoint(new Vector3(a.Pos.x, a.Pos.y + 1.65f, 0f));
                if (uiPt.x < -70f || uiPt.x > UiW + 70f || uiPt.y < -30f || uiPt.y > UiH + 30f) continue;

                float w = 104f;
                float h = 18f;
                Rect r = new Rect(uiPt.x - w * 0.5f, uiPt.y - h * 0.5f, w, h);
                GUI.color = new Color(0.08f, 0.03f, 0.14f, 0.84f);
                GUI.DrawTexture(r, _whiteTex);
                GUI.color = new Color(accent.r, accent.g, accent.b, 0.88f);
                GUI.DrawTexture(new Rect(r.x, r.y, r.width, 1.2f), _whiteTex);
                GUI.DrawTexture(new Rect(r.x, r.yMax - 1.2f, r.width, 1.2f), _whiteTex);

                float prog = Mathf.Clamp01(a.CaptureTimer / MorganaAnchorStandDuration);
                if (prog > 0.02f)
                {
                    GUI.color = new Color(accent.r, accent.g, accent.b, 0.38f);
                    GUI.DrawTexture(new Rect(r.x + 1f, r.y + 1f, (r.width - 2f) * prog, r.height - 2f), _whiteTex);
                }

                GUI.color = Color.Lerp(primary, accent, 0.65f);
                string lbl = CrimsonLoc.Pick("ANCRE ECLIPSE", "ECLIPSE ANCHOR", "ANCLA ECLIPSE");
                GUI.Label(r, lbl, _morganaHintStyle);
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

            // Bandeau cinematographique sombre traversant tout l'ecran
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

            // Kicker superieur (BOSS FINAL / ACTE II / ACTE III)
            GUI.color = new Color(accent.r, accent.g, accent.b, alpha);
            GUI.Label(new Rect(20f, bandR.y + 12f + slideY * 0.5f, UiW - 40f, 22f), _morganaBannerKicker, _morganaBannerKickerStyle);

            // Titre principal avec ombre portee
            Rect titleR = new Rect(20f, bandR.y + 34f + slideY, UiW - 40f, 44f);
            GUI.color = new Color(0.02f, 0.00f, 0.04f, 0.90f * alpha);
            GUI.Label(new Rect(titleR.x + 2f, titleR.y + 2f, titleR.width, titleR.height), _morganaBannerTitle, _morganaBannerTitleStyle);
            GUI.color = Color.Lerp(GameCatalog.Hex("#fdf4ff"), accent, 0.25f) * new Color(1f, 1f, 1f, alpha);
            GUI.Label(titleR, _morganaBannerTitle, _morganaBannerTitleStyle);

            // Sous-titre des mecaniques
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
            float w = Mathf.Min(548f, UiW - 44f);
            float h = 72f;
            float x = cx - w * 0.5f;
            float baseY = IsMorganaDuelActive() ? 172f : 76f;
            float slide = (1f - fadeIn) * -16f;
            float y = baseY + slide;

            Rect panelR = new Rect(x, y, w, h);
            Color prev = GUI.color;

            GUI.color = new Color(0.07f, 0.02f, 0.12f, 0.92f * alpha);
            GUI.DrawTexture(panelR, _whiteTex);

            GetMorganaThemeColors(out Color primary, out Color secondary, out _);
            Color accent = _morganaDialogueFurious
                ? Color.Lerp(secondary, primary, 0.35f + 0.35f * Mathf.Sin(Time.unscaledTime * 7f))
                : primary;
            GUI.color = new Color(accent.r, accent.g, accent.b, 0.92f * alpha);
            GUI.DrawTexture(new Rect(panelR.x, panelR.y, panelR.width, 2f), _whiteTex);
            GUI.DrawTexture(new Rect(panelR.x, panelR.yMax - 2f, panelR.width, 2f), _whiteTex);
            GUI.DrawTexture(new Rect(panelR.x, panelR.y, 3f, panelR.height), _whiteTex);

            Rect portR = new Rect(panelR.x + 10f, panelR.y + 8f, 44f, 56f);
            GUI.color = new Color(0.14f, 0.04f, 0.24f, 0.92f * alpha);
            GUI.DrawTexture(portR, _whiteTex);
            GUI.color = new Color(accent.r, accent.g, accent.b, 0.70f * alpha);
            GUI.DrawTexture(new Rect(portR.x, portR.y, portR.width, 1.5f), _whiteTex);
            GUI.DrawTexture(new Rect(portR.x, portR.yMax - 1.5f, portR.width, 1.5f), _whiteTex);

            Sprite mSp = MorganaMageSprite.GetSprite(_morganaAnimFrame);
            if (mSp != null && mSp.texture != null)
            {
                GUI.color = new Color(1f, 1f, 1f, alpha);
                GUI.DrawTexture(new Rect(portR.x + 2f, portR.y + 2f, portR.width - 4f, portR.height - 4f), mSp.texture, ScaleMode.ScaleToFit);
            }

            float textX = portR.xMax + 12f;
            float textW = panelR.xMax - textX - 12f;

            GUI.color = new Color(accent.r, accent.g, accent.b, alpha);
            string speaker = IsMorganaDuelActive() ? GetMorganaBossTitle() : CrimsonLoc.Pick("MORGANA - SORCIERE LUNAIRE", "MORGANA - LUNAR WITCH", "MORGANA - BRUJA LUNAR");
            GUI.Label(new Rect(textX, panelR.y + 6f, textW * 0.58f, 18f), speaker, _morganaSpeakerStyle);

            if (!string.IsNullOrEmpty(_morganaDialogueSub))
            {
                GUI.color = new Color(0.95f, 0.80f, 0.45f, 0.90f * alpha);
                GUI.Label(new Rect(textX + textW * 0.40f, panelR.y + 6f, textW * 0.60f, 18f), _morganaDialogueSub, _morganaSubStyle);
            }

            GUI.color = new Color(0.99f, 0.95f, 1f, alpha);
            GUI.Label(new Rect(textX, panelR.y + 24f, textW, 42f), _morganaDialogueText, _morganaQuoteStyle);

            GUI.color = prev;
        }

        private void DrawMorganaDuelBar()
        {
            if (!IsMorganaDuelActive() || _isDead || _whiteTex == null) return;
            EnsureMorganaHudStyles();

            float shopW = GetDrawerWidth();
            float cx = Mathf.Lerp(UiW * 0.5f, (UiW - shopW) * 0.5f, EaseOutCubic(_drawerAnimT));
            float w = Mathf.Min(540f, UiW - 28f);
            float h = 90f;
            float x = cx - w * 0.5f;
            float y = 74f;

            Rect panelR = new Rect(x, y, w, h);
            Color prev = GUI.color;

            GUI.Box(panelR, GUIContent.none, _panelStyle);

            GetMorganaThemeColors(out Color primary, out Color secondary, out Color accent);
            float pulse = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 7f);
            Color rimCol = _morganaHitFlashTimer > 0f
                ? accent
                : (_morganaDuelPhase >= 3 ? secondary : primary);
            GUI.color = new Color(rimCol.r, rimCol.g, rimCol.b, pulse);
            GUI.DrawTexture(new Rect(x + 4f, y + 2f, w - 8f, 2f), _whiteTex);
            GUI.DrawTexture(new Rect(x + 4f, y + h - 4f, w - 8f, 2f), _whiteTex);

            // Ligne 1 : Titre thematique + Phase active
            GUI.color = GameCatalog.Hex("#f5d0fe");
            GUI.Label(new Rect(x + 14f, y + 6f, w - 138f, 20f), GetMorganaBossTitle(), _boldStyle);

            string phaseLbl;
            if (_morganaMode == MorganaMode.DuelDefeat)
                phaseLbl = CrimsonLoc.Pick("VAINCUE !", "DEFEATED!", "DERROTADA!");
            else if (_morganaMode == MorganaMode.DuelIntro || _morganaMode == MorganaMode.PhaseTransition)
                phaseLbl = CrimsonLoc.Pick("INVULNERABLE", "INVULNERABLE", "INVULNERABLE");
            else if (_morganaDuelPhase >= 3)
                phaseLbl = CrimsonLoc.Pick("ACTE III", "ACT III", "ACTO III");
            else if (_morganaDuelPhase == 2)
                phaseLbl = CrimsonLoc.Pick("ACTE II", "ACT II", "ACTO II");
            else
                phaseLbl = CrimsonLoc.Pick("ACTE I", "ACT I", "ACTO I");

            GUI.color = _morganaDuelPhase >= 3 ? secondary : accent;
            GUI.Label(new Rect(x + w - 122f, y + 6f, 110f, 20f), phaseLbl, _centerBoldStyle);

            // Ligne 2 : 6 ou 12 Sceaux groupes en 3 Actes (I | II | III)
            int maxSeals = Mathf.Max(3, _morganaShieldMaxSeals);
            int sealsPerAct = Mathf.Max(1, maxSeals / 3);
            float barX = x + 14f;
            float barY = y + 30f;
            float barW = w - 28f;
            float barH = 22f;
            float actGap = 10f;
            float segGap = maxSeals > 6 ? 3f : 5f;
            float totalGaps = actGap * 2f + segGap * (maxSeals - 3);
            float segW = Mathf.Max(8f, (barW - totalGaps) / maxSeals);

            float curX = barX;
            for (int i = 0; i < maxSeals; i++)
            {
                if (i > 0)
                    curX += (i % sealsPerAct == 0) ? actGap : segGap;

                Rect segR = new Rect(curX, barY, segW, barH);
                GUI.color = new Color(0.06f, 0.01f, 0.10f, 0.95f);
                GUI.DrawTexture(segR, _whiteTex);

                bool intact = i < _morganaShieldSeals && _morganaMode != MorganaMode.DuelDefeat;
                if (intact)
                {
                    int actIdx = i / sealsPerAct; // 0=P3(leftmost), 1=P2, 2=P1(rightmost)
                    Color fill = _morganaHitFlashTimer > 0f
                        ? accent
                        : (actIdx == 0
                            ? secondary
                            : (actIdx == 1 ? Color.Lerp(primary, secondary, 0.45f) : primary));
                    GUI.color = fill;
                    GUI.DrawTexture(new Rect(segR.x + 1.5f, segR.y + 1.5f, segR.width - 3f, segR.height - 3f), _whiteTex);
                    GUI.color = new Color(1f, 0.94f, 0.78f, 0.30f);
                    GUI.DrawTexture(new Rect(segR.x + 1.5f, segR.y + 1.5f, segR.width - 3f, 4f), _whiteTex);
                }
                else
                {
                    GUI.color = new Color(0.32f, 0.16f, 0.36f, 0.32f);
                    GUI.DrawTexture(new Rect(segR.x + 1.5f, segR.y + 1.5f, segR.width - 3f, segR.height - 3f), _whiteTex);
                }
                curX += segW;
            }

            GUI.color = Color.white;
            string shieldTxt = CrimsonLoc.Pick(
                $"SCEAUX LUNAIRES : {_morganaShieldSeals} / {maxSeals}   [ III | II | I ]",
                $"LUNAR SEALS: {_morganaShieldSeals} / {maxSeals}   [ III | II | I ]",
                $"SELLOS LUNARES: {_morganaShieldSeals} / {maxSeals}   [ III | II | I ]");
            GUI.Label(new Rect(barX, barY, barW, barH), shieldTxt, _centerBoldStyle);

            // Ligne 3 : Objectif dynamique en temps reel
            string objective;
            Color objColor;
            int activeAnchors = CountActiveMorganaAnchors();
            int haveGirls = GetTotalGirls();
            int effectiveGirls = GetMorganaEffectiveRitualFollowers();
            int minReq = GetMorganaMinRitualFollowers();
            int critReq = GetMorganaCritRitualFollowers();

            if (_morganaMode == MorganaMode.DuelDefeat)
            {
                objective = CrimsonLoc.Pick("L'ECLIPSE S'EFFONDRE ! VICTOIRE IMMINENTE !", "THE ECLIPSE SHATTERS! VICTORY IMMINENT!", "EL ECLIPSE SE DERRUMBA! VICTORIA INMINENTE!");
                objColor = GameCatalog.Hex("#fde047");
            }
            else if (_morganaMode == MorganaMode.DuelIntro || _morganaMode == MorganaMode.PhaseTransition)
            {
                objective = CrimsonLoc.Pick("MORGANA INVULNERABLE - ESQUIVE L'ONDE ET PREPARE-TOI !", "MORGANA INVULNERABLE - DODGE THE WAVE AND GET READY!", "MORGANA INVULNERABLE - ESQUIVA LA ONDA Y PREPARATE!");
                objColor = GameCatalog.Hex("#e9d5ff");
            }
            else if (activeAnchors > 0 || _morganaAltarSealed)
            {
                objective = CrimsonLoc.Pick(
                    $"AUTEL SCELLE : BRISE {activeAnchors} ANCRE(S) (Dash / Onde <= 7.5u / 0.55s dedans)",
                    $"ALTAR SEALED: BREAK {activeAnchors} ANCHOR(S) (Dash / Wave <= 7.5u / stand 0.55s)",
                    $"ALTAR SELLADO: ROMPE {activeAnchors} ANCLA(S) (Dash / Onda <= 7.5u / 0.55s dentro)");
                objColor = GameCatalog.Hex("#fde047");
            }
            else if (effectiveGirls < minReq)
            {
                string bonusTxt = _morganaCounterStacks > 0 ? $" (+{_morganaCounterStacks * 4} Contre)" : "";
                objective = CrimsonLoc.Pick(
                    $"AUTEL LIBERE ! CORTEGE : {haveGirls}{bonusTxt} / {minReq} FIDELES (Critique : {critReq}+)",
                    $"ALTAR OPEN! COVEN: {haveGirls}{bonusTxt} / {minReq} FOLLOWERS (Critical: {critReq}+)",
                    $"ALTAR ABIERTO! SEQUITO: {haveGirls}{bonusTxt} / {minReq} FIELES (Critico: {critReq}+)");
                objColor = GameCatalog.Hex("#f9a8d4");
            }
            else
            {
                bool critReady = effectiveGirls >= critReq;
                objective = critReady
                    ? CrimsonLoc.Pick(
                        $"FRAPPE CRITIQUE PRETE (-2 SCEAUX) ! SACRIFIE A L'AUTEL [{GetActionHint("sacrifice")}] ({effectiveGirls} fideles)",
                        $"CRITICAL STRIKE READY (-2 SEALS)! SACRIFICE AT ALTAR [{GetActionHint("sacrifice")}] ({effectiveGirls} followers)",
                        $"GOLPE CRITICO LISTO (-2 SELLOS)! SACRIFICA EN ALTAR [{GetActionHint("sacrifice")}] ({effectiveGirls} fieles)")
                    : CrimsonLoc.Pick(
                        $"FRAPPE PRETE ! REJOINS L'AUTEL [{GetActionHint("sacrifice")}] ({effectiveGirls}/{minReq} | Crit {critReq}+)",
                        $"STRIKE READY! RETURN TO ALTAR [{GetActionHint("sacrifice")}] ({effectiveGirls}/{minReq} | Crit {critReq}+)",
                        $"GOLPE LISTO! VE AL ALTAR [{GetActionHint("sacrifice")}] ({effectiveGirls}/{minReq} | Crit {critReq}+)");
                objColor = GameCatalog.Hex("#86efac");
            }

            GUI.color = objColor;
            GUI.Label(new Rect(x + 10f, y + 58f, w - 20f, 22f), objective, _morganaHintStyle);

            GUI.color = prev;
        }

        private void DrawMorganaMinimapMarker(float ix, float iy, float ih, float sx, float sy, float alphaMult)
        {
            if (_whiteTex == null) return;
            Color prev = GUI.color;

            // Marqueurs minimap des Ancres d'Eclipse actives (visibles partout pendant le duel)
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
