using UnityEngine;
using static CrimsonCampus.CharacterSpriteCommon;

namespace CrimsonCampus
{
    /// <summary>
    /// Procedural monstrous Crimson Blood Form sprite (44x52, ppu=25, pivot=(0.5, 0.08)).
    /// Towers dramatically over the standard 36x44 vampire with demonic flapping wings,
    /// hunched crimson-veined torso, curved obsidian horns, blazing eyes, and dripping claws.
    /// </summary>
    internal static class BloodFormSpriteService
    {
        private static readonly Color BloodOutlineCol = PixelDraw.Hex("#0d030a");

        private readonly struct BloodFormPalette
        {
            public readonly Color BodyDeep, BodyDark, BodyMid, BodyHi;
            public readonly Color VeinDark, VeinMid, VeinBright, VeinCore;
            public readonly Color WingBoneDark, WingBoneMid, WingBoneHi;
            public readonly Color WingMemDark, WingMemMid, WingMemHi;
            public readonly Color HornDark, HornMid, HornTip;
            public readonly Color ManeDark, ManeMid, ManeCrimson, ManeTip;
            public readonly Color EyeGlow, EyeScarlet, EyeCore;
            public readonly Color MawDark, MawBlood, FangIvory, BloodDrip;
            public readonly Color ClawBase, ClawMid, ClawTip;
            public readonly Color MistDark, MistBright;

            public static BloodFormPalette Create()
            {
                return new BloodFormPalette(true);
            }

            private BloodFormPalette(bool _)
            {
                BodyDeep = PixelDraw.Hex("#11040c");
                BodyDark = PixelDraw.Hex("#1c0714");
                BodyMid = PixelDraw.Hex("#2e0c1f");
                BodyHi = PixelDraw.Hex("#47142e");

                VeinDark = PixelDraw.Hex("#7f1022");
                VeinMid = PixelDraw.Hex("#cc1635");
                VeinBright = PixelDraw.Hex("#ff294d");
                VeinCore = PixelDraw.Hex("#ff8da1");

                WingBoneDark = PixelDraw.Hex("#16040e");
                WingBoneMid = PixelDraw.Hex("#36091c");
                WingBoneHi = PixelDraw.Hex("#631431");
                WingMemDark = PixelDraw.Hex("#5c081b");
                WingMemMid = PixelDraw.Hex("#a30f2d");
                WingMemHi = PixelDraw.Hex("#e61c40");

                HornDark = PixelDraw.Hex("#12040d");
                HornMid = PixelDraw.Hex("#2c0b1d");
                HornTip = PixelDraw.Hex("#8a1530");

                ManeDark = PixelDraw.Hex("#14040e");
                ManeMid = PixelDraw.Hex("#28081a");
                ManeCrimson = PixelDraw.Hex("#b91232");
                ManeTip = PixelDraw.Hex("#ff385c");

                EyeGlow = PixelDraw.Hex("#dc2626");
                EyeScarlet = PixelDraw.Hex("#ff2442");
                EyeCore = PixelDraw.Hex("#fff5f7");

                MawDark = PixelDraw.Hex("#2b030c");
                MawBlood = PixelDraw.Hex("#b91c1c");
                FangIvory = PixelDraw.Hex("#fff1f2");
                BloodDrip = PixelDraw.Hex("#ef1d42");

                ClawBase = PixelDraw.Hex("#fecdd3");
                ClawMid = PixelDraw.Hex("#f43f5e");
                ClawTip = PixelDraw.Hex("#be123c");

                MistDark = PixelDraw.Hex("#881337");
                MistBright = PixelDraw.Hex("#ff1e42");
            }
        }

        public static Sprite GetBloodFormSprite(int dir, int frame, bool isIdle = false)
        {
            int d = WrapIndex(dir, 4);
            int f = isIdle ? WrapIndex(frame, 2) : WrapIndex(frame, 4);

            string key = $"bloodform_{d}_{f}_{isIdle}";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(44, 52, FilterMode.Point);
            bool mirrorLeft = d == 2;
            int renderDir = mirrorLeft ? 3 : d;

            BloodFormPalette p = BloodFormPalette.Create();

            int bob;
            int wingPhase;
            if (isIdle)
            {
                bob = f == 1 ? 1 : 0;
                wingPhase = f == 1 ? 1 : 0;
            }
            else
            {
                bob = (f == 1 || f == 3) ? 1 : 0;
                wingPhase = f;
            }

            float shadowRx = renderDir == 3 ? 11.8f : 14.2f;
            DrawGroundShadow(tex, 22f, 3.6f, shadowRx, 2.6f, 0.52f);
            DrawFootBloodMist(tex, f, isIdle, in p);

            if (renderDir == 0 || renderDir == 1)
            {
                DrawFrontBack(tex, renderDir == 1, f, isIdle, bob, wingPhase, in p);
            }
            else
            {
                DrawSide(tex, f, isIdle, bob, wingPhase, in p);
            }

            if (mirrorLeft)
            {
                FlipHorizontal(tex);
            }

            PixelDraw.AddPixelOutline(tex, BloodOutlineCol, 6);
            Sprite sp = PixelDraw.ToSprite(tex, 25f, new Vector2(0.5f, 0.08f));
            SpriteCache[key] = sp;
            return sp;
        }

