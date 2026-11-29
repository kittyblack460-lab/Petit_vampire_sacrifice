using System.Collections.Generic;
using UnityEngine;
using static CrimsonCampus.CharacterSpriteCommon;

namespace CrimsonCampus
{
    /// <summary>Procedural werewolf sprite.</summary>
    internal static class WerewolfSpriteService
    {
        // =====================================================================
        // 5. WEREWOLF SPRITE (40x44, ppu=23, pivot=(0.5, 0.08))
        // =====================================================================
        public static Sprite GetWerewolfSprite(int frame, bool isLunging = false)
        {
            int f = WrapIndex(frame, 4);
            string key = $"werewolf_{f}_{isLunging}";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(40, 44);

            Color furDeep = PixelDraw.Hex("#181820");
            Color furDark = PixelDraw.Hex("#272733");
            Color furMid = PixelDraw.Hex("#404254");
            Color furLight = PixelDraw.Hex("#6d718a");
            Color furSilver = PixelDraw.Hex("#a5abc2");
            Color earRed = PixelDraw.Hex("#9f1239");
            Color mawRed = PixelDraw.Hex("#dc2626");
            Color amberDark = PixelDraw.Hex("#d97706");
            Color amberBright = PixelDraw.Hex("#fde047");
            Color clawCol = PixelDraw.Hex("#f8fafc");
            Color clawShade = PixelDraw.Hex("#cbd5e1");

            int bob = isLunging ? -2 : (f == 1 ? 2 : (f == 3 ? 1 : 0));
            int tailWag = f == 1 ? 2 : (f == 3 ? -1 : 0);

            DrawGroundShadow(tex, 20f, 3.2f, isLunging ? 14.5f : 12.2f, 2.5f, 0.48f);

            // 1. Bushy silver-tipped wolf tail behind left hip
            int tailY = 14 + bob + tailWag;
            PixelDraw.FillEllipse(tex, 7f, tailY + 2f, 4.5f, 2.8f, furDark);
            PixelDraw.FillEllipse(tex, 4.5f, tailY + 4f, 3.2f, 2.2f, furMid);
            PixelDraw.FillRect(tex, 2, tailY + 4, 3, 2, furSilver);
            PixelDraw.SetPx(tex, 2, tailY + 6, furLight);

            // 2. Digitigrade muscular hind legs & clawed paws (y >= 7)
            int lFootY = isLunging ? 7 : (f == 1 ? 9 : 7);
            int rFootY = isLunging ? 7 : (f == 3 ? 9 : 7);
            int lLegX = isLunging ? 8 : 10;
            int rLegX = isLunging ? 25 : 24;

            // Left hind leg
            PixelDraw.FillRect(tex, lLegX, lFootY + 1, 6, 10 - (lFootY - 7), furDark);
            PixelDraw.FillRect(tex, lLegX + 1, lFootY + 3, 3, 6, furMid);
            PixelDraw.FillRect(tex, lLegX - 1, lFootY, 7, 2, furDeep);
            PixelDraw.SetPx(tex, lLegX - 1, lFootY, clawCol);
            PixelDraw.SetPx(tex, lLegX + 1, lFootY, clawCol);
            PixelDraw.SetPx(tex, lLegX + 3, lFootY, clawCol);

            // Right hind leg
            PixelDraw.FillRect(tex, rLegX, rFootY + 1, 6, 10 - (rFootY - 7), furDark);
            PixelDraw.FillRect(tex, rLegX + 2, rFootY + 3, 3, 6, furMid);
            PixelDraw.FillRect(tex, rLegX, rFootY, 7, 2, furDeep);
            PixelDraw.SetPx(tex, rLegX + 1, rFootY, clawCol);
            PixelDraw.SetPx(tex, rLegX + 3, rFootY, clawCol);
            PixelDraw.SetPx(tex, rLegX + 5, rFootY, clawCol);

            // 3. Hulking Beast Torso & Spiky Silver-Tipped Mane
            int torsoY = 14 + bob;
            PixelDraw.FillEllipse(tex, 20f, torsoY + 7f, 11.5f, 8.5f, furDark);
            PixelDraw.FillEllipse(tex, 20f, torsoY + 8f, 9.0f, 6.8f, furMid);
            // Muscular silver-grey chest ruff
            PixelDraw.FillEllipse(tex, 20f, torsoY + 6.5f, 5.5f, 5.2f, furLight);
            PixelDraw.FillRect(tex, 18, torsoY + 5, 4, 5, furSilver);
            // Fur tuft jags along shoulders & mane
            PixelDraw.FillRect(tex, 8, torsoY + 10, 4, 5, furDark);
            PixelDraw.FillRect(tex, 28, torsoY + 10, 4, 5, furDark);
            PixelDraw.SetPx(tex, 8, torsoY + 15, furSilver);
            PixelDraw.SetPx(tex, 11, torsoY + 16, furLight);
            PixelDraw.SetPx(tex, 28, torsoY + 16, furLight);
            PixelDraw.SetPx(tex, 31, torsoY + 15, furSilver);
            PixelDraw.SetPx(tex, 15, torsoY + 12, furSilver);
            PixelDraw.SetPx(tex, 24, torsoY + 12, furSilver);

            // 4. Muscular Forearms & Wicked White Claws
            if (!isLunging)
            {
                int lArmOff = f == 1 ? 2 : (f == 3 ? -1 : 0);
                int rArmOff = f == 3 ? 2 : (f == 1 ? -1 : 0);

                // Left arm
                PixelDraw.FillRect(tex, 5, 13 + bob + lArmOff, 5, 11, furDark);
                PixelDraw.FillRect(tex, 6, 15 + bob + lArmOff, 3, 7, furMid);
                PixelDraw.SetPx(tex, 6, 22 + bob + lArmOff, furSilver);
                // Left hand claws
                PixelDraw.FillRect(tex, 4, 10 + bob + lArmOff, 5, 3, furDeep);
                PixelDraw.FillRect(tex, 4, 8 + bob + lArmOff, 1, 2, clawCol);
                PixelDraw.FillRect(tex, 6, 8 + bob + lArmOff, 1, 2, clawCol);
                PixelDraw.FillRect(tex, 8, 9 + bob + lArmOff, 1, 2, clawShade);

                // Right arm
                PixelDraw.FillRect(tex, 30, 13 + bob + rArmOff, 5, 11, furDark);
                PixelDraw.FillRect(tex, 31, 15 + bob + rArmOff, 3, 7, furMid);
                PixelDraw.SetPx(tex, 33, 22 + bob + rArmOff, furSilver);
                // Right hand claws
                PixelDraw.FillRect(tex, 31, 10 + bob + rArmOff, 5, 3, furDeep);
                PixelDraw.FillRect(tex, 31, 9 + bob + rArmOff, 1, 2, clawShade);
                PixelDraw.FillRect(tex, 33, 8 + bob + rArmOff, 1, 2, clawCol);
                PixelDraw.FillRect(tex, 35, 8 + bob + rArmOff, 1, 2, clawCol);
            }
            else
            {
                // Ferocious double claw-swipe lunge pose!
                // Wide extended left slashing forearm
                PixelDraw.DrawLine(tex, 10, 21 + bob, 4, 17 + bob, furDark, 4);
                PixelDraw.DrawLine(tex, 10, 22 + bob, 5, 18 + bob, furMid, 2);
                PixelDraw.FillRect(tex, 2, 15 + bob, 4, 4, furDeep);
                // Extended slashing white claws
                PixelDraw.DrawLine(tex, 2, 18 + bob, 1, 14 + bob, clawCol);
                PixelDraw.DrawLine(tex, 4, 16 + bob, 2, 12 + bob, clawCol);
                PixelDraw.DrawLine(tex, 6, 15 + bob, 4, 11 + bob, clawShade);

                // Wide extended right slashing forearm
                PixelDraw.DrawLine(tex, 30, 21 + bob, 36, 17 + bob, furDark, 4);
                PixelDraw.DrawLine(tex, 30, 22 + bob, 35, 18 + bob, furMid, 2);
                PixelDraw.FillRect(tex, 34, 15 + bob, 4, 4, furDeep);
                // Extended slashing white claws
                PixelDraw.DrawLine(tex, 37, 18 + bob, 38, 14 + bob, clawCol);
                PixelDraw.DrawLine(tex, 35, 16 + bob, 37, 12 + bob, clawCol);
                PixelDraw.DrawLine(tex, 33, 15 + bob, 35, 11 + bob, clawShade);
            }

            // 5. Fierce Wolf Head, Pointed Ears, Glowing Amber Eyes & Snarling Maw
            int headY = isLunging ? (23 + bob) : (25 + bob);
            // Head base & jagged cheek fur
            PixelDraw.FillRect(tex, 11, headY, 18, 10, furDark);
            PixelDraw.FillRect(tex, 13, headY + 1, 14, 8, furMid);
            PixelDraw.FillRect(tex, 15, headY + 6, 10, 3, furLight);
            // Cheek fur spikes
            PixelDraw.FillRect(tex, 9, headY + 2, 2, 4, furDark);
            PixelDraw.SetPx(tex, 8, headY + 3, furSilver);
            PixelDraw.FillRect(tex, 29, headY + 2, 2, 4, furDark);
            PixelDraw.SetPx(tex, 31, headY + 3, furSilver);

            // Tall pointed wolf ears with crimson inner fur
            // Left ear
            PixelDraw.FillRect(tex, 11, headY + 9, 4, 4, furDark);
            PixelDraw.FillRect(tex, 11, headY + 12, 3, 2, furDark);
            PixelDraw.SetPx(tex, 11, headY + 14, furSilver);
            PixelDraw.FillRect(tex, 12, headY + 10, 2, 3, earRed);
            // Right ear
            PixelDraw.FillRect(tex, 25, headY + 9, 4, 4, furDark);
            PixelDraw.FillRect(tex, 26, headY + 12, 3, 2, furDark);
            PixelDraw.SetPx(tex, 28, headY + 14, furSilver);
            PixelDraw.FillRect(tex, 26, headY + 10, 2, 3, earRed);

            // Furrowed brow + blazing amber eyes
            PixelDraw.DrawLine(tex, 13, headY + 8, 17, headY + 7, furDeep);
            PixelDraw.DrawLine(tex, 26, headY + 8, 22, headY + 7, furDeep);
            PixelDraw.FillRect(tex, 14, headY + 5, 3, 2, amberDark);
            PixelDraw.FillRect(tex, 23, headY + 5, 3, 2, amberDark);
            PixelDraw.SetPx(tex, 15, headY + 6, amberBright);
            PixelDraw.SetPx(tex, 24, headY + 6, amberBright);
            if (isLunging)
            {
                PixelDraw.SetPx(tex, 15, headY + 5, Color.white);
                PixelDraw.SetPx(tex, 24, headY + 5, Color.white);
                PixelDraw.BlendPx(tex, 13, headY + 6, PixelDraw.Alpha(amberBright, 0.55f));
                PixelDraw.BlendPx(tex, 26, headY + 6, PixelDraw.Alpha(amberBright, 0.55f));
            }

            // Wolf snout & snarling crimson maw with ivory fangs
            int mawH = isLunging ? 4 : 3;
            PixelDraw.FillRect(tex, 15, headY - 1, 10, mawH + 1, furDeep);
            PixelDraw.FillRect(tex, 18, headY + 3, 4, 2, furDeep); // nose bridge
            PixelDraw.SetPx(tex, 19, headY + 4, furSilver);
            PixelDraw.FillRect(tex, 16, headY - 1, 8, mawH, mawRed);
            // Sharp ivory fangs
            PixelDraw.SetPx(tex, 16, headY + mawH - 2, clawCol);
            PixelDraw.SetPx(tex, 16, headY + mawH - 3, clawCol);
            PixelDraw.SetPx(tex, 23, headY + mawH - 2, clawCol);
            PixelDraw.SetPx(tex, 23, headY + mawH - 3, clawCol);
            if (isLunging)
            {
                PixelDraw.SetPx(tex, 18, headY, clawCol);
                PixelDraw.SetPx(tex, 21, headY, clawCol);
            }

            PixelDraw.AddPixelOutline(tex, OutlineCol, 6);
            Sprite sp = PixelDraw.ToSprite(tex, 23f, new Vector2(0.5f, 0.08f));
            SpriteCache[key] = sp;
            return sp;
        }
    }
}
