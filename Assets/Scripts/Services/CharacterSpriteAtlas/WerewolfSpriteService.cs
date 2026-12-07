using UnityEngine;
using static CrimsonCampus.CharacterSpriteCommon;

namespace CrimsonCampus
{
    /// <summary>
    /// Procedural dark-gothic pixel-art sprites for Werewolf and Werewolf Alpha (52x54 @ 28 ppu).
    /// </summary>
    internal static class WerewolfSpriteService
    {
        private const int TexW = 52;
        private const int TexH = 54;
        private const float Ppu = 28f;
        private static readonly Vector2 Pivot = new Vector2(0.5f, 0.08f);

        private readonly struct WolfPalette
        {
            public readonly Color FurDeep, FurDark, FurMid, FurLight, FurRim, FurAccent;
            public readonly Color EarInner, MawDark, MawRed, EyeOuter, EyeCore, EyeHot;
            public readonly Color ClawShade, ClawMid, ClawHi, BoneDark, BoneMid, BoneHi;
            public readonly Color BloodDark, BloodBright, ScarCore, SlashOuter, SlashCore;

            public WolfPalette(bool isAlpha)
            {
                FurDeep = PixelDraw.Hex(isAlpha ? "#100a14" : "#12111b");
                FurDark = PixelDraw.Hex(isAlpha ? "#1f1424" : "#222333");
                FurMid = PixelDraw.Hex(isAlpha ? "#381d33" : "#393c52");
                FurLight = PixelDraw.Hex(isAlpha ? "#6b2238" : "#646b87");
                FurRim = PixelDraw.Hex(isAlpha ? "#b91c1c" : "#a8b2cc");
                FurAccent = PixelDraw.Hex(isAlpha ? "#f43f5e" : "#cbd5e1");
                EarInner = PixelDraw.Hex(isAlpha ? "#e11d48" : "#9f1239");
                MawDark = PixelDraw.Hex(isAlpha ? "#3b0613" : "#580a1d");
                MawRed = PixelDraw.Hex(isAlpha ? "#ef4444" : "#dc2626");
                EyeOuter = PixelDraw.Hex(isAlpha ? "#ef4444" : "#d97706");
                EyeCore = PixelDraw.Hex(isAlpha ? "#fef08a" : "#fde047");
                EyeHot = PixelDraw.Hex(isAlpha ? "#ffffff" : "#fffbeb");
                ClawShade = PixelDraw.Hex("#94a3b8");
                ClawMid = PixelDraw.Hex("#e2e8f0");
                ClawHi = PixelDraw.Hex("#ffffff");
                BoneDark = PixelDraw.Hex("#94a3b8");
                BoneMid = PixelDraw.Hex("#e2e8f0");
                BoneHi = PixelDraw.Hex("#f8fafc");
                BloodDark = PixelDraw.Hex(isAlpha ? "#b91c1c" : "#991b1b");
                BloodBright = PixelDraw.Hex(isAlpha ? "#f43f5e" : "#ef4444");
                ScarCore = PixelDraw.Hex("#fda4af");
                SlashOuter = PixelDraw.Hex(isAlpha ? "#dc2626" : "#f59e0b");
                SlashCore = PixelDraw.Hex(isAlpha ? "#ffe4e6" : "#fef9c3");
            }
        }

        public static Sprite GetWerewolfSprite(int frame, bool isLunging = false, int powerTier = 0) => BuildWerewolfSprite(frame, isLunging, false, powerTier);
        public static Sprite GetWerewolfAlphaSprite(int frame, bool isLunging = false, int powerTier = 0) => BuildWerewolfSprite(frame, isLunging, true, powerTier);
        public static Sprite GetWerewolfLungeSprite(int frame = 0, int powerTier = 0) => GetWerewolfSprite(frame, true, powerTier);

        private static Sprite BuildWerewolfSprite(int frame, bool isLunging, bool isAlpha, int powerTier)
        {
            int f = WrapIndex(frame, 4);
            int tier = Mathf.Clamp(powerTier, 0, 2);
            string key = isAlpha ? $"werewolf_alpha_v2_{f}_{isLunging}_t{tier}" : $"werewolf_v2_{f}_{isLunging}_t{tier}";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(TexW, TexH);
            WolfPalette p = new WolfPalette(isAlpha);

            int bob = isLunging ? (f == 0 ? -3 : (f == 1 ? -4 : (f == 2 ? -2 : -3))) : (f == 1 ? 2 : (f == 3 ? 1 : 0));
            int sway = isLunging ? (f == 1 ? 1 : (f == 3 ? -1 : 0)) : (f == 1 ? -1 : (f == 3 ? 1 : 0));

            // 1. Soft ground shadow below outline cutoff (y < 6)
            float shadowRx = isLunging ? (isAlpha ? 18.5f : 17.0f) : (isAlpha ? 15.2f : 14.0f);
            DrawGroundShadow(tex, 26f + sway * 0.4f, 3.5f, shadowRx, 2.7f, isAlpha ? 0.54f : 0.48f);

            // 2-6. Layered lycanthrope anatomy: tail -> hind legs -> torso/mane -> forearms -> wolf head
            DrawTail(tex, p, f, bob, isLunging, isAlpha);
            DrawHindLegs(tex, p, f, bob, sway, isLunging, isAlpha);
            DrawTorsoAndMane(tex, p, f, bob, sway, isLunging, isAlpha, tier);
            DrawForearms(tex, p, f, bob, sway, isLunging, isAlpha, tier);
            int headY = (isLunging ? 29 : 31) + bob;
            DrawWolfHead(tex, p, f, headY, sway, isLunging, isAlpha, tier);

            // 7-8. Crisp 1px gothic outline over opaque body (y >= 6), then luminous post-outline VFX
            PixelDraw.AddPixelOutline(tex, OutlineCol, 6);
            DrawPostOutlineVfx(tex, p, f, bob, headY, sway, isLunging, isAlpha, tier);

            Sprite sp = PixelDraw.ToSprite(tex, Ppu, Pivot);
            SpriteCache[key] = sp;
            return sp;
        }

