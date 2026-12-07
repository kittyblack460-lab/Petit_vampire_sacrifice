using UnityEngine;
using static CrimsonCampus.CharacterSpriteCommon;

namespace CrimsonCampus
{
    /// <summary>
    /// Procedural pixel-art sprites for permanent Post-Game companions:
    /// - Nightmare: loyal black cat with glowing crimson eyes (Extra Map 1 reward, +5% Blood).
    /// - Royal Entourage Bats: 3 small sleek vampire bats orbiting the player (Extra Map 2 reward, +3% Speed).
    /// </summary>
    internal static class CompanionSpriteService
    {
        public static Sprite GetNightmareCatSprite(int frame, bool isIdle)
        {
            int f = isIdle ? WrapIndex(frame, 2) : WrapIndex(frame, 4);
            string key = $"companion_nightmare_cat_{f}_{isIdle}";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            const int W = 26;
            const int H = 22;
            Texture2D tex = PixelDraw.CreateBlank(W, H);

            Color furDark = PixelDraw.Hex("#0b0710");
            Color furMid = PixelDraw.Hex("#181224");
            Color furHi = PixelDraw.Hex("#2e2442");
            Color earIn = PixelDraw.Hex("#6b102c");
            Color collarGold = PixelDraw.Hex("#f59e0b");
            Color eyeDark = PixelDraw.Hex("#9f1239");
            Color eyeMid = PixelDraw.Hex("#ff1f4b");
            Color eyeHi = PixelDraw.Hex("#ff8da1");

            // Ground shadow
            DrawGroundShadow(tex, 13f, 2.5f, 7.2f, 1.8f, 0.42f);

            int bob = isIdle ? 0 : ((f == 1 || f == 3) ? 1 : 0);

            // Animated curved tail on left side (facing right by default)
            int tailTipY = isIdle ? (f == 1 ? 15 : 14) : (f == 0 ? 14 : (f == 2 ? 16 : 15));
            int tailTipX = isIdle ? (f == 1 ? 3 : 4) : (f == 1 ? 2 : 4);
            PixelDraw.DrawLine(tex, 6, 8 + bob, 4, 11 + bob, furDark, 2);
            PixelDraw.DrawLine(tex, 4, 11 + bob, tailTipX, tailTipY + bob, furMid, 2);
            PixelDraw.SetPx(tex, tailTipX, tailTipY + bob, furHi);

            if (isIdle)
            {
                // Cute seated Gothic cat posture
                PixelDraw.FillRect(tex, 8, 4, 9, 8, furMid);
                PixelDraw.FillRect(tex, 8, 4, 2, 7, furDark);
                PixelDraw.FillRect(tex, 15, 5, 2, 5, furHi);
                // Front tucked paws
                PixelDraw.FillRect(tex, 12, 3, 2, 3, furDark);
                PixelDraw.FillRect(tex, 15, 3, 2, 3, furMid);
                PixelDraw.SetPx(tex, 16, 3, furHi);
            }
            else
            {
                // Sleek trotting body
                PixelDraw.FillRect(tex, 6, 6 + bob, 11, 6, furMid);
                PixelDraw.FillRect(tex, 6, 6 + bob, 11, 2, furDark);
                PixelDraw.FillRect(tex, 8, 10 + bob, 7, 2, furHi);

                // Animated trotting paws
                int backX = (f == 0 ? 6 : (f == 2 ? 9 : 7));
                int frontX = (f == 0 ? 15 : (f == 2 ? 13 : 14));
                int backLift = f == 1 ? 1 : 0;
                int frontLift = f == 3 ? 1 : 0;

                PixelDraw.FillRect(tex, backX, 3 + backLift, 2, 4 - backLift, furDark);
                PixelDraw.FillRect(tex, backX + 2, 3, 2, 3, furMid);
                PixelDraw.FillRect(tex, frontX, 3 + frontLift, 2, 4 - frontLift, furMid);
                PixelDraw.FillRect(tex, frontX - 2, 3, 2, 3, furDark);
            }

            // Crimson velvet collar + tiny golden bell
            int headX = isIdle ? 11 : 13;
            int headY = isIdle ? 11 : (10 + bob);
            PixelDraw.FillRect(tex, headX + 1, headY - 1, 7, 2, eyeDark);
            PixelDraw.SetPx(tex, headX + 6, headY - 1, collarGold);

            // Head
            PixelDraw.FillRect(tex, headX, headY, 9, 7, furMid);
            PixelDraw.FillRect(tex, headX + 1, headY + 6, 7, 1, furHi);
            PixelDraw.FillRect(tex, headX, headY, 2, 6, furDark);

            // Pointed black cat ears
            PixelDraw.FillRect(tex, headX + 1, headY + 7, 2, 3, furDark);
            PixelDraw.SetPx(tex, headX + 2, headY + 7, earIn);
            PixelDraw.FillRect(tex, headX + 6, headY + 7, 2, 3, furMid);
            PixelDraw.SetPx(tex, headX + 6, headY + 7, earIn);
            PixelDraw.SetPx(tex, headX + 7, headY + 9, furHi);

            // Glowing crimson red eyes (Nightmare's signature!)
            PixelDraw.FillRect(tex, headX + 3, headY + 3, 2, 2, eyeMid);
            PixelDraw.SetPx(tex, headX + 3, headY + 4, eyeHi);
            PixelDraw.FillRect(tex, headX + 6, headY + 3, 2, 2, eyeMid);
            PixelDraw.SetPx(tex, headX + 6, headY + 4, eyeHi);

            // Tiny cute pink-red nose & whisker glint
            PixelDraw.SetPx(tex, headX + 5, headY + 2, eyeHi);

            PixelDraw.AddPixelOutline(tex, OutlineCol, 1);
            Sprite sp = PixelDraw.ToSprite(tex, 25f, new Vector2(0.5f, 0.12f));
            SpriteCache[key] = sp;
            return sp;
        }

