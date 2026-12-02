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

        private static int _badgeCacheLang = -1;
        private static readonly Dictionary<string, UpgradeStatBadge[]> SexyBadgeCache = new Dictionary<string, UpgradeStatBadge[]>();
        private static readonly Dictionary<string, UpgradeStatBadge[]> RepBadgeCache = new Dictionary<string, UpgradeStatBadge[]>();
        private static readonly Dictionary<string, UpgradeStatBadge[]> MetaBadgeCache = new Dictionary<string, UpgradeStatBadge[]>();

        private static void EnsureBadgeCacheLanguage()
        {
            int lang = CrimsonLoc.Language;
            if (_badgeCacheLang == lang) return;
            _badgeCacheLang = lang;
            SexyBadgeCache.Clear();
            RepBadgeCache.Clear();
            MetaBadgeCache.Clear();
        }

        private static UpgradeStatBadge[] GetCharmPulseBadges()
        {
            return new[]
            {
                new UpgradeStatBadge(UpgradeStatKind.CharmSpeed, CrimsonLoc.Pick("Onde [A]", "Wave [A]", "Onda [A]")),
                new UpgradeStatBadge(UpgradeStatKind.Aura, CrimsonLoc.Pick("Charme Zone", "Area Charm", "Zona Encanto"))
            };
        }

        private static UpgradeStatBadge[] GetBatDashBadges()
        {
            return new[]
            {
                new UpgradeStatBadge(UpgradeStatKind.Dash, CrimsonLoc.Pick("Dash Rapide", "Fast Dash", "Dash Rapido")),
                new UpgradeStatBadge(UpgradeStatKind.Speed, CrimsonLoc.Pick("Invincible", "Invincible", "Invencible"))
            };
        }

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

        private static Color GetUpgradeRoleColor(string id)
        {
            switch (id)
            {
                case "charm_pulse": return GameCatalog.Hex("#f472b6");
                case "bat_dash": return GameCatalog.Hex("#c084fc");
                case "rep_glamour": return GameCatalog.Hex("#ff6b8b");
                case "rep_boots": return GameCatalog.Hex("#5eead4");
                case "rep_party": return GameCatalog.Hex("#fb7185");
                case "rep_ritual": return GameCatalog.Hex("#fbbf24");
                case "rep_ward": return GameCatalog.Hex("#7dd3fc");
                case "rep_tithe": return GameCatalog.Hex("#ff9a76");
                default: return GameCatalog.Hex("#d896ff");
            }
        }

        private static string GetSimpleUpgradeTagline(string id)
        {
            switch (id)
            {
                case "charm_pulse":
                    return CrimsonLoc.Pick("Charme vite toutes les filles proches", "Instantly charm all nearby girls", "Encanta rapido a las chicas cercanas");
                case "bat_dash":
                    return CrimsonLoc.Pick("Esquive invincible a travers le danger", "Invincible dash through enemies", "Esquive invencible entre enemigos");
                case "rep_glamour":
                    return CrimsonLoc.Pick("Plus de sang et filles plus rares", "More blood & unlock rarer girls", "Mas sangre y chicas mas raras");
                case "rep_boots":
                    return CrimsonLoc.Pick("Cours plus vite & cercle plus large", "Run faster & wider charm circle", "Corre mas rapido y circulo mayor");
                case "rep_party":
                    return CrimsonLoc.Pick("Plus d'etudiantes sur le campus", "More students spawn on campus", "Mas estudiantes en el campus");
                case "rep_ritual":
                    return CrimsonLoc.Pick("Gros bonus sang en grande meute", "Bigger blood combo for large packs", "Gran bono de sangre con gran manada");
                case "rep_ward":
                    return CrimsonLoc.Pick("Retarde ennemis & Dash plus rapide", "Delays enemies & faster Bat Dash", "Retrasa enemigos y Dash mas rapido");
                case "rep_tithe":
                    return CrimsonLoc.Pick("Gagne du sang en continu", "Earn passive blood every second", "Gana sangre pasiva cada segundo");
                case "hair":
                    return CrimsonLoc.Pick("Nouveau look + charme plus vite", "New look + faster charming", "Nuevo look + encanto mas rapido");
                case "eyes":
                    return CrimsonLoc.Pick("Regard brillant + grande aura", "Glowing gaze + wider charm aura", "Mirada brillante + mayor aura");
                case "cologne":
                    return CrimsonLoc.Pick("Sillage de coeurs + aura elargie", "Heart trail + wider charm aura", "Estela de corazones + mayor aura");
                case "cape":
                    return CrimsonLoc.Pick("Cape vampire + vitesse accrue", "Vampire cape + faster movement", "Capa vampiro + mas velocidad");
                case "fangs":
                    return CrimsonLoc.Pick("Crocs visibles + onde plus rapide", "Visible fangs + faster charm wave", "Colmillos + onda mas rapida");
                case "rose":
                    return CrimsonLoc.Pick("Medaillon royal + gros gain sang", "Royal medallion + big blood boost", "Medallon real + gran bono sangre");
                case "wings":
                    return CrimsonLoc.Pick("Ailes de nuit + Dash tres rapide", "Night wings + ultra-fast Dash", "Alas nocturnas + Dash muy rapido");
                default:
                    return "";
            }
        }

        private static UpgradeStatBadge[] GetRepeatableBadges(RepeatableUpgrade rep)
        {
            EnsureBadgeCacheLanguage();
            if (rep == null || string.IsNullOrEmpty(rep.Id)) return Array.Empty<UpgradeStatBadge>();
            if (RepBadgeCache.TryGetValue(rep.Id, out UpgradeStatBadge[] cached)) return cached;

            UpgradeStatBadge[] res;
            switch (rep.Id)
            {
                case "rep_glamour":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Blood, CrimsonLoc.Pick("Sang +10%", "Blood +10%", "Sangre +10%")),
                        new UpgradeStatBadge(UpgradeStatKind.Charm, CrimsonLoc.Pick("Charme +2", "Charm +2", "Encanto +2"))
                    };
                    break;
                case "rep_boots":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Speed, CrimsonLoc.Pick("Vitesse +15%", "Speed +15%", "Veloc. +15%")),
                        new UpgradeStatBadge(UpgradeStatKind.Aura, CrimsonLoc.Pick("Aura +0.5", "Aura +0.5", "Aura +0.5"))
                    };
                    break;
                case "rep_party":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Pack, CrimsonLoc.Pick("+4 Filles", "+4 Girls", "+4 Chicas")),
                        new UpgradeStatBadge(UpgradeStatKind.CharmSpeed, CrimsonLoc.Pick("Spawn +", "Spawn +", "Spawn +"))
                    };
                    break;
                case "rep_ritual":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Combo, CrimsonLoc.Pick("Combo +12%", "Combo +12%", "Combo +12%")),
                        new UpgradeStatBadge(UpgradeStatKind.BloodPassive, CrimsonLoc.Pick("Sang/s +15%", "Blood/s +15%", "Sangre/s +15%"))
                    };
                    break;
                case "rep_ward":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Dash, CrimsonLoc.Pick("Dash -8% CD", "Dash -8% CD", "Dash -8% CD")),
                        new UpgradeStatBadge(UpgradeStatKind.Hunter, CrimsonLoc.Pick("Seuil +1", "Safe +1", "Umbral +1")),
                        new UpgradeStatBadge(UpgradeStatKind.Wolf, CrimsonLoc.Pick("Loups +25%", "Wolves +25%", "Lobos +25%"))
                    };
                    break;
                case "rep_tithe":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.BloodPassive, CrimsonLoc.Pick("Sang/s +2.5%", "Blood/s +2.5%", "Sangre/s +2.5%"))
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
            EnsureBadgeCacheLanguage();
            if (u == null || string.IsNullOrEmpty(u.Id)) return Array.Empty<UpgradeStatBadge>();
            if (SexyBadgeCache.TryGetValue(u.Id, out UpgradeStatBadge[] cached)) return cached;

            List<UpgradeStatBadge> list = new List<UpgradeStatBadge>(5);

            if (u.BloodMult > 1.001)
            {
                int pct = Mathf.RoundToInt((float)((u.BloodMult - 1.0) * 100.0));
                list.Add(new UpgradeStatBadge(UpgradeStatKind.Blood, CrimsonLoc.Pick($"Sang +{pct}%", $"Blood +{pct}%", $"Sangre +{pct}%")));
            }
            if (u.Allure > 0)
            {
                list.Add(new UpgradeStatBadge(UpgradeStatKind.Charm, CrimsonLoc.Pick($"Charme +{u.Allure}", $"Charm +{u.Allure}", $"Encanto +{u.Allure}")));
            }
            if (u.SpeedBonus > 0.001f)
            {
                int pct = Mathf.RoundToInt(u.SpeedBonus * 100f);
                list.Add(new UpgradeStatBadge(UpgradeStatKind.Speed, CrimsonLoc.Pick($"Vitesse +{pct}%", $"Speed +{pct}%", $"Veloc. +{pct}%")));
            }
            if (u.AuraBonus > 0.001f)
            {
                string auraStr = Math.Abs(u.AuraBonus * 10f - Mathf.Round(u.AuraBonus * 10f)) < 0.01f
                    ? $"+{u.AuraBonus:0.0}"
                    : $"+{u.AuraBonus:0.00}";
                list.Add(new UpgradeStatBadge(UpgradeStatKind.Aura, "Aura " + auraStr));
            }
            if (u.Id == "wings")
            {
                list.Add(new UpgradeStatBadge(UpgradeStatKind.Dash, CrimsonLoc.Pick("Dash Rapide", "Fast Dash", "Dash Rapido")));
            }
            if (u.CharmSpeedBonus >= 0.35f)
            {
                int pct = Mathf.RoundToInt(u.CharmSpeedBonus * 100f);
                list.Add(new UpgradeStatBadge(UpgradeStatKind.CharmSpeed, CrimsonLoc.Pick($"Charme +{pct}%", $"Charm +{pct}%", $"Enc. +{pct}%")));
            }

            UpgradeStatBadge[] res = list.ToArray();
            SexyBadgeCache[u.Id] = res;
            return res;
        }

        private static UpgradeStatBadge[] GetMetaUpgradeBadges(MetaUpgradeDef def)
        {
            EnsureBadgeCacheLanguage();
            if (def == null || string.IsNullOrEmpty(def.Id)) return Array.Empty<UpgradeStatBadge>();
            if (MetaBadgeCache.TryGetValue(def.Id, out UpgradeStatBadge[] cached)) return cached;

            UpgradeStatBadge[] res;
            switch (def.Id)
            {
                case "meta_blood":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Blood, CrimsonLoc.Pick("Sang +22%", "Blood +22%", "Sangre +22%")),
                        new UpgradeStatBadge(UpgradeStatKind.BloodPassive, CrimsonLoc.Pick("+Dime", "+Tithe", "+Diezmo"))
                    };
                    break;
                case "meta_heritage":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Blood, CrimsonLoc.Pick("Sang Depart", "Start Blood", "Sangre Inic.")),
                        new UpgradeStatBadge(UpgradeStatKind.Charm, CrimsonLoc.Pick("Charme +2", "Charm +2", "Encanto +2"))
                    };
                    break;
                case "meta_magnet":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Aura, "Aura +0.4"),
                        new UpgradeStatBadge(UpgradeStatKind.CharmSpeed, CrimsonLoc.Pick("Charme +18%", "Charm +18%", "Enc. +18%"))
                    };
                    break;
                case "meta_court":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Combo, "Combo +20%"),
                        new UpgradeStatBadge(UpgradeStatKind.Pack, CrimsonLoc.Pick("+3 Filles", "+3 Girls", "+3 Chicas"))
                    };
                    break;
                case "meta_reflex":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Dash, "Dash -10% CD"),
                        new UpgradeStatBadge(UpgradeStatKind.Shield, CrimsonLoc.Pick("Invuln. +0.03s", "Invuln. +0.03s", "Invuln. +0.03s"))
                    };
                    break;
                case "meta_shield":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Speed, CrimsonLoc.Pick("Vitesse +6%", "Speed +6%", "Veloc. +6%"))
                    };
                    break;
                case "meta_veil":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Hunter, CrimsonLoc.Pick("Seuil +1", "Safe +1", "Umbral +1")),
                        new UpgradeStatBadge(UpgradeStatKind.Wolf, CrimsonLoc.Pick("Loups x1.35", "Wolves x1.35", "Lobos x1.35"))
                    };
                    break;
                case "meta_adrenaline":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Blood, CrimsonLoc.Pick("Risque +20%", "Risk +20%", "Riesgo +20%")),
                        new UpgradeStatBadge(UpgradeStatKind.Roses, CrimsonLoc.Pick("Roses +20%", "Roses +20%", "Rosas +20%"))
                    };
                    break;
                case "meta_testament":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Roses, CrimsonLoc.Pick("Sauve Roses", "Keep Roses", "Guarda Rosas"))
                    };
                    break;
                case "meta_chalice":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Roses, CrimsonLoc.Pick("Roses +15%", "Roses +15%", "Rosas +15%"))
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
            Rect barR = GUILayoutUtility.GetRect(60f, 6f, GUILayout.ExpandWidth(true));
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
                        GUI.color = i < level ? accent : new Color(0.24f, 0.14f, 0.26f, 0.72f);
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

        private void DrawUpgradeStatBadges(UpgradeStatBadge[] badges, float rightBtnWidth = 78f)
        {
            if (badges == null || badges.Length == 0) return;
            EnsureStatBadgeStyles();

            float availW = Mathf.Max(136f, GetDrawerWidth() - 98f - rightBtnWidth);
            const float pillH = 21f;
            const float gapX = 4f;
            const float gapY = 3f;
            const float iconSize = 15f;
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

                    GUI.color = new Color(accent.r * 0.24f, accent.g * 0.14f, accent.b * 0.24f, 0.94f);
                    GUI.DrawTexture(pillR, _whiteTex);

                    GUI.color = new Color(accent.r, accent.g, accent.b, 0.70f);
                    GUI.DrawTexture(new Rect(pillR.x, pillR.y, pillR.width, 1f), _whiteTex);
                    GUI.DrawTexture(new Rect(pillR.x, pillR.yMax - 1f, pillR.width, 1f), _whiteTex);
                    GUI.DrawTexture(new Rect(pillR.x, pillR.y, 1f, pillR.height), _whiteTex);
                    GUI.DrawTexture(new Rect(pillR.xMax - 1f, pillR.y, 1f, pillR.height), _whiteTex);

                    Texture2D ic = PixelSpriteFactory.GetUiIcon(GetStatIconKey(b.Kind));
                    if (ic != null)
                    {
                        GUI.color = Color.white;
                        GUI.DrawTexture(new Rect(pillR.x + padL, pillR.y + (pillH - iconSize) * 0.5f, iconSize, iconSize), ic);
                    }

                    GUI.color = accent;
                    GUI.Label(new Rect(pillR.x + padL + iconSize + iconGap, pillR.y, textW + 2f, pillH), b.Value, _statBadgeStyle);

                    x += pillW + gapX;
                }

                GUI.color = prev;
            }
        }
    }
}