        private static void DrawTail(Texture2D tex, WolfPalette p, int f, int bob, bool isLunging, bool isAlpha)
        {
            float baseX = 18f, baseY = 17f + bob;
            float midX, midY, tipX, tipY;
            if (isLunging)
            {
                float lash = f == 0 ? 3f : (f == 1 ? 6f : (f == 2 ? 4f : 1f));
                midX = 10f; midY = 19f + bob + lash * 0.5f;
                tipX = 4.5f; tipY = 23f + bob + lash;
            }
            else
            {
                float wave = f == 0 ? 0f : (f == 1 ? 5f : (f == 2 ? 2f : -2f));
                midX = 10.5f + (f == 2 ? 1.5f : 0f); midY = 18.5f + bob + wave * 0.45f;
                tipX = f == 2 ? 7.5f : 5.0f; tipY = 21.5f + bob + wave;
            }

            PixelArtShapes.DrawTaperedLine(tex, baseX, baseY, midX, midY, 3.0f, 3.4f, p.FurDark);
            PixelArtShapes.DrawTaperedLine(tex, midX, midY, tipX, tipY, 3.2f, 1.4f, p.FurMid);
            PixelArtShapes.FillShadedEllipse(tex, midX, midY + 0.6f, 3.6f, 2.5f, p.FurDark, p.FurMid, p.FurLight);
            PixelArtShapes.FillTriangle(tex, midX - 2f, midY + 2f, tipX - 1f, tipY + 1.5f, midX + 1.5f, midY + 3.2f, p.FurLight);
            PixelArtShapes.FillTriangle(tex, tipX + 2.5f, tipY - 0.5f, tipX - 1.2f, tipY + 1.4f, tipX + 1.2f, tipY + 2.6f, p.FurRim);
            if (isAlpha) PixelDraw.SetPx(tex, Mathf.RoundToInt(tipX), Mathf.RoundToInt(tipY + 1f), p.FurAccent);
        }

        private static void DrawHindLegs(Texture2D tex, WolfPalette p, int f, int bob, int sway, bool isLunging, bool isAlpha)
        {
            int lPawX, rPawX, lPawY, rPawY;
            if (isLunging)
            {
                int spread = (f == 1 || f == 2) ? 2 : 0;
                lPawX = 12 - spread; rPawX = 40 + spread;
                lPawY = 8 + (f == 2 ? 1 : 0); rPawY = 8 + (f == 1 ? 1 : 0);
            }
            else
            {
                lPawX = f == 1 ? 14 : (f == 3 ? 17 : 15);
                rPawX = f == 3 ? 38 : (f == 1 ? 35 : 37);
                lPawY = f == 1 ? 11 : (f == 3 ? 9 : 8);
                rPawY = f == 3 ? 11 : (f == 1 ? 9 : 8);
            }

            DrawSingleHindLeg(tex, p, 20f + sway, 19f + bob, lPawX, lPawY, -1, isAlpha);
            DrawSingleHindLeg(tex, p, 32f + sway, 19f + bob, rPawX, rPawY, 1, isAlpha);
        }

        private static void DrawSingleHindLeg(Texture2D tex, WolfPalette p, float hipX, float hipY, int pawX, int pawY, int side, bool isAlpha)
        {
            float kneeX = hipX + side * (isAlpha ? 5.2f : 4.5f);
            float kneeY = hipY - 3.5f;
            float hockX = pawX + side * 2.4f;
            float hockY = pawY + 5.0f;

            // Muscular upper thigh & angled digitigrade shank (knee -> hock -> ankle)
            PixelArtShapes.FillShadedEllipse(tex, (hipX + kneeX) * 0.5f, (hipY + kneeY) * 0.5f, isAlpha ? 4.4f : 4.0f, 4.6f, p.FurDeep, p.FurDark, p.FurMid);
            PixelArtShapes.DrawTaperedLine(tex, kneeX, kneeY, hockX, hockY, 2.7f, 1.9f, p.FurDark);
            PixelArtShapes.DrawTaperedLine(tex, kneeX - side * 0.5f, kneeY + 0.5f, hockX - side * 0.4f, hockY + 0.3f, 1.6f, 1.0f, p.FurMid);
            PixelArtShapes.DrawTaperedLine(tex, hockX, hockY, pawX, pawY + 1.6f, 2.0f, 1.8f, p.FurDark);
            PixelArtShapes.DrawTaperedLine(tex, hockX - side * 0.5f, hockY, pawX - side * 0.3f, pawY + 2.0f, 1.1f, 0.9f, p.FurLight);
            PixelArtShapes.FillTriangle(tex, hockX, hockY + 1.5f, hockX + side * 3.0f, hockY + 0.5f, hockX, hockY - 1.5f, p.FurMid);

            // Sculpted clawed paw (lowest opaque pixel at y = pawY - 1 >= 7)
            PixelArtShapes.FillShadedEllipse(tex, pawX + side * 0.5f, pawY + 1.2f, 3.4f, 1.9f, p.FurDeep, p.FurDark, p.FurMid);
            for (int c = -1; c <= 1; c++)
            {
                int cx = pawX + c * 2 + (side > 0 ? 1 : -1);
                PixelDraw.SetPx(tex, cx, pawY, p.ClawMid);
                PixelDraw.SetPx(tex, cx, pawY - 1, isAlpha ? p.BloodBright : p.ClawHi);
                PixelDraw.SetPx(tex, cx - side, pawY + 1, p.ClawShade);
            }
        }

