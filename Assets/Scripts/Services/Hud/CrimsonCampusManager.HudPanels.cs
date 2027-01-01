using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private const int GrimoireTabShop = 0;
        private const int GrimoireTabMoon = 1;
        private const int GrimoireTabEternal = 2;

        // Sous-onglets du Grimoire (max 2 niveaux, divulgation progressive)
        private int _shopSubTab;       // 0 = Pouvoirs & Super, 1 = Look
        private int _prestigeSubTab;   // 0 = Ascension & Reliques, 1 = Pactes

        private int _grimoireFrameActionCursor;
        private float _grimoireViewH;
        private bool _grimoireAutoScrollPending;
        private bool _drawerClosedThisFrame;
        private bool _blockWorldMouseUntilRelease;
        private Action _pendingGrimoireAction;
        private GUIStyle _currencyCaptionStyle;

        private void QueueGrimoireAction(Action action)
        {
            if (_pendingGrimoireAction == null && action != null)
                _pendingGrimoireAction = action;
        }

        private bool IsGrimoirePointInViewport(Vector2 mp)
        {
            return mp.x >= 0f && mp.x <= GetDrawerWidth() - 16f
                && mp.y >= _shopScroll.y && mp.y <= _shopScroll.y + _grimoireViewH;
        }

        // Etat d'achat repete en maintenant clique (toutes les 0.125s)
        private string _mouseHoldBtnId;
        private bool _mouseHoldConsumedClick;
        private float _mouseHoldNextTime;
        private int _mouseHoldLastTriggerFrame = -1;

        private bool IsPactsSubTabUnlocked()
        {
            return _state != null && (_state.semesters > 0 || _state.activeBloodPacts != 0 || _state.pendingBloodPacts != 0);
        }

        private bool IsGrimoireTabVisible(int tab)
        {
            return tab == GrimoireTabShop || tab == GrimoireTabEternal;
        }

        private int NormalizeVisibleGrimoireTab(int tab)
        {
            if (IsGrimoireTabVisible(tab)) return tab;
            return GrimoireTabShop;
        }

        private bool HasActiveTabSubTabs()
        {
            if (_activeTab == GrimoireTabShop) return true;
            if (_activeTab == GrimoireTabEternal && IsSeleneAwake() && IsPactsSubTabUnlocked()) return true;
            return false;
        }

        private void OpenGrimoireTab(int tab, int subTab = 0)
        {
            if (IsAscensionAnimActive() || IsMorganaIntroLocked() || IsMorganaOpeningVisitBlocking() || IsMorganaIceHoldActive() || _isDead || _showVictoryOverlay || IsVictorySequenceActive())
                return;
            if (IsPlayerClimbingOrDropping())
            {
                ShowBlockedAction(CrimsonLoc.Pick(
                    "Descends de l'arbre pour ouvrir le Grimoire !",
                    "Climb down from the tree to open the Grimoire!",
                    "Baja del arbol para abrir el Grimorio!"));
                return;
            }

            _activeTab = NormalizeVisibleGrimoireTab(tab);
            if (_activeTab == GrimoireTabShop)
                _shopSubTab = Mathf.Clamp(subTab, 0, 1);
            else if (_activeTab == GrimoireTabEternal)
                _prestigeSubTab = IsPactsSubTabUnlocked() ? Mathf.Clamp(subTab, 0, 1) : 0;

            _drawerOpen = true;
            _shopScroll.y = 0f;
            _grimoireFocusIdx = 0;
            _grimoireAutoFocusFirstAffordable = true;
            _pointerTarget = null;
            ResetGrimoireHoldState();
        }

        private void StepGrimoireMainTab(int delta)
        {
            int[] visibleTabs = { GrimoireTabShop, GrimoireTabEternal };

            int curIdx = 0;
            for (int i = 0; i < visibleTabs.Length; i++)
            {
                if (visibleTabs[i] == _activeTab)
                {
                    curIdx = i;
                    break;
                }
            }
            int nextIdx = (curIdx + delta + visibleTabs.Length) % visibleTabs.Length;
            SwitchMainTab(visibleTabs[nextIdx]);
        }

        // Les copies restent propres au Grimoire, les autres ecrans partagent les styles de base.
        private readonly Dictionary<(GUIStyle, int), GUIStyle> _grimoireStyles = new Dictionary<(GUIStyle, int), GUIStyle>();

        private GUIStyle GrimoireStyle(GUIStyle source, int touchSize)
        {
            if (!_touchMode) return source;
            var key = (source, touchSize);
            if (!_grimoireStyles.TryGetValue(key, out GUIStyle style))
            {
                style = new GUIStyle(source) { fontSize = touchSize, wordWrap = true, clipping = TextClipping.Clip };
                _grimoireStyles.Add(key, style);
            }
            return style;
        }

        private void EnsureGrimoireHeaderStyles()
        {
            if (_currencyCaptionStyle != null || !_stylesInit) return;
            _currencyCaptionStyle = new GUIStyle(_keyStyle)
            {
                fontSize = _touchMode ? 18 : 10,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                clipping = TextClipping.Clip,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            ApplyGothicFont(_currencyCaptionStyle, _gothicBodyBoldFont, FontStyle.Bold);
        }

        private void StepGrimoireSubTab(int delta)
        {
            if (_activeTab == GrimoireTabShop)
            {
                _shopSubTab = (_shopSubTab + delta + 2) % 2;
            }
            else if (_activeTab == GrimoireTabEternal && IsSeleneAwake() && IsPactsSubTabUnlocked())
            {
                _prestigeSubTab = (_prestigeSubTab + delta + 2) % 2;
            }
            else
            {
                return;
            }
            _shopScroll.y = 0f;
            _grimoireFocusIdx = 0;
            _grimoireAutoFocusFirstAffordable = true;
            ResetGrimoireHoldState();
        }

        private bool DrawGrimoireActionButton(string id, string label, GUIStyle style, bool enabled, params GUILayoutOption[] options)
        {
            bool bloodyFx = style != _btnGoldStyle && style != _btnDarkStyle;
            return DrawGrimoireActionButton(id, label, style, enabled, false, bloodyFx, false, options);
        }

        private bool DrawGrimoireActionButton(string id, string label, GUIStyle style, bool enabled, bool allowHoldRepeat, params GUILayoutOption[] options)
        {
            bool bloodyFx = style != _btnGoldStyle && style != _btnDarkStyle;
            return DrawGrimoireActionButton(id, label, style, enabled, allowHoldRepeat, bloodyFx, false, options);
        }

        private bool DrawGrimoireActionButton(string id, string label, GUIStyle style, bool enabled, bool allowHoldRepeat, bool bloodyFx, bool deferFocusFrame, params GUILayoutOption[] options)
        {
            int idx = _grimoireFrameActionCursor++;
            if (enabled && _firstAffordableActionIdx < 0)
                _firstAffordableActionIdx = idx;

            bool wasLeftMouseDown = Event.current != null
                && Event.current.type == EventType.MouseDown
                && Event.current.button == 0;

            if (!string.IsNullOrEmpty(label)) style = GrimoireStyle(style, id == "btn_ascend" ? 27 : 21);
            bool rawClicked;
            if (deferFocusFrame)
            {
                bool prevEn = GUI.enabled;
                GUI.enabled = prevEn && enabled;
                rawClicked = GUILayout.Button(label, style, options);
                Rect clickR = GUILayoutUtility.GetLastRect();
                bool duplicateHoldRelease = allowHoldRepeat && _mouseHoldBtnId == id && _mouseHoldConsumedClick;
                if (rawClicked && !duplicateHoldRelease && bloodyFx && Event.current != null)
                {
                    Vector2 uiPos = GuiLocalToUiPoint(new Vector2(clickR.x, clickR.y));
                    SpawnHudBloodBurst(new Rect(uiPos.x, uiPos.y, clickR.width, clickR.height), 7);
                }
                GUI.enabled = prevEn;
            }
            else if (bloodyFx)
            {
                rawClicked = DrawBloodyLayoutButton(id, label, style, enabled, options);
            }
            else
            {
                Color hoverAccent = enabled ? GameCatalog.Hex("#9e1b32") : GameCatalog.Hex("#7a1a2b");
                rawClicked = DrawCleanLayoutButton(id, label, style, hoverAccent, enabled, options);
            }

            Rect lastR = GUILayoutUtility.GetLastRect();
            bool buttonAcceptedMouseDown = wasLeftMouseDown
                && Event.current != null
                && Event.current.type == EventType.Used;

            return FinalizeGrimoireActionButton(id, idx, lastR, enabled, allowHoldRepeat, bloodyFx, deferFocusFrame, rawClicked, buttonAcceptedMouseDown);
        }

        private bool DrawGrimoireActionButtonRect(string id, Rect r, string label, GUIStyle style, bool enabled, bool allowHoldRepeat = false)
        {
            int idx = _grimoireFrameActionCursor++;
            if (enabled && _firstAffordableActionIdx < 0)
                _firstAffordableActionIdx = idx;

            bool bloodyFx = style != _btnGoldStyle && style != _btnDarkStyle;

            bool wasLeftMouseDown = Event.current != null
                && Event.current.type == EventType.MouseDown
                && Event.current.button == 0;

            bool prevEn = GUI.enabled;
            GUI.enabled = prevEn && enabled;
            float hov = TrackHudHover(id, r, prevEn && enabled, bloodyFx);
            bool rawClicked = GUI.Button(r, label, style);
            if (bloodyFx)
            {
                DrawBloodyHoverOverlay(r, hov, false);
                if (rawClicked && Event.current != null)
                {
                    Vector2 uiPos = GuiLocalToUiPoint(new Vector2(r.x, r.y));
                    SpawnHudBloodBurst(new Rect(uiPos.x, uiPos.y, r.width, r.height), 7);
                }
            }
            else
            {
                Color hoverAccent = GameCatalog.Hex("#9e1b32");
                DrawCleanHoverOverlay(r, hov, hoverAccent);
            }
            GUI.enabled = prevEn;

            bool buttonAcceptedMouseDown = wasLeftMouseDown
                && Event.current != null
                && Event.current.type == EventType.Used;

            return FinalizeGrimoireActionButton(id, idx, r, enabled, allowHoldRepeat, bloodyFx, false, rawClicked, buttonAcceptedMouseDown);
        }

        private bool FinalizeGrimoireActionButton(string id, int idx, Rect lastR, bool enabled, bool allowHoldRepeat, bool bloodyFx, bool deferFocusFrame, bool rawClicked, bool buttonAcceptedMouseDown)
        {
            bool clicked = false;

            if (!_touchMode && buttonAcceptedMouseDown && enabled && allowHoldRepeat)
            {
                _mouseHoldBtnId = id;
                _mouseHoldConsumedClick = true;
                _mouseHoldNextTime = Time.unscaledTime + GrimoireHoldRepeatInterval;
                _mouseHoldLastTriggerFrame = Time.frameCount;
                _grimoireFocusIdx = idx;
                clicked = true;
                if (bloodyFx)
                {
                    Vector2 uiPos = GuiLocalToUiPoint(new Vector2(lastR.x, lastR.y));
                    SpawnHudBloodBurst(new Rect(uiPos.x, uiPos.y, lastR.width, lastR.height), 7);
                }
            }
            else if (rawClicked)
            {
                if (allowHoldRepeat && _mouseHoldBtnId == id && _mouseHoldConsumedClick)
                {
                    _mouseHoldBtnId = null;
                    _mouseHoldConsumedClick = false;
                }
                else
                {
                    clicked = true;
                    _grimoireFocusIdx = idx;
                }
            }

            bool focused = (_usingGamepad || _grimoireKeyboardFocus) && _drawerOpen && idx == _grimoireFocusIdx;

            if (Event.current != null && Event.current.type == EventType.Repaint)
            {
                Vector2 mp = Event.current.mousePosition;
                bool inVisibleViewport = mp.y >= _shopScroll.y && mp.y <= _shopScroll.y + _grimoireViewH;
                bool inVisibleButton = inVisibleViewport && lastR.Contains(mp);
                bool isMouseHoldingThis = allowHoldRepeat && _mouseHoldBtnId == id && Input.GetMouseButton(0)
                    && _drawerOpen && !_showConfirmModal && !_paused && !_isDead;

                if (isMouseHoldingThis)
                {
                    if (!enabled || !inVisibleButton)
                    {
                        _mouseHoldNextTime = Time.unscaledTime + GrimoireHoldRepeatInterval;
                    }
                    else if (Time.unscaledTime >= _mouseHoldNextTime && _mouseHoldLastTriggerFrame != Time.frameCount)
                    {
                        _mouseHoldNextTime = Time.unscaledTime + GrimoireHoldRepeatInterval;
                        _mouseHoldLastTriggerFrame = Time.frameCount;
                        clicked = true;
                        if (bloodyFx)
                        {
                            Vector2 uiPos = GuiLocalToUiPoint(new Vector2(lastR.x, lastR.y));
                            SpawnHudBloodBurst(new Rect(uiPos.x, uiPos.y, lastR.width, lastR.height), 7);
                        }
                    }
                }

                if (focused)
                {
                    if (_grimoireAutoScrollPending && _grimoireViewH > 40f && lastR.height > 1f)
                    {
                        if (lastR.y < _shopScroll.y + 18f)
                            _shopScroll.y = Mathf.Max(0f, lastR.y - 24f);
                        else if (lastR.yMax > _shopScroll.y + _grimoireViewH - 18f)
                            _shopScroll.y = Mathf.Max(0f, lastR.yMax - _grimoireViewH + 24f);
                        _grimoireAutoScrollPending = false;
                    }

                    if (_grimoireSubmitRequested)
                    {
                        if (enabled && (!_grimoireSubmitIsRepeat || allowHoldRepeat))
                        {
                            _grimoireSubmitRequested = false;
                            _grimoireSubmitIsRepeat = false;
                            clicked = true;
                            if (bloodyFx)
                            {
                                Vector2 uiPos = GuiLocalToUiPoint(new Vector2(lastR.x, lastR.y));
                                SpawnHudBloodBurst(new Rect(uiPos.x, uiPos.y, lastR.width, lastR.height), 7);
                            }
                        }
                        else if (_grimoireSubmitIsRepeat)
                        {
                            _grimoireSubmitRequested = false;
                            _grimoireSubmitIsRepeat = false;
                            ResetGrimoireSubmitHold();
                        }
                    }

                    if ((!enabled || !allowHoldRepeat) && _grimoireSubmitHolding && _grimoireSubmitHoldFocusIdx == idx)
                    {
                        ResetGrimoireSubmitHold();
                    }

                    if (!deferFocusFrame)
                        DrawGrimoireFocusFrame(lastR);
                }

                bool showHoldBar = false;
                float holdFill01 = 0f;
                if (isMouseHoldingThis && enabled && inVisibleButton)
                {
                    showHoldBar = true;
                    holdFill01 = 1f - Mathf.Clamp01((_mouseHoldNextTime - Time.unscaledTime) / GrimoireHoldRepeatInterval);
                }
                else if (focused && enabled && allowHoldRepeat && _grimoireSubmitHolding && _grimoireSubmitHoldFocusIdx == idx)
                {
                    showHoldBar = true;
                    holdFill01 = 1f - Mathf.Clamp01(_grimoireSubmitHoldTimer / GrimoireHoldRepeatInterval);
                }

                if (showHoldBar && lastR.width > 12f && lastR.height > 10f)
                {
                    Color prev = GUI.color;
                    Rect trackR = new Rect(lastR.x + 3f, lastR.yMax - 4.5f, lastR.width - 6f, 3f);
                    GUI.color = new Color(0.05f, 0.01f, 0.08f, 0.90f);
                    GUI.DrawTexture(trackR, _whiteTex);
                    if (holdFill01 > 0.01f)
                    {
                        GUI.color = Color.Lerp(GameCatalog.Hex("#9e1b32"), GameCatalog.Hex("#d44b64"), 0.35f * holdFill01);
                        GUI.DrawTexture(new Rect(trackR.x, trackR.y, trackR.width * holdFill01, trackR.height), _whiteTex);
                    }
                    GUI.color = prev;
                }
            }

            return clicked;
        }

        private void DrawGrimoireCardFocusHighlight(Rect cardR, bool muted = false)
        {
            if (cardR.width <= 4f || cardR.height <= 4f) return;
            Color prev = GUI.color;

            // Bande laterale gauche (rouge sombre opaque, ou gris neutre si pas assez de monnaie)
            GUI.color = muted ? GameCatalog.Hex("#6c6875") : GameCatalog.Hex("#8c162b");
            GUI.DrawTexture(new Rect(cardR.x + 2f, cardR.y + 2f, 4f, cardR.height - 4f), _whiteTex);

            // Cadre opaque net autour de toute la carte (2px)
            GUI.color = muted ? GameCatalog.Hex("#54505c") : GameCatalog.Hex("#7d1223");
            GUI.DrawTexture(new Rect(cardR.x, cardR.y, cardR.width, 2f), _whiteTex);
            GUI.DrawTexture(new Rect(cardR.x, cardR.yMax - 2f, cardR.width, 2f), _whiteTex);
            GUI.DrawTexture(new Rect(cardR.x, cardR.y, 2f, cardR.height), _whiteTex);
            GUI.DrawTexture(new Rect(cardR.xMax - 2f, cardR.y, 2f, cardR.height), _whiteTex);

            GUI.color = prev;
        }

        private void DrawGrimoireFocusFrame(Rect lastR)
        {
            if (lastR.width <= 2f || lastR.height <= 2f) return;
            Color prev = GUI.color;

            // 1. Liseret sombre obsidienne de contraste (opaque)
            GUI.color = new Color(0.04f, 0.02f, 0.05f, 1.0f);
            GUI.DrawTexture(new Rect(lastR.x - 2.5f, lastR.y - 2.5f, lastR.width + 5f, 1.5f), _whiteTex);
            GUI.DrawTexture(new Rect(lastR.x - 2.5f, lastR.yMax + 1f, lastR.width + 5f, 1.5f), _whiteTex);
            GUI.DrawTexture(new Rect(lastR.x - 2.5f, lastR.y - 2.5f, 1.5f, lastR.height + 5f), _whiteTex);
            GUI.DrawTexture(new Rect(lastR.xMax + 1f, lastR.y - 2.5f, 1.5f, lastR.height + 5f), _whiteTex);

            // 2. Bordure rouge sombre opaque nette (2px)
            GUI.color = GameCatalog.Hex("#7d1223");
            GUI.DrawTexture(new Rect(lastR.x - 1f, lastR.y - 1f, lastR.width + 2f, 2f), _whiteTex);
            GUI.DrawTexture(new Rect(lastR.x - 1f, lastR.yMax - 1f, lastR.width + 2f, 2f), _whiteTex);
            GUI.DrawTexture(new Rect(lastR.x - 1f, lastR.y - 1f, 2f, lastR.height + 2f), _whiteTex);
            GUI.DrawTexture(new Rect(lastR.xMax - 1f, lastR.y - 1f, 2f, lastR.height + 2f), _whiteTex);

            // 3. Equerres d'angles rouge sombre opaque aux 4 coins
            float leg = Mathf.Min(7f, Mathf.Min(lastR.width, lastR.height) * 0.28f);
            if (leg >= 4f)
            {
                GUI.color = GameCatalog.Hex("#94192e");
                float bx0 = lastR.x - 1.5f;
                float by0 = lastR.y - 1.5f;
                float bx1 = lastR.xMax + 1.5f;
                float by1 = lastR.yMax + 1.5f;
                const float ct = 2f;
                GUI.DrawTexture(new Rect(bx0, by0, leg, ct), _whiteTex);
                GUI.DrawTexture(new Rect(bx0, by0, ct, leg), _whiteTex);
                GUI.DrawTexture(new Rect(bx1 - leg, by0, leg, ct), _whiteTex);
                GUI.DrawTexture(new Rect(bx1 - ct, by0, ct, leg), _whiteTex);
                GUI.DrawTexture(new Rect(bx0, by1 - ct, leg, ct), _whiteTex);
                GUI.DrawTexture(new Rect(bx0, by1 - leg, ct, leg), _whiteTex);
                GUI.DrawTexture(new Rect(bx1 - leg, by1 - ct, leg, ct), _whiteTex);
                GUI.DrawTexture(new Rect(bx1 - ct, by1 - leg, ct, leg), _whiteTex);
            }

            // 4. Curseur triangulaire rouge sombre opaque pointant sur le bouton selectionne
            float bob = Mathf.Round(Mathf.Sin(Time.unscaledTime * 6.0f) * 1.2f);
            float tipX = lastR.x >= 12f ? (lastR.x - 4f + bob) : (lastR.x + 12f + bob);
            float midY = Mathf.Round(lastR.center.y);
            GUI.color = new Color(0.04f, 0.02f, 0.05f, 1.0f);
            GUI.DrawTexture(new Rect(tipX - 7f, midY - 6f, 3f, 12f), _whiteTex);
            GUI.DrawTexture(new Rect(tipX - 5f, midY - 4f, 3f, 8f), _whiteTex);
            GUI.DrawTexture(new Rect(tipX - 3f, midY - 2f, 3f, 4f), _whiteTex);
            GUI.color = GameCatalog.Hex("#8c162b");
            GUI.DrawTexture(new Rect(tipX - 6f, midY - 4.5f, 2f, 9f), _whiteTex);
            GUI.DrawTexture(new Rect(tipX - 4f, midY - 3f, 2f, 6f), _whiteTex);
            GUI.DrawTexture(new Rect(tipX - 2f, midY - 1.5f, 2f, 3f), _whiteTex);

            GUI.color = prev;
        }

        private void DrawGrimoireActiveTabHighlight(Rect r, bool goldMain = false)
        {
            if (r.width <= 4f || r.height <= 4f) return;
            Color prev = GUI.color;

            // Cadre rouge sombre opaque net + barre inferieure
            GUI.color = GameCatalog.Hex("#7d1223");
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, 1.5f), _whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.y, 1.5f, r.height), _whiteTex);
            GUI.DrawTexture(new Rect(r.xMax - 1.5f, r.y, 1.5f, r.height), _whiteTex);

            GUI.color = GameCatalog.Hex("#8c162b");
            GUI.DrawTexture(new Rect(r.x + 1f, r.yMax - 2.5f, r.width - 2f, 2.5f), _whiteTex);

            GUI.color = prev;
        }

        private void DrawSubTabBar(string idPrefix, int active, Action<int> onSelect, string[] labels, bool[] dots = null, int[] counts = null)
        {
            bool isRepaint = Event.current != null && Event.current.type == EventType.Repaint;
            GUILayout.BeginHorizontal();
            for (int i = 0; i < labels.Length; i++)
            {
                bool isSel = active == i;
                int cnt = (counts != null && i < counts.Length) ? counts[i] : 0;
                string btnLabel = cnt > 0 ? $"{labels[i]} ({cnt})" : labels[i];
                GUIStyle st = GrimoireStyle(isSel ? _tabActiveStyle : _tabInactiveStyle, 22);
                Color hoverCol = isSel ? GameCatalog.Hex("#a81c35") : GameCatalog.Hex("#881327");
                if (DrawCleanLayoutButton(idPrefix + "_" + i, btnLabel, st, hoverCol, true, GUILayout.Height(_touchMode ? 58f : 26f)))
                {
                    if (active != i)
                    {
                        int chosen = i;
                        QueueGrimoireAction(() =>
                        {
                            onSelect?.Invoke(chosen);
                            _shopScroll.y = 0f;
                            _grimoireFocusIdx = 0;
                            _grimoireAutoFocusFirstAffordable = true;
                            ResetGrimoireHoldState();
                        });
                    }
                }
                Rect r = GUILayoutUtility.GetLastRect();
                if (isRepaint && r.width > 4f)
                {
                    if (isSel)
                        DrawGrimoireActiveTabHighlight(r, false);

                    if (idPrefix == "shop_sub" && i == 0 && !isSel && ShouldDrawTutorialOverlay()
                        && (_state.tutorialStep == (int)TutorialStep.UnlockDash
                            || (!_touchMode && _state.tutorialStep == (int)TutorialStep.CharmKiss && !IsCharmPulseUnlocked())))
                        DrawTutorialSpotlightFrame(r, GameCatalog.Hex("#c084fc"), false, false);

                    if (idPrefix == "shop_sub" && i == 1 && !isSel && ShouldDrawTutorialOverlay() && _state.tutorialStep == (int)TutorialStep.UpgradeLook)
                        DrawTutorialSpotlightFrame(r, GameCatalog.Hex("#fb7185"), false, false);

                    if (cnt > 0)
                    {
                        Color prev = GUI.color;
                        GUI.color = isSel ? GameCatalog.Hex("#b52640") : GameCatalog.Hex("#9e1b32");
                        GUI.DrawTexture(new Rect(r.x + 4f, r.y + 1f, r.width - 8f, 2f), _whiteTex);
                        GUI.color = prev;
                    }
                    else if (dots != null && i < dots.Length && dots[i])
                    {
                        Color prev = GUI.color;
                        GUI.color = GameCatalog.Hex("#b52640");
                        GUI.DrawTexture(new Rect(r.xMax - 8f, r.y + 3f, 5f, 5f), _whiteTex);
                        GUI.color = prev;
                    }
                }
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(5);
        }

        private void DrawRightPanel(float x, float y, float w, float h)
        {
            EnsureGrimoireHeaderStyles();
            _pendingGrimoireAction = null;

            // Quick-close sur clic gauche hors du tiroir dans la zone jouable
            if (_drawerOpen && _drawerAnimT > 0.7f && !_showConfirmModal && !_paused && !_isDead
                && Event.current != null && Event.current.type == EventType.MouseDown && Event.current.button == 0)
            {
                Vector2 mp = Event.current.mousePosition;
                Rect firstAscR = GetFirstAscensionIndicatorRect();
                Rect tutoR = GetTutorialOverlayRect();
                Rect tipR = GetTutorialContextTipRect();
                Rect varehimR = GetNgPlusVarehimCountdownRect();
                Rect godR = GetGodModeBadgeRect();
                if (mp.x < x - 2f
                    && !GetMinimapRect().Contains(mp)
                    && !GetTopLeftHudRect().Contains(mp)
                    && (IsMorganaDuelActive() || _bossActive || !GetBloodGoalBarRect().Contains(mp))
                    && !(firstAscR.width > 1f && firstAscR.Contains(mp))
                    && !GetSurvivalTimerRect().Contains(mp)
                    && !(IsMapSwitcherAvailable() && GetMapQuickSwitcherRect().Contains(mp))
                    && !(varehimR.width > 1f && varehimR.Contains(mp))
                    && !(godR.width > 1f && godR.Contains(mp))
                    && !(HasAnySuperPowerOwned() && GetSuperPowersDockRect().Contains(mp))
                    && !(tutoR.width > 1f && tutoR.Contains(mp))
                    && !(tipR.width > 1f && tipR.Contains(mp)))
                {
                    CloseDrawerAndMerchant();
                    _blockWorldMouseUntilRelease = true;
                    Event.current.Use();
                    return;
                }
            }

            if (_touchMode && _drawerOpen && !_paused && !_showConfirmModal)
            {
                int delta = _bookSwipe.Track(new Rect(x, y, w - 28f, h), w - 20f);
                if (delta != 0)
                {
                    bool header = _bookSwipe.StartY < y + 91f;
                    QueueGrimoireAction(() => SwipeGrimoire(delta, header));
                }
            }
            DrawSarcophagusDrawerFrame(new Rect(x, y, w, h));

            // 1. En-tete unifie sous la crete ailee (2 onglets : BOUTIQUE & ETERNEL)
            const float topInset = 24f;
            float tabY = y + topInset;
            float closeW = _touchMode ? 62f : 28f;
            float tabH = closeW;
            _activeTab = NormalizeVisibleGrimoireTab(_activeTab);

            const int tabCount = 2;
            float gap = 5f;
            float tabW = (w - 24f - closeW - gap * tabCount) / tabCount;
            float tx = x + 10f;

            // Onglet 1 : BOUTIQUE
            int shopCnt = CountAffordableShopTotal();
            string shopLbl = shopCnt > 0 ? $"{T("BOUTIQUE")} ({shopCnt})" : T("BOUTIQUE");
            Rect tabShopR = new Rect(tx, tabY, tabW, tabH);
            if (DrawCleanButton("tab_shop", tabShopR, shopLbl, GrimoireStyle(_activeTab == GrimoireTabShop ? _tabActiveStyle : _tabInactiveStyle, 22), GameCatalog.Hex("#a81c35")))
                QueueGrimoireAction(() => SwitchMainTab(GrimoireTabShop));
            if (_activeTab == GrimoireTabShop)
                DrawGrimoireActiveTabHighlight(tabShopR, false);
            tx += tabW + gap;

            // Onglet 2 : ETERNEL
            bool seleneUnlocked = IsSeleneAwake();
            int etCnt = seleneUnlocked ? CountAffordableEternalTotal() : 0;
            string baseEternalLbl = seleneUnlocked
                ? T("ETERNEL")
                : CrimsonLoc.Pick("[VERR.] ETERNEL", "[LOCK] ETERNAL", "[BLOQ.] ETERNO");
            string eternalLbl = etCnt > 0 ? $"{T("ETERNEL")} ({etCnt})" : baseEternalLbl;
            GUIStyle eternalStyle = (_activeTab == GrimoireTabEternal && seleneUnlocked) ? _tabActiveStyle : _tabInactiveStyle;
            Rect tabEternalR = new Rect(tx, tabY, tabW, tabH);
            _tutorialRectEternalTab = tabEternalR;
            Color prevT = GUI.color;
            if (!seleneUnlocked) GUI.color = new Color(0.70f, 0.64f, 0.74f, 0.88f);
            if (DrawCleanButton("tab_eternal", tabEternalR, eternalLbl, GrimoireStyle(eternalStyle, 22), GameCatalog.Hex("#a81c35")))
                QueueGrimoireAction(() => SwitchMainTab(GrimoireTabEternal));
            GUI.color = prevT;
            if (_activeTab == GrimoireTabEternal && seleneUnlocked)
            {
                DrawGrimoireActiveTabHighlight(tabEternalR, true);
            }
            else if (IsFirstSelfSacrificeReady())
            {
                float firstAscPulse = 0.50f + 0.50f * Mathf.Sin(Time.unscaledTime * 5.2f);
                DrawLandingStyleFocusGlow(tabEternalR, GameCatalog.Hex("#a81c35"), 0.55f + 0.35f * firstAscPulse);
            }

            if (DrawCleanButton("btn_close", new Rect(x + w - closeW - 10f, tabY, closeW, tabH), "X", GrimoireStyle(_tabInactiveStyle, 26), GameCatalog.Hex("#e5d5dc")))
                QueueGrimoireAction(() => { CloseDrawerAndMerchant(); _blockWorldMouseUntilRelease = true; });

            // 2. Trois cartouches sarcophage distinctes des monnaies (Sang, Charme, Roses)
            float curY = tabY + tabH + 5f;
            float curH = _touchMode ? 62f : 44f;
            const float curGap = 5f;
            float curX = x + 10f;
            float cellW = (w - 20f - curGap * 2f) / 3f;
            bool hlBlood = _activeTab == GrimoireTabShop;
            bool hlCharm = _activeTab == GrimoireTabShop && _shopSubTab == 1;
            bool hlRoses = _activeTab == GrimoireTabEternal;

            DrawGrimoireCurrencyCell(
                curX, curY, cellW, curH, "blood",
                CrimsonLoc.Pick("SANG", "BLOOD", "SANGRE"),
                GameCatalog.FormatNumber(_state.blood),
                GameCatalog.Hex("#ff8095"),
                hlBlood);
            DrawGrimoireCurrencyCell(
                curX + cellW + curGap, curY, cellW, curH, "star",
                _touchMode ? MobileAllureLabel : CrimsonLoc.Pick("CHARME", "CHARM", "ENCANTO"),
                GetAllure().ToString(),
                GameCatalog.Hex("#e8d5dc"),
                hlCharm);
            DrawGrimoireCurrencyCell(
                curX + (cellW + curGap) * 2f, curY, cellW, curH, "prestige",
                CrimsonLoc.Pick("ROSES", "ROSES", "ROSAS"),
                _state.roses.ToString(),
                GameCatalog.Hex("#f2cc72"),
                hlRoses);

            float divY = curY + curH + 4f;
            DrawSarcophagusDivider(new Rect(x + 12f, divY, w - 24f, 6f), true);

            float footerH = _usingGamepad ? 24f : 0f;
            float spiderH = GetPinnedSpiderChartHeight();
            float contentTop = divY + 9f;
            if (!_touchMode && spiderH > 1f)
            {
                DrawPinnedSpiderChart(new Rect(x + 10f, contentTop, w - 20f, spiderH));
                contentTop += spiderH + 5f;
            }

            Rect contentRect = new Rect(x + 10f, contentTop, w - 20f, Mathf.Max(80f, (y + h - 10f - footerH) - contentTop));
            _grimoireViewH = contentRect.height;

            _grimoireFrameActionCursor = 0;
            _firstAffordableActionIdx = -1;
            BeginSpiderPreviewFrame();

            ScrollTouchShop(contentRect);
            if (_touchMode) contentRect = BeginSwipePanel(contentRect, _bookSwipe.Offset);
            GUILayout.BeginArea(contentRect);
            _shopScroll = GUILayout.BeginScrollView(_shopScroll);

            // Sur telephone le radar defile avec les cartes, meme une fois deploye.
            if (_touchMode && spiderH > 1f)
            {
                Rect chartR = GUILayoutUtility.GetRect(100f, spiderH, GUILayout.ExpandWidth(true));
                DrawPinnedSpiderChart(chartR);
                GUILayout.Space(6f);
            }

            if (_activeTab == GrimoireTabShop)
            {
                DrawShopTab();
            }
            else
            {
                if (!IsSeleneAwake())
                {
                    DrawLockedSectionCard(
                        GrimoireTabEternal,
                        "prestige",
                        CrimsonLoc.Pick("SANCTUAIRE ETERNEL", "ETERNAL SANCTUARY", "SANTUARIO ETERNO"),
                        CrimsonLoc.Pick(
                            "Convertis ton Sang de run en ROSES ETERNELLES permanentes via l'Ascension pour acheter des Reliques.",
                            "Convert run Blood into permanent ETERNAL ROSES via Ascension to buy Relics.",
                            "Convierte tu Sangre de partida en ROSAS ETERNAS permanentes via Ascension para comprar Reliquias."),
                        GameCatalog.Hex("#f2cc72"));
                }
                else
                {
                    DrawPrestigeTab();
                }
            }

            GUILayout.EndScrollView();
            GUILayout.EndArea();
            if (_touchMode) GUI.EndGroup();
            CommitSpiderPreviewFrame();

            // Execute toute mutation d'etat (achat, changement d'onglet, pacte) APRES EndArea
            // pour garantir que le nombre de controles GUILayout reste identique entre Layout et Repaint.
            Action deferredAction = _pendingGrimoireAction;
            _pendingGrimoireAction = null;
            deferredAction?.Invoke();

            _grimoireActionCount = _grimoireFrameActionCursor;
            if (_grimoireActionCount > 0)
                _grimoireFocusIdx = Mathf.Clamp(_grimoireFocusIdx, 0, _grimoireActionCount - 1);
            else
                _grimoireFocusIdx = 0;
            if (Event.current != null && Event.current.type == EventType.Repaint)
            {
                if (_grimoireAutoFocusFirstAffordable)
                {
                    _grimoireAutoFocusFirstAffordable = false;
                    if (_firstAffordableActionIdx >= 0)
                    {
                        _grimoireFocusIdx = _firstAffordableActionIdx;
                        _grimoireAutoScrollPending = true;
                    }
                }
                _grimoireSubmitRequested = false;
                _grimoireSubmitIsRepeat = false;
                if (_mouseHoldBtnId != null && !Input.GetMouseButton(0))
                {
                    _mouseHoldBtnId = null;
                    _mouseHoldConsumedClick = false;
                }
            }

            if (_usingGamepad)
            {
                Color prev = GUI.color;
                GUI.color = GameCatalog.Hex("#c4b5c8");
                string lbRb = $"{CrimsonGamepadLabels.LeftBumper()}/{CrimsonGamepadLabels.RightBumper()}";
                string ltRt = $"{CrimsonGamepadLabels.LeftTrigger()}/{CrimsonGamepadLabels.RightTrigger()}";
                string okBtn = CrimsonGamepadLabels.Confirm();
                string backBtn = CrimsonGamepadLabels.CancelShort();
                string footerHint;
                if (HasActiveTabSubTabs())
                {
                    footerHint = CrimsonLoc.Pick6(
                        $"[{lbRb}] Onglet   [{ltRt}] Sous-onglet   [{okBtn}] Valider   [{backBtn}] Fermer",
                        $"[{lbRb}] Tab   [{ltRt}] Sub-tab   [{okBtn}] Confirm   [{backBtn}] Close",
                        $"[{lbRb}] Pestana   [{ltRt}] Subpestana   [{okBtn}] Aceptar   [{backBtn}] Cerrar",
                        $"[{lbRb}] Tab   [{ltRt}] Untertab   [{okBtn}] Bestatigen   [{backBtn}] Schliessen",
                        $"[{lbRb}] Scheda   [{ltRt}] Sottoscheda   [{okBtn}] Conferma   [{backBtn}] Chiudi",
                        $"[{lbRb}] Aba   [{ltRt}] Subaba   [{okBtn}] Confirmar   [{backBtn}] Fechar");
                }
                else
                {
                    footerHint = CrimsonLoc.Pick6(
                        $"[{lbRb}] Onglet   [{okBtn}] Valider   [{backBtn}] Fermer",
                        $"[{lbRb}] Tab   [{okBtn}] Confirm   [{backBtn}] Close",
                        $"[{lbRb}] Pestana   [{okBtn}] Aceptar   [{backBtn}] Cerrar",
                        $"[{lbRb}] Tab   [{okBtn}] Bestatigen   [{backBtn}] Schliessen",
                        $"[{lbRb}] Scheda   [{okBtn}] Conferma   [{backBtn}] Chiudi",
                        $"[{lbRb}] Aba   [{okBtn}] Confirmar   [{backBtn}] Fechar");
                }
                GUI.Label(new Rect(x + 8f, y + h - 22f, w - 16f, 18f), footerHint, _keyStyle);
                GUI.color = prev;
            }
        }

        private void SwitchMainTab(int tab)
        {
            if (_activeTab != tab)
            {
                _activeTab = tab;
                _shopScroll.y = 0f;
                _grimoireFocusIdx = 0;
                _grimoireAutoFocusFirstAffordable = true;
                ResetGrimoireHoldState();
            }
        }

        private void DrawGrimoireCurrencyCell(float x, float y, float w, float h, string iconKey, string label, string val, Color col, bool highlight = false)
        {
            Rect r = new Rect(x, y, w, h);
            Color prev = GUI.color;

            // Fond obsidienne (#0e0812, alpha 0.92)
            GUI.color = new Color(0.055f, 0.031f, 0.071f, 0.92f);
            GUI.DrawTexture(r, _whiteTex);

            if (highlight)
            {
                // Lavis teinte subtil + bordure vive + ligne d'accent inferieure
                GUI.color = new Color(col.r, col.g, col.b, 0.14f);
                GUI.DrawTexture(r, _whiteTex);

                GUI.color = new Color(col.r, col.g, col.b, 0.85f);
                GUI.DrawTexture(new Rect(r.x, r.y, r.width, 1f), _whiteTex);
                GUI.DrawTexture(new Rect(r.x, r.yMax - 1f, r.width, 1f), _whiteTex);
                GUI.DrawTexture(new Rect(r.x, r.y, 1f, r.height), _whiteTex);
                GUI.DrawTexture(new Rect(r.xMax - 1f, r.y, 1f, r.height), _whiteTex);

                GUI.color = new Color(col.r, col.g, col.b, 0.95f);
                GUI.DrawTexture(new Rect(r.x + 2f, r.yMax - 3f, r.width - 4f, 2f), _whiteTex);
            }
            else
            {
                // Bordure fer 1px
                GUI.color = new Color(0.42f, 0.38f, 0.46f, 0.56f);
                GUI.DrawTexture(new Rect(r.x, r.y, r.width, 1f), _whiteTex);
                GUI.DrawTexture(new Rect(r.x, r.yMax - 1f, r.width, 1f), _whiteTex);
                GUI.DrawTexture(new Rect(r.x, r.y, 1f, r.height), _whiteTex);
                GUI.DrawTexture(new Rect(r.xMax - 1f, r.y, 1f, r.height), _whiteTex);
            }

            float iconSize = _touchMode ? 36f : (iconKey == "prestige" ? 24f : iconKey == "blood" ? 22f : 20f);
            Rect iconR = new Rect(r.x + 4f, r.center.y - iconSize * 0.5f, iconSize, iconSize);
            if (iconKey == "prestige")
            {
                HudEternalRosePainter.DrawAnimatedRose(iconR, _whiteTex, highlight ? 1f : 0.94f, _rosesPopT, highlight || _rosesPopT > 0.04f, 0.12f);
            }
            else if (iconKey == "blood")
            {
                HudBloodDropPainter.DrawAnimatedBlood(iconR, _whiteTex, highlight ? 1f : 0.94f, _bloodPopT, highlight || _bloodPopT > 0.04f, false, 0.18f);
            }
            else
            {
                Texture2D ic = PixelSpriteFactory.GetUiIcon(iconKey);
                if (ic != null)
                {
                    GUI.color = highlight ? Color.white : new Color(0.92f, 0.88f, 0.94f, 0.92f);
                    iconR.x += 1f;
                    GUI.DrawTexture(iconR, ic);
                }
            }

            Color capCol = highlight
                ? Color.Lerp(col, Color.white, 0.25f)
                : new Color(col.r, col.g, col.b, 0.78f);
            float textX = r.x + (_touchMode ? 45f : 28f);
            float textW = r.xMax - textX - 3f;
            float captionH = _touchMode ? 24f : 14f;
            DrawShadowedLabel(new Rect(textX, r.y + 4f, textW, captionH), label, _currencyCaptionStyle ?? _keyStyle, capCol, 0.82f);
            DrawShadowedLabel(new Rect(textX, r.y + 4f + captionH, textW, _touchMode ? 30f : 22f), val, GrimoireStyle(_currencyValStyle, 24), col, 0.88f);
            GUI.color = prev;
        }

        private void DrawLockedSectionCard(int grimoireTabIndex, string iconKey, string title, string description, Color accent)
        {
            string reason = GetLockedTabReason(grimoireTabIndex, out float progress01);
            float prog = Mathf.Clamp01(progress01);

            GUILayout.Space(8);
            GUILayout.BeginVertical(_cardStyle);
            GUILayout.BeginHorizontal();
            Texture2D ic = ResolveProgressionIcon(iconKey);
            if (ic != null)
            {
                Color oldC = GUI.color;
                GUI.color = new Color(0.65f, 0.58f, 0.70f, 0.85f);
                GUILayout.Box(ic, GUIStyle.none, GUILayout.Width(_touchMode ? 40f : 24f), GUILayout.Height(_touchMode ? 40f : 24f));
                GUI.color = oldC;
            }
            GUILayout.BeginVertical();
            Color prev = GUI.color;
            GUI.color = new Color(accent.r, accent.g, accent.b, 0.85f);
            GUILayout.Label(CrimsonLoc.Pick("[VERROUILLE]  ", "[LOCKED]  ", "[BLOQUEADO]  ") + title, GrimoireStyle(_boldStyle, 23));
            GUI.color = GameCatalog.Hex("#c9bac5");
            GUILayout.Label(description, GrimoireStyle(_smallStyle, 21));
            GUI.color = prev;
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();

            GUILayout.Space(10);
            Color prevR = GUI.color;
            GUI.color = GameCatalog.Hex("#f2cc72");
            GUILayout.Label(CrimsonLoc.Pick("Condition : ", "Unlock: ", "Condicion: ") + reason, GrimoireStyle(_boldStyle, 23));
            GUI.color = prevR;

            GUILayout.Space(4);
            Rect barRect = GUILayoutUtility.GetRect(10f, 10f, GUILayout.ExpandWidth(true));
            Color prevB = GUI.color;
            GUI.color = new Color(0.08f, 0.02f, 0.09f, 0.92f);
            GUI.DrawTexture(barRect, _whiteTex);
            if (prog > 0.002f)
            {
                GUI.color = GameCatalog.Hex("#f2cc72");
                GUI.DrawTexture(new Rect(barRect.x + 1f, barRect.y + 1f, (barRect.width - 2f) * prog, barRect.height - 2f), _whiteTex);
            }
            GUI.color = GameCatalog.Hex("#d4b4be");
            GUILayout.Label($"{Mathf.RoundToInt(prog * 100f)}%", GrimoireStyle(_keyStyle, 19));
            GUI.color = prevB;
            GUILayout.EndVertical();
        }
    }
}
