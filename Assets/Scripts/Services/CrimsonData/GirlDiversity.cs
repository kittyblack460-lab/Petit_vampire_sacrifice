using System;
using UnityEngine;

namespace CrimsonCampus
{
    public enum GirlOrigin
    {
        Blanche = 0,
        Noire = 1,
        Latina = 2,
        Metisse = 3,
        Asiatique = 4,
        Orientale = 5
    }

    public enum GirlBodyType
    {
        Average = 0, // Moyenne / Athletique
        Slim = 1,    // Mince / Maigre
        Curvy = 2    // Ronde / Grosse
    }

    internal struct GirlBodyMetrics
    {
        public GirlBodyType Body;
        public int Cx;            // Canvas horizontal center (22 on 44x46)
        public int YOffset;       // +1 for tall/slender Slim silhouette
        public float ShadowRxFront;
        public float ShadowRxSide;

        // Legs (Front/Back)
        public int LegW;
        public int LeftLegX;
        public int RightLegX;
        public int ShoeW;
        public int LeftShoeX;
        public int RightShoeX;
        public int LegH;

        // Skirt (Front/Back)
        public float SkirtHalfBot;
        public float SkirtHalfTop;
        public float LongSkirtHalfBot;
        public float LongSkirtHalfTop;

        // Torso / Bodice (Front/Back)
        public int BodiceX;
        public int BodiceW;
        public int WaistInset;    // >0 cinches waist (Slim), <0 adds soft hip/belly fullness (Curvy)

        // Arms (Front/Back)
        public int ArmW;
        public int LeftArmX;
        public int RightArmX;

        // Neck & Head (Front/Back)
        public int NeckX;
        public int NeckW;
        public int HeadX;
        public int HeadW;
        public int HeadY;

        // Side profile
        public int SideLegW;
        public int SideBodiceX;
        public int SideBodiceW;
        public float SideSkirtBot;
        public float SideSkirtTop;
        public float SideLongSkirtBot;
        public float SideLongSkirtTop;
        public int SideArmW;
        public int SideHeadX;
        public int SideHeadW;
    }

    internal struct GirlPalette
    {
        public Color SkinMid;
        public Color SkinShade;
        public Color SkinHi;

        public Color HairBase;
        public Color HairDark;
        public Color HairHi;

        public Color DressBase;
        public Color DressDark;
        public Color DressHi;

        public Color AccentBase;
        public Color AccentDark;

        public Color IrisColor;
        public Color BlushColor;
        public Color LipColor;

        public bool HasFreckles;
        public bool HasGoldHoops;
        public bool HasKohlEyes;
    }

    /// <summary>
    /// Diversity system for student girls: 6 origins x 3 body types x 3 style variants = 54 looks per archetype.
    /// Packed into the single integer Variant field for full API compatibility.
    /// </summary>
    public static class GirlDiversity
    {
        public const int CanvasW = 44;
        public const int CanvasH = 48;
        public const int CenterX = 22;

        public const int OriginCount = 6;
        public const int BodyTypeCount = 3;
        public const int StyleCount = 3;
        public const int TotalVariantCount = OriginCount * BodyTypeCount * StyleCount; // 54

        private static readonly string[] OriginLabels =
        {
            "Blanche",
            "Noire",
            "Latina",
            "Metisse",
            "Asiatique",
            "Orientale"
        };

        private static readonly string[] BodyLabels =
        {
            "Athletique",
            "Elancee",
            "Ronde"
        };

        // Shuffled order of origins for early spawns so Blanche, Noire, Latina appear immediately
        private static readonly GirlOrigin[] SpawnOriginCycle =
        {
            GirlOrigin.Noire,
            GirlOrigin.Blanche,
            GirlOrigin.Latina,
            GirlOrigin.Metisse,
            GirlOrigin.Asiatique,
            GirlOrigin.Orientale
        };

        private static readonly GirlBodyType[] SpawnBodyCycle =
        {
            GirlBodyType.Curvy,
            GirlBodyType.Slim,
            GirlBodyType.Average
        };

        public static int Wrap(int value, int count)
        {
            if (count <= 0) return 0;
            int m = value % count;
            return m < 0 ? m + count : m;
        }