        public static Sprite GetRoyalBatSprite(int frame)
        {
            int f = WrapIndex(frame, 4);
            string key = $"companion_royal_bat_{f}";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            const int W = 18;
            const int H = 14;
            Texture2D tex = PixelDraw.CreateBlank(W, H);

            Color bodyDark = PixelDraw.Hex("#14091c");
            Color bodyMid = PixelDraw.Hex("#2b1236");
            Color wingEdge = PixelDraw.Hex("#4c1232");
            Color wingMem = PixelDraw.Hex("#9f1239");
            Color eyeRed = PixelDraw.Hex("#ff2e58");
            Color eyeHi = PixelDraw.Hex("#ffd1dc");

            int cy = 6;
            int wingY = f == 0 ? 2 : (f == 1 ? 0 : (f == 2 ? -2 : 0));

            // Left & right bat wings
            PixelDraw.DrawLine(tex, 7, cy, 2, cy + wingY + 2, wingEdge, 2);
            PixelDraw.DrawLine(tex, 6, cy - 1, 3, cy + wingY, wingMem, 2);
            PixelDraw.SetPx(tex, 1, cy + wingY + 2, bodyDark);

            PixelDraw.DrawLine(tex, 10, cy, 15, cy + wingY + 2, wingEdge, 2);
            PixelDraw.DrawLine(tex, 11, cy - 1, 14, cy + wingY, wingMem, 2);
            PixelDraw.SetPx(tex, 16, cy + wingY + 2, bodyDark);

            // Body & little pointed ears
            PixelDraw.FillRect(tex, 7, cy - 2, 4, 5, bodyMid);
            PixelDraw.FillRect(tex, 7, cy - 2, 1, 4, bodyDark);
            PixelDraw.SetPx(tex, 7, cy + 3, bodyDark);
            PixelDraw.SetPx(tex, 10, cy + 3, bodyDark);

            // Glowing crimson eyes
            PixelDraw.SetPx(tex, 8, cy + 1, eyeRed);
            PixelDraw.SetPx(tex, 9, cy + 1, eyeRed);
            PixelDraw.SetPx(tex, 8, cy + 2, eyeHi);

            PixelDraw.AddPixelOutline(tex, OutlineCol, 1);
            Sprite sp = PixelDraw.ToSprite(tex, 25f, new Vector2(0.5f, 0.5f));
            SpriteCache[key] = sp;
            return sp;
        }
    }
}
