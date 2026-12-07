using System.Collections.Generic;
using UnityEngine;
using static CrimsonCampus.CharacterSpriteCommon;

namespace CrimsonCampus
{
    /// <summary>
    /// Procedural pixel-art sprites for the live in-game victory endings:
    /// - Rising Gothic Vampire Castle + glowing crimson earth fissure (Main Ending)
    /// - Cheerful running/jumping vampires (3 distinct color variants)
    /// - Bright crimson blood-water fountain geyser (Extra Map 1: Cloister)
    /// - Shattered wood splinters + blooming black gothic roses (Extra Map 2: Alleys)
    /// - Converging golden solar beam (Extra Map 3: Ballroom Grand Finale)
    /// </summary>
    internal static class VictoryPropsSpriteService
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        public static Sprite GetGothicCastleSprite()
        {
            const string key = "victory_gothic_vampire_castle";
            if (Cache.TryGetValue(key, out Sprite cached)) return cached;

            const int W = 96;
            const int H = 100;
            Texture2D tex = PixelDraw.CreateBlank(W, H);

            Color stoneDark = PixelDraw.Hex("#140d1c");
            Color stoneMid = PixelDraw.Hex("#261a36");
            Color stoneHi = PixelDraw.Hex("#423059");
            Color roofDark = PixelDraw.Hex("#1c0512");
            Color roofMid = PixelDraw.Hex("#450b24");
            Color roofHi = PixelDraw.Hex("#78143c");
            Color winGlow = PixelDraw.Hex("#ff2955");
            Color winCore = PixelDraw.Hex("#ffd4dc");
            Color gold = PixelDraw.Hex("#f59e0b");
            Color iron = PixelDraw.Hex("#0c0712");

            // Main curtain wall & battlements (x=14..82, y=4..42)
            PixelDraw.FillRect(tex, 14, 4, 68, 38, stoneMid);
            PixelDraw.FillRect(tex, 14, 4, 5, 38, stoneDark);
            PixelDraw.FillRect(tex, 77, 4, 5, 38, stoneDark);
            PixelDraw.FillRect(tex, 19, 36, 58, 6, stoneHi);
            // Brick texture accents
            for (int y = 8; y < 38; y += 5)
            {
                for (int x = 18 + (y % 2) * 4; x < 76; x += 9)
                    PixelDraw.FillRect(tex, x, y, 4, 1, stoneDark);
            }
            // Battlements along wall top
            for (int x = 14; x < 82; x += 6)
                PixelDraw.FillRect(tex, x, 42, 4, 4, stoneHi);

            // Left & Right flanking gothic towers (x=8..24 & x=72..88, y=4..66)
            DrawCastleTower(tex, 8, 4, 16, 62, 16, stoneDark, stoneMid, stoneHi, roofDark, roofMid, roofHi, winGlow, winCore, gold);
            DrawCastleTower(tex, 72, 4, 16, 62, 16, stoneDark, stoneMid, stoneHi, roofDark, roofMid, roofHi, winGlow, winCore, gold);

            // Grand central keep (x=31..65, y=4..76) + towering central spire (y=76..98)
            DrawCastleTower(tex, 31, 4, 34, 72, 22, stoneDark, stoneMid, stoneHi, roofDark, roofMid, roofHi, winGlow, winCore, gold);

            // Central grand stained-glass rose window above gate
            PixelDraw.FillCircle(tex, 48, 48, 7.2f, stoneDark);
            PixelDraw.FillCircle(tex, 48, 48, 5.6f, winGlow);
            PixelDraw.FillCircle(tex, 48, 48, 3.0f, winCore);
            PixelDraw.FillRect(tex, 47, 42, 2, 12, iron);
            PixelDraw.FillRect(tex, 42, 47, 12, 2, iron);

            // Glowing crimson open iron archway gate at base center (x=39..57, y=4..26)
            PixelDraw.FillRect(tex, 38, 4, 20, 22, stoneDark);
            PixelDraw.FillCircle(tex, 48, 24, 9.5f, stoneDark);
            PixelDraw.FillRect(tex, 41, 4, 14, 19, winGlow);
            PixelDraw.FillCircle(tex, 48, 22, 7.0f, winGlow);
            PixelDraw.FillRect(tex, 44, 4, 8, 16, winCore);
            PixelDraw.FillCircle(tex, 48, 19, 4.0f, winCore);
            // Open swung gate doors flanking the arch
            PixelDraw.FillRect(tex, 35, 5, 4, 18, iron);
            PixelDraw.FillRect(tex, 57, 5, 4, 18, iron);
            PixelDraw.SetPx(tex, 37, 14, gold);
            PixelDraw.SetPx(tex, 58, 14, gold);

            // Crimson royal banners hanging on keep
            PixelDraw.FillRect(tex, 25, 22, 4, 14, roofHi);
            PixelDraw.FillRect(tex, 26, 22, 2, 12, winGlow);
            PixelDraw.SetPx(tex, 26, 35, gold);
            PixelDraw.FillRect(tex, 67, 22, 4, 14, roofHi);
            PixelDraw.FillRect(tex, 68, 22, 2, 12, winGlow);
            PixelDraw.SetPx(tex, 68, 35, gold);

            PixelDraw.AddPixelOutline(tex, OutlineCol, 2);
            Sprite sp = PixelDraw.ToSprite(tex, 13.5f, new Vector2(0.5f, 0.04f));
            Cache[key] = sp;
            return sp;
        }

