using UnityEngine;
using static CrimsonCampus.CharacterSpriteCommon;

namespace CrimsonCampus
{
    /// <summary>
    /// Procedural pixel-art vampire hairstyles (5 distinct styles, front / back / side views).
    /// </summary>
    internal static class VampireSpriteHair
    {
        internal static void DrawVampireHairFront(
            Texture2D tex, int bob, bool hasHair,
            Color dark, Color mid, Color hi, Color spec,
            string hairStyleId = "classic")
        {
            switch (hairStyleId)
            {
                case "messy":
                    DrawMessyFront(tex, bob, hasHair, dark, mid, hi, spec);
                    return;
                case "medium_wavy":
                    DrawMediumWavyFront(tex, bob, hasHair, dark, mid, hi, spec);
                    return;
                case "long_goth":
                    DrawLongGothFront(tex, bob, hasHair, dark, mid, hi, spec);
                    return;
                case "low_ponytail":
                    DrawLowPonytailFront(tex, bob, hasHair, dark, mid, hi, spec);
                    return;
                default:
                    DrawClassicFront(tex, bob, hasHair, dark, mid, hi, spec);
                    return;
            }
        }

        internal static void DrawVampireHairBack(
            Texture2D tex, int bob, bool hasHair,
            Color dark, Color mid, Color hi, Color spec,
            string hairStyleId = "classic")
        {
            switch (hairStyleId)
            {
                case "messy":
                    DrawMessyBack(tex, bob, hasHair, dark, mid, hi, spec);
                    return;
                case "medium_wavy":
                    DrawMediumWavyBack(tex, bob, hasHair, dark, mid, hi, spec);
                    return;
                case "long_goth":
                    DrawLongGothBack(tex, bob, hasHair, dark, mid, hi, spec);
                    return;
                case "low_ponytail":
                    DrawLowPonytailBack(tex, bob, hasHair, dark, mid, hi, spec);
                    return;
                default:
                    DrawClassicBack(tex, bob, hasHair, dark, mid, hi, spec);
                    return;
            }
        }

        internal static void DrawVampireHairSide(
            Texture2D tex, int bob, bool hasHair,
            Color dark, Color mid, Color hi, Color spec,
            string hairStyleId = "classic")
        {
            switch (hairStyleId)
            {
                case "messy":
                    DrawMessySide(tex, bob, hasHair, dark, mid, hi, spec);
                    return;
                case "medium_wavy":
                    DrawMediumWavySide(tex, bob, hasHair, dark, mid, hi, spec);
                    return;
                case "long_goth":
                    DrawLongGothSide(tex, bob, hasHair, dark, mid, hi, spec);
                    return;
                case "low_ponytail":
                    DrawLowPonytailSide(tex, bob, hasHair, dark, mid, hi, spec);
                    return;
                default:
                    DrawClassicSide(tex, bob, hasHair, dark, mid, hi, spec);
                    return;
            }
        }

