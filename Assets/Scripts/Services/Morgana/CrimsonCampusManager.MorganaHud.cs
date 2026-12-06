using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // HUD GOTHIQUE DE MORGANA (100% RESPONSIVE UiW / UiH, ZERO EMOJI)
        // - Bandeau de dialogue sarcastique avec portrait de Morgana
        // - Barre du Bouclier Lunaire pendant le Duel Final (4 Sceaux)
        // - Etiquette monde & marqueur minimap
        // =====================================================================
        private bool _morganaHudStylesInit;
        private GUIStyle _morganaSpeakerStyle;
        private GUIStyle _morganaQuoteStyle;
        private GUIStyle _morganaSubStyle;
        private GUIStyle _morganaHintStyle;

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
        }

        private void DrawMorganaHud()
        {
            if (_isDead || _showVictoryOverlay || IsVictorySequenceActive() || _whiteTex == null) return;
            EnsureMorganaHudStyles();

            if (IsMorganaVisibleInWorld())
                DrawMorganaWorldTag();

            if (_morganaDialogueTimer > 0.01f && !string.IsNullOrEmpty(_morganaDialogueText))
                DrawMorganaDialogueBanner();
        }

        private void DrawMorganaWorldTag()
        {
            if (_cam == null) return;
            Vector2 uiPt = WorldToUiPoint(new Vector3(_morganaPos.x, _morganaPos.y + 2.35f, 0f));
            if (uiPt.x < -80f || uiPt.x > UiW + 80f || uiPt.y < -40f || uiPt.y > UiH + 40f) return;

            float w = 136f;
            float h = 20f;
            Rect r = new Rect(uiPt.x - w * 0.5f, uiPt.y - h * 0.5f, w, h);

            Color prev = GUI.color;
            Color rim = (_morganaDuelPhase >= 3 || _morganaActiveTauntStage >= 3)
                ? GameCatalog.Hex("#ff4563")
                : GameCatalog.Hex("#c084fc");
            GUI.color = new Color(0.08f, 0.02f, 0.14f, 0.84f);
            GUI.DrawTexture(r, _whiteTex);
            GUI.color = new Color(rim.r, rim.g, rim.b, 0.90f);
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, 1.5f), _whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.yMax - 1.5f, r.width, 1.5f), _whiteTex);

            GUI.color = GameCatalog.Hex("#f5d0fe");
            GUI.Label(r, "MORGANA", _centerBoldStyle);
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
            float w = Mathf.Min(540f, UiW - 44f);
            float h = 72f;
            float x = cx - w * 0.5f;
            // Place proprement sous la barre de Morgana (ou sous la jauge 10T pendant les apparitions)
            float baseY = IsMorganaDuelActive() ? 162f : 76f;
            float slide = (1f - fadeIn) * -16f;
            float y = baseY + slide;

            Rect panelR = new Rect(x, y, w, h);
            Color prev = GUI.color;

            // Fond sombre violet-cramoisi gothique
            GUI.color = new Color(0.07f, 0.02f, 0.12f, 0.92f * alpha);
            GUI.DrawTexture(panelR, _whiteTex);

            Color accent = _morganaDialogueFurious
                ? Color.Lerp(GameCatalog.Hex("#ef1d42"), GameCatalog.Hex("#c084fc"), 0.35f + 0.35f * Mathf.Sin(Time.unscaledTime * 7f))
                : GameCatalog.Hex("#c084fc");
            GUI.color = new Color(accent.r, accent.g, accent.b, 0.92f * alpha);
            GUI.DrawTexture(new Rect(panelR.x, panelR.y, panelR.width, 2f), _whiteTex);
            GUI.DrawTexture(new Rect(panelR.x, panelR.yMax - 2f, panelR.width, 2f), _whiteTex);
            GUI.DrawTexture(new Rect(panelR.x, panelR.y, 3f, panelR.height), _whiteTex);

            // Portrait pixel-art de Morgana (sprite existant)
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

            // En-tete : Nom & sous-titre de phase
            float textX = portR.xMax + 12f;
            float textW = panelR.xMax - textX - 12f;

            GUI.color = new Color(accent.r, accent.g, accent.b, alpha);
            string speaker = CrimsonLoc.Pick(
                "MORGANA - SORCIERE LUNAIRE",
                "MORGANA - LUNAR WITCH",
                "MORGANA - BRUJA LUNAR");
            GUI.Label(new Rect(textX, panelR.y + 6f, textW * 0.56f, 18f), speaker, _morganaSpeakerStyle);

            if (!string.IsNullOrEmpty(_morganaDialogueSub))
            {
                GUI.color = new Color(0.95f, 0.80f, 0.45f, 0.90f * alpha);
                GUI.Label(new Rect(textX + textW * 0.42f, panelR.y + 6f, textW * 0.58f, 18f), _morganaDialogueSub, _morganaSubStyle);
            }

            // Citation sarcastique / furieuse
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
            float w = Mathf.Min(470f, UiW - 28f);
            float h = 80f;
            float x = cx - w * 0.5f;
            float y = 74f;

            Rect panelR = new Rect(x, y, w, h);
            Color prev = GUI.color;

            GUI.Box(panelR, GUIContent.none, _panelStyle);

            float pulse = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 7f);
            Color rimCol = _morganaHitFlashTimer > 0f
                ? GameCatalog.Hex("#fde047")
                : (_morganaDuelPhase >= 3 ? GameCatalog.Hex("#ef1d42") : GameCatalog.Hex("#c084fc"));
            GUI.color = new Color(rimCol.r, rimCol.g, rimCol.b, pulse);
            GUI.DrawTexture(new Rect(x + 4f, y + 2f, w - 8f, 2f), _whiteTex);
            GUI.DrawTexture(new Rect(x + 4f, y + h - 4f, w - 8f, 2f), _whiteTex);

            // Ligne 1 : Nom + Phase
            GUI.color = GameCatalog.Hex("#f5d0fe");
            string title = CrimsonLoc.Pick(
                "MORGANA - LA SORCIERE LUNAIRE",
                "MORGANA - THE LUNAR WITCH",
                "MORGANA - LA BRUJA LUNAR");
            GUI.Label(new Rect(x + 14f, y + 6f, w - 110f, 20f), title, _boldStyle);

            string phaseLbl = _morganaMode == MorganaMode.DuelDefeat
                ? CrimsonLoc.Pick("VAINCUE !", "DEFEATED!", "DERROTADA!")
                : (_morganaDuelPhase == 3
                    ? CrimsonLoc.Pick("PHASE III", "PHASE III", "FASE III")
                    : (_morganaDuelPhase == 2
                        ? CrimsonLoc.Pick("PHASE II", "PHASE II", "FASE II")
                        : CrimsonLoc.Pick("PHASE I", "PHASE I", "FASE I")));
            GUI.color = _morganaDuelPhase >= 3 ? GameCatalog.Hex("#ff4563") : GameCatalog.Hex("#f2cc72");
            GUI.Label(new Rect(x + w - 98f, y + 6f, 86f, 20f), phaseLbl, _centerBoldStyle);

            // Ligne 2 : 4 Segments du Bouclier Lunaire
            float barX = x + 14f;
            float barY = y + 30f;
            float barW = w - 28f;
            float barH = 20f;
            float gap = 6f;
            float segW = (barW - gap * (MorganaShieldMaxSeals - 1)) / MorganaShieldMaxSeals;

            for (int i = 0; i < MorganaShieldMaxSeals; i++)
            {
                Rect segR = new Rect(barX + i * (segW + gap), barY, segW, barH);
                GUI.color = new Color(0.06f, 0.01f, 0.10f, 0.95f);
                GUI.DrawTexture(segR, _whiteTex);

                bool intact = i < _morganaShieldSeals && _morganaMode != MorganaMode.DuelDefeat;
                if (intact)
                {
                    Color fill = _morganaHitFlashTimer > 0f
                        ? GameCatalog.Hex("#fde047")
                        : Color.Lerp(GameCatalog.Hex("#9333ea"), GameCatalog.Hex("#e11d48"), _morganaDuelPhase >= 3 ? 0.75f : 0.25f);
                    GUI.color = fill;
                    GUI.DrawTexture(new Rect(segR.x + 2f, segR.y + 2f, segR.width - 4f, segR.height - 4f), _whiteTex);
                    GUI.color = new Color(1f, 0.92f, 0.72f, 0.32f);
                    GUI.DrawTexture(new Rect(segR.x + 2f, segR.y + 2f, segR.width - 4f, 4f), _whiteTex);
                }
                else
                {
                    GUI.color = new Color(0.32f, 0.16f, 0.36f, 0.35f);
                    GUI.DrawTexture(new Rect(segR.x + 2f, segR.y + 2f, segR.width - 4f, segR.height - 4f), _whiteTex);
                }
            }

            GUI.color = Color.white;
            string shieldTxt = CrimsonLoc.Pick(
                $"BOUCLIER LUNAIRE : {_morganaShieldSeals} / {MorganaShieldMaxSeals}",
                $"LUNAR SHIELD: {_morganaShieldSeals} / {MorganaShieldMaxSeals}",
                $"ESCUDO LUNAR: {_morganaShieldSeals} / {MorganaShieldMaxSeals}");
            GUI.Label(new Rect(barX, barY, barW, barH), shieldTxt, _centerBoldStyle);

            // Ligne 3 : Indice concis (mecaniques du jeu)
            GUI.color = GameCatalog.Hex("#e9d5ff");
            string hint = CrimsonLoc.Pick(
                "Charme des etudiantes et sacrifie a l'Autel Cramoisi [F / Y] (6+ = -2 Sceaux !)",
                "Charm students and sacrifice at the Crimson Altar [F / Y] (6+ = -2 Seals!)",
                "Encanta estudiantes y sacrifica en el Altar Carmesi [F / Y] (6+ = -2 Sellos!)");
            GUI.Label(new Rect(x + 10f, y + 54f, w - 20f, 18f), hint, _morganaHintStyle);

            GUI.color = prev;
        }

        private void DrawMorganaMinimapMarker(float ix, float iy, float ih, float sx, float sy, float alphaMult)
        {
            if (!IsMorganaVisibleInWorld() || _whiteTex == null) return;

            Color prev = GUI.color;
            float mx = ix + _morganaPos.x * sx;
            float my = iy + ih - _morganaPos.y * sy;
            float wave = Mathf.Repeat(Time.unscaledTime * 2.1f, 1f);
            float ping = 6f + wave * 12f;

            GUI.color = new Color(0.75f, 0.35f, 0.98f, (1f - wave) * 0.80f * alphaMult);
            GUI.DrawTexture(new Rect(mx - ping * 0.5f, my - ping * 0.5f, ping, ping), _whiteTex);

            GUI.color = new Color(0.78f, 0.28f, 0.98f, alphaMult);
            GUI.DrawTexture(new Rect(mx - 4f, my - 4f, 8f, 8f), _whiteTex);
            GUI.color = new Color(0.99f, 0.88f, 0.45f, alphaMult);
            GUI.DrawTexture(new Rect(mx - 2f, my - 2f, 4f, 4f), _whiteTex);
            GUI.color = prev;
        }
    }
}