        private static void DrawFootBloodMist(Texture2D tex, int f, bool isIdle, in BloodFormPalette p)
        {
            int shift = isIdle ? (f == 1 ? 1 : -1) : (f - 1);
            // Soft swirling crimson mist rings near feet (alpha < 0.70 so outline skips mist)
            PixelDraw.FillEllipse(tex, 22f + shift * 0.6f, 5.0f, 15.0f, 3.0f, PixelDraw.Alpha(p.MistDark, 0.42f), true);
            PixelDraw.FillEllipse(tex, 22f - shift * 0.5f, 6.2f, 11.5f, 2.5f, PixelDraw.Alpha(p.MistBright, 0.30f), true);

            // Tattered rising mist tendrils around ankles
            int[] tendrilX = { 9 + shift, 14 - shift, 28 + shift, 34 - shift };
            int[] tendrilH = { 5, 4, 4, 6 };
            for (int i = 0; i < tendrilX.Length; i++)
            {
                int tx = Mathf.Clamp(tendrilX[i], 3, 40);
                int th = tendrilH[i] + ((i + f) & 1);
                for (int dy = 0; dy < th; dy++)
                {
                    float a = Mathf.Lerp(0.55f, 0.16f, dy / (float)Mathf.Max(1, th - 1));
                    int ox = (dy >= 2 && ((dy + i + f) & 1) == 0) ? (i < 2 ? -1 : 1) : 0;
                    PixelDraw.BlendPx(tex, tx + ox, 5 + dy, PixelDraw.Alpha(dy > 2 ? p.MistBright : p.MistDark, a));
                    if (dy < th - 1)
                        PixelDraw.BlendPx(tex, tx + ox + (i < 2 ? 1 : -1), 5 + dy, PixelDraw.Alpha(p.MistDark, a * 0.7f));
                }
            }
        }

        private static void DrawDemonicWingsFrontBack(
            Texture2D tex,
            int bob,
            int wingPhase,
            bool isIdle,
            in BloodFormPalette p)
        {
            int lift;
            int spread;
            if (isIdle)
            {
                lift = wingPhase == 1 ? 3 : 0;
                spread = wingPhase == 1 ? 1 : 0;
            }
            else
            {
                lift = wingPhase == 1 ? 5 : (wingPhase == 3 ? -2 : 2);
                spread = wingPhase == 1 ? 2 : (wingPhase == 3 ? -1 : 0);
            }

            for (int side = -1; side <= 1; side += 2)
            {
                int shoulderX = side < 0 ? 14 : 29;
                int shoulderY = 27 + bob;
                int elbowX = Mathf.Clamp(shoulderX + side * (7 + spread), 4, 39);
                int elbowY = Mathf.Clamp(36 + bob + lift, 28, 46);
                int tipX = Mathf.Clamp(shoulderX + side * (12 + spread), 1, 42);
                int tipY = Mathf.Clamp(30 + bob + lift, 22, 43);

                int minX = Mathf.Min(shoulderX, tipX);
                int maxX = Mathf.Max(shoulderX, tipX);
                for (int px = minX; px <= maxX; px++)
                {
                    float u = Mathf.Abs(px - shoulderX) / (float)Mathf.Max(1, Mathf.Abs(tipX - shoulderX));
                    int topY = u < 0.56f
                        ? Mathf.RoundToInt(Mathf.Lerp(shoulderY, elbowY, u / 0.56f))
                        : Mathf.RoundToInt(Mathf.Lerp(elbowY, tipY, (u - 0.56f) / 0.44f));

                    // Jagged triple-scalloped demonic bottom arch
                    float scallop = Mathf.Sin(u * Mathf.PI * 3f);
                    int botY = Mathf.RoundToInt(Mathf.Lerp(17 + bob, 15 + bob + lift / 2, u) + (scallop > 0f ? 3.2f * scallop : -0.6f));
                    botY = Mathf.Clamp(botY, 11, topY);

                    for (int py = botY; py <= topY; py++)
                    {
                        Color mc;
                        if (py == topY)
                            mc = p.WingBoneMid;
                        else if (py >= topY - 2)
                            mc = p.WingMemHi;
                        else if (py <= botY + 2)
                            mc = p.WingMemDark;
                        else
                            mc = p.WingMemMid;

                        PixelDraw.SetPx(tex, px, py, mc);
                    }
                }

                // Glowing arterial vein lines inside wing membrane
                int midRibX = Mathf.Clamp(shoulderX + side * (7 + spread / 2), 2, 41);
                int midRibY = Mathf.Clamp(16 + bob + lift / 3, 12, 34);
                int outerRibX = Mathf.Clamp(shoulderX + side * (10 + spread), 2, 41);
                int outerRibY = Mathf.Clamp(18 + bob + lift / 2, 13, 36);
                PixelDraw.DrawLine(tex, elbowX, elbowY - 1, midRibX, midRibY + 1, p.VeinBright);
                PixelDraw.DrawLine(tex, elbowX + side, elbowY - 2, outerRibX, outerRibY + 1, p.WingMemHi);

                // Heavy obsidian wing bones & spiked elbow talons
                PixelDraw.DrawLine(tex, shoulderX, shoulderY, elbowX, elbowY, p.WingBoneDark, 2);
                PixelDraw.DrawLine(tex, elbowX, elbowY, tipX, tipY, p.WingBoneDark, 2);
                PixelDraw.DrawLine(tex, shoulderX, shoulderY + 1, elbowX, elbowY + 1, p.WingBoneHi);
                PixelDraw.DrawLine(tex, elbowX, elbowY, midRibX, midRibY, p.WingBoneMid);
                PixelDraw.DrawLine(tex, elbowX, elbowY, outerRibX, outerRibY, p.WingBoneDark);

                // Jagged curved horn-claw at wing elbow joint
                PixelDraw.SetPx(tex, elbowX, Mathf.Clamp(elbowY + 2, 0, 50), p.WingBoneDark);
                PixelDraw.SetPx(tex, elbowX + side, Mathf.Clamp(elbowY + 3, 0, 50), p.ClawMid);
                PixelDraw.SetPx(tex, tipX, Mathf.Clamp(tipY - 1, 0, 50), p.ClawTip);
            }
        }