        private static void DrawTorsoAndMane(Texture2D tex, WolfPalette p, int f, int bob, int sway, bool isLunging, bool isAlpha, int tier)
        {
            float cx = 26f + sway;
            int waistY = 15 + bob;
            int chestY = 25 + bob;
            float wExtra = isAlpha ? 1.4f : 0f;

            // Narrow tapered beast waist -> broad barrel chest & bulging deltoids
            PixelArtShapes.FillShadedTrapezoid(tex, waistY, cx - 5.5f - wExtra * 0.4f, cx + 5.5f + wExtra * 0.4f, chestY + 2, cx - 10.5f - wExtra, cx + 10.5f + wExtra, p.FurDeep, p.FurDark, p.FurMid);
            PixelArtShapes.FillShadedEllipse(tex, cx, chestY + 2.5f, 11.6f + wExtra, 7.6f + (isAlpha ? 0.6f : 0f), p.FurDark, p.FurMid, p.FurLight);

            float shY = chestY + (isLunging ? 4.2f : 5.0f);
            int maneBounce = (f == 1 || f == 3) ? 1 : 0;

            for (int side = -1; side <= 1; side += 2)
            {
                PixelArtShapes.FillShadedEllipse(tex, cx + side * (10.2f + wExtra), shY, 4.8f + wExtra * 0.5f, 4.4f, p.FurDeep, p.FurDark, p.FurMid);

                // Jagged shoulder & dorsal mane spikes
                float sx = cx + side * (9.5f + wExtra);
                PixelArtShapes.FillTriangle(tex, sx - side * 2f, shY + 1f, sx + side * (isAlpha ? 5.2f : 3.8f), shY + 4.5f + maneBounce, sx + side * 1.5f, shY - 1.8f, p.FurDark);
                PixelArtShapes.FillTriangle(tex, sx - side * 0.5f, shY + 2.2f, sx + side * (isAlpha ? 4.4f : 3.2f), shY + 4.2f + maneBounce, sx + side * 1.2f, shY + 0.5f, p.FurRim);

                float nx = cx + side * (6.2f + wExtra * 0.5f);
                PixelArtShapes.FillTriangle(tex, nx - side * 2.2f, shY + 3.2f, nx + side * 2.5f, shY + (isAlpha ? 9.5f : 7.8f) + maneBounce, nx + side * 2.4f, shY + 2.0f, p.FurMid);
                PixelArtShapes.DrawTaperedLine(tex, nx, shY + 4.5f, nx + side * 2.1f, shY + (isAlpha ? 8.8f : 7.2f) + maneBounce, 1.0f, 0.4f, isAlpha ? p.FurAccent : p.FurRim);

                if (!isAlpha && tier >= 2)
                {
                    // Crimson mane tips on shoulder and neck spikes for Tier 2 Werewolf
                    Color maneCrim = PixelDraw.Hex("#e11d48");
                    Color maneRose = PixelDraw.Hex("#f43f5e");
                    PixelArtShapes.DrawTaperedLine(tex, sx + side * 1.4f, shY + 2.6f, sx + side * 3.6f, shY + 4.3f + maneBounce, 0.9f, 0.4f, maneCrim);
                    PixelDraw.SetPx(tex, Mathf.RoundToInt(sx + side * 3.4f), Mathf.RoundToInt(shY + 4.2f + maneBounce), maneRose);
                    PixelArtShapes.DrawTaperedLine(tex, nx + side * 0.8f, shY + 5.6f, nx + side * 2.3f, shY + 7.6f + maneBounce, 0.8f, 0.4f, maneCrim);
                    PixelDraw.SetPx(tex, Mathf.RoundToInt(nx + side * 2.2f), Mathf.RoundToInt(shY + 7.5f + maneBounce), maneRose);
                }
                else if (isAlpha && tier >= 1)
                {
                    // Red-gold runic marks along Alpha mane for Tier 1+
                    Color runeGold = PixelDraw.Hex("#f59e0b");
                    Color runeRed = PixelDraw.Hex("#ef4444");
                    int rx = Mathf.RoundToInt(nx + side * 0.5f);
                    int ry = Mathf.RoundToInt(shY + 5.2f + maneBounce);
                    PixelDraw.DrawLine(tex, rx, ry, rx + side * 2, ry + 2, runeRed, 1);
                    PixelDraw.SetPx(tex, rx + side, ry + 1, runeGold);
                    PixelDraw.SetPx(tex, Mathf.RoundToInt(sx + side * 2.0f), Mathf.RoundToInt(shY + 2.5f + maneBounce), runeGold);
                    PixelDraw.SetPx(tex, Mathf.RoundToInt(sx + side * 3.0f), Mathf.RoundToInt(shY + 3.5f + maneBounce), runeRed);
                }
            }

            // Central dorsal hump & shaggy V-shaped chest fur ruff
            PixelArtShapes.FillTriangle(tex, cx - 4f, shY + 5f, cx, shY + (isAlpha ? 11.5f : 9.5f) + maneBounce, cx + 4f, shY + 5f, p.FurDark);
            if (!isAlpha && tier >= 2)
            {
                Color maneRose = PixelDraw.Hex("#f43f5e");
                PixelArtShapes.DrawTaperedLine(tex, cx, shY + 7.2f, cx, shY + 9.5f + maneBounce, 0.9f, 0.4f, maneRose);
            }
            PixelArtShapes.FillShadedEllipse(tex, cx, chestY + 2.0f, 5.6f, 4.6f, p.FurMid, p.FurLight, p.FurRim);
            PixelArtShapes.FillTriangle(tex, cx - 4.5f, chestY + 1f, cx, chestY - 5.2f, cx + 4.5f, chestY + 1f, p.FurLight);
            PixelArtShapes.FillTriangle(tex, cx - 2.6f, chestY + 2f, cx, chestY - 3.6f, cx + 2.6f, chestY + 2f, p.FurRim);
            PixelArtShapes.FillTriangle(tex, cx - 5.2f, chestY + 2.5f, cx - 2.8f, chestY - 3.2f, cx - 1.2f, chestY + 1.5f, p.FurMid);
            PixelArtShapes.FillTriangle(tex, cx + 5.2f, chestY + 2.5f, cx + 2.8f, chestY - 3.2f, cx + 1.2f, chestY + 1.5f, p.FurMid);

            // Sinewy ribcage shadows
            PixelDraw.DrawLine(tex, Mathf.RoundToInt(cx - 7f), waistY + 4, Mathf.RoundToInt(cx - 4f), waistY + 2, p.FurDeep);
            PixelDraw.DrawLine(tex, Mathf.RoundToInt(cx + 7f), waistY + 4, Mathf.RoundToInt(cx + 4f), waistY + 2, p.FurDeep);

            if (!isAlpha)
            {
                if (tier >= 1)
                {
                    // Vivid glowing battle scar across chest for Tier 1+ Werewolf
                    Color scarOuter = tier >= 2 ? PixelDraw.Hex("#e11d48") : PixelDraw.Hex("#f97316");
                    Color scarHi = tier >= 2 ? PixelDraw.Hex("#f43f5e") : PixelDraw.Hex("#fb923c");
                    Color scarSpark = PixelDraw.Hex("#fef08a");
                    int scX = Mathf.RoundToInt(cx);
                    int scY = chestY + 3;
                    PixelDraw.DrawLine(tex, scX - 3, scY, scX + 3, scY - 4, scarOuter, 2);
                    PixelDraw.DrawLine(tex, scX - 3, scY, scX + 2, scY - 3, scarHi, 1);
                    PixelDraw.SetPx(tex, scX - 1, scY - 1, scarSpark);
                    PixelDraw.SetPx(tex, scX, scY - 2, scarSpark);
                }
                return;
            }

            // Alpha bone-white shoulder & collar spikes
            for (int side = -1; side <= 1; side += 2)
            {
                float bx = cx + side * 10.0f, by = shY + 2.5f;
                PixelArtShapes.FillTriangle(tex, bx - side * 1.4f, by + 0.5f, bx + side * 4.8f, by + 6.5f + maneBounce, bx + side * 2.0f, by - 1.2f, p.BoneDark);
                PixelArtShapes.FillTriangle(tex, bx - side * 0.4f, by + 0.8f, bx + side * 4.5f, by + 6.3f + maneBounce, bx + side * 1.3f, by + 0.2f, p.BoneMid);
                PixelDraw.SetPx(tex, Mathf.RoundToInt(bx + side * 4.2f), Mathf.RoundToInt(by + 5.8f + maneBounce), p.BoneHi);

                float ix = cx + side * 7.2f;
                PixelArtShapes.FillTriangle(tex, ix - side * 1.0f, by + 2.5f, ix + side * 2.2f, by + 7.2f + maneBounce, ix + side * 1.4f, by + 1.8f, p.BoneMid);
                PixelDraw.SetPx(tex, Mathf.RoundToInt(ix + side * 2.0f), Mathf.RoundToInt(by + 6.8f + maneBounce), p.BoneHi);
            }

            // Alpha glowing crimson battle scars slashing across chest
            int scXa = Mathf.RoundToInt(cx), scYa = chestY + 4;
            for (int s = 0; s < 3; s++)
            {
                int ox = -4 + s * 2, oy = -s * 2;
                PixelDraw.DrawLine(tex, scXa + ox, scYa + oy, scXa + ox + 6, scYa + oy - 5, p.BloodDark, 2);
                PixelDraw.DrawLine(tex, scXa + ox, scYa + oy, scXa + ox + 5, scYa + oy - 4, p.BloodBright, 1);
                PixelDraw.SetPx(tex, scXa + ox + 2, scYa + oy - 2, p.ScarCore);
                PixelDraw.SetPx(tex, scXa + ox + 3, scYa + oy - 3, p.ScarCore);
            }
            if (tier >= 1)
            {
                // Gold-red runic sigil pulse at center of Alpha chest scars
                PixelDraw.SetPx(tex, scXa, scYa - 2, PixelDraw.Hex("#f59e0b"));
                PixelDraw.SetPx(tex, scXa + 1, scYa - 3, PixelDraw.Hex("#fde047"));
            }
        }

