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
        public readonly string HeadAccessoryId;
        public readonly string FaceAccessoryId;
        public readonly string NeckAccessoryId;
        public readonly string EyeColorId;
        public readonly string AuraColorId;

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

            string acc = string.IsNullOrEmpty(accessoryId) ? WardrobeCatalog.DefaultAccessoryId : accessoryId;
            string head = WardrobeCatalog.DefaultAccessoryId;
            string face = WardrobeCatalog.DefaultAccessoryId;
            string neck = WardrobeCatalog.DefaultAccessoryId;
            if (acc != WardrobeCatalog.DefaultAccessoryId)
            {
                WardrobeAccessorySlot slot = WardrobeCatalog.GetSlotForAccessoryId(acc);
                if (slot == WardrobeAccessorySlot.Head) head = acc;
                else if (slot == WardrobeAccessorySlot.Face) face = acc;
                else neck = acc;
            }

            HeadAccessoryId = head;
            FaceAccessoryId = face;
            NeckAccessoryId = neck;
            AccessoryId = acc;
            ShowCrown = head == "royal_crown"
                || (showCrown && head == WardrobeCatalog.DefaultAccessoryId);
            EyeColorId = WardrobeCatalog.DefaultEyeColorId;
            AuraColorId = WardrobeCatalog.DefaultAuraColorId;
        }

        public VampireAppearance(
            string outfitId,
            string hairStyleId,
            string hairColorId,
            bool showCrown,
            string headAccessoryId,
            string faceAccessoryId,
            string neckAccessoryId,
            string eyeColorId,
            string auraColorId)
        {
            OutfitId = string.IsNullOrEmpty(outfitId) ? WardrobeCatalog.DefaultOutfitId : outfitId;
            HairStyleId = string.IsNullOrEmpty(hairStyleId) ? WardrobeCatalog.DefaultHairStyleId : hairStyleId;
            HairColorId = string.IsNullOrEmpty(hairColorId) ? WardrobeCatalog.DefaultHairColorId : hairColorId;
            HeadAccessoryId = string.IsNullOrEmpty(headAccessoryId) ? WardrobeCatalog.DefaultAccessoryId : headAccessoryId;
            FaceAccessoryId = string.IsNullOrEmpty(faceAccessoryId) ? WardrobeCatalog.DefaultAccessoryId : faceAccessoryId;
            NeckAccessoryId = string.IsNullOrEmpty(neckAccessoryId) ? WardrobeCatalog.DefaultAccessoryId : neckAccessoryId;
            EyeColorId = string.IsNullOrEmpty(eyeColorId) ? WardrobeCatalog.DefaultEyeColorId : eyeColorId;
            AuraColorId = string.IsNullOrEmpty(auraColorId) ? WardrobeCatalog.DefaultAuraColorId : auraColorId;
            AccessoryId = WardrobeCatalog.ResolvePrimaryLegacyAccessoryId(HeadAccessoryId, FaceAccessoryId, NeckAccessoryId);
            ShowCrown = HeadAccessoryId == "royal_crown"
                || (showCrown && HeadAccessoryId == WardrobeCatalog.DefaultAccessoryId);
        }

        public static VampireAppearance Default => new VampireAppearance(
            WardrobeCatalog.DefaultOutfitId,
            WardrobeCatalog.DefaultHairStyleId,
            WardrobeCatalog.DefaultHairColorId,
            true,
            WardrobeCatalog.DefaultAccessoryId,
            WardrobeCatalog.DefaultAccessoryId,
            WardrobeCatalog.DefaultAccessoryId,
            WardrobeCatalog.DefaultEyeColorId,
            WardrobeCatalog.DefaultAuraColorId);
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
        public string DescFr;
        public string DescEn;
        public string DescEs;
        public WardrobeAccessorySlot Slot;
        public WardrobeUnlockKind UnlockKind;
        public double RequiredLifetimeBlood;
        public bool IsHeadwear;

        public string GetName() => CrimsonLoc.Pick(NameFr, NameEn, NameEs);
        public string GetDesc() => CrimsonLoc.Pick(DescFr, DescEn, DescEs);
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
    /// - Accessories across 3 slots (Head, Face, Neck)
    /// - Hairstyles (5 cuts) & Hair colors (8 circular color swatches)
    /// - Eye colors (7) & Aura colors (6) in WardrobeCatalog.Extras.cs
    /// - Dash forms (2) in WardrobeCatalog.DashStyles.cs
    /// </summary>
    public static partial class WardrobeCatalog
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
                DescEs = "Traje verde esmeralda oscuro completo con lazo rojo en el cuello.",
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
                DescEs = "Traje morado oscuro completo con lazo rojo en el cuello.",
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
                DescFr = "Aucun accessoire sur cet emplacement.",
                DescEn = "No accessory equipped in this slot.",
                DescEs = "Ningun accesorio equipado en esta ranura.",
                Slot = WardrobeAccessorySlot.Head,
                UnlockKind = WardrobeUnlockKind.LifetimeBlood,
                RequiredLifetimeBlood = 0,
                IsHeadwear = false
            },
            // --- COU (Neck) ---
            new WardrobeAccessoryDef
            {
                Id = "bat_necklace",
                NameFr = "Collier Bat",
                NameEn = "Bat Choker",
                NameEs = "Collar Murc.",
                DescFr = "Pendentif chauve-souris en argent noirci au cou.",
                DescEn = "Blackened silver bat pendant clasped at the neck.",
                DescEs = "Colgante de murcielago en plata ennegrecida.",
                Slot = WardrobeAccessorySlot.Neck,
                UnlockKind = WardrobeUnlockKind.LifetimeBlood,
                RequiredLifetimeBlood = 0,
                IsHeadwear = false
            },
            new WardrobeAccessoryDef
            {
                Id = "crimson_scarf",
                NameFr = "Foulard Cramoisi",
                NameEn = "Crimson Scarf",
                NameEs = "Bufanda Carmesi",
                DescFr = "Etole de soie pourpre flottant dans la brise nocturne.",
                DescEn = "Crimson silk scarf drifting in the night breeze.",
                DescEs = "Bufanda de seda carmesi agitada por la brisa nocturna.",
                Slot = WardrobeAccessorySlot.Neck,
                UnlockKind = WardrobeUnlockKind.LifetimeBlood,
                RequiredLifetimeBlood = 2500,
                IsHeadwear = false
            },
            new WardrobeAccessoryDef
            {
                Id = "black_rose_brooch",
                NameFr = "Broche Rose Noire",
                NameEn = "Black Rose Brooch",
                NameEs = "Broche Rosa Negra",
                DescFr = "Rose d'obsidienne sertie d'un eclat rubis au col.",
                DescEn = "Obsidian rose clasped at the collar with a ruby glint.",
                DescEs = "Rosa de obsidiana con destello rubi en el cuello.",
                Slot = WardrobeAccessorySlot.Neck,
                UnlockKind = WardrobeUnlockKind.LifetimeBlood,
                RequiredLifetimeBlood = 18000,
                IsHeadwear = false
            },
            // --- VISAGE (Face) ---
            new WardrobeAccessoryDef
            {
                Id = "gothic_glasses",
                NameFr = "Lunettes",
                NameEn = "Goth Glasses",
                NameEs = "Lentes Got.",
                DescFr = "Monture ronde fumee d'erudit du campus maudit.",
                DescEn = "Round tinted frames of the cursed campus scholar.",
                DescEs = "Lentes redondos oscuros del erudito nocturno.",
                Slot = WardrobeAccessorySlot.Face,
                UnlockKind = WardrobeUnlockKind.LifetimeBlood,
                RequiredLifetimeBlood = 1200,
                IsHeadwear = false
            },
            new WardrobeAccessoryDef
            {
                Id = "gold_monocle",
                NameFr = "Monocle d'Or",
                NameEn = "Gold Monocle",
                NameEs = "Monoculo de Oro",
                DescFr = "Verre fin cercle d'or avec chainette aristocratique.",
                DescEn = "Gold-rimmed monocle with a fine aristocratic chain.",
                DescEs = "Monoculo dorado con fina cadena aristocratica.",
                Slot = WardrobeAccessorySlot.Face,
                UnlockKind = WardrobeUnlockKind.LifetimeBlood,
                RequiredLifetimeBlood = 6000,
                IsHeadwear = false
            },
            new WardrobeAccessoryDef
            {
                Id = "masquerade_mask",
                NameFr = "Masque de Bal",
                NameEn = "Masquerade Mask",
                NameEs = "Mascara de Baile",
                DescFr = "Loup de velours brode des bals secrets du chateau.",
                DescEn = "Embroidered velvet half-mask from castle masquerades.",
                DescEs = "Antifaz de terciopelo bordado de los bailes secretos.",
                Slot = WardrobeAccessorySlot.Face,
                UnlockKind = WardrobeUnlockKind.LifetimeBlood,
                RequiredLifetimeBlood = 35000,
                IsHeadwear = false
            },
            // --- TETE (Head) ---
            new WardrobeAccessoryDef
            {
                Id = "top_hat",
                NameFr = "Haut-de-Forme",
                NameEn = "Top Hat",
                NameEs = "Somb. Copa",
                DescFr = "Chapeau cylindrique en feutre noir et ruban sang.",
                DescEn = "Tall black felt top hat wrapped in a blood ribbon.",
                DescEs = "Sombrero de copa en fieltro negro con cinta roja.",
                Slot = WardrobeAccessorySlot.Head,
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
                DescFr = "Chapeau pointu a large bord des nuits de sabbat.",
                DescEn = "Wide-brimmed pointed hat from midnight sabbaths.",
                DescEs = "Sombrero puntiagudo de ala ancha de los aquelarres.",
                Slot = WardrobeAccessorySlot.Head,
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
                DescFr = "Chapeau de mousquetaire orne d'une longue plume carmin.",
                DescEn = "Cavalier hat crowned with a sweeping crimson plume.",
                DescEs = "Sombrero de caballero con larga pluma carmesi.",
                Slot = WardrobeAccessorySlot.Head,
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
                DescFr = "Couronne d'or et de rubis du souverain des vampires.",
                DescEn = "Gold and ruby crown of the sovereign Vampire King.",
                DescEs = "Corona de oro y rubies del soberano Rey Vampiro.",
                Slot = WardrobeAccessorySlot.Head,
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
                    return CrimsonLoc.Pick("Ruelles (Game+)", "Alleys (Game+)", "Callejones (Game+)");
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
            return CrimsonLoc.Pick6(
                $"{GameCatalog.FormatNumber(bloodRequired)} Sang",
                $"{GameCatalog.FormatNumber(bloodRequired)} Blood",
                $"{GameCatalog.FormatNumber(bloodRequired)} Sangre",
                $"{GameCatalog.FormatNumber(bloodRequired)} Blut",
                $"{GameCatalog.FormatNumber(bloodRequired)} Sangue",
                $"{GameCatalog.FormatNumber(bloodRequired)} Sangue");
        }

        public static string FormatBloodRequirement(double bloodRequired)
        {
            return CrimsonLoc.Pick6(
                $"{GameCatalog.FormatNumber(bloodRequired)} Sang total",
                $"{GameCatalog.FormatNumber(bloodRequired)} Total Blood",
                $"{GameCatalog.FormatNumber(bloodRequired)} Sangre total",
                $"{GameCatalog.FormatNumber(bloodRequired)} Blut gesamt",
                $"{GameCatalog.FormatNumber(bloodRequired)} Sangue totale",
                $"{GameCatalog.FormatNumber(bloodRequired)} Sangue total");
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
            for (int i = 0; i < EyeColors.Length; i++)
                if (IsEyeColorUnlocked(state, EyeColors[i])) count++;
            for (int i = 0; i < AuraColors.Length; i++)
                if (IsAuraColorUnlocked(state, AuraColors[i])) count++;
            return count + CountUnlockedDashStyles(state);
        }

        public static int CountTotalItems() =>
            Outfits.Length + Accessories.Length + HairStyles.Length + HairColors.Length + EyeColors.Length + AuraColors.Length + DashStyles.Length;

        public static VampireAppearance BuildAppearance(SaveState state)
        {
            if (state == null) return VampireAppearance.Default;
            WardrobeOutfitDef outfit = FindOutfit(state.wardrobeOutfitId);
            if (!IsOutfitUnlocked(state, outfit))
                outfit = Outfits[0];

            string rawHead = state.wardrobeHeadAccessoryId;
            string rawFace = state.wardrobeFaceAccessoryId;
            string rawNeck = state.wardrobeNeckAccessoryId;
            if (string.IsNullOrEmpty(rawHead) && string.IsNullOrEmpty(rawFace) && string.IsNullOrEmpty(rawNeck))
            {
                string legacy = state.wardrobeAccessoryId;
                if (string.IsNullOrEmpty(legacy) && state.vampireKingUnlocked && state.wardrobeShowCrown)
                    legacy = "royal_crown";
                if (!string.IsNullOrEmpty(legacy) && legacy != DefaultAccessoryId)
                {
                    WardrobeAccessoryDef legacyDef = FindAccessory(legacy);
                    if (legacyDef.Id != DefaultAccessoryId)
                    {
                        if (legacyDef.Slot == WardrobeAccessorySlot.Head) rawHead = legacyDef.Id;
                        else if (legacyDef.Slot == WardrobeAccessorySlot.Face) rawFace = legacyDef.Id;
                        else rawNeck = legacyDef.Id;
                    }
                }
            }

            string headId = ResolveUnlockedAccessoryForSlot(state, rawHead, WardrobeAccessorySlot.Head);
            string faceId = ResolveUnlockedAccessoryForSlot(state, rawFace, WardrobeAccessorySlot.Face);
            string neckId = ResolveUnlockedAccessoryForSlot(state, rawNeck, WardrobeAccessorySlot.Neck);

            WardrobeHairStyleDef hairStyle = FindHairStyle(state.wardrobeHairStyleId);
            if (!IsHairStyleUnlocked(state, hairStyle))
                hairStyle = HairStyles[0];

            WardrobeHairColorDef hairColor = FindHairColor(state.wardrobeHairColorId);
            if (!IsHairColorUnlocked(state, hairColor))
                hairColor = HairColors[0];

            WardrobeEyeColorDef eyeColor = FindEyeColor(state.wardrobeEyeColorId);
            if (!IsEyeColorUnlocked(state, eyeColor))
                eyeColor = EyeColors[0];

            WardrobeAuraColorDef auraColor = FindAuraColor(state.wardrobeAuraColorId);
            if (!IsAuraColorUnlocked(state, auraColor))
                auraColor = AuraColors[0];

            bool showCrown = headId == "royal_crown";
            return new VampireAppearance(
                outfit.Id,
                hairStyle.Id,
                hairColor.Id,
                showCrown,
                headId,
                faceId,
                neckId,
                eyeColor.Id,
                auraColor.Id);
        }
    }
}
