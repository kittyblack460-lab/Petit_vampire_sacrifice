using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private GUIStyle _statBadgeStyle;
        private GUIStyle _statLegendStyle;

        private void DrawRankLockPill(int requiredRank)
        {
            if (requiredRank <= 1) return;
            EnsureStatBadgeStyles();

            Color accent = CrimsonBalance.GetRankAccentColor(requiredRank);
            string txt = CrimsonLoc.Pick6(
                $"[RANG {requiredRank}]",
                $"[RANK {requiredRank}]",
                $"[RANGO {requiredRank}]",
                $"[RANG {requiredRank}]",
                $"[RANGO {requiredRank}]",
                $"[RANK {requiredRank}]");

            const float pillH = 21f;
            const float iconSize = 14f;
            const float padL = 5f;
            const float padR = 6f;
            const float iconGap = 4f;

            float textW = _statBadgeStyle.CalcSize(new GUIContent(txt)).x;
            float pillW = padL + iconSize + iconGap + textW + padR;

            Rect area = GUILayoutUtility.GetRect(pillW, pillH + 2f, GUILayout.ExpandWidth(true));
            if (Event.current != null && Event.current.type == EventType.Repaint)
            {
                Color prev = GUI.color;
                Rect pillR = new Rect(area.x, area.y + 1f, Mathf.Min(pillW, area.width), pillH);

                GUI.color = new Color(0.08f, 0.05f, 0.09f, 0.96f);
                GUI.DrawTexture(pillR, _whiteTex);

                Color borderCol = Color.Lerp(accent, GameCatalog.Hex("#9ca3af"), 0.25f);
                borderCol.a = 0.85f;
                GUI.color = borderCol;
                GUI.DrawTexture(new Rect(pillR.x, pillR.y, pillR.width, 1f), _whiteTex);
                GUI.DrawTexture(new Rect(pillR.x, pillR.yMax - 1f, pillR.width, 1f), _whiteTex);
                GUI.DrawTexture(new Rect(pillR.x, pillR.y, 1f, pillR.height), _whiteTex);
                GUI.DrawTexture(new Rect(pillR.xMax - 1f, pillR.y, 1f, pillR.height), _whiteTex);

                Texture2D ic = PixelSpriteFactory.GetUiIcon("threat");
                if (ic != null)
                {
                    GUI.color = accent;
                    GUI.DrawTexture(new Rect(pillR.x + padL, pillR.y + (pillH - iconSize) * 0.5f, iconSize, iconSize), ic);
                }

                Rect txtR = new Rect(pillR.x + padL + iconSize + iconGap, pillR.y, textW + 2f, pillH);
                Color shadowCol = GameCatalog.Hex("#09040e");
                shadowCol.a = 0.90f;
                GUI.color = shadowCol;
                GUI.Label(new Rect(txtR.x + 1f, txtR.y + 1f, txtR.width, txtR.height), txt, _statBadgeStyle);

                GUI.color = Color.Lerp(accent, Color.white, 0.22f);
                GUI.Label(txtR, txt, _statBadgeStyle);
                GUI.color = prev;
            }
        }

        private void EnsureStatBadgeStyles()
        {
            if (_statBadgeStyle == null)
            {
                _statBadgeStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = _touchMode ? 19 : 12,
                    alignment = TextAnchor.MiddleLeft,
                    wordWrap = false,
                    clipping = TextClipping.Overflow,
                    padding = new RectOffset(0, 0, 0, 0),
                    margin = new RectOffset(0, 0, 0, 0)
                };
                _statBadgeStyle.normal.textColor = Color.white;
                ApplyGothicFont(_statBadgeStyle, _gothicBodyBoldFont, FontStyle.Bold);
            }

            if (_statLegendStyle == null)
            {
                _statLegendStyle = new GUIStyle(_statBadgeStyle)
                {
                    fontSize = 10
                };
            }
        }

        private void DrawUpgradeCardRoleStripe(Rect cardR, Color accent)
        {
            if (cardR.height <= 4f || Event.current == null || Event.current.type != EventType.Repaint) return;
            Color prev = GUI.color;
            GUI.color = new Color(accent.r, accent.g, accent.b, 0.90f);
            GUI.DrawTexture(new Rect(cardR.x + 2f, cardR.y + 3f, 3f, cardR.height - 6f), _whiteTex);
            GUI.color = prev;
        }

        private void DrawUpgradeLevelBar(int level, int maxLevel, Color accent)
        {
            if (maxLevel <= 1) return;
            Rect barR = GUILayoutUtility.GetRect(60f, _touchMode ? 9f : 6f, GUILayout.ExpandWidth(true));
            if (Event.current != null && Event.current.type == EventType.Repaint)
            {
                Color prev = GUI.color;
                GUI.color = new Color(0.08f, 0.02f, 0.10f, 0.90f);
                GUI.DrawTexture(barR, _whiteTex);

                if (maxLevel <= 12)
                {
                    float gap = 2f;
                    float innerW = Mathf.Max(6f, barR.width - 2f - gap * (maxLevel - 1));
                    float segW = innerW / maxLevel;
                    for (int i = 0; i < maxLevel; i++)
                    {
                        Rect s = new Rect(barR.x + 1f + i * (segW + gap), barR.y + 1f, segW, barR.height - 2f);
                        GUI.color = i < level ? accent : new Color(0.18f, 0.16f, 0.22f, 0.85f);
                        GUI.DrawTexture(s, _whiteTex);
                    }
                }
                else
                {
                    float frac = Mathf.Clamp01((float)level / maxLevel);
                    if (frac > 0.002f)
                    {
                        GUI.color = accent;
                        GUI.DrawTexture(new Rect(barR.x + 1f, barR.y + 1f, (barR.width - 2f) * frac, barR.height - 2f), _whiteTex);
                    }
                }
                GUI.color = prev;
            }
            GUILayout.Space(2);
        }

        private void DrawShopStatLegend(bool forRelics = false)
        {
            EnsureStatBadgeStyles();

            UpgradeStatBadge[] legend = forRelics
                ? new[]
                {
                    new UpgradeStatBadge(UpgradeStatKind.Blood, CrimsonLoc.Pick("Sang", "Blood", "Sangre")),
                    new UpgradeStatBadge(UpgradeStatKind.Aura, "Aura"),
                    new UpgradeStatBadge(UpgradeStatKind.Pack, CrimsonLoc.Pick("Meute", "Pack", "Manada")),
                    new UpgradeStatBadge(UpgradeStatKind.Dash, "Dash"),
                    new UpgradeStatBadge(UpgradeStatKind.Roses, CrimsonLoc.Pick("Roses", "Roses", "Rosas"))
                }
                : new[]
                {
                    new UpgradeStatBadge(UpgradeStatKind.Blood, CrimsonLoc.Pick("Sang", "Blood", "Sangre")),
                    new UpgradeStatBadge(UpgradeStatKind.Aura, "Aura"),
                    new UpgradeStatBadge(UpgradeStatKind.Speed, CrimsonLoc.Pick("Vit.", "Spd.", "Vel.")),
                    new UpgradeStatBadge(UpgradeStatKind.Charm, CrimsonLoc.Pick("Charme", "Charm", "Enc.")),
                    new UpgradeStatBadge(UpgradeStatKind.Pack, CrimsonLoc.Pick("Meute", "Pack", "Manada")),
                    new UpgradeStatBadge(UpgradeStatKind.Dash, "Dash")
                };

            float maxW = Mathf.Max(220f, GetDrawerWidth() - 44f);
            float rowH = 17f;
            float gapX = 6f;
            float iconSize = 12f;

            int rows = 1;
            float curX = 0f;
            for (int i = 0; i < legend.Length; i++)
            {
                float textW = _statLegendStyle.CalcSize(new GUIContent(legend[i].Value)).x;
                float itemW = iconSize + 3f + textW;
                if (curX > 0f && curX + itemW > maxW)
                {
                    rows++;
                    curX = 0f;
                }
                curX += itemW + gapX;
            }

            float totalH = rows * rowH + 6f;
            Rect boxR = GUILayoutUtility.GetRect(maxW, totalH, GUILayout.ExpandWidth(true));

            if (Event.current != null && Event.current.type == EventType.Repaint)
            {
                Color prev = GUI.color;
                GUI.color = new Color(0.07f, 0.02f, 0.09f, 0.78f);
                GUI.DrawTexture(boxR, _whiteTex);
                GUI.color = new Color(0.45f, 0.14f, 0.28f, 0.45f);
                GUI.DrawTexture(new Rect(boxR.x, boxR.y, boxR.width, 1f), _whiteTex);
                GUI.DrawTexture(new Rect(boxR.x, boxR.yMax - 1f, boxR.width, 1f), _whiteTex);

                float drawW = Mathf.Max(maxW, boxR.width - 10f);
                float x = boxR.x + 6f;
                float y = boxR.y + 3f;
                for (int i = 0; i < legend.Length; i++)
                {
                    UpgradeStatBadge item = legend[i];
                    Color col = GetStatAccentColor(item.Kind);
                    float textW = _statLegendStyle.CalcSize(new GUIContent(item.Value)).x;
                    float itemW = iconSize + 3f + textW;

                    if (x > boxR.x + 6f && (x - boxR.x - 6f) + itemW > drawW)
                    {
                        x = boxR.x + 6f;
                        y += rowH;
                    }

                    Texture2D ic = PixelSpriteFactory.GetUiIcon(GetStatIconKey(item.Kind));
                    if (ic != null)
                    {
                        GUI.color = Color.white;
                        GUI.DrawTexture(new Rect(x, y + (rowH - iconSize) * 0.5f, iconSize, iconSize), ic);
                    }

                    GUI.color = col;
                    GUI.Label(new Rect(x + iconSize + 3f, y, textW + 2f, rowH), item.Value, _statLegendStyle);
                    x += itemW + gapX;
                }

                GUI.color = prev;
            }

            GUILayout.Space(4);
        }

        private void DrawUpgradeStatBadges(UpgradeStatBadge[] badges, float rightBtnWidth = 88f, bool muted = false)
        {
            if (badges == null || badges.Length == 0) return;
            EnsureStatBadgeStyles();

            float availW = Mathf.Max(136f, GetDrawerWidth() - (_touchMode ? 92f : 98f) - rightBtnWidth);
            float pillH = _touchMode ? 34f : 22f;
            const float gapX = 4f;
            const float gapY = 3f;
            float iconSize = _touchMode ? 23f : 15f;
            const float padL = 5f;
            const float padR = 6f;
            const float iconGap = 4f;

            int rows = 1;
            float curX = 0f;
            for (int i = 0; i < badges.Length; i++)
            {
                float textW = _statBadgeStyle.CalcSize(new GUIContent(badges[i].Value)).x;
                float pillW = padL + iconSize + iconGap + textW + padR;
                if (curX > 0f && curX + pillW > availW)
                {
                    rows++;
                    curX = 0f;
                }
                curX += pillW + gapX;
            }

            float totalH = rows * pillH + (rows - 1) * gapY + 2f;
            Rect area = GUILayoutUtility.GetRect(availW, totalH, GUILayout.ExpandWidth(true));

            if (Event.current != null && Event.current.type == EventType.Repaint)
            {
                Color prev = GUI.color;
                float drawMaxW = Mathf.Max(availW, area.width);
                float x = area.x;
                float y = area.y + 1f;

                Color shadowCol = GameCatalog.Hex("#09040e");
                shadowCol.a = muted ? 0.55f : 0.90f;
                Color silverTint = GameCatalog.Hex("#9ca3af");

                for (int i = 0; i < badges.Length; i++)
                {
                    UpgradeStatBadge b = badges[i];
                    Color accent = GetStatAccentColor(b.Kind);
                    float textW = _statBadgeStyle.CalcSize(new GUIContent(b.Value)).x;
                    float pillW = padL + iconSize + iconGap + textW + padR;

                    if (x > area.x && (x - area.x) + pillW > drawMaxW)
                    {
                        x = area.x;
                        y += pillH + gapY;
                    }

                    Rect pillR = new Rect(x, y, pillW, pillH);

                    GUI.color = muted
                        ? new Color(0.10f, 0.10f, 0.115f, 0.88f)
                        : new Color(0.08f, 0.05f, 0.09f, 0.96f);
                    GUI.DrawTexture(pillR, _whiteTex);

                    Color borderCol = muted
                        ? new Color(0.30f, 0.29f, 0.33f, 0.58f)
                        : Color.Lerp(accent, silverTint, 0.25f);
                    if (!muted) borderCol.a = 0.80f;
                    GUI.color = borderCol;
                    GUI.DrawTexture(new Rect(pillR.x, pillR.y, pillR.width, 1f), _whiteTex);
                    GUI.DrawTexture(new Rect(pillR.x, pillR.yMax - 1f, pillR.width, 1f), _whiteTex);
                    GUI.DrawTexture(new Rect(pillR.x, pillR.y, 1f, pillR.height), _whiteTex);
                    GUI.DrawTexture(new Rect(pillR.xMax - 1f, pillR.y, 1f, pillR.height), _whiteTex);

                    Texture2D ic = PixelSpriteFactory.GetUiIcon(GetStatIconKey(b.Kind));
                    if (ic != null)
                    {
                        GUI.color = muted ? new Color(0.46f, 0.45f, 0.49f, 0.54f) : Color.white;
                        GUI.DrawTexture(new Rect(pillR.x + padL, pillR.y + (pillH - iconSize) * 0.5f, iconSize, iconSize), ic);
                    }

                    Rect txtR = new Rect(pillR.x + padL + iconSize + iconGap, pillR.y, textW + 2f, pillH);
                    GUI.color = shadowCol;
                    GUI.Label(new Rect(txtR.x + 1f, txtR.y + 1f, txtR.width, txtR.height), b.Value, _statBadgeStyle);

                    GUI.color = muted
                        ? new Color(0.58f, 0.56f, 0.61f, 0.85f)
                        : Color.Lerp(accent, Color.white, 0.18f);
                    GUI.Label(txtR, b.Value, _statBadgeStyle);

                    x += pillW + gapX;
                }

                GUI.color = prev;
            }
        }
    }
}
