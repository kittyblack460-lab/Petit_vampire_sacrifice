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
        Spawn,
        Attract,
        Combo,
        Dash,
        Hunter,
        Wolf,
        Shield,
        Roses,
        SuperCd,
        Ice,
        Fov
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
        private static string MobileAllureLabel => CrimsonLoc.Pick6("Attrait", "Allure", "Atractivo", "Reiz", "Fascino", "Atracao");
        private static string MobileAttractionSpeed => CrimsonLoc.Pick6("Vit. aura", "Aura speed", "Vel. aura", "Aura-Tempo", "Vel. aura", "Vel. aura");

        private static int _badgeCacheLang = -1;
        private static readonly Dictionary<string, UpgradeStatBadge[]> SexyBadgeCache = new Dictionary<string, UpgradeStatBadge[]>();
        private static readonly Dictionary<string, UpgradeStatBadge[]> RepBadgeCache = new Dictionary<string, UpgradeStatBadge[]>();
        private static readonly Dictionary<string, UpgradeStatBadge[]> MetaBadgeCache = new Dictionary<string, UpgradeStatBadge[]>();
        private static readonly Dictionary<string, UpgradeStatBadge[]> PowerEvoBadgeCache = new Dictionary<string, UpgradeStatBadge[]>();
        private static readonly Dictionary<string, UpgradeStatBadge[]> SuperPowerBadgeCache = new Dictionary<string, UpgradeStatBadge[]>();

        private static void EnsureBadgeCacheLanguage()
        {
            int lang = CrimsonLoc.Language;
            if (_badgeCacheLang == lang) return;
            _badgeCacheLang = lang;
            SexyBadgeCache.Clear();
            RepBadgeCache.Clear();
            MetaBadgeCache.Clear();
            PowerEvoBadgeCache.Clear();
            SuperPowerBadgeCache.Clear();
        }

        private static UpgradeStatBadge[] GetCharmPulseBadges()
        {
            return new[]
            {
                new UpgradeStatBadge(UpgradeStatKind.CharmSpeed, Application.isMobilePlatform ? CrimsonLoc.Pick6("Onde", "Wave", "Onda", "Welle", "Onda", "Onda") : CrimsonLoc.Pick("Onde [A]", "Wave [A]", "Onda [A]")),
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
                case UpgradeStatKind.Spawn: return "stat_spawn";
                case UpgradeStatKind.Attract: return "lure";
                case UpgradeStatKind.Combo: return "stat_combo";
                case UpgradeStatKind.Dash: return "dash";
                case UpgradeStatKind.Hunter: return "hunter";
                case UpgradeStatKind.Wolf: return "wolf";
                case UpgradeStatKind.Shield: return "shield";
                case UpgradeStatKind.Roses: return "prestige";
                case UpgradeStatKind.SuperCd: return "super_cd";
                case UpgradeStatKind.Ice: return "super_freeze";
                case UpgradeStatKind.Fov: return "fov";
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
                case UpgradeStatKind.Spawn: return GameCatalog.Hex("#fb7185");
                case UpgradeStatKind.Attract: return GameCatalog.Hex("#f9a8d4");
                case UpgradeStatKind.Combo: return GameCatalog.Hex("#fbbf24");
                case UpgradeStatKind.Dash: return GameCatalog.Hex("#93c5fd");
                case UpgradeStatKind.Hunter: return GameCatalog.Hex("#7dd3fc");
                case UpgradeStatKind.Wolf: return GameCatalog.Hex("#cbd5e1");
                case UpgradeStatKind.Shield: return GameCatalog.Hex("#fca5a5");
                case UpgradeStatKind.Roses: return GameCatalog.Hex("#f2cc72");
                case UpgradeStatKind.SuperCd: return GameCatalog.Hex("#fbbf24");
                case UpgradeStatKind.Ice: return GameCatalog.Hex("#38bdf8");
                case UpgradeStatKind.Fov: return GameCatalog.Hex("#a5b4fc");
                default: return GameCatalog.Hex("#ede0d8");
            }
        }

        private static Color GetUpgradeRoleColor(string id)
        {
            switch (id)
            {
                case "charm_pulse": return GameCatalog.Hex("#f472b6");
                case "bat_dash": return GameCatalog.Hex("#c084fc");
                case "double_dash": return GameCatalog.Hex("#c084fc");
                case "charm_wave_plus": return GameCatalog.Hex("#f472b6");
                case "super_invis": return GameCatalog.Hex("#5eead4");
                case "super_slowmo": return GameCatalog.Hex("#fbbf24");
                case "super_freeze": return GameCatalog.Hex("#38bdf8");
                case "rep_glamour": return GameCatalog.Hex("#ff6b8b");
                case "rep_boots": return GameCatalog.Hex("#5eead4");
                case "rep_party": return GameCatalog.Hex("#fb7185");
                case "rep_lure": return GameCatalog.Hex("#f472b6");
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
                case "double_dash":
                    return CrimsonLoc.Pick("Enchaine 2 Bat Dash de suite", "Chain 2 Bat Dashes back-to-back", "Encadena 2 Bat Dash seguidos");
                case "charm_wave_plus":
                    return CrimsonLoc.Pick("Onde de charme geante & puissante", "Giant & stronger charm wave", "Onda de encanto gigante y potente");
                case "super_invis":
                    return CrimsonLoc.Pick("Fantome translucide 5.5s : ennemis aveugles & sons graves", "Translucent phantom 5.5s: blind enemies & deep muffled audio", "Fantasma translucido 5.5s: enemigos ciegos y sonido grave");
                case "super_slowmo":
                    return CrimsonLoc.Pick("Monde x0.2 (5s) : horloge & musique ralentie, pas toi !", "World x0.2 (5s): ticking clock & slowed music, not you!", "Mundo x0.2 (5s): reloj y musica lenta, tu no!");
                case "super_freeze":
                    return CrimsonLoc.Pick("Gele tous les ennemis dans la glace 5s", "Freezes all enemies in solid ice for 5s", "Congela a todos los enemigos en hielo 5s");
                case "rep_glamour":
                    return CrimsonLoc.Pick("Plus de sang et filles plus rares", "More blood & unlock rarer girls", "Mas sangre y chicas mas raras");
                case "rep_boots":
                    return CrimsonLoc.Pick("Cours plus vite & cercle plus large", "Run faster & wider charm circle", "Corre mas rapido y circulo mayor");
                case "rep_party":
                    return CrimsonLoc.Pick("Plus d'etudiantes sur le campus", "More students spawn on campus", "Mas estudiantes en el campus");
                case "rep_lure":
                    return CrimsonLoc.Pick("Les filles marchent doucement vers toi sur toute la map", "Girls across the whole map slowly walk toward you", "Las chicas de todo el mapa caminan hacia ti");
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
                        new UpgradeStatBadge(UpgradeStatKind.Blood, CrimsonLoc.Pick("+11% Sang", "+11% Blood", "+11% Sangre")),
                        new UpgradeStatBadge(UpgradeStatKind.Charm, Application.isMobilePlatform ? "+2 " + MobileAllureLabel : CrimsonLoc.Pick("+2 Charme", "+2 Charm", "+2 Encanto"))
                    };
                    break;
                case "rep_boots":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Speed, CrimsonLoc.Pick("+10% Vit.", "+10% Spd.", "+10% Vel.")),
                        new UpgradeStatBadge(UpgradeStatKind.Aura, "+0.5 Aura")
                    };
                    break;
                case "rep_party":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Spawn, CrimsonLoc.Pick("Apparition +", "Spawn Rate +", "Aparicion +")),
                        new UpgradeStatBadge(UpgradeStatKind.Pack, CrimsonLoc.Pick("+3 Filles", "+3 Girls", "+3 Chicas"))
                    };
                    break;
                case "rep_lure":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Attract, CrimsonLoc.Pick("Attire Filles", "Pulls Girls", "Atrae Chicas")),
                        new UpgradeStatBadge(UpgradeStatKind.Speed, CrimsonLoc.Pick("Toute la Map", "Whole Map", "Todo el Mapa"))
                    };
                    break;
                case "rep_ritual":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Combo, "+10% Combo"),
                        new UpgradeStatBadge(UpgradeStatKind.BloodPassive, CrimsonLoc.Pick("+12% Sang Passif", "+12% Passive Blood", "+12% Sangre Pasiva"))
                    };
                    break;
                case "rep_ward":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Hunter, CrimsonLoc.Pick("-1 Chasseur", "-1 Hunter", "-1 Cazador")),
                        new UpgradeStatBadge(UpgradeStatKind.Wolf, CrimsonLoc.Pick("-23% Loups", "-23% Wolves", "-23% Lobos")),
                        new UpgradeStatBadge(UpgradeStatKind.Dash, CrimsonLoc.Pick("-9% Recharge Dash", "-9% Dash Cooldown", "-9% Recarga Dash"))
                    };
                    break;
                case "rep_tithe":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.BloodPassive, CrimsonLoc.Pick("+3.5%/s Passif", "+3.5%/s Passive", "+3.5%/s Pasiva")),
                        new UpgradeStatBadge(UpgradeStatKind.Pack, CrimsonLoc.Pick("Par Fille", "Per Girl", "Por Chica"))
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

            if (u.Allure > 0)
            {
                list.Add(new UpgradeStatBadge(UpgradeStatKind.Charm, Application.isMobilePlatform ? $"+{u.Allure} {MobileAllureLabel}" : CrimsonLoc.Pick6($"+{u.Allure} Charme", $"+{u.Allure} Charm", $"+{u.Allure} Encanto", $"+{u.Allure} Charme", $"+{u.Allure} Fascino", $"+{u.Allure} Charme")));
            }
            if (u.BloodMult > 1.001)
            {
                list.Add(new UpgradeStatBadge(UpgradeStatKind.Blood, CrimsonLoc.Pick6($"x{u.BloodMult:0.00} Sang", $"x{u.BloodMult:0.00} Blood", $"x{u.BloodMult:0.00} Sangre", $"x{u.BloodMult:0.00} Blut", $"x{u.BloodMult:0.00} Sangue", $"x{u.BloodMult:0.00} Sangue")));
            }
            if (u.AuraBonus > 0.001f)
            {
                string auraStr = Math.Abs(u.AuraBonus * 10f - Mathf.Round(u.AuraBonus * 10f)) < 0.01f
                    ? $"+{u.AuraBonus:0.0}"
                    : $"+{u.AuraBonus:0.00}";
                list.Add(new UpgradeStatBadge(UpgradeStatKind.Aura, auraStr + " Aura"));
            }
            if (u.SpeedBonus > 0.001f)
            {
                int pct = Mathf.RoundToInt(u.SpeedBonus * 100f);
                list.Add(new UpgradeStatBadge(UpgradeStatKind.Speed, CrimsonLoc.Pick6($"+{pct}% Vit.", $"+{pct}% Spd.", $"+{pct}% Vel.", $"+{pct}% Tempo", $"+{pct}% Vel.", $"+{pct}% Vel.")));
            }
            if (u.Id == "wings")
            {
                list.Add(new UpgradeStatBadge(UpgradeStatKind.Dash, CrimsonLoc.Pick("Recharge Dash 1.9s", "Dash Cooldown 1.9s", "Recarga Dash 1.9s")));
            }
            if (u.CharmSpeedBonus > 0.001f)
            {
                int pct = Mathf.RoundToInt(u.CharmSpeedBonus * 100f);
                list.Add(new UpgradeStatBadge(UpgradeStatKind.CharmSpeed, Application.isMobilePlatform ? $"+{pct}% {MobileAttractionSpeed}" : CrimsonLoc.Pick6($"+{pct}% Vit. Charme", $"+{pct}% Charm Spd", $"+{pct}% Vel. Encanto", $"+{pct}% Charme-Tempo", $"+{pct}% Vel. Fascino", $"+{pct}% Vel. Charme")));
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
                        new UpgradeStatBadge(UpgradeStatKind.Blood, CrimsonLoc.Pick("x1.25 Sang", "x1.25 Blood", "x1.25 Sangre")),
                        new UpgradeStatBadge(UpgradeStatKind.BloodPassive, CrimsonLoc.Pick("x1.25 Passif", "x1.25 Passive", "x1.25 Pasiva"))
                    };
                    break;
                case "meta_heritage":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Blood, CrimsonLoc.Pick("Sang Depart x4", "Start Blood x4", "Sangre Inicial x4")),
                        new UpgradeStatBadge(UpgradeStatKind.Charm, Application.isMobilePlatform ? "+3 " + MobileAllureLabel : CrimsonLoc.Pick("+3 Charme", "+3 Charm", "+3 Encanto"))
                    };
                    break;
                case "meta_magnet":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.CharmSpeed, Application.isMobilePlatform ? "+22% " + MobileAttractionSpeed : CrimsonLoc.Pick("+22% Vit. Charme", "+22% Charm Spd", "+22% Vel. Encanto")),
                        new UpgradeStatBadge(UpgradeStatKind.Aura, "+0.5 Aura")
                    };
                    break;
                case "meta_court":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Combo, "+15% Combo"),
                        new UpgradeStatBadge(UpgradeStatKind.Spawn, CrimsonLoc.Pick("+3 Filles", "+3 Girls", "+3 Chicas"))
                    };
                    break;
                case "meta_bloom":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Spawn, CrimsonLoc.Pick("+25% Apparition", "+25% Spawn Rate", "+25% Aparicion")),
                        new UpgradeStatBadge(UpgradeStatKind.Spawn, CrimsonLoc.Pick("+4 Filles max", "+4 Max Girls", "+4 Chicas max"))
                    };
                    break;
                case "meta_cliques":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Spawn, CrimsonLoc.Pick("Groupes 5-10", "Groups 5-10", "Grupos 5-10")),
                        new UpgradeStatBadge(UpgradeStatKind.Pack, CrimsonLoc.Pick("Frequence +", "Frequency +", "Frecuencia +"))
                    };
                    break;
                case "meta_reflex":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Dash, CrimsonLoc.Pick("-11% Recharge Dash", "-11% Dash Cooldown", "-11% Recarga Dash")),
                        new UpgradeStatBadge(UpgradeStatKind.Speed, CrimsonLoc.Pick("Invincible +0.04s", "Invincible +0.04s", "Invencible +0.04s"))
                    };
                    break;
                case "meta_shield":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Speed, CrimsonLoc.Pick("+8% Vit.", "+8% Spd.", "+8% Vel."))
                    };
                    break;
                case "meta_radar":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Aura, CrimsonLoc.Pick("Rayon Map +", "Map Radius +", "Radio Mapa +")),
                        new UpgradeStatBadge(UpgradeStatKind.Hunter, CrimsonLoc.Pick("Niv.4 : Tout voir", "Lv.4: Full Map", "Nv.4: Todo Mapa"))
                    };
                    break;
                case "meta_fov":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Fov, "+7% FOV"),
                        new UpgradeStatBadge(UpgradeStatKind.Fov, CrimsonLoc.Pick6("Max +35% Vue", "Max +35% View", "Max +35% Vista", "Max +35% Sicht", "Max +35% Vista", "Max +35% Visao"))
                    };
                    break;
                case "meta_veil":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Hunter, CrimsonLoc.Pick("-1 Chasseur", "-1 Hunter", "-1 Cazador")),
                        new UpgradeStatBadge(UpgradeStatKind.Wolf, CrimsonLoc.Pick("-29% Loups", "-29% Wolves", "-29% Lobos"))
                    };
                    break;
                case "meta_adrenaline":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Blood, CrimsonLoc.Pick("+25% Sang (Traque)", "+25% Blood (Hunted)", "+25% Sangre (Caza)")),
                        new UpgradeStatBadge(UpgradeStatKind.Roses, CrimsonLoc.Pick("+25% Roses (Traque)", "+25% Roses (Hunted)", "+25% Rosas (Caza)"))
                    };
                    break;
                case "meta_testament":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Roses, CrimsonLoc.Pick("+15% Roses (Autel)", "+15% Roses (Altar)", "+15% Rosas (Altar)")),
                        new UpgradeStatBadge(UpgradeStatKind.Blood, CrimsonLoc.Pick("Ascension", "Ascension", "Ascension"))
                    };
                    break;
                case "meta_chalice":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Roses, CrimsonLoc.Pick("+20% Roses", "+20% Roses", "+20% Rosas"))
                    };
                    break;
                case "meta_super_cd":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.SuperCd, CrimsonLoc.Pick("-6s Recharge", "-6s Cooldown", "-6s Recarga")),
                        new UpgradeStatBadge(UpgradeStatKind.Dash, "1m30 -> 1m00")
                    };
                    break;
                default:
                    res = Array.Empty<UpgradeStatBadge>();
                    break;
            }

            MetaBadgeCache[def.Id] = res;
            return res;
        }

        private static UpgradeStatBadge[] GetPowerEvolutionBadges(PowerEvolutionDef def)
        {
            EnsureBadgeCacheLanguage();
            if (def == null || string.IsNullOrEmpty(def.Id)) return Array.Empty<UpgradeStatBadge>();
            if (PowerEvoBadgeCache.TryGetValue(def.Id, out UpgradeStatBadge[] cached)) return cached;

            UpgradeStatBadge[] res;
            switch (def.Id)
            {
                case "double_dash":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Dash, CrimsonLoc.Pick("Dash x2", "Dash x2", "Dash x2")),
                        new UpgradeStatBadge(UpgradeStatKind.Speed, CrimsonLoc.Pick("2 Charges", "2 Charges", "2 Cargas"))
                    };
                    break;
                case "charm_wave_plus":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Aura, CrimsonLoc.Pick("Portee +50%", "Range +50%", "Alcance +50%")),
                        new UpgradeStatBadge(UpgradeStatKind.CharmSpeed, Application.isMobilePlatform ? "+35% " + MobileAttractionSpeed : CrimsonLoc.Pick("Charme +35%", "Charm +35%", "Encanto +35%"))
                    };
                    break;
                default:
                    res = Array.Empty<UpgradeStatBadge>();
                    break;
            }

            PowerEvoBadgeCache[def.Id] = res;
            return res;
        }

        private static string FormatBadgeCooldown(float seconds)
        {
            int total = Mathf.Max(1, Mathf.RoundToInt(seconds));
            int mins = total / 60;
            int secs = total % 60;
            if (mins > 0) return $"{mins}m{secs:00}";
            return $"{secs}s";
        }

        private static UpgradeStatBadge[] GetSuperPowerBadges(SuperPowerDef def)
        {
            return GetSuperPowerBadges(def, def != null ? def.CooldownSec : 90f);
        }

        private static UpgradeStatBadge[] GetSuperPowerBadges(SuperPowerDef def, float actualCooldownSec)
        {
            EnsureBadgeCacheLanguage();
            if (def == null || string.IsNullOrEmpty(def.Id)) return Array.Empty<UpgradeStatBadge>();
            int cdKey = Mathf.Max(1, Mathf.RoundToInt(actualCooldownSec));
            string cacheKey = $"{def.Id}_{cdKey}";
            if (SuperPowerBadgeCache.TryGetValue(cacheKey, out UpgradeStatBadge[] cached)) return cached;

            string cdStr = FormatBadgeCooldown(actualCooldownSec);
            string cdBadge = CrimsonLoc.Pick6($"Recharge {cdStr}", $"Cooldown {cdStr}", $"Recarga {cdStr}", $"Abklingzeit {cdStr}", $"Ricarica {cdStr}", $"Recarga {cdStr}");

            UpgradeStatBadge[] res;
            switch (def.Id)
            {
                case "super_invis":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Aura, CrimsonLoc.Pick("Duree 5.5s", "Dur. 5.5s", "Dur. 5.5s")),
                        new UpgradeStatBadge(UpgradeStatKind.SuperCd, cdBadge),
                        new UpgradeStatBadge(UpgradeStatKind.Hunter, CrimsonLoc.Pick("Furtif", "Stealth", "Sigilo"))
                    };
                    break;
                case "super_slowmo":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Aura, CrimsonLoc.Pick("Duree 5s", "Dur. 5s", "Dur. 5s")),
                        new UpgradeStatBadge(UpgradeStatKind.Speed, CrimsonLoc.Pick("Monde x0.2", "World x0.2", "Mundo x0.2")),
                        new UpgradeStatBadge(UpgradeStatKind.SuperCd, cdBadge)
                    };
                    break;
                case "super_freeze":
                    res = new[]
                    {
                        new UpgradeStatBadge(UpgradeStatKind.Ice, CrimsonLoc.Pick("Gele 5s", "Freeze 5s", "Hielo 5s")),
                        new UpgradeStatBadge(UpgradeStatKind.SuperCd, cdBadge),
                        new UpgradeStatBadge(UpgradeStatKind.Hunter, CrimsonLoc.Pick("Tous Ennemis", "All Enemies", "Todos Enem."))
                    };
                    break;
                default:
                    res = Array.Empty<UpgradeStatBadge>();
                    break;
            }

            SuperPowerBadgeCache[cacheKey] = res;
            return res;
        }
    }
}
