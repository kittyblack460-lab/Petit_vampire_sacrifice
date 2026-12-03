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
        private GUIStyle _currencyCaptionStyle;

        private bool IsPactsSubTabUnlocked()
        {
            return _state != null && (_state.semesters > 0 || _state.activeBloodPacts != 0 || _state.pendingBloodPacts != 0);
        }

        private bool IsGrimoireTabVisible(int tab)
        {
            if (tab == GrimoireTabMoon) return IsMoonTabUnlocked();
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
            if (IsPlayerClimbingOrDropping())
            {
                ShowToast(CrimsonLoc.Pick(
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
        }

        private void StepGrimoireMainTab(int delta)
        {
            int[] visibleTabs = IsMoonTabUnlocked()
                ? new[] { GrimoireTabShop, GrimoireTabMoon, GrimoireTabEternal }
                : new[] { GrimoireTabShop, GrimoireTabEternal };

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

        private void EnsureGrimoireHeaderStyles()
        {
            if (_currencyCaptionStyle != null || !_stylesInit) return;
            _currencyCaptionStyle = new GUIStyle(_keyStyle)
            {
                fontSize = 10,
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
        }

        private bool DrawGrimoireActionButton(string id, string label, GUIStyle style, bool enabled, params GUILayoutOption[] options)
        {
            int idx = _grimoireFrameActionCursor++;
            if (enabled && _firstAffordableActionIdx < 0)
                _firstAffordableActionIdx = idx;

            bool focused = (_usingGamepad || _grimoireKeyboardFocus) && _drawerOpen && idx == _grimoireFocusIdx;

            bool clicked = DrawBloodyLayoutButton(id, label, style, enabled, options);

            if (focused)
            {
                Rect lastR = GUILayoutUtility.GetLastRect();
                Color prev = GUI.color;
                float p = 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 8f);
                GUI.color = new Color(0.96f, 0.82f, 0.42f, p);
                GUI.DrawTexture(new Rect(lastR.x - 1f, lastR.y - 1f, lastR.width + 2f, 2f), _whiteTex);
                GUI.DrawTexture(new Rect(lastR.x - 1f, lastR.yMax - 1f, lastR.width + 2f, 2f), _whiteTex);
                GUI.DrawTexture(new Rect(lastR.x - 1f, lastR.y - 1f, 2f, lastR.height + 2f), _whiteTex);
                GUI.DrawTexture(new Rect(lastR.xMax - 1f, lastR.y - 1f, 2f, lastR.height + 2f), _whiteTex);
                GUI.color = prev;

                if (Event.current != null && Event.current.type == EventType.Repaint)
                {
                    if (_grimoireAutoScrollPending && _grimoireViewH > 40f && lastR.height > 1f)
                    {
                        if (lastR.y < _shopScroll.y + 18f)
                            _shopScroll.y = Mathf.Max(0f, lastR.y - 24f);
                        else if (lastR.yMax > _shopScroll.y + _grimoireViewH - 18f)
                            _shopScroll.y = Mathf.Max(0f, lastR.yMax - _grimoireViewH + 24f);
                        _grimoireAutoScrollPending = false;
                    }

                    if (_grimoireSubmitRequested && enabled)
                    {
                        _grimoireSubmitRequested = false;
                        clicked = true;
                    }
                }
            }

            return clicked;
        }

        private int DrawSubTabBar(string idPrefix, int active, string[] labels, bool[] dots = null, int[] counts = null)
        {
            bool isRepaint = Event.current != null && Event.current.type == EventType.Repaint;
            GUILayout.BeginHorizontal();
            for (int i = 0; i < labels.Length; i++)
            {
                bool isSel = active == i;
                int cnt = (counts != null && i < counts.Length) ? counts[i] : 0;
                string btnLabel = cnt > 0 ? $"{labels[i]} ({cnt})" : labels[i];
                GUIStyle st = isSel ? _tabActiveStyle : _tabInactiveStyle;
                if (DrawBloodyLayoutButton(idPrefix + "_" + i, btnLabel, st, true, GUILayout.Height(26)))
                {
                    if (active != i)
                    {
                        active = i;
                        _shopScroll.y = 0f;
                        _grimoireFocusIdx = 0;
                        _grimoireAutoFocusFirstAffordable = true;
                    }
                }
                Rect r = GUILayoutUtility.GetLastRect();
                if (isRepaint && r.width > 4f)
                {
                    if (isSel)
                        DrawLandingStyleFocusGlow(r, GameCatalog.Hex("#e11d48"), 0.55f);

                    if (idPrefix == "shop_sub" && i == 1 && !isSel && ShouldDrawTutorialOverlay() && _state.tutorialStep == 5)
                        DrawTutorialSpotlightFrame(r, GameCatalog.Hex("#fb7185"), false, false);

                    if (cnt > 0)
                    {
                        Color prev = GUI.color;
                        GUI.color = isSel ? GameCatalog.Hex("#fde047") : GameCatalog.Hex("#f2cc72");
                        GUI.DrawTexture(new Rect(r.x + 4f, r.y + 1f, r.width - 8f, 2f), _whiteTex);
                        GUI.color = prev;
                    }
                    else if (dots != null && i < dots.Length && dots[i])
                    {
                        Color prev = GUI.color;
                        GUI.color = GameCatalog.Hex("#f2cc72");
                        GUI.DrawTexture(new Rect(r.xMax - 8f, r.y + 3f, 5f, 5f), _whiteTex);
                        GUI.color = prev;
                    }
                }
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(5);
            return active;
        }

        private void DrawRightPanel(float x, float y, float w, float h)
        {
            EnsureGrimoireHeaderStyles();

            // Quick-close sur clic gauche hors du tiroir dans la zone jouable
            if (_drawerOpen && _drawerAnimT > 0.7f && !_showConfirmModal && !_paused && !_isDead
                && Event.current != null && Event.current.type == EventType.MouseDown && Event.current.button == 0)
            {
                Vector2 mp = Event.current.mousePosition;
                Rect firstAscR = GetFirstAscensionIndicatorRect();
                if (mp.x < x - 2f
                    && !GetMinimapRect().Contains(mp)
                    && !GetTopLeftHudRect().Contains(mp)
                    && !GetRankMiniBarRect().Contains(mp)
                    && !GetEternalMoonMiniBarRect().Contains(mp)
                    && !(firstAscR.width > 1f && firstAscR.Contains(mp))
                    && !GetSurvivalTimerRect().Contains(mp))
                {
                    CloseDrawerAndMerchant();
                    Event.current.Use();
                    return;
                }
            }

            DrawSarcophagusDrawerFrame(new Rect(x, y, w, h));

            // 1. En-tete unifie sous la crete ailee (2 onglets au depart, puis 3 avec LUNE)
            const float topInset = 24f;
            float tabY = y + topInset;
            float closeW = 28f;
            _activeTab = NormalizeVisibleGrimoireTab(_activeTab);

            bool showMoonTab = IsMoonTabUnlocked();
            int tabCount = showMoonTab ? 3 : 2;
            float gap = 5f;
            float tabW = (w - 24f - closeW - gap * tabCount) / tabCount;
            float tx = x + 10f;

            // Onglet 1 : BOUTIQUE
            int shopCnt = CountAffordableShopTotal();
            string shopLbl = shopCnt > 0 ? $"{T("BOUTIQUE")} ({shopCnt})" : T("BOUTIQUE");
            Rect tabShopR = new Rect(tx, tabY, tabW, 28f);
            if (DrawBloodyButton("tab_shop", tabShopR, shopLbl, _activeTab == GrimoireTabShop ? _tabActiveStyle : _tabInactiveStyle))
                SwitchMainTab(GrimoireTabShop);
            if (_activeTab == GrimoireTabShop)
                DrawLandingStyleFocusGlow(tabShopR, GameCatalog.Hex("#e11d48"), 0.85f);
            tx += tabW + gap;

            // Onglet 2 (progressif) : LUNE (Morgana)
            if (showMoonTab)
            {
                bool bossReady = IsCurrentSealReadyForBoss();
                string moonLbl = bossReady
                    ? CrimsonLoc.Pick("LUNE !", "MOON!", "LUNA!")
                    : T("LUNE");
                GUIStyle moonStyle = _activeTab == GrimoireTabMoon ? _btnPurpleStyle : _tabInactiveStyle;
                Rect tabMoonR = new Rect(tx, tabY, tabW, 28f);
                if (DrawBloodyButton("tab_moon", tabMoonR, moonLbl, moonStyle))
                    SwitchMainTab(GrimoireTabMoon);
                if (_activeTab == GrimoireTabMoon)
                {
                    DrawLandingStyleFocusGlow(tabMoonR, GameCatalog.Hex("#c084fc"), 0.85f);
                }
                else if (bossReady)
                {
                    float bossPulse = 0.50f + 0.50f * Mathf.Sin(Time.unscaledTime * 6.5f);
                    DrawLandingStyleFocusGlow(tabMoonR, GameCatalog.Hex("#f2cc72"), 0.55f + 0.45f * bossPulse);
                }
                tx += tabW + gap;
            }

            // Onglet 3 : ETERNEL
            bool seleneUnlocked = IsSeleneAwake();
            int etCnt = seleneUnlocked ? CountAffordableEternalTotal() : 0;
            string baseEternalLbl = seleneUnlocked
                ? T("ETERNEL")
                : CrimsonLoc.Pick("[VERR.] ETERNEL", "[LOCK] ETERNAL", "[BLOQ.] ETERNO");
            string eternalLbl = etCnt > 0 ? $"{T("ETERNEL")} ({etCnt})" : baseEternalLbl;
            GUIStyle eternalStyle = (_activeTab == GrimoireTabEternal && seleneUnlocked) ? _btnGoldStyle : _tabInactiveStyle;
            Rect tabEternalR = new Rect(tx, tabY, tabW, 28f);
            _tutorialRectEternalTab = tabEternalR;
            Color prevT = GUI.color;
            if (!seleneUnlocked) GUI.color = new Color(0.70f, 0.64f, 0.74f, 0.88f);
            if (DrawBloodyButton("tab_eternal", tabEternalR, eternalLbl, eternalStyle))
                SwitchMainTab(GrimoireTabEternal);
            GUI.color = prevT;
            if (_activeTab == GrimoireTabEternal && seleneUnlocked)
            {
                DrawLandingStyleFocusGlow(tabEternalR, GameCatalog.Hex("#f2cc72"), 0.85f);
            }
            else if (IsFirstSelfSacrificeReady())
            {
                float firstAscPulse = 0.50f + 0.50f * Mathf.Sin(Time.unscaledTime * 6.5f);
                DrawLandingStyleFocusGlow(tabEternalR, GameCatalog.Hex("#fde047"), 0.55f + 0.45f * firstAscPulse);
            }

            if (DrawBloodyButton("btn_close", new Rect(x + w - closeW - 10f, tabY, closeW, 28f), "X", _tabInactiveStyle))
                CloseDrawerAndMerchant();

            // 2. Trois cartouches sarcophage distinctes des monnaies (Sang, Charme, Roses)
            float curY = y + topInset + 33f;
            const float curH = 44f;
            const float curGap = 5f;
            float curX = x + 10f;
            float cellW = (w - 20f - curGap * 2f) / 3f;
            bool hlBlood = _activeTab == GrimoireTabShop || _activeTab == GrimoireTabMoon;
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
                CrimsonLoc.Pick("CHARME", "CHARM", "ENCANTO"),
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
            if (spiderH > 1f)
            {
                DrawPinnedSpiderChart(new Rect(x + 10f, contentTop, w - 20f, spiderH));
                contentTop += spiderH + 5f;
            }

            Rect contentRect = new Rect(x + 10f, contentTop, w - 20f, Mathf.Max(80f, (y + h - 10f - footerH) - contentTop));
            _grimoireViewH = contentRect.height;

            _grimoireFrameActionCursor = 0;
            _firstAffordableActionIdx = -1;
            BeginSpiderPreviewFrame();

            GUILayout.BeginArea(contentRect);
            _shopScroll = GUILayout.BeginScrollView(_shopScroll);

            if (_activeTab == GrimoireTabMoon && showMoonTab)
            {
                DrawEternalMoonTab();
            }
            else if (_activeTab == GrimoireTabShop)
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
            CommitSpiderPreviewFrame();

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
            }

            if (_usingGamepad)
            {
                Color prev = GUI.color;
                GUI.color = GameCatalog.Hex("#c4b5c8");
                string lbRb = $"{CrimsonGamepadLabels.LeftBumper()}/{CrimsonGamepadLabels.RightBumper()}";
                string ltRt = $"{CrimsonGamepadLabels.LeftTrigger()}/{CrimsonGamepadLabels.RightTrigger()}";
                string okBtn = CrimsonGamepadLabels.Confirm();
                string backBtn = CrimsonGamepadLabels.CancelShort();
                string footerHint = HasActiveTabSubTabs()
                    ? CrimsonLoc.Pick(
                        $"[{lbRb}] Onglet   [{ltRt}] Sous-onglet   [{okBtn}] Valider   [{backBtn}] Fermer",
                        $"[{lbRb}] Tab   [{ltRt}] Sub-tab   [{okBtn}] Confirm   [{backBtn}] Close",
                        $"[{lbRb}] Pestana   [{ltRt}] Subpestana   [{okBtn}] Aceptar   [{backBtn}] Cerrar")
                    : CrimsonLoc.Pick(
                        $"[{lbRb}] Onglet   [{okBtn}] Valider   [{backBtn}] Fermer",
                        $"[{lbRb}] Tab   [{okBtn}] Confirm   [{backBtn}] Close",
                        $"[{lbRb}] Pestana   [{okBtn}] Aceptar   [{backBtn}] Cerrar");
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

            if (iconKey == "prestige")
            {
                Rect iconR = new Rect(r.x + 4f, r.y + (r.height - 24f) * 0.5f, 24f, 24f);
                HudEternalRosePainter.DrawAnimatedRose(iconR, _whiteTex, highlight ? 1f : 0.94f, _rosesPopT, highlight || _rosesPopT > 0.04f, 0.12f);
            }
            else if (iconKey == "blood")
            {
                Rect iconR = new Rect(r.x + 4f, r.y + (r.height - 22f) * 0.5f, 22f, 22f);
                HudBloodDropPainter.DrawAnimatedBlood(iconR, _whiteTex, highlight ? 1f : 0.94f, _bloodPopT, highlight || _bloodPopT > 0.04f, false, 0.18f);
            }
            else
            {
                Texture2D ic = PixelSpriteFactory.GetUiIcon(iconKey);
                if (ic != null)
                {
                    GUI.color = highlight ? Color.white : new Color(0.92f, 0.88f, 0.94f, 0.92f);
                    GUI.DrawTexture(new Rect(r.x + 5f, r.y + (r.height - 20f) * 0.5f, 20f, 20f), ic);
                }
            }

            Color capCol = highlight
                ? Color.Lerp(col, Color.white, 0.25f)
                : new Color(col.r, col.g, col.b, 0.78f);
            DrawShadowedLabel(new Rect(r.x + 28f, r.y + 4f, r.width - 31f, 14f), label, _currencyCaptionStyle ?? _keyStyle, capCol, 0.82f);
            DrawShadowedLabel(new Rect(r.x + 28f, r.y + 18f, r.width - 31f, 22f), val, _currencyValStyle, col, 0.88f);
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
                GUILayout.Box(ic, GUIStyle.none, GUILayout.Width(24), GUILayout.Height(24));
                GUI.color = oldC;
            }
            GUILayout.BeginVertical();
            Color prev = GUI.color;
            GUI.color = new Color(accent.r, accent.g, accent.b, 0.85f);
            GUILayout.Label(CrimsonLoc.Pick("[VERROUILLE]  ", "[LOCKED]  ", "[BLOQUEADO]  ") + title, _boldStyle);
            GUI.color = GameCatalog.Hex("#c9bac5");
            GUILayout.Label(description, _smallStyle);
            GUI.color = prev;
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();

            GUILayout.Space(10);
            Color prevR = GUI.color;
            GUI.color = GameCatalog.Hex("#f2cc72");
            GUILayout.Label(CrimsonLoc.Pick("Condition : ", "Unlock: ", "Condicion: ") + reason, _boldStyle);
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
            GUILayout.Label($"{Mathf.RoundToInt(prog * 100f)}%", _keyStyle);
            GUI.color = prevB;
            GUILayout.EndVertical();
        }
    }
}
