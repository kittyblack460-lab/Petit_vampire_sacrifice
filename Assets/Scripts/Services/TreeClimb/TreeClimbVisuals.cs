using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Procedural pixel-art sprites and textures for the Climbable Trees feature.
    /// Cached on first use; zero external assets and zero emojis.
    /// </summary>
    internal static class TreeClimbVisuals
    {
        private static Sprite _refugeRingSprite;
        private static Sprite[] _leafSprites;
        private static Sprite _sweatDropSprite;
        private static Sprite _climbGripIconSprite;
        private static Sprite _panicExclamationSprite;

        /// <summary>
        /// Subtle glowing emerald/moonlit refuge ring placed at the base of climbable trees
        /// when a werewolf is chasing the player.
        /// </summary>
        public static Sprite GetTreeRefugeRingSprite()
        {
            if (_refugeRingSprite != null) return _refugeRingSprite;

            const int size = 48;
            Texture2D tex = PixelDraw.CreateBlank(size, size);
            float c = (size - 1) * 0.5f;

            Color outerGlow = new Color(0.20f, 0.90f, 0.68f, 0.22f);
            Color ringCore = PixelDraw.Hex("#34d399");
            Color ringBright = PixelDraw.Hex("#a7f3d0");
            Color moonTint = new Color(0.75f, 0.96f, 0.92f, 0.42f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - c;
                    float dy = (y - c) * 1.28f; // Slight ground perspective oval
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);

                    // Soft outer emerald halo
                    if (dist >= 16.5f && dist <= 22.0f)
                    {
                        float t = 1f - Mathf.Abs(dist - 19.2f) / 2.8f;
                        if (t > 0f)
                            PixelDraw.BlendPx(tex, x, y, PixelDraw.Alpha(outerGlow, outerGlow.a * t));
                    }

                    // Crisp segmented emerald-moonlit ring
                    if (dist >= 17.6f && dist <= 20.1f)
                    {
                        float seg = Mathf.Sin(ang * 8f);
                        if (seg > -0.35f)
                        {
                            float edge = 1f - Mathf.Abs(dist - 18.85f) / 1.35f;
                            Color col = seg > 0.55f ? ringBright : ringCore;
                            PixelDraw.BlendPx(tex, x, y, PixelDraw.Alpha(col, Mathf.Clamp01(edge * 0.95f)));
                        }
                    }

                    // Subtle inner moonlit mist ring
                    if (dist >= 12.0f && dist <= 15.2f)
                    {
                        float t = 1f - Mathf.Abs(dist - 13.6f) / 1.6f;
                        if (t > 0f)
                            PixelDraw.BlendPx(tex, x, y, PixelDraw.Alpha(moonTint, moonTint.a * t * 0.65f));
                    }
                }
            }

            // 4 crisp cardinal pixel chevrons pointing toward the trunk
            int mid = size / 2;
            // North chevron
            PixelDraw.SetPx(tex, mid, size - 7, ringBright);
            PixelDraw.SetPx(tex, mid - 1, size - 6, ringCore);
            PixelDraw.SetPx(tex, mid + 1, size - 6, ringCore);
            // South chevron
            PixelDraw.SetPx(tex, mid, 6, ringBright);
            PixelDraw.SetPx(tex, mid - 1, 5, ringCore);
            PixelDraw.SetPx(tex, mid + 1, 5, ringCore);
            // West chevron
            PixelDraw.SetPx(tex, 6, mid, ringBright);
            PixelDraw.SetPx(tex, 5, mid - 1, ringCore);
            PixelDraw.SetPx(tex, 5, mid + 1, ringCore);
            // East chevron
            PixelDraw.SetPx(tex, size - 7, mid, ringBright);
            PixelDraw.SetPx(tex, size - 6, mid - 1, ringCore);
            PixelDraw.SetPx(tex, size - 6, mid + 1, ringCore);

            _refugeRingSprite = PixelDraw.ToSprite(tex, 15f, new Vector2(0.5f, 0.5f));
            return _refugeRingSprite;
        }

        /// <summary>
        /// Small crisp pixel leaves (sakura crimson &amp; nocturnal emerald) that burst out
        /// when the player scrambles up/down or shakes the treetop.
        /// </summary>
        public static Sprite GetLeafParticleSprite(int variant)
        {
            if (_leafSprites == null)
            {
                _leafSprites = new Sprite[4];
                _leafSprites[0] = BuildLeafSprite(PixelDraw.Hex("#e11d48"), PixelDraw.Hex("#fb7185"), PixelDraw.Hex("#fda4af"), PixelDraw.Hex("#4c0519"), false);
                _leafSprites[1] = BuildLeafSprite(PixelDraw.Hex("#be123c"), PixelDraw.Hex("#f43f5e"), PixelDraw.Hex("#fecdd3"), PixelDraw.Hex("#3b0714"), true);
                _leafSprites[2] = BuildLeafSprite(PixelDraw.Hex("#15803d"), PixelDraw.Hex("#34d399"), PixelDraw.Hex("#a7f3d0"), PixelDraw.Hex("#052e16"), false);
                _leafSprites[3] = BuildLeafSprite(PixelDraw.Hex("#0f766e"), PixelDraw.Hex("#2dd4bf"), PixelDraw.Hex("#99f6e4"), PixelDraw.Hex("#042f2e"), true);
            }

            int idx = ((variant % _leafSprites.Length) + _leafSprites.Length) % _leafSprites.Length;
            return _leafSprites[idx];
        }

        private static Sprite BuildLeafSprite(Color dark, Color mid, Color hi, Color outline, bool curved)
        {
            Texture2D tex = PixelDraw.CreateBlank(10, 10);

            if (!curved)
            {
                // Diagonal crisp pixel leaf
                PixelDraw.FillRect(tex, 3, 2, 4, 2, dark);
                PixelDraw.FillRect(tex, 2, 4, 6, 2, mid);
                PixelDraw.FillRect(tex, 3, 6, 4, 2, mid);
                PixelDraw.SetPx(tex, 4, 8, hi);
                PixelDraw.SetPx(tex, 5, 7, hi);
                PixelDraw.SetPx(tex, 4, 6, hi);
                PixelDraw.SetPx(tex, 3, 5, hi);
                PixelDraw.SetPx(tex, 5, 1, dark); // stem
            }
            else
            {
                // Curved fluttering petal/leaf
                PixelDraw.FillRect(tex, 2, 3, 5, 2, dark);
                PixelDraw.FillRect(tex, 3, 5, 5, 2, mid);
                PixelDraw.FillRect(tex, 4, 7, 3, 1, hi);
                PixelDraw.SetPx(tex, 5, 6, hi);
                PixelDraw.SetPx(tex, 4, 5, hi);
                PixelDraw.SetPx(tex, 2, 2, dark); // stem
            }

            PixelDraw.AddPixelOutline(tex, outline, 0);
            return PixelDraw.ToSprite(tex, 18f, new Vector2(0.5f, 0.5f));
        }

        /// <summary>
        /// Comical blue/cyan cartoon sweat-drop sprite that pops off the vampire
        /// while frantically clinging in the treetop.
        /// </summary>
        public static Sprite GetSweatDropSprite()
        {
            if (_sweatDropSprite != null) return _sweatDropSprite;

            Texture2D tex = PixelDraw.CreateBlank(10, 14);
            Color outline = PixelDraw.Hex("#0c4a6e");
            Color deep = PixelDraw.Hex("#0284c7");
            Color body = PixelDraw.Hex("#38bdf8");
            Color light = PixelDraw.Hex("#bae6fd");
            Color glint = PixelDraw.Hex("#f8fafc");

            // Teardrop bulb at bottom
            PixelDraw.FillEllipse(tex, 5f, 4.5f, 3.0f, 3.2f, body);
            // Tapering tip at top
            PixelDraw.FillRect(tex, 3, 7, 4, 2, body);
            PixelDraw.FillRect(tex, 4, 9, 2, 2, body);
            PixelDraw.SetPx(tex, 4, 11, light);
            PixelDraw.SetPx(tex, 5, 11, body);

            // Bottom shadow crescent
            PixelDraw.SetPx(tex, 5, 2, deep);
            PixelDraw.SetPx(tex, 6, 2, deep);
            PixelDraw.SetPx(tex, 7, 3, deep);
            PixelDraw.SetPx(tex, 7, 4, deep);

            // Glossy cartoon highlight
            PixelDraw.SetPx(tex, 3, 5, glint);
            PixelDraw.SetPx(tex, 3, 6, glint);
            PixelDraw.SetPx(tex, 4, 7, light);
            PixelDraw.SetPx(tex, 3, 4, light);

            PixelDraw.AddPixelOutline(tex, outline, 0);
            _sweatDropSprite = PixelDraw.ToSprite(tex, 22f, new Vector2(0.5f, 0.5f));
            return _sweatDropSprite;
        }

        /// <summary>
        /// Small pixel-art upward climb arrow + tree grip icon for the HUD prompt.
        /// </summary>
        public static Sprite GetClimbGripIconSprite()
        {
            if (_climbGripIconSprite != null) return _climbGripIconSprite;

            Texture2D tex = PixelDraw.CreateBlank(16, 16);
            Color outline = PixelDraw.Hex("#071318");
            Color bark = PixelDraw.Hex("#78350f");
            Color barkHi = PixelDraw.Hex("#b45309");
            Color leafDark = PixelDraw.Hex("#047857");
            Color leafBright = PixelDraw.Hex("#34d399");
            Color arrowGold = PixelDraw.Hex("#fde047");
            Color arrowWhite = PixelDraw.Hex("#fef9c3");

            // Stylized mini tree trunk & canopy base on left/bottom
            PixelDraw.FillRect(tex, 2, 2, 3, 5, bark);
            PixelDraw.SetPx(tex, 3, 3, barkHi);
            PixelDraw.SetPx(tex, 3, 5, barkHi);
            PixelDraw.FillEllipse(tex, 3.5f, 8.5f, 2.8f, 2.5f, leafDark);
            PixelDraw.FillRect(tex, 2, 8, 3, 2, leafBright);

            // Bold upward climb arrow on right
            PixelDraw.FillRect(tex, 9, 3, 3, 6, leafBright);
            PixelDraw.FillRect(tex, 10, 3, 1, 6, arrowGold);
            // Arrow head
            PixelDraw.FillRect(tex, 7, 9, 7, 2, arrowGold);
            PixelDraw.FillRect(tex, 8, 11, 5, 2, arrowGold);
            PixelDraw.FillRect(tex, 9, 13, 3, 1, arrowWhite);
            PixelDraw.SetPx(tex, 10, 14, arrowWhite);

            PixelDraw.AddPixelOutline(tex, outline, 0);
            _climbGripIconSprite = PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
            return _climbGripIconSprite;
        }

        /// <summary>
        /// Crisp red/yellow pixel '!' icon usable for panicked girls and HUD alerts.
        /// </summary>
        public static Sprite GetPanicExclamationSprite()
        {
            if (_panicExclamationSprite != null) return _panicExclamationSprite;

            Texture2D tex = PixelDraw.CreateBlank(12, 16);
            Color outline = PixelDraw.Hex("#1a040c");
            Color red = PixelDraw.Hex("#ef1d42");
            Color orange = PixelDraw.Hex("#fb923c");
            Color gold = PixelDraw.Hex("#fde047");
            Color white = PixelDraw.Hex("#fffbeb");

            // Stem of '!'
            PixelDraw.FillRect(tex, 4, 6, 4, 8, red);
            PixelDraw.FillRect(tex, 5, 7, 2, 6, orange);
            PixelDraw.FillRect(tex, 5, 9, 2, 4, gold);
            PixelDraw.SetPx(tex, 5, 12, white);
            PixelDraw.SetPx(tex, 5, 11, white);

            // Dot of '!'
            PixelDraw.FillRect(tex, 4, 2, 4, 3, red);
            PixelDraw.FillRect(tex, 5, 3, 2, 1, gold);
            PixelDraw.SetPx(tex, 5, 3, white);

            PixelDraw.AddPixelOutline(tex, outline, 0);
            _panicExclamationSprite = PixelDraw.ToSprite(tex, 20f, new Vector2(0.5f, 0.1f));
            return _panicExclamationSprite;
        }
    }
}
