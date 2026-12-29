using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Redesigned Premium Victory Overlay (Retina UiW x UiH, zero emoji, 6 languages):
    /// - Smooth cascade entrance with deterministic drifting golden embers/petals around the sarcophagus border
    /// - Balanced 2-column layout: Animated Reward Showcase Medallion (left) + Royal Rank Seal &amp; 2x3 Stat Grid (right)
    /// - Full Mouse + Keyboard + Multi-OS Gamepad navigation across all 5 actions via CrimsonGamepad.
    /// </summary>
    public partial class CrimsonCampusManager
    {
        private static readonly string[] VictoryActionIds =
        {
            "victory_ngplus",
            "victory_wardrobe",
            "victory_continue",
            "victory_replay",
            "victory_newgame"
        };

        private float _victoryOverlayOpenElapsed;
        private int _victoryFocusIdx;
        private float _victoryPadRepeatTimer;
        private bool _victoryRunIsNewBestTime;
        private bool _victoryRunIsNewBestBlood;
        private Vector2 _victoryLastHoverMousePos;

        private bool _vicStylesInit;
        private GUIStyle _vicTitleStyle;
        private GUIStyle _vicSubStyle;
        private GUIStyle _vicRankStyle;
        private GUIStyle _vicRankSubStyle;
        private GUIStyle _vicRecordBadgeStyle;
        private GUIStyle _vicStatValStyle;
        private GUIStyle _vicStatLblStyle;
        private GUIStyle _vicStatSubStyle;
        private GUIStyle _vicRewardTitleStyle;
        private GUIStyle _vicRewardDescStyle;
        private GUIStyle _vicHintStyle;

        private void CaptureVictoryRunRecords()
        {
            if (_state == null)
            {
                _victoryRunIsNewBestTime = false;
                _victoryRunIsNewBestBlood = false;
                return;
            }

            _victoryRunIsNewBestTime = _state.runSurvivalTimeSec > 1f
                && (_state.bestVictoryRunTimeSec <= 0.1f || _state.runSurvivalTimeSec < _state.bestVictoryRunTimeSec);
            _victoryRunIsNewBestBlood = _state.runBlood > 0.0 && _state.runBlood >= _state.bestRunBlood;

            if (_victoryRunIsNewBestTime)
                _state.bestVictoryRunTimeSec = _state.runSurvivalTimeSec;
        }

        private void OpenVictoryOverlayModal()
        {
            _showVictoryOverlay = true;
            _victoryOverlayOpenElapsed = 0f;
            _victoryFocusIdx = 0;
            _victoryPadRepeatTimer = 0.22f;
            _pointerTarget = null;
            _audio?.Play("victory_overlay_chime");
        }

        private void UpdateVictoryOverlay(float udt)
        {
            if (!_showVictoryOverlay) return;
            float step = Mathf.Min(0.06f, Mathf.Max(0f, udt));
            _victoryOverlayOpenElapsed += step;
            if (_victoryPadRepeatTimer > 0f)
                _victoryPadRepeatTimer = Mathf.Max(0f, _victoryPadRepeatTimer - step);
        }

        private void HandleVictoryOverlayInput()
        {
            if (!_showVictoryOverlay || _state == null) return;
            if (_showConfirmModal || _modalClosedThisFrame || _victoryOverlayOpenElapsed < 0.28f) return;

            bool padCancel = PadDown(PadButton.B) || PadDown(PadButton.Start);
            if (Input.GetKeyDown(KeyCode.Escape) || padCancel)
            {
                if (padCancel) _usingGamepad = true;
                ExecuteVictoryOverlayAction(2);
                return;
            }

            Vector2 stick = CrimsonGamepad.MoveVector;
            int navH = 0;
            int navV = 0;

            bool padLeft = PadDown(PadButton.DpadLeft);
            bool padRight = PadDown(PadButton.DpadRight);
            bool padUp = PadDown(PadButton.DpadUp);
            bool padDown = PadDown(PadButton.DpadDown);
            if (padLeft || padRight || padUp || padDown) _usingGamepad = true;

            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.Q) || padLeft)
            { navH = -1; _victoryPadRepeatTimer = 0.22f; }
            else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D) || padRight)
            { navH = 1; _victoryPadRepeatTimer = 0.22f; }
            else if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.Z) || padUp)
            { navV = -1; _victoryPadRepeatTimer = 0.22f; }
            else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S) || padDown)
            { navV = 1; _victoryPadRepeatTimer = 0.22f; }
            else
            {
                float ax = Mathf.Abs(stick.x);
                float ay = Mathf.Abs(stick.y);
                if (ax > 0.55f || ay > 0.55f)
                {
                    _usingGamepad = true;
                    if (_victoryPadRepeatTimer <= 0f)
                    {
                        if (ax >= ay) navH = stick.x > 0f ? 1 : -1;
                        else navV = stick.y > 0f ? -1 : 1;
                        _victoryPadRepeatTimer = 0.20f;
                    }
                }
                else
                {
                    _victoryPadRepeatTimer = 0f;
                }
            }

            if (navH != 0 || navV != 0)
            {
                int prevIdx = _victoryFocusIdx;
                if (navH != 0)
                {
                    _victoryFocusIdx = _victoryFocusIdx <= 1
                        ? (_victoryFocusIdx == 0 ? 1 : 0)
                        : 2 + (((_victoryFocusIdx - 2) + navH + 3) % 3);
                }
                else
                {
                    _victoryFocusIdx = _victoryFocusIdx <= 1
                        ? (_victoryFocusIdx == 0 ? 2 : 4)
                        : (_victoryFocusIdx <= 3 ? 0 : 1);
                }

                if (_victoryFocusIdx != prevIdx)
                    _audio?.Play("click");
            }

            bool padConfirm = PadDown(PadButton.A);
            if (padConfirm) _usingGamepad = true;
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) ||
                Input.GetKeyDown(KeyCode.Space) || padConfirm)
            {
                ExecuteVictoryOverlayAction(_victoryFocusIdx);
            }
        }

        private void ExecuteVictoryOverlayAction(int actionIdx)
        {
            if (_state == null) return;
            _audio?.Play("click");

            switch (actionIdx)
            {
                case 0: // Post-Game: 3 Extra Maps
                    _showVictoryOverlay = false;
                    _state.victoryModalDismissed = true;
                    _state.gameCompletedOnce = true;
                    SaveGame(false);
                    OpenMapSelectorModal();
                    break;

                case 1: // Wardrobe: Equip Reward
                    _showVictoryOverlay = false;
                    _state.victoryModalDismissed = true;
                    SaveGame(false);
                    OpenWardrobeModal(returnToPause: false);
                    break;

                case 2: // Continue (Eternal Night)
                    _showVictoryOverlay = false;
                    _state.victoryModalDismissed = true;
                    _state.ngPlusActive = false;
                    InitNgPlusForActiveMap();
                    SaveGame(false);
                    ShowToast(VictoryRunRankHelper.GetEternalNightActiveToast());
                    break;

                case 3: // Replay Ending Animation
                    _showVictoryOverlay = false;
                    _victoryIsReplay = true;
                    StartVictoryInGameSequence(_lastCompletedVictoryEnding);
                    break;

                case 4: // New Game
                    OpenConfirm(
                        T("Reinitialiser ?"),
                        T("Tout effacer (Sang, Meute, Ameliorations et Roses) pour repartir de zero ?"),
                        () =>
                        {
                            _showVictoryOverlay = false;
                            ResetEverythingInternal();
                            ShowToast(T("Partie reinitialisee."));
                        });
                    break;
            }
        }

        private void EnsureVictoryOverlayStyles()
        {
            if (_vicStylesInit && _vicRankStyle != null) return;

            GUIStyle baseLbl = GUI.skin != null ? GUI.skin.label : GUIStyle.none;
            Font display = _gothicDisplayFont ?? _gothicBodyBoldFont ?? (baseLbl != null ? baseLbl.font : null);
            Font bodyBold = _gothicBodyBoldFont ?? _gothicBodyFont ?? display;
            Font body = _gothicBodyFont ?? bodyBold;

            _vicTitleStyle = MakeVicStyle(baseLbl, display, 24, TextAnchor.MiddleCenter, false, true);
            _vicSubStyle = MakeVicStyle(baseLbl, bodyBold, 13, TextAnchor.MiddleCenter, false, false);
            _vicRankStyle = MakeVicStyle(baseLbl, display, 30, TextAnchor.MiddleCenter, false, true);
            _vicRankSubStyle = MakeVicStyle(baseLbl, bodyBold, 13, TextAnchor.MiddleLeft, false, false);
            _vicRecordBadgeStyle = MakeVicStyle(baseLbl, bodyBold, 10, TextAnchor.MiddleCenter, false, false);
            _vicStatValStyle = MakeVicStyle(baseLbl, bodyBold, 15, TextAnchor.MiddleLeft, false, false);
            _vicStatLblStyle = MakeVicStyle(baseLbl, bodyBold, 10, TextAnchor.MiddleLeft, false, false);
            _vicStatSubStyle = MakeVicStyle(baseLbl, body, 10, TextAnchor.MiddleLeft, false, false);
            _vicRewardTitleStyle = MakeVicStyle(baseLbl, bodyBold, 12, TextAnchor.MiddleCenter, false, false);
            _vicRewardDescStyle = MakeVicStyle(baseLbl, body, 12, TextAnchor.UpperCenter, true, false);
            _vicHintStyle = MakeVicStyle(baseLbl, body, 11, TextAnchor.MiddleCenter, false, false);
            _vicStylesInit = true;
        }

        private static GUIStyle MakeVicStyle(
            GUIStyle baseLbl, Font font, int size, TextAnchor align, bool wrap, bool overflow)
        {
            GUIStyle s = new GUIStyle(baseLbl)
            {
                font = font,
                fontStyle = font != null ? FontStyle.Normal : FontStyle.Bold,
                fontSize = size,
                alignment = align,
                wordWrap = wrap,
                clipping = overflow ? TextClipping.Overflow : TextClipping.Clip
            };
            s.normal.textColor = Color.white;
            return s;
        }

        private void DrawEternalVictoryOverlay()
        {
            EnsureEternalMoonStyles();

            // 1. Seal break top banner (preserved cleanly from Eternal Moon)
            if (_sealBreakBannerTimer > 0f && !string.IsNullOrEmpty(_sealBreakBannerText))
            {
                float alpha = Mathf.Clamp01(_sealBreakBannerTimer * 1.3f) * Mathf.Clamp01((4.2f - _sealBreakBannerTimer) * 4.0f);
                float bw = Mathf.Min(440f, UiW - 32f);
                Rect br = new Rect((UiW - bw) * 0.5f, _bossActive ? 138f : 116f, bw, 44f);

                Color prev = GUI.color;
                GUI.color = new Color(0.95f, 0.80f, 0.35f, 0.30f * alpha);
                GUI.DrawTexture(new Rect(br.x - 3f, br.y - 3f, br.width + 6f, br.height + 6f), _whiteTex);
                GUI.color = new Color(1f, 1f, 1f, alpha * 0.96f);
                GUI.Box(br, GUIContent.none, _panelStyle);
                GUI.color = new Color(0.96f, 0.82f, 0.42f, alpha);
                GUI.DrawTexture(new Rect(br.x + 4f, br.y + 2f, br.width - 8f, 2f), _whiteTex);
                GUI.DrawTexture(new Rect(br.x + 4f, br.yMax - 4f, br.width - 8f, 2f), _whiteTex);
                GUI.Label(new Rect(br.x + 14f, br.y + 4f, br.width - 28f, br.height - 8f), _sealBreakBannerText, _moonBannerStyle);
                GUI.color = prev;
            }

            if (!_showVictoryOverlay || _state == null || _whiteTex == null) return;
            EnsureVictoryOverlayStyles();

            VictorySummaryData summary = VictoryRunRankHelper.Evaluate(
                _state, _lastCompletedVictoryEnding, _victoryRunIsNewBestTime, _victoryRunIsNewBestBlood);

            float t = _victoryOverlayOpenElapsed;
            float uTime = Time.unscaledTime;
            float fadeIn = EaseOutCubic(Mathf.Clamp01(t / 0.36f));
            float modalScale = Mathf.Lerp(0.94f, 1.0f, EaseOutCubic(Mathf.Clamp01(t / 0.42f)));
            float countT = EaseOutCubic(Mathf.Clamp01((t - 0.25f) / 0.65f));

            Color prevC = GUI.color;
            bool prevEnabled = GUI.enabled;
            if (_showConfirmModal || _paused) GUI.enabled = false;

            // 2. Deep nocturnal backdrop + deterministic drifting embers/petals
            GUI.color = new Color(0.03f, 0.01f, 0.07f, 0.90f * fadeIn);
            GUI.DrawTexture(new Rect(0f, 0f, UiW, UiH), _whiteTex);

            float w = Mathf.Min(740f, UiW - 28f);
            float h = Mathf.Min(548f, UiH - 22f);
            Rect r = new Rect((UiW - w) * 0.5f, (UiH - h) * 0.5f, w, h);

            DrawVictoryDriftingEmbers(r, uTime, fadeIn);

            Matrix4x4 prevMat = GUI.matrix;
            GUIUtility.ScaleAroundPivot(new Vector2(modalScale, modalScale), new Vector2(UiW * 0.5f, UiH * 0.5f));
            try
            {
                float glowPulse = 0.22f + 0.14f * Mathf.Sin(uTime * 3.2f);
                GUI.color = new Color(0.95f, 0.78f, 0.38f, glowPulse * fadeIn);
                GUI.DrawTexture(new Rect(r.x - 5f, r.y - 5f, r.width + 10f, r.height + 10f), _whiteTex);

                GUI.color = new Color(1f, 1f, 1f, fadeIn);
                DrawSarcophagusPanel(r, showTopCrest: true, showCornerSkulls: true, showBotGem: true, showCross: false, velvetDarkenAlpha: 0.44f);

                // 3. Header
                float padX = 22f;
                float innerW = w - padX * 2f;
                float headerY = r.y + 18f;

                _vicTitleStyle.fontSize = w < 640f ? 20 : 24;
                DrawShadowedLabel(new Rect(r.x + padX, headerY, innerW, 30f), summary.Title, _vicTitleStyle, GameCatalog.Hex("#f2cc72"), 0.92f);
                DrawShadowedLabel(new Rect(r.x + padX, headerY + 29f, innerW, 20f), summary.Subtitle, _vicSubStyle, GameCatalog.Hex("#fb7185"), 0.85f);
                DrawVictoryGoldDivider(new Rect(r.x + padX + 18f, headerY + 54f, innerW - 36f, 6f), fadeIn, uTime);

                // 4. Balanced 2-Column Center
                float contentTop = headerY + 66f;
                float row2Y = r.yMax - 60f;
                float row1Y = row2Y - 48f;
                float contentH = Mathf.Max(220f, (row1Y - 12f) - contentTop);
                const float colGap = 14f;
                float leftW = Mathf.Round((innerW - colGap) * 0.38f);
                float rightW = innerW - colGap - leftW;

                Rect leftCol = new Rect(r.x + padX, contentTop, leftW, contentH);
                Rect rightCol = new Rect(leftCol.xMax + colGap, contentTop, rightW, contentH);

                DrawVictoryShowcaseColumn(leftCol, summary, uTime, fadeIn);
                DrawVictoryStatsColumn(rightCol, summary, countT, t, uTime, fadeIn);

                // 5. Action Buttons + Bottom Hint Strip
                DrawVictoryOverlayButtons(r, padX, innerW, row1Y, row2Y, summary, fadeIn);

                GUI.color = new Color(0.84f, 0.72f, 0.78f, 0.80f * fadeIn);
                GUI.Label(new Rect(r.x + padX, r.yMax - 24f, innerW, 18f), VictoryRunRankHelper.GetOverlayHintText(_usingGamepad), _vicHintStyle);
            }
            finally
            {
                GUI.matrix = prevMat;
                GUI.enabled = prevEnabled;
                GUI.color = prevC;
            }
        }

        private void DrawVictoryDriftingEmbers(Rect modalR, float uTime, float fadeIn)
        {
            const int emberCount = 22;
            Color goldA = GameCatalog.Hex("#fde047");
            Color goldB = GameCatalog.Hex("#f2cc72");
            Color roseCol = GameCatalog.Hex("#fb7185");

            for (int i = 0; i < emberCount; i++)
            {
                float seed = i * 1.73205f + 0.41f;
                float speed = 0.14f + (i % 5) * 0.045f;
                float life = Mathf.Repeat(uTime * speed + seed * 0.37f, 1f);
                float alpha = Mathf.Sin(life * Mathf.PI) * 0.72f * fadeIn;
                if (alpha <= 0.02f) continue;

                float baseX = i >= 16
                    ? Mathf.Lerp(modalR.x + 20f, modalR.xMax - 20f, (i - 16) / 5f)
                    : ((i % 2 == 0)
                        ? Mathf.Max(8f, modalR.x - 14f - (i % 4) * 18f)
                        : Mathf.Min(UiW - 8f, modalR.xMax + 14f + (i % 4) * 18f));

                float sway = Mathf.Sin(uTime * (1.5f + (i % 3) * 0.4f) + seed * 3.1f) * 12f;
                float yStart = i >= 16 ? modalR.y + 16f : modalR.yMax + 10f;
                float ySpan = i >= 16 ? 78f : modalR.height * 0.92f;
                float sz = (i % 3 == 0) ? 4f : 2.5f;
                Color col = (i % 4 == 0) ? roseCol : ((i % 2 == 0) ? goldA : goldB);

                GUI.color = new Color(col.r, col.g, col.b, alpha);
                GUI.DrawTexture(new Rect(baseX + sway - sz * 0.5f, yStart - life * ySpan - sz * 0.5f, sz, sz), _whiteTex);
            }
        }

        private void DrawVictoryGoldDivider(Rect divR, float fadeIn, float uTime)
        {
            float cy = Mathf.Round(divR.center.y);
            float cx = Mathf.Round(divR.center.x);
            float pulse = 0.72f + 0.28f * Mathf.Sin(uTime * 3.6f);

            GUI.color = new Color(0.84f, 0.64f, 0.28f, 0.55f * fadeIn);
            GUI.DrawTexture(new Rect(divR.x, cy, divR.width, 1f), _whiteTex);
            GUI.color = new Color(0.98f, 0.86f, 0.48f, 0.85f * fadeIn * pulse);
            GUI.DrawTexture(new Rect(cx - divR.width * 0.24f, cy, divR.width * 0.48f, 1.5f), _whiteTex);

            GUI.color = new Color(0.98f, 0.85f, 0.42f, 0.95f * fadeIn);
            GUI.DrawTexture(new Rect(cx - 3f, cy - 2f, 6f, 5f), _whiteTex);
            GUI.color = new Color(0.86f, 0.14f, 0.30f, 0.95f * fadeIn);
            GUI.DrawTexture(new Rect(cx - 1.5f, cy - 1f, 3f, 3f), _whiteTex);
        }

        private void DrawVictoryShowcaseColumn(Rect colR, VictorySummaryData summary, float uTime, float fadeIn)
        {
            GUI.color = new Color(0.06f, 0.02f, 0.10f, 0.90f * fadeIn);
            GUI.DrawTexture(colR, _whiteTex);

            Color goldBorder = GameCatalog.Hex("#d4a44a");
            DrawOutlineRect(colR, new Color(goldBorder.r, goldBorder.g, goldBorder.b, 0.72f * fadeIn), 1.5f);
            DrawOutlineRect(
                new Rect(colR.x + 4f, colR.y + 4f, colR.width - 8f, colR.height - 8f),
                new Color(0.82f, 0.14f, 0.30f, 0.34f * fadeIn), 1f);

            float stageH = Mathf.Clamp(colR.height * 0.56f, 124f, 192f);
            Rect stageR = new Rect(colR.x + 10f, colR.y + 10f, colR.width - 20f, stageH);

            GUI.color = new Color(0.04f, 0.01f, 0.07f, 0.75f * fadeIn);
            GUI.DrawTexture(stageR, _whiteTex);

            float haloPulse = 0.82f + 0.18f * Mathf.Sin(uTime * 3.1f);
            bool isSolar = _lastCompletedVictoryEnding == VictoryEndingKind.BallroomSolarAscension;
            Sprite glowOuterSp = VfxSpriteAtlas.GetSoftGlowSprite(
                isSolar ? "vic_halo_solar" : "vic_halo_crimson",
                isSolar ? GameCatalog.Hex("#fde047") : GameCatalog.Hex("#d91e3a"), 64);
            Sprite glowInnerSp = VfxSpriteAtlas.GetSoftGlowSprite("vic_halo_gold", GameCatalog.Hex("#f2cc72"), 64);

            float haloSz = Mathf.Min(stageR.width, stageR.height) * 0.96f * haloPulse;
            if (glowOuterSp != null)
            {
                GUI.color = new Color(1f, 1f, 1f, 0.42f * fadeIn);
                DrawSpriteUi(new Rect(stageR.center.x - haloSz * 0.5f, stageR.center.y - haloSz * 0.5f, haloSz, haloSz), glowOuterSp, 1f, false);
            }
            if (glowInnerSp != null)
            {
                float innerSz = haloSz * 0.62f;
                GUI.color = new Color(1f, 1f, 1f, 0.34f * fadeIn);
                DrawSpriteUi(new Rect(stageR.center.x - innerSz * 0.5f, stageR.center.y - innerSz * 0.5f, innerSz, innerSz), glowInnerSp, 1f, false);
            }

            // Rising golden sparkle motes inside medallion
            int spanW = Mathf.Max(20, Mathf.RoundToInt(stageR.width - 28f));
            for (int i = 0; i < 8; i++)
            {
                float p = Mathf.Repeat(uTime * (0.28f + (i % 3) * 0.09f) + i * 0.29f, 1f);
                float mx = stageR.x + 14f + ((i * 37) % spanW) + Mathf.Sin(uTime * 2.3f + i) * 5f;
                float my = stageR.yMax - 8f - p * (stageR.height - 16f);
                GUI.color = new Color(0.99f, 0.88f, 0.48f, Mathf.Sin(p * Mathf.PI) * 0.78f * fadeIn);
                GUI.DrawTexture(new Rect(mx, my, 2.5f, 2.5f), _whiteTex);
            }

            GUI.color = new Color(1f, 1f, 1f, fadeIn);
            DrawVictoryRewardSprite(stageR, uTime);

            // Golden Reward Badge pill
            Rect badgeR = new Rect(colR.x + 12f, stageR.yMax + 8f, colR.width - 24f, 24f);
            GUI.color = new Color(0.22f, 0.14f, 0.05f, 0.92f * fadeIn);
            GUI.DrawTexture(badgeR, _whiteTex);
            DrawOutlineRect(badgeR, new Color(0.95f, 0.80f, 0.42f, 0.85f * fadeIn), 1f);
            GUI.color = new Color(1f, 1f, 1f, fadeIn);
            DrawShadowedLabel(badgeR, summary.RewardBadge, _vicRewardTitleStyle, GameCatalog.Hex("#fde047"), 0.85f);

            // Wrapped Permanent Bonus description
            float descY = badgeR.yMax + 8f;
            Rect descR = new Rect(colR.x + 12f, descY, colR.width - 24f, Mathf.Max(34f, colR.yMax - descY - 10f));
            GUI.color = new Color(0.95f, 0.90f, 0.92f, 0.94f * fadeIn);
            GUI.Label(descR, summary.RewardDesc, _vicRewardDescStyle);
        }

        // Le nouveau vampire plane ailes ouvertes dans le medaillon ; false si ses planches ne servent pas
        private bool TryDrawVictoryKingArt(Rect stageR, float uTime, float bob, bool crown, bool gold)
        {
            if (!VampireCoronationArt.Available) return false;
            Color tint = GUI.color;
            Sprite sp = VampireAnimArt.Get(VampireCoronationArt.GetClip(crown, gold), VampireCoronationArt.LoopFrame(uTime));
            VampireCoronationArt.FitLoop(new Rect(stageR.x + 5f, stageR.y + 8f, stageR.width - 10f, stageR.height - 16f), out float scale, out float feetY);
            DrawWardrobeDashSprite(sp, false, stageR.center.x, feetY + bob * 0.6f, scale, tint);
            return true;
        }

        private void DrawVictoryRewardSprite(Rect stageR, float uTime)
        {
            float bob = Mathf.Sin(uTime * 3.0f) * 4.5f;
            bool hasHair = _state.upgrades != null && _state.upgrades.Contains("hair");
            bool hasFangs = _state.upgrades != null && _state.upgrades.Contains("fangs");

            switch (_lastCompletedVictoryEnding)
            {
                case VictoryEndingKind.CloisterBloodFountains:
                {
                    int frame = Mathf.FloorToInt(uTime * 3.0f) % 2;
                    Sprite catSp = CompanionSpriteService.GetNightmareCatSprite(frame, true);
                    DrawSpriteUi(new Rect(stageR.x + 18f, stageR.y + 18f + bob * 0.6f, stageR.width - 36f, stageR.height - 32f), catSp, 0.82f, false);
                    break;
                }

                case VictoryEndingKind.AlleysBlackRoses:
                {
                    Texture2D roseTex = PixelSpriteFactory.GetUiIcon("prestige");
                    if (roseTex != null)
                        GUI.DrawTexture(new Rect(stageR.center.x - 19f, stageR.center.y - 19f + bob * 0.4f, 38f, 38f), roseTex, ScaleMode.ScaleToFit);

                    float rx = stageR.width * 0.30f;
                    float ry = stageR.height * 0.25f;
                    float batSz = Mathf.Clamp(stageR.width * 0.30f, 44f, 64f);
                    for (int i = 0; i < 3; i++)
                    {
                        float ang = uTime * 2.15f + i * (Mathf.PI * 2f / 3f);
                        float bx = stageR.center.x + Mathf.Cos(ang) * rx;
                        float by = stageR.center.y + Mathf.Sin(ang) * ry;
                        Sprite batSp = CompanionSpriteService.GetRoyalBatSprite(Mathf.FloorToInt(uTime * 11f + i) % 4);
                        DrawSpriteUi(new Rect(bx - batSz * 0.5f, by - batSz * 0.5f, batSz, batSz), batSp, 1f, Mathf.Sin(ang) > 0f);
                    }
                    break;
                }

                case VictoryEndingKind.BallroomSolarAscension:
                {
                    int frame = Mathf.FloorToInt(uTime * 5.2f) % 4;
                    VampireAppearance baseApp = WardrobeCatalog.BuildAppearance(_state);
                    VampireAppearance goldApp = new VampireAppearance(
                        "golden_gothic", baseApp.HairStyleId, baseApp.HairColorId, baseApp.ShowCrown,
                        baseApp.HeadAccessoryId, baseApp.FaceAccessoryId, baseApp.NeckAccessoryId,
                        baseApp.EyeColorId, baseApp.AuraColorId);
                    if (TryDrawVictoryKingArt(stageR, uTime, bob, _state.vampireKingUnlocked && baseApp.ShowCrown, true)) break;
                    Sprite solarSp = VampireCoronationSpriteService.GetLevitatingKingSprite(
                        hasHair, true, hasFangs, true, baseApp.ShowCrown, true, frame, goldApp);
                    DrawSpriteUi(new Rect(stageR.x + 8f, stageR.y + 6f + bob, stageR.width - 16f, stageR.height - 12f), solarSp, 0.92f, false);
                    break;
                }

                default: // MorganaKingCoronation
                {
                    int frame = Mathf.FloorToInt(uTime * 5.0f) % 4;
                    VampireAppearance app = WardrobeCatalog.BuildAppearance(_state);
                    if (TryDrawVictoryKingArt(stageR, uTime, bob, true, false)) break;
                    Sprite kingSp = VampireCoronationSpriteService.GetLevitatingKingSprite(
                        hasHair, true, hasFangs, true, true, app.OutfitId == "golden_gothic", frame, app);
                    DrawSpriteUi(new Rect(stageR.x + 8f, stageR.y + 6f + bob, stageR.width - 16f, stageR.height - 12f), kingSp, 0.92f, false);
                    break;
                }
            }
        }

        private void DrawVictoryStatsColumn(
            Rect colR, VictorySummaryData summary, float countT, float elapsed, float uTime, float fadeIn)
        {
            // A. Ornate Royal Rank Seal + New Record badges
            Rect rankR = new Rect(colR.x, colR.y, colR.width, 68f);
            GUI.color = new Color(0.08f, 0.02f, 0.11f, 0.92f * fadeIn);
            GUI.DrawTexture(rankR, _whiteTex);
            DrawOutlineRect(rankR, new Color(summary.RankColor.r, summary.RankColor.g, summary.RankColor.b, 0.72f * fadeIn), 1.5f);

            Rect sealR = new Rect(rankR.x + 8f, rankR.y + 7f, 54f, 54f);
            GUI.color = new Color(0.14f, 0.04f, 0.12f, 0.96f * fadeIn);
            GUI.DrawTexture(sealR, _whiteTex);
            DrawOutlineRect(sealR, new Color(summary.RankColor.r, summary.RankColor.g, summary.RankColor.b, 0.92f * fadeIn), 1.5f);
            GUI.color = new Color(1f, 1f, 1f, fadeIn);
            DrawShadowedLabel(sealR, summary.RankGrade, _vicRankStyle, summary.RankColor, 0.95f);

            float infoX = sealR.xMax + 12f;
            float infoW = rankR.xMax - infoX - 10f;
            GUI.color = new Color(0.84f, 0.72f, 0.78f, 0.88f * fadeIn);
            GUI.Label(new Rect(infoX, rankR.y + 9f, infoW, 16f), VictoryRunRankHelper.GetRankHeaderLabel(), _vicStatLblStyle);
            GUI.color = new Color(1f, 1f, 1f, fadeIn);
            DrawShadowedLabel(new Rect(infoX, rankR.y + 25f, infoW, 22f), summary.RankSubtitle, _vicRankSubStyle, summary.RankColor, 0.85f);

            float badgeX = infoX;
            float badgeY = rankR.y + 47f;
            float recAlpha = (0.80f + 0.20f * Mathf.Sin(uTime * 6.0f)) * fadeIn;
            if (summary.IsNewBestTime)
            {
                Rect bR = new Rect(badgeX, badgeY, Mathf.Min(156f, infoW * 0.52f), 16f);
                DrawVictoryRecordPill(bR, VictoryRunRankHelper.GetNewBestTimeBadge(), recAlpha);
                badgeX = bR.xMax + 6f;
            }
            if (summary.IsNewBestBlood)
            {
                float remW = Mathf.Max(80f, rankR.xMax - badgeX - 8f);
                DrawVictoryRecordPill(new Rect(badgeX, badgeY, Mathf.Min(136f, remW), 16f), VictoryRunRankHelper.GetNewBestBloodBadge(), recAlpha);
            }

            // B. 2x3 Grid of 6 Illustrated Stat Tiles
            float gridTop = rankR.yMax + 10f;
            float gridH = Mathf.Max(130f, colR.yMax - gridTop);
            const float gap = 8f;
            float tileW = (colR.width - gap) * 0.5f;
            float tileH = (gridH - gap * 2f) / 3f;

            string fmtRun = FormatSurvivalTime(_state.runSurvivalTimeSec * countT, false);
            string fmtTotal = FormatPlayTime(_state.totalPlayTimeSec);

            for (int i = 0; i < 6; i++)
            {
                int col = i % 2;
                int row = i / 2;
                Rect tileR = new Rect(colR.x + col * (tileW + gap), gridTop + row * (tileH + gap), tileW, tileH);
                VictoryStatTileData tile = VictoryRunRankHelper.BuildStatTile(i, _state, summary, countT, fmtRun, fmtTotal);
                DrawVictoryStatTile(tileR, tile, i, elapsed, fadeIn);
            }
        }

        private void DrawVictoryRecordPill(Rect r, string text, float alpha)
        {
            GUI.color = new Color(0.32f, 0.22f, 0.04f, 0.94f * alpha);
            GUI.DrawTexture(r, _whiteTex);
            DrawOutlineRect(r, new Color(0.99f, 0.88f, 0.30f, 0.95f * alpha), 1f);
            GUI.color = new Color(1f, 0.94f, 0.56f, alpha);
            GUI.Label(r, text, _vicRecordBadgeStyle);
        }

        private void DrawVictoryStatTile(Rect tileR, VictoryStatTileData tile, int index, float elapsed, float fadeIn)
        {
            float a = fadeIn * EaseOutCubic(Mathf.Clamp01((elapsed - (0.12f + index * 0.05f)) / 0.28f));
            if (a <= 0.01f) return;

            GUI.color = new Color(0.08f, 0.03f, 0.12f, 0.88f * a);
            GUI.DrawTexture(tileR, _whiteTex);
            DrawOutlineRect(tileR, new Color(0.80f, 0.62f, 0.32f, 0.34f * a), 1f);

            float iconBoxSz = Mathf.Clamp(tileR.height - 20f, 26f, 34f);
            Rect iconBox = new Rect(tileR.x + 8f, tileR.y + (tileR.height - iconBoxSz) * 0.5f, iconBoxSz, iconBoxSz);
            GUI.color = new Color(0.14f, 0.05f, 0.17f, 0.92f * a);
            GUI.DrawTexture(iconBox, _whiteTex);
            DrawOutlineRect(iconBox, new Color(0.86f, 0.68f, 0.34f, 0.42f * a), 1f);

            Texture2D iconTex = PixelSpriteFactory.GetUiIcon(tile.IconKey);
            if (iconTex != null)
            {
                GUI.color = new Color(1f, 1f, 1f, a);
                GUI.DrawTexture(new Rect(iconBox.x + 4f, iconBox.y + 4f, iconBox.width - 8f, iconBox.height - 8f), iconTex, ScaleMode.ScaleToFit);
            }

            float tx = iconBox.xMax + 8f;
            float tw = tileR.xMax - tx - 6f;
            float topY = tileR.y + Mathf.Max(4f, (tileR.height - 48f) * 0.5f);

            GUI.color = new Color(0.80f, 0.68f, 0.74f, 0.90f * a);
            GUI.Label(new Rect(tx, topY, tw, 14f), tile.Label, _vicStatLblStyle);
            GUI.color = new Color(1f, 1f, 1f, a);
            DrawShadowedLabel(new Rect(tx, topY + 13f, tw, 20f), tile.Value, _vicStatValStyle, tile.ValueColor, 0.85f);
            GUI.color = new Color(0.68f, 0.58f, 0.66f, 0.88f * a);
            GUI.Label(new Rect(tx, topY + 33f, tw, 14f), tile.Subtext, _vicStatSubStyle);
        }

        private void DrawVictoryOverlayButtons(
            Rect modalR, float padX, float innerW, float row1Y, float row2Y, VictorySummaryData summary, float fadeIn)
        {
            const float row1H = 42f;
            const float row2H = 34f;
            const float gap1 = 12f;
            const float gap2 = 10f;

            float halfW = (innerW - gap1) * 0.5f;
            float thirdW = (innerW - gap2 * 2f) / 3f;

            Event ev = Event.current;
            bool overlayInteractive = !_showConfirmModal && !_paused;
            bool checkMouseHover = overlayInteractive && !_usingGamepad && _victoryOverlayOpenElapsed >= 0.44f
                && ev != null && ev.type == EventType.Repaint
                && (ev.mousePosition - _victoryLastHoverMousePos).sqrMagnitude >= 4f;
            if (checkMouseHover) _victoryLastHoverMousePos = ev.mousePosition;

            GUI.color = new Color(1f, 1f, 1f, fadeIn);
            Color focusGold = GameCatalog.Hex("#fde047");

            for (int i = 0; i < 5; i++)
            {
                Rect br = GetVictoryActionButtonRect(i, modalR.x + padX, innerW, row1Y, row2Y, row1H, row2H, halfW, thirdW, gap1, gap2);
                if (checkMouseHover && br.Contains(ev.mousePosition))
                    _victoryFocusIdx = i;

                GUIStyle style = i == 0 ? _btnGoldStyle
                    : (i == 1 || i == 3 ? _btnPurpleStyle : (i == 2 ? _btnDarkStyle : _btnRedStyle));
                string label = VictoryRunRankHelper.GetActionButtonLabel(i, summary.ExtraMapsCleared);
                bool clicked = DrawBloodyButton(VictoryActionIds[i], br, label, style, overlayInteractive);

                if (i == 0)
                    DrawExtraMapProgressPips(br, fadeIn);

                if (i == _victoryFocusIdx && overlayInteractive)
                {
                    DrawLandingStyleFocusGlow(br, focusGold, 1.35f);
                    DrawOutlineRect(
                        new Rect(br.x - 1.5f, br.y - 1.5f, br.width + 3f, br.height + 3f),
                        new Color(focusGold.r, focusGold.g, focusGold.b, 0.92f * fadeIn), 2f);
                }

                if (clicked)
                    ExecuteVictoryOverlayAction(i);
            }
        }

        private static Rect GetVictoryActionButtonRect(
            int idx, float x0, float innerW, float row1Y, float row2Y,
            float row1H, float row2H, float halfW, float thirdW, float gap1, float gap2)
        {
            switch (idx)
            {
                case 0: return new Rect(x0, row1Y, halfW, row1H);
                case 1: return new Rect(x0 + halfW + gap1, row1Y, halfW, row1H);
                case 2: return new Rect(x0, row2Y, thirdW, row2H);
                case 3: return new Rect(x0 + thirdW + gap2, row2Y, thirdW, row2H);
                default: return new Rect(x0 + (thirdW + gap2) * 2f, row2Y, innerW - (thirdW + gap2) * 2f, row2H);
            }
        }

        private void DrawExtraMapProgressPips(Rect btnR, float fadeIn)
        {
            const float pipW = 10f;
            const float pipH = 4f;
            const float pipGap = 4f;
            float startX = btnR.center.x - (pipW * 3f + pipGap * 2f) * 0.5f;
            float py = btnR.yMax - 7f;

            for (int i = 0; i < 3; i++)
            {
                bool cleared = i == 0 ? _state.mapCloisterCompleted
                    : (i == 1 ? _state.mapAlleysCompleted : _state.mapBallroomCompleted);
                GUI.color = cleared
                    ? new Color(1f, 0.92f, 0.44f, 0.98f * fadeIn)
                    : new Color(0.14f, 0.08f, 0.16f, 0.78f * fadeIn);
                GUI.DrawTexture(new Rect(startX + i * (pipW + pipGap), py, pipW, pipH), _whiteTex);
            }
            GUI.color = new Color(1f, 1f, 1f, fadeIn);
        }

        private void DrawOutlineRect(Rect r, Color col, float thickness)
        {
            if (_whiteTex == null || r.width <= 1f || r.height <= 1f) return;
            Color prev = GUI.color;
            GUI.color = col;
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, thickness), _whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.yMax - thickness, r.width, thickness), _whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.y, thickness, r.height), _whiteTex);
            GUI.DrawTexture(new Rect(r.xMax - thickness, r.y, thickness, r.height), _whiteTex);
            GUI.color = prev;
        }

        private static void DrawSpriteUi(Rect bounds, Sprite sp, float scaleMult, bool flipX)
        {
            if (sp == null || sp.texture == null || bounds.width <= 1f || bounds.height <= 1f) return;
            Texture2D tex = sp.texture;
            Rect tr = sp.textureRect;
            if (tex.width <= 0 || tex.height <= 0 || tr.width <= 0f || tr.height <= 0f) return;

            Rect uv = new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height);
            if (flipX)
            {
                uv.x += uv.width;
                uv.width = -uv.width;
            }

            float aspect = tr.width / tr.height;
            float drawW = bounds.width * scaleMult;
            float drawH = drawW / aspect;
            if (drawH > bounds.height * scaleMult)
            {
                drawH = bounds.height * scaleMult;
                drawW = drawH * aspect;
            }

            Rect dst = new Rect(
                bounds.x + (bounds.width - drawW) * 0.5f,
                bounds.y + (bounds.height - drawH) * 0.5f,
                drawW, drawH);
            GUI.DrawTextureWithTexCoords(dst, tex, uv, true);
        }
    }
}