        private static void DrawCastleTower(
            Texture2D tex, int x, int y, int w, int h, int spireH,
            Color stoneDark, Color stoneMid, Color stoneHi,
            Color roofDark, Color roofMid, Color roofHi,
            Color winGlow, Color winCore, Color gold)
        {
            PixelDraw.FillRect(tex, x, y, w, h, stoneMid);
            PixelDraw.FillRect(tex, x, y, 3, h, stoneDark);
            PixelDraw.FillRect(tex, x + w - 3, y, 3, h, stoneDark);
            PixelDraw.FillRect(tex, x + 3, y + h - 4, w - 6, 4, stoneHi);

            // Pointed gothic spire roof
            int roofBaseY = y + h;
            for (int r = 0; r < spireH; r++)
            {
                float t = r / Mathf.Max(1f, (float)(spireH - 1));
                int halfW = Mathf.Max(1, Mathf.RoundToInt(Mathf.Lerp(w * 0.56f, 0.6f, t)));
                int cx = x + w / 2;
                PixelDraw.FillRect(tex, cx - halfW, roofBaseY + r, halfW * 2, 1, roofMid);
                PixelDraw.SetPx(tex, cx - halfW, roofBaseY + r, roofDark);
                PixelDraw.SetPx(tex, cx + halfW - 1, roofBaseY + r, roofDark);
                if (halfW > 2)
                    PixelDraw.SetPx(tex, cx - halfW + 1, roofBaseY + r, roofHi);
            }
            // Golden finial tip
            PixelDraw.FillRect(tex, x + w / 2, roofBaseY + spireH, 1, 3, gold);

            // Glowing crimson arched gothic windows
            int winX = x + w / 2 - 2;
            int winY1 = y + h - 18;
            int winY2 = y + h - 34;
            DrawCastleWindow(tex, winX, winY1, winGlow, winCore, stoneDark);
            if (h > 64)
                DrawCastleWindow(tex, winX, winY2, winGlow, winCore, stoneDark);
        }

        private static void DrawCastleWindow(Texture2D tex, int x, int y, Color glow, Color core, Color frame)
        {
            PixelDraw.FillRect(tex, x - 1, y - 1, 6, 9, frame);
            PixelDraw.FillRect(tex, x, y, 4, 7, glow);
            PixelDraw.FillRect(tex, x + 1, y + 1, 2, 5, core);
            PixelDraw.SetPx(tex, x + 1, y + 7, glow);
            PixelDraw.SetPx(tex, x + 2, y + 7, glow);
        }