        public static int PackVariant(GirlOrigin origin, GirlBodyType body, int style)
        {
            int o = Wrap((int)origin, OriginCount);
            int b = Wrap((int)body, BodyTypeCount);
            int s = Wrap(style, StyleCount);
            return (o * BodyTypeCount + b) * StyleCount + s;
        }

        public static void UnpackVariant(int variant, out GirlOrigin origin, out GirlBodyType body, out int style)
        {
            int v = Wrap(variant, TotalVariantCount);
            style = v % StyleCount;
            int ob = v / StyleCount;
            body = (GirlBodyType)(ob % BodyTypeCount);
            origin = (GirlOrigin)((ob / BodyTypeCount) % OriginCount);
        }

        public static string GetOriginLabel(GirlOrigin origin)
        {
            int idx = Wrap((int)origin, OriginLabels.Length);
            return CrimsonLoc.T(OriginLabels[idx]);
        }

        public static string GetBodyLabel(GirlBodyType body)
        {
            int idx = Wrap((int)body, BodyLabels.Length);
            return CrimsonLoc.T(BodyLabels[idx]);
        }

        public static string GetCharmLabel(GirlArchetype type, int variant)
        {
            UnpackVariant(variant, out GirlOrigin origin, out GirlBodyType body, out _);
            string baseName = type != null ? CrimsonLoc.T(type.Name) : CrimsonLoc.T("Etudiante");
            string originLbl = GetOriginLabel(origin);
            if (body == GirlBodyType.Curvy)
                return CrimsonLoc.Pick6($"{baseName} {originLbl} (Ronde) charmee !", $"{baseName} {originLbl} (Curvy) charmed!", $"{baseName} {originLbl} (Curvy) encantada!", $"{baseName} {originLbl} (Kurvig) bezaubert!", $"{baseName} {originLbl} (Formosa) affascinata!", $"{baseName} {originLbl} (Curvilinea) encantada!");
            if (body == GirlBodyType.Slim)
                return CrimsonLoc.Pick6($"{baseName} {originLbl} (Mince) charmee !", $"{baseName} {originLbl} (Slim) charmed!", $"{baseName} {originLbl} (Esbelta) encantada!", $"{baseName} {originLbl} (Schlank) bezaubert!", $"{baseName} {originLbl} (Snella) affascinata!", $"{baseName} {originLbl} (Esguia) encantada!");
            return CrimsonLoc.Pick6($"{baseName} {originLbl} charmee !", $"{baseName} {originLbl} charmed!", $"{baseName} {originLbl} encantada!", $"{baseName} {originLbl} bezaubert!", $"{baseName} {originLbl} affascinata!", $"{baseName} {originLbl} encantada!");
        }

        /// <summary>
        /// Stratified diversity picker so the initial campus crowd always showcases all origins and body shapes,
        /// then continues with rich randomized variety.
        /// </summary>
        public static int PickDiverseVariant(int spawnSeq)
        {
            GirlOrigin origin;
            GirlBodyType body;
            int style = UnityEngine.Random.Range(0, StyleCount);

            if (spawnSeq < 18)
            {
                origin = SpawnOriginCycle[spawnSeq % SpawnOriginCycle.Length];
                // Offset body index by spawnSeq / 6 so every origin gets all body types too
                body = SpawnBodyCycle[(spawnSeq + spawnSeq / 6) % SpawnBodyCycle.Length];
                style = (spawnSeq / 3 + UnityEngine.Random.Range(0, StyleCount)) % StyleCount;
            }
            else
            {
                origin = (GirlOrigin)UnityEngine.Random.Range(0, OriginCount);
                body = (GirlBodyType)UnityEngine.Random.Range(0, BodyTypeCount);
            }

            return PackVariant(origin, body, style);
        }