        // =====================================================================
        // 1. CLASSIC SWEPT (Original aristocratic vampire silhouette)
        // =====================================================================
        private static void DrawClassicFront(Texture2D tex, int bob, bool hasHair, Color dark, Color mid, Color hi, Color spec)
        {
            PixelDraw.FillRect(tex, 10, 34 + bob, 16, 4, mid);
            PixelDraw.FillRect(tex, 12, 37 + bob, 12, 2, mid);
            PixelDraw.FillRect(tex, 9, 29 + bob, 2, 6, dark);
            PixelDraw.FillRect(tex, 25, 29 + bob, 2, 6, dark);
            PixelDraw.FillRect(tex, 16, 33 + bob, 4, 2, dark);
            PixelDraw.FillRect(tex, 17, 32 + bob, 2, 1, dark);
            PixelDraw.FillRect(tex, 13, 36 + bob, 4, 1, hi);
            PixelDraw.FillRect(tex, 20, 36 + bob, 3, 1, hi);

            if (hasHair)
            {
                PixelDraw.FillRect(tex, 10, 37 + bob, 16, 3, mid);
                PixelDraw.FillRect(tex, 12, 39 + bob, 11, 2, dark);
                PixelDraw.SetPx(tex, 15, 41 + bob, mid);
                PixelDraw.SetPx(tex, 20, 41 + bob, mid);
                PixelDraw.FillRect(tex, 8, 28 + bob, 3, 9, dark);
                PixelDraw.FillRect(tex, 7, 26 + bob, 2, 6, mid);
                PixelDraw.SetPx(tex, 7, 25 + bob, dark);
                PixelDraw.FillRect(tex, 25, 28 + bob, 3, 9, dark);
                PixelDraw.FillRect(tex, 27, 26 + bob, 2, 6, mid);
                PixelDraw.SetPx(tex, 28, 25 + bob, dark);
                PixelDraw.FillRect(tex, 12, 33 + bob, 3, 2, mid);
                PixelDraw.FillRect(tex, 21, 33 + bob, 3, 2, mid);
                PixelDraw.SetPx(tex, 17, 31 + bob, dark);
                PixelDraw.FillRect(tex, 12, 38 + bob, 5, 1, hi);
                PixelDraw.FillRect(tex, 13, 38 + bob, 2, 1, spec);
                PixelDraw.FillRect(tex, 19, 37 + bob, 4, 1, hi);
                PixelDraw.SetPx(tex, 21, 37 + bob, spec);
                PixelDraw.SetPx(tex, 8, 32 + bob, hi);
                PixelDraw.SetPx(tex, 27, 32 + bob, hi);
            }
        }

        private static void DrawClassicBack(Texture2D tex, int bob, bool hasHair, Color dark, Color mid, Color hi, Color spec)
        {
            PixelDraw.FillRect(tex, 10, 26 + bob, 16, 12, mid);
            PixelDraw.FillRect(tex, 12, 37 + bob, 12, 2, mid);
            PixelDraw.FillRect(tex, 10, 26 + bob, 2, 11, dark);
            PixelDraw.FillRect(tex, 24, 26 + bob, 2, 11, dark);
            PixelDraw.FillRect(tex, 12, 26 + bob, 12, 2, dark);
            PixelDraw.FillRect(tex, 13, 35 + bob, 10, 1, hi);

            if (hasHair)
            {
                PixelDraw.FillRect(tex, 9, 24 + bob, 18, 15, mid);
                PixelDraw.FillRect(tex, 11, 38 + bob, 14, 3, mid);
                PixelDraw.FillRect(tex, 8, 25 + bob, 2, 11, dark);
                PixelDraw.FillRect(tex, 26, 25 + bob, 2, 11, dark);
                PixelDraw.FillRect(tex, 10, 23 + bob, 3, 2, dark);
                PixelDraw.FillRect(tex, 15, 22 + bob, 6, 3, dark);
                PixelDraw.FillRect(tex, 23, 23 + bob, 3, 2, dark);
                PixelDraw.FillRect(tex, 12, 36 + bob, 12, 1, hi);
                PixelDraw.FillRect(tex, 14, 36 + bob, 4, 1, spec);
                PixelDraw.FillRect(tex, 13, 30 + bob, 10, 1, hi);
                PixelDraw.SetPx(tex, 19, 30 + bob, spec);
            }
        }

        private static void DrawClassicSide(Texture2D tex, int bob, bool hasHair, Color dark, Color mid, Color hi, Color spec)
        {
            PixelDraw.FillRect(tex, 11, 29 + bob, 6, 8, mid);
            PixelDraw.FillRect(tex, 12, 34 + bob, 12, 4, mid);
            PixelDraw.FillRect(tex, 14, 37 + bob, 9, 2, mid);
            PixelDraw.FillRect(tex, 11, 29 + bob, 2, 7, dark);
            PixelDraw.FillRect(tex, 16, 36 + bob, 5, 1, hi);

            if (hasHair)
            {
                PixelDraw.FillRect(tex, 9, 27 + bob, 7, 11, mid);
                PixelDraw.FillRect(tex, 8, 26 + bob, 3, 8, dark);
                PixelDraw.FillRect(tex, 11, 37 + bob, 13, 3, mid);
                PixelDraw.FillRect(tex, 10, 39 + bob, 10, 2, dark);
                PixelDraw.FillRect(tex, 22, 33 + bob, 3, 3, mid);
                PixelDraw.SetPx(tex, 25, 34 + bob, dark);
                PixelDraw.FillRect(tex, 13, 38 + bob, 6, 1, hi);
                PixelDraw.FillRect(tex, 15, 38 + bob, 2, 1, spec);
                PixelDraw.FillRect(tex, 10, 33 + bob, 4, 1, hi);
                PixelDraw.SetPx(tex, 11, 33 + bob, spec);
            }
        }

