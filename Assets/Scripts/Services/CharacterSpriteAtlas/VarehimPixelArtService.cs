using UnityEngine;
using static CrimsonCampus.CharacterSpriteCommon;

namespace CrimsonCampus
{
    /// <summary>
    /// Pixel-faithful sprite generator for Varehim (44x48, 4 frames, ppu=27, facing RIGHT +X)
    /// and his wide elliptical perspective runic ground circle (50x26, 8 frames, ppu=27),
    /// matching the creator's gothic pixel-art reference directly at the game's native pixel density.
    /// Zero external assets, zero emoji.
    /// </summary>
    internal static class VarehimPixelArtService
    {
        private const int SpriteW = 44;
        private const int SpriteH = 48;
        private const float SpritePpu = 27f;

        private const int CircleW = 50;
        private const int CircleH = 26;

        // Exact palette sampled from the creator's reference pixel art:
        // '.' transparent
        // 'k' abyssal void black (face cavity & crisp dark outline)
        // 'd' darkest plum shadow
        // 'p' deep plum robe mid
        // 'v' rich violet fold
        // 'l' lavender-plum hood rim highlight
        // 'g' plum-rose transition (collar/cape highlight)
        // 'r' dark blood-crimson shadow (arms, undersides)
        // 'c' rich crimson-red (robe trim, sleeves, shadow claws)
        // 'R' bright blazing crimson (claws, eyes, trim highlights)
        // 'h' hot coral-pink specular (knuckles, eye glow)
        // 'w' pale rose-white (twin fangs, eye core, rune sparks)
        // 'm' vivid magenta (magic motes & runic ring)
        // 'M' bright neon magenta (ring highlights)
        private static readonly string[] BaseSpriteRows =
        {
            ".............ll.........................",
            "............lkklll......................",
            "............lkpkkkllll..................",
            "............lkdpppkkkkll................",
            ".............llkdpppppkkl...............",
            "...............lkdkpppvvkl..............",
            "................lkpppvkkpkl.............",
            "...........g...lkdppvkkkkpkl............",
            "..........gkg..lkdpvkkkkkkdl............",
            ".........gkkg.lkddvkcRkkRckl............",
            ".........gkckgkkdddkkwckhkkl............",
            ".........gkcpkkdkddkkkkkkkkl............",
            "..........gkcddkkdpkkwkkwkdlg...........",
            "..........gkcppdkkdkkkkkkkdgkg..........",
            "...........gkccpddkdkkkkkdkkkg..........",
            "...........gkkkcppdkddkkdkpckg.....kkk..",
            "..........gkdkkkcdpddddpdpckg....kkRRRk.",
            "..........gkddppkkkppkkkppkg..kkdRcrkkRk",
            "...........gkdpkpkkkkvRckkkkkdcRRccRRk..",
            "...........gkdppkpvvvRkrcRRccRRRRcRkkRk.",
            "...........gkddpppppRkrccccrrcRccckR.Rk.",
            "..........gkdkpdppppRkrrrrkk.kkkkRkRk...",
            "..........gkdkdpdpdpRkpkkkk.....kk.k....",
            "..........gkdkpdddpdckkckddk............",
            ".........gkdddkpddddckkckddRk...kRRk....",
            ".........gkddddkpdddckckddcrrkkkRk...k..",
            "........gkddpkddkkpdckckdckrccrccrk.kd..",
            "........gkdpdkddddkpcrckdckkrrRcrccdRk..",
            "........gkpdkkdddddkcckdkckkrkcRcdckk...",
            ".......gkddpkdddkdddkkddkckkr.kkcRrRck..",
            ".......gkdvdkdddkdddddddkckdk...kckk....",
            "......gkddpkdddkdddpkdddkckck...........",
            "......gkdvkkdddkdddpkddckkck............",
            ".....gkddpkkddkdddpdkddck.k.............",
            ".....gkdvdkdddkkddpkkddck...............",
            "....gkddpkkdddkdddpkdddck...............",
            "....gkddpkdddkdkdpdkddkck...............",
            "...gkddpkkkdkkkddpkkddkkk...............",
            "...gkdpkkkkdkkddpdkkdkkkk...............",
            "..gkkdkkkkdkkdkdpkkkkkkk................",
            "..gkkkkkkkdkkkkkpkkkkkdk................",
            "..kkkkkkkdkkkkkdkkkkkkkk................",
            ".kkkkkppkdkk.k.dkk.k.dk.................",
            "kkk....................................."
        };

        private static Color MapPalette(char ch, bool eyePulse)
        {
            switch (ch)
            {
                case 'k': return PixelDraw.Hex("#0b0510");
                case 'd': return PixelDraw.Hex("#16071e");
                case 'p': return PixelDraw.Hex("#280c36");
                case 'v': return PixelDraw.Hex("#441656");
                case 'l': return PixelDraw.Hex("#7c338f");
                case 'g': return PixelDraw.Hex("#9a1b64");
                case 'r': return PixelDraw.Hex("#640a22");
                case 'c': return PixelDraw.Hex("#ad1234");
                case 'R': return eyePulse ? PixelDraw.Hex("#ff2850") : PixelDraw.Hex("#e61c42");
                case 'h': return PixelDraw.Hex("#ff5c78");
                case 'w': return PixelDraw.Hex("#fad4e4");
                case 'm': return PixelDraw.Hex("#c42cb2");
                case 'M': return PixelDraw.Hex("#e842d8");
                default: return Color.clear;
            }
        }