        internal static GirlBodyMetrics GetMetrics(GirlBodyType body)
        {
            switch (body)
            {
                case GirlBodyType.Slim:
                    return new GirlBodyMetrics
                    {
                        Body = GirlBodyType.Slim,
                        Cx = CenterX,
                        YOffset = 1,
                        ShadowRxFront = 5.6f,
                        ShadowRxSide = 4.8f,

                        LegW = 2,
                        LeftLegX = 18,
                        RightLegX = 24,
                        ShoeW = 3,
                        LeftShoeX = 17,
                        RightShoeX = 24,
                        LegH = 8,

                        SkirtHalfBot = 6.2f,
                        SkirtHalfTop = 4.0f,
                        LongSkirtHalfBot = 7.0f,
                        LongSkirtHalfTop = 4.2f,

                        BodiceX = 18,
                        BodiceW = 8,
                        WaistInset = 1,

                        ArmW = 2,
                        LeftArmX = 16,
                        RightArmX = 26,

                        NeckX = 21,
                        NeckW = 2,
                        HeadX = 15,
                        HeadW = 14,
                        HeadY = 26,

                        SideLegW = 2,
                        SideBodiceX = 19,
                        SideBodiceW = 6,
                        SideSkirtBot = 9f,
                        SideSkirtTop = 5.5f,
                        SideLongSkirtBot = 10.5f,
                        SideLongSkirtTop = 6f,
                        SideArmW = 3,
                        SideHeadX = 17,
                        SideHeadW = 11
                    };

                case GirlBodyType.Curvy:
                    return new GirlBodyMetrics
                    {
                        Body = GirlBodyType.Curvy,
                        Cx = CenterX,
                        YOffset = 0,
                        ShadowRxFront = 11.6f,
                        ShadowRxSide = 9.8f,

                        LegW = 4,
                        LeftLegX = 15,
                        RightLegX = 25,
                        ShoeW = 5,
                        LeftShoeX = 14,
                        RightShoeX = 25,
                        LegH = 7,

                        SkirtHalfBot = 12.2f,
                        SkirtHalfTop = 9.0f,
                        LongSkirtHalfBot = 13.0f,
                        LongSkirtHalfTop = 9.2f,

                        BodiceX = 14,
                        BodiceW = 16,
                        WaistInset = -1,

                        ArmW = 4,
                        LeftArmX = 10,
                        RightArmX = 30,

                        NeckX = 19,
                        NeckW = 6,
                        HeadX = 13,
                        HeadW = 18,
                        HeadY = 25,

                        SideLegW = 4,
                        SideBodiceX = 15,
                        SideBodiceW = 13,
                        SideSkirtBot = 18f,
                        SideSkirtTop = 13f,
                        SideLongSkirtBot = 19.5f,
                        SideLongSkirtTop = 13.5f,
                        SideArmW = 5,
                        SideHeadX = 16,
                        SideHeadW = 14
                    };

                default: // Average
                    return new GirlBodyMetrics
                    {
                        Body = GirlBodyType.Average,
                        Cx = CenterX,
                        YOffset = 0,
                        ShadowRxFront = 8.2f,
                        ShadowRxSide = 6.8f,

                        LegW = 3,
                        LeftLegX = 17,
                        RightLegX = 24,
                        ShoeW = 4,
                        LeftShoeX = 16,
                        RightShoeX = 24,
                        LegH = 7,

                        SkirtHalfBot = 8.5f,
                        SkirtHalfTop = 6.0f,
                        LongSkirtHalfBot = 9.5f,
                        LongSkirtHalfTop = 6.0f,

                        BodiceX = 16,
                        BodiceW = 12,
                        WaistInset = 0,

                        ArmW = 3,
                        LeftArmX = 13,
                        RightArmX = 28,

                        NeckX = 20,
                        NeckW = 4,
                        HeadX = 14,
                        HeadW = 16,
                        HeadY = 25,

                        SideLegW = 3,
                        SideBodiceX = 18,
                        SideBodiceW = 8,
                        SideSkirtBot = 12f,
                        SideSkirtTop = 8f,
                        SideLongSkirtBot = 14f,
                        SideLongSkirtTop = 8f,
                        SideArmW = 4,
                        SideHeadX = 17,
                        SideHeadW = 12
                    };
            }
        }