        public static Sprite GetGroundFissureSprite()
        {
            const string key = "victory_ground_fissure";
            if (Cache.TryGetValue(key, out Sprite cached)) return cached;

            const int W = 76;
            const int H = 22;
            Texture2D tex = PixelDraw.CreateBlank(W, H);

            Color earth = PixelDraw.Hex("#160812");
            Color crack = PixelDraw.Hex("#991b1b");
            Color magma = PixelDraw.Hex("#ff224a");
            Color core = PixelDraw.Hex("#ffd0d8");

            PixelDraw.FillEllipse(tex, 38f, 11f, 34f, 7.5f, earth);
            PixelDraw.FillEllipse(tex, 38f, 11f, 29f, 4.6f, crack);
            PixelDraw.FillEllipse(tex, 38f, 11f, 22f, 2.5f, magma);
            PixelDraw.FillEllipse(tex, 38f, 11f, 12f, 1.3f, core);

            // Jagged fracture arms
            PixelDraw.DrawLine(tex, 6, 11, 20, 15, magma, 1);
            PixelDraw.DrawLine(tex, 56, 7, 70, 12, magma, 1);
            PixelDraw.DrawLine(tex, 18, 6, 30, 10, crack, 1);
            PixelDraw.DrawLine(tex, 46, 12, 60, 16, crack, 1);

            Sprite sp = PixelDraw.ToSprite(tex, 14f, new Vector2(0.5f, 0.5f));
            Cache[key] = sp;
            return sp;
        }

        public static Sprite GetHappyVampireSprite(int variant, int frame)
        {
            int v = WrapIndex(variant, 3);
            int f = WrapIndex(frame, 4);
            string key = $"victory_happy_vamp_{v}_{f}";
            if (Cache.TryGetValue(key, out Sprite cached)) return cached;

            const int W = 28;
            const int H = 34;
            Texture2D tex = PixelDraw.CreateBlank(W, H);

            Color skin = PixelDraw.Hex("#fff0f4");
            Color skinShade = PixelDraw.Hex("#e3c5d1");
            Color coat = v == 0 ? PixelDraw.Hex("#1f122d") : (v == 1 ? PixelDraw.Hex("#2a0b1d") : PixelDraw.Hex("#161a32"));
            Color capeIn = v == 0 ? PixelDraw.Hex("#e11d48") : (v == 1 ? PixelDraw.Hex("#c026d3") : PixelDraw.Hex("#f43f5e"));
            Color hair = v == 0 ? PixelDraw.Hex("#170b24") : (v == 1 ? PixelDraw.Hex("#3b0764") : PixelDraw.Hex("#231538"));
            Color hairHi = v == 0 ? PixelDraw.Hex("#6d28d9") : (v == 1 ? PixelDraw.Hex("#e879f9") : PixelDraw.Hex("#fb7185"));
            Color eyeRed = PixelDraw.Hex("#ff2955");

            DrawGroundShadow(tex, 14f, 2.5f, 6.2f, 1.7f, 0.38f);

            int hop = (f == 1 || f == 3) ? 2 : 0;
            int sway = f == 1 ? 1 : (f == 3 ? -1 : 0);

            // Flowing happy cape
            PixelDraw.FillRect(tex, 6 + sway, 6 + hop, 16, 13, capeIn);
            PixelDraw.FillRect(tex, 6 + sway, 6 + hop, 2, 13, coat);
            PixelDraw.FillRect(tex, 20 + sway, 6 + hop, 2, 13, coat);

            // Running / jumping legs
            int lFoot = 4 + (f == 0 ? 1 : (f == 2 ? 0 : 2));
            int rFoot = 4 + (f == 2 ? 1 : (f == 0 ? 0 : 2));
            PixelDraw.FillRect(tex, 10, lFoot, 3, 6, coat);
            PixelDraw.FillRect(tex, 15, rFoot, 3, 6, coat);

            // Torso
            PixelDraw.FillRect(tex, 9, 10 + hop, 10, 9, coat);
            PixelDraw.FillRect(tex, 13, 13 + hop, 2, 5, Color.white);
            PixelDraw.SetPx(tex, 13, 16 + hop, capeIn);

            // Cheerful raised arms!
            int armUp = (f == 1 || f == 3) ? 3 : 1;
            PixelDraw.DrawLine(tex, 9, 17 + hop, 5, 19 + hop + armUp, coat, 2);
            PixelDraw.FillRect(tex, 4, 20 + hop + armUp, 2, 2, skin);
            PixelDraw.DrawLine(tex, 18, 17 + hop, 22, 19 + hop + armUp, coat, 2);
            PixelDraw.FillRect(tex, 22, 20 + hop + armUp, 2, 2, skin);

            // Head & joyful grin
            DrawRoundedHead(tex, 9, 19 + hop, 10, 9, skin, skinShade, Color.white);
            PixelDraw.FillRect(tex, 11, 23 + hop, 2, 2, eyeRed);
            PixelDraw.FillRect(tex, 15, 23 + hop, 2, 2, eyeRed);
            PixelDraw.FillRect(tex, 12, 20 + hop, 4, 1, capeIn); // happy smile!
            PixelDraw.SetPx(tex, 12, 20 + hop, Color.white); // tiny fang
            PixelDraw.SetPx(tex, 15, 20 + hop, Color.white);

            // Hair
            PixelDraw.FillRect(tex, 8, 26 + hop, 12, 4, hair);
            PixelDraw.FillRect(tex, 10, 29 + hop, 8, 2, hair);
            PixelDraw.FillRect(tex, 11, 28 + hop, 4, 1, hairHi);

            PixelDraw.AddPixelOutline(tex, OutlineCol, 1);
            Sprite sp = PixelDraw.ToSprite(tex, 25f, new Vector2(0.5f, 0.08f));
            Cache[key] = sp;
            return sp;
        }

