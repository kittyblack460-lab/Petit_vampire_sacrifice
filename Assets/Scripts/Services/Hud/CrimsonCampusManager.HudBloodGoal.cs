using System;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // CURSEUR DE PROGRESSION SANG JUSQU'A 10T (OBJECTIF FINAL DE LA RUN)
        // =====================================================================
        private static readonly double[] BloodGoalMilestoneValues = { 0.0, 1e3, 1e6, 1e9, 1e12, 1e13 };
        private static readonly string[] BloodGoalMilestoneLabels = { "0", "1K", "1M", "1B", "1T", "10T" };

        private float _displayedBloodGoalFrac;
        private float _bloodGoalPulseT;
        private int _lastBloodGoalMilestoneIdx;
        private bool _bloodGoalStylesInit;
        private GUIStyle _bloodGoalLeftStyle;
        private GUIStyle _bloodGoalRightStyle;
        private GUIStyle _bloodGoalTickStyle;

        private void EnsureBloodGoalStyles()
        {
            if (_bloodGoalStylesInit || !_stylesInit) return;
            _bloodGoalStylesInit = true;

            _bloodGoalLeftStyle = new GUIStyle(_keyStyle)
            {
                fontSize = 12,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                clipping = TextClipping.Clip
            };

            _bloodGoalRightStyle = new GUIStyle(_keyStyle)
            {
                fontSize = 12,
                alignment = TextAnchor.MiddleRight,
                wordWrap = false,
                clipping = TextClipping.Clip
            };

            _bloodGoalTickStyle = new GUIStyle(_keyStyle)
            {
                fontSize = 10,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                clipping = TextClipping.Overflow,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
        }

        private static int CalcBloodGoalMilestoneIndex(double runBlood)
        {
            int idx = 0;
            for (int i = 1; i < BloodGoalMilestoneValues.Length; i++)
            {
                if (runBlood >= BloodGoalMilestoneValues[i]) idx = i;
                else break;
            }
            return idx;
        }

        private void ResetBloodGoalVisualState()
        {
            double rb = _state != null ? _state.runBlood : 0.0;
            _displayedBloodGoalFrac = CrimsonBalance.CalcBloodGoalProgress01(rb);
            _lastBloodGoalMilestoneIdx = CalcBloodGoalMilestoneIndex(rb);
            _bloodGoalPulseT = 0f;
        }

        private void UpdateBloodGoal(float dt)
        {
            if (_state == null) return;

            float udt = Mathf.Min(0.06f, Time.unscaledDeltaTime);
            float targetFrac = CrimsonBalance.CalcBloodGoalProgress01(_state.runBlood);
            _displayedBloodGoalFrac = Mathf.Lerp(_displayedBloodGoalFrac, targetFrac, Mathf.Min(1f, udt * 9f));
            if (Mathf.Abs(_displayedBloodGoalFrac - targetFrac) < 0.001f)
                _displayedBloodGoalFrac = targetFrac;

            if (_bloodGoalPulseT > 0f)
                _bloodGoalPulseT = Mathf.Max(0f, _bloodGoalPulseT - udt * 1.8f);

            int milestoneIdx = CalcBloodGoalMilestoneIndex(_state.runBlood);
            if (milestoneIdx > _lastBloodGoalMilestoneIdx)
            {
                _lastBloodGoalMilestoneIdx = milestoneIdx;
                _bloodGoalPulseT = 1f;

                if (milestoneIdx >= 1 && milestoneIdx < BloodGoalMilestoneLabels.Length - 1)
                {
                    string lbl = BloodGoalMilestoneLabels[milestoneIdx];
                    _audio?.Play("woo");
                    ShowToast(CrimsonLoc.Pick6(
                        $"Palier de Sang atteint : {lbl} / 10T !",
                        $"Blood milestone reached: {lbl} / 10T!",
                        $"Meta de Sangre alcanzada: {lbl} / 10T!",
                        $"Blut-Etappe erreicht: {lbl} / 10T!",
                        $"Traguardo di Sangue raggiunto: {lbl} / 10T!",
                        $"Meta de Sangue alcancada: {lbl} / 10T!"));
                }
            }
            else if (milestoneIdx < _lastBloodGoalMilestoneIdx)
            {
                _lastBloodGoalMilestoneIdx = milestoneIdx;
            }

            bool isExtraMap = IsNgPlusMapActive();
            if (!isExtraMap)
                CheckMorganaProgressTaunts(targetFrac);

            if (!_isDead && !_state.eternalNightAchieved && !IsVictorySequenceActive() && _state.runBlood >= CrimsonBalance.BloodGoalTarget)
            {
                if (!IsMorganaDuelActive())
                {
                    TryStartMorganaFinalDuel();
                }
            }
        }

        private Rect GetBloodGoalBarRect()
        {
            float shopW = GetDrawerWidth();
            float drawerEase = EaseOutCubic(_drawerAnimT);
            float cx = Mathf.Lerp(HudCenterX, HudLeft + (HudSafeW - shopW) * 0.5f, drawerEase);
            float introSlide = (1f - EaseOutCubic(_hudIntroT)) * -64f;

            float minX = GetTopLeftHudRect().xMax + 14f;
            float minimapLeft = HudRight - 14f - 136f;
            float drawerLeft = Mathf.Min(HudRight - shopW * drawerEase - 16f, GetMinimapRect().x - 10f);
            float maxRight = Mathf.Lerp(minimapLeft, drawerLeft, drawerEase) - 12f;

            float availW = Mathf.Max(220f, maxRight - minX);
            float w = Mathf.Min(440f, availW);
            float h = 54f;
            float x = cx - w * 0.5f;
            if (minX + w <= maxRight)
                x = Mathf.Clamp(x, minX, maxRight - w);
            else
                x = Mathf.Max(HudLeft + 14f, maxRight - w);

            return new Rect(x, 14f + introSlide, w, h);
        }

        private void DrawBloodGoalCursorBar()
        {
            if (_state == null || _showVictoryOverlay || IsMorganaDuelActive() || _bossActive) return;
            EnsureBloodGoalStyles();

            Rect r = GetBloodGoalBarRect();
            float hov = TrackHudHover("hud_blood_goal_10t", r, true);
            GUI.Box(r, GUIContent.none, _panelStyle);
            if (hov > 0.01f) DrawBloodyHoverOverlay(r, hov * 0.50f, false);

            if (_state.eternalNightAchieved && GUI.Button(r, GUIContent.none, GUIStyle.none))
            {
                OpenVictoryOverlayModal();
                _drawerOpen = false;
                _audio?.Play("click");
            }

            Color prev = GUI.color;
            bool won = _state.eternalNightAchieved || _state.runBlood >= CrimsonBalance.BloodGoalTarget;
            float frac = won ? 1f : Mathf.Clamp01(_displayedBloodGoalFrac);

            // Fin liseret superieur sang -> or
            Color accent = won
                ? GameCatalog.Hex("#fde047")
                : Color.Lerp(GameCatalog.Hex("#e11d48"), GameCatalog.Hex("#f2cc72"), frac * 0.65f);
            GUI.color = new Color(accent.r, accent.g, accent.b, 0.88f + _bloodGoalPulseT * 0.12f);
            GUI.DrawTexture(new Rect(r.x + 6f, r.y + 2f, r.width - 12f, 2f), _whiteTex);

            // Lune cible ancree a droite du conduit liquide
            float moonSize = 32f;
            Rect moonR = new Rect(r.xMax - moonSize - 9f, r.y + 10f, moonSize, moonSize);

            // Texte principal au-dessus du conduit liquide
            string curTxt = GameCatalog.FormatNumber(_state.runBlood);
            string leftTxt = CrimsonLoc.Pick6(
                $"{curTxt} / 10T Sang",
                $"{curTxt} / 10T Blood",
                $"{curTxt} / 10T Sangre",
                $"{curTxt} / 10T Blut",
                $"{curTxt} / 10T Sangue",
                $"{curTxt} / 10T Sangue");
            GUI.color = won
                ? GameCatalog.Hex("#fde047")
                : Color.Lerp(GameCatalog.Hex("#f5e6e8"), GameCatalog.Hex("#ff8095"), _bloodGoalPulseT * 0.6f);
            GUI.Label(new Rect(r.x + 30f, r.y + 3f, Mathf.Max(90f, moonR.x - (r.x + 88f)), 17f), leftTxt, _bloodGoalLeftStyle);

            string rightTxt = IsMorganaDuelActive()
                ? "MORGANA!"
                : (won
                    ? CrimsonLoc.Pick("10T !", "10T!", "10T!")
                    : $"{Mathf.RoundToInt(frac * 100f)}%");
            GUI.color = IsMorganaDuelActive()
                ? GameCatalog.Hex("#d8b4fe")
                : (won ? GameCatalog.Hex("#fde047") : GameCatalog.Hex("#f2cc72"));
            GUI.Label(new Rect(moonR.x - 68f, r.y + 3f, 60f, 17f), rightTxt, _bloodGoalRightStyle);

            // Source de sang animee a gauche du conduit
            HudBloodDropPainter.DrawAnimatedBlood(
                new Rect(r.x + 9f, r.y + 16f, 19f, 19f),
                _whiteTex,
                1f,
                Mathf.Max(_bloodPopT, _bloodGoalPulseT),
                true,
                false,
                0.2f);

            // Conduit de sang liquide anime qui coule jusqu'a la Lune a droite
            float tubeX = r.x + 30f;
            float tubeW = Mathf.Max(100f, (moonR.x + 4f) - tubeX);
            float tubeY = r.y + 21f;
            float tubeH = 14f;
            Rect tubeR = new Rect(tubeX, tubeY, tubeW, tubeH);

            int segments = BloodGoalMilestoneLabels.Length - 1;
            HudBloodLiquidGaugePainter.DrawLiquidBloodToMoon(
                tubeR,
                moonR,
                _whiteTex,
                frac,
                _bloodGoalPulseT,
                won,
                segments);

            // Etiquettes de paliers bien espacees sous le grand conduit (0 -> 1K -> 1M -> 1B -> 1T -> 10T)
            float innerX = tubeR.x + 1.5f;
            float innerW = tubeR.width - 3f;
            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments;
                float mx = innerX + innerW * t;
                bool reached = _state.runBlood >= BloodGoalMilestoneValues[i] && (i == 0 ? _state.runBlood > 0.0 : true);

                GUI.color = reached ? GameCatalog.Hex("#f2cc72") : new Color(0.74f, 0.64f, 0.74f, 0.88f);
                float lblW = 32f;
                float lx = mx - lblW * 0.5f;
                if (i == 0) lx = innerX - 4f;
                else if (i == segments) lx = moonR.center.x - lblW * 0.5f;
                GUI.Label(new Rect(lx, r.yMax - 15f, lblW, 13f), BloodGoalMilestoneLabels[i], _bloodGoalTickStyle);
            }

            GUI.color = prev;
        }
    }
}