        // =====================================================================
        // 2. MESSY FRINGE (Spiky tousled crown & sweeping gothic bangs)
        // =====================================================================
        private static void DrawMessyFront(Texture2D tex, int bob, bool hasHair, Color dark, Color mid, Color hi, Color spec)
        {
            // Fluffy crown with distinct jagged tufts
            PixelDraw.FillRect(tex, 9, 34 + bob, 18, 4, mid);
            PixelDraw.FillRect(tex, 11, 37 + bob, 14, 3, mid);
            PixelDraw.FillRect(tex, 10, 39 + bob, 3, 2, dark);
            PixelDraw.SetPx(tex, 11, 41 + bob, hi);
            PixelDraw.FillRect(tex, 16, 39 + bob, 4, 2, mid);
            PixelDraw.SetPx(tex, 18, 41 + bob, spec);
            PixelDraw.FillRect(tex, 22, 39 + bob, 3, 2, dark);
            PixelDraw.SetPx(tex, 24, 41 + bob, mid);

            // Sweeping jagged bangs across forehead
            PixelDraw.FillRect(tex, 11, 32 + bob, 3, 3, dark);
            PixelDraw.SetPx(tex, 12, 31 + bob, dark);
            PixelDraw.FillRect(tex, 15, 31 + bob, 4, 4, mid);
            PixelDraw.SetPx(tex, 16, 30 + bob, dark);
            PixelDraw.FillRect(tex, 20, 32 + bob, 4, 3, mid);
            PixelDraw.SetPx(tex, 22, 31 + bob, dark);

            // Tousled side spikes framing ears
            PixelDraw.FillRect(tex, 8, 28 + bob, 3, 7, dark);
            PixelDraw.SetPx(tex, 7, 30 + bob, mid);
            PixelDraw.SetPx(tex, 7, 27 + bob, dark);
            PixelDraw.FillRect(tex, 25, 28 + bob, 3, 7, dark);
            PixelDraw.SetPx(tex, 28, 30 + bob, mid);
            PixelDraw.SetPx(tex, 28, 27 + bob, dark);

            // Specular highlight band
            PixelDraw.FillRect(tex, 12, 37 + bob, 5, 1, hi);
            PixelDraw.FillRect(tex, 19, 36 + bob, 4, 1, hi);
            PixelDraw.SetPx(tex, 14, 37 + bob, spec);
            if (hasHair)
            {
                PixelDraw.SetPx(tex, 21, 36 + bob, spec);
                PixelDraw.SetPx(tex, 8, 33 + bob, hi);
                PixelDraw.SetPx(tex, 27, 33 + bob, hi);
            }
        }

        private static void DrawMessyBack(Texture2D tex, int bob, bool hasHair, Color dark, Color mid, Color hi, Color spec)
        {
            PixelDraw.FillRect(tex, 9, 25 + bob, 18, 13, mid);
            PixelDraw.FillRect(tex, 11, 37 + bob, 14, 3, mid);
            PixelDraw.FillRect(tex, 10, 39 + bob, 3, 2, dark);
            PixelDraw.FillRect(tex, 16, 39 + bob, 4, 2, mid);
            PixelDraw.FillRect(tex, 22, 39 + bob, 3, 2, dark);
            PixelDraw.FillRect(tex, 8, 27 + bob, 2, 9, dark);
            PixelDraw.FillRect(tex, 26, 27 + bob, 2, 9, dark);
            // Jagged nape tips
            PixelDraw.FillRect(tex, 9, 23 + bob, 3, 3, dark);
            PixelDraw.FillRect(tex, 14, 22 + bob, 3, 4, dark);
            PixelDraw.FillRect(tex, 19, 23 + bob, 3, 3, dark);
            PixelDraw.FillRect(tex, 24, 24 + bob, 3, 2, dark);
            PixelDraw.FillRect(tex, 12, 36 + bob, 12, 1, hi);
            PixelDraw.FillRect(tex, 14, 36 + bob, 3, 1, spec);
            if (hasHair)
                PixelDraw.FillRect(tex, 13, 30 + bob, 10, 1, hi);
        }

