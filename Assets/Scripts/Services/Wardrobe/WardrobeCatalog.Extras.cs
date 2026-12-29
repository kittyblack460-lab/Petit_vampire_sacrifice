using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public enum WardrobeAccessorySlot
    {
        Head = 0,
        Face = 1,
        Neck = 2
    }

    public sealed class WardrobeEyeColorDef
    {
        public string Id;
        public string NameFr;
        public string NameEn;
        public string NameEs;
        public string DescFr;
        public string DescEn;
        public string DescEs;
        public double RequiredLifetimeBlood;
        public string DarkHex;
        public string MidHex;
        public string HiHex;

        public string GetName() => CrimsonLoc.Pick(NameFr, NameEn, NameEs);
        public string GetDesc() => CrimsonLoc.Pick(DescFr, DescEn, DescEs);
    }

    public sealed class WardrobeAuraColorDef
    {
        public string Id;
        public string NameFr;
        public string NameEn;
        public string NameEs;
        public string DescFr;
        public string DescEn;
        public string DescEs;
        public double RequiredLifetimeBlood;
        public string PrimaryHex;
        public string SecondaryHex;

        public string GetName() => CrimsonLoc.Pick(NameFr, NameEn, NameEs);
        public string GetDesc() => CrimsonLoc.Pick(DescFr, DescEn, DescEs);
    }

    [Serializable]
    public class WardrobePresetSlot
    {
        public bool hasData;
        public string outfitId = "";
        public string headAccessoryId = "none";
        public string faceAccessoryId = "none";
        public string neckAccessoryId = "none";
        public string hairStyleId = "classic";
        public string hairColorId = "midnight";
        public string eyeColorId = "default";
        public string auraColorId = "default";
        public string dashStyleId = ""; // vide = favori d'avant les styles de Dash
        public string rebirthId = ""; // vide = favori d'avant les reveils
    }

    /// <summary>
    /// Extended wardrobe catalog: vampiric eye colors, gothic aura colors, multi-slot
    /// accessory helpers, progress/objective formatters, and exact per-item unseen tracking.
    /// </summary>
    public static partial class WardrobeCatalog
    {
        public const string DefaultEyeColorId = "default";
        public const string DefaultAuraColorId = "default";

        private static WardrobeAccessoryDef[] _cachedHeadAccessories;
        private static WardrobeAccessoryDef[] _cachedFaceAccessories;
        private static WardrobeAccessoryDef[] _cachedNeckAccessories;

        public static readonly WardrobeEyeColorDef[] EyeColors = new WardrobeEyeColorDef[]
        {
            new WardrobeEyeColorDef
            {
                Id = "default",
                NameFr = "Rubis Classique",
                NameEn = "Classic Ruby",
                NameEs = "Rubi Clasico",
                DescFr = "Regard rubis ancestral de la lignee nocturne.",
                DescEn = "Ancestral ruby gaze of the nocturnal bloodline.",
                DescEs = "Mirada rubi ancestral del linaje nocturno.",
                RequiredLifetimeBlood = 0,
                DarkHex = "#881337",
                MidHex = "#e11d48",
                HiHex = "#ff4d7d"
            },
            new WardrobeEyeColorDef
            {
                Id = "crimson_vivid",
                NameFr = "Sang Vif",
                NameEn = "Vivid Blood",
                NameEs = "Sangre Viva",
                DescFr = "Iris ecarlate incandescent avide de la chasse.",
                DescEn = "Incandescent scarlet iris hungry for the hunt.",
                DescEs = "Iris escarlata incandescente sediento de caza.",
                RequiredLifetimeBlood = 0,
                DarkHex = "#7f1d1d",
                MidHex = "#ef1d42",
                HiHex = "#ff758f"
            },
            new WardrobeEyeColorDef
            {
                Id = "solar_gold",
                NameFr = "Or Solaire",
                NameEn = "Solar Gold",
                NameEs = "Oro Solar",
                DescFr = "Lueur doree magnetique heritee des anciens rois.",
                DescEn = "Magnetic golden glow inherited from ancient kings.",
                DescEs = "Resplandor dorado magnetico de los antiguos reyes.",
                RequiredLifetimeBlood = 800,
                DarkHex = "#92400e",
                MidHex = "#f59e0b",
                HiHex = "#fef08a"
            },
            new WardrobeEyeColorDef
            {
                Id = "amethyst",
                NameFr = "Amethyste",
                NameEn = "Amethyst",
                NameEs = "Amatista",
                DescFr = "Prunelles violettes chargees de fascination arcanique.",
                DescEn = "Violet eyes steeped in arcane fascination.",
                DescEs = "Ojos violetas cargados de fascinacion arcana.",
                RequiredLifetimeBlood = 4000,
                DarkHex = "#581c87",
                MidHex = "#a855f7",
                HiHex = "#e9d5ff"
            },
            new WardrobeEyeColorDef
            {
                Id = "emerald",
                NameFr = "Emeraude",
                NameEn = "Emerald",
                NameEs = "Esmeralda",
                DescFr = "Eclat vert veneneux percant la brume du cloitre.",
                DescEn = "Venomous emerald sheen piercing the cloister mist.",
                DescEs = "Destello verde venenoso que atraviesa la niebla.",
                RequiredLifetimeBlood = 15000,
                DarkHex = "#065f46",
                MidHex = "#10b981",
                HiHex = "#a7f3d0"
            },
            new WardrobeEyeColorDef
            {
                Id = "lunar_ice",
                NameFr = "Glace Lunaire",
                NameEn = "Lunar Ice",
                NameEs = "Hielo Lunar",
                DescFr = "Regard glacial bleute par la pleine lune d'hiver.",
                DescEn = "Frosty gaze chilled by the winter full moon.",
                DescEs = "Mirada glacial enfriada por la luna llena invernal.",
                RequiredLifetimeBlood = 45000,
                DarkHex = "#1e3a8a",
                MidHex = "#38bdf8",
                HiHex = "#e0f2fe"
            },
            new WardrobeEyeColorDef
            {
                Id = "phantom_white",
                NameFr = "Spectre Blanc",
                NameEn = "Phantom White",
                NameEs = "Espectro Blanco",
                DescFr = "Yeux spectraux d'un blanc pur qui figent les mortels.",
                DescEn = "Pure spectral white eyes that freeze mortals in place.",
                DescEs = "Ojos espectrales blancos que paralizan a los mortales.",
                RequiredLifetimeBlood = 120000,
                DarkHex = "#64748b",
                MidHex = "#e2e8f0",
                HiHex = "#ffffff"
            }
        };

        public static readonly WardrobeAuraColorDef[] AuraColors = new WardrobeAuraColorDef[]
        {
            new WardrobeAuraColorDef
            {
                Id = "default",
                NameFr = "Classique",
                NameEn = "Classic",
                NameEs = "Clasica",
                DescFr = "Halo cramoisi et violet typique du jeune vampire.",
                DescEn = "Signature crimson and violet halo of the young vampire.",
                DescEs = "Halo carmesi y violeta clasico del joven vampiro.",
                RequiredLifetimeBlood = 0,
                PrimaryHex = "#e11d48",
                SecondaryHex = "#a855f7"
            },
            new WardrobeAuraColorDef
            {
                Id = "royal_crimson",
                NameFr = "Cramoisi Royal",
                NameEn = "Royal Crimson",
                NameEs = "Carmesi Real",
                DescFr = "Vapeurs de sang profondes dignes de la haute noblesse.",
                DescEn = "Deep blood-red vapors worthy of high nobility.",
                DescEs = "Vapores rojo sangre dignos de la alta nobleza.",
                RequiredLifetimeBlood = 0,
                PrimaryHex = "#f43f5e",
                SecondaryHex = "#9f1239"
            },
            new WardrobeAuraColorDef
            {
                Id = "amethyst_mist",
                NameFr = "Brume Amethyste",
                NameEn = "Amethyst Mist",
                NameEs = "Bruma Amatista",
                DescFr = "Volutes violettes hypnotiques flottant autour de vos pas.",
                DescEn = "Hypnotic violet wisps drifting around every step.",
                DescEs = "Volutas violetas hipnoticas que flotan a tu paso.",
                RequiredLifetimeBlood = 1500,
                PrimaryHex = "#c084fc",
                SecondaryHex = "#6b21a8"
            },
            new WardrobeAuraColorDef
            {
                Id = "moonlight",
                NameFr = "Clair de Lune",
                NameEn = "Moonlight",
                NameEs = "Luz de Luna",
                DescFr = "Reflets argentes et azures invoques sous la lune.",
                DescEn = "Silver and azure reflections summoned under moonlight.",
                DescEs = "Reflejos plateados y celestes invocados bajo la luna.",
                RequiredLifetimeBlood = 10000,
                PrimaryHex = "#7dd3fc",
                SecondaryHex = "#818cf8"
            },
            new WardrobeAuraColorDef
            {
                Id = "emerald_spell",
                NameFr = "Sort Emeraude",
                NameEn = "Emerald Spell",
                NameEs = "Hechizo Esmeralda",
                DescFr = "Flammes d'emeraude occultes pulsees par un rituel ancien.",
                DescEn = "Occult emerald flames pulsing with an ancient ritual.",
                DescEs = "Llamas esmeralda ocultas de un antiguo ritual.",
                RequiredLifetimeBlood = 30000,
                PrimaryHex = "#34d399",
                SecondaryHex = "#047857"
            },
            new WardrobeAuraColorDef
            {
                Id = "eternal_gold",
                NameFr = "Or Eternel",
                NameEn = "Eternal Gold",
                NameEs = "Oro Eterno",
                DescFr = "Rayonnement d'or immortel reserve aux souverains de la nuit.",
                DescEn = "Immortal golden radiance reserved for sovereigns of the night.",
                DescEs = "Resplandor dorado inmortal de los soberanos de la noche.",
                RequiredLifetimeBlood = 90000,
                PrimaryHex = "#fbbf24",
                SecondaryHex = "#f59e0b"
            }
        };

        public static WardrobeEyeColorDef FindEyeColor(string id)
        {
            if (!string.IsNullOrEmpty(id))
            {
                for (int i = 0; i < EyeColors.Length; i++)
                    if (EyeColors[i].Id == id) return EyeColors[i];
            }
            return EyeColors[0];
        }

        public static WardrobeAuraColorDef FindAuraColor(string id)
        {
            if (!string.IsNullOrEmpty(id))
            {
                for (int i = 0; i < AuraColors.Length; i++)
                    if (AuraColors[i].Id == id) return AuraColors[i];
            }
            return AuraColors[0];
        }

        public static bool IsEyeColorUnlocked(SaveState state, WardrobeEyeColorDef def)
        {
            if (def == null) return true;
            if (def.RequiredLifetimeBlood <= 0) return true;
            return state != null && state.lifetimeBlood >= def.RequiredLifetimeBlood;
        }

        public static bool IsAuraColorUnlocked(SaveState state, WardrobeAuraColorDef def)
        {
            if (def == null) return true;
            if (def.RequiredLifetimeBlood <= 0) return true;
            return state != null && state.lifetimeBlood >= def.RequiredLifetimeBlood;
        }

        public static WardrobeAccessoryDef[] GetAccessoriesForSlot(WardrobeAccessorySlot slot)
        {
            switch (slot)
            {
                case WardrobeAccessorySlot.Head:
                    if (_cachedHeadAccessories == null)
                        _cachedHeadAccessories = BuildAccessorySlotArray(WardrobeAccessorySlot.Head);
                    return _cachedHeadAccessories;
                case WardrobeAccessorySlot.Face:
                    if (_cachedFaceAccessories == null)
                        _cachedFaceAccessories = BuildAccessorySlotArray(WardrobeAccessorySlot.Face);
                    return _cachedFaceAccessories;
                case WardrobeAccessorySlot.Neck:
                    if (_cachedNeckAccessories == null)
                        _cachedNeckAccessories = BuildAccessorySlotArray(WardrobeAccessorySlot.Neck);
                    return _cachedNeckAccessories;
                default:
                    if (_cachedHeadAccessories == null)
                        _cachedHeadAccessories = BuildAccessorySlotArray(WardrobeAccessorySlot.Head);
                    return _cachedHeadAccessories;
            }
        }

        private static WardrobeAccessoryDef[] BuildAccessorySlotArray(WardrobeAccessorySlot slot)
        {
            int count = 1; // index 0 is always "none"
            for (int i = 0; i < Accessories.Length; i++)
            {
                if (Accessories[i].Id != DefaultAccessoryId && Accessories[i].Slot == slot)
                    count++;
            }
            WardrobeAccessoryDef[] result = new WardrobeAccessoryDef[count];
            result[0] = Accessories[0];
            int idx = 1;
            for (int i = 0; i < Accessories.Length; i++)
            {
                if (Accessories[i].Id != DefaultAccessoryId && Accessories[i].Slot == slot)
                    result[idx++] = Accessories[i];
            }
            return result;
        }

        public static string GetSlotLabel(WardrobeAccessorySlot slot)
        {
            switch (slot)
            {
                case WardrobeAccessorySlot.Head:
                    return CrimsonLoc.Pick("TETE", "HEAD", "CABEZA");
                case WardrobeAccessorySlot.Face:
                    return CrimsonLoc.Pick("VISAGE", "FACE", "ROSTRO");
                case WardrobeAccessorySlot.Neck:
                    return CrimsonLoc.Pick("COU", "NECK", "CUELLO");
                default:
                    return CrimsonLoc.Pick("TETE", "HEAD", "CABEZA");
            }
        }

        public static WardrobeAccessorySlot GetSlotForAccessoryId(string accessoryId)
        {
            WardrobeAccessoryDef def = FindAccessory(accessoryId);
            return def != null ? def.Slot : WardrobeAccessorySlot.Head;
        }

        public static string GetEquippedAccessoryForSlot(SaveState state, WardrobeAccessorySlot slot)
        {
            if (state == null) return DefaultAccessoryId;
            string raw;
            switch (slot)
            {
                case WardrobeAccessorySlot.Head:
                    raw = state.wardrobeHeadAccessoryId;
                    break;
                case WardrobeAccessorySlot.Face:
                    raw = state.wardrobeFaceAccessoryId;
                    break;
                case WardrobeAccessorySlot.Neck:
                    raw = state.wardrobeNeckAccessoryId;
                    break;
                default:
                    raw = state.wardrobeHeadAccessoryId;
                    break;
            }
            return string.IsNullOrEmpty(raw) ? DefaultAccessoryId : raw;
        }

        public static void SetEquippedAccessoryForSlot(SaveState state, WardrobeAccessorySlot slot, string id)
        {
            if (state == null) return;
            string resolved = ResolveUnlockedAccessoryForSlot(state, id, slot);
            switch (slot)
            {
                case WardrobeAccessorySlot.Head:
                    state.wardrobeHeadAccessoryId = resolved;
                    break;
                case WardrobeAccessorySlot.Face:
                    state.wardrobeFaceAccessoryId = resolved;
                    break;
                case WardrobeAccessorySlot.Neck:
                    state.wardrobeNeckAccessoryId = resolved;
                    break;
            }
            state.wardrobeShowCrown = state.wardrobeHeadAccessoryId == "royal_crown";
            state.wardrobeAccessoryId = ResolvePrimaryLegacyAccessoryId(
                state.wardrobeHeadAccessoryId,
                state.wardrobeFaceAccessoryId,
                state.wardrobeNeckAccessoryId);
        }

        public static string ResolveUnlockedAccessoryForSlot(SaveState state, string id, WardrobeAccessorySlot slot)
        {
            if (string.IsNullOrEmpty(id) || id == DefaultAccessoryId)
                return DefaultAccessoryId;
            WardrobeAccessoryDef def = FindAccessory(id);
            if (def == null || def.Id == DefaultAccessoryId || def.Slot != slot)
                return DefaultAccessoryId;
            if (!IsAccessoryUnlocked(state, def))
                return DefaultAccessoryId;
            return def.Id;
        }

        public static string ResolvePrimaryLegacyAccessoryId(string headId, string faceId, string neckId)
        {
            if (!string.IsNullOrEmpty(headId) && headId != DefaultAccessoryId) return headId;
            if (!string.IsNullOrEmpty(faceId) && faceId != DefaultAccessoryId) return faceId;
            if (!string.IsNullOrEmpty(neckId) && neckId != DefaultAccessoryId) return neckId;
            return DefaultAccessoryId;
        }

        public static float GetBloodProgress01(SaveState state, double requiredBlood)
        {
            if (requiredBlood <= 0.0) return 1f;
            if (state == null || state.lifetimeBlood <= 0.0 || double.IsNaN(state.lifetimeBlood)) return 0f;
            double ratio = state.lifetimeBlood / requiredBlood;
            if (double.IsNaN(ratio) || ratio <= 0.0) return 0f;
            if (ratio >= 1.0) return 1f;
            return (float)ratio;
        }

        public static string GetUnlockObjectiveDesc(SaveState state, WardrobeUnlockKind kind, double requiredBlood)
        {
            switch (kind)
            {
                case WardrobeUnlockKind.ExtraMapCloister:
                    return CrimsonLoc.Pick(
                        "Terminez la carte Cloitre en Game+",
                        "Complete the Cloister map in Game+",
                        "Completa el mapa Claustro en Game+");
                case WardrobeUnlockKind.ExtraMapAlleys:
                    return CrimsonLoc.Pick(
                        "Terminez la carte Ruelles en Game+",
                        "Complete the Alleys map in Game+",
                        "Completa el mapa Callejones en Game+");
                case WardrobeUnlockKind.ExtraMapBallroom:
                    return CrimsonLoc.Pick(
                        "Terminez le Bal des Ruines en Game+",
                        "Complete the Ballroom of Ruins in Game+",
                        "Completa el Baile de las Ruinas en Game+");
                case WardrobeUnlockKind.VampireKingStory:
                    return CrimsonLoc.Pick(
                        "Battez Morgana et devenez Roi Vampire",
                        "Defeat Morgana and become Vampire King",
                        "Derrota a Morgana y conviertete en Rey Vampiro");
                default:
                    if (requiredBlood <= 0.0)
                    {
                        return CrimsonLoc.Pick(
                            "Disponible des le debut",
                            "Available from the start",
                            "Disponible desde el inicio");
                    }
                    double current = state != null && !double.IsNaN(state.lifetimeBlood)
                        ? Math.Max(0.0, state.lifetimeBlood)
                        : 0.0;
                    string reqStr = GameCatalog.FormatNumber(requiredBlood);
                    string curStr = GameCatalog.FormatNumber(current);
                    return CrimsonLoc.Pick6(
                        $"Recoltez {reqStr} Sang au total ({curStr} / {reqStr})",
                        $"Collect {reqStr} Total Blood ({curStr} / {reqStr})",
                        $"Reune {reqStr} Sangre total ({curStr} / {reqStr})",
                        $"Sammle insgesamt {reqStr} Blut ({curStr} / {reqStr})",
                        $"Raccogli {reqStr} Sangue totale ({curStr} / {reqStr})",
                        $"Junte {reqStr} Sangue no total ({curStr} / {reqStr})");
            }
        }

        public static string MakeItemKey(string prefix, string id)
        {
            string p = prefix ?? "";
            if (p.Length > 0 && p[p.Length - 1] != ':')
                p += ":";
            return p + (id ?? "");
        }

        public static List<string> GetAllUnlockedItemKeys(SaveState state)
        {
            List<string> keys = new List<string>(32);
            for (int i = 0; i < Outfits.Length; i++)
                if (IsOutfitUnlocked(state, Outfits[i]))
                    keys.Add(MakeItemKey("outfit:", Outfits[i].Id));

            for (int i = 0; i < Accessories.Length; i++)
                if (Accessories[i].Id != DefaultAccessoryId && IsAccessoryUnlocked(state, Accessories[i]))
                    keys.Add(MakeItemKey("acc:", Accessories[i].Id));

            for (int i = 0; i < HairStyles.Length; i++)
                if (IsHairStyleUnlocked(state, HairStyles[i]))
                    keys.Add(MakeItemKey("hair:", HairStyles[i].Id));

            for (int i = 0; i < HairColors.Length; i++)
                if (IsHairColorUnlocked(state, HairColors[i]))
                    keys.Add(MakeItemKey("haircol:", HairColors[i].Id));

            for (int i = 0; i < EyeColors.Length; i++)
                if (IsEyeColorUnlocked(state, EyeColors[i]))
                    keys.Add(MakeItemKey("eye:", EyeColors[i].Id));

            for (int i = 0; i < AuraColors.Length; i++)
                if (IsAuraColorUnlocked(state, AuraColors[i]))
                    keys.Add(MakeItemKey("aura:", AuraColors[i].Id));

            for (int i = 0; i < DashStyles.Length; i++)
                if (IsDashStyleUnlocked(state, DashStyles[i]))
                    keys.Add(MakeItemKey(DashKeyPrefix, DashStyles[i].Id));

            return keys;
        }

        public static bool IsItemUnseen(SaveState state, string itemKey)
        {
            if (state == null || !state.wardrobeSeenInitialized || string.IsNullOrEmpty(itemKey))
                return false;
            int sep = itemKey.IndexOf(':');
            if (sep <= 0 || sep >= itemKey.Length - 1)
                return false;

            string prefix = itemKey.Substring(0, sep + 1);
            string id = itemKey.Substring(sep + 1);
            if (!IsUnlockableNonStarterUnlocked(state, prefix, id))
                return false;

            return !ContainsSeenKey(state.wardrobeSeenItemIds, prefix, id);
        }

        public static void MarkItemSeen(SaveState state, string itemKey)
        {
            if (state == null || string.IsNullOrEmpty(itemKey)) return;
            if (state.wardrobeSeenItemIds == null)
                state.wardrobeSeenItemIds = new List<string>();
            if (!state.wardrobeSeenItemIds.Contains(itemKey))
                state.wardrobeSeenItemIds.Add(itemKey);
            SyncSeenUnlockCount(state);
        }

        public static void MarkTabSeen(SaveState state, int tab)
        {
            if (state == null) return;
            if (state.wardrobeSeenItemIds == null)
                state.wardrobeSeenItemIds = new List<string>();

            switch (tab)
            {
                case 0:
                    for (int i = 0; i < Outfits.Length; i++)
                    {
                        if (IsOutfitUnlocked(state, Outfits[i]))
                            AddSeenKeyIfMissing(state.wardrobeSeenItemIds, "outfit:", Outfits[i].Id);
                    }
                    break;
                case 1:
                    for (int i = 0; i < Accessories.Length; i++)
                    {
                        if (Accessories[i].Id != DefaultAccessoryId && IsAccessoryUnlocked(state, Accessories[i]))
                            AddSeenKeyIfMissing(state.wardrobeSeenItemIds, "acc:", Accessories[i].Id);
                    }
                    break;
                case 2:
                    for (int i = 0; i < HairStyles.Length; i++)
                    {
                        if (IsHairStyleUnlocked(state, HairStyles[i]))
                            AddSeenKeyIfMissing(state.wardrobeSeenItemIds, "hair:", HairStyles[i].Id);
                    }
                    for (int i = 0; i < HairColors.Length; i++)
                    {
                        if (IsHairColorUnlocked(state, HairColors[i]))
                            AddSeenKeyIfMissing(state.wardrobeSeenItemIds, "haircol:", HairColors[i].Id);
                    }
                    break;
                case 3:
                    for (int i = 0; i < EyeColors.Length; i++)
                    {
                        if (IsEyeColorUnlocked(state, EyeColors[i]))
                            AddSeenKeyIfMissing(state.wardrobeSeenItemIds, "eye:", EyeColors[i].Id);
                    }
                    for (int i = 0; i < AuraColors.Length; i++)
                    {
                        if (IsAuraColorUnlocked(state, AuraColors[i]))
                            AddSeenKeyIfMissing(state.wardrobeSeenItemIds, "aura:", AuraColors[i].Id);
                    }
                    break;
                case 4:
                    for (int i = 0; i < DashStyles.Length; i++)
                    {
                        if (IsDashStyleUnlocked(state, DashStyles[i]))
                            AddSeenKeyIfMissing(state.wardrobeSeenItemIds, DashKeyPrefix, DashStyles[i].Id);
                    }
                    break;
            }

            SyncSeenUnlockCount(state);
        }

        public static int CountUnseenInTab(SaveState state, int tab)
        {
            if (state == null || !state.wardrobeSeenInitialized) return 0;
            List<string> seen = state.wardrobeSeenItemIds;
            int count = 0;

            switch (tab)
            {
                case 0:
                    for (int i = 0; i < Outfits.Length; i++)
                    {
                        WardrobeOutfitDef o = Outfits[i];
                        if (IsStarterFreeOutfit(o)) continue;
                        if (IsOutfitUnlocked(state, o) && !ContainsSeenKey(seen, "outfit:", o.Id))
                            count++;
                    }
                    break;
                case 1:
                    for (int i = 0; i < Accessories.Length; i++)
                    {
                        WardrobeAccessoryDef a = Accessories[i];
                        if (IsStarterFreeAccessory(a)) continue;
                        if (IsAccessoryUnlocked(state, a) && !ContainsSeenKey(seen, "acc:", a.Id))
                            count++;
                    }
                    break;
                case 2:
                    for (int i = 0; i < HairStyles.Length; i++)
                    {
                        WardrobeHairStyleDef h = HairStyles[i];
                        if (h.RequiredLifetimeBlood <= 0) continue;
                        if (IsHairStyleUnlocked(state, h) && !ContainsSeenKey(seen, "hair:", h.Id))
                            count++;
                    }
                    for (int i = 0; i < HairColors.Length; i++)
                    {
                        WardrobeHairColorDef hc = HairColors[i];
                        if (hc.RequiredLifetimeBlood <= 0) continue;
                        if (IsHairColorUnlocked(state, hc) && !ContainsSeenKey(seen, "haircol:", hc.Id))
                            count++;
                    }
                    break;
                case 3:
                    for (int i = 0; i < EyeColors.Length; i++)
                    {
                        WardrobeEyeColorDef e = EyeColors[i];
                        if (e.RequiredLifetimeBlood <= 0) continue;
                        if (IsEyeColorUnlocked(state, e) && !ContainsSeenKey(seen, "eye:", e.Id))
                            count++;
                    }
                    for (int i = 0; i < AuraColors.Length; i++)
                    {
                        WardrobeAuraColorDef au = AuraColors[i];
                        if (au.RequiredLifetimeBlood <= 0) continue;
                        if (IsAuraColorUnlocked(state, au) && !ContainsSeenKey(seen, "aura:", au.Id))
                            count++;
                    }
                    break;
                case 4:
                    for (int i = 0; i < DashStyles.Length; i++)
                    {
                        if (IsRewardDashStyleUnlocked(state, DashStyles[i].Id) && !ContainsSeenKey(seen, DashKeyPrefix, DashStyles[i].Id))
                            count++;
                    }
                    break;
            }

            return count;
        }

        public static int CountUnseenTotal(SaveState state)
        {
            if (state == null || !state.wardrobeSeenInitialized) return 0;
            return CountUnseenInTab(state, 0)
                 + CountUnseenInTab(state, 1)
                 + CountUnseenInTab(state, 2)
                 + CountUnseenInTab(state, 3)
                 + CountUnseenInTab(state, 4);
        }

        private static bool IsStarterFreeOutfit(WardrobeOutfitDef def)
        {
            return def == null || (def.UnlockKind == WardrobeUnlockKind.LifetimeBlood && def.RequiredLifetimeBlood <= 0);
        }

        private static bool IsStarterFreeAccessory(WardrobeAccessoryDef def)
        {
            return def == null
                || def.Id == DefaultAccessoryId
                || (def.UnlockKind == WardrobeUnlockKind.LifetimeBlood && def.RequiredLifetimeBlood <= 0);
        }

        private static bool IsUnlockableNonStarterUnlocked(SaveState state, string prefix, string id)
        {
            if (prefix == "outfit:")
            {
                for (int i = 0; i < Outfits.Length; i++)
                {
                    if (Outfits[i].Id == id)
                        return !IsStarterFreeOutfit(Outfits[i]) && IsOutfitUnlocked(state, Outfits[i]);
                }
                return false;
            }
            if (prefix == "acc:")
            {
                if (id == DefaultAccessoryId) return false;
                for (int i = 0; i < Accessories.Length; i++)
                {
                    if (Accessories[i].Id == id)
                        return !IsStarterFreeAccessory(Accessories[i]) && IsAccessoryUnlocked(state, Accessories[i]);
                }
                return false;
            }
            if (prefix == "hair:")
            {
                for (int i = 0; i < HairStyles.Length; i++)
                {
                    if (HairStyles[i].Id == id)
                        return HairStyles[i].RequiredLifetimeBlood > 0 && IsHairStyleUnlocked(state, HairStyles[i]);
                }
                return false;
            }
            if (prefix == "haircol:")
            {
                for (int i = 0; i < HairColors.Length; i++)
                {
                    if (HairColors[i].Id == id)
                        return HairColors[i].RequiredLifetimeBlood > 0 && IsHairColorUnlocked(state, HairColors[i]);
                }
                return false;
            }
            if (prefix == "eye:")
            {
                for (int i = 0; i < EyeColors.Length; i++)
                {
                    if (EyeColors[i].Id == id)
                        return EyeColors[i].RequiredLifetimeBlood > 0 && IsEyeColorUnlocked(state, EyeColors[i]);
                }
                return false;
            }
            if (prefix == DashKeyPrefix) return IsRewardDashStyleUnlocked(state, id);
            if (prefix == "aura:")
            {
                for (int i = 0; i < AuraColors.Length; i++)
                {
                    if (AuraColors[i].Id == id)
                        return AuraColors[i].RequiredLifetimeBlood > 0 && IsAuraColorUnlocked(state, AuraColors[i]);
                }
                return false;
            }
            return false;
        }

        private static bool ContainsSeenKey(List<string> list, string prefix, string id)
        {
            if (list == null || id == null) return false;
            int pLen = prefix.Length;
            int totalLen = pLen + id.Length;
            for (int i = 0; i < list.Count; i++)
            {
                string s = list[i];
                if (s != null && s.Length == totalLen
                    && string.CompareOrdinal(s, 0, prefix, 0, pLen) == 0
                    && string.CompareOrdinal(s, pLen, id, 0, id.Length) == 0)
                {
                    return true;
                }
            }
            return false;
        }

        private static void AddSeenKeyIfMissing(List<string> list, string prefix, string id)
        {
            if (!ContainsSeenKey(list, prefix, id))
                list.Add(MakeItemKey(prefix, id));
        }

        private static void SyncSeenUnlockCount(SaveState state)
        {
            int unlocked = CountUnlockedTotal(state);
            int unseen = CountUnseenTotal(state);
            state.wardrobeSeenUnlockCount = Mathf.Clamp(unlocked - unseen, 0, unlocked);
        }
    }
}