        // =====================================================================
        // 1. VAREHIM PREDATOR SPRITE (44x48, 4 frames, ppu=27, pivot=(0.5, 0.08))
        // =====================================================================
        public static Sprite GetVarehimSprite(int frame)
        {
            int f = WrapIndex(frame, 4);
            string key = $"varehim_predator_ref_{f}";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(SpriteW, SpriteH);

            int hoverY = (f == 1 || f == 2) ? 1 : 0;
            bool eyePulse = (f == 1 || f == 2);
            int rows = BaseSpriteRows.Length;
            int cols = BaseSpriteRows[0].Length;

            // Center horizontally inside 44px width (2px margin on left, 2px on right for claw reach & star)
            const int xOffset = 1;
            int yTop = SpriteH - 2 + hoverY; // top row index in Unity texture coords (y grows upward)

            for (int r = 0; r < rows; r++)
            {
                string row = BaseSpriteRows[r];
                int y = yTop - r;
                if (y < 0 || y >= SpriteH) continue;

                // Subtle 1px demonic animation per region while keeping the reference silhouette 100% intact:
                // - Claws (cols >= 28, rows 15..30) reach +1px forward on frames 1..2
                // - Lower trailing cape hem (rows 39..43) sways gently by 1px on frame 2..3
                bool isHemRow = r >= 39;
                int hemShift = (isHemRow && (f == 2 || f == 3)) ? -1 : 0;

                for (int c = 0; c < cols; c++)
                {
                    char ch = row[c];
                    if (ch == '.') continue;

                    bool isClawPx = c >= 28 && r >= 15 && r <= 31;
                    bool reach = isClawPx && (f == 1 || f == 2);
                    int dx = reach ? 1 : hemShift;
                    int x = xOffset + c + dx;
                    if (x < 0 || x >= SpriteW) continue;

                    bool isEyeRow = r >= 9 && r <= 10 && c >= 18 && c <= 25;
                    Color pxCol = MapPalette(ch, eyePulse && isEyeRow);
                    tex.SetPixel(x, y, pxCol);
                    // Bridge the 1px forearm seam when claws extend forward so there is never a gap
                    if (reach && c == 28 && x - 1 >= 0)
                        tex.SetPixel(x - 1, y, pxCol);
                }
            }

            // Signature floating crimson magic cross-star ahead of the upper claw + ambient arcane motes
            // (matches the exact glowing sparks floating around Varehim in the reference art)
            DrawReferenceSparks(tex, f, xOffset, yTop);

            Sprite sp = PixelDraw.ToSprite(tex, SpritePpu, new Vector2(0.5f, 0.08f));
            SpriteCache[key] = sp;
            return sp;
        }

        private static void DrawReferenceSparks(Texture2D tex, int f, int xOffset, int yTop)
        {
            Color starCore = PixelDraw.Hex("#ff708c");
            Color starArm = PixelDraw.Hex("#d61c44");
            Color moteRed = PixelDraw.Hex("#e61c42");
            Color moteMagenta = PixelDraw.Hex("#d036c0");
            Color motePale = PixelDraw.Hex("#f5cce0");

            // Red magic 4-point star hovering just above/ahead of the outstretched upper claw
            int sx = xOffset + 40 + ((f == 1 || f == 2) ? 1 : 0);
            int sy = yTop - 13 + ((f == 1 || f == 3) ? 1 : 0);
            if (sx >= 1 && sx < SpriteW - 1 && sy >= 1 && sy < SpriteH - 1)
            {
                tex.SetPixel(sx, sy, starCore);
                tex.SetPixel(sx - 1, sy, starArm);
                tex.SetPixel(sx + 1, sy, starArm);
                tex.SetPixel(sx, sy - 1, starArm);
                tex.SetPixel(sx, sy + 1, starArm);
            }

            // Crisp drifting pixel motes around claws and back cloak
            int bobA = (f % 2 == 0) ? 0 : 1;
            int bobB = (f >= 2) ? 1 : 0;

            // Near lower claws (front-right)
            PixelDraw.SetPx(tex, xOffset + 41, yTop - 27 + bobA, (f % 2 == 0) ? moteRed : moteMagenta);
            PixelDraw.SetPx(tex, xOffset + 39, yTop - 22 + bobB, moteMagenta);
            PixelDraw.SetPx(tex, xOffset + 36, yTop - 32 + bobA, motePale);

            // Behind trailing cloak (back-left)
            PixelDraw.SetPx(tex, xOffset + 2, yTop - 29 + bobB, moteMagenta);
            PixelDraw.SetPx(tex, xOffset + 4, yTop - 33 + bobA, motePale);
        }

