using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Boss 1 - Fenrir, Alpha Primordial (Colossal Primal Ember-Maned Werewolf).
    /// 64x64 procedural gothic pixel-art renderer with 4-frame predatory walk and 4-frame carnage rend.
    /// </summary>
    internal static class BossFenrirSprite
    {
        private static readonly Color FurDeep = PixelDraw.Hex("#140f18");
        private static readonly Color FurDark = PixelDraw.Hex("#281f30");
        private static readonly Color FurMid = PixelDraw.Hex("#493b54");
        private static readonly Color FurLight = PixelDraw.Hex("#7a6b87");
        private static readonly Color FurRim = PixelDraw.Hex("#a899b8");

        private static readonly Color CrimsonDeep = PixelDraw.Hex("#5c0d14");
        private static readonly Color CrimsonDark = PixelDraw.Hex("#991b1b");
        private static readonly Color CrimsonMid = PixelDraw.Hex("#dc2626");
        private static readonly Color MawHi = PixelDraw.Hex("#f87171");

        private static readonly Color EmberDark = PixelDraw.Hex("#c2410c");
        private static readonly Color EmberMid = PixelDraw.Hex("#f97316");
        private static readonly Color EmberGold = PixelDraw.Hex("#fde047");

        private static readonly Color IronDeep = PixelDraw.Hex("#1e2330");
        private static readonly Color IronMid = PixelDraw.Hex("#475569");
        private static readonly Color IronHi = PixelDraw.Hex("#cbd5e1");

        private static readonly Color ClawShade = PixelDraw.Hex("#cbd5e1");
        private static readonly Color ClawIvory = PixelDraw.Hex("#f8fafc");

        private static readonly int[] WalkBob = { 0, 2, 0, -1 };
        private static readonly int[] WalkTail = { -3, 1, 4, 0 };
        private static readonly int[] LStepY = { 7, 10, 8, 7 };
        private static readonly int[] RStepY = { 8, 7, 7, 10 };
        private static readonly int[] AtkBob = { 2, -2, -3, -1 };
        private static readonly int[] AtkTail = { 4, -2, -4, 2 };
        private static readonly int[] ManeX = { 13, 17, 21, 26, 32, 38, 43, 47, 51 };
        private static readonly int[] ManeH = { 6, 8, 9, 10, 11, 10, 9, 8, 6 };

        internal static void Draw(Texture2D tex, int f, bool attacking)
        {
            int frame = BossSpriteShared.Wrap4(f);
            int bob = attacking ? AtkBob[frame] : WalkBob[frame];
            int tailWhip = attacking ? AtkTail[frame] : WalkTail[frame];
            int lFootY = attacking ? 7 : LStepY[frame];
            int rFootY = attacking ? 7 : RStepY[frame];
            int lLegX = attacking ? (frame == 0 ? 15 : 13) : 16;
            int rLegX = attacking ? (frame == 0 ? 43 : 45) : 42;

            // 1. Wide menacing ground shadow
            BossSpriteShared.DrawGroundShadow(tex, 32f, 4.2f, attacking ? 22.0f : 19.0f, 3.3f, 0.52f);

            // 2. Sweeping primal bushy ember-tipped tail whipping behind left flank
            DrawPrimalTail(tex, bob, tailWhip, frame);

            // 3. Huge digitigrade clawed hind legs
            DrawDigitigradeLeg(tex, lLegX, lFootY, bob, true);
            DrawDigitigradeLeg(tex, rLegX, rFootY, bob, false);

            // 4. Massive hunched muscular werewolf torso with crimson under-fur & chest scars
            int torsoY = 20 + bob;
            DrawBeastTorso(tex, torsoY, frame, attacking);

            // 5. Blazing jagged ember mane flickering dynamically around shoulders & back
            DrawEmberMane(tex, torsoY, frame, attacking);

            // 6. Broken iron inquisitor neck-shackle & dangling broken chain links
            DrawNeckShackle(tex, torsoY, frame, attacking);

            // 7. Massive clawed arms & broken wrist chains
            DrawArmsAndClaws(tex, torsoY, frame, attacking, out Vector2 lClawPos, out Vector2 rClawPos);

            // 8. Fearsome sculpted Alpha wolf head, shredded ears, glowing gold eyes, fanged maw
            int headY = attacking ? (frame == 0 ? 39 + bob : 35 + bob) : (37 + bob);
            DrawAlphaHead(tex, headY, frame, attacking);

            // 9. Crisp gothic dark outline (minY = 6 preserves soft ground shadow)
            PixelDraw.AddPixelOutline(tex, BossSpriteShared.OutlineCol, 6);

            // 10. Post-outline ember aura, savage claw slash arcs, sparks, and eye flares
            DrawPostOutlineVfx(tex, torsoY, headY, frame, attacking, lClawPos, rClawPos);
        }

        private static void DrawPrimalTail(Texture2D tex, int bob, int tailWhip, int frame)
        {
            float midY = 22f + bob + tailWhip * 0.5f;
            float tipX = 4.5f;
            float tipY = 26f + bob + tailWhip;

            PixelArtShapes.DrawTaperedLine(tex, 16f, 20f + bob, 9f, midY, 4.0f, 3.4f, FurDark);
            PixelArtShapes.FillShadedEllipse(tex, 9f, midY, 4.8f, 3.2f, FurDeep, FurDark, FurMid);
            PixelArtShapes.FillShadedEllipse(tex, tipX + 2f, tipY - 1f, 3.5f, 2.6f, CrimsonDeep, CrimsonDark, CrimsonMid);

            int flicker = (frame == 1 || frame == 3) ? 1 : 0;
            PixelArtShapes.FillTriangle(tex, tipX + 2f, tipY + 1f, Mathf.Max(2.5f, tipX - 2f), tipY + 2f + flicker, tipX + 1f, tipY - 3f, EmberMid);
            PixelDraw.SetPx(tex, Mathf.Max(3, (int)(tipX - 1f)), (int)(tipY + 1f + flicker), EmberGold);
        }

        private static void DrawDigitigradeLeg(Texture2D tex, int x, int footY, int bob, bool isLeft)
        {
            int dir = isLeft ? -1 : 1;
            int hipY = 22 + bob;
            int kneeY = 15 + (bob / 2);

            PixelArtShapes.FillShadedEllipse(tex, x + 3f, hipY, 5.8f, 6.2f, FurDeep, FurDark, FurMid);
            PixelArtShapes.FillShadedEllipse(tex, x + 3f - dir, hipY + 1f, 3.2f, 3.8f, CrimsonDeep, CrimsonDark, CrimsonMid);
            PixelArtShapes.FillShadedTrapezoid(
                tex, footY + 3, x + (isLeft ? 0 : 1), x + (isLeft ? 6 : 7),
                kneeY + 3, x + (isLeft ? -1 : 2), x + (isLeft ? 7 : 8), FurDeep, FurDark, FurMid);

            int pawX = x + (isLeft ? -2 : 0);
            PixelDraw.FillRect(tex, pawX, footY + 1, 9, 3, FurDeep);
            PixelDraw.FillRect(tex, pawX + 1, footY + 2, 7, 2, FurDark);

            int baseClaw = isLeft ? pawX - 1 : pawX + 2;
            for (int c = 0; c < 3; c++)
            {
                PixelDraw.SetPx(tex, baseClaw + c * 3, footY, ClawIvory);
                PixelDraw.SetPx(tex, baseClaw + c * 3, footY + 1, ClawShade);
            }
        }

        private static void DrawBeastTorso(Texture2D tex, int torsoY, int frame, bool attacking)
        {
            PixelArtShapes.FillShadedTrapezoid(tex, torsoY - 2, 21, 43, torsoY + 13, 14, 50, FurDeep, FurDark, FurMid);
            PixelArtShapes.FillShadedEllipse(tex, 32f, torsoY + 11f, 17.5f, 11.5f, FurDeep, FurDark, FurMid);
            PixelArtShapes.FillShadedEllipse(tex, 19f, torsoY + 10f, 5.2f, 6.2f, CrimsonDeep, CrimsonDark, CrimsonMid);
            PixelArtShapes.FillShadedEllipse(tex, 45f, torsoY + 10f, 5.2f, 6.2f, CrimsonDeep, CrimsonDark, CrimsonMid);

            // Sculpted pectoral & ribcage storm-grey fur highlight + jagged belly tufts
            PixelArtShapes.FillShadedEllipse(tex, 27f, torsoY + 10f, 5.8f, 5.0f, FurDark, FurMid, FurLight);
            PixelArtShapes.FillShadedEllipse(tex, 37f, torsoY + 10f, 5.8f, 5.0f, FurDark, FurMid, FurLight);
            PixelArtShapes.FillShadedEllipse(tex, 32f, torsoY + 4.5f, 7.5f, 5.5f, FurDark, FurMid, FurLight);
            PixelArtShapes.FillTriangle(tex, 29f, torsoY + 1f, 32f, torsoY - 3f, 35f, torsoY + 1f, FurDark);
            PixelArtShapes.FillTriangle(tex, 25f, torsoY + 3f, 27f, torsoY - 1f, 29f, torsoY + 3f, FurMid);
            PixelArtShapes.FillTriangle(tex, 35f, torsoY + 3f, 37f, torsoY - 1f, 39f, torsoY + 3f, FurMid);

            // Raw crimson battle scars across the Alpha's chest
            PixelDraw.DrawLine(tex, 25, torsoY + 12, 33, torsoY + 6, CrimsonMid);
            PixelDraw.DrawLine(tex, 28, torsoY + 13, 36, torsoY + 7, CrimsonDark);
            if (attacking && (frame == 1 || frame == 2))
            {
                PixelDraw.SetPx(tex, 29, torsoY + 9, EmberMid);
                PixelDraw.SetPx(tex, 32, torsoY + 10, EmberMid);
            }
        }

        private static void DrawEmberMane(Texture2D tex, int torsoY, int frame, bool attacking)
        {
            int maneBaseY = torsoY + 16;
            int surge = attacking ? (frame == 0 || frame == 2 ? 3 : 2) : 0;

            PixelDraw.FillEllipse(tex, 32f, maneBaseY + 2f, 18.5f, 7.2f, CrimsonDark);
            PixelDraw.FillEllipse(tex, 32f, maneBaseY + 3f, 15.5f, 5.6f, EmberDark);
            PixelDraw.FillEllipse(tex, 32f, maneBaseY + 3.5f, 12.0f, 4.2f, EmberMid);

            for (int i = 0; i < ManeX.Length; i++)
            {
                int wave = ((i + frame) % 4 == 0) ? 2 : (((i + frame) % 2 == 0) ? 1 : -1);
                int lean = (i < 4 ? -2 : (i > 4 ? 2 : (frame - 1)));
                int sx = ManeX[i];
                int tipY = Mathf.Min(59, maneBaseY + 2 + ManeH[i] + wave + surge);
                int tipX = Mathf.Clamp(sx + lean, 4, 59);
                Color outer = (i == 0 || i == ManeX.Length - 1) ? CrimsonMid : EmberDark;

                PixelArtShapes.FillTriangle(tex, sx - 2.6f, maneBaseY + 1f, sx + 2.6f, maneBaseY + 1f, tipX, tipY, outer);
                PixelArtShapes.FillTriangle(tex, sx - 1.5f, maneBaseY + 2f, sx + 1.5f, maneBaseY + 2f, tipX, tipY - 1f, EmberMid);
                PixelDraw.SetPx(tex, tipX, tipY - 1, EmberGold);
                if (attacking && (frame == 0 || frame == 2))
                {
                    PixelDraw.SetPx(tex, tipX, Mathf.Min(60, tipY), EmberGold);
                }
            }
        }

        private static void DrawNeckShackle(Texture2D tex, int torsoY, int frame, bool attacking)
        {
            int sy = torsoY + 15;
            PixelArtShapes.DrawArc(tex, 32f, sy + 2f, 9.5f, 3.4f, 200f, 340f, IronDeep, 1.8f, false);
            PixelArtShapes.DrawArc(tex, 32f, sy + 2.3f, 9.2f, 3.0f, 210f, 330f, IronMid, 1.0f, false);
            PixelDraw.SetPx(tex, 25, sy, IronHi);
            PixelDraw.SetPx(tex, 32, sy - 1, IronHi);
            PixelDraw.SetPx(tex, 39, sy, IronHi);

            int swing = (frame == 1 ? 2 : (frame == 3 ? -2 : 0)) + (attacking ? -2 : 0);
            DrawChainLinks(tex, 27, sy - 1, 26 + swing, sy - 9, 3);
        }

        private static void DrawChainLinks(Texture2D tex, int x0, int y0, int x1, int y1, int links)
        {
            for (int i = 0; i < links; i++)
            {
                float t = (i + 0.5f) / links;
                int lx = Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(x0, x1, t)), 3, 60);
                int ly = Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(y0, y1, t)), 7, 59);
                if ((i & 1) == 0)
                {
                    PixelDraw.FillRect(tex, lx - 1, ly - 1, 3, 3, IronDeep);
                    PixelDraw.SetPx(tex, lx, ly, IronMid);
                    PixelDraw.SetPx(tex, lx - 1, ly + 1, IronHi);
                }
                else
                {
                    PixelDraw.FillRect(tex, lx - 1, ly, 3, 2, IronMid);
                    PixelDraw.SetPx(tex, lx, ly + 1, IronHi);
                }
            }
        }

        private static void DrawArmsAndClaws(
            Texture2D tex, int torsoY, int frame, bool attacking, out Vector2 lClawPos, out Vector2 rClawPos)
        {
            Vector2 lSh = new Vector2(15f, torsoY + 13f);
            Vector2 rSh = new Vector2(49f, torsoY + 13f);
            PixelArtShapes.FillShadedEllipse(tex, lSh.x, lSh.y, 6.0f, 5.2f, FurDeep, FurDark, FurMid);
            PixelArtShapes.FillShadedEllipse(tex, rSh.x, rSh.y, 6.0f, 5.2f, FurDeep, FurDark, FurMid);

            Vector2 lElb, lHand, rElb, rHand;
            if (!attacking)
            {
                int[] lSw = { -2, 2, 1, -1 };
                int[] rSw = { 1, -1, -2, 2 };
                lElb = new Vector2(9f, torsoY + 4f + lSw[frame]);
                lHand = new Vector2(8f, torsoY - 5f + lSw[frame]);
                rElb = new Vector2(55f, torsoY + 4f + rSw[frame]);
                rHand = new Vector2(56f, torsoY - 5f + rSw[frame]);
                lClawPos = new Vector2(lHand.x - 1f, lHand.y - 3f);
                rClawPos = new Vector2(rHand.x + 1f, rHand.y - 3f);
            }
            else if (frame == 0)
            {
                lElb = new Vector2(8f, torsoY + 16f);
                lHand = new Vector2(6f, torsoY + 23f);
                rElb = new Vector2(56f, torsoY + 16f);
                rHand = new Vector2(58f, torsoY + 23f);
                lClawPos = new Vector2(lHand.x - 1f, lHand.y + 3f);
                rClawPos = new Vector2(rHand.x + 1f, rHand.y + 3f);
            }
            else if (frame == 1)
            {
                lElb = new Vector2(8f, torsoY + 10f);
                lHand = new Vector2(15f, torsoY - 3f);
                rElb = new Vector2(56f, torsoY + 10f);
                rHand = new Vector2(49f, torsoY - 3f);
                lClawPos = new Vector2(lHand.x + 3f, lHand.y - 3f);
                rClawPos = new Vector2(rHand.x - 3f, rHand.y - 3f);
            }
            else if (frame == 2)
            {
                lElb = new Vector2(12f, torsoY + 5f);
                lHand = new Vector2(26f, torsoY - 4f);
                rElb = new Vector2(52f, torsoY + 5f);
                rHand = new Vector2(38f, torsoY - 4f);
                lClawPos = new Vector2(32f, torsoY - 6f);
                rClawPos = new Vector2(32f, torsoY - 6f);
            }
            else
            {
                lElb = new Vector2(9f, torsoY + 5f);
                lHand = new Vector2(6f, torsoY - 3f);
                rElb = new Vector2(55f, torsoY + 5f);
                rHand = new Vector2(58f, torsoY - 3f);
                lClawPos = new Vector2(lHand.x - 2f, lHand.y - 3f);
                rClawPos = new Vector2(rHand.x + 2f, rHand.y - 3f);
            }

            DrawSingleBeastArm(tex, lSh, lElb, lHand, -1, attacking, frame);
            DrawSingleBeastArm(tex, rSh, rElb, rHand, 1, attacking, frame);
        }

        private static void DrawSingleBeastArm(
            Texture2D tex, Vector2 sh, Vector2 elb, Vector2 hand, int dir, bool heatedClaws, int frame)
        {
            PixelArtShapes.DrawTaperedLine(tex, sh.x, sh.y, elb.x, elb.y, 4.2f, 3.6f, FurDark);
            PixelArtShapes.DrawTaperedLine(tex, sh.x - dir, sh.y + 1f, elb.x - dir, elb.y + 1f, 2.2f, 1.8f, FurMid);
            PixelArtShapes.DrawTaperedLine(tex, elb.x, elb.y, hand.x, hand.y, 3.8f, 3.2f, FurDark);
            PixelArtShapes.DrawTaperedLine(tex, elb.x + dir, elb.y, hand.x + dir, hand.y + 1f, 1.8f, 1.4f, CrimsonDark);

            // Broken heavy iron wrist shackle + swinging broken chain
            int wx = Mathf.RoundToInt(Mathf.Lerp(elb.x, hand.x, 0.72f));
            int wy = Mathf.RoundToInt(Mathf.Lerp(elb.y, hand.y, 0.72f));
            PixelDraw.FillRect(tex, wx - 2, wy - 1, 5, 3, IronDeep);
            PixelDraw.FillRect(tex, wx - 1, wy, 3, 1, IronHi);
            DrawChainLinks(tex, wx, wy - 1, wx + dir * (2 + (frame % 2)), Mathf.Max(8, wy - 8), 3);

            // Massive beast hand & 4 wicked curved claws
            PixelArtShapes.FillShadedEllipse(tex, hand.x, hand.y, 3.6f, 3.0f, FurDeep, FurDark, FurMid);
            Color tipCol = heatedClaws ? EmberGold : ClawIvory;
            Color midCol = heatedClaws ? EmberMid : ClawShade;
            float clawDirY = (heatedClaws && frame == 0) ? 1f : -1f;

            for (int c = 0; c < 4; c++)
            {
                float cx0 = hand.x + (c - 1.5f) * 1.9f;
                float cy0 = hand.y + clawDirY * 1.5f;
                float cx1 = Mathf.Clamp(cx0 + dir * 1.2f, 2f, 61f);
                float cy1 = Mathf.Clamp(cy0 + clawDirY * 4.2f, 7f, 60f);
                PixelArtShapes.DrawTaperedLine(tex, cx0, cy0, cx1, cy1, 0.9f, 0.4f, midCol);
                PixelDraw.SetPx(tex, Mathf.RoundToInt(cx1), Mathf.RoundToInt(cy1), tipCol);
            }
        }

        private static void DrawAlphaHead(Texture2D tex, int headY, int frame, bool attacking)
        {
            PixelArtShapes.FillShadedEllipse(tex, 32f, headY + 5f, 10.5f, 7.2f, FurDeep, FurDark, FurMid);
            PixelArtShapes.FillShadedEllipse(tex, 32f, headY + 7.5f, 8.2f, 5.0f, FurDark, FurMid, FurLight);

            // Flaring ember-tipped cheek mane ruffs
            PixelArtShapes.FillTriangle(tex, 22f, headY + 3f, 15f, headY + 5f, 21f, headY + 8f, EmberDark);
            PixelArtShapes.FillTriangle(tex, 42f, headY + 3f, 49f, headY + 5f, 43f, headY + 8f, EmberDark);
            PixelDraw.SetPx(tex, 15, headY + 5, EmberGold);
            PixelDraw.SetPx(tex, 49, headY + 5, EmberGold);
            PixelArtShapes.FillTriangle(tex, 23f, headY + 1f, 17f, headY + 1f, 22f, headY + 4f, CrimsonMid);
            PixelArtShapes.FillTriangle(tex, 41f, headY + 1f, 47f, headY + 1f, 42f, headY + 4f, CrimsonMid);

            // Tall shredded pointed alpha wolf ears with battle notches
            int earBase = headY + 9;
            int earTip = Mathf.Min(60, headY + 18);
            PixelArtShapes.FillTriangle(tex, 22f, earBase, 27f, earBase + 1f, 20f, earTip, FurDark);
            PixelArtShapes.FillTriangle(tex, 23f, earBase + 1f, 26f, earBase + 1f, 21.5f, earTip - 2f, CrimsonMid);
            PixelDraw.SetPx(tex, 20, earTip, EmberMid);
            PixelDraw.SetPx(tex, 21, earBase + 5, FurDeep);

            PixelArtShapes.FillTriangle(tex, 42f, earBase, 37f, earBase + 1f, 44f, earTip, FurDark);
            PixelArtShapes.FillTriangle(tex, 41f, earBase + 1f, 38f, earBase + 1f, 42.5f, earTip - 2f, CrimsonMid);
            PixelDraw.SetPx(tex, 44, earTip, EmberMid);
            PixelDraw.SetPx(tex, 43, earBase + 4, FurDeep);

            // Crimson alpha crest, predatory brow & molten-gold eyes
            PixelArtShapes.FillTriangle(tex, 27f, headY + 9f, 37f, headY + 9f, 32f, headY + 13f, CrimsonMid);
            PixelDraw.SetPx(tex, 32, headY + 12, EmberMid);
            PixelDraw.DrawLine(tex, 23, headY + 8, 30, headY + 6, FurDeep, 2);
            PixelDraw.DrawLine(tex, 41, headY + 8, 34, headY + 6, FurDeep, 2);

            bool flare = attacking && (frame == 0 || frame == 2);
            BossSpriteShared.DrawGlowingEye(tex, 25, headY + 5, EmberGold, EmberMid, CrimsonMid, flare);
            BossSpriteShared.DrawGlowingEye(tex, 37, headY + 5, EmberGold, EmberMid, CrimsonMid, flare);

            // Sculpted lupine muzzle, nose & gaping roaring fanged maw
            PixelArtShapes.FillShadedEllipse(tex, 32f, headY + 2.5f, 6.2f, 3.5f, FurDeep, FurMid, FurRim);
            PixelDraw.FillRect(tex, 30, headY + 3, 4, 2, FurDeep);
            PixelDraw.SetPx(tex, 31, headY + 4, FurLight);

            bool wideRoar = attacking && (frame == 0 || frame == 2);
            int mawH = wideRoar ? 7 : (attacking ? 5 : 4);
            int jawBot = headY - mawH + 2;
            PixelArtShapes.FillTrapezoid(tex, jawBot - 1, 26, 38, headY + 2, 24, 40, FurDeep);
            PixelArtShapes.FillTrapezoid(tex, jawBot, 27, 37, headY + 1, 26, 38, CrimsonDeep);
            PixelDraw.FillRect(tex, 28, jawBot + 1, 8, Mathf.Max(2, mawH - 2), CrimsonMid);
            PixelDraw.FillRect(tex, 30, jawBot + 1, 4, 2, MawHi);

            PixelDraw.FillRect(tex, 26, headY - 1, 2, 3, ClawIvory);
            PixelDraw.SetPx(tex, 27, headY - 2, ClawIvory);
            PixelDraw.FillRect(tex, 36, headY - 1, 2, 3, ClawIvory);
            PixelDraw.SetPx(tex, 36, headY - 2, ClawIvory);
            PixelDraw.SetPx(tex, 30, headY, ClawShade);
            PixelDraw.SetPx(tex, 33, headY, ClawShade);
            PixelDraw.FillRect(tex, 28, jawBot, 1, 2, ClawIvory);
            PixelDraw.FillRect(tex, 35, jawBot, 1, 2, ClawIvory);
        }

        private static void DrawPostOutlineVfx(
            Texture2D tex, int torsoY, int headY, int frame, bool attacking, Vector2 lClawPos, Vector2 rClawPos)
        {
            PixelDraw.AddRadialGlow(tex, 32f, torsoY + 20f, attacking ? 15f : 11f, PixelDraw.Alpha(EmberDark, attacking ? 0.36f : 0.24f), 2.0f);
            PixelDraw.AddRadialGlow(tex, 26f, headY + 6f, attacking ? 6.0f : 3.8f, PixelDraw.Alpha(EmberMid, 0.55f), 1.8f);
            PixelDraw.AddRadialGlow(tex, 38f, headY + 6f, attacking ? 6.0f : 3.8f, PixelDraw.Alpha(EmberMid, 0.55f), 1.8f);

            int[] sparkX = { 12, 22, 42, 52 };
            for (int i = 0; i < sparkX.Length; i++)
            {
                int sx = sparkX[i] + ((frame == 1 || frame == 3) ? 1 : -1);
                int sy = Mathf.Clamp(torsoY + 22 + ((frame * 3 + i * 5) % 10), 10, 61);
                PixelDraw.BlendPx(tex, sx, sy, PixelDraw.Alpha(EmberGold, 0.85f));
                PixelDraw.BlendPx(tex, sx, sy - 1, PixelDraw.Alpha(EmberMid, 0.55f));
            }

            if (!attacking) return;

            if (frame == 0)
            {
                PixelDraw.AddRadialGlow(tex, 32f, headY, 8.5f, PixelDraw.Alpha(EmberMid, 0.45f), 1.8f);
                PixelArtShapes.DrawRing(tex, 32f, torsoY + 16f, 16f, 1.2f, PixelDraw.Alpha(EmberMid, 0.42f));
                PixelDraw.AddRadialGlow(tex, lClawPos.x, lClawPos.y, 5.5f, PixelDraw.Alpha(EmberGold, 0.50f), 1.7f);
                PixelDraw.AddRadialGlow(tex, rClawPos.x, rClawPos.y, 5.5f, PixelDraw.Alpha(EmberGold, 0.50f), 1.7f);
            }
            else if (frame == 1)
            {
                PixelArtShapes.DrawArc(tex, 20f, torsoY + 5f, 14f, 15f, 125f, 250f, PixelDraw.Alpha(EmberMid, 0.85f), 1.6f);
                PixelArtShapes.DrawArc(tex, 21f, torsoY + 5f, 11.5f, 12.5f, 130f, 245f, PixelDraw.Alpha(EmberGold, 0.90f), 1.0f);
                PixelArtShapes.DrawArc(tex, 44f, torsoY + 5f, 14f, 15f, -70f, 55f, PixelDraw.Alpha(EmberMid, 0.85f), 1.6f);
                PixelArtShapes.DrawArc(tex, 43f, torsoY + 5f, 11.5f, 12.5f, -65f, 50f, PixelDraw.Alpha(EmberGold, 0.90f), 1.0f);
            }
            else if (frame == 2)
            {
                PixelArtShapes.DrawArc(tex, 32f, torsoY + 2f, 19f, 11f, 195f, 345f, PixelDraw.Alpha(CrimsonMid, 0.80f), 2.0f);
                PixelArtShapes.DrawArc(tex, 32f, torsoY + 3f, 17f, 9.5f, 200f, 340f, PixelDraw.Alpha(EmberGold, 0.92f), 1.3f);
                PixelArtShapes.DrawArc(tex, 32f, torsoY + 4f, 14f, 8.0f, 210f, 330f, PixelDraw.Alpha(Color.white, 0.85f), 0.7f);
                PixelDraw.AddRadialGlow(tex, 32f, torsoY - 4f, 11.0f, PixelDraw.Alpha(EmberGold, 0.65f), 1.6f);
                PixelArtShapes.DrawSparkle(tex, 32, torsoY - 5, 6, Color.white, EmberGold);
                PixelArtShapes.DrawSparkle(tex, 26, headY + 6, 3, Color.white, EmberGold);
                PixelArtShapes.DrawSparkle(tex, 38, headY + 6, 3, Color.white, EmberGold);
            }
            else
            {
                PixelDraw.AddRadialGlow(tex, lClawPos.x, lClawPos.y, 6.5f, PixelDraw.Alpha(EmberMid, 0.48f), 1.8f);
                PixelDraw.AddRadialGlow(tex, rClawPos.x, rClawPos.y, 6.5f, PixelDraw.Alpha(EmberMid, 0.48f), 1.8f);
                for (int k = 0; k < 3; k++)
                {
                    int ly = Mathf.Clamp((int)lClawPos.y + 4 + k * 4, 8, 60);
                    int ry = Mathf.Clamp((int)rClawPos.y + 4 + k * 4, 8, 60);
                    PixelDraw.BlendPx(tex, (int)lClawPos.x + (k % 2), ly, PixelDraw.Alpha(EmberGold, 0.85f - k * 0.2f));
                    PixelDraw.BlendPx(tex, (int)rClawPos.x - (k % 2), ry, PixelDraw.Alpha(EmberGold, 0.85f - k * 0.2f));
                }
            }
        }
    }
}