        private static void DrawMessySide(Texture2D tex, int bob, bool hasHair, Color dark, Color mid, Color hi, Color spec)
        {
            PixelDraw.FillRect(tex, 10, 27 + bob, 7, 10, mid);
            PixelDraw.FillRect(tex, 11, 34 + bob, 14, 4, mid);
            PixelDraw.FillRect(tex, 12, 37 + bob, 11, 3, mid);
            // Top & rear spikes
            PixelDraw.FillRect(tex, 8, 28 + bob, 3, 6, dark);
            PixelDraw.SetPx(tex, 7, 30 + bob, dark);
            PixelDraw.SetPx(tex, 8, 26 + bob, dark);
            PixelDraw.FillRect(tex, 13, 39 + bob, 3, 2, dark);
            PixelDraw.FillRect(tex, 19, 39 + bob, 3, 2, mid);
            // Forward spiky bang over brow
            PixelDraw.FillRect(tex, 22, 31 + bob, 4, 4, mid);
            PixelDraw.SetPx(tex, 26, 32 + bob, dark);
            PixelDraw.SetPx(tex, 24, 30 + bob, dark);
            PixelDraw.FillRect(tex, 14, 37 + bob, 6, 1, hi);
            PixelDraw.SetPx(tex, 16, 37 + bob, spec);
            if (hasHair)
                PixelDraw.FillRect(tex, 11, 32 + bob, 4, 1, hi);
        }

        // =====================================================================
        // 3. MEDIUM WAVY (Shoulder-length gothic waves framing the cheeks)
        // =====================================================================
        private static void DrawMediumWavyFront(Texture2D tex, int bob, bool hasHair, Color dark, Color mid, Color hi, Color spec)
        {
            // Soft parted crown
            PixelDraw.FillRect(tex, 9, 34 + bob, 18, 4, mid);
            PixelDraw.FillRect(tex, 11, 37 + bob, 14, 3, mid);
            PixelDraw.SetPx(tex, 18, 37 + bob, dark); // subtle middle part
            PixelDraw.FillRect(tex, 12, 33 + bob, 4, 2, mid);
            PixelDraw.FillRect(tex, 20, 33 + bob, 4, 2, mid);

            // Flowing wavy side curtains down to shoulders (y=21..35)
            PixelDraw.FillRect(tex, 8, 23 + bob, 3, 12, mid);
            PixelDraw.FillRect(tex, 7, 22 + bob, 2, 8, dark);
            PixelDraw.FillRect(tex, 8, 21 + bob, 3, 3, dark);
            PixelDraw.SetPx(tex, 7, 25 + bob, hi);

            PixelDraw.FillRect(tex, 25, 23 + bob, 3, 12, mid);
            PixelDraw.FillRect(tex, 27, 22 + bob, 2, 8, dark);
            PixelDraw.FillRect(tex, 25, 21 + bob, 3, 3, dark);
            PixelDraw.SetPx(tex, 28, 25 + bob, hi);

            // Soft sheen
            PixelDraw.FillRect(tex, 12, 37 + bob, 5, 1, hi);
            PixelDraw.FillRect(tex, 19, 37 + bob, 5, 1, hi);
            PixelDraw.SetPx(tex, 14, 37 + bob, spec);
            PixelDraw.SetPx(tex, 21, 37 + bob, spec);
            if (hasHair)
            {
                PixelDraw.FillRect(tex, 9, 29 + bob, 1, 4, hi);
                PixelDraw.FillRect(tex, 26, 29 + bob, 1, 4, hi);
            }
        }

