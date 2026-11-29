using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    internal enum UpgradeStatKind
    {
        Blood,
        BloodPassive,
        Aura,
        Speed,
        Charm,
        CharmSpeed,
        Pack,
        Combo,
        Dash,
        Hunter,
        Wolf,
        Shield,
        Roses
    }

    internal readonly struct UpgradeStatBadge
    {
        public readonly UpgradeStatKind Kind;
        public readonly string Value;

        public UpgradeStatBadge(UpgradeStatKind kind, string value)
        {
            Kind = kind;
            Value = value;
        }
    }

    public partial class CrimsonCampusManager
    {
        private GUIStyle _statBadgeStyle;
        private GUIStyle _statLegendStyle;

        private static readonly Dictionary<string, UpgradeStatBadge[]> SexyBadgeCache = new Dictionary<string, UpgradeStatBadge[]>();
        private static readonly Dictionary<string, UpgradeStatBadge[]> RepBadgeCache = new Dictionary<string, UpgradeStatBadge[]>();
        private static readonly Dictionary<string, UpgradeStatBadge[]> MetaBadgeCache = new Dictionary<string, UpgradeStatBadge[]>();

        private static readonly UpgradeStatBadge[] CharmPulseBadges =
        {
            new UpgradeStatBadge(UpgradeStatKind.CharmSpeed, "Onde [A]"),
            new UpgradeStatBadge(UpgradeStatKind.Aura, "Zone")
        };

        private static readonly UpgradeStatBadge[] BatDashBadges =
        {
            new UpgradeStatBadge(UpgradeStatKind.Dash, "Dash"),
            new UpgradeStatBadge(UpgradeStatKind.Speed, "Invuln.")
        };

        private static string GetStatIconKey(UpgradeStatKind kind)
        {
            switch (kind)
            {
                case UpgradeStatKind.Blood: return "blood";
                case UpgradeStatKind.BloodPassive: return "stat_tithe";
                case UpgradeStatKind.Aura: return "stat_aura";
                case UpgradeStatKind.Speed: return "stat_speed";
                case UpgradeStatKind.Charm: return "star";
                case UpgradeStatKind.CharmSpeed: return "stat_charm_speed";
                case UpgradeStatKind.Pack: return "heart";
                case UpgradeStatKind.Combo: return "stat_combo";
                case UpgradeStatKind.Dash: return "dash";
                case UpgradeStatKind.Hunter: return "hunter";
                case UpgradeStatKind.Wolf: return "wolf";
                case UpgradeStatKind.Shield: return "shield";
                case UpgradeStatKind.Roses: return "prestige";
                default: return "star";
            }
        }

        private static Color GetStatAccentColor(UpgradeStatKind kind)
        {
            switch (kind)
            {
                case UpgradeStatKind.Blood: return GameCatalog.Hex("#ff6b8b");
                case UpgradeStatKind.BloodPassive: return GameCatalog.Hex("#ff9a76");
                case UpgradeStatKind.Aura: return GameCatalog.Hex("#d896ff");
                case UpgradeStatKind.Speed: return GameCatalog.Hex("#5eead4");
                case UpgradeStatKind.Charm: return GameCatalog.Hex("#f5b8ff");
                case UpgradeStatKind.CharmSpeed: return GameCatalog.Hex("#f472b6");
                case UpgradeStatKind.Pack: return GameCatalog.Hex("#fb7185");
                case UpgradeStatKind.Combo: return GameCatalog.Hex("#fbbf24");
                case UpgradeStatKind.Dash: return GameCatalog.Hex("#93c5fd");
                case UpgradeStatKind.Hunter: return GameCatalog.Hex("#7dd3fc");
                case UpgradeStatKind.Wolf: return GameCatalog.Hex("#cbd5e1");
                case UpgradeStatKind.Shield: return GameCatalog.Hex("#fca5a5");
                case UpgradeStatKind.Roses: return GameCatalog.Hex("#f2cc72");
                default: return GameCatalog.Hex("#ede0d8");
            }
        }

        private static UpgradeStatBadge[] GetRepeatableBadges(RepeatableUpgrade rep)
        {
            if (rep == null || string.IsNullOrEmpty(rep.Id)) return Array.Empty<UpgradeStatBadge>();
            if (RepBadgeCache.TryGetValue(rep.Id, out UpgradeStatBadge[] cached)) return cached;

            UpgradeStatBadge[] res;
            switch (rep.Id)
            {
                case "rep_glamour":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Blood, "+10%"),
                        new UpgradeStatBadge(UpgradeStatKind.Charm, "+2")
                    };
                    break;
                case "rep_boots":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Speed, "+15%"),
                        new UpgradeStatBadge(UpgradeStatKind.Aura, "+0.5")
                    };
                    break;
                case "rep_party":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Pack, "+4"),
                        new UpgradeStatBadge(UpgradeStatKind.CharmSpeed, "Spawn+")
                    };
                    break;
                case "rep_ritual":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Combo, "+10%"),
                        new UpgradeStatBadge(UpgradeStatKind.BloodPassive, "+15%")
                    };
                    break;
                case "rep_ward":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Dash, "-8% CD"),
                        new UpgradeStatBadge(UpgradeStatKind.Hunter, "+1"),
                        new UpgradeStatBadge(UpgradeStatKind.Wolf, "+25%")
                    };
                    break;
                case "rep_tithe":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.BloodPassive, "+2.5%/s")
                    };
                    break;
                default:
                    res = Array.Empty<UpgradeStatBadge>();
                    break;
            }

            RepBadgeCache[rep.Id] = res;
            return res;
        }

        private static UpgradeStatBadge[] GetSexyUpgradeBadges(SexyUpgrade u)
        {
            if (u == null || string.IsNullOrEmpty(u.Id)) return Array.Empty<UpgradeStatBadge>();
            if (SexyBadgeCache.TryGetValue(u.Id, out UpgradeStatBadge[] cached)) return cached;

            List<UpgradeStatBadge> list = new List<UpgradeStatBadge>(5);

            if (u.BloodMult > 1.001)
            {
                int pct = Mathf.RoundToInt((float)((u.BloodMult - 1.0) * 100.0));
                list.Add(new UpgradeStatBadge(UpgradeStatKind.Blood, $"+{pct}%"));
            }
            if (u.SpeedBonus > 0.001f)
            {
                int pct = Mathf.RoundToInt(u.SpeedBonus * 100f);
                list.Add(new UpgradeStatBadge(UpgradeStatKind.Speed, $"+{pct}%"));
            }
            if (u.AuraBonus > 0.001f)
            {
                string auraStr = Math.Abs(u.AuraBonus * 10f - Mathf.Round(u.AuraBonus * 10f)) < 0.01f
                    ? $"+{u.AuraBonus:0.0}"
                    : $"+{u.AuraBonus:0.00}";
                list.Add(new UpgradeStatBadge(UpgradeStatKind.Aura, auraStr));
            }
            if (u.Id == "wings")
            {
                list.Add(new UpgradeStatBadge(UpgradeStatKind.Dash, "Dash+"));
            }
            if (u.CharmSpeedBonus >= 0.35f)
            {
                int pct = Mathf.RoundToInt(u.CharmSpeedBonus * 100f);
                list.Add(new UpgradeStatBadge(UpgradeStatKind.CharmSpeed, $"+{pct}%"));
            }
            if (u.Allure > 0)
            {
                list.Add(new UpgradeStatBadge(UpgradeStatKind.Charm, $"+{u.Allure}"));
            }

            UpgradeStatBadge[] res = list.ToArray();
            SexyBadgeCache[u.Id] = res;
            return res;
        }

        private static UpgradeStatBadge[] GetMetaUpgradeBadges(MetaUpgradeDef def)
        {
            if (def == null || string.IsNullOrEmpty(def.Id)) return Array.Empty<UpgradeStatBadge>();
            if (MetaBadgeCache.TryGetValue(def.Id, out UpgradeStatBadge[] cached)) return cached;

            UpgradeStatBadge[] res;
            switch (def.Id)
            {
                case "meta_blood":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Blood, "+25%"),
                        new UpgradeStatBadge(UpgradeStatKind.BloodPassive, "+Dime")
                    };
                    break;
                case "meta_heritage":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Blood, "Depart"),
                        new UpgradeStatBadge(UpgradeStatKind.Charm, "+2")
                    };
                    break;
                case "meta_magnet":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Aura, "+0.4"),
                        new UpgradeStatBadge(UpgradeStatKind.CharmSpeed, "+18%")
                    };
                    break;
                case "meta_court":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Combo, "+20%"),
                        new UpgradeStatBadge(UpgradeStatKind.Pack, "+3")
                    };
                    break;
                case "meta_reflex":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Dash, "-10% CD"),
                        new UpgradeStatBadge(UpgradeStatKind.Shield, "+0.03s")
                    };
                    break;
                case "meta_shield":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Speed, "+6% Vit/niv")
                    };
                    break;
                case "meta_veil":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Hunter, "+1"),
                        new UpgradeStatBadge(UpgradeStatKind.Wolf, "x1.35")
                    };
                    break;
                case "meta_adrenaline":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Blood, "+20%"),
                        new UpgradeStatBadge(UpgradeStatKind.Roses, "+20%")
                    };
                    break;
                case "meta_testament":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Roses, "Sauve %")
                    };
                    break;
                case "meta_chalice":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Roses, "+15%")
                    };
                    break;
                default:
                    res = Array.Empty<UpgradeStatBadge>();
                    break;
            }

            MetaBadgeCache[def.Id] = res;
            return res;
        }

        private void EnsureStatBadgeStyles()
        {
            if (_statBadgeStyle == null)
            {
                _statBadgeStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 11,
                    alignment = TextAnchor.MiddleLeft,
                    wordWrap = false,
                    clipping = TextClipping.Overflow,
                    padding = new RectOffset(0, 0, 0, 0),
                    margin = new RectOffset(0, 0, 0, 0)
                };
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

            // Compute row count deterministically for Layout & Repaint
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

        private void DrawUpgradeStatBadges(UpgradeStatBadge[] badges, float rightBtnWidth = 78f)
        {
            if (badges == null || badges.Length == 0) return;
            EnsureStatBadgeStyles();

            // Deterministic available width inside the card middle column
            float availW = Mathf.Max(136f, GetDrawerWidth() - 94f - rightBtnWidth);
            const float pillH = 18f;
            const float gapX = 4f;
            const float gapY = 3f;
            const float iconSize = 13f;
            const float padL = 4f;
            const float padR = 5f;
            const float iconGap = 3f;

            // Compute rows cleanly (same result in Layout and Repaint)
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

                    // Tinted dark-gothic pill background
                    GUI.color = new Color(accent.r * 0.22f, accent.g * 0.14f, accent.b * 0.22f, 0.92f);
                    GUI.DrawTexture(pillR, _whiteTex);

                    // Crisp 1px colored border
                    GUI.color = new Color(accent.r, accent.g, accent.b, 0.62f);
                    GUI.DrawTexture(new Rect(pillR.x, pillR.y, pillR.width, 1f), _whiteTex);
                    GUI.DrawTexture(new Rect(pillR.x, pillR.yMax - 1f, pillR.width, 1f), _whiteTex);
                    GUI.DrawTexture(new Rect(pillR.x, pillR.y, 1f, pillR.height), _whiteTex);
                    GUI.DrawTexture(new Rect(pillR.xMax - 1f, pillR.y, 1f, pillR.height), _whiteTex);

                    // Crisp 13x13 stat icon
                    Texture2D ic = PixelSpriteFactory.GetUiIcon(GetStatIconKey(b.Kind));
                    if (ic != null)
                    {
                        GUI.color = Color.white;
                        GUI.DrawTexture(new Rect(pillR.x + padL, pillR.y + (pillH - iconSize) * 0.5f, iconSize, iconSize), ic);
                    }

                    // Bold colored stat value
                    GUI.color = accent;
                    GUI.Label(new Rect(pillR.x + padL + iconSize + iconGap, pillR.y, textW + 2f, pillH), b.Value, _statBadgeStyle);

                    x += pillW + gapX;
                }

                GUI.color = prev;
            }
        }
    }
}