        private static void DrawDemonicWingsSide(
            Texture2D tex,
            int bob,
            int wingPhase,
            bool isIdle,
            in BloodFormPalette p)
        {
            int lift = isIdle
                ? (wingPhase == 1 ? 3 : 0)
                : (wingPhase == 1 ? 5 : (wingPhase == 3 ? -2 : 2));

            // Farther background wing silhouette peeking above for dramatic depth
            int bgSx = 18;
            int bgSy = 30 + bob;
            int bgEx = 11;
            int bgEy = Mathf.Clamp(40 + bob + lift, 30, 47);
            int bgTx = 5;
            int bgTy = Mathf.Clamp(35 + bob + lift, 26, 44);
            for (int px = bgTx; px <= bgSx; px++)
            {
                float u = (bgSx - px) / (float)(bgSx - bgTx);
                int topY = u < 0.55f
                    ? Mathf.RoundToInt(Mathf.Lerp(bgSy, bgEy, u / 0.55f))
                    : Mathf.RoundToInt(Mathf.Lerp(bgEy, bgTy, (u - 0.55f) / 0.45f));
                int botY = Mathf.Clamp(topY - 7, 18, topY);
                for (int py = botY; py <= topY; py++)
                    PixelDraw.SetPx(tex, px, py, py >= topY - 1 ? p.WingBoneMid : p.WingMemDark);
            }
            PixelDraw.DrawLine(tex, bgSx, bgSy, bgEx, bgEy, p.WingBoneDark);
            PixelDraw.DrawLine(tex, bgEx, bgEy, bgTx, bgTy, p.WingBoneDark);

            // Primary sweeping foreground demonic wing
            int sx = 17;
            int sy = 27 + bob;
            int ex = 8;
            int ey = Mathf.Clamp(37 + bob + lift, 28, 46);
            int tx = 2;
            int ty = Mathf.Clamp(29 + bob + lift, 20, 42);

            for (int px = tx; px <= sx; px++)
            {
                float u = (sx - px) / (float)(sx - tx);
                int topY = u < 0.58f
                    ? Mathf.RoundToInt(Mathf.Lerp(sy, ey, u / 0.58f))
                    : Mathf.RoundToInt(Mathf.Lerp(ey, ty, (u - 0.58f) / 0.42f));
                float scallop = Mathf.Sin(u * Mathf.PI * 3f);
                int botY = Mathf.RoundToInt(Mathf.Lerp(16 + bob, 14 + bob + lift / 2, u) + (scallop > 0f ? 3.2f * scallop : -0.5f));
                botY = Mathf.Clamp(botY, 11, topY);

                for (int py = botY; py <= topY; py++)
                {
                    Color c = py >= topY - 2 ? p.WingMemHi : (py <= botY + 2 ? p.WingMemDark : p.WingMemMid);
                    PixelDraw.SetPx(tex, px, py, c);
                }
            }

            PixelDraw.DrawLine(tex, ex, ey - 1, 9, Mathf.Clamp(16 + bob + lift / 3, 12, 34), p.VeinBright);
            PixelDraw.DrawLine(tex, sx, sy, ex, ey, p.WingBoneDark, 2);
            PixelDraw.DrawLine(tex, ex, ey, tx, ty, p.WingBoneDark, 2);
            PixelDraw.DrawLine(tex, sx, sy + 1, ex, ey + 1, p.WingBoneHi);
            PixelDraw.DrawLine(tex, ex, ey, 9, Mathf.Clamp(15 + bob + lift / 3, 12, 34), p.WingBoneMid);
            PixelDraw.DrawLine(tex, ex, ey, 4, Mathf.Clamp(18 + bob + lift / 2, 13, 35), p.WingBoneDark);
            PixelDraw.SetPx(tex, ex, Mathf.Clamp(ey + 2, 0, 50), p.ClawMid);
        }