        private static void DrawMediumWavyBack(Texture2D tex, int bob, bool hasHair, Color dark, Color mid, Color hi, Color spec)
        {
            PixelDraw.FillRect(tex, 8, 21 + bob, 20, 17, mid);
            PixelDraw.FillRect(tex, 10, 37 + bob, 16, 3, mid);
            PixelDraw.FillRect(tex, 7, 22 + bob, 2, 12, dark);
            PixelDraw.FillRect(tex, 27, 22 + bob, 2, 12, dark);
            // Wavy hem along shoulders
            PixelDraw.FillRect(tex, 9, 20 + bob, 5, 2, dark);
            PixelDraw.FillRect(tex, 15, 19 + bob, 6, 3, dark);
            PixelDraw.FillRect(tex, 22, 20 + bob, 5, 2, dark);
            // Glossy wave bands
            PixelDraw.FillRect(tex, 11, 35 + bob, 14, 1, hi);
            PixelDraw.FillRect(tex, 13, 35 + bob, 4, 1, spec);
            PixelDraw.FillRect(tex, 10, 28 + bob, 16, 1, hi);
            PixelDraw.FillRect(tex, 11, 24 + bob, 14, 1, dark);
            if (hasHair)
                PixelDraw.FillRect(tex, 16, 28 + bob, 4, 1, spec);
        }

        private static void DrawMediumWavySide(Texture2D tex, int bob, bool hasHair, Color dark, Color mid, Color hi, Color spec)
        {
            PixelDraw.FillRect(tex, 9, 21 + bob, 8, 16, mid);
            PixelDraw.FillRect(tex, 11, 34 + bob, 13, 4, mid);
            PixelDraw.FillRect(tex, 12, 37 + bob, 10, 3, mid);
            PixelDraw.FillRect(tex, 8, 22 + bob, 2, 11, dark);
            PixelDraw.FillRect(tex, 9, 20 + bob, 6, 2, dark);
            // Wavy cheek lock
            PixelDraw.FillRect(tex, 16, 23 + bob, 2, 8, dark);
            PixelDraw.FillRect(tex, 22, 32 + bob, 3, 4, mid);
            PixelDraw.FillRect(tex, 13, 37 + bob, 6, 1, hi);
            PixelDraw.SetPx(tex, 15, 37 + bob, spec);
            PixelDraw.FillRect(tex, 10, 29 + bob, 5, 1, hi);
            if (hasHair)
                PixelDraw.SetPx(tex, 12, 29 + bob, spec);
        }

        // =====================================================================
        // 4. LONG GOTHIC (Dramatic Alucard-style cascading locks past shoulders)
        // =====================================================================
        private static void DrawLongGothFront(Texture2D tex, int bob, bool hasHair, Color dark, Color mid, Color hi, Color spec)
        {
            // Regal full crown
            PixelDraw.FillRect(tex, 9, 34 + bob, 18, 4, mid);
            PixelDraw.FillRect(tex, 11, 37 + bob, 14, 3, mid);
            PixelDraw.SetPx(tex, 17, 35 + bob, dark);
            PixelDraw.FillRect(tex, 11, 33 + bob, 4, 2, mid);
            PixelDraw.FillRect(tex, 21, 33 + bob, 4, 2, mid);

            // Long cascading side locks flowing down onto chest/shoulders (y=15..35)
            PixelDraw.FillRect(tex, 7, 16 + bob, 4, 19, mid);
            PixelDraw.FillRect(tex, 6, 17 + bob, 2, 14, dark);
            PixelDraw.FillRect(tex, 7, 14 + bob, 3, 3, dark);
            PixelDraw.SetPx(tex, 8, 13 + bob, dark);

            PixelDraw.FillRect(tex, 25, 16 + bob, 4, 19, mid);
            PixelDraw.FillRect(tex, 28, 17 + bob, 2, 14, dark);
            PixelDraw.FillRect(tex, 26, 14 + bob, 3, 3, dark);
            PixelDraw.SetPx(tex, 27, 13 + bob, dark);

            // Luminous sheen
            PixelDraw.FillRect(tex, 12, 37 + bob, 12, 1, hi);
            PixelDraw.FillRect(tex, 14, 37 + bob, 3, 1, spec);
            PixelDraw.FillRect(tex, 8, 28 + bob, 2, 2, hi);
            PixelDraw.FillRect(tex, 26, 28 + bob, 2, 2, hi);
            PixelDraw.FillRect(tex, 8, 21 + bob, 2, 1, hi);
            PixelDraw.FillRect(tex, 26, 21 + bob, 2, 1, hi);
            if (hasHair)
            {
                PixelDraw.SetPx(tex, 8, 28 + bob, spec);
                PixelDraw.SetPx(tex, 27, 28 + bob, spec);
            }
        }