        private static void DrawForearms(Texture2D tex, WolfPalette p, int f, int bob, int sway, bool isLunging, bool isAlpha, int tier)
        {
            float cx = 26f + sway;
            float shY = 29f + bob;
            float shOff = isAlpha ? 12.2f : 11.2f;

            if (!isLunging)
            {
                int lSwingY = f == 0 ? 0 : (f == 1 ? -1 : (f == 2 ? 1 : 3));
                int rSwingY = f == 0 ? 1 : (f == 1 ? 3 : (f == 2 ? 0 : -1));
                float lOut = f == 1 ? 1.5f : (f == 3 ? -0.8f : 0.4f);
                float rOut = f == 3 ? 1.5f : (f == 1 ? -0.8f : 0.4f);

                DrawSingleForearm(tex, p, cx - shOff, shY, cx - shOff - 3.6f - lOut, 21f + bob + lSwingY * 0.6f, cx - shOff - 2.6f - lOut, 13.5f + bob + lSwingY, -1, -100f, isAlpha, tier);
                DrawSingleForearm(tex, p, cx + shOff, shY, cx + shOff + 3.6f + rOut, 21f + bob + rSwingY * 0.6f, cx + shOff + 2.6f + rOut, 13.5f + bob + rSwingY, 1, -80f, isAlpha, tier);
                return;
            }

            // 4-frame ferocious lunge: f=0 wide coil, f=1 sweeping slash, f=2 full rend, f=3 follow-through
            float elbDx = f == 0 ? 16.0f : (f == 1 ? 16.5f : (f == 2 ? 15.8f : 15.2f));
            float elbY = shY - (f == 0 ? 1.5f : (f == 1 ? 3.5f : (f == 2 ? 4.0f : 5.5f)));
            float handDx = f == 0 ? 18.5f : (f == 1 ? 11.5f : (f == 2 ? 19.0f : 16.0f));
            float handY = f == 0 ? shY + 2.5f : (f == 1 ? 18.5f + bob : (f == 2 ? 16.5f + bob : 14.5f + bob));
            float rClawAng = f == 0 ? 32f : (f == 1 ? -135f : (f == 2 ? -38f : -65f));
            float lClawAng = 180f - rClawAng;

            DrawSingleForearm(tex, p, cx - shOff, shY, cx - elbDx, elbY, cx - handDx, handY, -1, lClawAng, isAlpha, tier);
            DrawSingleForearm(tex, p, cx + shOff, shY, cx + elbDx, elbY, cx + handDx, handY, 1, rClawAng, isAlpha, tier);
        }

