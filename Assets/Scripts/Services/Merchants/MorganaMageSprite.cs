using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Procedural pixel-art sprite for Morgana, the female Vampire Lunar Mage NPC
    /// stationed north of the Crimson Altar (28x36 @ 16 PPU, 2 idle animation frames).
    /// </summary>
    internal static class MorganaMageSprite
    {
        private static Sprite[] _frames;

        public static Sprite GetSprite(int frame)
        {
            int idx = frame & 1;
            if (_frames == null)
                _frames = new Sprite[2];

            if (_frames[idx] != null)
                return _frames[idx];

            _frames[idx] = BuildFrame(idx);
            return _frames[idx];
        }

        private static Sprite BuildFrame(int f)
        {
            const int W = 28;
            const int H = 36;
            Texture2D tex = PixelDraw.CreateBlank(W, H);

            Color outline = PixelDraw.Hex("#09040e");
            Color skin = PixelDraw.Hex("#f1e4f3");
            Color skinShade = PixelDraw.Hex("#cfb8d6");
            Color hairDark = PixelDraw.Hex("#2e1a47");
            Color hairMid = PixelDraw.Hex("#6d4c9e");
            Color hairLight = PixelDraw.Hex("#c4b5fd");
            Color robeDark = PixelDraw.Hex("#1b0b2e");
            Color robeMid = PixelDraw.Hex("#3b155e");
            Color robeCrimson = PixelDraw.Hex("#881337");
            Color robeCrimsonHi = PixelDraw.Hex("#e11d48");
            Color gold = PixelDraw.Hex("#f2cc72");
            Color goldHi = PixelDraw.Hex("#fef08a");
            Color moonCore = PixelDraw.Hex("#e9d5ff");
            Color moonGlow = PixelDraw.Hex("#c084fc");
            Color eyeRed = PixelDraw.Hex("#ff2a55");
            Color staffWood = PixelDraw.Hex("#472959");

            int bob = f == 1 ? 1 : 0;

            // Ground shadow
            PixelDraw.FillEllipse(tex, 13.5f, 3.0f, 7.5f, 2.0f, new Color(0.05f, 0.01f, 0.09f, 0.48f));

            // Flowing long silver-violet vampire hair (back layer)
            PixelDraw.FillRect(tex, 7, 10 + bob, 13, 14, hairDark);
            PixelDraw.FillRect(tex, 8, 11 + bob, 11, 12, hairMid);
            PixelDraw.FillRect(tex, 7, 8 + bob, 3, 6, hairDark);
            PixelDraw.FillRect(tex, 17, 8 + bob, 3, 6, hairDark);
            PixelDraw.SetPx(tex, 8, 13 + bob, hairLight);
            PixelDraw.SetPx(tex, 18, 14 + bob, hairLight);

            // Sorceress vampire gown (flared gothic robe + crimson inner panel + gold hem)
            PixelDraw.FillRect(tex, 8, 4 + bob, 11, 12, robeDark);
            PixelDraw.FillRect(tex, 9, 5 + bob, 9, 10, robeMid);
            PixelDraw.FillRect(tex, 7, 4 + bob, 13, 4, robeDark);
            PixelDraw.FillRect(tex, 8, 5 + bob, 11, 3, robeMid);
            // Crimson corset & front sash
            PixelDraw.FillRect(tex, 11, 5 + bob, 5, 11, robeCrimson);
            PixelDraw.FillRect(tex, 12, 6 + bob, 3, 9, robeCrimsonHi);
            // Gold lunar belt & trim
            PixelDraw.FillRect(tex, 9, 12 + bob, 9, 1, gold);
            PixelDraw.SetPx(tex, 13, 12 + bob, goldHi);
            PixelDraw.FillRect(tex, 8, 4 + bob, 11, 1, gold);

            // Vampire high collar & shoulders
            PixelDraw.FillRect(tex, 8, 15 + bob, 11, 3, robeDark);
            PixelDraw.FillRect(tex, 9, 16 + bob, 2, 3, robeCrimson);
            PixelDraw.FillRect(tex, 16, 16 + bob, 2, 3, robeCrimson);

            // Left sleeve & pale hand casting subtle lunar spark
            PixelDraw.FillRect(tex, 5, 12 + bob, 3, 4, robeMid);
            PixelDraw.FillRect(tex, 5, 11 + bob, 2, 2, skin);
            PixelDraw.SetPx(tex, 4, 13 + bob + (f == 1 ? 1 : 0), moonGlow);
            PixelDraw.SetPx(tex, 4, 12 + bob + (f == 1 ? 1 : 0), goldHi);

            // Pale vampire face
            PixelDraw.FillRect(tex, 10, 17 + bob, 7, 7, skin);
            PixelDraw.FillRect(tex, 10, 17 + bob, 1, 6, skinShade);
            PixelDraw.FillRect(tex, 16, 17 + bob, 1, 6, skinShade);
            // Side bangs framing face
            PixelDraw.FillRect(tex, 9, 18 + bob, 2, 6, hairMid);
            PixelDraw.FillRect(tex, 16, 18 + bob, 2, 6, hairMid);
            PixelDraw.SetPx(tex, 10, 22 + bob, hairLight);
            PixelDraw.SetPx(tex, 16, 22 + bob, hairLight);

            // Glowing crimson vampire eyes & dark crimson lips
            PixelDraw.SetPx(tex, 11, 20 + bob, eyeRed);
            PixelDraw.SetPx(tex, 12, 20 + bob, Color.white);
            PixelDraw.SetPx(tex, 15, 20 + bob, eyeRed);
            PixelDraw.SetPx(tex, 14, 20 + bob, Color.white);
            PixelDraw.FillRect(tex, 12, 18 + bob, 3, 1, robeCrimsonHi);

            // Pointed Gothic Witch / Lunar Mage Hat
            // Wide brim
            PixelDraw.FillRect(tex, 5, 23 + bob, 17, 2, robeDark);
            PixelDraw.FillRect(tex, 6, 24 + bob, 15, 1, robeMid);
            // Crimson hatband + golden crescent emblem
            PixelDraw.FillRect(tex, 9, 25 + bob, 9, 2, robeCrimson);
            PixelDraw.SetPx(tex, 13, 26 + bob, goldHi);
            PixelDraw.SetPx(tex, 12, 25 + bob, gold);
            PixelDraw.SetPx(tex, 14, 25 + bob, gold);
            // Tall curved pointed crown
            PixelDraw.FillRect(tex, 10, 27 + bob, 7, 2, robeDark);
            PixelDraw.FillRect(tex, 11, 27 + bob, 5, 2, robeMid);
            PixelDraw.FillRect(tex, 11, 29 + bob, 5, 2, robeDark);
            PixelDraw.FillRect(tex, 12, 31 + bob, 4, 2, robeMid);
            PixelDraw.FillRect(tex, 14, 33 + bob, 3, 1, robeDark);
            PixelDraw.SetPx(tex, 16, 34 + bob, gold);

            // Right hand holding tall Lunar Arcane Staff
            PixelDraw.FillRect(tex, 19, 12 + bob, 2, 3, robeMid);
            PixelDraw.FillRect(tex, 20, 12 + bob, 2, 2, skin);
            PixelDraw.FillRect(tex, 22, 4, 2, 21, staffWood);
            PixelDraw.FillRect(tex, 22, 24, 2, 2, gold);
            // Crescent cradle at top of staff
            PixelDraw.SetPx(tex, 21, 26, gold);
            PixelDraw.SetPx(tex, 24, 26, gold);
            PixelDraw.SetPx(tex, 20, 27, goldHi);
            PixelDraw.SetPx(tex, 25, 27, goldHi);

            // Floating glowing lunar orb above staff
            int orbY = 28 + (f == 1 ? 1 : 0);
            PixelDraw.FillEllipse(tex, 22.5f, orbY, 2.2f, 2.2f, moonGlow);
            PixelDraw.FillRect(tex, 22, orbY, 2, 2, moonCore);
            PixelDraw.SetPx(tex, 22, orbY + 1, Color.white);

            PixelDraw.AddPixelOutline(tex, outline, 4);

            // Post-outline arcane lunar glow around the orb & left hand spark
            PixelDraw.AddRadialGlow(tex, 22.5f, orbY, f == 1 ? 5.6f : 4.4f, PixelDraw.Alpha(moonGlow, f == 1 ? 0.52f : 0.36f), 1.8f);
            PixelDraw.AddRadialGlow(tex, 4.5f, 12.5f + bob, 3.0f, PixelDraw.Alpha(goldHi, 0.30f), 1.8f);

            tex.Apply();
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.1f));
        }
    }
}