        private static void DrawLongGothBack(Texture2D tex, int bob, bool hasHair, Color dark, Color mid, Color hi, Color spec)
        {
            // Full flowing cape-like mane down to mid-back (y=13..39)
            PixelDraw.FillRect(tex, 8, 14 + bob, 20, 24, mid);
            PixelDraw.FillRect(tex, 10, 37 + bob, 16, 3, mid);
            PixelDraw.FillRect(tex, 7, 15 + bob, 2, 20, dark);
            PixelDraw.FillRect(tex, 27, 15 + bob, 2, 20, dark);
            // Tapered gothic ends
            PixelDraw.FillRect(tex, 9, 12 + bob, 4, 3, dark);
            PixelDraw.FillRect(tex, 15, 11 + bob, 6, 4, dark);
            PixelDraw.FillRect(tex, 23, 12 + bob, 4, 3, dark);
            // Vertical lock shadows & glossy bands
            PixelDraw.FillRect(tex, 13, 15 + bob, 1, 18, dark);
            PixelDraw.FillRect(tex, 22, 15 + bob, 1, 18, dark);
            PixelDraw.FillRect(tex, 11, 35 + bob, 14, 1, hi);
            PixelDraw.FillRect(tex, 14, 35 + bob, 5, 1, spec);
            PixelDraw.FillRect(tex, 10, 26 + bob, 16, 1, hi);
            PixelDraw.FillRect(tex, 11, 19 + bob, 14, 1, hi);
            if (hasHair)
                PixelDraw.FillRect(tex, 16, 26 + bob, 4, 1, spec);
        }

        private static void DrawLongGothSide(Texture2D tex, int bob, bool hasHair, Color dark, Color mid, Color hi, Color spec)
        {
            PixelDraw.FillRect(tex, 8, 14 + bob, 8, 23, mid);
            PixelDraw.FillRect(tex, 7, 15 + bob, 2, 18, dark);
            PixelDraw.FillRect(tex, 8, 12 + bob, 6, 3, dark);
            PixelDraw.FillRect(tex, 11, 34 + bob, 13, 4, mid);
            PixelDraw.FillRect(tex, 12, 37 + bob, 10, 3, mid);
            // Sweeping front side lock
            PixelDraw.FillRect(tex, 21, 32 + bob, 4, 4, mid);
            PixelDraw.FillRect(tex, 16, 20 + bob, 2, 11, dark);
            // Glossy bands
            PixelDraw.FillRect(tex, 13, 37 + bob, 6, 1, hi);
            PixelDraw.SetPx(tex, 15, 37 + bob, spec);
            PixelDraw.FillRect(tex, 9, 28 + bob, 5, 1, hi);
            PixelDraw.FillRect(tex, 9, 20 + bob, 5, 1, hi);
            if (hasHair)
                PixelDraw.SetPx(tex, 11, 28 + bob, spec);
        }

        // =====================================================================
        // 5. LOW PONYTAIL (Sleek swept aristocrat hair + crimson ribbon tail)
        // =====================================================================
        private static void DrawLowPonytailFront(Texture2D tex, int bob, bool hasHair, Color dark, Color mid, Color hi, Color spec)
        {
            // Neat slicked-back crown
            PixelDraw.FillRect(tex, 10, 34 + bob, 16, 4, mid);
            PixelDraw.FillRect(tex, 12, 37 + bob, 12, 2, mid);
            PixelDraw.FillRect(tex, 16, 33 + bob, 4, 2, dark);
            // Tight sides + two slender aristocrat framing wisps
            PixelDraw.FillRect(tex, 9, 29 + bob, 2, 6, dark);
            PixelDraw.FillRect(tex, 25, 29 + bob, 2, 6, dark);
            PixelDraw.FillRect(tex, 9, 25 + bob, 1, 5, mid);
            PixelDraw.FillRect(tex, 26, 25 + bob, 1, 5, mid);
            // Subtle glimpse of low tail peeking over left shoulder
            PixelDraw.FillRect(tex, 7, 19 + bob, 2, 5, dark);
            PixelDraw.SetPx(tex, 8, 22 + bob, PixelDraw.Hex("#e11d48"));

            PixelDraw.FillRect(tex, 13, 36 + bob, 10, 1, hi);
            PixelDraw.FillRect(tex, 15, 36 + bob, 3, 1, spec);
            if (hasHair)
                PixelDraw.SetPx(tex, 20, 36 + bob, spec);
        }