        private static void DrawSingleForearm(
            Texture2D tex, WolfPalette p, float shX, float shY, float elbX, float elbY,
            float handX, float handY, int side, float clawDeg, bool isAlpha, int tier)
        {
            float bulk = isAlpha ? 0.5f : 0f;
            PixelArtShapes.DrawTaperedLine(tex, shX, shY, elbX, elbY, 3.2f + bulk, 2.7f + bulk, p.FurDark);
            PixelArtShapes.DrawTaperedLine(tex, shX - side * 0.4f, shY + 0.5f, elbX - side * 0.4f, elbY + 0.4f, 1.9f + bulk * 0.5f, 1.5f, p.FurMid);
            PixelArtShapes.FillTriangle(tex, elbX, elbY + 1.5f, elbX + side * 3.4f, elbY + 0.5f, elbX, elbY - 1.6f, p.FurMid);
            PixelDraw.SetPx(tex, Mathf.RoundToInt(elbX + side * 2.8f), Mathf.RoundToInt(elbY + 0.5f), p.FurRim);

            PixelArtShapes.DrawTaperedLine(tex, elbX, elbY, handX, handY, 2.8f + bulk, 2.2f + bulk * 0.5f, p.FurDark);
            PixelArtShapes.DrawTaperedLine(tex, elbX - side * 0.3f, elbY + 0.4f, handX - side * 0.2f, handY + 0.4f, 1.6f, 1.2f, p.FurLight);
            PixelArtShapes.FillShadedEllipse(tex, handX, handY, 2.8f + bulk * 0.4f, 2.4f + bulk * 0.3f, p.FurDeep, p.FurDark, p.FurMid);

            // 3 splayed razor claws (upgraded glowing claw tiers at powerTier >= 1)
            float clawLen = isAlpha ? 5.2f : 4.5f;
            Color clawBaseCol = p.ClawMid;
            Color clawOuterCol = isAlpha ? p.BloodDark : p.ClawHi;
            Color clawTipCol = isAlpha ? p.BloodBright : p.ClawHi;

            if (!isAlpha && tier == 1)
            {
                clawBaseCol = PixelDraw.Hex("#fb923c");
                clawOuterCol = PixelDraw.Hex("#f97316");
                clawTipCol = PixelDraw.Hex("#fde047");
            }
            else if (!isAlpha && tier >= 2)
            {
                clawBaseCol = PixelDraw.Hex("#ef4444");
                clawOuterCol = PixelDraw.Hex("#fef08a");
                clawTipCol = Color.white;
            }
            else if (isAlpha && tier >= 1)
            {
                clawBaseCol = PixelDraw.Hex("#e11d48");
                clawOuterCol = PixelDraw.Hex("#f43f5e");
                clawTipCol = PixelDraw.Hex("#fff1f2");
            }

            for (int c = -1; c <= 1; c++)
            {
                float ang = (clawDeg + c * 22f) * Mathf.Deg2Rad;
                float bx = handX + Mathf.Cos(ang) * 1.4f;
                float by = handY + Mathf.Sin(ang) * 1.4f;
                float tx = Mathf.Clamp(handX + Mathf.Cos(ang) * (1.5f + clawLen), 3f, TexW - 4f);
                float ty = Mathf.Clamp(handY + Mathf.Sin(ang) * (1.5f + clawLen), 7f, TexH - 4f);
                float mx = Mathf.Lerp(bx, tx, 0.55f), my = Mathf.Lerp(by, ty, 0.55f);

                PixelArtShapes.DrawTaperedLine(tex, bx, by, mx, my, 0.85f, 0.65f, clawBaseCol);
                PixelArtShapes.DrawTaperedLine(tex, mx, my, tx, ty, 0.65f, 0.35f, clawOuterCol);
                PixelDraw.SetPx(tex, Mathf.RoundToInt(tx), Mathf.RoundToInt(ty), clawTipCol);
                PixelDraw.SetPx(tex, Mathf.RoundToInt(bx), Mathf.RoundToInt(by), p.ClawShade);
            }
        }

