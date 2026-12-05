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
        private GUIStyle _ucBlackCardStyle;
        private GUIStyle _ucBlackBtnStyle;
        private GUIStyle _ucSelectedCardStyle;
        private GUIStyle _ucSelectedBtnStyle;

        private static Texture2D MakeSolidBorderedTex(Color fill, Color border)
        {
            Texture2D tex = PixelSpriteFactory.CreateBlankTex(4, 4);
            for (int y = 0; y < 4; y++)
            {
                for (int x = 0; x < 4; x++)
                {
                    bool edge = x == 0 || y == 0 || x == 3 || y == 3;
                    tex.SetPixel(x, y, edge ? border : fill);
                }
            }
            tex.Apply();
            return tex;
        }

        private bool IsGrimoireCardSelected(int actionIdx, string hoverKey, out bool isFocused)
        {
            isFocused = (_usingGamepad || _grimoireKeyboardFocus) && _drawerOpen && actionIdx == _grimoireFocusIdx;
            if (!_drawerOpen) return false;
            if (_usingGamepad || _grimoireKeyboardFocus) return isFocused;
            return _hudHoveredPrev.Contains(hoverKey) || _hudHoveredNow.Contains(hoverKey);
        }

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

            // Cartes non selectionnees : noir opaque uni
            Texture2D blackCardTex = MakeSolidBorderedTex(
                new Color(0.035f, 0.028f, 0.042f, 1.0f),
                new Color(0.16f, 0.13f, 0.19f, 1.0f));
            _ucBlackCardStyle = new GUIStyle(GUI.skin.box);
            _ucBlackCardStyle.normal.background = blackCardTex;
            _ucBlackCardStyle.border = new RectOffset(1, 1, 1, 1);
            _ucBlackCardStyle.padding = new RectOffset(10, 10, 6, 6);
            _ucBlackCardStyle.normal.textColor = GameCatalog.Hex("#ede0d8");
            _ucBlackCardStyle.fontSize = 12;
            ApplyGothicFont(_ucBlackCardStyle, _gothicBodyFont, FontStyle.Normal);

            Texture2D blackBtnTex = MakeSolidBorderedTex(
                new Color(0.055f, 0.045f, 0.065f, 1.0f),
                new Color(0.21f, 0.17f, 0.25f, 1.0f));
            _ucBlackBtnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 13,
                alignment = TextAnchor.MiddleCenter
            };
            _ucBlackBtnStyle.normal.background = blackBtnTex;
            _ucBlackBtnStyle.hover.background = blackBtnTex;
            _ucBlackBtnStyle.active.background = blackBtnTex;
            _ucBlackBtnStyle.border = new RectOffset(1, 1, 1, 1);
            _ucBlackBtnStyle.normal.textColor = GameCatalog.Hex("#f5e6e8");
            _ucBlackBtnStyle.hover.textColor = Color.white;
            _ucBlackBtnStyle.active.textColor = Color.white;
            ApplyGothicFont(_ucBlackBtnStyle, _gothicDisplayFont, FontStyle.Bold);

            // Carte selectionnee : rouge tres sombre 100% opaque et uniforme (carte + zone Blood identiques)
            Color selRedFill = new Color(0.24f, 0.024f, 0.055f, 1.0f);
            Texture2D selCardTex = MakeSolidBorderedTex(
                selRedFill,
                new Color(0.49f, 0.07f, 0.14f, 1.0f));
            _ucSelectedCardStyle = new GUIStyle(GUI.skin.box);
            _ucSelectedCardStyle.normal.background = selCardTex;
            _ucSelectedCardStyle.border = new RectOffset(1, 1, 1, 1);
            _ucSelectedCardStyle.padding = new RectOffset(10, 10, 6, 6);
            _ucSelectedCardStyle.normal.textColor = GameCatalog.Hex("#faf2f0");
            _ucSelectedCardStyle.fontSize = 12;
            ApplyGothicFont(_ucSelectedCardStyle, _gothicBodyFont, FontStyle.Normal);

            Texture2D selBtnTex = MakeSolidBorderedTex(
                selRedFill,
                new Color(0.39f, 0.055f, 0.11f, 1.0f));
            _ucSelectedBtnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 13,
                alignment = TextAnchor.MiddleCenter
            };
            _ucSelectedBtnStyle.normal.background = selBtnTex;
            _ucSelectedBtnStyle.hover.background = selBtnTex;
            _ucSelectedBtnStyle.active.background = selBtnTex;
            _ucSelectedBtnStyle.border = new RectOffset(1, 1, 1, 1);
            _ucSelectedBtnStyle.normal.textColor = GameCatalog.Hex("#fff6f2");
            _ucSelectedBtnStyle.hover.textColor = Color.white;
            _ucSelectedBtnStyle.active.textColor = Color.white;
            ApplyGothicFont(_ucSelectedBtnStyle, _gothicDisplayFont, FontStyle.Bold);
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

            int actionIdx = _grimoireFrameActionCursor;
            string hoverKey = "card_" + spec.Id;
            bool isSelected = IsGrimoireCardSelected(actionIdx, hoverKey, out bool isFocused);

            Color prevCol = GUI.color;
            GUI.color = Color.white;
            GUILayout.BeginVertical(isSelected ? _ucSelectedCardStyle : _ucBlackCardStyle, GUILayout.MinHeight(42f));
            GUILayout.BeginHorizontal();
            GUILayout.Space(5f);

            Rect iconR = GUILayoutUtility.GetRect(24f, 30f, GUILayout.Width(24f), GUILayout.Height(30f));
            if (isRepaint)
            {
                Texture2D ic = PixelSpriteFactory.GetUiIcon(spec.IconKey);
                if (ic != null)
                {
                    GUI.color = spec.IsDone
                        ? new Color(0.86f, 0.82f, 0.88f, 0.88f)
                        : new Color(0.58f, 0.53f, 0.64f, 0.82f);
                    GUI.DrawTexture(new Rect(iconR.x, iconR.y + 3f, 24f, 24f), ic);
                    GUI.color = Color.white;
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
                Color tCol = isSelected ? GameCatalog.Hex("#f5eaec") : GameCatalog.Hex("#a69ca4");
                DrawShadowedLabel(titleR, titleTxt, _cardTitleStyle, tCol, 0.75f);
            }

            Rect pillR = GUILayoutUtility.GetRect(80f, 15f, GUILayout.ExpandWidth(true));
            if (isRepaint)
                DrawCompactCardStatusPill(pillR, spec, rankLocked);
            GUILayout.EndVertical();

            GUILayout.Space(4f);
            DrawGrimoireActionButton("buy_" + spec.Id, "", isSelected ? _ucSelectedBtnStyle : _ucBlackBtnStyle, false, false, false, true, GUILayout.Width(88f), GUILayout.Height(30f));
            Rect btnR = GUILayoutUtility.GetLastRect();
            if (isRepaint)
            {
                Color statusCol = spec.IsDone
                    ? GameCatalog.Hex("#8ee6b8")
                    : (rankLocked ? CrimsonBalance.GetRankAccentColor(spec.RequiredRank) : GameCatalog.Hex("#b8aeb8"));
                DrawShadowedLabel(btnR, spec.PriceText ?? "", _ucCompactStatusStyle, statusCol, 0.85f);
            }

            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
            GUI.color = prevCol;

            Rect cardR = GUILayoutUtility.GetLastRect();
            if (isRepaint && cardR.height > 4f && isSelected)
                DrawGrimoireCardFocusHighlight(cardR);

            TrackHudHover(hoverKey, cardR, true, false);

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
            int actionIdx = _grimoireFrameActionCursor;
            string hoverKey = "card_" + spec.Id;
            bool isSelected = IsGrimoireCardSelected(actionIdx, hoverKey, out bool isFocused);
            if (spec.CanBuy && _firstAffordableActionIdx < 0)
                _firstAffordableActionIdx = actionIdx;

            GUILayout.BeginVertical(isSelected ? _ucSelectedCardStyle : _ucBlackCardStyle);
            GUILayout.BeginHorizontal();
            GUILayout.Space(5f);

            Rect iconR = GUILayoutUtility.GetRect(28f, 34f, GUILayout.Width(28f), GUILayout.Height(34f));
            if (isRepaint)
            {
                Texture2D ic = PixelSpriteFactory.GetUiIcon(spec.IconKey);
                if (ic != null)
                {
                    Color oldC = GUI.color;
                    GUI.color = (spec.CanBuy || isSelected) ? Color.white : new Color(0.72f, 0.68f, 0.75f, 0.88f);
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
                Color titleCol = (spec.CanBuy || isSelected) ? GameCatalog.Hex("#fff7f4") : GameCatalog.Hex("#a89fa6");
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
                        ? GameCatalog.Hex("#ded3d8")
                        : GameCatalog.Hex("#8c828a");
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
                    : new Color(spec.RoleColor.r, spec.RoleColor.g, spec.RoleColor.b, 0.55f);
                DrawUpgradeLevelBar(spec.Level, spec.MaxLevel, barCol);
            }

            DrawUpgradeStatBadges(spec.Badges, 88f);

            if (!string.IsNullOrEmpty(spec.Tagline))
            {
                Color prevTag = GUI.color;
                GUI.color = (spec.CanBuy || isSelected) ? GameCatalog.Hex("#e6dce0") : GameCatalog.Hex("#9c919a");
                GUILayout.Label(spec.Tagline, _cardSubStyle);
                GUI.color = prevTag;
            }

            GUILayout.EndVertical();

            GUILayout.Space(4f);
            GUIStyle btnStyle = isSelected ? _ucSelectedBtnStyle : _ucBlackBtnStyle;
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
                DrawUpgradeCardPriceButtonOverlay(btnR, spec, isSelected);

            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            Rect cardR = GUILayoutUtility.GetLastRect();
            if (isRepaint && cardR.height > 4f)
            {
                if (isSelected)
                {
                    DrawGrimoireCardFocusHighlight(cardR);
                }
                if (spec.CanBuy && IsTutorialHighlightUpgradeCard(spec.Id, spec.CanBuy))
                    DrawTutorialInlineHighlight(cardR, btnR);
            }

            TrackHudHover(hoverKey, cardR, true, false);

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
                ? GameCatalog.Hex("#f2d4da")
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
                    GUI.color = isFocused ? GameCatalog.Hex("#8a1c30") : GameCatalog.Hex("#6b6070");
                    GUI.DrawTexture(new Rect(trackR.x, trackR.y, trackR.width * prog, trackR.height), _whiteTex);
                }
            }

            GUI.color = prev;
        }
    }
}