        private static void DrawLowPonytailBack(Texture2D tex, int bob, bool hasHair, Color dark, Color mid, Color hi, Color spec)
        {
            // Sleek gathered head
            PixelDraw.FillRect(tex, 10, 27 + bob, 16, 11, mid);
            PixelDraw.FillRect(tex, 12, 37 + bob, 12, 2, mid);
            PixelDraw.FillRect(tex, 10, 27 + bob, 2, 10, dark);
            PixelDraw.FillRect(tex, 24, 27 + bob, 2, 10, dark);
            PixelDraw.FillRect(tex, 12, 35 + bob, 12, 1, hi);
            PixelDraw.FillRect(tex, 15, 35 + bob, 4, 1, spec);

            // Crimson velvet ribbon tie at nape
            Color ribMid = PixelDraw.Hex("#e11d48");
            Color ribHi = PixelDraw.Hex("#ff4d7d");
            Color ribDark = PixelDraw.Hex("#881337");
            PixelDraw.FillRect(tex, 15, 25 + bob, 6, 2, ribMid);
            PixelDraw.SetPx(tex, 17, 26 + bob, ribHi);
            PixelDraw.SetPx(tex, 14, 24 + bob, ribDark);
            PixelDraw.SetPx(tex, 21, 24 + bob, ribDark);

            // Flowing low ponytail cascading down center back (y=13..24)
            PixelDraw.FillRect(tex, 15, 16 + bob, 6, 9, mid);
            PixelDraw.FillRect(tex, 16, 14 + bob, 4, 3, mid);
            PixelDraw.FillRect(tex, 15, 16 + bob, 1, 8, dark);
            PixelDraw.FillRect(tex, 20, 16 + bob, 1, 8, dark);
            PixelDraw.FillRect(tex, 17, 12 + bob, 2, 3, dark);
            PixelDraw.FillRect(tex, 16, 21 + bob, 4, 1, hi);
            if (hasHair)
                PixelDraw.SetPx(tex, 17, 21 + bob, spec);
        }

        private static void DrawLowPonytailSide(Texture2D tex, int bob, bool hasHair, Color dark, Color mid, Color hi, Color spec)
        {
            // Sleek swept crown
            PixelDraw.FillRect(tex, 11, 29 + bob, 6, 8, mid);
            PixelDraw.FillRect(tex, 12, 34 + bob, 12, 4, mid);
            PixelDraw.FillRect(tex, 14, 37 + bob, 9, 2, mid);
            PixelDraw.FillRect(tex, 15, 36 + bob, 6, 1, hi);
            PixelDraw.SetPx(tex, 17, 36 + bob, spec);

            // Crimson ribbon tie behind nape
            Color ribMid = PixelDraw.Hex("#e11d48");
            Color ribHi = PixelDraw.Hex("#ff4d7d");
            PixelDraw.FillRect(tex, 9, 25 + bob, 3, 2, ribMid);
            PixelDraw.SetPx(tex, 10, 26 + bob, ribHi);

            // Aristocratic ponytail flowing gracefully down the back
            PixelDraw.FillRect(tex, 6, 17 + bob, 4, 8, mid);
            PixelDraw.FillRect(tex, 5, 15 + bob, 4, 4, dark);
            PixelDraw.FillRect(tex, 6, 13 + bob, 2, 3, dark);
            PixelDraw.FillRect(tex, 7, 21 + bob, 2, 1, hi);
            if (hasHair)
                PixelDraw.SetPx(tex, 7, 21 + bob, spec);
        }
    }
}