        private static void DrawFrontBack(
            Texture2D tex,
            bool isBack,
            int f,
            bool isIdle,
            int bob,
            int wingPhase,
            in BloodFormPalette p)
        {
            // 1. Wings behind torso on front view
            if (!isBack)
            {
                DrawDemonicWingsFrontBack(tex, bob, wingPhase, isIdle, in p);
            }

            // 2. Tattered crimson shroud hanging behind hips
            int sway = isIdle ? (f == 1 ? 1 : 0) : (f == 1 ? 1 : (f == 3 ? -1 : 0));
            PixelDraw.FillRect(tex, 15 + sway, 10 + bob, 14, 7, p.BodyDeep);
            PixelDraw.FillRect(tex, 16 + sway, 11 + bob, 12, 5, p.WingMemDark);
            PixelDraw.SetPx(tex, 16 + sway, 9 + bob, p.VeinDark);
            PixelDraw.SetPx(tex, 21 + sway, 9 + bob, p.VeinMid);
            PixelDraw.SetPx(tex, 26 + sway, 9 + bob, p.VeinDark);

            // 3. Muscular digitigrade beast legs & crimson-clawed feet
            int lFootY = isIdle ? 7 : (f == 1 ? 9 : 7);
            int rFootY = isIdle ? 7 : (f == 3 ? 9 : 7);
            int lLegH = 10 - (lFootY - 7);
            int rLegH = 10 - (rFootY - 7);

            // Left leg
            PixelDraw.FillRect(tex, 13, lFootY + 1, 6, lLegH, p.BodyDark);
            PixelDraw.FillRect(tex, 14, lFootY + 2, 3, lLegH - 2, p.BodyMid);
            PixelDraw.DrawLine(tex, 15, lFootY + 3, 16, lFootY + lLegH - 1, p.VeinMid);
            PixelDraw.FillRect(tex, 11, lFootY, 8, 2, p.BodyDeep);
            PixelDraw.SetPx(tex, 11, lFootY, p.ClawTip);
            PixelDraw.SetPx(tex, 13, lFootY, p.ClawMid);
            PixelDraw.SetPx(tex, 15, lFootY, p.ClawBase);

            // Right leg
            PixelDraw.FillRect(tex, 25, rFootY + 1, 6, rLegH, p.BodyDark);
            PixelDraw.FillRect(tex, 27, rFootY + 2, 3, rLegH - 2, p.BodyMid);
            PixelDraw.DrawLine(tex, 28, rFootY + 3, 27, rFootY + rLegH - 1, p.VeinMid);
            PixelDraw.FillRect(tex, 25, rFootY, 8, 2, p.BodyDeep);
            PixelDraw.SetPx(tex, 28, rFootY, p.ClawBase);
            PixelDraw.SetPx(tex, 30, rFootY, p.ClawMid);
            PixelDraw.SetPx(tex, 32, rFootY, p.ClawTip);

            // 4. Hunched muscular obsidian torso with pulsing crimson veins
            int torsoY = 16 + bob;
            // Tapered waist & broad hunched upper chest
            PixelDraw.FillRect(tex, 15, torsoY, 14, 7, p.BodyDark);
            PixelDraw.FillEllipse(tex, 22f, torsoY + 10.5f, 11.2f, 7.6f, p.BodyDark);
            PixelDraw.FillEllipse(tex, 22f, torsoY + 11.0f, 8.8f, 5.8f, p.BodyMid);
            // Muscular shoulder deltoids
            PixelDraw.FillEllipse(tex, 12.5f, torsoY + 12.5f, 4.4f, 4.2f, p.BodyDark);
            PixelDraw.FillEllipse(tex, 31.5f, torsoY + 12.5f, 4.4f, 4.2f, p.BodyDark);
            PixelDraw.FillRect(tex, 11, torsoY + 13, 3, 3, p.BodyHi);
            PixelDraw.FillRect(tex, 30, torsoY + 13, 3, 3, p.BodyHi);
            // Shoulder bone-crimson spikes
            PixelDraw.SetPx(tex, 10, torsoY + 16, p.HornMid);
            PixelDraw.SetPx(tex, 9, torsoY + 17, p.VeinBright);
            PixelDraw.SetPx(tex, 33, torsoY + 16, p.HornMid);
            PixelDraw.SetPx(tex, 34, torsoY + 17, p.VeinBright);

            if (!isBack)
            {
                // Glowing crimson arterial heart-core & rib veins on chest
                PixelDraw.FillRect(tex, 18, torsoY + 7, 8, 6, p.BodyDeep);
                PixelDraw.FillRect(tex, 21, torsoY + 6, 2, 8, p.VeinMid);
                PixelDraw.FillRect(tex, 21, torsoY + 9, 2, 3, p.VeinBright);
                PixelDraw.SetPx(tex, 21, torsoY + 10, p.VeinCore);

                // Branching glowing chest/rib veins
                PixelDraw.DrawLine(tex, 21, torsoY + 11, 15, torsoY + 13, p.VeinMid);
                PixelDraw.DrawLine(tex, 22, torsoY + 11, 28, torsoY + 13, p.VeinMid);
                PixelDraw.DrawLine(tex, 20, torsoY + 8, 16, torsoY + 9, p.VeinBright);
                PixelDraw.DrawLine(tex, 23, torsoY + 8, 27, torsoY + 9, p.VeinBright);
                PixelDraw.DrawLine(tex, 20, torsoY + 6, 17, torsoY + 4, p.VeinDark);
                PixelDraw.DrawLine(tex, 23, torsoY + 6, 26, torsoY + 4, p.VeinDark);
                // Muscular abs shading
                PixelDraw.FillRect(tex, 18, torsoY + 2, 3, 3, p.BodyHi);
                PixelDraw.FillRect(tex, 23, torsoY + 2, 3, 3, p.BodyHi);
            }
            else
            {
                // Back dorsal spine ridges glowing with crimson blood energy
                PixelDraw.FillRect(tex, 21, torsoY + 1, 2, 16, p.BodyDeep);
                for (int sy = torsoY + 2; sy <= torsoY + 15; sy += 3)
                {
                    PixelDraw.FillRect(tex, 21, sy, 2, 2, p.VeinMid);
                    PixelDraw.SetPx(tex, 21, sy + 1, p.VeinBright);
                }
                PixelDraw.DrawLine(tex, 20, torsoY + 12, 14, torsoY + 14, p.VeinDark);
                PixelDraw.DrawLine(tex, 23, torsoY + 12, 29, torsoY + 14, p.VeinDark);
            }

            // 5. Long hunched arms & dripping crimson razor claws reaching forward
            int lArmOff = isIdle ? (f == 1 ? 1 : 0) : (f == 1 ? 2 : (f == 3 ? -1 : 0));
            int rArmOff = isIdle ? (f == 1 ? 1 : 0) : (f == 3 ? 2 : (f == 1 ? -1 : 0));

            // Left arm
            PixelDraw.DrawLine(tex, 11, torsoY + 12, 7, 17 + bob + lArmOff, p.BodyDark, 4);
            PixelDraw.DrawLine(tex, 11, torsoY + 13, 8, 18 + bob + lArmOff, p.BodyMid, 2);
            PixelDraw.DrawLine(tex, 10, torsoY + 10, 7, 17 + bob + lArmOff, p.VeinMid);
            // Left clawed hand + 3 long dripping crimson talons
            int lhY = 14 + bob + lArmOff;
            PixelDraw.FillRect(tex, 5, lhY, 5, 4, p.BodyDeep);
            PixelDraw.DrawLine(tex, 5, lhY, 3, lhY - 4, p.ClawTip);
            PixelDraw.SetPx(tex, 4, lhY - 1, p.ClawBase);
            PixelDraw.DrawLine(tex, 7, lhY, 6, lhY - 5, p.ClawMid);
            PixelDraw.SetPx(tex, 7, lhY - 1, p.ClawBase);
            PixelDraw.DrawLine(tex, 9, lhY, 9, lhY - 4, p.ClawTip);
            PixelDraw.SetPx(tex, 6, Mathf.Max(7, lhY - 6), p.BloodDrip);

            // Right arm
            PixelDraw.DrawLine(tex, 32, torsoY + 12, 36, 17 + bob + rArmOff, p.BodyDark, 4);
            PixelDraw.DrawLine(tex, 32, torsoY + 13, 35, 18 + bob + rArmOff, p.BodyMid, 2);
            PixelDraw.DrawLine(tex, 33, torsoY + 10, 36, 17 + bob + rArmOff, p.VeinMid);
            // Right clawed hand + 3 long dripping crimson talons
            int rhY = 14 + bob + rArmOff;
            PixelDraw.FillRect(tex, 34, rhY, 5, 4, p.BodyDeep);
            PixelDraw.DrawLine(tex, 34, rhY, 34, rhY - 4, p.ClawTip);
            PixelDraw.DrawLine(tex, 36, rhY, 37, rhY - 5, p.ClawMid);
            PixelDraw.SetPx(tex, 36, rhY - 1, p.ClawBase);
            PixelDraw.DrawLine(tex, 38, rhY, 40, rhY - 4, p.ClawTip);
            PixelDraw.SetPx(tex, 39, rhY - 1, p.ClawBase);
            PixelDraw.SetPx(tex, 37, Mathf.Max(7, rhY - 6), p.BloodDrip);

            // 6. Monstrous Horned Head, Wild Crimson-Tipped Mane, Blazing Eyes & Fanged Maw
            int headY = 30 + bob;
            DrawHeadFrontBack(tex, isBack, headY, f, in p);

            // 7. On back view, draw wings prominently over back shoulders
            if (isBack)
            {
                DrawDemonicWingsFrontBack(tex, bob, wingPhase, isIdle, in p);
                // Re-stamp upper mane & horns cleanly in front of inner wing roots
                DrawHeadFrontBack(tex, true, headY, f, in p);
            }
        }