        internal static GirlPalette ResolvePalette(GirlArchetype arch, GirlOrigin origin, int style)
        {
            GirlPalette p = new GirlPalette();
            string archId = arch != null ? arch.Id : "study";

            // 1. Skin tone, eye color, blush & lip tones calibrated per origin
            switch (origin)
            {
                case GirlOrigin.Noire:
                    p.SkinMid = style == 0 ? PixelDraw.Hex("#56301d")
                        : (style == 1 ? PixelDraw.Hex("#6d3d24") : PixelDraw.Hex("#452315"));
                    p.SkinShade = PixelDraw.Shade(p.SkinMid, 0.72f);
                    p.SkinHi = PixelDraw.Tint(p.SkinMid, PixelDraw.Hex("#c48b66"), 0.34f);
                    p.IrisColor = PixelDraw.Hex("#1f110b");
                    p.BlushColor = new Color(0.88f, 0.34f, 0.42f, 0.45f);
                    p.LipColor = PixelDraw.Hex("#b8294d");
                    p.HasGoldHoops = style == 1;
                    break;

                case GirlOrigin.Latina:
                    p.SkinMid = style == 0 ? PixelDraw.Hex("#d89a67")
                        : (style == 1 ? PixelDraw.Hex("#c78350") : PixelDraw.Hex("#e0ab7a"));
                    p.SkinShade = PixelDraw.Shade(p.SkinMid, 0.79f);
                    p.SkinHi = PixelDraw.Tint(p.SkinMid, PixelDraw.Hex("#fff0dc"), 0.32f);
                    p.IrisColor = style == 2 ? PixelDraw.Hex("#78350f") : PixelDraw.Hex("#3f1d0e");
                    p.BlushColor = new Color(0.95f, 0.38f, 0.48f, 0.45f);
                    p.LipColor = PixelDraw.Hex("#c81d4e");
                    p.HasGoldHoops = true;
                    break;

                case GirlOrigin.Metisse:
                    p.SkinMid = style == 0 ? PixelDraw.Hex("#a46a43")
                        : (style == 1 ? PixelDraw.Hex("#b67a50") : PixelDraw.Hex("#8f5834"));
                    p.SkinShade = PixelDraw.Shade(p.SkinMid, 0.76f);
                    p.SkinHi = PixelDraw.Tint(p.SkinMid, PixelDraw.Hex("#f5cfa8"), 0.32f);
                    p.IrisColor = style == 1 ? PixelDraw.Hex("#854d0e") : PixelDraw.Hex("#451a03");
                    p.BlushColor = new Color(0.92f, 0.38f, 0.46f, 0.44f);
                    p.LipColor = PixelDraw.Hex("#be185d");
                    p.HasGoldHoops = style == 0;
                    break;

                case GirlOrigin.Asiatique:
                    p.SkinMid = style == 0 ? PixelDraw.Hex("#f5d7b8")
                        : (style == 1 ? PixelDraw.Hex("#edd0ae") : PixelDraw.Hex("#fae2c8"));
                    p.SkinShade = PixelDraw.Shade(p.SkinMid, 0.84f);
                    p.SkinHi = PixelDraw.Tint(p.SkinMid, Color.white, 0.28f);
                    p.IrisColor = PixelDraw.Hex("#1e1b2e");
                    p.BlushColor = new Color(0.98f, 0.45f, 0.56f, 0.45f);
                    p.LipColor = PixelDraw.Hex("#e11d48");
                    break;

                case GirlOrigin.Orientale:
                    p.SkinMid = style == 0 ? PixelDraw.Hex("#be8254")
                        : (style == 1 ? PixelDraw.Hex("#cd9466") : PixelDraw.Hex("#ab6f44"));
                    p.SkinShade = PixelDraw.Shade(p.SkinMid, 0.78f);
                    p.SkinHi = PixelDraw.Tint(p.SkinMid, PixelDraw.Hex("#fce4c8"), 0.30f);
                    p.IrisColor = PixelDraw.Hex("#27150e");
                    p.BlushColor = new Color(0.94f, 0.38f, 0.48f, 0.42f);
                    p.LipColor = PixelDraw.Hex("#be123c");
                    p.HasKohlEyes = true;
                    break;

                default: // Blanche
                    p.SkinMid = style == 2 ? PixelDraw.Hex("#ffe5d6")
                        : (style == 1 ? PixelDraw.Hex("#fbd7c2") : PixelDraw.Hex("#ffe0cc"));
                    p.SkinShade = PixelDraw.Shade(p.SkinMid, 0.84f);
                    p.SkinHi = PixelDraw.Tint(p.SkinMid, Color.white, 0.26f);
                    p.IrisColor = style == 0 ? PixelDraw.Hex("#0284c7")
                        : (style == 1 ? PixelDraw.Hex("#3f6212") : PixelDraw.Hex("#15803d"));
                    p.BlushColor = new Color(0.98f, 0.45f, 0.55f, 0.45f);
                    p.LipColor = PixelDraw.Hex("#be123c");
                    p.HasFreckles = style == 2;
                    break;
            }

            // Archetype special iris & makeup accents
            if (archId == "goth" || archId == "goth_junior")
            {
                p.IrisColor = style == 1 ? PixelDraw.Hex("#9333ea") : PixelDraw.Hex("#be123c");
                p.HasKohlEyes = true;
                p.LipColor = style == 1 ? PixelDraw.Hex("#581c87") : PixelDraw.Hex("#4c0519");
            }
            else if (archId == "artist")
            {
                p.IrisColor = PixelDraw.Hex("#9333ea");
            }

            // 2. Hair palette natural to origin (while letting Goth & Artist express their themes)
            Color naturalHair;
            switch (origin)
            {
                case GirlOrigin.Noire:
                    naturalHair = style == 2 ? PixelDraw.Hex("#261510") : PixelDraw.Hex("#171214");
                    break;
                case GirlOrigin.Latina:
                    naturalHair = style == 2 ? PixelDraw.Hex("#472315") : PixelDraw.Hex("#24130d");
                    break;
                case GirlOrigin.Metisse:
                    naturalHair = style == 1 ? PixelDraw.Hex("#5c3118") : PixelDraw.Hex("#3a1e10");
                    break;
                case GirlOrigin.Asiatique:
                    naturalHair = style == 2 ? PixelDraw.Hex("#1e1b2e") : PixelDraw.Hex("#14151f");
                    break;
                case GirlOrigin.Orientale:
                    naturalHair = style == 1 ? PixelDraw.Hex("#291716") : PixelDraw.Hex("#161115");
                    break;
                default: // Blanche: blonde, chestnut, fiery redhead
                    naturalHair = style == 0 ? PixelDraw.Hex("#f3ca52")
                        : (style == 1 ? PixelDraw.Hex("#6b3e26") : PixelDraw.Hex("#b8431b"));
                    break;
            }

            if (archId == "artist")
            {
                // Vibrant dyed hair in 3 creative shades, keeping natural dark roots on darker origins
                Color dye = style == 0 ? PixelDraw.Hex("#c026d3")
                    : (style == 1 ? PixelDraw.Hex("#0ea5e9") : PixelDraw.Hex("#ec4899"));
                p.HairBase = (origin == GirlOrigin.Noire || origin == GirlOrigin.Orientale)
                    ? PixelDraw.Tint(naturalHair, dye, 0.58f)
                    : dye;
            }
            else if (archId == "goth" || archId == "goth_junior")
            {
                p.HairBase = style == 1 ? PixelDraw.Hex("#2a0d2e") : PixelDraw.Hex("#16141a");
            }
            else if (archId == "queen" && origin == GirlOrigin.Blanche && style == 0)
            {
                p.HairBase = PixelDraw.Hex("#fef08a");
            }
            else
            {
                p.HairBase = naturalHair;
            }

            p.HairDark = PixelDraw.Shade(p.HairBase, 0.58f);
            p.HairHi = (origin == GirlOrigin.Noire || origin == GirlOrigin.Asiatique || origin == GirlOrigin.Orientale)
                ? PixelDraw.Tint(p.HairBase, PixelDraw.Hex("#78657a"), 0.34f)
                : (origin == GirlOrigin.Metisse
                    ? PixelDraw.Tint(p.HairBase, PixelDraw.Hex("#d98b44"), 0.38f)
                    : PixelDraw.Tint(p.HairBase, Color.white, 0.30f));

            // 3. Dress & Accent colorways per archetype + style
            Color baseDress = arch != null ? arch.DressColor : PixelDraw.Hex("#60a5fa");
            Color baseAccent = arch != null ? arch.AccentColor : PixelDraw.Hex("#fef08a");

            if (archId == "cheer_junior")
            {
                // 3 vivid campus cheer squad colorways
                if (style == 0) { p.DressBase = PixelDraw.Hex("#e11d48"); p.AccentBase = PixelDraw.Hex("#ffffff"); }
                else if (style == 1) { p.DressBase = PixelDraw.Hex("#2563eb"); p.AccentBase = PixelDraw.Hex("#fef08a"); }
                else { p.DressBase = PixelDraw.Hex("#db2777"); p.AccentBase = PixelDraw.Hex("#fdf2f8"); }
            }
            else if (archId == "cheer")
            {
                // Captain varsity royal crimson / violet / emerald + shimmering gold
                if (style == 0) { p.DressBase = PixelDraw.Hex("#be123c"); p.AccentBase = PixelDraw.Hex("#fbbf24"); }
                else if (style == 1) { p.DressBase = PixelDraw.Hex("#7c3aed"); p.AccentBase = PixelDraw.Hex("#fde047"); }
                else { p.DressBase = PixelDraw.Hex("#9f1239"); p.AccentBase = PixelDraw.Hex("#f8fafc"); }
            }
            else if (archId == "geek")
            {
                // Cozy geek sweater/hoodie & indie colorways
                if (style == 0) { p.DressBase = PixelDraw.Hex("#0f766e"); p.AccentBase = PixelDraw.Hex("#38bdf8"); }
                else if (style == 1) { p.DressBase = PixelDraw.Hex("#4338ca"); p.AccentBase = PixelDraw.Hex("#f472b6"); }
                else { p.DressBase = PixelDraw.Hex("#15803d"); p.AccentBase = PixelDraw.Hex("#fde047"); }
            }
            else if (archId == "goth_junior")
            {
                // Modern campus goth black + crimson / violet / silver accents
                if (style == 0) { p.DressBase = PixelDraw.Hex("#1c1917"); p.AccentBase = PixelDraw.Hex("#e11d48"); }
                else if (style == 1) { p.DressBase = PixelDraw.Hex("#18181b"); p.AccentBase = PixelDraw.Hex("#a855f7"); }
                else { p.DressBase = PixelDraw.Hex("#27272a"); p.AccentBase = PixelDraw.Hex("#e2e8f0"); }
            }
            else if (archId == "hipster")
            {
                // Vintage plaid flannel + denim/earthy hipster palettes
                if (style == 0) { p.DressBase = PixelDraw.Hex("#9f1239"); p.AccentBase = PixelDraw.Hex("#d97706"); }
                else if (style == 1) { p.DressBase = PixelDraw.Hex("#166534"); p.AccentBase = PixelDraw.Hex("#f59e0b"); }
                else { p.DressBase = PixelDraw.Hex("#9a3412"); p.AccentBase = PixelDraw.Hex("#2563eb"); }
            }
            else
            {
                p.DressBase = ApplyDressStyleTint(baseDress, style);
                p.AccentBase = style == 2 ? PixelDraw.Tint(baseAccent, PixelDraw.Hex("#e0e7ff"), 0.14f) : baseAccent;
            }

            p.DressDark = PixelDraw.Shade(p.DressBase, 0.65f);
            p.DressHi = PixelDraw.Tint(p.DressBase, Color.white, 0.24f);
            p.AccentDark = PixelDraw.Shade(p.AccentBase, 0.72f);

            return p;
        }

        private static Color ApplyDressStyleTint(Color baseCol, int style)
        {
            if (style == 1) return PixelDraw.Tint(baseCol, PixelDraw.Hex("#fb7185"), 0.16f);
            if (style == 2) return PixelDraw.Tint(baseCol, PixelDraw.Hex("#312e81"), 0.18f);
            return baseCol;
        }
    }
}