        public static Sprite GetBlackRoseBloomSprite(int stage)
        {
            int s = Mathf.Clamp(stage, 0, 2);
            string key = $"victory_black_rose_{s}";
            if (Cache.TryGetValue(key, out Sprite cached)) return cached;

            const int W = 24;
            const int H = 24;
            Texture2D tex = PixelDraw.CreateBlank(W, H);

            Color stem = PixelDraw.Hex("#14532d");
            Color leaf = PixelDraw.Hex("#15803d");
            Color petalDark = PixelDraw.Hex("#090610");
            Color petalMid = PixelDraw.Hex("#1d1028");
            Color petalEdge = PixelDraw.Hex("#7f1d3a");
            Color crimsonCore = PixelDraw.Hex("#e11d48");
            Color sparkle = PixelDraw.Hex("#fda4af");

            // Cracked ground base & thorny stem
            PixelDraw.FillEllipse(tex, 12f, 3.2f, 5.2f, 1.8f, petalDark);
            int stemH = s == 0 ? 6 : (s == 1 ? 10 : 12);
            PixelDraw.FillRect(tex, 11, 3, 2, stemH, stem);
            if (s >= 1)
            {
                PixelDraw.FillRect(tex, 8, 6, 3, 2, leaf);
                PixelDraw.FillRect(tex, 13, 8, 3, 2, leaf);
            }

            // Black velvet rose blossom with subtle crimson glow rim
            float r = s == 0 ? 3.0f : (s == 1 ? 4.8f : 6.4f);
            float cy = 4f + stemH;
            PixelDraw.FillCircle(tex, 12f, cy, r, petalEdge);
            PixelDraw.FillCircle(tex, 12f, cy, Mathf.Max(1.8f, r - 1.0f), petalDark);
            PixelDraw.FillCircle(tex, 12f, cy + 0.5f, Mathf.Max(1.2f, r - 2.2f), petalMid);
            if (s >= 1)
            {
                PixelDraw.FillCircle(tex, 12f, cy + 0.5f, s == 2 ? 2.1f : 1.3f, crimsonCore);
                PixelDraw.SetPx(tex, 12, Mathf.RoundToInt(cy + 1f), sparkle);
            }

            PixelDraw.AddPixelOutline(tex, OutlineCol, 1);
            Sprite sp = PixelDraw.ToSprite(tex, 22f, new Vector2(0.5f, 0.12f));
            Cache[key] = sp;
            return sp;
        }

