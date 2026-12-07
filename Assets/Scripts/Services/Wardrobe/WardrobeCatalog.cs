using System;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Lightweight immutable appearance descriptor passed to the procedural vampire sprite renderer.
    /// Default values map cleanly to the classic vampire look so existing callers need zero changes.
    /// </summary>
    public readonly struct VampireAppearance
    {
        public readonly string OutfitId;
        public readonly string HairStyleId;
        public readonly string HairColorId;
        public readonly string AccessoryId;
        public readonly bool ShowCrown;

        public VampireAppearance(
            string outfitId,
            string hairStyleId,
            string hairColorId,
            bool showCrown = true,
            string accessoryId = "none")
        {
            OutfitId = string.IsNullOrEmpty(outfitId) ? WardrobeCatalog.DefaultOutfitId : outfitId;
            HairStyleId = string.IsNullOrEmpty(hairStyleId) ? WardrobeCatalog.DefaultHairStyleId : hairStyleId;
            HairColorId = string.IsNullOrEmpty(hairColorId) ? WardrobeCatalog.DefaultHairColorId : hairColorId;
            AccessoryId = string.IsNullOrEmpty(accessoryId) ? WardrobeCatalog.DefaultAccessoryId : accessoryId;
            ShowCrown = showCrown;
        }

        public static VampireAppearance Default => new VampireAppearance(
            WardrobeCatalog.DefaultOutfitId,
            WardrobeCatalog.DefaultHairStyleId,
            WardrobeCatalog.DefaultHairColorId,
            true,
            WardrobeCatalog.DefaultAccessoryId);
    }

    public enum WardrobeUnlockKind
    {
        LifetimeBlood = 0,
        ExtraMapCloister = 1,
        ExtraMapAlleys = 2,
        ExtraMapBallroom = 3,
        VampireKingStory = 4
    }

    public sealed class WardrobeOutfitDef
    {
        public string Id;
        public string NameFr;
        public string NameEn;
        public string NameEs;
        public string DescFr;
        public string DescEn;
        public string DescEs;
        public WardrobeUnlockKind UnlockKind;
        public double RequiredLifetimeBlood;
        public bool IsLegendary;
        public bool ForcesCape;
        public string SwatchPrimaryHex;
        public string SwatchSecondaryHex;
        public string SwatchAccentHex;

        public string GetName() => CrimsonLoc.Pick(NameFr, NameEn, NameEs);
        public string GetDesc() => CrimsonLoc.Pick(DescFr, DescEn, DescEs);
    }

    public sealed class WardrobeAccessoryDef
    {
        public string Id;
        public string NameFr;
        public string NameEn;
        public string NameEs;
        public WardrobeUnlockKind UnlockKind;
        public double RequiredLifetimeBlood;
        public bool IsHeadwear;

        public string GetName() => CrimsonLoc.Pick(NameFr, NameEn, NameEs);
    }

    public sealed class WardrobeHairStyleDef
    {
        public string Id;
        public string NameFr;
        public string NameEn;
        public string NameEs;
        public string DescFr;
        public string DescEn;
        public string DescEs;
        public double RequiredLifetimeBlood;

        public string GetName() => CrimsonLoc.Pick(NameFr, NameEn, NameEs);
        public string GetDesc() => CrimsonLoc.Pick(DescFr, DescEn, DescEs);
    }

    public sealed class WardrobeHairColorDef
    {
        public string Id;
        public string NameFr;
        public string NameEn;
        public string NameEs;
        public double RequiredLifetimeBlood;
        public string DarkHex;
        public string MidHex;
        public string HiHex;
        public string SpecHex;

        public string GetName() => CrimsonLoc.Pick(NameFr, NameEn, NameEs);
    }

    /// <summary>
    /// Complete cosmetic wardrobe catalog:
    /// - Outfits (5 via lifetime blood + 3 NG+ Extra Map legendaries)
    /// - Accessories (Bat necklace, Gothic glasses, Gothic hats, Royal Crown)
    /// - Hairstyles (5 cuts) & Hair colors (8 circular color swatches)
    /// </summary>
    public static class WardrobeCatalog
    {
        public const string DefaultOutfitId = "classic";
        public const string DefaultAccessoryId = "none";
        public const string DefaultHairStyleId = "classic";
        public const string DefaultHairColorId = "midnight";

        public static readonly WardrobeOutfitDef[] Outfits = new WardrobeOutfitDef[]
        {
            new WardrobeOutfitDef
            {
                Id = "classic",
                NameFr = "Nocturne",
                NameEn = "Nocturne",
                NameEs = "Nocturno",
                DescFr = "Manteau d'ombre indigo et cravate cramoisie.",
                DescEn = "Midnight indigo coat with crimson cravat.",
                DescEs = "Abrigo indigo nocturno y corbata carmesi.",
                UnlockKind = WardrobeUnlockKind.LifetimeBlood,
                RequiredLifetimeBlood = 0,
                IsLegendary = false,
                ForcesCape = false,
                SwatchPrimaryHex = "#1f1833",
                SwatchSecondaryHex = "#352a54",
                SwatchAccentHex = "#e11d48"
            },
            new WardrobeOutfitDef
            {
                Id = "campus",
                NameFr = "Uniforme",
                NameEn = "Uniform",
                NameEs = "Uniforme",
                DescFr = "Blazer nocturne bleu marine, ecusson argent et cravate rouge.",
                DescEn = "Dark navy academy blazer, silver crest, crimson tie.",
                DescEs = "Blazer universitario azul noche, escudo plata y corbata roja.",
                UnlockKind = WardrobeUnlockKind.LifetimeBlood,
                RequiredLifetimeBlood = 500,
                IsLegendary = false,
                ForcesCape = false,
                SwatchPrimaryHex = "#172554",
                SwatchSecondaryHex = "#253b7a",
                SwatchAccentHex = "#dc2626"
            },
            new WardrobeOutfitDef
            {
                Id = "crimson_noble",
                NameFr = "Cramoisi",
                NameEn = "Crimson",
                NameEs = "Carmesi",
                DescFr = "Velours bordeaux imperial, revers d'or et jabot creme.",
                DescEn = "Imperial burgundy velvet, gold buttons, cream cravat.",
                DescEs = "Terciopelo burdeos imperial, botones dorados y cuello crema.",
                UnlockKind = WardrobeUnlockKind.LifetimeBlood,
                RequiredLifetimeBlood = 3500,
                IsLegendary = false,
                ForcesCape = false,
                SwatchPrimaryHex = "#5c0f24",
                SwatchSecondaryHex = "#8c1d3b",
                SwatchAccentHex = "#f59e0b"
            },
            new WardrobeOutfitDef
            {
                Id = "ivory_prince",
                NameFr = "Ivoire",
                NameEn = "Ivory",
                NameEs = "Marfil",
                DescFr = "Redingote albatre eclatante, ceinture rubis et bottes d'obsidienne.",
                DescEn = "Alabaster gothic coat, ruby waist sash, obsidian boots.",
                DescEs = "Abrigo gotico marfil, fajin rubi y botas de obsidiana.",
                UnlockKind = WardrobeUnlockKind.LifetimeBlood,
                RequiredLifetimeBlood = 20000,
                IsLegendary = false,
                ForcesCape = false,
                SwatchPrimaryHex = "#e5dfd3",
                SwatchSecondaryHex = "#c7bea9",
                SwatchAccentHex = "#be123c"
            },
            new WardrobeOutfitDef
            {
                Id = "amethyst_goth",
                NameFr = "Amethyste",
                NameEn = "Amethyst",
                NameEs = "Amatista",
                DescFr = "Manteau noir profond double de violet royal et broches d'argent.",
                DescEn = "Obsidian coat with luminous violet trim and silver clasps.",
                DescEs = "Abrigo negro profundo con reflejos violeta y broches de plata.",
                UnlockKind = WardrobeUnlockKind.LifetimeBlood,
                RequiredLifetimeBlood = 100000,
                IsLegendary = false,
                ForcesCape = false,
                SwatchPrimaryHex = "#1a0b2e",
                SwatchSecondaryHex = "#581c87",
                SwatchAccentHex = "#c084fc"
            },
            // --- 3 TRAJES ESPECIALES DE LOS MAPAS EXTRA DEL GAME+ ---
            new WardrobeOutfitDef
            {
                Id = "cloister_sovereign",
                NameFr = "Emeraude",
                NameEn = "Emerald",
                NameEs = "Esmeralda",
                DescFr = "Tenue vert emeraude sombre avec noeud rouge au cou.",
                DescEn = "Full dark emerald suit with a crimson bow at the neck.",
                DescEs = "Traje verde esmeralda oscuro completo con mono rojo en el cuello.",
                UnlockKind = WardrobeUnlockKind.ExtraMapCloister,
                RequiredLifetimeBlood = 0,
                IsLegendary = true,
                ForcesCape = true,
                SwatchPrimaryHex = "#06241b",
                SwatchSecondaryHex = "#0d4a37",
                SwatchAccentHex = "#e11d48"
            },
            new WardrobeOutfitDef
            {
                Id = "black_rose_lord",
                NameFr = "Pourpre",
                NameEn = "Dark Purple",
                NameEs = "Morado Osc.",
                DescFr = "Tenue violet sombre integrale avec noeud rouge au cou.",
                DescEn = "Full dark purple suit with a crimson bow at the neck.",
                DescEs = "Traje morado oscuro completo con mono rojo en el cuello.",
                UnlockKind = WardrobeUnlockKind.ExtraMapAlleys,
                RequiredLifetimeBlood = 0,
                IsLegendary = true,
                ForcesCape = true,
                SwatchPrimaryHex = "#170726",
                SwatchSecondaryHex = "#341259",
                SwatchAccentHex = "#e11d48"
            },
            new WardrobeOutfitDef
            {
                Id = "golden_gothic",
                NameFr = "Or Gemmes",
                NameEn = "Jeweled Gold",
                NameEs = "Dorado Gemas",
                DescFr = "Tenue entierement doree incrustee de pierres precieuses.",
                DescEn = "Full gleaming gold suit encrusted with precious gemstones.",
                DescEs = "Traje completamente dorado con piedras preciosas incrustadas.",
                UnlockKind = WardrobeUnlockKind.ExtraMapBallroom,
                RequiredLifetimeBlood = 0,
                IsLegendary = true,
                ForcesCape = true,
                SwatchPrimaryHex = "#b4690e",
                SwatchSecondaryHex = "#eab308",
                SwatchAccentHex = "#fef08a"
            }
        };

        public static readonly WardrobeAccessoryDef[] Accessories = new WardrobeAccessoryDef[]
        {
            new WardrobeAccessoryDef
            {
                Id = "none",
                NameFr = "Aucun",
                NameEn = "None",
                NameEs = "Ninguno",
                UnlockKind = WardrobeUnlockKind.LifetimeBlood,
                RequiredLifetimeBlood = 0,
                IsHeadwear = false
            },
            new WardrobeAccessoryDef
            {
                Id = "bat_necklace",
                NameFr = "Collier Bat",
                NameEn = "Bat Choker",
                NameEs = "Collar Murc.",
                UnlockKind = WardrobeUnlockKind.LifetimeBlood,
                RequiredLifetimeBlood = 0,
                IsHeadwear = false
            },
            new WardrobeAccessoryDef
            {
                Id = "gothic_glasses",
                NameFr = "Lunettes",
                NameEn = "Goth Glasses",
                NameEs = "Lentes Got.",
                UnlockKind = WardrobeUnlockKind.LifetimeBlood,
                RequiredLifetimeBlood = 1200,
                IsHeadwear = false
            },
            new WardrobeAccessoryDef
            {
                Id = "top_hat",
                NameFr = "Haut-de-Forme",
                NameEn = "Top Hat",
                NameEs = "Somb. Copa",
                UnlockKind = WardrobeUnlockKind.LifetimeBlood,
                RequiredLifetimeBlood = 5000,
                IsHeadwear = true
            },
            new WardrobeAccessoryDef
            {
                Id = "witch_hat",
                NameFr = "Chapeau Pointu",
                NameEn = "Witch Hat",
                NameEs = "Somb. Gotico",
                UnlockKind = WardrobeUnlockKind.LifetimeBlood,
                RequiredLifetimeBlood = 25000,
                IsHeadwear = true
            },
            new WardrobeAccessoryDef
            {
                Id = "plumed_hat",
                NameFr = "Chapeau Plume",
                NameEn = "Plumed Hat",
                NameEs = "Somb. Pluma",
                UnlockKind = WardrobeUnlockKind.LifetimeBlood,
                RequiredLifetimeBlood = 80000,
                IsHeadwear = true
            },
            new WardrobeAccessoryDef
            {
                Id = "royal_crown",
                NameFr = "Couronne",
                NameEn = "Royal Crown",
                NameEs = "Corona Real",
                UnlockKind = WardrobeUnlockKind.VampireKingStory,
                RequiredLifetimeBlood = 0,
                IsHeadwear = true
            }
        };

        public static readonly WardrobeHairStyleDef[] HairStyles = new WardrobeHairStyleDef[]
        {
            new WardrobeHairStyleDef
            {
                Id = "classic",
                NameFr = "Aristocrate",
                NameEn = "Classic",
                NameEs = "Clasico",
                DescFr = "Coupe vampirique coiffee vers l'arriere.",
                DescEn = "Classic swept-back vampire crown.",
                DescEs = "Peinado vampirico clasico hacia atras.",
                RequiredLifetimeBlood = 0
            },
            new WardrobeHairStyleDef
            {
                Id = "messy",
                NameFr = "Rebelle",
                NameEn = "Messy",
                NameEs = "Despeinado",
                DescFr = "Meches ebouriffees et frange rebelle.",
                DescEn = "Tousled gothic spikes with diagonal bangs.",
                DescEs = "Mechones rebeldes con flequillo.",
                RequiredLifetimeBlood = 0
            },
            new WardrobeHairStyleDef
            {
                Id = "medium_wavy",
                NameFr = "Mi-Long",
                NameEn = "Wavy",
                NameEs = "Media Melena",
                DescFr = "Boucles mi-longues encadrant le visage.",
                DescEn = "Shoulder-length gothic waves.",
                DescEs = "Ondas de media melena.",
                RequiredLifetimeBlood = 2000
            },
            new WardrobeHairStyleDef
            {
                Id = "long_goth",
                NameFr = "Long Got.",
                NameEn = "Long Goth",
                NameEs = "Melena Larga",
                DescFr = "Longue chevelure noble tombant dans le dos.",
                DescEn = "Cascading gothic locks past the shoulders.",
                DescEs = "Melena larga gotica sobre los hombros.",
                RequiredLifetimeBlood = 15000
            },
            new WardrobeHairStyleDef
            {
                Id = "low_ponytail",
                NameFr = "Queue Basse",
                NameEn = "Ponytail",
                NameEs = "Coleta Baja",
                DescFr = "Coiffure tiree nouee d'un ruban cramoisi.",
                DescEn = "Sleek hair tied with a crimson ribbon.",
                DescEs = "Recogido en coleta baja con lazo.",
                RequiredLifetimeBlood = 60000
            }
        };

        public static readonly WardrobeHairColorDef[] HairColors = new WardrobeHairColorDef[]
        {
            new WardrobeHairColorDef
            {
                Id = "midnight",
                NameFr = "Noir Nuit",
                NameEn = "Midnight",
                NameEs = "Negro Noche",
                RequiredLifetimeBlood = 0,
                DarkHex = "#10071a", MidHex = "#1e1030", HiHex = "#5b21b6", SpecHex = "#c084fc"
            },
            new WardrobeHairColorDef
            {
                Id = "chestnut",
                NameFr = "Chatain",
                NameEn = "Chestnut",
                NameEs = "Castano",
                RequiredLifetimeBlood = 0,
                DarkHex = "#24110b", MidHex = "#4a2417", HiHex = "#7c4028", SpecHex = "#c27d58"
            },
            new WardrobeHairColorDef
            {
                Id = "crimson",
                NameFr = "Rouge Sang",
                NameEn = "Crimson",
                NameEs = "Rojo Sangre",
                RequiredLifetimeBlood = 0,
                DarkHex = "#450615", MidHex = "#880e2b", HiHex = "#d91b42", SpecHex = "#ff7597"
            },
            new WardrobeHairColorDef
            {
                Id = "moon_silver",
                NameFr = "Argent",
                NameEn = "Silver",
                NameEs = "Plata Lunar",
                RequiredLifetimeBlood = 1000,
                DarkHex = "#475569", MidHex = "#94a3b8", HiHex = "#cbd5e1", SpecHex = "#f8fafc"
            },
            new WardrobeHairColorDef
            {
                Id = "snow_white",
                NameFr = "Blanc Neige",
                NameEn = "Snow White",
                NameEs = "Blanco Nieve",
                RequiredLifetimeBlood = 8000,
                DarkHex = "#94a3b8", MidHex = "#dbe4f0", HiHex = "#f1f5f9", SpecHex = "#ffffff"
            },
            new WardrobeHairColorDef
            {
                Id = "ash_blonde",
                NameFr = "Blond",
                NameEn = "Ash Blonde",
                NameEs = "Rubio Ceniza",
                RequiredLifetimeBlood = 35000,
                DarkHex = "#78531b", MidHex = "#c2923d", HiHex = "#ebd07a", SpecHex = "#fef9c3"
            },
            new WardrobeHairColorDef
            {
                Id = "gothic_violet",
                NameFr = "Violet",
                NameEn = "Violet",
                NameEs = "Violeta",
                RequiredLifetimeBlood = 75000,
                DarkHex = "#2e0b4e", MidHex = "#6b21a8", HiHex = "#a855f7", SpecHex = "#e9d5ff"
            },
            new WardrobeHairColorDef
            {
                Id = "abyss_blue",
                NameFr = "Bleu Nuit",
                NameEn = "Night Blue",
                NameEs = "Azul Noche",
                RequiredLifetimeBlood = 200000,
                DarkHex = "#0c1b3b", MidHex = "#1d428a", HiHex = "#3b82f6", SpecHex = "#93c5fd"
            }
        };

        public static WardrobeOutfitDef FindOutfit(string id)
        {
            if (!string.IsNullOrEmpty(id))
            {
                for (int i = 0; i < Outfits.Length; i++)
                    if (Outfits[i].Id == id) return Outfits[i];
            }
            return Outfits[0];
        }

        public static WardrobeAccessoryDef FindAccessory(string id)
        {
            if (!string.IsNullOrEmpty(id))
            {
                for (int i = 0; i < Accessories.Length; i++)
                    if (Accessories[i].Id == id) return Accessories[i];
            }
            return Accessories[0];
        }

        public static WardrobeHairStyleDef FindHairStyle(string id)
        {
            if (!string.IsNullOrEmpty(id))
            {
                for (int i = 0; i < HairStyles.Length; i++)
                    if (HairStyles[i].Id == id) return HairStyles[i];
            }
            return HairStyles[0];
        }

        public static WardrobeHairColorDef FindHairColor(string id)
        {
            if (!string.IsNullOrEmpty(id))
            {
                for (int i = 0; i < HairColors.Length; i++)
                    if (HairColors[i].Id == id) return HairColors[i];
            }
            return HairColors[0];
        }

        public static bool IsOutfitUnlocked(SaveState state, WardrobeOutfitDef def)
        {
            if (def == null) return true;
            if (state == null) return def.UnlockKind == WardrobeUnlockKind.LifetimeBlood && def.RequiredLifetimeBlood <= 0;
            switch (def.UnlockKind)
            {
                case WardrobeUnlockKind.ExtraMapCloister:
                    return state.mapCloisterCompleted;
                case WardrobeUnlockKind.ExtraMapAlleys:
                    return state.mapAlleysCompleted;
                case WardrobeUnlockKind.ExtraMapBallroom:
                    return state.mapBallroomCompleted || state.goldenGothicSuitUnlocked;
                default:
                    return state.lifetimeBlood >= def.RequiredLifetimeBlood;
            }
        }

        public static bool IsAccessoryUnlocked(SaveState state, WardrobeAccessoryDef def)
        {
            if (def == null) return true;
            if (def.UnlockKind == WardrobeUnlockKind.VampireKingStory)
                return state != null && state.vampireKingUnlocked;
            if (def.RequiredLifetimeBlood <= 0) return true;
            return state != null && state.lifetimeBlood >= def.RequiredLifetimeBlood;
        }

        public static bool IsHairStyleUnlocked(SaveState state, WardrobeHairStyleDef def)
        {
            if (def == null) return true;
            if (def.RequiredLifetimeBlood <= 0) return true;
            return state != null && state.lifetimeBlood >= def.RequiredLifetimeBlood;
        }

        public static bool IsHairColorUnlocked(SaveState state, WardrobeHairColorDef def)
        {
            if (def == null) return true;
            if (def.RequiredLifetimeBlood <= 0) return true;
            return state != null && state.lifetimeBlood >= def.RequiredLifetimeBlood;
        }

        public static string GetOutfitLockText(WardrobeOutfitDef def)
        {
            if (def == null) return "";
            switch (def.UnlockKind)
            {
                case WardrobeUnlockKind.ExtraMapCloister:
                    return CrimsonLoc.Pick("Cloitre (Game+)", "Cloister (Game+)", "Claustro (Game+)");
                case WardrobeUnlockKind.ExtraMapAlleys:
                    return CrimsonLoc.Pick("Ruelles (Game+)", "Alleys (Game+)", "Callejuelas (Game+)");
                case WardrobeUnlockKind.ExtraMapBallroom:
                    return CrimsonLoc.Pick("Le Bal (Game+)", "Ballroom (Game+)", "El Baile (Game+)");
                default:
                    return FormatBloodShort(def.RequiredLifetimeBlood);
            }
        }

        public static string GetAccessoryLockText(WardrobeAccessoryDef def)
        {
            if (def == null) return "";
            if (def.UnlockKind == WardrobeUnlockKind.VampireKingStory)
                return CrimsonLoc.Pick("Roi Vampire", "Vampire King", "Rey Vampiro");
            return FormatBloodShort(def.RequiredLifetimeBlood);
        }

        public static string FormatBloodShort(double bloodRequired)
        {
            return CrimsonLoc.Pick(
                $"{GameCatalog.FormatNumber(bloodRequired)} Sang",
                $"{GameCatalog.FormatNumber(bloodRequired)} Blood",
                $"{GameCatalog.FormatNumber(bloodRequired)} Sangre");
        }

        public static string FormatBloodRequirement(double bloodRequired)
        {
            return CrimsonLoc.Pick(
                $"{GameCatalog.FormatNumber(bloodRequired)} Sang total",
                $"{GameCatalog.FormatNumber(bloodRequired)} Total Blood",
                $"{GameCatalog.FormatNumber(bloodRequired)} Sangre total");
        }

        public static int CountUnlockedTotal(SaveState state)
        {
            int count = 0;
            for (int i = 0; i < Outfits.Length; i++)
                if (IsOutfitUnlocked(state, Outfits[i])) count++;
            for (int i = 0; i < Accessories.Length; i++)
                if (IsAccessoryUnlocked(state, Accessories[i])) count++;
            for (int i = 0; i < HairStyles.Length; i++)
                if (IsHairStyleUnlocked(state, HairStyles[i])) count++;
            for (int i = 0; i < HairColors.Length; i++)
                if (IsHairColorUnlocked(state, HairColors[i])) count++;
            return count;
        }

        public static int CountTotalItems() => Outfits.Length + Accessories.Length + HairStyles.Length + HairColors.Length;

        public static VampireAppearance BuildAppearance(SaveState state)
        {
            if (state == null) return VampireAppearance.Default;
            WardrobeOutfitDef outfit = FindOutfit(state.wardrobeOutfitId);
            if (!IsOutfitUnlocked(state, outfit))
                outfit = Outfits[0];

            WardrobeAccessoryDef acc = FindAccessory(state.wardrobeAccessoryId);
            if (!IsAccessoryUnlocked(state, acc))
                acc = Accessories[0];

            WardrobeHairStyleDef hairStyle = FindHairStyle(state.wardrobeHairStyleId);
            if (!IsHairStyleUnlocked(state, hairStyle))
                hairStyle = HairStyles[0];

            WardrobeHairColorDef hairColor = FindHairColor(state.wardrobeHairColorId);
            if (!IsHairColorUnlocked(state, hairColor))
                hairColor = HairColors[0];

            bool showCrown = acc.Id == "royal_crown"
                || (!acc.IsHeadwear && state.vampireKingUnlocked && state.wardrobeShowCrown && string.IsNullOrEmpty(state.wardrobeAccessoryId));
            return new VampireAppearance(outfit.Id, hairStyle.Id, hairColor.Id, showCrown, acc.Id);
        }
    }
}
