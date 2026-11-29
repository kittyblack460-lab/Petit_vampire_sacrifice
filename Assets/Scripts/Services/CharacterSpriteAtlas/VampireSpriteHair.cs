using UnityEngine;
using static CrimsonCampus.CharacterSpriteCommon;

namespace CrimsonCampus
{
    /// <summary>Vampire hair drawing (front/back/side).</summary>
    internal static class VampireSpriteHair
    {
        internal static void DrawVampireHairFront(
            Texture2D tex, int bob, bool hasHair,
            Color dark, Color mid, Color hi, Color spec)
        {
            // Base crown
            PixelDraw.FillRect(tex, 10, 34 + bob, 16, 4, mid);
            PixelDraw.FillRect(tex, 12, 37 + bob, 12, 2, mid);
            PixelDraw.FillRect(tex, 9, 29 + bob, 2, 6, dark);
            PixelDraw.FillRect(tex, 25, 29 + bob, 2, 6, dark);
            // Center widow's peak
            PixelDraw.FillRect(tex, 16, 33 + bob, 4, 2, dark);
            PixelDraw.FillRect(tex, 17, 32 + bob, 2, 1, dark);
            // Sheen
            PixelDraw.FillRect(tex, 13, 36 + bob, 4, 1, hi);
            PixelDraw.FillRect(tex, 20, 36 + bob, 3, 1, hi);

            if (hasHair)
            {
                // Lush aristocratic swept vampire hair
                PixelDraw.FillRect(tex, 10, 37 + bob, 16, 3, mid);
                PixelDraw.FillRect(tex, 12, 39 + bob, 11, 2, dark);
                PixelDraw.SetPx(tex, 15, 41 + bob, mid);
                PixelDraw.SetPx(tex, 20, 41 + bob, mid);

                // Dramatic windswept side locks
                PixelDraw.FillRect(tex, 8, 28 + bob, 3, 9, dark);
                PixelDraw.FillRect(tex, 7, 26 + bob, 2, 6, mid);
                PixelDraw.SetPx(tex, 7, 25 + bob, dark);

                PixelDraw.FillRect(tex, 25, 28 + bob, 3, 9, dark);
                PixelDraw.FillRect(tex, 27, 26 + bob, 2, 6, mid);
                PixelDraw.SetPx(tex, 28, 25 + bob, dark);

                // Swept bangs
                PixelDraw.FillRect(tex, 12, 33 + bob, 3, 2, mid);
                PixelDraw.FillRect(tex, 21, 33 + bob, 3, 2, mid);
                PixelDraw.SetPx(tex, 17, 31 + bob, dark);

                // Lush violet specular sheen
                PixelDraw.FillRect(tex, 12, 38 + bob, 5, 1, hi);
                PixelDraw.FillRect(tex, 13, 38 + bob, 2, 1, spec);
                PixelDraw.FillRect(tex, 19, 37 + bob, 4, 1, hi);
                PixelDraw.SetPx(tex, 21, 37 + bob, spec);
                PixelDraw.SetPx(tex, 8, 32 + bob, hi);
                PixelDraw.SetPx(tex, 27, 32 + bob, hi);
            }
        }

        internal static void DrawVampireHairBack(
            Texture2D tex, int bob, bool hasHair,
            Color dark, Color mid, Color hi, Color spec)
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
                // Tapered gothic locks along nape
                PixelDraw.FillRect(tex, 10, 23 + bob, 3, 2, dark);
                PixelDraw.FillRect(tex, 15, 22 + bob, 6, 3, dark);
                PixelDraw.FillRect(tex, 23, 23 + bob, 3, 2, dark);
                // Violet specular bands
                PixelDraw.FillRect(tex, 12, 36 + bob, 12, 1, hi);
                PixelDraw.FillRect(tex, 14, 36 + bob, 4, 1, spec);
                PixelDraw.FillRect(tex, 13, 30 + bob, 10, 1, hi);
                PixelDraw.SetPx(tex, 19, 30 + bob, spec);
            }
        }

        internal static void DrawVampireHairSide(
            Texture2D tex, int bob, bool hasHair,
            Color dark, Color mid, Color hi, Color spec)
        {
            // Crown & back of head
            PixelDraw.FillRect(tex, 11, 29 + bob, 6, 8, mid);
            PixelDraw.FillRect(tex, 12, 34 + bob, 12, 4, mid);
            PixelDraw.FillRect(tex, 14, 37 + bob, 9, 2, mid);
            PixelDraw.FillRect(tex, 11, 29 + bob, 2, 7, dark);
            PixelDraw.FillRect(tex, 16, 36 + bob, 5, 1, hi);

            if (hasHair)
            {
                // Swept back aristocrat spikes & longer nape locks
                PixelDraw.FillRect(tex, 9, 27 + bob, 7, 11, mid);
                PixelDraw.FillRect(tex, 8, 26 + bob, 3, 8, dark);
                PixelDraw.FillRect(tex, 11, 37 + bob, 13, 3, mid);
                PixelDraw.FillRect(tex, 10, 39 + bob, 10, 2, dark);
                // Swept front bang
                PixelDraw.FillRect(tex, 22, 33 + bob, 3, 3, mid);
                PixelDraw.SetPx(tex, 25, 34 + bob, dark);
                // Violet sheen
                PixelDraw.FillRect(tex, 13, 38 + bob, 6, 1, hi);
                PixelDraw.FillRect(tex, 15, 38 + bob, 2, 1, spec);
                PixelDraw.FillRect(tex, 10, 33 + bob, 4, 1, hi);
                PixelDraw.SetPx(tex, 11, 33 + bob, spec);
            }
        }
    }
}