        public static Sprite GetWoodSplinterSprite()
        {
            const string key = "victory_wood_splinter";
            if (Cache.TryGetValue(key, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(14, 10);
            Color woodDark = PixelDraw.Hex("#451a03");
            Color woodMid = PixelDraw.Hex("#92400e");
            Color woodHi = PixelDraw.Hex("#d97706");
            PixelDraw.DrawLine(tex, 2, 2, 11, 7, woodDark, 3);
            PixelDraw.DrawLine(tex, 3, 3, 10, 6, woodMid, 2);
            PixelDraw.SetPx(tex, 6, 5, woodHi);
            Sprite sp = PixelDraw.ToSprite(tex, 24f, new Vector2(0.5f, 0.5f));
            Cache[key] = sp;
            return sp;
        }

        public static Sprite GetRedFountainJetSprite(int frame)
        {
            int f = WrapIndex(frame, 4);
            string key = $"victory_red_fountain_jet_{f}";
            if (Cache.TryGetValue(key, out Sprite cached)) return cached;

            const int W = 34;
            const int H = 42;
            Texture2D tex = PixelDraw.CreateBlank(W, H);

            Color redDark = PixelDraw.Hex("#991b1b");
            Color redMid = PixelDraw.Hex("#ef1d42");
            Color redHi = PixelDraw.Hex("#ff6b8b");
            Color foam = PixelDraw.Hex("#ffe4e6");

            int hBoost = (f == 1 || f == 3) ? 3 : 0;
            // Central rising crimson water column
            PixelDraw.FillRect(tex, 14, 3, 6, 26 + hBoost, redMid);
            PixelDraw.FillRect(tex, 15, 4, 4, 24 + hBoost, redHi);
            PixelDraw.FillRect(tex, 16, 6, 2, 20 + hBoost, foam);

            // Cascading crimson arcs spraying left & right
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 12; i++)
                {
                    float u = i / 11f;
                    int px = 17 + Mathf.RoundToInt(side * (2f + u * 12f));
                    int py = Mathf.RoundToInt((28f + hBoost) + Mathf.Sin(u * Mathf.PI) * 7f - u * u * 23f);
                    PixelDraw.FillCircle(tex, px, py, u < 0.5f ? 2.1f : 1.5f, u < 0.35f ? redHi : redMid);
                    if ((i + f) % 3 == 0)
                        PixelDraw.SetPx(tex, px, py + 1, foam);
                }
            }

            // Crimson splash pool at base
            PixelDraw.FillEllipse(tex, 17f, 4.5f, 13f + (f % 2), 3.4f, redDark);
            PixelDraw.FillEllipse(tex, 17f, 4.8f, 10f, 2.2f, redMid);
            PixelDraw.FillEllipse(tex, 17f, 5.2f, 5.5f, 1.2f, redHi);

            Sprite sp = PixelDraw.ToSprite(tex, 18f, new Vector2(0.5f, 0.10f));
            Cache[key] = sp;
            return sp;
        }

        public static Sprite GetSolarConvergeBeamSprite()
        {
            const string key = "victory_solar_converge_beam";
            if (Cache.TryGetValue(key, out Sprite cached)) return cached;

            const int W = 22;
            const int H = 96;
            Texture2D tex = PixelDraw.CreateBlank(W, H);
            for (int y = 0; y < H; y++)
            {
                float vy = y / (float)(H - 1);
                float endFade = Mathf.Clamp01(vy * 5f) * Mathf.Clamp01((1f - vy) * 4f);
                for (int x = 0; x < W; x++)
                {
                    float dx = Mathf.Abs(x - (W - 1) * 0.5f) / (W * 0.5f);
                    float core = Mathf.Clamp01(1f - dx);
                    float a = Mathf.Pow(core, 1.8f) * endFade * 0.92f;
                    if (a > 0.01f)
                    {
                        Color col = Color.Lerp(new Color(1f, 0.72f, 0.22f, a), new Color(1f, 0.98f, 0.84f, a), core * core);
                        tex.SetPixel(x, y, col);
                    }
                }
            }
            tex.Apply();
            Sprite sp = PixelDraw.ToSprite(tex, 14f, new Vector2(0.5f, 0.04f));
            Cache[key] = sp;
            return sp;
        }
    }
}