        private static void DrawHeadFrontBack(Texture2D tex, bool isBack, int headY, int f, in BloodFormPalette p)
        {
            // Wild jagged crimson-tipped mane framing head & shoulders
            PixelDraw.FillEllipse(tex, 22f, headY + 6.5f, 10.0f, 7.2f, p.ManeDark);
            PixelDraw.FillEllipse(tex, 22f, headY + 7.0f, 8.2f, 5.8f, p.ManeMid);

            // Jagged crimson-tipped mane spikes radiating left/right/crown
            PixelDraw.DrawLine(tex, 13, headY + 6, 10, headY + 4, p.ManeCrimson);
            PixelDraw.SetPx(tex, 9, headY + 3, p.ManeTip);
            PixelDraw.DrawLine(tex, 13, headY + 9, 10, headY + 10, p.ManeCrimson);
            PixelDraw.SetPx(tex, 9, headY + 11, p.ManeTip);

            PixelDraw.DrawLine(tex, 30, headY + 6, 33, headY + 4, p.ManeCrimson);
            PixelDraw.SetPx(tex, 34, headY + 3, p.ManeTip);
            PixelDraw.DrawLine(tex, 30, headY + 9, 33, headY + 10, p.ManeCrimson);
            PixelDraw.SetPx(tex, 34, headY + 11, p.ManeTip);

            // Crown mane spikes
            PixelDraw.FillRect(tex, 18, headY + 11, 2, 3, p.ManeDark);
            PixelDraw.SetPx(tex, 18, headY + 14, p.ManeCrimson);
            PixelDraw.FillRect(tex, 21, headY + 12, 2, 3, p.ManeMid);
            PixelDraw.SetPx(tex, 22, headY + 15, p.ManeTip);
            PixelDraw.FillRect(tex, 24, headY + 11, 2, 3, p.ManeDark);
            PixelDraw.SetPx(tex, 25, headY + 14, p.ManeCrimson);

            // Pointed elongated demonic bat-ears
            PixelDraw.DrawLine(tex, 14, headY + 7, 9, headY + 9, p.BodyDark, 2);
            PixelDraw.SetPx(tex, 8, headY + 10, p.ManeTip);
            PixelDraw.DrawLine(tex, 13, headY + 7, 10, headY + 8, p.WingMemMid);

            PixelDraw.DrawLine(tex, 29, headY + 7, 34, headY + 9, p.BodyDark, 2);
            PixelDraw.SetPx(tex, 35, headY + 10, p.ManeTip);
            PixelDraw.DrawLine(tex, 30, headY + 7, 33, headY + 8, p.WingMemMid);

            // Tall sharp curved obsidian horns sweeping up to y = 49..50
            // Left horn
            PixelDraw.DrawLine(tex, 16, headY + 10, 11, headY + 14, p.HornDark, 2);
            PixelDraw.DrawLine(tex, 11, headY + 14, 13, Mathf.Min(50, headY + 19), p.HornDark, 2);
            PixelDraw.DrawLine(tex, 16, headY + 11, 12, headY + 14, p.HornMid);
            PixelDraw.SetPx(tex, 13, Mathf.Min(50, headY + 18), p.HornTip);
            PixelDraw.SetPx(tex, 14, Mathf.Min(50, headY + 19), p.VeinBright);

            // Right horn
            PixelDraw.DrawLine(tex, 27, headY + 10, 32, headY + 14, p.HornDark, 2);
            PixelDraw.DrawLine(tex, 32, headY + 14, 30, Mathf.Min(50, headY + 19), p.HornDark, 2);
            PixelDraw.DrawLine(tex, 27, headY + 11, 31, headY + 14, p.HornMid);
            PixelDraw.SetPx(tex, 30, Mathf.Min(50, headY + 18), p.HornTip);
            PixelDraw.SetPx(tex, 29, Mathf.Min(50, headY + 19), p.VeinBright);

            if (!isBack)
            {
                // Monstrous sculpted vampire-beast skull/face
                PixelDraw.FillRect(tex, 15, headY + 1, 14, 10, p.BodyDark);
                PixelDraw.FillRect(tex, 16, headY + 2, 12, 8, p.BodyMid);
                PixelDraw.FillRect(tex, 18, headY + 8, 8, 2, p.BodyHi); // brow ridge
                // Cheekbone shadows
                PixelDraw.FillRect(tex, 15, headY + 2, 2, 5, p.BodyDeep);
                PixelDraw.FillRect(tex, 27, headY + 2, 2, 5, p.BodyDeep);
                // Angry furrowed brow
                PixelDraw.DrawLine(tex, 16, headY + 9, 20, headY + 7, p.BodyDeep);
                PixelDraw.DrawLine(tex, 27, headY + 9, 23, headY + 7, p.BodyDeep);

                // Blazing scarlet & white eyes
                PixelDraw.FillRect(tex, 16, headY + 5, 4, 2, p.EyeGlow);
                PixelDraw.FillRect(tex, 24, headY + 5, 4, 2, p.EyeGlow);
                PixelDraw.FillRect(tex, 17, headY + 5, 2, 2, p.EyeScarlet);
                PixelDraw.FillRect(tex, 25, headY + 5, 2, 2, p.EyeScarlet);
                PixelDraw.SetPx(tex, 18, headY + 6, p.EyeCore);
                PixelDraw.SetPx(tex, 25, headY + 6, p.EyeCore);
                PixelDraw.SetPx(tex, 17, headY + 5, p.EyeCore);
                PixelDraw.SetPx(tex, 26, headY + 5, p.EyeCore);
                // Subtle scarlet under-eye glow
                PixelDraw.BlendPx(tex, 17, headY + 4, PixelDraw.Alpha(p.EyeScarlet, 0.45f));
                PixelDraw.BlendPx(tex, 26, headY + 4, PixelDraw.Alpha(p.EyeScarlet, 0.45f));

                // Snarling bloodied fanged maw
                PixelDraw.FillRect(tex, 17, headY - 1, 10, 4, p.MawDark);
                PixelDraw.FillRect(tex, 18, headY, 8, 2, p.MawBlood);
                // Sharp upper & lower ivory fangs
                PixelDraw.FillRect(tex, 18, headY + 1, 1, 2, p.FangIvory);
                PixelDraw.FillRect(tex, 25, headY + 1, 1, 2, p.FangIvory);
                PixelDraw.SetPx(tex, 18, headY, p.FangIvory);
                PixelDraw.SetPx(tex, 25, headY, p.FangIvory);
                PixelDraw.SetPx(tex, 20, headY + 2, p.FangIvory);
                PixelDraw.SetPx(tex, 23, headY + 2, p.FangIvory);
                PixelDraw.SetPx(tex, 20, headY - 1, p.FangIvory);
                PixelDraw.SetPx(tex, 23, headY - 1, p.FangIvory);
                // Blood dripping from fangs
                PixelDraw.SetPx(tex, 18, headY - 2, p.BloodDrip);
                PixelDraw.SetPx(tex, 25, headY - 2, p.BloodDrip);
                if ((f & 1) == 1)
                {
                    PixelDraw.SetPx(tex, 25, headY - 3, p.BloodDrip);
                }
            }
            else
            {
                // Back cascading wild mane with glowing crimson tips
                PixelDraw.FillRect(tex, 16, headY - 1, 12, 11, p.ManeDark);
                PixelDraw.FillRect(tex, 17, headY + 1, 10, 8, p.ManeMid);
                PixelDraw.DrawLine(tex, 17, headY + 4, 15, headY - 1, p.ManeCrimson);
                PixelDraw.DrawLine(tex, 22, headY + 3, 22, headY - 2, p.ManeCrimson);
                PixelDraw.DrawLine(tex, 26, headY + 4, 28, headY - 1, p.ManeCrimson);
                PixelDraw.SetPx(tex, 15, headY - 2, p.ManeTip);
                PixelDraw.SetPx(tex, 22, headY - 3, p.ManeTip);
                PixelDraw.SetPx(tex, 28, headY - 2, p.ManeTip);
            }
        }

