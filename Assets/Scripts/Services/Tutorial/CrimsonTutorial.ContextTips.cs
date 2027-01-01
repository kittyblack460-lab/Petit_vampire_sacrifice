using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // MICRO-TUTOS CONTEXTUELS POST-TUTORIEL ("JUST-IN-TIME")
        // Bit 0: SuperPowerReady | Bit 1: SuperPowerSwitch | Bit 2: BloodMoon
        // Bits 3-5 : clarte de la progression (voir CrimsonTutorial.ProgressTips.cs)
        // =====================================================================
        private const int ContextTipBitSuperPowerReady = 1 << 0;
        private const int ContextTipBitSuperPowerSwitch = 1 << 1;
        private const int ContextTipBitBloodMoon = 1 << 2;
        private const float ContextTipDurationSec = 6.5f;

        private enum TutorialContextTipKind
        {
            None = 0,
            SuperPowerReady = 1,
            SuperPowerSwitch = 2,
            BloodMoon = 3,
            RunRestart = 4,
            AscendReady = 5,
            DeathRisk = 6
        }

        private TutorialContextTipKind _contextTipActive;
        private float _contextTipTimer;
        private float _contextTipAnimT;
        private bool _contextTipPrevBloodMoonActive;
        private bool _contextTipInit;

        private void ResetTutorialContextTipsSession()
        {
            _contextTipActive = TutorialContextTipKind.None;
            _contextTipTimer = 0f;
            _contextTipAnimT = 0f;
            _contextTipPrevBloodMoonActive = _state != null && _state.moonTimeLeft > 0f;
            _contextTipInit = true;
        }

        private bool IsTutorialContextTipSeen(int bit)
        {
            return _state != null && (_state.tutorialContextTipsSeen & bit) != 0;
        }

        private void MarkTutorialContextTipSeen(int bit)
        {
            if (_state == null) return;
            if ((_state.tutorialContextTipsSeen & bit) == 0)
                _state.tutorialContextTipsSeen |= bit;
        }

        private void TryTriggerContextTip(TutorialContextTipKind kind, int bit)
        {
            if (_touchMode || _state == null || IsTutorialContextTipSeen(bit)) return;
            MarkTutorialContextTipSeen(bit);
            _contextTipActive = kind;
            _contextTipTimer = ContextTipDurationSec;
            _contextTipAnimT = 0f;
        }

        private void DismissActiveContextTip()
        {
            _contextTipActive = TutorialContextTipKind.None;
            _contextTipTimer = 0f;
            _contextTipAnimT = 0f;
        }

        private void NotifyContextTipSuperPowerPurchased(int ownedCount)
        {
            if (_state == null) return;
            if (ownedCount == 1)
                TryTriggerContextTip(TutorialContextTipKind.SuperPowerReady, ContextTipBitSuperPowerReady);
            else if (ownedCount >= 2)
                TryTriggerContextTip(TutorialContextTipKind.SuperPowerSwitch, ContextTipBitSuperPowerSwitch);
        }

        private void NotifyContextTipSuperPowerUsed()
        {
            if (_state == null) return;
            MarkTutorialContextTipSeen(ContextTipBitSuperPowerReady);
            if (_contextTipActive == TutorialContextTipKind.SuperPowerReady)
                DismissActiveContextTip();
        }

        private void NotifyContextTipSuperPowerCycled()
        {
            if (_state == null) return;
            MarkTutorialContextTipSeen(ContextTipBitSuperPowerSwitch);
            if (_contextTipActive == TutorialContextTipKind.SuperPowerSwitch)
                DismissActiveContextTip();
        }

        private void UpdateTutorialContextTips(float udt, bool inDrawer)
        {
            if (_state == null) return;

            bool bloodMoonNow = _state.moonTimeLeft > 0f;
            if (!_contextTipInit)
            {
                _contextTipPrevBloodMoonActive = bloodMoonNow;
                _contextTipInit = true;
            }
            else if (bloodMoonNow && !_contextTipPrevBloodMoonActive && !IsMorganaDuelActive())
            {
                TryTriggerContextTip(TutorialContextTipKind.BloodMoon, ContextTipBitBloodMoon);
            }
            _contextTipPrevBloodMoonActive = bloodMoonNow;

            if (!inDrawer) TryTriggerProgressTips();

            if (_contextTipActive == TutorialContextTipKind.None) return;

            if (_isDead || _showVictoryOverlay || IsAscensionAnimActive())
            {
                DismissActiveContextTip();
                return;
            }

            if (ShouldDrawTutorialOverlay())
                return;

            _contextTipAnimT = Mathf.MoveTowards(_contextTipAnimT, 1f, udt * 5.2f);
            if (!inDrawer)
            {
                _contextTipTimer -= udt;
                if (_contextTipTimer <= 0f)
                    DismissActiveContextTip();
            }
        }

        private bool ShouldDrawTutorialContextTip()
        {
            return _state != null
                && _contextTipActive != TutorialContextTipKind.None
                && !ShouldDrawTutorialOverlay()
                && !_isDead
                && !_paused
                && !_showConfirmModal
                && !_showMapSelectorModal
                && !_showWardrobeModal
                && !_showVictoryOverlay
                && !IsVictorySequenceActive()
                && !IsAscensionAnimActive();
        }

        private Rect GetTutorialContextTipRect()
        {
            if (!ShouldDrawTutorialContextTip())
                return Rect.zero;

            if (_touchMode) return GetTouchTutorialRect(false, true);
            Rect dock = GetBottomDockRect();
            float slide = EaseOutCubic(Mathf.Clamp01(_contextTipAnimT));
            float drawerEase = EaseOutCubic(_drawerAnimT);
            float shopW = GetDrawerWidth();
            float availW = Mathf.Lerp(HudSafeW - 24f, Mathf.Max(280f, HudSafeW - shopW - 26f), drawerEase);

            bool isBloodMoon = _contextTipActive == TutorialContextTipKind.BloodMoon;
            float targetW = isBloodMoon || IsProgressTip(_contextTipActive) ? 452f : 368f;
            float pillW = Mathf.Min(targetW, availW);
            float pillH = isBloodMoon ? 60f : 56f;

            float cx = dock.x + dock.width * 0.5f;
            float minX = HudLeft + 12f;
            float maxX = Mathf.Max(minX, HudRight - shopW * drawerEase - pillW - 14f);
            float px = Mathf.Clamp(cx - pillW * 0.5f, minX, maxX);
            float py = dock.y - pillH - 12f + (1f - slide) * 14f;

            if (HasAnySuperPowerOwned())
            {
                Rect spRect = GetSuperPowersDockRect();
                Rect candidate = new Rect(px, py, pillW, pillH);
                if (spRect.width > 1f && spRect.Overlaps(candidate))
                    py = Mathf.Max(14f, spRect.y - pillH - 10f);
            }

            return new Rect(px, py, pillW, pillH);
        }

        private void DrawTutorialContextTip()
        {
            if (!ShouldDrawTutorialContextTip())
                return;

            if (!_stylesInit) InitStyles();
            EnsureTutorialVisualStyles();

            Rect r = GetTutorialContextTipRect();
            if (r.width <= 1f || r.height <= 1f) return;

            float slide = EaseOutCubic(Mathf.Clamp01(_contextTipAnimT));
            float fadeOut = Mathf.Clamp01(_contextTipTimer / 0.55f);
            float alpha = slide * fadeOut;
            if (alpha <= 0.01f) return;

            Color accent = _contextTipActive == TutorialContextTipKind.BloodMoon
                ? GameCatalog.Hex("#fb7185")
                : _contextTipActive == TutorialContextTipKind.DeathRisk ? GameCatalog.Hex("#ff8095")
                : (_contextTipActive == TutorialContextTipKind.SuperPowerSwitch
                    ? GameCatalog.Hex("#38bdf8")
                    : GameCatalog.Hex("#f2cc72"));

            Color prev = GUI.color;
            float pulse = 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 6f);

            GUI.color = new Color(accent.r, accent.g, accent.b, 0.14f * pulse * alpha);
            GUI.DrawTexture(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), _whiteTex);

            GUI.color = new Color(1f, 1f, 1f, 0.96f * alpha);
            GUI.Box(r, GUIContent.none, _panelStyle);

            GUI.color = new Color(accent.r, accent.g, accent.b, pulse * alpha);
            GUI.DrawTexture(new Rect(r.x + 2f, r.y + 3f, 3f, r.height - 6f), _whiteTex);

            // Bouton discret [x]
            GUI.color = new Color(1f, 1f, 1f, 0.85f * alpha);
            if (_touchMode) EnsureTouchTutorialStyles();
            Rect close = _touchMode ? new Rect(r.xMax - 64f, r.center.y - 27f, 54f, 54f)
                : new Rect(r.xMax - 26f, r.y + 6f, 20f, 19f);
            if (GUI.Button(close, "x", _touchMode ? _touchTutorialClose : _btnDarkStyle))
            {
                DismissActiveContextTip();
                GUI.color = prev;
                return;
            }

            if (_touchMode && !IsProgressTip(_contextTipActive))
            {
                if (_contextTipActive == TutorialContextTipKind.BloodMoon)
                {
                    DrawTouchTutorialContent(r, TutorialPromptAction.None, "moon",
                        CrimsonLoc.Pick6("Lune de sang", "Blood Moon", "Luna de sangre", "Blutmond", "Luna di sangue", "Lua de sangue"),
                        CrimsonLoc.Pick6("Sang et vitesse x2, loups enragés", "Double blood and speed, enraged wolves", "Doble sangre y velocidad, lobos furiosos",
                            "Blut und Tempo x2, wütende Wölfe", "Sangue e velocità x2, lupi furiosi", "Sangue e velocidade x2, lobos furiosos"), accent, alpha);
                }
                else
                {
                    bool ready = _contextTipActive == TutorialContextTipKind.SuperPowerReady;
                    DrawTouchTutorialContent(r, ready ? TutorialPromptAction.SuperPower : TutorialPromptAction.CycleSuperPower,
                        "star", ready
                            ? CrimsonLoc.Pick6("Touche Super pour lancer ton pouvoir", "Tap Super to use your power", "Toca Super para usar tu poder",
                                "Tippe für deine Kraft auf Super", "Tocca Super per usare il potere", "Toque em Super para usar seu poder")
                            : CrimsonLoc.Pick6("Touche >> pour changer de pouvoir", "Tap >> to switch powers", "Toca >> para cambiar de poder",
                                "Tippe zum Wechseln der Kraft auf >>", "Tocca >> per cambiare potere", "Toque em >> para trocar de poder"),
                        null, accent, alpha);
                }
            }
            else if (_contextTipActive == TutorialContextTipKind.BloodMoon)
            {
                TutorialFlowNode[] moonNodes =
                {
                    new TutorialFlowNode
                    {
                        IconKey = "moon",
                        Label = CrimsonLoc.Pick("Lune 100%", "Moon 100%", "Luna 100%"),
                        Accent = GameCatalog.Hex("#fb7185")
                    },
                    new TutorialFlowNode
                    {
                        IconKey = "blood_anim",
                        Label = CrimsonLoc.Pick("x2 Sang & Vitesse", "x2 Blood & Speed", "x2 Sangre y Vel."),
                        Accent = GameCatalog.Hex("#f2cc72")
                    },
                    new TutorialFlowNode
                    {
                        IconKey = "wolf",
                        Label = CrimsonLoc.Pick("Loups enrages !", "Enraged wolves!", "Lobos furiosos!"),
                        Accent = GameCatalog.Hex("#ff4563")
                    }
                };
                Rect stripR = new Rect(r.x + 10f, r.y + 12f, r.width - 42f, 32f);
                DrawTutorialFlowNodesStrip(moonNodes, stripR, accent, alpha);
            }
            else if (IsProgressTip(_contextTipActive))
            {
                DrawProgressTipContent(r, accent, alpha);
            }
            else
            {
                InputPromptProfile profile = CrimsonInputPrompt.Resolve(_usingGamepad, GamepadVectorDiagram.PreviewStyleMode);
                TutorialPromptAction action = _contextTipActive == TutorialContextTipKind.SuperPowerReady
                    ? TutorialPromptAction.SuperPower
                    : TutorialPromptAction.CycleSuperPower;
                string label = _contextTipActive == TutorialContextTipKind.SuperPowerReady
                    ? CrimsonLoc.Pick("Active ton Super Pouvoir !", "Activate your Super Power!", "Activa tu Super Poder!")
                    : CrimsonLoc.Pick("Change de pouvoir", "Switch power", "Cambia de poder");

                Rect promptArea = new Rect(r.x + 10f, r.y + 5f, Mathf.Min(140f, r.width * 0.42f), r.height - 12f);
                float usedW = TutorialInputPromptWidget.DrawAnimatedPrompt(promptArea, action, profile, accent, alpha, null);
                float textX = usedW > 1f ? promptArea.x + usedW + 8f : r.x + 14f;
                Rect textR = new Rect(textX, r.y + (r.height - 26f) * 0.5f, Mathf.Max(60f, r.xMax - textX - 32f), 24f);
                DrawShadowedLabel(textR, label, _boldStyle, new Color(accent.r, accent.g, accent.b, alpha), 0.86f * alpha);
            }

            // Fine barre de duree restante en bas de la pilule
            float frac = Mathf.Clamp01(_contextTipTimer / ContextTipDurationSec);
            Rect barR = new Rect(r.x + 10f, r.yMax - 5f, r.width - 20f, 2.5f);
            GUI.color = new Color(0.10f, 0.04f, 0.12f, 0.85f * alpha);
            GUI.DrawTexture(barR, _whiteTex);
            GUI.color = new Color(accent.r, accent.g, accent.b, 0.90f * alpha);
            GUI.DrawTexture(new Rect(barR.x, barR.y, barR.width * frac, barR.height), _whiteTex);

            GUI.color = prev;
        }
    }
}