        private static void DrawWolfHead(Texture2D tex, WolfPalette p, int f, int headY, int sway, bool isLunging, bool isAlpha, int tier)
        {
            float cx = 26f + sway;
            int hx = Mathf.RoundToInt(cx);

            // Tall jagged pointed wolf ears with crimson inner cavity
            for (int side = -1; side <= 1; side += 2)
            {
                float ex = cx + side * 6.0f;
                float tipX = cx + side * (isAlpha ? 10.5f : 9.2f);
                float tipY = headY + (isAlpha ? 17.0f : 15.8f);
                PixelArtShapes.FillTriangle(tex, ex - side * 2.2f, headY + 8.5f, tipX, tipY, ex + side * 3.0f, headY + 7.5f, p.FurDark);
                PixelArtShapes.DrawTaperedLine(tex, ex - side * 1.6f, headY + 9.2f, tipX, tipY, 1.0f, 0.45f, p.FurMid);
                PixelArtShapes.FillTriangle(tex, ex - side * 0.5f, headY + 9.0f, Mathf.Lerp(ex, tipX, 0.72f), Mathf.Lerp(headY + 9f, tipY, 0.72f), ex + side * 1.6f, headY + 8.8f, p.EarInner);
                PixelDraw.SetPx(tex, Mathf.RoundToInt(tipX), Mathf.RoundToInt(tipY), isAlpha ? p.FurAccent : p.FurRim);
                PixelDraw.SetPx(tex, Mathf.RoundToInt(ex + side * 0.4f), headY + 9, p.FurRim);
                if (!isAlpha && tier >= 2)
                {
                    PixelDraw.SetPx(tex, Mathf.RoundToInt(tipX), Mathf.RoundToInt(tipY), PixelDraw.Hex("#f43f5e"));
                }
            }

            // Sculpted cranium, forehead tufts & spiky cheek ruffs
            PixelArtShapes.FillShadedEllipse(tex, cx, headY + 5.6f, 8.6f, 5.8f, p.FurDeep, p.FurDark, p.FurMid);
            PixelArtShapes.FillShadedTrapezoid(tex, headY + 1, cx - 6.8f, cx + 6.8f, headY + 9, cx - 7.8f, cx + 7.8f, p.FurDark, p.FurMid, p.FurLight);
            PixelArtShapes.FillTriangle(tex, cx - 3.5f, headY + 9.5f, cx, headY + 13.0f, cx + 3.5f, headY + 9.5f, p.FurMid);
            PixelArtShapes.FillTriangle(tex, cx - 1.8f, headY + 9.8f, cx, headY + 12.2f, cx + 1.8f, headY + 9.8f, p.FurRim);
            if (!isAlpha && tier >= 2)
            {
                PixelDraw.SetPx(tex, hx, headY + 12, PixelDraw.Hex("#f43f5e"));
                PixelDraw.SetPx(tex, hx, headY + 13, PixelDraw.Hex("#e11d48"));
            }

            for (int side = -1; side <= 1; side += 2)
            {
                float chX = cx + side * 7.6f;
                PixelArtShapes.FillTriangle(tex, chX - side * 1f, headY + 6f, chX + side * 4.5f, headY + 5.2f, chX - side * 1f, headY + 2.2f, p.FurDark);
                PixelArtShapes.FillTriangle(tex, chX - side * 0.5f, headY + 3.5f, chX + side * 3.8f, headY + 1.6f, chX - side * 1.5f, headY + 0.8f, p.FurMid);
                PixelDraw.SetPx(tex, Mathf.RoundToInt(chX + side * 4.0f), headY + 5, (!isAlpha && tier >= 2) ? PixelDraw.Hex("#f43f5e") : p.FurRim);
                PixelDraw.SetPx(tex, Mathf.RoundToInt(chX + side * 3.2f), headY + 2, (!isAlpha && tier >= 2) ? PixelDraw.Hex("#e11d48") : p.FurLight);
            }

            // Alpha pale bone lunar crescent crest on brow (+ Tier 2 crimson shadow diadem/spines)
            if (isAlpha)
            {
                int by = headY + 8;
                PixelDraw.SetPx(tex, hx - 2, by + 2, p.BoneHi);
                PixelDraw.SetPx(tex, hx + 2, by + 2, p.BoneHi);
                PixelDraw.SetPx(tex, hx - 2, by + 1, p.BoneMid);
                PixelDraw.SetPx(tex, hx + 2, by + 1, p.BoneMid);
                PixelDraw.SetPx(tex, hx - 1, by, p.BoneMid);
                PixelDraw.SetPx(tex, hx, by, p.BoneHi);
                PixelDraw.SetPx(tex, hx + 1, by, p.BoneMid);

                if (tier >= 2)
                {
                    Color diademDeep = PixelDraw.Hex("#be123c");
                    Color diademHi = PixelDraw.Hex("#f43f5e");
                    Color diademTip = PixelDraw.Hex("#fff1f2");
                    PixelDraw.DrawLine(tex, hx - 5, by + 1, hx + 5, by + 1, diademDeep, 1);
                    PixelArtShapes.FillTriangle(tex, cx - 5.2f, by + 1.2f, cx - 2.6f, by + 1.2f, cx - 5.0f, by + 5.6f, diademDeep);
                    PixelDraw.DrawLine(tex, hx - 4, by + 2, hx - 5, by + 5, diademHi, 1);
                    PixelArtShapes.FillTriangle(tex, cx + 2.6f, by + 1.2f, cx + 5.2f, by + 1.2f, cx + 5.0f, by + 5.6f, diademDeep);
                    PixelDraw.DrawLine(tex, hx + 4, by + 2, hx + 5, by + 5, diademHi, 1);
                    PixelArtShapes.FillTriangle(tex, cx - 1.8f, by + 1.4f, cx + 1.8f, by + 1.4f, cx, by + 6.8f, diademHi);
                    PixelDraw.SetPx(tex, hx, by + 6, diademTip);
                }
            }

            // Furrowed V-angled brow & slanted blazing eyes
            Color eyeOuter = p.EyeOuter;
            Color eyeCore = p.EyeCore;
            Color eyeHot = p.EyeHot;
            if (!isAlpha && tier == 1)
            {
                eyeOuter = PixelDraw.Hex("#f97316");
                eyeCore = PixelDraw.Hex("#fde047");
                eyeHot = Color.white;
            }
            else if (!isAlpha && tier >= 2)
            {
                eyeOuter = PixelDraw.Hex("#ef4444");
                eyeCore = PixelDraw.Hex("#f97316");
                eyeHot = PixelDraw.Hex("#fef08a");
            }
            else if (isAlpha && tier >= 2)
            {
                eyeOuter = PixelDraw.Hex("#ef4444");
                eyeCore = PixelDraw.Hex("#fff1f2");
                eyeHot = Color.white;
            }

            PixelDraw.DrawLine(tex, hx - 6, headY + 8, hx - 2, headY + 6, p.FurDeep, 2);
            PixelDraw.DrawLine(tex, hx + 6, headY + 8, hx + 2, headY + 6, p.FurDeep, 2);
            for (int side = -1; side <= 1; side += 2)
            {
                int ex = hx + side * 4, ey = headY + 5;
                PixelDraw.SetPx(tex, ex - side, ey, (isLunging || tier >= 2) ? eyeCore : eyeOuter);
                PixelDraw.SetPx(tex, ex, ey, (isLunging || tier >= 1) ? eyeHot : eyeCore);
                PixelDraw.SetPx(tex, ex + side, ey + 1, eyeOuter);
                PixelDraw.SetPx(tex, ex, ey + 1, (isLunging || tier >= 1) ? eyeHot : eyeCore);
            }

            // Prominent snout, dark nose bridge, snarling crimson maw & ivory fangs
            PixelArtShapes.FillShadedTrapezoid(tex, headY + 2, cx - 4.6f, cx + 4.6f, headY + 5, cx - 3.2f, cx + 3.2f, p.FurDark, p.FurMid, p.FurLight);
            PixelArtShapes.FillTriangle(tex, cx - 2.4f, headY + 4.8f, cx + 2.4f, headY + 4.8f, cx, headY + 2.4f, p.FurDeep);
            PixelDraw.SetPx(tex, hx - 1, headY + 4, p.FurRim);
            PixelDraw.SetPx(tex, hx, headY + 4, p.FurLight);

            int mawBot = headY - 2 - (isLunging ? 2 : ((f == 1 || f == 3) ? 1 : 0));
            PixelArtShapes.FillTrapezoid(tex, mawBot - 1, cx - 3.8f, cx + 3.8f, headY + 2, cx - 5.2f, cx + 5.2f, p.FurDeep);
            PixelArtShapes.FillTrapezoid(tex, mawBot, cx - 3.2f, cx + 3.2f, headY + 2, cx - 4.4f, cx + 4.4f, p.MawDark);
            PixelArtShapes.FillTrapezoid(tex, mawBot, cx - 2.6f, cx + 2.6f, mawBot + 2, cx - 3.2f, cx + 3.2f, p.MawRed);

            PixelDraw.DrawLine(tex, hx - 3, headY + 1, hx - 3, headY - (isLunging ? 2 : 1), p.ClawHi);
            PixelDraw.DrawLine(tex, hx + 3, headY + 1, hx + 3, headY - (isLunging ? 2 : 1), p.ClawHi);
            PixelDraw.SetPx(tex, hx - 1, headY + 1, p.ClawMid);
            PixelDraw.SetPx(tex, hx + 1, headY + 1, p.ClawMid);
            PixelDraw.SetPx(tex, hx - 2, mawBot + 1, p.ClawHi);
            PixelDraw.SetPx(tex, hx + 2, mawBot + 1, p.ClawHi);

            if (!isAlpha && tier >= 2)
            {
                // Bright fang glints for Tier 2 Werewolf
                Color fangGlint = PixelDraw.Hex("#fef08a");
                PixelDraw.SetPx(tex, hx - 3, headY - (isLunging ? 2 : 1), fangGlint);
                PixelDraw.SetPx(tex, hx + 3, headY - (isLunging ? 2 : 1), fangGlint);
                PixelDraw.SetPx(tex, hx - 3, headY, Color.white);
                PixelDraw.SetPx(tex, hx + 3, headY, Color.white);
            }
            else if (isAlpha && tier >= 1)
            {
                // Vivid carmine fang tips for Tier 1+ Alpha
                Color carmine = PixelDraw.Hex("#f43f5e");
                PixelDraw.SetPx(tex, hx - 3, headY - (isLunging ? 2 : 1), carmine);
                PixelDraw.SetPx(tex, hx + 3, headY - (isLunging ? 2 : 1), carmine);
            }
        }