        private static void DrawSide(
            Texture2D tex,
            int f,
            bool isIdle,
            int bob,
            int wingPhase,
            in BloodFormPalette p)
        {
            // Right-facing monstrous profile (mirrored for left)
            int legStride = isIdle ? 0 : (f == 0 ? 4 : (f == 2 ? -4 : 0));
            int frontLift = isIdle ? 0 : (f == 1 ? 2 : 0);
            int backLift = isIdle ? 0 : (f == 3 ? 2 : 0);

            // 1. Huge swept-back demonic wings
            DrawDemonicWingsSide(tex, bob, wingPhase, isIdle, in p);

            // 2. Tattered blood shroud streaming behind waist
            int billow = isIdle ? (f == 1 ? 1 : 0) : (f == 1 ? 2 : (f == 3 ? 0 : 1));
            for (int row = 0; row < 12; row++)
            {
                int y = 10 + bob + row;
                float t = row / 11f;
                int leftX = Mathf.RoundToInt(Mathf.Lerp(9 - billow, 16, t));
                int rightX = Mathf.RoundToInt(Mathf.Lerp(18, 22, t));
                PixelDraw.FillRect(tex, leftX, y, rightX - leftX, 1, p.BodyDeep);
                if (row < 8)
                {
                    PixelDraw.FillRect(tex, leftX + 1, y, Mathf.Max(1, (rightX - leftX) / 2), 1, p.WingMemDark);
                    PixelDraw.SetPx(tex, leftX, y, p.VeinMid);
                }
            }

            // 3. Far-side reaching arm (behind torso, adds menacing depth)
            int farSwing = isIdle ? (f == 1 ? 1 : 0) : (f == 0 ? -2 : (f == 2 ? 2 : 0));
            PixelDraw.DrawLine(tex, 25, 27 + bob, 33 + farSwing, 22 + bob, p.BodyDeep, 3);
            PixelDraw.DrawLine(tex, 34 + farSwing, 22 + bob, 38 + farSwing, 19 + bob, p.ClawTip);
            PixelDraw.DrawLine(tex, 33 + farSwing, 20 + bob, 37 + farSwing, 17 + bob, p.ClawMid);

            // 4. Muscular digitigrade back & front legs
            int backLegX = 18 - legStride;
            int frontLegX = 20 + legStride;

            // Back leg (darker)
            PixelDraw.FillRect(tex, backLegX, 7 + backLift, 5, 10 - backLift, p.BodyDeep);
            PixelDraw.FillRect(tex, backLegX + 1, 7 + backLift, 7, 2, p.BodyDeep);
            PixelDraw.SetPx(tex, backLegX + 7, 7 + backLift, p.ClawTip);

            // Front leg (muscular + crimson veined)
            PixelDraw.FillRect(tex, frontLegX, 7 + frontLift, 5, 10 - frontLift, p.BodyDark);
            PixelDraw.FillRect(tex, frontLegX + 2, 9 + frontLift, 2, 6, p.BodyMid);
            PixelDraw.DrawLine(tex, frontLegX + 2, 9 + frontLift, frontLegX + 3, 15 + frontLift, p.VeinMid);
            PixelDraw.FillRect(tex, frontLegX, 7 + frontLift, 8, 2, p.BodyDeep);
            PixelDraw.SetPx(tex, frontLegX + 6, 7 + frontLift, p.ClawBase);
            PixelDraw.SetPx(tex, frontLegX + 7, 7 + frontLift, p.ClawMid);
            PixelDraw.SetPx(tex, frontLegX + 8, 7 + frontLift, p.ClawTip);

            // 5. Hunched muscular obsidian torso leaning forward
            int torsoY = 16 + bob;
            PixelDraw.FillEllipse(tex, 22f, torsoY + 9.5f, 7.8f, 8.6f, p.BodyDark);
            PixelDraw.FillEllipse(tex, 23.5f, torsoY + 10.5f, 5.5f, 6.4f, p.BodyMid);
            // Hunched dorsal ridge & spine spikes along back
            PixelDraw.DrawLine(tex, 16, torsoY + 15, 14, torsoY + 17, p.HornMid);
            PixelDraw.SetPx(tex, 13, torsoY + 18, p.VeinBright);
            PixelDraw.DrawLine(tex, 15, torsoY + 11, 13, torsoY + 12, p.HornMid);
            PixelDraw.SetPx(tex, 12, torsoY + 13, p.VeinMid);
            // Glowing crimson chest/rib veins on side
            PixelDraw.DrawLine(tex, 26, torsoY + 12, 22, torsoY + 10, p.VeinBright);
            PixelDraw.DrawLine(tex, 27, torsoY + 9, 23, torsoY + 7, p.VeinMid);
            PixelDraw.SetPx(tex, 26, torsoY + 11, p.VeinCore);

            // 6. Hunched forward-thrusting horned beast head (side profile)
            int headY = 30 + bob;
            // Swept-back wild crimson-tipped mane
            PixelDraw.FillEllipse(tex, 22f, headY + 6.5f, 7.5f, 6.2f, p.ManeDark);
            PixelDraw.DrawLine(tex, 17, headY + 9, 12, headY + 10, p.ManeCrimson, 2);
            PixelDraw.SetPx(tex, 11, headY + 11, p.ManeTip);
            PixelDraw.DrawLine(tex, 17, headY + 6, 11, headY + 5, p.ManeCrimson, 2);
            PixelDraw.SetPx(tex, 10, headY + 4, p.ManeTip);
            PixelDraw.DrawLine(tex, 18, headY + 3, 13, headY + 1, p.ManeCrimson);
            PixelDraw.SetPx(tex, 12, headY, p.ManeTip);

            // Swept-back demonic bat-ear
            PixelDraw.DrawLine(tex, 20, headY + 7, 14, headY + 10, p.BodyDark, 2);
            PixelDraw.DrawLine(tex, 19, headY + 7, 15, headY + 9, p.WingMemMid);
            PixelDraw.SetPx(tex, 13, headY + 11, p.ManeTip);

            // Curved obsidian horns sweeping up & forward/back
            // Far horn
            PixelDraw.DrawLine(tex, 24, headY + 11, 22, headY + 15, p.HornDark, 2);
            PixelDraw.DrawLine(tex, 22, headY + 15, 25, Mathf.Min(50, headY + 19), p.HornDark);
            PixelDraw.SetPx(tex, 25, Mathf.Min(50, headY + 19), p.HornTip);
            // Near horn
            PixelDraw.DrawLine(tex, 22, headY + 10, 18, headY + 15, p.HornDark, 2);
            PixelDraw.DrawLine(tex, 18, headY + 15, 21, Mathf.Min(50, headY + 19), p.HornDark, 2);
            PixelDraw.DrawLine(tex, 22, headY + 11, 19, headY + 15, p.HornMid);
            PixelDraw.SetPx(tex, 21, Mathf.Min(50, headY + 19), p.VeinBright);

            // Snarling beast profile skull & jutting jaw
            PixelDraw.FillRect(tex, 21, headY + 2, 11, 9, p.BodyDark);
            PixelDraw.FillRect(tex, 23, headY + 3, 8, 7, p.BodyMid);
            PixelDraw.FillRect(tex, 25, headY + 8, 6, 2, p.BodyHi);
            // Jutting predatory snout
            PixelDraw.FillRect(tex, 31, headY + 4, 3, 3, p.BodyDark);
            PixelDraw.SetPx(tex, 33, headY + 6, p.BodyHi);

            // Blazing scarlet/white eye (side profile)
            PixelDraw.DrawLine(tex, 26, headY + 8, 31, headY + 7, p.BodyDeep);
            PixelDraw.FillRect(tex, 27, headY + 5, 4, 2, p.EyeGlow);
            PixelDraw.FillRect(tex, 28, headY + 5, 2, 2, p.EyeScarlet);
            PixelDraw.SetPx(tex, 29, headY + 6, p.EyeCore);
            PixelDraw.SetPx(tex, 30, headY + 5, p.EyeCore);
            PixelDraw.BlendPx(tex, 29, headY + 4, PixelDraw.Alpha(p.EyeScarlet, 0.45f));

            // Bloodied open snarling fanged maw
            PixelDraw.FillRect(tex, 27, headY, 7, 4, p.MawDark);
            PixelDraw.FillRect(tex, 28, headY + 1, 5, 2, p.MawBlood);
            PixelDraw.FillRect(tex, 31, headY + 2, 1, 2, p.FangIvory);
            PixelDraw.SetPx(tex, 31, headY + 1, p.FangIvory);
            PixelDraw.SetPx(tex, 29, headY + 2, p.FangIvory);
            PixelDraw.SetPx(tex, 30, headY, p.FangIvory);
            PixelDraw.SetPx(tex, 32, headY - 1, p.BloodDrip);
            if ((f & 1) == 1)
            {
                PixelDraw.SetPx(tex, 32, headY - 2, p.BloodDrip);
            }

            // 7. Foreground muscular slashing arm & long dripping crimson claws
            int armSwing = isIdle ? (f == 1 ? 1 : 0) : (f == 0 ? 2 : (f == 2 ? -2 : 0));
            int handX = Mathf.Clamp(32 + armSwing, 28, 35);
            int handY = 18 + bob + (isIdle ? 0 : (f == 1 ? 1 : 0));

            PixelDraw.DrawLine(tex, 21, torsoY + 12, 27, handY + 4, p.BodyDark, 4);
            PixelDraw.DrawLine(tex, 22, torsoY + 12, 27, handY + 5, p.BodyMid, 2);
            PixelDraw.DrawLine(tex, 27, handY + 4, handX, handY, p.BodyDark, 3);
            PixelDraw.DrawLine(tex, 23, torsoY + 10, handX - 1, handY + 1, p.VeinBright);

            // Clawed fist + 3 sweeping dripping crimson claws extending forward
            PixelDraw.FillRect(tex, handX - 1, handY - 1, 4, 4, p.BodyDeep);
            PixelDraw.DrawLine(tex, handX + 2, handY + 2, Mathf.Min(42, handX + 7), handY + 1, p.ClawTip);
            PixelDraw.SetPx(tex, handX + 3, handY + 2, p.ClawBase);
            PixelDraw.DrawLine(tex, handX + 2, handY, Mathf.Min(42, handX + 8), handY - 2, p.ClawMid);
            PixelDraw.SetPx(tex, handX + 4, handY, p.ClawBase);
            PixelDraw.DrawLine(tex, handX + 1, handY - 1, Mathf.Min(41, handX + 6), handY - 4, p.ClawTip);
            PixelDraw.SetPx(tex, Mathf.Min(41, handX + 6), Mathf.Max(7, handY - 5), p.BloodDrip);
            PixelDraw.SetPx(tex, Mathf.Min(42, handX + 7), Mathf.Max(7, handY - 3), p.BloodDrip);
        }
    }
}
