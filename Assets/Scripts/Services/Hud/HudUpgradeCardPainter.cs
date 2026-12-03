using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // UNIFIED SARCOPHAGUS UPGRADE CARDS (3 VISUAL STATES + COST PROGRESS)
        // =====================================================================
        private int _firstAffordableActionIdx = -1;
        private bool _grimoireAutoFocusFirstAffordable;

        private bool _ucStylesInit;
        private GUIStyle _ucLevelStyle;
        private GUIStyle _ucBtnCurrencyStyle;
        private GUIStyle _ucCompactStatusStyle;
        private GUIStyle _ucCompactPillStyle;

        private struct UpgradeCardSpec
        {
            public string Id;
            public string IconKey;
            public string Title;
            public string LevelBadge;
            public int Level;
            public int MaxLevel;
            public Color RoleColor;
            public UpgradeStatBadge[] Badges;
            public string Tagline;
            public string LockReason;
            public int RequiredRank;
            public bool CanBuy;
            public bool IsDone;
            public bool IsLocked;
            public bool IsGoldStyle;
            public bool DisableBloodFx;
            public string CurrencyIconKey;
            public string CurrencyLabel;
            public string PriceText;
            public float CostProgress01;
            public string PreviewId;
            public string PreviewLabel;
        }

        private void EnsureUpgradeCardStyles()
        {
            if (_ucStylesInit || !_stylesInit) return;
            _ucStylesInit = true;

            _ucLevelStyle = new GUIStyle(_keyStyle)
            {
                fontSize = 11,
                alignment = TextAnchor.MiddleRight,
                wordWrap = false,
                clipping = TextClipping.Overflow,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            ApplyGothicFont(_ucLevelStyle, _gothicBodyBoldFont, FontStyle.Bold);

            _ucBtnCurrencyStyle = new GUIStyle(_keyStyle)
            {
                fontSize = 10,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                clipping = TextClipping.Clip,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            ApplyGothicFont(_ucBtnCurrencyStyle, _gothicBodyBoldFont, FontStyle.Bold);

            _ucCompactStatusStyle = new GUIStyle(_priceBtnStyle ?? _boldStyle)
            {
                fontSize = 11,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                clipping = TextClipping.Clip,
                padding = new RectOffset(2, 2, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };

            _ucCompactPillStyle = new GUIStyle(_keyStyle)
            {
                fontSize = 10,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                clipping = TextClipping.Clip,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            ApplyGothicFont(_ucCompactPillStyle, _gothicBodyBoldFont, FontStyle.Bold);
        }

        private bool DrawUnifiedUpgradeCard(UpgradeCardSpec spec)
        {
            EnsureUpgradeCardStyles();

            if (spec.IsDone || spec.IsLocked)
                return DrawCompactStateUpgradeCard(spec);

            return DrawActionableUpgradeCard(spec);
        }

        // State 3 - Compact Locked / Done (~42-46px tall, muted, zero clutter)
        private bool DrawCompactStateUpgradeCard(UpgradeCardSpec spec)
        {
            bool isRepaint = Event.current != null && Event.current.type == EventType.Repaint;
            bool rankLocked = spec.IsLocked && spec.RequiredRank > 1 && !CrimsonBalance.IsRankUnlocked(_state, spec.RequiredRank);
            Color stripeCol = rankLocked ? CrimsonBalance.GetRankAccentColor(spec.RequiredRank) : spec.RoleColor;

            Color prevCol = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.74f);
            GUILayout.BeginVertical(_cardStyle, GUILayout.MinHeight(42f));
            GUILayout.BeginHorizontal();
            GUILayout.Space(5f);

            Rect iconR = GUILayoutUtility.GetRect(24f, 30f, GUILayout.Width(24f), GUILayout.Height(30f));
            if (isRepaint)
            {
                Texture2D ic = PixelSpriteFactory.GetUiIcon(spec.IconKey);
                if (ic != null)
                {
                    GUI.color = spec.IsDone
                        ? new Color(0.86f, 0.82f, 0.88f, 0.82f)
                        : new Color(0.60f, 0.55f, 0.66f, 0.74f);
                    GUI.DrawTexture(new Rect(iconR.x, iconR.y + 3f, 24f, 24f), ic);
                }
            }

            GUILayout.Space(4f);
            GUILayout.BeginVertical();
            Rect titleR = GUILayoutUtility.GetRect(80f, 20f, GUILayout.ExpandWidth(true));
            if (isRepaint)
            {
                string titleTxt = !string.IsNullOrEmpty(spec.LevelBadge)
                    ? $"{spec.Title}  {spec.LevelBadge}"
                    : spec.Title;
                DrawShadowedLabel(titleR, titleTxt, _cardTitleStyle, GameCatalog.Hex("#bfb6bc"), 0.75f);
            }

            Rect pillR = GUILayoutUtility.GetRect(80f, 15f, GUILayout.ExpandWidth(true));
            if (isRepaint)
                DrawCompactCardStatusPill(pillR, spec, rankLocked);
            GUILayout.EndVertical();

            GUILayout.Space(4f);
            int actionIdx = _grimoireFrameActionCursor;
            bool isFocused = (_usingGamepad || _grimoireKeyboardFocus) && _drawerOpen && actionIdx == _grimoireFocusIdx;
            DrawGrimoireActionButton("buy_" + spec.Id, "", _btnDarkStyle, false, false, false, true, GUILayout.Width(88f), GUILayout.Height(30f));
            Rect btnR = GUILayoutUtility.GetLastRect();
            if (isRepaint)
            {
                Color statusCol = spec.IsDone
                    ? GameCatalog.Hex("#8ee6b8")
                    : (rankLocked ? CrimsonBalance.GetRankAccentColor(spec.RequiredRank) : GameCatalog.Hex("#c4b5c8"));
                DrawShadowedLabel(btnR, spec.PriceText ?? "", _ucCompactStatusStyle, statusCol, 0.85f);
            }

            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
            GUI.color = prevCol;

            Rect cardR = GUILayoutUtility.GetLastRect();
            if (isRepaint && cardR.height > 4f)
            {
                if (isFocused)
                {
                    DrawGrimoireCardFocusHighlight(cardR);
                    DrawGrimoireFocusFrame(btnR);
                }
                else
                {
                    Color prevS = GUI.color;
                    GUI.color = new Color(stripeCol.r, stripeCol.g, stripeCol.b, 0.42f);
                    GUI.DrawTexture(new Rect(cardR.x + 2f, cardR.y + 3f, 3f, cardR.height - 6f), _whiteTex);
                    GUI.color = prevS;
                }
            }

            float cardHov = TrackHudHover("card_" + spec.Id, cardR, true, false);
            if (!isFocused && cardHov > 0.01f)
                DrawCleanHoverOverlay(cardR, cardHov * 0.45f, GameCatalog.Hex("#d8cad4"));

            if (!spec.IsDone && !string.IsNullOrEmpty(spec.PreviewId))
            {
                RegisterSpiderPreviewCandidate(spec.PreviewId, spec.PreviewLabel ?? spec.Title, cardR, isFocused);
            }

            GUILayout.Space(4f);
            return false;
        }

        private void DrawCompactCardStatusPill(Rect r, UpgradeCardSpec spec, bool rankLocked)
        {
            Color prev = GUI.color;
            if (rankLocked)
            {
                Color accent = CrimsonBalance.GetRankAccentColor(spec.RequiredRank);
                string txt = CrimsonLoc.Pick($"[RANG {spec.RequiredRank}]", $"[RANK {spec.RequiredRank}]", $"[RANGO {spec.RequiredRank}]");
                float textW = _ucCompactPillStyle.CalcSize(new GUIContent(txt)).x;
                float pillW = Mathf.Min(r.width, 20f + textW + 6f);
                Rect bg = new Rect(r.x, r.y + 1f, pillW, 14f);

                GUI.color = new Color(accent.r * 0.26f, accent.g * 0.14f, accent.b * 0.26f, 0.90f);
                GUI.DrawTexture(bg, _whiteTex);
                GUI.color = new Color(accent.r, accent.g, accent.b, 0.72f);
                GUI.DrawTexture(new Rect(bg.x, bg.y, bg.width, 1f), _whiteTex);
                GUI.DrawTexture(new Rect(bg.x, bg.yMax - 1f, bg.width, 1f), _whiteTex);

                Texture2D ic = PixelSpriteFactory.GetUiIcon("threat");
                if (ic != null)
                {
                    GUI.color = accent;
                    GUI.DrawTexture(new Rect(bg.x + 3f, bg.y + 1f, 12f, 12f), ic);
                }
                DrawShadowedLabel(new Rect(bg.x + 17f, bg.y, Mathf.Max(20f, pillW - 19f), 14f), txt, _ucCompactPillStyle, Color.Lerp(accent, Color.white, 0.2f), 0.8f);
            }
            else if (spec.IsLocked && !string.IsNullOrEmpty(spec.LockReason))
            {
                DrawShadowedLabel(r, spec.LockReason, _ucCompactPillStyle, GameCatalog.Hex("#f2cc72"), 0.8f);
            }
            else if (spec.IsDone && spec.Badges != null && spec.Badges.Length > 0)
            {
                string summary = spec.Badges.Length >= 2
                    ? $"{spec.Badges[0].Value}  |  {spec.Badges[1].Value}"
                    : spec.Badges[0].Value;
                DrawShadowedLabel(r, summary, _ucCompactPillStyle, GameCatalog.Hex("#9c92a2"), 0.75f);
            }
            else
            {
                string fallback = spec.IsDone
                    ? CrimsonLoc.Pick("Debloque", "Unlocked", "Desbloqueado")
                    : CrimsonLoc.Pick("Verrouille", "Locked", "Bloqueado");
                DrawShadowedLabel(r, fallback, _ucCompactPillStyle, GameCatalog.Hex("#9c92a2"), 0.75f);
            }
            GUI.color = prev;
        }

        // State 1 (CanBuy) & State 2 (Unlocked, Saving Up)
        private bool DrawActionableUpgradeCard(UpgradeCardSpec spec)
        {
            bool isRepaint = Event.current != null && Event.current.type == EventType.Repaint;

            GUILayout.BeginVertical(spec.CanBuy ? _cardBuyStyle : _cardStyle);
            GUILayout.BeginHorizontal();
            GUILayout.Space(5f);

            Rect iconR = GUILayoutUtility.GetRect(28f, 34f, GUILayout.Width(28f), GUILayout.Height(34f));
            if (isRepaint)
            {
                Texture2D ic = PixelSpriteFactory.GetUiIcon(spec.IconKey);
                if (ic != null)
                {
                    Color oldC = GUI.color;
                    GUI.color = spec.CanBuy ? Color.white : new Color(0.84f, 0.80f, 0.86f, 0.88f);
                    GUI.DrawTexture(new Rect(iconR.x, iconR.y + 3f, 28f, 28f), ic);
                    GUI.color = oldC;
                }
            }

            GUILayout.Space(4f);
            GUILayout.BeginVertical();

            // Header row: shadowed title + optional right-aligned level badge
            Rect hdrR = GUILayoutUtility.GetRect(86f, 19f, GUILayout.ExpandWidth(true));
            if (isRepaint)
            {
                Color titleCol = spec.CanBuy ? GameCatalog.Hex("#fff7f4") : GameCatalog.Hex("#d4cbd0");
                if (!string.IsNullOrEmpty(spec.LevelBadge))
                {
                    float badgeW = _ucLevelStyle.CalcSize(new GUIContent(spec.LevelBadge)).x + 6f;
                    DrawShadowedLabel(
                        new Rect(hdrR.x, hdrR.y, Mathf.Max(40f, hdrR.width - badgeW - 3f), hdrR.height),
                        spec.Title ?? "",
                        _cardTitleStyle,
                        titleCol,
                        0.88f);
                    Color badgeCol = spec.CanBuy
                        ? Color.Lerp(spec.RoleColor, Color.white, 0.35f)
                        : GameCatalog.Hex("#b8aeb6");
                    DrawShadowedLabel(
                        new Rect(hdrR.xMax - badgeW, hdrR.y + 1f, badgeW, hdrR.height),
                        spec.LevelBadge,
                        _ucLevelStyle,
                        badgeCol,
                        0.85f);
                }
                else
                {
                    DrawShadowedLabel(hdrR, spec.Title ?? "", _cardTitleStyle, titleCol, 0.88f);
                }
            }

            if (spec.MaxLevel > 1)
            {
                Color barCol = spec.CanBuy
                    ? spec.RoleColor
                    : new Color(spec.RoleColor.r, spec.RoleColor.g, spec.RoleColor.b, 0.62f);
                DrawUpgradeLevelBar(spec.Level, spec.MaxLevel, barCol);
            }

            DrawUpgradeStatBadges(spec.Badges, 88f);

            if (!string.IsNullOrEmpty(spec.Tagline))
            {
                Color prevTag = GUI.color;
                GUI.color = spec.CanBuy ? GameCatalog.Hex("#ebe0e4") : GameCatalog.Hex("#bdb2ba");
                GUILayout.Label(spec.Tagline, _cardSubStyle);
                GUI.color = prevTag;
            }

            GUILayout.EndVertical();

            GUILayout.Space(4f);
            int actionIdx = _grimoireFrameActionCursor;
            bool isFocused = (_usingGamepad || _grimoireKeyboardFocus) && _drawerOpen && actionIdx == _grimoireFocusIdx;
            if (spec.CanBuy && _firstAffordableActionIdx < 0)
                _firstAffordableActionIdx = actionIdx;

            GUIStyle btnStyle = spec.CanBuy
                ? (spec.IsGoldStyle ? _btnGoldStyle : _btnRedStyle)
                : _btnDarkStyle;
            bool useBloodFx = spec.CanBuy && !spec.IsGoldStyle && !spec.DisableBloodFx;
            bool clicked = DrawGrimoireActionButton(
                "buy_" + spec.Id,
                "",
                btnStyle,
                spec.CanBuy,
                true,
                useBloodFx,
                true,
                GUILayout.Width(88f),
                GUILayout.Height(42f));
            Rect btnR = GUILayoutUtility.GetLastRect();

            if (isRepaint)
                DrawUpgradeCardPriceButtonOverlay(btnR, spec, isFocused);

            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            Rect cardR = GUILayoutUtility.GetLastRect();
            if (isRepaint && cardR.height > 4f)
            {
                if (isFocused)
                {
                    DrawGrimoireCardFocusHighlight(cardR);
                    DrawGrimoireFocusFrame(btnR);
                    if (spec.CanBuy && IsTutorialHighlightUpgradeCard(spec.Id, spec.CanBuy))
                        DrawTutorialInlineHighlight(cardR, btnR);
                }
                else
                {
                    Color prevS = GUI.color;
                    if (spec.CanBuy)
                    {
                        GUI.color = new Color(spec.RoleColor.r, spec.RoleColor.g, spec.RoleColor.b, 0.96f);
                        GUI.DrawTexture(new Rect(cardR.x + 2f, cardR.y + 3f, 4f, cardR.height - 6f), _whiteTex);
                        GUI.color = prevS;

                        float pulse = 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 4.2f);
                        Color glowCol = spec.IsGoldStyle ? GameCatalog.Hex("#f2cc72") : GameCatalog.Hex("#e11d48");
                        DrawLandingStyleFocusGlow(cardR, glowCol, 0.55f * pulse);
                        if (IsTutorialHighlightUpgradeCard(spec.Id, spec.CanBuy))
                            DrawTutorialInlineHighlight(cardR, btnR);
                    }
                    else
                    {
                        GUI.color = new Color(spec.RoleColor.r, spec.RoleColor.g, spec.RoleColor.b, 0.50f);
                        GUI.DrawTexture(new Rect(cardR.x + 2f, cardR.y + 3f, 3f, cardR.height - 6f), _whiteTex);
                        GUI.color = prevS;
                    }
                }
            }

            float cardHov = TrackHudHover("card_" + spec.Id, cardR, true, false);
            if (!isFocused && cardHov > 0.01f)
            {
                Color hoverCol = spec.CanBuy ? GameCatalog.Hex("#fde047") : GameCatalog.Hex("#d8cad4");
                DrawCleanHoverOverlay(cardR, cardHov * (spec.CanBuy ? 0.78f : 0.42f), hoverCol);
            }

            if (!string.IsNullOrEmpty(spec.PreviewId))
            {
                RegisterSpiderPreviewCandidate(spec.PreviewId, spec.PreviewLabel ?? spec.Title, cardR, isFocused);
            }

            GUILayout.Space(4f);
            return clicked;
        }

        private void DrawUpgradeCardPriceButtonOverlay(Rect btnR, UpgradeCardSpec spec, bool isFocused = false)
        {
            Color prev = GUI.color;

            if (spec.CanBuy && !isFocused)
            {
                Color btnGlow = spec.IsGoldStyle ? GameCatalog.Hex("#fde047") : GameCatalog.Hex("#ff4563");
                DrawLandingStyleFocusGlow(btnR, btnGlow, 0.62f);
            }

            // Top row: 14x14 currency icon + shadowed bold 14px price centered
            string priceTxt = spec.PriceText ?? "";
            Texture2D curIc = !string.IsNullOrEmpty(spec.CurrencyIconKey)
                ? PixelSpriteFactory.GetUiIcon(spec.CurrencyIconKey)
                : null;
            float iconW = curIc != null ? 14f : 0f;
            float gap = curIc != null ? 3f : 0f;
            float priceW = _priceBtnStyle.CalcSize(new GUIContent(priceTxt)).x;
            float maxRowW = Mathf.Max(20f, btnR.width - 8f);
            float rowW = Mathf.Min(maxRowW, iconW + gap + priceW);
            float rx = Mathf.Round(btnR.x + (btnR.width - rowW) * 0.5f);
            float topY = btnR.y + 4f;

            if (curIc != null)
            {
                GUI.color = spec.CanBuy ? Color.white : new Color(0.80f, 0.76f, 0.84f, 0.84f);
                GUI.DrawTexture(new Rect(rx, topY + 2f, 14f, 14f), curIc);
            }

            float textW = Mathf.Max(18f, rowW - iconW - gap + 2f);
            Color priceCol = spec.CanBuy
                ? GameCatalog.Hex("#fff6f2")
                : GameCatalog.Hex("#d4cbd0");
            DrawShadowedLabel(
                new Rect(rx + iconW + gap, topY, textW, 18f),
                priceTxt,
                _priceBtnStyle,
                priceCol,
                0.90f);

            // Bottom row: explicit currency label (Sang / Roses)
            Color curLabelCol = spec.CanBuy
                ? (spec.IsGoldStyle ? GameCatalog.Hex("#fef08a") : GameCatalog.Hex("#ffd6de"))
                : GameCatalog.Hex("#b8aeb6");
            DrawShadowedLabel(
                new Rect(btnR.x + 2f, btnR.y + 21f, btnR.width - 4f, 14f),
                spec.CurrencyLabel ?? "",
                _ucBtnCurrencyStyle,
                curLabelCol,
                0.85f);

            // State 2: 2.5px cost progress gauge along bottom edge inside the button
            if (!spec.CanBuy)
            {
                float prog = Mathf.Clamp01(spec.CostProgress01);
                Rect trackR = new Rect(btnR.x + 5f, btnR.yMax - 4.5f, btnR.width - 10f, 2.5f);
                GUI.color = new Color(0.05f, 0.02f, 0.07f, 0.92f);
                GUI.DrawTexture(trackR, _whiteTex);
                if (prog > 0.005f)
                {
                    GUI.color = spec.IsGoldStyle ? GameCatalog.Hex("#f2cc72") : GameCatalog.Hex("#e11d48");
                    GUI.DrawTexture(new Rect(trackR.x, trackR.y, trackR.width * prog, trackR.height), _whiteTex);
                }
            }

            GUI.color = prev;
        }
    }
}
