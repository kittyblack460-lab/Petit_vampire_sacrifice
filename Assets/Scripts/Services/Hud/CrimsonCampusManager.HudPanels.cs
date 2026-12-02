using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // Sous-onglets du Grimoire (divulgation progressive)
        private int _shopSubTab;       // 0 = Pouvoirs, 1 = Look
        private int _rosterSubTab;     // 0 = Archetypes, 1 = Meute
        private int _missionSubTab;    // 0 = Actif, 1 = Journal
        private int _missionChapter = 1;
        private int _moonSubTab;       // 0 = Offrande, 1 = Sceaux
        private int _prestigeSubTab;   // 0 = Ascension, 1 = Reliques, 2 = Pactes, 3 = Stats
        private int _metaBranchFilter; // 0 = Tous, 1..5 = branche

        private int _grimoireFrameActionCursor;
        private float _grimoireViewH;
        private bool _grimoireAutoScrollPending;

        private void StepGrimoireSubTab(int delta)
        {
            if (_activeMerchantPanel == 1)
            {
                _shopSubTab = (_shopSubTab + delta + 2) % 2;
            }
            else if (_activeMerchantPanel == 2)
            {
                _prestigeSubTab = (_prestigeSubTab + delta + 4) % 4;
            }
            else if (_activeMerchantPanel == 3)
            {
                _moonSubTab = (_moonSubTab + delta + 2) % 2;
            }
            else
            {
                switch (_activeTab)
                {
                    case 0: _shopSubTab = (_shopSubTab + delta + 2) % 2; break;
                    case 1: _prestigeSubTab = (_prestigeSubTab + delta + 4) % 4; break;
                }
            }
            _shopScroll.y = 0f;
            _grimoireFocusIdx = 0;
        }

        private bool DrawGrimoireActionButton(string id, string label, GUIStyle style, bool enabled, params GUILayoutOption[] options)
        {
            int idx = _grimoireFrameActionCursor++;
            bool focused = _usingGamepad && _drawerOpen && idx == _grimoireFocusIdx;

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

        private int DrawSubTabBar(string idPrefix, int active, string[] labels, bool[] dots = null)
        {
            GUILayout.BeginHorizontal();
            for (int i = 0; i < labels.Length; i++)
            {
                bool isSel = active == i;
                GUIStyle st = isSel ? _btnRedStyle : _btnDarkStyle;
                if (DrawBloodyLayoutButton(idPrefix + "_" + i, labels[i], st, true, GUILayout.Height(24)))
                {
                    if (active != i)
                    {
                        active = i;
                        _shopScroll.y = 0f;
                        _grimoireFocusIdx = 0;
                    }
                }
                if (dots != null && i < dots.Length && dots[i])
                {
                    Rect r = GUILayoutUtility.GetLastRect();
                    Color prev = GUI.color;
                    GUI.color = GameCatalog.Hex("#f2cc72");
                    GUI.DrawTexture(new Rect(r.xMax - 8f, r.y + 3f, 5f, 5f), _whiteTex);
                    GUI.color = prev;
                }
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(5);
            return active;
        }

        private void DrawRightPanel(float x, float y, float w, float h)
        {
            DrawSarcophagusPanel(new Rect(x, y, w, h), showTopCrest: true, showCornerSkulls: true, showBotGem: true, showCross: false, velvetDarkenAlpha: 0.42f);

            // 1. En-tete : soit panneau PNJ Morgana (Lune Eternelle), soit 2 onglets essentiels du Grimoire [B / SEL] + [X]
            float closeW = 28f;
            if (_activeMerchantPanel == 3)
            {
                Rect hdrR = new Rect(x + 8f, y + 8f, w - 20f - closeW, 28f);
                GUI.Box(hdrR, GUIContent.none, _cardBuyStyle);
                Color accent = GameCatalog.Hex("#c084fc");
                Color prevH = GUI.color;
                GUI.color = accent;
                GUI.DrawTexture(new Rect(hdrR.x + 2f, hdrR.y + 3f, 3f, hdrR.height - 6f), _whiteTex);
                GUI.color = Color.white;
                Texture2D hdrIcon = ResolveProgressionIcon("eternal_moon");
                if (hdrIcon != null)
                    GUI.DrawTexture(new Rect(hdrR.x + 10f, hdrR.y + 5f, 18f, 18f), hdrIcon);
                GUI.color = accent;
                string hdrTitle = CrimsonLoc.Pick("MORGANA - LUNE ETERNELLE", "MORGANA - ETERNAL MOON", "MORGANA - LUNA ETERNA");
                GUI.Label(new Rect(hdrR.x + 33f, hdrR.y + 3f, hdrR.width - 38f, 22f), hdrTitle, _boldStyle);
                GUI.color = prevH;

                if (DrawBloodyButton("btn_close", new Rect(x + w - closeW - 8f, y + 8f, closeW, 28f), "X", _btnDarkStyle))
                    CloseDrawerAndMerchant();
            }
            else
            {
                _activeTab = Mathf.Clamp(_activeTab, 0, GrimoireTabCount - 1);
                float gap = 5f;
                float tabW = (w - 20f - closeW - gap * 2f) / 2f;
                float tx = x + 8f;

                if (DrawBloodyButton("tab_0", new Rect(tx, y + 8f, tabW, 28f), T("BOUTIQUE"), _activeTab == 0 ? _btnRedStyle : _btnDarkStyle))
                    SwitchMainTab(0);
                tx += tabW + gap;

                bool seleneUnlocked = IsSeleneAwake();
                string eternalLbl = seleneUnlocked
                    ? T("ETERNEL")
                    : CrimsonLoc.Pick("[VERR.] ETERNEL", "[LOCK] ETERNAL", "[BLOQ.] ETERNO");
                GUIStyle eternalStyle = (_activeTab == 1 && seleneUnlocked) ? _btnGoldStyle : _btnDarkStyle;
                Color prevT = GUI.color;
                if (!seleneUnlocked) GUI.color = new Color(0.70f, 0.64f, 0.74f, 0.88f);
                if (DrawBloodyButton("tab_1", new Rect(tx, y + 8f, tabW, 28f), eternalLbl, eternalStyle))
                    SwitchMainTab(1);
                GUI.color = prevT;

                if (DrawBloodyButton("btn_close", new Rect(x + w - closeW - 8f, y + 8f, closeW, 28f), "X", _btnDarkStyle))
                    CloseDrawerAndMerchant();
            }

            // 2. Bandeau explicite des 3 monnaies (Sang = Run, Charme = Palier, Roses = Permanent)
            Rect resBar = new Rect(x + 8f, y + 40f, w - 16f, 44f);
            GUI.Box(resBar, GUIContent.none, _cardStyle);
            float colW = (resBar.width - 12f) / 3f;
            bool hlBlood = _activeMerchantPanel == 1 || _activeMerchantPanel == 3 || (_activeMerchantPanel == 0 && _activeTab == 0);
            bool hlCharm = false;
            bool hlRoses = _activeMerchantPanel == 2 || (_activeMerchantPanel == 0 && _activeTab == 1);
            DrawGrimoireCurrencyCell(resBar.x + 6f, resBar.y + 3f, colW, "blood", CrimsonLoc.Pick("SANG (Run)", "BLOOD (Run)", "SANGRE (Run)"), GameCatalog.FormatNumber(_state.blood), GameCatalog.Hex("#ff8095"), hlBlood);
            DrawGrimoireCurrencyCell(resBar.x + 6f + colW, resBar.y + 3f, colW, "star", CrimsonLoc.Pick("CHARME", "CHARM", "ENCANTO"), GetAllure().ToString(), GameCatalog.Hex("#e8d5dc"), hlCharm);
            DrawGrimoireCurrencyCell(resBar.x + 6f + colW * 2f, resBar.y + 3f, colW, "prestige", CrimsonLoc.Pick("ROSES (Perm.)", "ROSES (Perm.)", "ROSAS (Perm.)"), _state.roses.ToString(), GameCatalog.Hex("#f2cc72"), hlRoses);

            float footerH = _usingGamepad ? 24f : 0f;
            Rect contentRect = new Rect(x + 10f, y + 88f, w - 20f, h - 96f - footerH);
            _grimoireViewH = contentRect.height;

            _grimoireFrameActionCursor = 0;

            GUILayout.BeginArea(contentRect);
            _shopScroll = GUILayout.BeginScrollView(_shopScroll);

            if (_activeMerchantPanel == 3)
            {
                DrawGuideHeaderCard(
                    "eternal_moon",
                    CrimsonLoc.Pick("Qui : Morgana, Mage Lunaire (Nord)", "Who: Morgana, Lunar Mage (North)", "Quien: Morgana, Maga Lunar (Norte)"),
                    CrimsonLoc.Pick(
                        "Offre ton SANG pour charger la Lune, briser les 5 Sceaux et invoquer les Boss de Sceau.",
                        "Offer BLOOD to charge the Moon, break the 5 Seals and summon Seal Bosses.",
                        "Ofrece SANGRE para cargar la Luna, romper los 5 Sellos e invocar a los Jefes."),
                    GameCatalog.Hex("#c084fc"));
                DrawEternalMoonTab();
            }
            else if (_activeTab == 0)
            {
                DrawShopTab();
            }
            else
            {
                if (!IsSeleneAwake())
                {
                    DrawLockedSectionCard(
                        1,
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
                    DrawGuideHeaderCard(
                        "prestige",
                        CrimsonLoc.Pick("SANCTUAIRE ETERNEL", "ETERNAL SANCTUARY", "SANTUARIO ETERNO"),
                        CrimsonLoc.Pick(
                            "Convertis ton Sang de run en ROSES (permanentes) via l'Ascension pour acheter des Reliques.",
                            "Convert your run Blood into permanent ROSES via Ascension to buy Relics.",
                            "Convierte tu Sangre de partida en ROSAS (permanentes) via Ascension para comprar Reliquias."),
                        GameCatalog.Hex("#f2cc72"));
                    DrawPrestigeTab();
                }
            }

            GUILayout.EndScrollView();
            GUILayout.EndArea();

            _grimoireActionCount = _grimoireFrameActionCursor;
            if (_grimoireActionCount > 0)
                _grimoireFocusIdx = Mathf.Clamp(_grimoireFocusIdx, 0, _grimoireActionCount - 1);
            else
                _grimoireFocusIdx = 0;
            if (Event.current != null && Event.current.type == EventType.Repaint)
                _grimoireSubmitRequested = false;

            if (_usingGamepad)
            {
                Color prev = GUI.color;
                GUI.color = GameCatalog.Hex("#c4b5c8");
                string footerHint = _activeMerchantPanel > 0
                    ? CrimsonLoc.Pick(
                        "[LT/RT] Sous-onglet   [A] Valider   [B] Fermer",
                        "[LT/RT] Sub-tab   [A] Confirm   [B] Close",
                        "[LT/RT] Subpestana   [A] Aceptar   [B] Cerrar")
                    : CrimsonLoc.Pick(
                        "[LB/RB] Onglet   [LT/RT] Sous-onglet   [A] Valider   [B] Fermer",
                        "[LB/RB] Tab   [LT/RT] Sub-tab   [A] Confirm   [B] Close",
                        "[LB/RB] Pestana   [LT/RT] Subpestana   [A] Aceptar   [B] Cerrar");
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
            }
        }

        private void DrawGrimoireCurrencyCell(float x, float y, float w, string iconKey, string label, string val, Color col, bool highlight = false)
        {
            Color prev = GUI.color;
            if (highlight)
            {
                GUI.color = new Color(col.r, col.g, col.b, 0.14f);
                GUI.DrawTexture(new Rect(x - 3f, y, w - 2f, 38f), _whiteTex);
                GUI.color = new Color(col.r, col.g, col.b, 0.85f);
                GUI.DrawTexture(new Rect(x - 3f, y + 36f, w - 2f, 2f), _whiteTex);
                GUI.color = Color.white;
            }
            Texture2D ic = PixelSpriteFactory.GetUiIcon(iconKey);
            if (ic != null) GUI.DrawTexture(new Rect(x, y + 11f, 18f, 18f), ic);
            GUI.color = new Color(col.r, col.g, col.b, highlight ? 1f : 0.85f);
            GUI.Label(new Rect(x + 21f, y + 1f, w - 23f, 16f), label, _keyStyle);
            GUI.color = col;
            GUI.Label(new Rect(x + 21f, y + 16f, w - 23f, 22f), val, _boldStyle);
            GUI.color = prev;
        }

        private void DrawGuideHeaderCard(string iconKey, string title, string body, Color accent)
        {
            GUILayout.BeginVertical(_cardStyle);
            GUILayout.BeginHorizontal();
            Texture2D ic = ResolveProgressionIcon(iconKey);
            if (ic != null)
                GUILayout.Box(ic, GUIStyle.none, GUILayout.Width(18), GUILayout.Height(18));
            GUILayout.BeginVertical();
            Color prev = GUI.color;
            GUI.color = accent;
            GUILayout.Label(title, _boldStyle);
            GUI.color = GameCatalog.Hex("#e2d4dc");
            GUILayout.Label(body, _smallStyle);
            GUI.color = prev;
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            Rect cardR = GUILayoutUtility.GetLastRect();
            if (cardR.height > 4f)
            {
                Color prevL = GUI.color;
                GUI.color = new Color(accent.r, accent.g, accent.b, 0.85f);
                GUI.DrawTexture(new Rect(cardR.x + 2f, cardR.y + 3f, 3f, cardR.height - 6f), _whiteTex);
                GUI.color = prevL;
            }
            GUILayout.Space(5);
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

        private void DrawCurrencyBanner(string iconKey, string text, Color accent)
        {
            GUILayout.BeginHorizontal(_cardStyle);
            Texture2D ic = PixelSpriteFactory.GetUiIcon(iconKey);
            if (ic != null) GUILayout.Box(ic, GUIStyle.none, GUILayout.Width(16), GUILayout.Height(16));
            Color prev = GUI.color;
            GUI.color = accent;
            GUILayout.Label(text, _smallStyle);
            GUI.color = prev;
            GUILayout.EndHorizontal();
            GUILayout.Space(4);
        }

        private bool HasAffordableRepeatable()
        {
            if (!IsCharmPulseUnlocked() && _state.blood >= CharmPulseUnlockCost)
                return true;
            if (!IsDashUnlocked() && _state.blood >= BatDashUnlockCost)
                return true;
            foreach (RepeatableUpgrade rep in GameCatalog.RepeatableUpgrades)
                if (GetRepLevel(rep.Id) < rep.MaxLevel && _state.blood >= GetRepCost(rep))
                    return true;
            return false;
        }

        private bool HasAffordableSexy()
        {
            foreach (SexyUpgrade u in GameCatalog.SexyUpgrades)
                if (!_state.upgrades.Contains(u.Id) && _state.blood >= u.Cost)
                    return true;
            return false;
        }

        private void DrawShopTab()
        {
            _shopSubTab = DrawSubTabBar(
                "shop_sub",
                _shopSubTab,
                new[] { T("POUVOIRS"), T("LOOK") },
                new[] { HasAffordableRepeatable(), HasAffordableSexy() });

            DrawShopRankProgressCard();

            if (_shopSubTab == 0)
            {
                // 1. Pouvoir deblocable : Baiser de Charme [A / ESPACE]
                bool pulseUnlocked = IsCharmPulseUnlocked();
                bool canBuyPulse = !pulseUnlocked && _state.blood >= CharmPulseUnlockCost;
                Color pulseRoleCol = GetUpgradeRoleColor("charm_pulse");
                GUILayout.BeginVertical(canBuyPulse ? _cardBuyStyle : _cardStyle);
                GUILayout.BeginHorizontal();
                GUILayout.Space(4);
                GUILayout.Box(PixelSpriteFactory.GetUiIcon("eye"), GUIStyle.none, GUILayout.Width(28), GUILayout.Height(28));
                GUILayout.BeginVertical();
                GUILayout.Label(pulseUnlocked
                    ? CrimsonLoc.Pick("Baiser de Charme  (Actif)", "Charm Kiss  (Active)", "Beso de Encanto  (Activo)")
                    : CrimsonLoc.Pick("Baiser de Charme  [A]", "Charm Kiss  [A]", "Beso de Encanto  [A]"), _boldStyle);
                DrawUpgradeStatBadges(GetCharmPulseBadges());
                GUILayout.Label(GetSimpleUpgradeTagline("charm_pulse"), _smallStyle);
                GUILayout.EndVertical();
                string pulseBtnLbl = pulseUnlocked ? T("ACTIF") : GameCatalog.FormatNumber(CharmPulseUnlockCost) + "\n" + T("Sang");
                if (DrawGrimoireActionButton("buy_charm_pulse", pulseBtnLbl, canBuyPulse ? _btnGoldStyle : _btnDarkStyle, canBuyPulse, GUILayout.Width(78), GUILayout.Height(36)))
                    BuyCharmPulseUnlock();
                GUILayout.EndHorizontal();
                GUILayout.EndVertical();
                Rect pulseCardR = GUILayoutUtility.GetLastRect();
                DrawUpgradeCardRoleStripe(pulseCardR, pulseRoleCol);
                float pulseCardHov = TrackHudHover("card_charm_pulse", pulseCardR, true);
                if (pulseCardHov > 0.01f) DrawBloodyHoverOverlay(pulseCardR, pulseCardHov * (canBuyPulse ? 0.90f : 0.35f), false);
                GUILayout.Space(4);

                // 2. Pouvoir deblocable : Forme Chauve-Souris (Dash)
                bool dashUnlocked = IsDashUnlocked();
                bool canBuyDash = !dashUnlocked && _state.blood >= BatDashUnlockCost;
                Color dashRoleCol = GetUpgradeRoleColor("bat_dash");
                GUILayout.BeginVertical(canBuyDash ? _cardBuyStyle : _cardStyle);
                GUILayout.BeginHorizontal();
                GUILayout.Space(4);
                GUILayout.Box(PixelSpriteFactory.GetUiIcon("bat"), GUIStyle.none, GUILayout.Width(28), GUILayout.Height(28));
                GUILayout.BeginVertical();
                GUILayout.Label(dashUnlocked
                    ? CrimsonLoc.Pick("Forme Chauve-Souris  (Actif)", "Bat Form  (Active)", "Forma Murcielago  (Activo)")
                    : CrimsonLoc.Pick("Forme Chauve-Souris  (Dash)", "Bat Form  (Dash)", "Forma Murcielago  (Dash)"), _boldStyle);
                DrawUpgradeStatBadges(GetBatDashBadges());
                GUILayout.Label(GetSimpleUpgradeTagline("bat_dash"), _smallStyle);
                GUILayout.EndVertical();
                string dashBtnLbl = dashUnlocked ? T("ACTIF") : GameCatalog.FormatNumber(BatDashUnlockCost) + "\n" + T("Sang");
                if (DrawGrimoireActionButton("buy_bat_dash", dashBtnLbl, canBuyDash ? _btnGoldStyle : _btnDarkStyle, canBuyDash, GUILayout.Width(78), GUILayout.Height(36)))
                    BuyBatDashUnlock();
                GUILayout.EndHorizontal();
                GUILayout.EndVertical();
                Rect dashCardR = GUILayoutUtility.GetLastRect();
                DrawUpgradeCardRoleStripe(dashCardR, dashRoleCol);
                float dashCardHov = TrackHudHover("card_bat_dash", dashCardR, true);
                if (dashCardHov > 0.01f) DrawBloodyHoverOverlay(dashCardR, dashCardHov * (canBuyDash ? 0.90f : 0.35f), false);
                GUILayout.Space(4);

                foreach (RepeatableUpgrade rep in GameCatalog.RepeatableUpgrades)
                {
                    int lvl = GetRepLevel(rep.Id);
                    bool maxed = lvl >= rep.MaxLevel;
                    double cost = GetRepCost(rep);
                    bool canBuy = !maxed && _state.blood >= cost;
                    Color roleCol = GetUpgradeRoleColor(rep.Id);

                    GUILayout.BeginVertical(canBuy ? _cardBuyStyle : _cardStyle);
                    GUILayout.BeginHorizontal();
                    GUILayout.Space(4);
                    GUILayout.Box(PixelSpriteFactory.GetUiIcon(rep.IconKey), GUIStyle.none, GUILayout.Width(28), GUILayout.Height(28));
                    GUILayout.BeginVertical();
                    GUILayout.Label($"{T(rep.Name)}  {CrimsonLoc.Pick("N.", "Lv.", "Nv.")}{lvl}/{rep.MaxLevel}", _boldStyle);
                    DrawUpgradeLevelBar(lvl, rep.MaxLevel, roleCol);
                    DrawUpgradeStatBadges(GetRepeatableBadges(rep));
                    string tag = GetSimpleUpgradeTagline(rep.Id);
                    GUILayout.Label(string.IsNullOrEmpty(tag) ? T(rep.Description) : tag, _smallStyle);
                    GUILayout.EndVertical();
                    string repLbl = maxed ? "MAX" : GameCatalog.FormatNumber(cost) + "\n" + T("Sang");
                    if (DrawGrimoireActionButton("buy_" + rep.Id, repLbl, canBuy ? _btnRedStyle : _btnDarkStyle, canBuy, GUILayout.Width(78), GUILayout.Height(36)))
                        BuyRepeatable(rep);
                    GUILayout.EndHorizontal();
                    GUILayout.EndVertical();
                    Rect cardR = GUILayoutUtility.GetLastRect();
                    DrawUpgradeCardRoleStripe(cardR, roleCol);
                    float cardHov = TrackHudHover("card_" + rep.Id, cardR, true);
                    if (cardHov > 0.01f) DrawBloodyHoverOverlay(cardR, cardHov * (canBuy ? 0.85f : 0.35f), false);
                    GUILayout.Space(4);
                }
            }
            else
            {
                foreach (SexyUpgrade u in GameCatalog.SexyUpgrades)
                {
                    bool owned = _state.upgrades.Contains(u.Id);
                    bool canBuy = !owned && _state.blood >= u.Cost;
                    Color roleCol = GetUpgradeRoleColor(u.Id);

                    GUILayout.BeginVertical(canBuy ? _cardBuyStyle : _cardStyle);
                    GUILayout.BeginHorizontal();
                    GUILayout.Space(4);
                    GUILayout.Box(PixelSpriteFactory.GetUiIcon(u.IconKey), GUIStyle.none, GUILayout.Width(28), GUILayout.Height(28));
                    GUILayout.BeginVertical();
                    string titleSuffix = u.ChangesSprite ? "  [LOOK]" : "";
                    GUILayout.Label(T(u.Name) + titleSuffix, _boldStyle);
                    DrawUpgradeStatBadges(GetSexyUpgradeBadges(u));
                    string tag = GetSimpleUpgradeTagline(u.Id);
                    GUILayout.Label(string.IsNullOrEmpty(tag) ? T(u.Description) : tag, _smallStyle);
                    GUILayout.EndVertical();
                    string lbl = owned ? T("EQUIPE") : GameCatalog.FormatNumber(u.Cost) + "\n" + T("Sang");
                    if (DrawGrimoireActionButton("buy_" + u.Id, lbl, canBuy ? _btnRedStyle : _btnDarkStyle, canBuy, GUILayout.Width(78), GUILayout.Height(36)))
                        BuySexyUpgrade(u);
                    GUILayout.EndHorizontal();
                    GUILayout.EndVertical();
                    Rect cardR = GUILayoutUtility.GetLastRect();
                    DrawUpgradeCardRoleStripe(cardR, roleCol);
                    float cardHov = TrackHudHover("card_" + u.Id, cardR, true);
                    if (cardHov > 0.01f) DrawBloodyHoverOverlay(cardR, cardHov * (canBuy ? 0.90f : 0.35f), false);
                    GUILayout.Space(4);
                }
            }
        }

        private void DrawRosterTab()
        {
            _rosterSubTab = DrawSubTabBar("roster_sub", _rosterSubTab, new[] { T("ARCHETYPES"), T("RESUME") });

            int allure = GetAllure();
            double mult = GetBloodMultiplier();

            if (_rosterSubTab == 1)
            {
                int slimCount = 0, avgCount = 0, curvyCount = 0;
                int[] originCounts = new int[GirlDiversity.OriginCount];
                for (int i = 0; i < _followers.Count; i++)
                {
                    GirlDiversity.UnpackVariant(_followers[i].Variant, out GirlOrigin o, out GirlBodyType b, out _);
                    originCounts[(int)o]++;
                    if (b == GirlBodyType.Slim) slimCount++;
                    else if (b == GirlBodyType.Curvy) curvyCount++;
                    else avgCount++;
                }
                int distinctOrigins = 0;
                for (int i = 0; i < originCounts.Length; i++) if (originCounts[i] > 0) distinctOrigins++;

                GUILayout.BeginVertical(_cardBuyStyle);
                GUILayout.Label($"{T("MEUTE")} : {_followers.Count}   |   Combo : x{GetCrowdComboMult():0.00}", _boldStyle);
                GUILayout.Label(CrimsonLoc.Pick($"Origines : {distinctOrigins}/{GirlDiversity.OriginCount}", $"Origins: {distinctOrigins}/{GirlDiversity.OriginCount}", $"Origenes: {distinctOrigins}/{GirlDiversity.OriginCount}"), _smallStyle);
                GUILayout.Label(CrimsonLoc.Pick($"Minces : {slimCount}  |  Athletiques : {avgCount}  |  Rondes : {curvyCount}", $"Slim: {slimCount}  |  Athletic: {avgCount}  |  Curvy: {curvyCount}", $"Esbeltas: {slimCount}  |  Atleticas: {avgCount}  |  Curvy: {curvyCount}"), _smallStyle);
                GUILayout.EndVertical();
                GUILayout.Space(6);

                GUILayout.BeginVertical(_cardStyle);
                int hunterThresh = CrimsonBalance.CalcHunterThreshold(_state);
                double wolfThresh = CrimsonBalance.CalcWerewolfBloodThreshold(_state);
                GUILayout.Label(CrimsonLoc.Pick($"Seuil Chasseur : {_followers.Count} / {hunterThresh}", $"Hunter Threshold: {_followers.Count} / {hunterThresh}", $"Umbral Cazador: {_followers.Count} / {hunterThresh}"), _smallStyle);
                GUILayout.Label(CrimsonLoc.Pick($"Seuil Loup-Garou : {GameCatalog.FormatNumber(wolfThresh)} Sang", $"Werewolf Threshold: {GameCatalog.FormatNumber(wolfThresh)} Blood", $"Umbral Hombre Lobo: {GameCatalog.FormatNumber(wolfThresh)} Sangre"), _smallStyle);
                GUILayout.Label(CrimsonLoc.Pick($"Multiplicateur Sang : x{mult:0.00}", $"Blood Multiplier: x{mult:0.00}", $"Multiplicador Sangre: x{mult:0.00}"), _smallStyle);
                GUILayout.EndVertical();
                return;
            }

            DrawCurrencyBanner("star", CrimsonLoc.Pick("Palier Meute : CHARME (debloque nouvelles etudiantes)", "Pack Tier: CHARM (unlocks new students)", "Nivel Manada: ENCANTO (desbloquea nuevas estudiantes)"), GameCatalog.Hex("#e8d5dc"));

            List<GirlArchetype> sorted = new List<GirlArchetype>(GameCatalog.GirlTypes);
            sorted.Sort((a, b) => a.ReqAllure != b.ReqAllure ? a.ReqAllure.CompareTo(b.ReqAllure) : a.Index.CompareTo(b.Index));

            int previewCycle = Mathf.FloorToInt(Time.unscaledTime * 0.45f);

            foreach (GirlArchetype g in sorted)
            {
                bool unlocked = allure >= g.ReqAllure;
                int count = g.Index < _state.girlCounts.Length ? _state.girlCounts[g.Index] : 0;
                int sac = g.Index < _state.sacrificedCounts.Length ? _state.sacrificedCounts[g.Index] : 0;
                double valEach = Math.Round(g.SacrificeBlood * mult);

                GirlOrigin prevOrigin = (GirlOrigin)((previewCycle + g.Index) % GirlDiversity.OriginCount);
                GirlBodyType prevBody = (GirlBodyType)((previewCycle / 2 + g.Index) % GirlDiversity.BodyTypeCount);
                int prevStyle = (previewCycle / 3 + g.Index) % GirlDiversity.StyleCount;
                int prevVar = GirlDiversity.PackVariant(prevOrigin, prevBody, prevStyle);
                Sprite previewSp = PixelSpriteFactory.GetGirlSprite(g, unlocked && count > 0, 0, 0, prevVar);

                GUILayout.BeginVertical(unlocked ? _cardBuyStyle : _cardStyle);
                GUILayout.BeginHorizontal();
                if (previewSp != null && previewSp.texture != null)
                {
                    Color oldCol = GUI.color;
                    if (!unlocked) GUI.color = new Color(0.55f, 0.50f, 0.62f, 0.85f);
                    GUILayout.Box(previewSp.texture, GUIStyle.none, GUILayout.Width(34), GUILayout.Height(38));
                    GUI.color = oldCol;
                }
                GUILayout.BeginVertical();
                GUILayout.Label($"{T(g.Name)}  x{count}", _boldStyle);
                string sub = unlocked
                    ? $"+{GameCatalog.FormatNumber(valEach)} {T("Sang")}  |  {T(g.Zone)}" + (sac > 0 ? $"  ({sac})" : "")
                    : CrimsonLoc.Pick($"Requis : Charme {g.ReqAllure}", $"Required: Charm {g.ReqAllure}", $"Requerido: Encanto {g.ReqAllure}");
                GUILayout.Label(sub, _smallStyle);
                GUILayout.EndVertical();
                GUILayout.EndHorizontal();
                GUILayout.EndVertical();
                Rect cardR = GUILayoutUtility.GetLastRect();
                float cardHov = TrackHudHover("roster_" + g.Id, cardR, true);
                if (cardHov > 0.01f) DrawBloodyHoverOverlay(cardR, cardHov * 0.45f, false);
                GUILayout.Space(4);
            }
        }

        private static readonly string[] MetaBranchOrder = { "Economie", "Servants", "Survie", "Risque", "Meta" };
        private static readonly string[] MetaBranchShort = { "Tous", "Eco", "Meute", "Survie", "Risque", "Meta" };

        private bool HasAffordableMetaUpgrade()
        {
            for (int i = 0; i < GameCatalog.MetaUpgrades.Length; i++)
            {
                MetaUpgradeDef def = GameCatalog.MetaUpgrades[i];
                int lvl = CrimsonBalance.GetMetaLevel(_state, def.Id);
                if (lvl < def.MaxLevel && _state.roses >= CrimsonBalance.GetMetaUpgradeCost(def, lvl))
                    return true;
            }
            return false;
        }

        private void DrawPrestigeTab()
        {
            bool atAltar = IsPlayerAtAltar();
            int gainHere = CrimsonBalance.CalcRunPrestigePoints(_state, atAltar, false);
            bool canAscend = gainHere >= 1;

            bool hasPacts = CrimsonBalance.CountActivePacts(_state.activeBloodPacts) > 0;
            _prestigeSubTab = DrawSubTabBar(
                "prestige_sub",
                _prestigeSubTab,
                new[] { T("ASCENSION"), T("RELIQUES"), T("PACTES"), T("STATS") },
                new[] { canAscend, HasAffordableMetaUpgrade(), hasPacts, false });

            if (_prestigeSubTab == 0)
            {
                DrawPrestigeAscensionSubTab(atAltar, gainHere);
            }
            else if (_prestigeSubTab == 1)
            {
                DrawPrestigeRelicsSubTab();
            }
            else if (_prestigeSubTab == 2)
            {
                DrawPrestigePactsSubTab();
            }
            else
            {
                DrawPrestigeStatsSubTab();
            }
        }

        private void DrawPrestigeAscensionSubTab(bool atAltar, int gainHere)
        {
            int gainAltar = CrimsonBalance.CalcRunPrestigePoints(_state, true, false);
            double nextTarget = CrimsonBalance.CalcNextRoseBloodTarget(_state);
            int effLifetimeRoses = Math.Max(_state.lifetimeRoses, _state.roses);
            double rosePct = (CrimsonBalance.CalcRoseBloodMult(_state) - 1.0) * 100.0;

            GUILayout.BeginVertical(_cardBuyStyle);
            GUILayout.BeginHorizontal();
            GUILayout.Box(PixelSpriteFactory.GetUiIcon("prestige"), GUIStyle.none, GUILayout.Width(22), GUILayout.Height(22));
            GUILayout.Label($"{T("ASCENSION")} #{_state.semesters + 1}", _titleStyle);
            GUILayout.EndHorizontal();

            GUILayout.Label(CrimsonLoc.Pick(
                $"Roses : {_state.roses}  (A vie : {effLifetimeRoses}  |  +{rosePct:0}% Sang)",
                $"Roses: {_state.roses}  (Lifetime: {effLifetimeRoses}  |  +{rosePct:0}% Blood)",
                $"Rosas: {_state.roses}  (Totales: {effLifetimeRoses}  |  +{rosePct:0}% Sangre)"), _boldStyle);
            string altarHint = atAltar
                ? CrimsonLoc.Pick("BONUS AUTEL +10% ACTIF", "ALTAR +10% BONUS ACTIVE", "BONO ALTAR +10% ACTIVO")
                : CrimsonLoc.Pick($"Ici : +{gainHere}  |  Autel (+10%) : +{gainAltar}", $"Here: +{gainHere}  |  Altar (+10%): +{gainAltar}", $"Aqui: +{gainHere}  |  Altar (+10%): +{gainAltar}");
            int pactPct = CrimsonBalance.CalcBloodPactBonusPct(_state.activeBloodPacts);
            if (pactPct > 0)
                altarHint += CrimsonLoc.Pick($"  |  Pactes +{pactPct}%", $"  |  Pacts +{pactPct}%", $"  |  Pactos +{pactPct}%");
            GUILayout.Label(altarHint, _smallStyle);

            float progFrac = nextTarget > 0.0 ? Mathf.Clamp01((float)(_state.runBlood / nextTarget)) : 0f;
            GUILayout.Label(CrimsonLoc.Pick(
                $"Prochaine Rose : {GameCatalog.FormatNumber(_state.runBlood)} / {GameCatalog.FormatNumber(nextTarget)}",
                $"Next Rose: {GameCatalog.FormatNumber(_state.runBlood)} / {GameCatalog.FormatNumber(nextTarget)}",
                $"Proxima Rosa: {GameCatalog.FormatNumber(_state.runBlood)} / {GameCatalog.FormatNumber(nextTarget)}"), _smallStyle);
            Rect barRect = GUILayoutUtility.GetRect(10f, 8f, GUILayout.ExpandWidth(true));
            Color prev = GUI.color;
            GUI.color = new Color(0.08f, 0.02f, 0.09f, 0.9f);
            GUI.DrawTexture(barRect, _whiteTex);
            GUI.color = GameCatalog.Hex("#f2cc72");
            GUI.DrawTexture(new Rect(barRect.x + 1f, barRect.y + 1f, (barRect.width - 2f) * progFrac, barRect.height - 2f), _whiteTex);
            GUI.color = prev;

            GUILayout.Space(8);
            string ascendLabel = atAltar
                ? $"{T("ASCENSION AUTEL")} (+{gainHere})"
                : $"{T("ASCENSION")} (+{gainHere})";
            GUILayout.BeginHorizontal();
            GUILayout.Box(PixelSpriteFactory.GetUiIcon("ascend"), GUIStyle.none, GUILayout.Width(26), GUILayout.Height(26));
            if (DrawGrimoireActionButton("btn_ascend", ascendLabel, _btnGoldStyle, gainHere >= 1, GUILayout.Height(34)))
            {
                string body = atAltar
                    ? CrimsonLoc.Pick($"Ascension Autel (+10%) : +{gainHere} Rose(s) ?\nRun reinitialisee, Reliques conservees.", $"Altar Ascension (+10%): +{gainHere} Rose(s)?\nRun reset, Relics kept.", $"Ascension Altar (+10%): +{gainHere} Rosa(s)?\nPartida reiniciada, Reliquias conservadas.")
                    : CrimsonLoc.Pick($"Ascension : +{gainHere} Rose(s) ?\n(+10% sur l'Autel)", $"Ascension: +{gainHere} Rose(s)?\n(+10% at Altar)", $"Ascension: +{gainHere} Rosa(s)?\n(+10% en el Altar)");
                OpenConfirm(T("ASCENSION"), body, () => PerformAscension(atAltar));
            }
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
        }

        private void DrawPrestigeRelicsSubTab()
        {
            DrawCurrencyBanner("prestige", CrimsonLoc.Pick("Monnaie Reliques : ROSES ETERNELLES (permanentes)", "Relic Currency: ETERNAL ROSES (permanent)", "Moneda Reliquias: ROSAS ETERNAS (permanentes)"), GameCatalog.Hex("#f2cc72"));
            DrawShopStatLegend(true);

            // Filtre compact par branche
            GUILayout.BeginHorizontal();
            string[] branchShortLoc = {
                CrimsonLoc.Pick("Tous", "All", "Todos"),
                CrimsonLoc.Pick("Eco", "Eco", "Eco"),
                CrimsonLoc.Pick("Meute", "Pack", "Manada"),
                CrimsonLoc.Pick("Survie", "Surv.", "Superv."),
                CrimsonLoc.Pick("Risque", "Risk", "Riesgo"),
                "Meta"
            };
            for (int f = 0; f < branchShortLoc.Length; f++)
            {
                if (DrawBloodyLayoutButton("mfilt_" + f, branchShortLoc[f], _metaBranchFilter == f ? _btnGoldStyle : _btnDarkStyle, true, GUILayout.Height(22)))
                {
                    _metaBranchFilter = f;
                    _grimoireFocusIdx = 0;
                    _shopScroll.y = 0f;
                }
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(5);

            for (int b = 0; b < MetaBranchOrder.Length; b++)
            {
                if (_metaBranchFilter > 0 && _metaBranchFilter - 1 != b) continue;
                string branch = MetaBranchOrder[b];

                if (_metaBranchFilter == 0)
                {
                    GUILayout.Space(4);
                    GUILayout.Label(T(branch).ToUpperInvariant(), _smallStyle);
                }

                for (int i = 0; i < GameCatalog.MetaUpgrades.Length; i++)
                {
                    MetaUpgradeDef def = GameCatalog.MetaUpgrades[i];
                    if (def.Branch != branch) continue;

                    int lvl = CrimsonBalance.GetMetaLevel(_state, def.Id);
                    bool maxed = lvl >= def.MaxLevel;
                    int cost = CrimsonBalance.GetMetaUpgradeCost(def, lvl);
                    bool canBuy = !maxed && _state.roses >= cost;

                    GUILayout.BeginVertical(canBuy ? _cardBuyStyle : _cardStyle);
                    GUILayout.BeginHorizontal();
                    GUILayout.Box(PixelSpriteFactory.GetUiIcon(def.IconKey), GUIStyle.none, GUILayout.Width(24), GUILayout.Height(24));
                    GUILayout.BeginVertical();
                    GUILayout.Label($"{T(def.Name)}  {lvl}/{def.MaxLevel}", _boldStyle);
                    DrawUpgradeLevelBar(lvl, def.MaxLevel, GameCatalog.Hex("#f2cc72"));
                    DrawUpgradeStatBadges(GetMetaUpgradeBadges(def), 74f);
                    GUILayout.Label(T(def.Description), _smallStyle);
                    GUILayout.EndVertical();
                    string costLbl = maxed ? "MAX" : $"{cost}\n{T("Roses")}";
                    if (DrawGrimoireActionButton("meta_" + def.Id, costLbl, canBuy ? _btnGoldStyle : _btnDarkStyle, canBuy, GUILayout.Width(74), GUILayout.Height(34)))
                        BuyMetaUpgrade(def);
                    GUILayout.EndHorizontal();
                    GUILayout.EndVertical();

                    Rect cardR = GUILayoutUtility.GetLastRect();
                    float cardHov = TrackHudHover("mcard_" + def.Id, cardR, true);
                    if (cardHov > 0.01f) DrawBloodyHoverOverlay(cardR, cardHov * (canBuy ? 0.85f : 0.32f), false);
                    GUILayout.Space(4);
                }
            }
        }

        private void DrawPrestigeStatsSubTab()
        {
            GUILayout.BeginVertical(_cardStyle);
            GUILayout.Label(T("STATISTIQUES"), _titleStyle);
            GUILayout.Space(4);
            GUILayout.Label(CrimsonLoc.Pick($"Run : {GameCatalog.FormatNumber(_state.runBlood)}  |  Record : {GameCatalog.FormatNumber(_state.bestRunBlood)}", $"Run: {GameCatalog.FormatNumber(_state.runBlood)}  |  Best: {GameCatalog.FormatNumber(_state.bestRunBlood)}", $"Partida: {GameCatalog.FormatNumber(_state.runBlood)}  |  Record: {GameCatalog.FormatNumber(_state.bestRunBlood)}"), _smallStyle);
            GUILayout.Label(CrimsonLoc.Pick($"Sang a vie : {GameCatalog.FormatNumber(_state.lifetimeBlood)}", $"Lifetime Blood: {GameCatalog.FormatNumber(_state.lifetimeBlood)}", $"Sangre total: {GameCatalog.FormatNumber(_state.lifetimeBlood)}"), _smallStyle);
            GUILayout.Label(CrimsonLoc.Pick($"Rang Vampire : {_state.runMaxRank}  (Record {_state.bestRank})", $"Vampire Rank: {_state.runMaxRank}  (Best {_state.bestRank})", $"Rango Vampiro: {_state.runMaxRank}  (Record {_state.bestRank})"), _smallStyle);
            GUILayout.Label(CrimsonLoc.Pick($"Menace max : N.{_state.runMaxThreatTier}  (Record N.{_state.bestThreatTier})", $"Max Threat: Lv.{_state.runMaxThreatTier}  (Best Lv.{_state.bestThreatTier})", $"Amenaza max: Nv.{_state.runMaxThreatTier}  (Record Nv.{_state.bestThreatTier})"), _smallStyle);
            GUILayout.Label(CrimsonLoc.Pick($"Sacrifices traques : {_state.runHuntedSacrifices}  |  Esquives : {_state.runPerfectDodges}", $"Hunted sacrifices: {_state.runHuntedSacrifices}  |  Dodges: {_state.runPerfectDodges}", $"Sacrificios bajo caza: {_state.runHuntedSacrifices}  |  Esquives: {_state.runPerfectDodges}"), _smallStyle);
            GUILayout.Label(CrimsonLoc.Pick($"Combo meute : x{GetCrowdComboMult():0.00}  |  Runs : {_state.totalRuns}", $"Pack combo: x{GetCrowdComboMult():0.00}  |  Runs: {_state.totalRuns}", $"Combo manada: x{GetCrowdComboMult():0.00}  |  Partidas: {_state.totalRuns}"), _smallStyle);
            GUILayout.Label(CrimsonLoc.Pick($"Ascensions : {_state.semesters}  |  Boss vaincus : {_state.lifetimeBossesDefeated}", $"Ascensions: {_state.semesters}  |  Bosses defeated: {_state.lifetimeBossesDefeated}", $"Ascensiones: {_state.semesters}  |  Jefes vencidos: {_state.lifetimeBossesDefeated}"), _smallStyle);
            GUILayout.Label(CrimsonLoc.Pick($"Temps : {FormatPlayTime(_state.totalPlayTimeSec)}", $"Time: {FormatPlayTime(_state.totalPlayTimeSec)}", $"Tiempo: {FormatPlayTime(_state.totalPlayTimeSec)}"), _smallStyle);
            GUILayout.EndVertical();
        }
    }
}