        private static void DrawPostOutlineVfx(
            Texture2D tex, WolfPalette p, int f, int bob, int headY, int sway, bool isLunging, bool isAlpha, int tier)
        {
            float cx = 26f + sway;
            int hx = Mathf.RoundToInt(cx);

            if (isAlpha) PixelDraw.AddRadialGlow(tex, cx + 1f, 26f + bob, 6.5f, PixelDraw.Alpha(p.BloodBright, isLunging ? 0.36f : 0.20f), 2.0f);

            // Blazing eye flares & lunge streaks
            float eyeRad = isLunging ? 4.2f : 2.6f;
            Color eyeGlowCol = p.EyeOuter;
            float eyeGlowAlpha = isLunging ? 0.55f : 0.30f;
            if (!isAlpha && tier == 1)
            {
                eyeGlowCol = PixelDraw.Hex("#fde047");
                eyeGlowAlpha = isLunging ? 0.65f : 0.42f;
                eyeRad += 0.6f;
            }
            else if (!isAlpha && tier >= 2)
            {
                eyeGlowCol = PixelDraw.Hex("#ef4444");
                eyeGlowAlpha = isLunging ? 0.72f : 0.50f;
                eyeRad += 1.0f;
            }
            else if (isAlpha && tier >= 2)
            {
                eyeGlowCol = PixelDraw.Hex("#ef4444");
                eyeGlowAlpha = isLunging ? 0.78f : 0.58f;
                eyeRad += 1.2f;
            }
            Color eyeGlow = PixelDraw.Alpha(eyeGlowCol, eyeGlowAlpha);
            PixelDraw.AddRadialGlow(tex, cx - 4f, headY + 5.5f, eyeRad, eyeGlow, 1.8f);
            PixelDraw.AddRadialGlow(tex, cx + 4f, headY + 5.5f, eyeRad, eyeGlow, 1.8f);

            if (isAlpha && tier >= 2)
            {
                // Blazing white-red eye core flare + heightened crimson aura for Tier 2 Alpha
                Color hotWhiteRed = PixelDraw.Hex("#fff1f2");
                PixelDraw.AddRadialGlow(tex, cx - 4f, headY + 5.5f, 2.2f, PixelDraw.Alpha(hotWhiteRed, 0.55f), 1.6f);
                PixelDraw.AddRadialGlow(tex, cx + 4f, headY + 5.5f, 2.2f, PixelDraw.Alpha(hotWhiteRed, 0.55f), 1.6f);
                PixelDraw.AddRadialGlow(tex, cx, 27f + bob, 14.5f, PixelDraw.Alpha(PixelDraw.Hex("#f43f5e"), 0.22f), 2.1f);
            }
            else if (!isAlpha && tier >= 1)
            {
                // Subtle glowing scar sheen & Tier 2 claw/fang sparkle
                Color scarGlow = tier >= 2 ? PixelDraw.Hex("#ef4444") : PixelDraw.Hex("#f97316");
                PixelDraw.AddRadialGlow(tex, cx, 26f + bob, 4.2f, PixelDraw.Alpha(scarGlow, 0.30f), 1.9f);
                if (tier >= 2 && (f == 1 || f == 2))
                {
                    PixelArtShapes.DrawSparkle(tex, hx - 3, headY - 1, 1, Color.white, PixelDraw.Hex("#fef08a"));
                }
            }

            if (isLunging && (f == 1 || f == 2))
            {
                int streak = f == 2 ? 4 : 2;
                for (int d = 1; d <= streak; d++)
                {
                    Color sc = PixelDraw.Alpha(p.EyeCore, (1f - d / (streak + 1f)) * 0.85f);
                    PixelDraw.BlendPx(tex, hx - 4 - d, headY + 6, sc);
                    PixelDraw.BlendPx(tex, hx + 4 + d, headY + 6, sc);
                }
            }

            // Alpha crimson aura mist & rising embers
            if (isAlpha && isLunging)
            {
                PixelDraw.AddRadialGlow(tex, cx, 26f + bob, 16f, PixelDraw.Alpha(p.FurAccent, 0.22f), 2.1f);
                PixelDraw.BlendPx(tex, hx - 14, 34 + bob + f, PixelDraw.Alpha(p.FurAccent, 0.85f));
                PixelDraw.BlendPx(tex, hx + 15, 36 + bob - f, PixelDraw.Alpha(p.ScarCore, 0.80f));
                PixelDraw.BlendPx(tex, hx - 9, 43 + bob + (f & 1), PixelDraw.Alpha(p.FurAccent, 0.70f));
                PixelDraw.BlendPx(tex, hx + 10, 44 + bob - (f & 1), PixelDraw.Alpha(p.FurAccent, 0.70f));
            }
            else if (isAlpha && (f == 1 || f == 3))
            {
                int ex = f == 1 ? hx - 13 : hx + 13;
                PixelDraw.BlendPx(tex, ex, 37 + bob, PixelDraw.Alpha(p.FurAccent, 0.65f));
                PixelDraw.BlendPx(tex, ex + (f == 1 ? -1 : 1), 39 + bob, PixelDraw.Alpha(p.ScarCore, 0.45f));
            }

            if (!isLunging) return;

            // 4-frame ferocious twin claw slash crescent arcs & impact sparkles
            Color outer = p.SlashOuter, core = p.SlashCore;
            if (f == 0)
            {
                DrawTwinSlashArcs(tex, cx, 28f + bob, 14f, 9.5f, 11.5f, -35f, 65f, 0.82f, 1.15f, outer, core);
                PixelArtShapes.DrawSparkle(tex, hx - 21, 33 + bob, 2, Color.white, outer);
                PixelArtShapes.DrawSparkle(tex, hx + 21, 33 + bob, 2, Color.white, outer);
            }
            else if (f == 1)
            {
                for (int k = 0; k < 3; k++)
                    DrawTwinSlashArcs(tex, cx, 22f + bob, 8f, 11.5f + k * 2.1f, (11.5f + k * 2.1f) * 0.92f, -75f, 50f, 0.85f, 1.0f, outer, core);
                PixelArtShapes.DrawSparkle(tex, hx - 12, 14 + bob, 2, Color.white, outer);
                PixelArtShapes.DrawSparkle(tex, hx + 12, 14 + bob, 2, Color.white, outer);
            }
            else if (f == 2)
            {
                for (int k = 0; k < 3; k++)
                    DrawTwinSlashArcs(tex, cx, 21f + bob, 7f, 14.0f + k * 2.2f, 13.0f + k * 1.8f, -75f, 35f, 0.92f, 1.25f, outer, core);
                PixelArtShapes.DrawSparkle(tex, hx - 21, 13 + bob, 3, Color.white, outer);
                PixelArtShapes.DrawSparkle(tex, hx + 21, 13 + bob, 3, Color.white, outer);
            }
            else
            {
                DrawTwinSlashArcs(tex, cx, 19f + bob, 9f, 13.5f, 11.0f, -75f, 15f, 0.48f, 0.95f, outer, core);
                PixelDraw.BlendPx(tex, hx - 18, 11 + bob, PixelDraw.Alpha(core, 0.75f));
                PixelDraw.BlendPx(tex, hx + 18, 11 + bob, PixelDraw.Alpha(core, 0.75f));
            }
        }

        private static void DrawTwinSlashArcs(
            Texture2D tex, float cx, float cy, float offsetX, float rx, float ry,
            float rightDegStart, float rightDegEnd, float alpha, float radius, Color outer, Color core)
        {
            float leftDegStart = 180f - rightDegEnd;
            float leftDegEnd = 180f - rightDegStart;
            Color outerA = PixelDraw.Alpha(outer, alpha);
            Color coreA = PixelDraw.Alpha(core, Mathf.Min(1f, alpha + 0.08f));

            PixelArtShapes.DrawArc(tex, cx - offsetX, cy, rx, ry, leftDegStart, leftDegEnd, outerA, radius);
            PixelArtShapes.DrawArc(tex, cx - offsetX, cy, rx - 0.8f, ry - 0.8f, leftDegStart + 6f, leftDegEnd - 6f, coreA, radius * 0.55f);
            PixelArtShapes.DrawArc(tex, cx + offsetX, cy, rx, ry, rightDegStart, rightDegEnd, outerA, radius);
            PixelArtShapes.DrawArc(tex, cx + offsetX, cy, rx - 0.8f, ry - 0.8f, rightDegStart + 6f, rightDegEnd - 6f, coreA, radius * 0.55f);
        }
    }
}