        // =====================================================================
        // 2. WIDE ELLIPTICAL RUNIC GROUND CIRCLE (50x26, 8 frames, ppu=27)
        //    Faithful to the reference: wide concentric magenta & deep crimson
        //    ring band with crisp red/magenta/pale-pink pixel rune marks and
        //    a transparent interior so the campus stone shows cleanly inside.
        // =====================================================================
        public static Sprite GetVarehimRunicCircleSprite(int frame)
        {
            int f = WrapIndex(frame, 8);
            string key = $"varehim_runic_circle_ref_{f}";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(CircleW, CircleH);

            Color outerMagenta = PixelDraw.Hex("#d830c8");
            Color outerBright = PixelDraw.Hex("#ef54e4");
            Color rimCrimson = PixelDraw.Hex("#b81438");
            Color runeRed = PixelDraw.Hex("#e61c42");
            Color runeMagenta = PixelDraw.Hex("#c42cb2");
            Color glintWhite = PixelDraw.Hex("#fad4e4");
            Color bandTint = new Color(0.10f, 0.02f, 0.14f, 0.34f);

            float cx = CircleW * 0.5f;
            float cy = CircleH * 0.5f;

            // Wide elliptical perspective proportions matching the reference art (47x23 effective)
            const float rxOuter = 23.2f;
            const float ryOuter = 10.8f;
            const float rxInner = 16.0f;
            const float ryInner = 7.4f;

            for (int y = 0; y < CircleH; y++)
            {
                float dy = (y + 0.5f) - cy;
                for (int x = 0; x < CircleW; x++)
                {
                    float dx = (x + 0.5f) - cx;
                    float dOut = Mathf.Sqrt((dx / rxOuter) * (dx / rxOuter) + (dy / ryOuter) * (dy / ryOuter));
                    float dIn = Mathf.Sqrt((dx / rxInner) * (dx / rxInner) + (dy / ryInner) * (dy / ryInner));

                    if (dOut > 1.04f) continue;

                    if (dOut >= 0.94f && dOut <= 1.03f)
                    {
                        bool hi = ((x + y + f) % 5 == 0);
                        tex.SetPixel(x, y, hi ? outerBright : outerMagenta);
                    }
                    else if (dOut >= 0.85f && dOut < 0.94f)
                    {
                        tex.SetPixel(x, y, rimCrimson);
                    }
                    else if (dIn >= 0.89f && dIn <= 1.03f)
                    {
                        bool magDot = ((x + y) % 3 == 0);
                        tex.SetPixel(x, y, magDot ? runeMagenta : rimCrimson);
                    }
                    else if (dIn > 1.03f && dOut < 0.85f)
                    {
                        // Subtle dark-violet backing inside the rune band only (center stays transparent!)
                        tex.SetPixel(x, y, bandTint);
                    }
                }
            }

            // 14 intricate pixel runes along the band (matching the reference's crimson/magenta/white glyphs)
            const int runeCount = 14;
            float phaseOffset = (f / 8f) * (Mathf.PI * 2f / runeCount);
            const float rxMid = 19.4f;
            const float ryMid = 9.0f;

            for (int k = 0; k < runeCount; k++)
            {
                float ang = (k / (float)runeCount) * Mathf.PI * 2f + phaseOffset;
                int rx = Mathf.RoundToInt(cx + Mathf.Cos(ang) * rxMid);
                int ry = Mathf.RoundToInt(cy + Mathf.Sin(ang) * ryMid);

                Color mainCol = (k % 3 == 0) ? runeMagenta : runeRed;
                Color accent = ((k + f) % 4 == 0) ? glintWhite : mainCol;

                if (k % 3 == 0)
                {
                    PixelDraw.SetPx(tex, rx, ry, accent);
                    PixelDraw.SetPx(tex, rx - 1, ry, mainCol);
                    PixelDraw.SetPx(tex, rx + 1, ry, mainCol);
                }
                else if (k % 3 == 1)
                {
                    PixelDraw.SetPx(tex, rx, ry, mainCol);
                    PixelDraw.SetPx(tex, rx + 1, ry + 1, accent);
                    PixelDraw.SetPx(tex, rx - 1, ry - 1, mainCol);
                }
                else
                {
                    PixelDraw.SetPx(tex, rx, ry, accent);
                    PixelDraw.SetPx(tex, rx, ry - 1, mainCol);
                    PixelDraw.SetPx(tex, rx + 1, ry, rimCrimson);
                }
            }

            // 5 twinkling pale rose-white sparks along the runic circle rim (just like in the reference)
            for (int g = 0; g < 5; g++)
            {
                float gang = (g / 5f) * Mathf.PI * 2f + f * (Mathf.PI * 0.25f);
                int gx = Mathf.RoundToInt(cx + Mathf.Cos(gang) * (rxOuter - 0.8f));
                int gy = Mathf.RoundToInt(cy + Mathf.Sin(gang) * (ryOuter - 0.4f));
                PixelDraw.SetPx(tex, gx, gy, glintWhite);
            }

            Sprite sp = PixelDraw.ToSprite(tex, SpritePpu, new Vector2(0.5f, 0.5f));
            SpriteCache[key] = sp;
            return sp;
        }
    }
}
