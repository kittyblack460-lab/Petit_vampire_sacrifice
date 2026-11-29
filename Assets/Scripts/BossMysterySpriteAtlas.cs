using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Procedural dark gothic pixel-art sprite & texture atlas for the 5 Seal Bosses,
    /// 6 Mystery NPCs, Boss/Mystery VFX, Tutorial Arrow & Gamepad Diagram, and extended 16x16 UI icons.
    /// Zero external assets; all textures are crisp RGBA32 (FilterMode.Point) cached in static Dictionaries.
    /// </summary>
    public static class BossMysterySpriteAtlas
    {
        private static readonly Dictionary<string, Sprite> SpriteCache = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, Texture2D> IconCache = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<int, Texture2D> GamepadCache = new Dictionary<int, Texture2D>();

        private static readonly Color OutlineCol = PixelDraw.Hex("#0d0514");
        private static readonly Color ShadowCol = new Color(0.05f, 0.01f, 0.10f, 1f);

        // =====================================================================
        // 1. SEAL BOSS SPRITES (48x48, ppu=24, pivot=(0.5, 0.08))
        // =====================================================================
        public static Sprite GetBossSprite(int bossIndex, int frame, bool attacking)
        {
            int idx = WrapIndex(bossIndex, 5);
            int f = WrapIndex(frame, 2);
            string key = $"boss_{idx}_{f}_{attacking}";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(48, 48, FilterMode.Point);

            switch (idx)
            {
                case 0:
                    DrawBossValen(tex, f, attacking);
                    break;
                case 1:
                    DrawBossFenrir(tex, f, attacking);
                    break;
                case 2:
                    DrawBossSeraphina(tex, f, attacking);
                    break;
                case 3:
                    DrawBossSolarius(tex, f, attacking);
                    break;
                default:
                    DrawBossAvatar(tex, f, attacking);
                    break;
            }

            Sprite sp = PixelDraw.ToSprite(tex, 24f, new Vector2(0.5f, 0.08f));
            SpriteCache[key] = sp;
            return sp;
        }

        // Boss 0: Chasseur-Chef Valen (silver coat, wide brim hat, dual silver crossbows, cyan glow)
        private static void DrawBossValen(Texture2D tex, int f, bool attacking)
        {
            Color coatDark = PixelDraw.Hex("#334155");
            Color coatMid = PixelDraw.Hex("#64748b");
            Color coatSilver = PixelDraw.Hex("#cbd5e1");
            Color coatHi = PixelDraw.Hex("#f1f5f9");
            Color leatherDark = PixelDraw.Hex("#18151d");
            Color leatherMid = PixelDraw.Hex("#2e2938");
            Color crimsonDark = PixelDraw.Hex("#881337");
            Color crimsonMid = PixelDraw.Hex("#e11d48");
            Color cyanDark = PixelDraw.Hex("#0284c7");
            Color cyanGlow = PixelDraw.Hex("#38bdf8");
            Color cyanBright = PixelDraw.Hex("#e0f2fe");
            Color skinShadow = PixelDraw.Hex("#473b44");

            int bob = attacking ? -1 : (f == 1 ? 1 : 0);
            int sway = f == 1 ? 1 : 0;

            DrawGroundShadow(tex, 24f, 3.5f, attacking ? 13.5f : 12.0f, 2.6f, 0.48f);

            // Tall cuffed inquisitor boots
            int lFootY = attacking ? 7 : (f == 1 ? 8 : 7);
            int rFootY = attacking ? 7 : (f == 0 ? 8 : 7);
            int lX = attacking ? 14 : 16;
            int rX = attacking ? 28 : 26;

            PixelDraw.FillRect(tex, lX, lFootY, 6, 9 - (lFootY - 7), leatherMid);
            PixelDraw.FillRect(tex, lX, lFootY, 2, 9 - (lFootY - 7), leatherDark);
            PixelDraw.FillRect(tex, lX - 1, lFootY, 7, 2, leatherDark);
            PixelDraw.FillRect(tex, lX + 1, lFootY + 5, 4, 1, coatSilver);

            PixelDraw.FillRect(tex, rX, rFootY, 6, 9 - (rFootY - 7), leatherMid);
            PixelDraw.FillRect(tex, rX + 4, rFootY, 2, 9 - (rFootY - 7), leatherDark);
            PixelDraw.FillRect(tex, rX, rFootY, 7, 2, leatherDark);
            PixelDraw.FillRect(tex, rX + 1, rFootY + 5, 4, 1, coatSilver);

            // Flowing silver trenchcoat lower tails
            PixelDraw.FillRect(tex, 12 + sway, 10 + bob, 24, 9, coatDark);
            PixelDraw.FillRect(tex, 13 + sway, 11 + bob, 22, 8, coatMid);
            PixelDraw.FillRect(tex, 14 + sway, 12 + bob, 8, 6, coatSilver);
            PixelDraw.FillRect(tex, 26 + sway, 12 + bob, 8, 6, coatSilver);
            PixelDraw.FillRect(tex, 22, 10 + bob, 4, 6, leatherDark); // center coat split
            PixelDraw.FillRect(tex, 13 + sway, 11 + bob, 22, 1, coatHi); // silver bottom trim

            // Armored silver torso coat
            PixelDraw.FillRect(tex, 14, 18 + bob, 20, 11, coatSilver);
            PixelDraw.FillRect(tex, 14, 18 + bob, 3, 11, coatDark);
            PixelDraw.FillRect(tex, 31, 18 + bob, 3, 11, coatDark);
            PixelDraw.FillRect(tex, 17, 19 + bob, 14, 9, coatMid);
            PixelDraw.FillRect(tex, 19, 20 + bob, 10, 7, coatSilver);
            PixelDraw.FillRect(tex, 22, 20 + bob, 4, 7, coatHi);

            // Crimson inquisitor sash & belt with cyan-lit silver cross buckle
            PixelDraw.FillRect(tex, 14, 18 + bob, 20, 2, leatherDark);
            PixelDraw.FillRect(tex, 21, 17 + bob, 6, 4, coatHi);
            PixelDraw.FillRect(tex, 23, 18 + bob, 2, 2, cyanGlow);
            PixelDraw.FillRect(tex, 15, 27 + bob, 18, 3, crimsonMid);
            PixelDraw.FillRect(tex, 16, 29 + bob, 16, 1, crimsonDark);

            // Broad silver shoulder mantle / pauldrons
            PixelDraw.FillRect(tex, 11, 25 + bob, 26, 4, coatMid);
            PixelDraw.FillRect(tex, 12, 27 + bob, 24, 2, coatHi);
            PixelDraw.FillRect(tex, 11, 25 + bob, 4, 3, coatSilver);
            PixelDraw.FillRect(tex, 33, 25 + bob, 4, 3, coatSilver);

            // Shadowed face under brim
            PixelDraw.FillRect(tex, 18, 30 + bob, 12, 7, skinShadow);
            PixelDraw.FillRect(tex, 18, 33 + bob, 12, 4, leatherDark);
            // Blazing cyan hunter eyes
            PixelDraw.FillRect(tex, 20, 32 + bob, 2, 2, cyanGlow);
            PixelDraw.FillRect(tex, 26, 32 + bob, 2, 2, cyanGlow);
            PixelDraw.SetPx(tex, 20, 33 + bob, attacking ? Color.white : cyanBright);
            PixelDraw.SetPx(tex, 26, 33 + bob, attacking ? Color.white : cyanBright);

            // Grand wide-brim inquisitor hat
            int hatY = 36 + bob;
            PixelDraw.FillRect(tex, 7, hatY, 34, 2, leatherDark);
            PixelDraw.FillRect(tex, 9, hatY + 1, 30, 1, leatherMid);
            PixelDraw.SetPx(tex, 6, hatY + 1, leatherDark);
            PixelDraw.SetPx(tex, 41, hatY + 1, leatherDark);
            PixelDraw.SetPx(tex, 8, hatY + 2, coatSilver);
            PixelDraw.SetPx(tex, 39, hatY + 2, coatSilver);
            // Tall tapered hat crown
            PixelDraw.FillRect(tex, 15, hatY + 2, 18, 6, leatherMid);
            PixelDraw.FillRect(tex, 17, hatY + 8, 14, 2, coatDark);
            PixelDraw.FillRect(tex, 15, hatY + 2, 2, 6, leatherDark);
            PixelDraw.FillRect(tex, 31, hatY + 2, 2, 6, leatherDark);
            // Silver-crimson hat band with cyan rune buckle
            PixelDraw.FillRect(tex, 15, hatY + 2, 18, 2, crimsonMid);
            PixelDraw.FillRect(tex, 22, hatY + 2, 4, 2, coatHi);
            PixelDraw.FillRect(tex, 23, hatY + 2, 2, 2, cyanGlow);

            // Dual Silver Crossbows (Left & Right hands!)
            int armY = attacking ? (22 + bob) : (18 + bob);
            // Left arm & left silver crossbow
            PixelDraw.FillRect(tex, 9, armY, 4, 6, coatMid);
            PixelDraw.FillRect(tex, 8, armY, 3, 2, leatherDark);
            int lcbX = attacking ? 2 : 4;
            int lcbY = attacking ? (armY + 2) : (armY - 1 + (f == 1 ? 1 : 0));
            PixelDraw.FillRect(tex, lcbX + 2, lcbY, 7, 3, coatDark);
            PixelDraw.FillRect(tex, lcbX + 3, lcbY - 4, 2, 11, coatSilver);
            PixelDraw.FillRect(tex, lcbX + 2, lcbY - 3, 1, 9, coatHi);
            PixelDraw.DrawLine(tex, lcbX + 8, lcbY + 1, lcbX + 4, lcbY - 4, coatDark);
            PixelDraw.DrawLine(tex, lcbX + 8, lcbY + 1, lcbX + 4, lcbY + 6, coatDark);
            // Left glowing cyan bolt
            PixelDraw.FillRect(tex, lcbX, lcbY + 1, 7, 1, cyanBright);
            PixelDraw.SetPx(tex, lcbX, lcbY + 1, Color.white);

            // Right arm & right silver crossbow
            PixelDraw.FillRect(tex, 35, armY, 4, 6, coatMid);
            PixelDraw.FillRect(tex, 37, armY, 3, 2, leatherDark);
            int rcbX = attacking ? 39 : 37;
            int rcbY = attacking ? (armY + 2) : (armY - 1 + (f == 0 ? 1 : 0));
            PixelDraw.FillRect(tex, rcbX - 2, rcbY, 7, 3, coatDark);
            PixelDraw.FillRect(tex, rcbX + 2, rcbY - 4, 2, 11, coatSilver);
            PixelDraw.FillRect(tex, rcbX + 3, rcbY - 3, 1, 9, coatHi);
            PixelDraw.DrawLine(tex, rcbX - 1, rcbY + 1, rcbX + 2, rcbY - 4, coatDark);
            PixelDraw.DrawLine(tex, rcbX - 1, rcbY + 1, rcbX + 2, rcbY + 6, coatDark);
            // Right glowing cyan bolt
            PixelDraw.FillRect(tex, rcbX, rcbY + 1, 7, 1, cyanBright);
            PixelDraw.SetPx(tex, Mathf.Min(46, rcbX + 6), rcbY + 1, Color.white);

            PixelDraw.AddPixelOutline(tex, OutlineCol, 6);

            // Post-outline cyan arcane glow
            float glowA = attacking ? 0.65f : 0.30f;
            PixelDraw.AddRadialGlow(tex, lcbX + 1f, lcbY + 1.5f, attacking ? 7.5f : 4.5f, PixelDraw.Alpha(cyanGlow, glowA), 1.8f);
            PixelDraw.AddRadialGlow(tex, Mathf.Min(45f, rcbX + 6f), rcbY + 1.5f, attacking ? 7.5f : 4.5f, PixelDraw.Alpha(cyanGlow, glowA), 1.8f);
            PixelDraw.AddRadialGlow(tex, 24f, 33f + bob, attacking ? 5.5f : 3.5f, PixelDraw.Alpha(cyanDark, 0.35f), 2.0f);
            if (attacking)
            {
                PixelDraw.SetPx(tex, lcbX, lcbY + 1, Color.white);
                PixelDraw.SetPx(tex, Mathf.Min(46, rcbX + 6), rcbY + 1, Color.white);
            }
        }

        // Boss 1: Fenrir, Alpha Primordial (huge crimson-grey primal werewolf, glowing orange eyes & mane)
        private static void DrawBossFenrir(Texture2D tex, int f, bool attacking)
        {
            Color furDeep = PixelDraw.Hex("#1a141c");
            Color furDark = PixelDraw.Hex("#302836");
            Color furMid = PixelDraw.Hex("#524759");
            Color furLight = PixelDraw.Hex("#82758a");
            Color crimsonDark = PixelDraw.Hex("#7f1d1d");
            Color crimsonFur = PixelDraw.Hex("#b91c1c");
            Color maneDark = PixelDraw.Hex("#c2410c");
            Color maneMid = PixelDraw.Hex("#f97316");
            Color maneHi = PixelDraw.Hex("#fde047");
            Color clawCol = PixelDraw.Hex("#f8fafc");
            Color mawRed = PixelDraw.Hex("#dc2626");

            int bob = attacking ? -2 : (f == 1 ? 2 : 0);
            int tailWag = f == 1 ? 2 : 0;

            DrawGroundShadow(tex, 24f, 3.5f, attacking ? 17.0f : 14.5f, 3.0f, 0.50f);

            // Bushy crimson-grey primal tail
            PixelDraw.FillEllipse(tex, 8f, 15f + bob + tailWag, 5.5f, 3.2f, furDark);
            PixelDraw.FillEllipse(tex, 5f, 17f + bob + tailWag, 3.8f, 2.5f, crimsonFur);
            PixelDraw.FillRect(tex, 2, 17 + bob + tailWag, 3, 2, maneMid);

            // Huge muscular digitigrade hind legs
            int lFootY = attacking ? 7 : (f == 1 ? 9 : 7);
            int rFootY = attacking ? 7 : (f == 0 ? 9 : 7);
            int lLegX = attacking ? 9 : 11;
            int rLegX = attacking ? 31 : 29;

            PixelDraw.FillRect(tex, lLegX, lFootY + 1, 8, 12 - (lFootY - 7), furDark);
            PixelDraw.FillRect(tex, lLegX + 2, lFootY + 3, 4, 8, furMid);
            PixelDraw.FillRect(tex, lLegX - 1, lFootY, 9, 2, furDeep);
            PixelDraw.SetPx(tex, lLegX - 1, lFootY, clawCol);
            PixelDraw.SetPx(tex, lLegX + 2, lFootY, clawCol);
            PixelDraw.SetPx(tex, lLegX + 5, lFootY, clawCol);

            PixelDraw.FillRect(tex, rLegX, rFootY + 1, 8, 12 - (rFootY - 7), furDark);
            PixelDraw.FillRect(tex, rLegX + 2, rFootY + 3, 4, 8, furMid);
            PixelDraw.FillRect(tex, rLegX, rFootY, 9, 2, furDeep);
            PixelDraw.SetPx(tex, rLegX + 2, rFootY, clawCol);
            PixelDraw.SetPx(tex, rLegX + 5, rFootY, clawCol);
            PixelDraw.SetPx(tex, rLegX + 8, rFootY, clawCol);

            // Colossal crimson-grey beast torso
            int torsoY = 15 + bob;
            PixelDraw.FillEllipse(tex, 24f, torsoY + 9f, 14.0f, 10.5f, furDark);
            PixelDraw.FillEllipse(tex, 24f, torsoY + 9.5f, 11.5f, 8.5f, furMid);
            // Crimson primal fur streaks on flanks
            PixelDraw.FillEllipse(tex, 15f, torsoY + 11f, 4.5f, 5.0f, crimsonDark);
            PixelDraw.FillEllipse(tex, 33f, torsoY + 11f, 4.5f, 5.0f, crimsonDark);
            PixelDraw.FillEllipse(tex, 24f, torsoY + 7.5f, 6.5f, 6.0f, furLight);

            // Blazing orange primal mane flaring around shoulders & neck
            PixelDraw.FillEllipse(tex, 24f, torsoY + 14.5f, 13.5f, 5.5f, maneDark);
            PixelDraw.FillEllipse(tex, 24f, torsoY + 15.0f, 10.5f, 4.2f, maneMid);
            // Jagged fiery mane spikes
            int[] spikeX = { 10, 14, 18, 24, 30, 34, 38 };
            for (int i = 0; i < spikeX.Length; i++)
            {
                int sx = spikeX[i];
                int sy = torsoY + 17 + ((i % 2 == 0) ? 2 : 4);
                PixelDraw.FillRect(tex, sx - 1, torsoY + 14, 3, sy - (torsoY + 14), maneMid);
                PixelDraw.SetPx(tex, sx, sy, maneHi);
                if (i == 0 || i == spikeX.Length - 1)
                    PixelDraw.SetPx(tex, sx, sy - 1, crimsonFur);
            }

            // Massive forearms & wicked claws
            if (!attacking)
            {
                int lArmOff = f == 1 ? 2 : 0;
                int rArmOff = f == 0 ? 2 : 0;

                PixelDraw.FillRect(tex, 5, 13 + bob + lArmOff, 7, 13, furDark);
                PixelDraw.FillRect(tex, 6, 15 + bob + lArmOff, 4, 9, furMid);
                PixelDraw.FillRect(tex, 5, 22 + bob + lArmOff, 4, 3, crimsonFur);
                PixelDraw.FillRect(tex, 4, 10 + bob + lArmOff, 7, 3, furDeep);
                PixelDraw.FillRect(tex, 4, 8 + bob + lArmOff, 1, 2, clawCol);
                PixelDraw.FillRect(tex, 7, 8 + bob + lArmOff, 1, 2, clawCol);
                PixelDraw.FillRect(tex, 10, 9 + bob + lArmOff, 1, 2, clawCol);

                PixelDraw.FillRect(tex, 36, 13 + bob + rArmOff, 7, 13, furDark);
                PixelDraw.FillRect(tex, 38, 15 + bob + rArmOff, 4, 9, furMid);
                PixelDraw.FillRect(tex, 39, 22 + bob + rArmOff, 4, 3, crimsonFur);
                PixelDraw.FillRect(tex, 37, 10 + bob + rArmOff, 7, 3, furDeep);
                PixelDraw.FillRect(tex, 37, 9 + bob + rArmOff, 1, 2, clawCol);
                PixelDraw.FillRect(tex, 40, 8 + bob + rArmOff, 1, 2, clawCol);
                PixelDraw.FillRect(tex, 43, 8 + bob + rArmOff, 1, 2, clawCol);
            }
            else
            {
                // Ferocious primal double claw lunge!
                PixelDraw.DrawLine(tex, 12, 23 + bob, 4, 17 + bob, furDark, 5);
                PixelDraw.DrawLine(tex, 12, 24 + bob, 5, 18 + bob, crimsonFur, 2);
                PixelDraw.FillRect(tex, 2, 14 + bob, 5, 4, furDeep);
                PixelDraw.DrawLine(tex, 2, 17 + bob, 1, 11 + bob, clawCol);
                PixelDraw.DrawLine(tex, 4, 15 + bob, 2, 9 + bob, maneHi);
                PixelDraw.DrawLine(tex, 6, 14 + bob, 4, 9 + bob, clawCol);

                PixelDraw.DrawLine(tex, 36, 23 + bob, 44, 17 + bob, furDark, 5);
                PixelDraw.DrawLine(tex, 36, 24 + bob, 43, 18 + bob, crimsonFur, 2);
                PixelDraw.FillRect(tex, 41, 14 + bob, 5, 4, furDeep);
                PixelDraw.DrawLine(tex, 45, 17 + bob, 46, 11 + bob, clawCol);
                PixelDraw.DrawLine(tex, 43, 15 + bob, 45, 9 + bob, maneHi);
                PixelDraw.DrawLine(tex, 41, 14 + bob, 43, 9 + bob, clawCol);
            }

            // Primal Alpha Wolf Head
            int headY = attacking ? (27 + bob) : (29 + bob);
            PixelDraw.FillRect(tex, 14, headY, 20, 11, furDark);
            PixelDraw.FillRect(tex, 16, headY + 1, 16, 9, furMid);
            PixelDraw.FillRect(tex, 18, headY + 7, 12, 3, crimsonFur);
            // Jagged cheek tufts
            PixelDraw.FillRect(tex, 11, headY + 2, 3, 4, maneDark);
            PixelDraw.SetPx(tex, 10, headY + 3, maneMid);
            PixelDraw.FillRect(tex, 34, headY + 2, 3, 4, maneDark);
            PixelDraw.SetPx(tex, 37, headY + 3, maneMid);

            // Tall pointed alpha ears
            PixelDraw.FillRect(tex, 14, headY + 10, 4, 5, furDark);
            PixelDraw.FillRect(tex, 15, headY + 11, 2, 3, crimsonFur);
            PixelDraw.SetPx(tex, 14, headY + 15, maneMid);

            PixelDraw.FillRect(tex, 30, headY + 10, 4, 5, furDark);
            PixelDraw.FillRect(tex, 31, headY + 11, 2, 3, crimsonFur);
            PixelDraw.SetPx(tex, 33, headY + 15, maneMid);

            // Glowing molten-orange eyes
            PixelDraw.DrawLine(tex, 16, headY + 9, 21, headY + 7, furDeep);
            PixelDraw.DrawLine(tex, 31, headY + 9, 26, headY + 7, furDeep);
            PixelDraw.FillRect(tex, 17, headY + 5, 4, 2, maneMid);
            PixelDraw.FillRect(tex, 27, headY + 5, 4, 2, maneMid);
            PixelDraw.SetPx(tex, 18, headY + 6, attacking ? Color.white : maneHi);
            PixelDraw.SetPx(tex, 28, headY + 6, attacking ? Color.white : maneHi);

            // Roaring fanged maw
            int mawH = attacking ? 5 : 3;
            PixelDraw.FillRect(tex, 18, headY - 2, 12, mawH + 2, furDeep);
            PixelDraw.FillRect(tex, 22, headY + 3, 4, 2, furDeep);
            PixelDraw.FillRect(tex, 19, headY - 1, 10, mawH, mawRed);
            PixelDraw.FillRect(tex, 19, headY + mawH - 3, 1, 2, clawCol);
            PixelDraw.FillRect(tex, 28, headY + mawH - 3, 1, 2, clawCol);
            PixelDraw.SetPx(tex, 22, headY, clawCol);
            PixelDraw.SetPx(tex, 25, headY, clawCol);

            PixelDraw.AddPixelOutline(tex, OutlineCol, 6);

            // Fiery orange primal eye & mane glow
            PixelDraw.AddRadialGlow(tex, 19f, headY + 6f, attacking ? 5.5f : 3.5f, PixelDraw.Alpha(maneMid, 0.55f), 1.8f);
            PixelDraw.AddRadialGlow(tex, 29f, headY + 6f, attacking ? 5.5f : 3.5f, PixelDraw.Alpha(maneMid, 0.55f), 1.8f);
            PixelDraw.AddRadialGlow(tex, 24f, torsoY + 16f, attacking ? 10.5f : 7.5f, PixelDraw.Alpha(maneDark, 0.28f), 2.0f);
        }

        // Boss 2: Inquisitrice Seraphina (white-gold gothic armor, broken halo, radiant spear)
        private static void DrawBossSeraphina(Texture2D tex, int f, bool attacking)
        {
            Color armorShade = PixelDraw.Hex("#94a3b8");
            Color armorMid = PixelDraw.Hex("#e2e8f0");
            Color armorHi = PixelDraw.Hex("#ffffff");
            Color goldDark = PixelDraw.Hex("#b45309");
            Color goldMid = PixelDraw.Hex("#f59e0b");
            Color goldHi = PixelDraw.Hex("#fef08a");
            Color crimsonDark = PixelDraw.Hex("#881337");
            Color crimsonMid = PixelDraw.Hex("#be123c");
            Color hairMid = PixelDraw.Hex("#cbd5e1");
            Color skinMid = PixelDraw.Hex("#f5d6c6");

            int bob = attacking ? -1 : (f == 1 ? 1 : 0);
            int sway = f == 1 ? 1 : 0;

            DrawGroundShadow(tex, 24f, 3.5f, 11.5f, 2.5f, 0.44f);

            // Flowing crimson inquisitor back-cape
            PixelDraw.FillRect(tex, 14 + sway, 9 + bob, 20, 17, crimsonDark);
            PixelDraw.FillRect(tex, 15 + sway, 10 + bob, 18, 15, crimsonMid);
            PixelDraw.FillRect(tex, 14 + sway, 9 + bob, 20, 1, goldMid);

            // White-gold armored greaves
            int lFootY = attacking ? 7 : (f == 1 ? 8 : 7);
            int rFootY = attacking ? 7 : (f == 0 ? 8 : 7);
            PixelDraw.FillRect(tex, 17, lFootY, 5, 10 - (lFootY - 7), armorMid);
            PixelDraw.FillRect(tex, 17, lFootY, 1, 10 - (lFootY - 7), armorShade);
            PixelDraw.FillRect(tex, 18, lFootY + 4, 3, 2, goldMid);

            PixelDraw.FillRect(tex, 26, rFootY, 5, 10 - (rFootY - 7), armorMid);
            PixelDraw.FillRect(tex, 30, rFootY, 1, 10 - (rFootY - 7), armorShade);
            PixelDraw.FillRect(tex, 27, rFootY + 4, 3, 2, goldMid);

            // Armored skirt tassets + central crimson-gold tabard
            PixelDraw.FillRect(tex, 15, 14 + bob, 18, 6, armorMid);
            PixelDraw.FillRect(tex, 15, 14 + bob, 18, 1, goldMid);
            PixelDraw.FillRect(tex, 21, 11 + bob, 6, 9, crimsonMid);
            PixelDraw.FillRect(tex, 22, 11 + bob, 4, 8, crimsonDark);
            PixelDraw.FillRect(tex, 23, 12 + bob, 2, 6, goldHi); // vertical gold cross on tabard

            // Sculpted white-gold gothic breastplate
            PixelDraw.FillRect(tex, 16, 19 + bob, 16, 10, armorMid);
            PixelDraw.FillRect(tex, 18, 21 + bob, 12, 7, armorHi);
            PixelDraw.FillRect(tex, 16, 19 + bob, 2, 10, armorShade);
            PixelDraw.FillRect(tex, 30, 19 + bob, 2, 10, armorShade);
            // Gold filigree & waist girdle
            PixelDraw.FillRect(tex, 16, 19 + bob, 16, 2, goldDark);
            PixelDraw.FillRect(tex, 18, 20 + bob, 12, 1, goldHi);
            PixelDraw.FillRect(tex, 23, 22 + bob, 2, 5, goldMid);
            PixelDraw.FillRect(tex, 21, 24 + bob, 6, 2, goldMid);

            // Winged white-gold shoulder pauldrons
            PixelDraw.FillRect(tex, 11, 25 + bob, 6, 5, armorHi);
            PixelDraw.FillRect(tex, 11, 25 + bob, 6, 1, goldMid);
            PixelDraw.SetPx(tex, 10, 29 + bob, goldHi);

            PixelDraw.FillRect(tex, 31, 25 + bob, 6, 5, armorHi);
            PixelDraw.FillRect(tex, 31, 25 + bob, 6, 1, goldMid);
            PixelDraw.SetPx(tex, 37, 29 + bob, goldHi);

            // Left armored arm
            PixelDraw.FillRect(tex, 11, 18 + bob, 4, 7, armorMid);
            PixelDraw.FillRect(tex, 11, 17 + bob, 4, 2, goldMid);

            // Head, silver hair & gothic circlet helm
            int headY = 29 + bob;
            PixelDraw.FillRect(tex, 17, headY - 1, 14, 9, hairMid);
            PixelDraw.FillRect(tex, 19, headY, 10, 8, skinMid);
            // White-gold gothic crown-helm framing face
            PixelDraw.FillRect(tex, 18, headY + 6, 12, 4, armorHi);
            PixelDraw.FillRect(tex, 18, headY + 6, 12, 1, goldMid);
            PixelDraw.FillRect(tex, 23, headY + 5, 2, 5, goldHi);
            PixelDraw.FillRect(tex, 18, headY + 1, 2, 5, armorMid);
            PixelDraw.FillRect(tex, 28, headY + 1, 2, 5, armorMid);
            // Glowing golden inquisitor eyes
            PixelDraw.FillRect(tex, 20, headY + 3, 2, 2, goldMid);
            PixelDraw.FillRect(tex, 26, headY + 3, 2, 2, goldMid);
            PixelDraw.SetPx(tex, 21, headY + 4, Color.white);
            PixelDraw.SetPx(tex, 26, headY + 4, Color.white);

            // Broken floating golden halo (distinct jagged fracture on right!)
            int haloY = 41 + bob + (f == 1 ? 1 : 0);
            PixelDraw.DrawLine(tex, 16, haloY, 21, haloY + 2, goldMid, 2);
            PixelDraw.DrawLine(tex, 21, haloY + 2, 25, haloY + 2, goldHi, 2);
            PixelDraw.DrawLine(tex, 16, haloY, 20, haloY - 1, goldDark, 1);
            // Cracked detached right halo shard!
            PixelDraw.DrawLine(tex, 29, haloY + 2, 32, haloY, goldHi, 2);
            PixelDraw.SetPx(tex, 27, haloY + 4, goldHi); // floating golden splinter
            PixelDraw.SetPx(tex, 31, haloY - 1, goldDark);

            // Right arm & Radiant Golden Spear
            if (!attacking)
            {
                PixelDraw.FillRect(tex, 33, 18 + bob, 4, 7, armorMid);
                PixelDraw.FillRect(tex, 33, 17 + bob, 4, 2, goldMid);
                // Vertical radiant spear held right side
                int sx = 38;
                PixelDraw.FillRect(tex, sx, 8, 2, 28, goldDark);
                PixelDraw.FillRect(tex, sx + 1, 8, 1, 28, goldMid);
                // Crossguard
                PixelDraw.FillRect(tex, sx - 2, 33, 6, 2, goldHi);
                // Radiant spearhead blade
                PixelDraw.FillRect(tex, sx - 1, 35, 4, 5, goldHi);
                PixelDraw.FillRect(tex, sx, 36, 2, 7, Color.white);
                PixelDraw.SetPx(tex, sx, 43, goldHi);
                PixelDraw.SetPx(tex, sx + 1, 43, goldHi);
            }
            else
            {
                // Dramatic forward-diagonal radiant spear thrust!
                PixelDraw.FillRect(tex, 32, 21 + bob, 5, 5, armorHi);
                PixelDraw.DrawLine(tex, 14, 15 + bob, 41, 32 + bob, goldDark, 2);
                PixelDraw.DrawLine(tex, 15, 16 + bob, 41, 33 + bob, goldMid, 1);
                // Blazing spearhead at top-right
                PixelDraw.DrawLine(tex, 36, 29 + bob, 45, 35 + bob, goldHi, 3);
                PixelDraw.DrawLine(tex, 38, 30 + bob, 46, 36 + bob, Color.white, 2);
                // Crossguard flare
                PixelDraw.DrawLine(tex, 34, 32 + bob, 39, 26 + bob, goldHi, 2);
            }

            PixelDraw.AddPixelOutline(tex, OutlineCol, 6);

            // Post-outline radiant halo & spear glow
            PixelDraw.AddRadialGlow(tex, 24f, haloY + 1f, attacking ? 8.0f : 6.0f, PixelDraw.Alpha(goldHi, 0.35f), 2.0f);
            if (attacking)
            {
                PixelDraw.AddRadialGlow(tex, 43f, 34f + bob, 8.5f, PixelDraw.Alpha(goldHi, 0.65f), 1.6f);
            }
            else
            {
                PixelDraw.AddRadialGlow(tex, 39f, 39f, 6.0f, PixelDraw.Alpha(goldHi, 0.42f), 1.8f);
            }
        }

        // Boss 3: Seigneur Solarius (gold-crimson solar cape, sun crown, radiant staff)
        private static void DrawBossSolarius(Texture2D tex, int f, bool attacking)
        {
            Color capeDeep = PixelDraw.Hex("#6b0f1a");
            Color capeRed = PixelDraw.Hex("#dc2626");
            Color capeBright = PixelDraw.Hex("#ef4444");
            Color goldDark = PixelDraw.Hex("#b45309");
            Color goldMid = PixelDraw.Hex("#f59e0b");
            Color goldHi = PixelDraw.Hex("#fde047");
            Color tunicDark = PixelDraw.Hex("#1e1326");
            Color tunicMid = PixelDraw.Hex("#3b1c32");
            Color skinMid = PixelDraw.Hex("#eabca0");
            Color beardCol = PixelDraw.Hex("#cbd5e1");

            int bob = attacking ? 0 : (f == 1 ? 1 : 0);
            int capeSpread = attacking ? 4 : (f == 1 ? 1 : 0);

            DrawGroundShadow(tex, 24f, 3.5f, 14.0f, 2.8f, 0.48f);

            // Grand sweeping gold-crimson solar cape
            PixelDraw.FillRect(tex, 9 - capeSpread, 9 + bob, 30 + capeSpread * 2, 20, capeDeep);
            PixelDraw.FillRect(tex, 10 - capeSpread, 10 + bob, 28 + capeSpread * 2, 18, capeRed);
            // Ornate golden cape borders
            PixelDraw.FillRect(tex, 9 - capeSpread, 9 + bob, 30 + capeSpread * 2, 2, goldMid);
            PixelDraw.FillRect(tex, 9 - capeSpread, 9 + bob, 2, 20, goldMid);
            PixelDraw.FillRect(tex, 37 + capeSpread, 9 + bob, 2, 20, goldMid);
            // High flaring royal solar collar behind head
            PixelDraw.FillRect(tex, 13, 27 + bob, 22, 8, capeDeep);
            PixelDraw.FillRect(tex, 14, 28 + bob, 20, 6, capeBright);
            PixelDraw.FillRect(tex, 13, 34 + bob, 22, 1, goldHi);

            // Royal boots
            int lFootY = attacking ? 7 : (f == 1 ? 8 : 7);
            int rFootY = attacking ? 7 : (f == 0 ? 8 : 7);
            PixelDraw.FillRect(tex, 17, lFootY, 5, 7, tunicDark);
            PixelDraw.FillRect(tex, 18, lFootY + 3, 3, 1, goldMid);
            PixelDraw.FillRect(tex, 26, rFootY, 5, 7, tunicDark);
            PixelDraw.FillRect(tex, 27, rFootY + 3, 3, 1, goldMid);

            // Regal dark-crimson & gold armored doublet
            PixelDraw.FillRect(tex, 16, 13 + bob, 16, 16, tunicMid);
            PixelDraw.FillRect(tex, 16, 13 + bob, 2, 16, tunicDark);
            PixelDraw.FillRect(tex, 30, 13 + bob, 2, 16, tunicDark);
            // Golden solar emblem on chest
            PixelDraw.FillCircle(tex, 24f, 23f + bob, 3.2f, goldMid);
            PixelDraw.FillCircle(tex, 24f, 23f + bob, 1.8f, goldHi);
            PixelDraw.FillRect(tex, 16, 17 + bob, 16, 2, goldDark);
            PixelDraw.FillRect(tex, 22, 17 + bob, 4, 2, goldHi);

            // Golden pauldrons & cape clasp
            PixelDraw.FillRect(tex, 12, 25 + bob, 6, 4, goldMid);
            PixelDraw.FillRect(tex, 13, 28 + bob, 4, 1, goldHi);
            PixelDraw.FillRect(tex, 30, 25 + bob, 6, 4, goldMid);
            PixelDraw.FillRect(tex, 31, 28 + bob, 4, 1, goldHi);

            // Left arm
            int lArmY = attacking ? (23 + bob) : (18 + bob);
            PixelDraw.FillRect(tex, 11, lArmY, 4, 7, capeRed);
            PixelDraw.FillRect(tex, 11, lArmY - 1, 4, 2, goldHi);

            // Noble visage + silver goatee & glowing solar eyes
            int headY = 29 + bob;
            PixelDraw.FillRect(tex, 19, headY, 10, 8, skinMid);
            PixelDraw.FillRect(tex, 20, headY, 8, 2, beardCol);
            PixelDraw.FillRect(tex, 22, headY - 1, 4, 2, beardCol);
            PixelDraw.FillRect(tex, 20, headY + 4, 2, 2, goldHi);
            PixelDraw.FillRect(tex, 26, headY + 4, 2, 2, goldHi);
            PixelDraw.SetPx(tex, 21, headY + 5, Color.white);
            PixelDraw.SetPx(tex, 26, headY + 5, Color.white);

            // Radiant Sun Crown (gold band + 7 sunburst rays!)
            int crownY = headY + 7;
            PixelDraw.FillRect(tex, 18, crownY, 12, 3, goldMid);
            PixelDraw.FillRect(tex, 19, crownY + 1, 10, 1, goldHi);
            PixelDraw.SetPx(tex, 24, crownY + 1, capeRed); // central ruby
            // Spiked sunburst rays
            PixelDraw.DrawLine(tex, 18, crownY + 3, 15, crownY + 6, goldHi);
            PixelDraw.DrawLine(tex, 20, crownY + 3, 19, crownY + 7, goldMid);
            PixelDraw.DrawLine(tex, 22, crownY + 3, 22, crownY + 7, goldHi);
            PixelDraw.DrawLine(tex, 24, crownY + 3, 24, crownY + 9, Color.white);
            PixelDraw.DrawLine(tex, 26, crownY + 3, 26, crownY + 7, goldHi);
            PixelDraw.DrawLine(tex, 28, crownY + 3, 29, crownY + 7, goldMid);
            PixelDraw.DrawLine(tex, 30, crownY + 3, 33, crownY + 6, goldHi);

            // Right arm & Radiant Solar Staff
            int staffX = attacking ? 39 : 37;
            int staffBaseY = attacking ? 12 : 8;
            int staffTopY = attacking ? 41 : 37;
            PixelDraw.FillRect(tex, 33, attacking ? (22 + bob) : (18 + bob), 5, 6, capeRed);
            PixelDraw.FillRect(tex, 35, attacking ? (22 + bob) : (18 + bob), 3, 2, goldHi);

            PixelDraw.FillRect(tex, staffX, staffBaseY, 2, staffTopY - staffBaseY, goldDark);
            PixelDraw.FillRect(tex, staffX + 1, staffBaseY, 1, staffTopY - staffBaseY, goldMid);
            // Blazing sun ring finial
            DrawRing(tex, staffX + 1f, staffTopY, 4.2f, 1.2f, goldMid, false);
            PixelDraw.FillCircle(tex, staffX + 1f, staffTopY, attacking ? 3.0f : 2.2f, goldHi);
            PixelDraw.FillCircle(tex, staffX + 1f, staffTopY, 1.3f, Color.white);
            // Solar flare rays around staff tip
            PixelDraw.SetPx(tex, staffX + 1, Mathf.Min(46, staffTopY + 5), goldHi);
            PixelDraw.SetPx(tex, staffX + 1, staffTopY - 5, goldHi);
            PixelDraw.SetPx(tex, staffX - 4, staffTopY, goldHi);
            PixelDraw.SetPx(tex, Mathf.Min(46, staffX + 6), staffTopY, goldHi);

            PixelDraw.AddPixelOutline(tex, OutlineCol, 6);

            // Post-outline radiant solar aura
            PixelDraw.AddRadialGlow(tex, staffX + 1f, staffTopY, attacking ? 9.5f : 6.5f, PixelDraw.Alpha(goldHi, attacking ? 0.72f : 0.45f), 1.6f);
            PixelDraw.AddRadialGlow(tex, 24f, crownY + 4f, attacking ? 8.0f : 5.5f, PixelDraw.Alpha(goldMid, 0.35f), 2.0f);
        }

        // Boss 4: L'Avatar de l'Aube (incandescent angelic silhouette, golden-rose solar wings & halo)
        private static void DrawBossAvatar(Texture2D tex, int f, bool attacking)
        {
            Color roseDeep = PixelDraw.Hex("#be123c");
            Color roseMid = PixelDraw.Hex("#fb7185");
            Color roseHi = PixelDraw.Hex("#fda4af");
            Color goldDark = PixelDraw.Hex("#d97706");
            Color goldMid = PixelDraw.Hex("#facc15");
            Color goldHi = PixelDraw.Hex("#fef08a");
            Color coreWhite = PixelDraw.Hex("#ffffff");
            Color warmCore = PixelDraw.Hex("#fffbeb");

            int hover = attacking ? 2 : (f == 1 ? 2 : 0);
            int wingLift = attacking ? 4 : (f == 1 ? 2 : 0);

            // Radiant ground light shadow
            DrawGroundShadow(tex, 24f, 3.2f, 12.5f, 2.2f, 0.32f);
            PixelDraw.AddRadialGlow(tex, 24f, 4.5f, 9f, PixelDraw.Alpha(goldMid, 0.25f), 2.0f);

            // Grand concentric solar halo behind head & upper wings
            int haloY = 34 + hover;
            DrawRing(tex, 24f, haloY, attacking ? 9.5f : 8.2f, 1.3f, goldMid, false);
            DrawRing(tex, 24f, haloY, attacking ? 7.2f : 6.2f, 0.9f, roseHi, false);
            // Cardinal solar cross beams on halo
            PixelDraw.FillRect(tex, 23, Mathf.Min(45, haloY + 8), 2, 4, goldHi);
            PixelDraw.FillRect(tex, 13, haloY, 4, 2, goldHi);
            PixelDraw.FillRect(tex, 31, haloY, 4, 2, goldHi);

            // Sweeping Golden-Rose Seraphic Wings (Upper + Lower pairs!)
            // Left upper wing
            PixelDraw.DrawLine(tex, 20, 26 + hover, 5, 34 + wingLift, roseDeep, 4);
            PixelDraw.DrawLine(tex, 19, 27 + hover, 4, 36 + wingLift, roseMid, 3);
            PixelDraw.DrawLine(tex, 19, 28 + hover, 6, 38 + wingLift, goldMid, 2);
            PixelDraw.DrawLine(tex, 18, 29 + hover, 8, 39 + wingLift, goldHi, 1);
            // Left lower feathered wing
            PixelDraw.DrawLine(tex, 20, 23 + hover, 6, 20 + hover, roseDeep, 3);
            PixelDraw.DrawLine(tex, 19, 24 + hover, 5, 22 + hover, roseHi, 2);
            PixelDraw.DrawLine(tex, 18, 24 + hover, 8, 25 + hover, goldHi, 1);
            // Feather tips left
            PixelDraw.FillRect(tex, 3, 33 + wingLift, 3, 2, goldHi);
            PixelDraw.FillRect(tex, 4, 28 + hover, 4, 2, roseHi);
            PixelDraw.FillRect(tex, 5, 21 + hover, 3, 2, goldMid);

            // Right upper wing
            PixelDraw.DrawLine(tex, 28, 26 + hover, 43, 34 + wingLift, roseDeep, 4);
            PixelDraw.DrawLine(tex, 29, 27 + hover, 44, 36 + wingLift, roseMid, 3);
            PixelDraw.DrawLine(tex, 29, 28 + hover, 42, 38 + wingLift, goldMid, 2);
            PixelDraw.DrawLine(tex, 30, 29 + hover, 40, 39 + wingLift, goldHi, 1);
            // Right lower feathered wing
            PixelDraw.DrawLine(tex, 28, 23 + hover, 42, 20 + hover, roseDeep, 3);
            PixelDraw.DrawLine(tex, 29, 24 + hover, 43, 22 + hover, roseHi, 2);
            PixelDraw.DrawLine(tex, 30, 24 + hover, 40, 25 + hover, goldHi, 1);
            // Feather tips right
            PixelDraw.FillRect(tex, 42, 33 + wingLift, 3, 2, goldHi);
            PixelDraw.FillRect(tex, 40, 28 + hover, 4, 2, roseHi);
            PixelDraw.FillRect(tex, 40, 21 + hover, 3, 2, goldMid);

            // Ethereal trailing incandescent robes (floating above y=7)
            int robeSway = f == 1 ? 1 : -1;
            PixelDraw.FillRect(tex, 18, 12 + hover, 12, 16, roseMid);
            PixelDraw.FillRect(tex, 19, 13 + hover, 10, 15, goldMid);
            PixelDraw.FillRect(tex, 21, 14 + hover, 6, 14, warmCore);
            PixelDraw.FillRect(tex, 22, 16 + hover, 4, 11, coreWhite);
            // Trailing light wisps at hem
            PixelDraw.FillRect(tex, 19 + robeSway, 8 + hover, 3, 5, roseHi);
            PixelDraw.FillRect(tex, 23, 7 + hover, 2, 6, goldHi);
            PixelDraw.FillRect(tex, 26 - robeSway, 9 + hover, 3, 4, roseHi);

            // Golden armored sash / chest star
            PixelDraw.FillRect(tex, 19, 20 + hover, 10, 2, goldDark);
            PixelDraw.FillRect(tex, 22, 19 + hover, 4, 4, coreWhite);
            PixelDraw.SetPx(tex, 24, 21 + hover, roseMid);

            // Radiant angelic arms
            if (!attacking)
            {
                PixelDraw.DrawLine(tex, 18, 26 + hover, 13, 20 + hover, goldHi, 2);
                PixelDraw.DrawLine(tex, 30, 26 + hover, 35, 20 + hover, goldHi, 2);
                PixelDraw.SetPx(tex, 13, 19 + hover, coreWhite);
                PixelDraw.SetPx(tex, 35, 19 + hover, coreWhite);
            }
            else
            {
                // Arms raised channeling blinding Dawn flare!
                PixelDraw.DrawLine(tex, 18, 26 + hover, 13, 33 + hover, coreWhite, 2);
                PixelDraw.DrawLine(tex, 30, 26 + hover, 35, 33 + hover, coreWhite, 2);
                PixelDraw.FillCircle(tex, 13f, 34f + hover, 2.2f, goldHi);
                PixelDraw.FillCircle(tex, 35f, 34f + hover, 2.2f, goldHi);
            }

            // Incandescent faceless angelic head + solar crown crest
            int headY = 29 + hover;
            PixelDraw.FillEllipse(tex, 24f, headY + 4f, 4.5f, 5.2f, goldHi);
            PixelDraw.FillEllipse(tex, 24f, headY + 4f, 3.2f, 4.0f, coreWhite);
            // Faint rose-gold vertical angelic visor mark
            PixelDraw.FillRect(tex, 23, headY + 2, 2, 4, roseMid);
            PixelDraw.SetPx(tex, 23, headY + 4, coreWhite);
            PixelDraw.SetPx(tex, 24, headY + 4, coreWhite);

            // Deep plum-crimson crisp gothic outline so silhouette pops vividly
            PixelDraw.AddPixelOutline(tex, PixelDraw.Hex("#260818"), 6);

            // Intense incandescent golden-rose aura post-outline
            PixelDraw.AddRadialGlow(tex, 24f, 28f + hover, attacking ? 16f : 12f, PixelDraw.Alpha(goldHi, attacking ? 0.42f : 0.25f), 2.0f);
            PixelDraw.AddRadialGlow(tex, 24f, haloY, attacking ? 11f : 8f, PixelDraw.Alpha(roseMid, attacking ? 0.45f : 0.28f), 1.8f);
            if (attacking)
            {
                PixelDraw.AddRadialGlow(tex, 13f, 34f + hover, 6f, PixelDraw.Alpha(coreWhite, 0.55f), 1.6f);
                PixelDraw.AddRadialGlow(tex, 35f, 34f + hover, 6f, PixelDraw.Alpha(coreWhite, 0.55f), 1.6f);
            }
        }

        // =====================================================================
        // 2. MYSTERY NPC SPRITES (32x32, ppu=24, pivot=(0.5, 0.08))
        // =====================================================================
        public static Sprite GetMysteryNpcSprite(string npcId, int frame)
        {
            string id = string.IsNullOrEmpty(npcId) ? "silas" : npcId.Trim().ToLowerInvariant();
            int f = WrapIndex(frame, 2);
            string key = $"mystery_npc_{id}_{f}";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(32, 32, FilterMode.Point);

            switch (id)
            {
                case "silas":
                    DrawNpcSilas(tex, f);
                    break;
                case "nyx":
                    DrawNpcNyx(tex, f);
                    break;
                case "vane":
                    DrawNpcVane(tex, f);
                    break;
                case "archiviste":
                    DrawNpcArchiviste(tex, f);
                    break;
                case "carmilla":
                    DrawNpcCarmilla(tex, f);
                    break;
                case "chronos":
                    DrawNpcChronos(tex, f);
                    break;
                default:
                    DrawNpcSilas(tex, f);
                    break;
            }

            Sprite sp = PixelDraw.ToSprite(tex, 24f, new Vector2(0.5f, 0.08f));
            SpriteCache[key] = sp;
            return sp;
        }

        // "silas": purple hooded shadow merchant + glowing lantern
        private static void DrawNpcSilas(Texture2D tex, int f)
        {
            Color cloakDeep = PixelDraw.Hex("#240b42");
            Color cloakMid = PixelDraw.Hex("#581c87");
            Color cloakHi = PixelDraw.Hex("#9333ea");
            Color goldTrim = PixelDraw.Hex("#eab308");
            Color eyeGlow = PixelDraw.Hex("#e879f9");
            Color ironCol = PixelDraw.Hex("#334155");
            Color lampMid = PixelDraw.Hex("#f59e0b");
            Color lampBright = PixelDraw.Hex("#fef08a");

            int bob = f == 1 ? 1 : 0;
            DrawGroundShadow(tex, 15f, 2.5f, 8.2f, 1.9f, 0.42f);

            // Flowing hooded merchant cloak
            PixelDraw.FillRect(tex, 8, 5, 14, 14 + bob, cloakDeep);
            PixelDraw.FillRect(tex, 9, 6, 12, 13 + bob, cloakMid);
            PixelDraw.FillRect(tex, 11, 7, 5, 11 + bob, cloakHi);
            PixelDraw.FillRect(tex, 8, 5, 14, 1, goldTrim); // hem trim
            // Shoulder shawl & gold clasp
            PixelDraw.FillRect(tex, 7, 15 + bob, 16, 4, cloakMid);
            PixelDraw.FillRect(tex, 8, 18 + bob, 14, 1, cloakHi);
            PixelDraw.FillRect(tex, 14, 17 + bob, 2, 2, goldTrim);

            // Deep pointed purple hood
            int hy = 19 + bob;
            PixelDraw.FillRect(tex, 9, hy, 12, 8, cloakMid);
            PixelDraw.FillRect(tex, 11, hy + 7, 8, 2, cloakHi);
            PixelDraw.FillRect(tex, 13, hy + 9, 4, 1, cloakDeep);
            // Shadowed face cavity + glowing eyes
            PixelDraw.FillRect(tex, 11, hy + 1, 8, 5, PixelDraw.Hex("#0f051a"));
            PixelDraw.SetPx(tex, 13, hy + 3, eyeGlow);
            PixelDraw.SetPx(tex, 16, hy + 3, eyeGlow);

            // Extended arm holding glowing brass lantern on right
            int lx = 24;
            int ly = 12 + (f == 1 ? 1 : 0);
            PixelDraw.FillRect(tex, 19, 15 + bob, 5, 3, cloakMid);
            PixelDraw.DrawLine(tex, 23, 17 + bob, lx, ly + 5, ironCol);
            // Lantern frame + incandescent flame core
            PixelDraw.FillRect(tex, lx - 2, ly, 5, 5, ironCol);
            PixelDraw.FillRect(tex, lx - 1, ly + 1, 3, 3, lampMid);
            PixelDraw.SetPx(tex, lx, ly + 2, lampBright);
            PixelDraw.SetPx(tex, lx, ly + 3, Color.white);
            PixelDraw.FillRect(tex, lx - 1, ly + 5, 3, 1, goldTrim);
            PixelDraw.FillRect(tex, lx - 1, ly - 1, 3, 1, goldTrim);

            PixelDraw.AddPixelOutline(tex, OutlineCol, 5);
            PixelDraw.AddRadialGlow(tex, lx + 0.5f, ly + 2.5f, f == 1 ? 7.0f : 6.0f, PixelDraw.Alpha(lampBright, 0.55f), 1.7f);
        }

        // "nyx": moonlight blue veil + golden crescent
        private static void DrawNpcNyx(Texture2D tex, int f)
        {
            Color robeDeep = PixelDraw.Hex("#172554");
            Color robeMid = PixelDraw.Hex("#1d4ed8");
            Color veilMid = PixelDraw.Hex("#60a5fa");
            Color veilHi = PixelDraw.Hex("#dbeafe");
            Color skinMid = PixelDraw.Hex("#e2e8f0");
            Color goldMid = PixelDraw.Hex("#f59e0b");
            Color goldHi = PixelDraw.Hex("#fef08a");

            int bob = f == 1 ? 1 : 0;
            DrawGroundShadow(tex, 16f, 2.5f, 8.0f, 1.9f, 0.38f);

            // Flowing moonlight robe & trailing veil behind
            PixelDraw.FillRect(tex, 9, 5, 14, 14 + bob, robeDeep);
            PixelDraw.FillRect(tex, 10, 6, 12, 13 + bob, robeMid);
            PixelDraw.FillRect(tex, 13, 6, 6, 12 + bob, veilMid);
            PixelDraw.FillRect(tex, 15, 7, 2, 10 + bob, veilHi);
            // Flowing side veil ribbons
            PixelDraw.FillRect(tex, 7, 8 + bob, 3, 12, veilMid);
            PixelDraw.FillRect(tex, 22, 8 + bob, 3, 12, veilMid);
            PixelDraw.FillRect(tex, 8, 10 + bob, 1, 9, veilHi);
            PixelDraw.FillRect(tex, 23, 10 + bob, 1, 9, veilHi);
            // Gold lunar belt
            PixelDraw.FillRect(tex, 10, 14 + bob, 12, 1, goldMid);
            PixelDraw.FillRect(tex, 15, 13 + bob, 2, 3, goldHi);

            // Head wrapped in luminous moonlight-blue veil
            int hy = 19 + bob;
            PixelDraw.FillRect(tex, 10, hy, 12, 8, veilMid);
            PixelDraw.FillRect(tex, 11, hy + 6, 10, 2, veilHi);
            PixelDraw.FillRect(tex, 12, hy + 1, 8, 5, skinMid);
            // Serene silver-blue eyes
            PixelDraw.SetPx(tex, 14, hy + 3, robeMid);
            PixelDraw.SetPx(tex, 17, hy + 3, robeMid);
            PixelDraw.SetPx(tex, 14, hy + 4, Color.white);
            PixelDraw.SetPx(tex, 17, hy + 4, Color.white);

            // Floating Golden Crescent Moon above brow
            int cy = 27 + bob;
            PixelDraw.FillRect(tex, 14, cy, 4, 1, goldMid);
            PixelDraw.FillRect(tex, 13, cy + 1, 2, 2, goldHi);
            PixelDraw.FillRect(tex, 17, cy + 1, 2, 2, goldHi);
            PixelDraw.SetPx(tex, 13, cy + 3, Color.white);
            PixelDraw.SetPx(tex, 18, cy + 3, Color.white);

            PixelDraw.AddPixelOutline(tex, OutlineCol, 5);
            PixelDraw.AddRadialGlow(tex, 16f, cy + 1.5f, 5.5f, PixelDraw.Alpha(goldHi, 0.48f), 1.8f);
            PixelDraw.AddRadialGlow(tex, 16f, 15f, 8.5f, PixelDraw.Alpha(veilMid, 0.22f), 2.0f);
        }

        // "vane": dark crimson alchemist coat + glowing ruby vial
        private static void DrawNpcVane(Texture2D tex, int f)
        {
            Color coatDeep = PixelDraw.Hex("#3b0712");
            Color coatMid = PixelDraw.Hex("#881337");
            Color coatHi = PixelDraw.Hex("#be123c");
            Color leather = PixelDraw.Hex("#1c1917");
            Color brass = PixelDraw.Hex("#d97706");
            Color skinMid = PixelDraw.Hex("#e5c2b0");
            Color hairMid = PixelDraw.Hex("#cbd5e1");
            Color rubyMid = PixelDraw.Hex("#f43f5e");
            Color rubyHi = PixelDraw.Hex("#fda4af");

            int bob = f == 1 ? 1 : 0;
            DrawGroundShadow(tex, 15f, 2.5f, 8.0f, 1.9f, 0.42f);

            // Boots
            PixelDraw.FillRect(tex, 11, 5, 3, 4, leather);
            PixelDraw.FillRect(tex, 17, 5, 3, 4, leather);

            // Dark crimson alchemist coat
            PixelDraw.FillRect(tex, 9, 8 + bob, 13, 11, coatMid);
            PixelDraw.FillRect(tex, 9, 8 + bob, 2, 11, coatDeep);
            PixelDraw.FillRect(tex, 20, 8 + bob, 2, 11, coatDeep);
            PixelDraw.FillRect(tex, 12, 9 + bob, 7, 9, coatHi);
            // Leather alchemist belt with brass buckle & mini potion slots
            PixelDraw.FillRect(tex, 9, 12 + bob, 13, 2, leather);
            PixelDraw.FillRect(tex, 14, 12 + bob, 3, 2, brass);
            PixelDraw.SetPx(tex, 11, 13 + bob, rubyMid);
            PixelDraw.SetPx(tex, 19, 13 + bob, PixelDraw.Hex("#38bdf8"));
            // High crimson collar
            PixelDraw.FillRect(tex, 10, 18 + bob, 11, 3, coatDeep);
            PixelDraw.FillRect(tex, 11, 19 + bob, 9, 2, coatMid);

            // Head, tousled silver hair & brass goggles
            int hy = 20 + bob;
            PixelDraw.FillRect(tex, 11, hy, 9, 7, skinMid);
            PixelDraw.FillRect(tex, 10, hy + 5, 11, 4, hairMid);
            PixelDraw.SetPx(tex, 10, hy + 4, hairMid);
            PixelDraw.SetPx(tex, 20, hy + 4, hairMid);
            // Brass goggles with glowing lens
            PixelDraw.FillRect(tex, 11, hy + 3, 9, 2, brass);
            PixelDraw.SetPx(tex, 13, hy + 3, PixelDraw.Hex("#38bdf8"));
            PixelDraw.SetPx(tex, 17, hy + 3, PixelDraw.Hex("#fde047"));
            PixelDraw.SetPx(tex, 13, hy + 4, Color.white);

            // Raised right hand holding glowing ruby elixir vial
            int vx = 24;
            int vy = 15 + (f == 1 ? 1 : 0);
            PixelDraw.FillRect(tex, 20, 15 + bob, 4, 3, coatMid);
            // Flask bulb & neck
            PixelDraw.FillCircle(tex, vx, vy, 2.6f, rubyMid);
            PixelDraw.FillRect(tex, vx - 1, vy + 2, 3, 2, PixelDraw.Hex("#e2e8f0"));
            PixelDraw.SetPx(tex, vx, vy + 4, brass); // cork
            PixelDraw.SetPx(tex, vx - 1, vy + 1, rubyHi);
            PixelDraw.SetPx(tex, vx - 1, vy, Color.white);
            if (f == 1)
                PixelDraw.SetPx(tex, vx + 1, vy + 5, rubyHi); // rising bubble

            PixelDraw.AddPixelOutline(tex, OutlineCol, 5);
            PixelDraw.AddRadialGlow(tex, vx, vy + 0.5f, 6.2f, PixelDraw.Alpha(rubyMid, 0.55f), 1.8f);
        }

        // "archiviste": faceless gold-trimmed robe + floating grimoire
        private static void DrawNpcArchiviste(Texture2D tex, int f)
        {
            Color robeDeep = PixelDraw.Hex("#0f172a");
            Color robeMid = PixelDraw.Hex("#1e1b4b");
            Color robeHi = PixelDraw.Hex("#312e81");
            Color goldDark = PixelDraw.Hex("#b45309");
            Color goldMid = PixelDraw.Hex("#facc15");
            Color goldHi = PixelDraw.Hex("#fef08a");
            Color pageCol = PixelDraw.Hex("#fef3c7");
            Color bookCover = PixelDraw.Hex("#7f1d1d");

            int bob = f == 1 ? 1 : 0;
            DrawGroundShadow(tex, 14f, 2.5f, 7.8f, 1.8f, 0.40f);

            // Tall solemn gold-trimmed robe
            PixelDraw.FillRect(tex, 8, 5, 12, 15 + bob, robeDeep);
            PixelDraw.FillRect(tex, 9, 6, 10, 14 + bob, robeMid);
            PixelDraw.FillRect(tex, 10, 7, 8, 12 + bob, robeHi);
            // Crisp vertical golden stole & hem border
            PixelDraw.FillRect(tex, 8, 5, 12, 1, goldMid);
            PixelDraw.FillRect(tex, 13, 6, 2, 14 + bob, goldDark);
            PixelDraw.FillRect(tex, 13, 8, 2, 10 + bob, goldMid);
            PixelDraw.FillRect(tex, 8, 16 + bob, 12, 3, robeMid);
            PixelDraw.FillRect(tex, 8, 18 + bob, 12, 1, goldHi);

            // Hood framing a faceless void with a single glowing golden rune
            int hy = 20 + bob;
            PixelDraw.FillRect(tex, 9, hy, 10, 8, robeMid);
            PixelDraw.FillRect(tex, 10, hy + 7, 8, 2, robeHi);
            PixelDraw.DrawRectOutline(tex, 9, hy, 10, 8, goldDark);
            // Faceless void
            PixelDraw.FillRect(tex, 11, hy + 1, 6, 5, PixelDraw.Hex("#05030a"));
            // Glowing arcane vertical rune in the void
            PixelDraw.FillRect(tex, 13, hy + 2, 2, 3, goldMid);
            PixelDraw.SetPx(tex, 13, hy + 3, Color.white);

            // Floating open grimoire hovering to the right
            int bx = 23;
            int by = 14 + (f == 1 ? 2 : 0);
            PixelDraw.FillRect(tex, bx - 3, by, 7, 5, bookCover);
            PixelDraw.FillRect(tex, bx - 2, by + 1, 5, 4, pageCol);
            PixelDraw.FillRect(tex, bx, by + 1, 1, 4, goldDark); // spine crease
            // Tiny glowing rune lines on pages
            PixelDraw.SetPx(tex, bx - 1, by + 3, goldMid);
            PixelDraw.SetPx(tex, bx + 1, by + 3, goldMid);
            PixelDraw.SetPx(tex, bx - 1, by + 2, PixelDraw.Hex("#e11d48"));
            PixelDraw.SetPx(tex, bx + 1, by + 2, PixelDraw.Hex("#e11d48"));

            PixelDraw.AddPixelOutline(tex, OutlineCol, 5);
            PixelDraw.AddRadialGlow(tex, bx + 0.5f, by + 3f, 6.0f, PixelDraw.Alpha(goldHi, 0.45f), 1.8f);
        }

        // "carmilla": fallen crimson-pink queen dress + golden tiara
        private static void DrawNpcCarmilla(Texture2D tex, int f)
        {
            Color dressDeep = PixelDraw.Hex("#70102d");
            Color dressMid = PixelDraw.Hex("#be185d");
            Color dressPink = PixelDraw.Hex("#f472b6");
            Color laceCol = PixelDraw.Hex("#fce7f3");
            Color hairDark = PixelDraw.Hex("#881337");
            Color hairMid = PixelDraw.Hex("#fb7185");
            Color skinMid = PixelDraw.Hex("#fae4e8");
            Color goldMid = PixelDraw.Hex("#facc15");
            Color goldHi = PixelDraw.Hex("#fef08a");

            int bob = f == 1 ? 1 : 0;
            int skirtSway = f == 1 ? 1 : 0;
            DrawGroundShadow(tex, 16f, 2.5f, 9.2f, 2.0f, 0.40f);

            // Flowing rose-crimson hair behind shoulders
            PixelDraw.FillRect(tex, 10, 15 + bob, 12, 11, hairDark);
            PixelDraw.FillRect(tex, 11, 16 + bob, 10, 9, hairMid);

            // Flared fallen queen ballgown
            PixelDraw.FillRect(tex, 7 + skirtSway, 5, 18, 6, dressDeep);
            PixelDraw.FillRect(tex, 8 + skirtSway, 6, 16, 6, dressMid);
            PixelDraw.FillRect(tex, 10, 11, 12, 5 + bob, dressMid);
            PixelDraw.FillRect(tex, 12, 7, 8, 8 + bob, dressPink);
            PixelDraw.FillRect(tex, 8 + skirtSway, 5, 16, 1, laceCol); // lace hem
            // Corset bodice & puffed sleeves
            PixelDraw.FillRect(tex, 12, 15 + bob, 8, 5, dressDeep);
            PixelDraw.FillRect(tex, 14, 16 + bob, 4, 3, dressPink);
            PixelDraw.FillRect(tex, 9, 16 + bob, 3, 4, dressPink);
            PixelDraw.FillRect(tex, 20, 16 + bob, 3, 4, dressPink);
            PixelDraw.SetPx(tex, 15, 18 + bob, laceCol);
            PixelDraw.SetPx(tex, 16, 18 + bob, laceCol);

            // Pale regal face & crimson vampire eyes
            int hy = 20 + bob;
            PixelDraw.FillRect(tex, 12, hy, 8, 7, skinMid);
            PixelDraw.FillRect(tex, 11, hy + 5, 10, 3, hairMid);
            PixelDraw.FillRect(tex, 11, hy + 1, 2, 5, hairDark);
            PixelDraw.FillRect(tex, 19, hy + 1, 2, 5, hairDark);
            PixelDraw.SetPx(tex, 14, hy + 3, PixelDraw.Hex("#e11d48"));
            PixelDraw.SetPx(tex, 17, hy + 3, PixelDraw.Hex("#e11d48"));

            // Golden Queen Tiara with ruby gem
            int ty = hy + 7;
            PixelDraw.FillRect(tex, 12, ty, 8, 2, goldMid);
            PixelDraw.SetPx(tex, 12, ty + 2, goldHi);
            PixelDraw.SetPx(tex, 15, ty + 2, goldHi);
            PixelDraw.SetPx(tex, 16, ty + 2, goldHi);
            PixelDraw.SetPx(tex, 19, ty + 2, goldHi);
            PixelDraw.SetPx(tex, 15, ty + 3, Color.white);
            PixelDraw.SetPx(tex, 15, ty + 1, PixelDraw.Hex("#e11d48"));

            PixelDraw.AddPixelOutline(tex, OutlineCol, 5);
            PixelDraw.AddRadialGlow(tex, 16f, ty + 1.5f, 4.5f, PixelDraw.Alpha(goldHi, 0.35f), 2.0f);
        }

        // "chronos": starry teal cloak + golden hourglass
        private static void DrawNpcChronos(Texture2D tex, int f)
        {
            Color cloakDeep = PixelDraw.Hex("#0b2e33");
            Color cloakMid = PixelDraw.Hex("#0f766e");
            Color cloakHi = PixelDraw.Hex("#14b8a6");
            Color starCol = PixelDraw.Hex("#fef08a");
            Color goldDark = PixelDraw.Hex("#b45309");
            Color goldMid = PixelDraw.Hex("#facc15");
            Color glassCol = PixelDraw.Hex("#bae6fd");
            Color sandCol = PixelDraw.Hex("#fde047");

            int bob = f == 1 ? 1 : 0;
            DrawGroundShadow(tex, 15f, 2.5f, 8.2f, 1.9f, 0.40f);

            // Starry cosmic teal mantle
            PixelDraw.FillRect(tex, 8, 5, 14, 15 + bob, cloakDeep);
            PixelDraw.FillRect(tex, 9, 6, 12, 14 + bob, cloakMid);
            PixelDraw.FillRect(tex, 11, 7, 7, 12 + bob, cloakHi);
            PixelDraw.FillRect(tex, 8, 5, 14, 1, goldDark);
            PixelDraw.FillRect(tex, 8, 16 + bob, 14, 3, cloakMid);
            PixelDraw.FillRect(tex, 10, 18 + bob, 10, 1, goldMid);

            // Twinkling star pixels speckled across the cloak
            PixelDraw.SetPx(tex, 10, 9 + bob, f == 0 ? starCol : Color.white);
            PixelDraw.SetPx(tex, 16, 12 + bob, f == 1 ? starCol : Color.white);
            PixelDraw.SetPx(tex, 13, 7 + bob, starCol);
            PixelDraw.SetPx(tex, 18, 8 + bob, f == 0 ? Color.white : starCol);
            PixelDraw.SetPx(tex, 12, 15 + bob, Color.white);

            // Cosmic teal hood & luminous cyan eyes
            int hy = 20 + bob;
            PixelDraw.FillRect(tex, 9, hy, 12, 8, cloakMid);
            PixelDraw.FillRect(tex, 11, hy + 7, 8, 2, cloakHi);
            PixelDraw.FillRect(tex, 11, hy + 1, 8, 5, PixelDraw.Hex("#071c21"));
            PixelDraw.SetPx(tex, 13, hy + 3, glassCol);
            PixelDraw.SetPx(tex, 16, hy + 3, glassCol);

            // Golden Hourglass held on right side
            int hx = 24;
            int hyG = 12 + bob;
            PixelDraw.FillRect(tex, 20, 14 + bob, 3, 3, cloakMid);
            // Gold top & bottom caps + side struts
            PixelDraw.FillRect(tex, hx - 2, hyG, 5, 1, goldMid);
            PixelDraw.FillRect(tex, hx - 2, hyG + 7, 5, 1, goldMid);
            PixelDraw.FillRect(tex, hx - 2, hyG + 1, 1, 6, goldDark);
            PixelDraw.FillRect(tex, hx + 2, hyG + 1, 1, 6, goldDark);
            // Hourglass bulbs & falling golden sand
            PixelDraw.FillRect(tex, hx - 1, hyG + 5, 3, 2, glassCol);
            PixelDraw.FillRect(tex, hx - 1, hyG + 1, 3, 2, glassCol);
            PixelDraw.SetPx(tex, hx, hyG + 4, sandCol);
            PixelDraw.SetPx(tex, hx, hyG + 3, f == 1 ? Color.white : sandCol);
            PixelDraw.FillRect(tex, hx - 1, hyG + 1, 3, 1, sandCol);
            PixelDraw.SetPx(tex, hx, hyG + 5, sandCol);

            PixelDraw.AddPixelOutline(tex, OutlineCol, 5);
            PixelDraw.AddRadialGlow(tex, hx + 0.5f, hyG + 4f, 5.5f, PixelDraw.Alpha(sandCol, 0.45f), 1.8f);
        }

        // =====================================================================
        // 3. BOSS RUNE CIRCLE (32x32, ppu=16, pivot=(0.5, 0.5))
        // =====================================================================
        public static Sprite GetBossRuneSprite(bool active)
        {
            string key = active ? "boss_rune_active" : "boss_rune_dormant";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(32, 32, FilterMode.Point);
            float cx = 16f;
            float cy = 16f;

            Color fillCol = active ? PixelDraw.Alpha(PixelDraw.Hex("#dc2626"), 0.24f) : PixelDraw.Alpha(PixelDraw.Hex("#312e81"), 0.20f);
            Color ringOuter = active ? PixelDraw.Hex("#f59e0b") : PixelDraw.Hex("#6366f1");
            Color ringInner = active ? PixelDraw.Hex("#ef4444") : PixelDraw.Hex("#a5b4fc");
            Color runeHi = active ? PixelDraw.Hex("#fef08a") : PixelDraw.Hex("#e0e7ff");

            PixelDraw.FillCircle(tex, cx, cy, 13.5f, fillCol, true);
            DrawRing(tex, cx, cy, 13.5f, 1.2f, ringOuter, true);
            DrawRing(tex, cx, cy, 9.5f, 1.0f, ringInner, true);

            // 8 arcane compass rune nodes between outer and inner ring
            for (int i = 0; i < 8; i++)
            {
                float ang = i * (Mathf.PI * 0.25f);
                int px = Mathf.RoundToInt(cx + Mathf.Cos(ang) * 11.5f);
                int py = Mathf.RoundToInt(cy + Mathf.Sin(ang) * 11.5f);
                PixelDraw.SetPx(tex, px, py, runeHi);
                if (i % 2 == 0)
                {
                    PixelDraw.SetPx(tex, px + 1, py, ringOuter);
                    PixelDraw.SetPx(tex, px - 1, py, ringOuter);
                    PixelDraw.SetPx(tex, px, py + 1, ringOuter);
                    PixelDraw.SetPx(tex, px, py - 1, ringOuter);
                }
            }

            // Central arcane lunar crescent emblem
            for (int y = 9; y <= 22; y++)
            {
                for (int x = 9; x <= 22; x++)
                {
                    float dx1 = (x + 0.5f) - cx;
                    float dy1 = (y + 0.5f) - cy;
                    float d1 = Mathf.Sqrt(dx1 * dx1 + dy1 * dy1);

                    float dx2 = (x + 0.5f) - (cx + 2.4f);
                    float dy2 = (y + 0.5f) - (cy + 1.0f);
                    float d2 = Mathf.Sqrt(dx2 * dx2 + dy2 * dy2);

                    if (d1 <= 5.4f && d2 >= 4.2f)
                    {
                        PixelDraw.SetPx(tex, x, y, runeHi);
                    }
                }
            }

            if (active)
            {
                // Blazing central star glint + radial solar-crimson glow
                PixelDraw.FillRect(tex, 18, 15, 3, 1, Color.white);
                PixelDraw.FillRect(tex, 19, 14, 1, 3, Color.white);
                PixelDraw.AddRadialGlow(tex, cx, cy, 15.5f, PixelDraw.Alpha(PixelDraw.Hex("#f59e0b"), 0.32f), 1.8f);
            }
            else
            {
                PixelDraw.SetPx(tex, 19, 16, runeHi);
            }

            Sprite sp = PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
            SpriteCache[key] = sp;
            return sp;
        }

        // =====================================================================
        // 4. SOLAR BEAM PROJECTILE (32x16, ppu=20, pivot=(0.5, 0.5))
        // =====================================================================
        public static Sprite GetSolarBeamSprite()
        {
            const string key = "solar_beam";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(32, 16, FilterMode.Point);

            Color outerRed = PixelDraw.Hex("#dc2626");
            Color midOrange = PixelDraw.Hex("#f97316");
            Color brightGold = PixelDraw.Hex("#fde047");
            Color coreWhite = Color.white;

            // Soft fiery wake
            PixelDraw.AddRadialGlow(tex, 21f, 8f, 9.5f, PixelDraw.Alpha(midOrange, 0.50f), 1.7f);

            // Tapered solar lance pointing right (+X)
            for (int x = 3; x <= 30; x++)
            {
                float t = (x - 3f) / 27f;
                // Widest near x=22, tapers cleanly to sharp spearhead at x=30 and tail at x=3
                float halfH = t < 0.72f
                    ? Mathf.Lerp(1.0f, 4.6f, t / 0.72f)
                    : Mathf.Lerp(4.6f, 0.5f, (t - 0.72f) / 0.28f);

                int y0 = Mathf.RoundToInt(8f - halfH);
                int y1 = Mathf.RoundToInt(8f + halfH);
                for (int y = y0; y <= y1; y++)
                {
                    float distCenter = Mathf.Abs((y + 0.5f) - 8f) / Mathf.Max(0.5f, halfH);
                    Color c;
                    if (distCenter < 0.30f && x >= 11 && x <= 29)
                        c = coreWhite;
                    else if (distCenter < 0.62f && x >= 7)
                        c = brightGold;
                    else if (distCenter < 0.85f)
                        c = midOrange;
                    else
                        c = PixelDraw.Alpha(outerRed, 0.88f);

                    PixelDraw.BlendPx(tex, x, y, c);
                }
            }

            // Crisp spearhead glint & trailing ember sparks
            PixelDraw.FillRect(tex, 28, 7, 3, 2, coreWhite);
            PixelDraw.SetPx(tex, 31, 8, brightGold);
            PixelDraw.SetPx(tex, 1, 7, midOrange);
            PixelDraw.SetPx(tex, 2, 10, brightGold);
            PixelDraw.SetPx(tex, 4, 4, outerRed);
            PixelDraw.SetPx(tex, 6, 12, midOrange);

            Sprite sp = PixelDraw.ToSprite(tex, 20f, new Vector2(0.5f, 0.5f));
            SpriteCache[key] = sp;
            return sp;
        }

        // =====================================================================
        // 5. SOLAR PILLAR TELEGRAPH (48x48, ppu=16, pivot=(0.5, 0.5))
        // =====================================================================
        public static Sprite GetSolarPillarTelegraphSprite()
        {
            const string key = "solar_pillar_telegraph";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(48, 48, FilterMode.Point);
            float cx = 24f;
            float cy = 24f;

            Color dangerFill = PixelDraw.Hex("#dc2626");
            Color rimOrange = PixelDraw.Hex("#f97316");
            Color rimGold = PixelDraw.Hex("#fde047");

            // Translucent crimson-amber danger interior
            for (int y = 0; y < 48; y++)
            {
                float dy = (y + 0.5f) - cy;
                for (int x = 0; x < 48; x++)
                {
                    float dx = (x + 0.5f) - cx;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d <= 21.0f)
                    {
                        float norm = d / 21.0f;
                        float a = 0.14f + 0.22f * norm * norm;
                        Color c = Color.Lerp(dangerFill, rimOrange, norm * 0.55f);
                        PixelDraw.SetPx(tex, x, y, PixelDraw.Alpha(c, a));
                    }
                }
            }

            // Crisp outer warning rings
            DrawRing(tex, cx, cy, 21.5f, 1.2f, PixelDraw.Alpha(dangerFill, 0.85f), true);
            DrawRing(tex, cx, cy, 20.0f, 1.3f, PixelDraw.Alpha(rimGold, 0.95f), true);

            // Dashed inner warning ring (16 segments)
            for (int y = 0; y < 48; y++)
            {
                float dy = (y + 0.5f) - cy;
                for (int x = 0; x < 48; x++)
                {
                    float dx = (x + 0.5f) - cx;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (Mathf.Abs(d - 14.0f) <= 0.85f)
                    {
                        float ang = Mathf.Atan2(dy, dx);
                        if (ang < 0f) ang += Mathf.PI * 2f;
                        int seg = Mathf.FloorToInt((ang / (Mathf.PI * 2f)) * 32f);
                        if ((seg & 1) == 0)
                        {
                            PixelDraw.BlendPx(tex, x, y, PixelDraw.Alpha(rimGold, 0.80f));
                        }
                    }
                }
            }

            // 8 solar warning spikes around perimeter
            for (int i = 0; i < 8; i++)
            {
                float ang = i * (Mathf.PI * 0.25f);
                int x0 = Mathf.RoundToInt(cx + Mathf.Cos(ang) * 16.5f);
                int y0 = Mathf.RoundToInt(cy + Mathf.Sin(ang) * 16.5f);
                int x1 = Mathf.RoundToInt(cx + Mathf.Cos(ang) * 23.0f);
                int y1 = Mathf.RoundToInt(cy + Mathf.Sin(ang) * 23.0f);
                PixelDraw.DrawLine(tex, x0, y0, x1, y1, rimGold, 1, true);
            }

            // Central sunburst target cross
            PixelDraw.FillRect(tex, 23, 18, 2, 12, PixelDraw.Alpha(rimGold, 0.85f));
            PixelDraw.FillRect(tex, 18, 23, 12, 2, PixelDraw.Alpha(rimGold, 0.85f));
            PixelDraw.FillCircle(tex, cx, cy, 2.8f, rimOrange);
            PixelDraw.FillCircle(tex, cx, cy, 1.5f, Color.white);

            Sprite sp = PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
            SpriteCache[key] = sp;
            return sp;
        }

        // =====================================================================
        // 6. MYSTERY SWIRLING AURA (48x48, ppu=16, pivot=(0.5, 0.5))
        // =====================================================================
        public static Sprite GetMysteryAuraSprite()
        {
            const string key = "mystery_aura";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(48, 48, FilterMode.Point);
            float cx = 24f;
            float cy = 24f;

            Color violet = PixelDraw.Hex("#a855f7");
            Color cyan = PixelDraw.Hex("#38bdf8");
            Color rose = PixelDraw.Hex("#f472b6");
            Color gold = PixelDraw.Hex("#fde047");

            // Soft mystical ring base
            DrawRing(tex, cx, cy, 18.5f, 3.0f, PixelDraw.Alpha(violet, 0.20f), true);
            DrawRing(tex, cx, cy, 18.5f, 1.1f, PixelDraw.Alpha(violet, 0.65f), true);

            // 3 curved mystic swirl arms wrapping around the ring
            for (int arm = 0; arm < 3; arm++)
            {
                float baseAng = arm * (Mathf.PI * 2f / 3f);
                Color armCol = arm == 0 ? cyan : (arm == 1 ? violet : rose);

                for (int step = 0; step <= 48; step++)
                {
                    float t = step / 48f;
                    float ang = baseAng + t * 2.15f;
                    float r = Mathf.Lerp(12.5f, 21.5f, t);
                    float px = cx + Mathf.Cos(ang) * r;
                    float py = cy + Mathf.Sin(ang) * r;
                    float alpha = Mathf.Sin(t * Mathf.PI) * 0.90f;
                    Color c = Color.Lerp(armCol, Color.white, t * 0.35f);
                    PixelDraw.BlendPx(tex, Mathf.RoundToInt(px), Mathf.RoundToInt(py), PixelDraw.Alpha(c, alpha));
                    PixelDraw.BlendPx(tex, Mathf.RoundToInt(px + 0.6f), Mathf.RoundToInt(py), PixelDraw.Alpha(c, alpha * 0.55f));
                }
            }

            // Crisp golden star sparkles around the swirl
            for (int i = 0; i < 6; i++)
            {
                float ang = i * (Mathf.PI / 3f) + 0.3f;
                float r = (i % 2 == 0) ? 19.5f : 14.5f;
                int sx = Mathf.RoundToInt(cx + Mathf.Cos(ang) * r);
                int sy = Mathf.RoundToInt(cy + Mathf.Sin(ang) * r);
                PixelDraw.SetPx(tex, sx, sy, Color.white);
                PixelDraw.BlendPx(tex, sx + 1, sy, PixelDraw.Alpha(gold, 0.85f));
                PixelDraw.BlendPx(tex, sx - 1, sy, PixelDraw.Alpha(gold, 0.85f));
                PixelDraw.BlendPx(tex, sx, sy + 1, PixelDraw.Alpha(gold, 0.85f));
                PixelDraw.BlendPx(tex, sx, sy - 1, PixelDraw.Alpha(gold, 0.85f));
            }

            Sprite sp = PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
            SpriteCache[key] = sp;
            return sp;
        }

        // =====================================================================
        // 7. GOLDEN ARROW POINTER (24x24, ppu=24, pivot=(0.5, 0.5), points +X)
        // =====================================================================
        public static Sprite GetArrowPointerSprite()
        {
            const string key = "arrow_pointer_right";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(24, 24, FilterMode.Point);

            Color goldDark = PixelDraw.Hex("#b45309");
            Color goldMid = PixelDraw.Hex("#f59e0b");
            Color goldHi = PixelDraw.Hex("#fef08a");
            Color rubyCol = PixelDraw.Hex("#e11d48");

            // Ornate notched shaft (x=3..12, y=9..14)
            PixelDraw.FillRect(tex, 4, 9, 9, 6, goldMid);
            PixelDraw.FillRect(tex, 4, 9, 9, 2, goldDark);
            PixelDraw.FillRect(tex, 4, 13, 9, 2, goldHi);
            // Swallow-tail notch on left
            PixelDraw.FillRect(tex, 2, 13, 2, 2, goldHi);
            PixelDraw.FillRect(tex, 2, 9, 2, 2, goldDark);

            // Bold gothic arrowhead pointing right (+X) from x=11 to tip x=21
            for (int dx = 0; dx <= 10; dx++)
            {
                int x = 11 + dx;
                int half = Mathf.Max(0, 7 - Mathf.FloorToInt(dx * 0.72f));
                int yBot = 11 - half;
                int yTop = 12 + half;
                for (int y = yBot; y <= yTop; y++)
                {
                    Color c;
                    if (y >= 12 + Mathf.Max(0, half - 1))
                        c = goldHi;
                    else if (y <= 11 - Mathf.Max(0, half - 1))
                        c = goldDark;
                    else
                        c = goldMid;
                    PixelDraw.SetPx(tex, x, y, c);
                }
            }
            // Bright specular ridge along upper arrowhead
            PixelDraw.DrawLine(tex, 12, 17, 20, 12, Color.white);
            PixelDraw.SetPx(tex, 21, 11, goldHi);
            PixelDraw.SetPx(tex, 21, 12, Color.white);

            // Inset crimson ruby gem at center
            PixelDraw.FillRect(tex, 11, 11, 3, 2, rubyCol);
            PixelDraw.SetPx(tex, 12, 12, PixelDraw.Hex("#fda4af"));

            PixelDraw.AddPixelOutline(tex, OutlineCol, 0);
            PixelDraw.AddRadialGlow(tex, 19f, 12f, 5.5f, PixelDraw.Alpha(goldHi, 0.35f), 2.0f);

            Sprite sp = PixelDraw.ToSprite(tex, 24f, new Vector2(0.5f, 0.5f));
            SpriteCache[key] = sp;
            return sp;
        }

        // =====================================================================
        // 8. GOTHIC GAMEPAD DIAGRAM (180x96, FilterMode.Point)
        //    Bitmask:
        //      1: Left Stick
        //      2: A button (bottom face)
        //      4: B button + LB/RB bumpers
        //      8: X/Y buttons (left/top face)
        //     16: Select/Back button (center-left)
        //     32: Start button (center-right)
        // =====================================================================
        public static Texture2D GetGamepadDiagramTex(int highlightMask)
        {
            int mask = highlightMask & 63;
            if (GamepadCache.TryGetValue(mask, out Texture2D cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(180, 96, FilterMode.Point);

            bool hiLeftStick = (mask & 1) != 0;
            bool hiA = (mask & 2) != 0;
            bool hiBAndBumpers = (mask & 4) != 0;
            bool hiXY = (mask & 8) != 0;
            bool hiSelect = (mask & 16) != 0;
            bool hiStart = (mask & 32) != 0;

            Color bodyDeep = PixelDraw.Hex("#130e1c");
            Color bodyMid = PixelDraw.Hex("#211a2e");
            Color bodyHi = PixelDraw.Hex("#342947");
            Color bodyTrim = PixelDraw.Hex("#881337");

            Color btnDark = PixelDraw.Hex("#181322");
            Color btnMid = PixelDraw.Hex("#2e2640");
            Color btnHi = PixelDraw.Hex("#473b5e");
            Color labelDim = PixelDraw.Hex("#cbd5e1");

            Color hiGlow = PixelDraw.Hex("#f59e0b");
            Color hiRim = PixelDraw.Hex("#e11d48");
            Color hiFill = PixelDraw.Hex("#facc15");
            Color hiBright = PixelDraw.Hex("#fef08a");
            Color hiText = PixelDraw.Hex("#12061c");

            // 1. LB & RB Bumpers (top shoulders, y=75..87)
            DrawBumper(tex, 26, 76, 36, 11, "LB", hiBAndBumpers, btnDark, btnMid, btnHi, labelDim, hiRim, hiFill, hiBright, hiText);
            DrawBumper(tex, 118, 76, 36, 11, "RB", hiBAndBumpers, btnDark, btnMid, btnHi, labelDim, hiRim, hiFill, hiBright, hiText);

            // 2. Main Ergonomic Gothic Gamepad Shell
            // Left & right angled grips
            PixelDraw.FillEllipse(tex, 35f, 38f, 16f, 18f, bodyDeep);
            PixelDraw.FillEllipse(tex, 29f, 22f, 13f, 14f, bodyDeep);
            PixelDraw.FillEllipse(tex, 145f, 38f, 16f, 18f, bodyDeep);
            PixelDraw.FillEllipse(tex, 151f, 22f, 13f, 14f, bodyDeep);

            // Shoulder domes & central bridge
            PixelDraw.FillEllipse(tex, 46f, 56f, 27f, 21f, bodyMid);
            PixelDraw.FillEllipse(tex, 134f, 56f, 27f, 21f, bodyMid);
            PixelDraw.FillRect(tex, 44, 34, 92, 43, bodyMid);

            // Inner grip midtone fill
            PixelDraw.FillEllipse(tex, 35f, 38f, 14f, 16f, bodyMid);
            PixelDraw.FillEllipse(tex, 29f, 23f, 11f, 12f, bodyMid);
            PixelDraw.FillEllipse(tex, 145f, 38f, 14f, 16f, bodyMid);
            PixelDraw.FillEllipse(tex, 151f, 23f, 11f, 12f, bodyMid);

            // Subtle upper bevel highlight & gothic crimson center crest accent
            PixelDraw.FillRect(tex, 46, 74, 88, 2, bodyHi);
            PixelDraw.FillRect(tex, 54, 34, 72, 2, bodyDeep);
            PixelDraw.FillRect(tex, 74, 72, 32, 2, bodyTrim);
            // Small gothic ruby emblem at center-bottom of bridge
            PixelDraw.FillCircle(tex, 90f, 43f, 4.2f, bodyDeep);
            PixelDraw.FillCircle(tex, 90f, 43f, 2.5f, bodyTrim);
            PixelDraw.SetPx(tex, 89, 44, PixelDraw.Hex("#fb7185"));

            // Crisp dark outline around the controller shell before drawing buttons & glows
            PixelDraw.AddPixelOutline(tex, OutlineCol, 0);

            // 3. Decorative D-Pad (lower-left) & Right Stick (lower-right)
            // D-Pad at (65, 36)
            PixelDraw.FillRect(tex, 57, 34, 16, 5, bodyDeep);
            PixelDraw.FillRect(tex, 62, 29, 6, 15, bodyDeep);
            PixelDraw.FillRect(tex, 58, 35, 14, 3, btnMid);
            PixelDraw.FillRect(tex, 63, 30, 4, 13, btnMid);
            PixelDraw.FillRect(tex, 63, 35, 4, 3, btnDark);

            // Right Stick at (115, 36)
            PixelDraw.FillCircle(tex, 115f, 36f, 8.2f, bodyDeep);
            PixelDraw.FillCircle(tex, 115f, 36f, 6.2f, btnMid);
            PixelDraw.FillCircle(tex, 115f, 36f, 4.4f, btnDark);

            // 4. Left Stick (bit 1) at (45, 57)
            if (hiLeftStick)
                PixelDraw.AddRadialGlow(tex, 45f, 57f, 18f, PixelDraw.Alpha(hiGlow, 0.55f), 1.8f);
            PixelDraw.FillCircle(tex, 45f, 57f, 12.2f, hiLeftStick ? hiRim : bodyDeep);
            PixelDraw.FillCircle(tex, 45f, 57f, 10.2f, hiLeftStick ? hiFill : btnHi);
            PixelDraw.FillCircle(tex, 45f, 57f, 8.2f, hiLeftStick ? hiBright : btnMid);
            // Directional arrows around stick when highlighted
            if (hiLeftStick)
            {
                PixelDraw.SetPx(tex, 45, 71, hiBright);
                PixelDraw.SetPx(tex, 45, 43, hiBright);
                PixelDraw.SetPx(tex, 31, 57, hiBright);
                PixelDraw.SetPx(tex, 59, 57, hiBright);
            }
            DrawPixelGlyph(tex, 'L', 44, 55, hiLeftStick ? hiText : labelDim);

            // 5. Select / Back Button (bit 16) at center-left (71..85, 53..60)
            if (hiSelect)
                PixelDraw.AddRadialGlow(tex, 78f, 57f, 13f, PixelDraw.Alpha(hiGlow, 0.55f), 1.8f);
            PixelDraw.FillRect(tex, 71, 53, 14, 8, hiSelect ? hiRim : bodyDeep);
            PixelDraw.FillRect(tex, 72, 54, 12, 6, hiSelect ? hiFill : btnMid);
            PixelDraw.FillRect(tex, 73, 58, 10, 1, hiSelect ? hiBright : btnHi);
            // Small back-arrow glyph inside Select pill
            PixelDraw.FillRect(tex, 76, 56, 4, 2, hiSelect ? hiText : labelDim);
            PixelDraw.SetPx(tex, 75, 56, hiSelect ? hiText : labelDim);
            // Crisp "SEL" label right above Select button
            DrawPixelText(tex, "SEL", 73, 64, hiSelect ? hiBright : labelDim, 1);

            // 6. Start Button (bit 32) at center-right (95..109, 53..60)
            if (hiStart)
                PixelDraw.AddRadialGlow(tex, 102f, 57f, 13f, PixelDraw.Alpha(hiGlow, 0.55f), 1.8f);
            PixelDraw.FillRect(tex, 95, 53, 14, 8, hiStart ? hiRim : bodyDeep);
            PixelDraw.FillRect(tex, 96, 54, 12, 6, hiStart ? hiFill : btnMid);
            PixelDraw.FillRect(tex, 97, 58, 10, 1, hiStart ? hiBright : btnHi);
            // Crisp play triangle inside Start pill
            Color startGlyphCol = hiStart ? hiText : labelDim;
            PixelDraw.FillRect(tex, 100, 55, 1, 4, startGlyphCol);
            PixelDraw.FillRect(tex, 101, 56, 2, 2, startGlyphCol);
            PixelDraw.SetPx(tex, 103, 56, startGlyphCol);
            // Crisp "ST" label right above Start button
            DrawPixelText(tex, "ST", 99, 64, hiStart ? hiBright : labelDim, 1);

            // 7. ABXY Face Buttons Diamond centered at (135, 57)
            // Y (top, bit 8)
            DrawFaceButton(tex, 135, 68, 'Y', hiXY, bodyDeep, btnMid, btnHi, labelDim, hiGlow, hiRim, hiFill, hiBright, hiText);
            // A (bottom, bit 2)
            DrawFaceButton(tex, 135, 46, 'A', hiA, bodyDeep, btnMid, btnHi, labelDim, hiGlow, hiRim, hiFill, hiBright, hiText);
            // X (left, bit 8)
            DrawFaceButton(tex, 123, 57, 'X', hiXY, bodyDeep, btnMid, btnHi, labelDim, hiGlow, hiRim, hiFill, hiBright, hiText);
            // B (right, bit 4)
            DrawFaceButton(tex, 147, 57, 'B', hiBAndBumpers, bodyDeep, btnMid, btnHi, labelDim, hiGlow, hiRim, hiFill, hiBright, hiText);

            // Extra glow halo over highlighted bumpers
            if (hiBAndBumpers)
            {
                PixelDraw.AddRadialGlow(tex, 44f, 82f, 16f, PixelDraw.Alpha(hiGlow, 0.35f), 2.0f);
                PixelDraw.AddRadialGlow(tex, 136f, 82f, 16f, PixelDraw.Alpha(hiGlow, 0.35f), 2.0f);
            }

            tex.Apply(false, false);
            GamepadCache[mask] = tex;
            return tex;
        }

        private static void DrawBumper(
            Texture2D tex, int x, int y, int w, int h, string label, bool highlighted,
            Color btnDark, Color btnMid, Color btnHi, Color labelDim,
            Color hiRim, Color hiFill, Color hiBright, Color hiText)
        {
            Color border = highlighted ? hiRim : btnDark;
            Color fill = highlighted ? hiFill : btnMid;
            Color top = highlighted ? hiBright : btnHi;
            Color txt = highlighted ? hiText : labelDim;

            PixelDraw.FillRect(tex, x + 2, y, w - 4, h, border);
            PixelDraw.FillRect(tex, x, y + 1, w, h - 3, border);
            PixelDraw.FillRect(tex, x + 2, y + 1, w - 4, h - 2, fill);
            PixelDraw.FillRect(tex, x + 1, y + 2, w - 2, h - 4, fill);
            PixelDraw.FillRect(tex, x + 3, y + h - 2, w - 6, 1, top);

            int textW = label.Length * 4 - 1;
            int tx = x + (w - textW) / 2;
            int ty = y + (h - 5) / 2;
            DrawPixelText(tex, label, tx, ty, txt, 1);
        }

        private static void DrawFaceButton(
            Texture2D tex, int cx, int cy, char letter, bool highlighted,
            Color bodyDeep, Color btnMid, Color btnHi, Color labelDim,
            Color hiGlow, Color hiRim, Color hiFill, Color hiBright, Color hiText)
        {
            if (highlighted)
                PixelDraw.AddRadialGlow(tex, cx, cy, 12.5f, PixelDraw.Alpha(hiGlow, 0.58f), 1.8f);

            PixelDraw.FillCircle(tex, cx, cy, 6.4f, highlighted ? hiRim : bodyDeep);
            PixelDraw.FillCircle(tex, cx, cy, 5.1f, highlighted ? hiFill : btnMid);
            if (highlighted)
                PixelDraw.FillRect(tex, cx - 2, cy + 3, 5, 1, hiBright);
            else
                PixelDraw.FillRect(tex, cx - 2, cy + 3, 5, 1, btnHi);

            DrawPixelGlyph(tex, letter, cx - 1, cy - 2, highlighted ? hiText : labelDim);
        }

        // =====================================================================
        // 9. EXTENDED 16x16 UI ICONS (ZERO EMOJI; NULL FOR UNKNOWN KEYS)
        // =====================================================================
        public static Texture2D GetUiIconExtension(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (IconCache.TryGetValue(key, out Texture2D cached)) return cached;

            Texture2D tex;
            switch (key)
            {
                case "mission":
                {
                    // Gothic parchment quest scroll with crimson wax seal
                    tex = PixelDraw.CreateBlank(16, 16, FilterMode.Point);
                    Color pDark = PixelDraw.Hex("#b45309");
                    Color pMid = PixelDraw.Hex("#fcd34d");
                    Color pHi = PixelDraw.Hex("#fef3c7");
                    Color ink = PixelDraw.Hex("#581c87");
                    Color seal = PixelDraw.Hex("#e11d48");

                    // Scroll rolls top & bottom
                    PixelDraw.FillRect(tex, 2, 12, 12, 2, pDark);
                    PixelDraw.FillRect(tex, 3, 13, 10, 1, pHi);
                    PixelDraw.FillRect(tex, 2, 2, 12, 2, pDark);
                    // Parchment body
                    PixelDraw.FillRect(tex, 3, 4, 10, 8, pMid);
                    PixelDraw.FillRect(tex, 4, 5, 8, 7, pHi);
                    // Rune text lines
                    PixelDraw.FillRect(tex, 5, 10, 6, 1, ink);
                    PixelDraw.FillRect(tex, 5, 8, 5, 1, ink);
                    PixelDraw.FillRect(tex, 5, 6, 3, 1, ink);
                    // Crimson wax seal at bottom-right
                    PixelDraw.FillRect(tex, 9, 3, 3, 3, seal);
                    PixelDraw.SetPx(tex, 10, 5, PixelDraw.Hex("#fda4af"));
                    break;
                }
                case "eternal_moon":
                {
                    // Radiant golden-crimson Eternal Eclipse Moon
                    tex = PixelDraw.CreateBlank(16, 16, FilterMode.Point);
                    Color goldDark = PixelDraw.Hex("#d97706");
                    Color goldHi = PixelDraw.Hex("#fef08a");
                    Color moonDark = PixelDraw.Hex("#881337");
                    Color moonMid = PixelDraw.Hex("#e11d48");
                    Color moonHi = PixelDraw.Hex("#fda4af");

                    // Golden solar-eclipse outer halo
                    PixelDraw.FillCircle(tex, 8f, 8f, 6.2f, goldDark);
                    PixelDraw.FillCircle(tex, 8f, 8f, 5.5f, goldHi);
                    // Crimson eternal moon core
                    PixelDraw.FillCircle(tex, 8f, 8f, 4.3f, moonMid);
                    PixelDraw.FillCircle(tex, 9.2f, 6.8f, 2.5f, moonDark);
                    PixelDraw.FillRect(tex, 6, 9, 2, 2, moonHi);
                    PixelDraw.SetPx(tex, 6, 10, Color.white);
                    // Cardinal golden crown rays
                    PixelDraw.SetPx(tex, 8, 14, Color.white);
                    PixelDraw.SetPx(tex, 8, 1, goldHi);
                    PixelDraw.SetPx(tex, 1, 8, goldHi);
                    PixelDraw.SetPx(tex, 14, 8, goldHi);
                    break;
                }
                case "boss":
                {
                    // Horned gothic crimson-gold boss skull emblem
                    tex = PixelDraw.CreateBlank(16, 16, FilterMode.Point);
                    Color hornCol = PixelDraw.Hex("#9f1239");
                    Color boneDark = PixelDraw.Hex("#94a3b8");
                    Color boneMid = PixelDraw.Hex("#e2e8f0");
                    Color boneHi = Color.white;
                    Color eyeGlow = PixelDraw.Hex("#f59e0b");
                    Color crownGold = PixelDraw.Hex("#facc15");

                    // Curved crimson horns
                    PixelDraw.FillRect(tex, 2, 10, 2, 4, hornCol);
                    PixelDraw.SetPx(tex, 3, 14, crownGold);
                    PixelDraw.FillRect(tex, 12, 10, 2, 4, hornCol);
                    PixelDraw.SetPx(tex, 12, 14, crownGold);
                    // Cranium & jaw
                    PixelDraw.FillRect(tex, 4, 6, 8, 6, boneMid);
                    PixelDraw.FillRect(tex, 5, 11, 6, 2, boneHi);
                    PixelDraw.FillRect(tex, 5, 2, 6, 4, boneDark);
                    PixelDraw.FillRect(tex, 6, 3, 4, 3, boneMid);
                    // Crown crest
                    PixelDraw.FillRect(tex, 6, 12, 4, 2, crownGold);
                    // Blazing eye sockets & teeth
                    PixelDraw.FillRect(tex, 5, 7, 2, 2, eyeGlow);
                    PixelDraw.FillRect(tex, 9, 7, 2, 2, eyeGlow);
                    PixelDraw.SetPx(tex, 5, 8, Color.white);
                    PixelDraw.SetPx(tex, 9, 8, Color.white);
                    PixelDraw.SetPx(tex, 7, 5, OutlineCol);
                    PixelDraw.SetPx(tex, 6, 2, OutlineCol);
                    PixelDraw.SetPx(tex, 9, 2, OutlineCol);
                    break;
                }
                case "mystery":
                {
                    // Mystical violet-gold glowing arcane question mark orb
                    tex = PixelDraw.CreateBlank(16, 16, FilterMode.Point);
                    Color orbDark = PixelDraw.Hex("#3b0764");
                    Color orbMid = PixelDraw.Hex("#7e22ce");
                    Color orbHi = PixelDraw.Hex("#c084fc");
                    Color gold = PixelDraw.Hex("#fde047");

                    PixelDraw.FillCircle(tex, 8f, 8f, 5.8f, orbDark);
                    PixelDraw.FillCircle(tex, 8f, 8.2f, 4.8f, orbMid);
                    PixelDraw.FillCircle(tex, 6.5f, 10f, 2.2f, orbHi);
                    // Crisp golden '?' glyph inside orb
                    PixelDraw.FillRect(tex, 6, 11, 4, 1, gold);
                    PixelDraw.SetPx(tex, 6, 10, gold);
                    PixelDraw.FillRect(tex, 9, 9, 1, 2, gold);
                    PixelDraw.FillRect(tex, 7, 7, 2, 2, Color.white);
                    PixelDraw.FillRect(tex, 7, 4, 2, 2, gold);
                    break;
                }
                case "gamepad":
                {
                    // Crisp 16x16 mini gothic pixel-art gamepad
                    tex = PixelDraw.CreateBlank(16, 16, FilterMode.Point);
                    Color shellDark = PixelDraw.Hex("#1e1b2e");
                    Color shellMid = PixelDraw.Hex("#473b5e");
                    Color shellHi = PixelDraw.Hex("#94a3b8");
                    Color gold = PixelDraw.Hex("#facc15");
                    Color crimson = PixelDraw.Hex("#f43f5e");

                    // Grips & body
                    PixelDraw.FillRect(tex, 2, 4, 3, 5, shellDark);
                    PixelDraw.FillRect(tex, 11, 4, 3, 5, shellDark);
                    PixelDraw.FillRect(tex, 2, 6, 12, 6, shellMid);
                    PixelDraw.FillRect(tex, 3, 11, 10, 1, shellHi);
                    // D-pad on left
                    PixelDraw.FillRect(tex, 4, 8, 3, 1, shellHi);
                    PixelDraw.FillRect(tex, 5, 7, 1, 3, shellHi);
                    // Highlighted crimson & gold face buttons on right
                    PixelDraw.SetPx(tex, 10, 9, gold);
                    PixelDraw.SetPx(tex, 12, 9, crimson);
                    PixelDraw.SetPx(tex, 11, 10, gold);
                    PixelDraw.SetPx(tex, 11, 8, crimson);
                    break;
                }
                default:
                    return null;
            }

            PixelDraw.AddPixelOutline(tex, OutlineCol, 0);
            tex.Apply(false, false);
            IconCache[key] = tex;
            return tex;
        }

        // =====================================================================
        // SHARED DRAWING HELPERS
        // =====================================================================
        private static int WrapIndex(int value, int count)
        {
            if (count <= 0) return 0;
            int m = value % count;
            return m < 0 ? m + count : m;
        }

        private static void DrawGroundShadow(Texture2D tex, float cx, float cy, float rx, float ry, float alpha)
        {
            PixelDraw.FillEllipse(tex, cx, cy, rx, ry, PixelDraw.Alpha(ShadowCol, alpha * 0.55f), true);
            PixelDraw.FillEllipse(tex, cx, cy, rx * 0.72f, ry * 0.72f, PixelDraw.Alpha(ShadowCol, alpha * 0.65f), true);
        }

        private static void DrawRing(Texture2D tex, float cx, float cy, float radius, float thickness, Color c, bool blend = true)
        {
            float halfT = Mathf.Max(0.5f, thickness * 0.5f);
            int x0 = Mathf.Clamp(Mathf.FloorToInt(cx - radius - halfT - 1), 0, tex.width - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt(cx + radius + halfT + 1), 0, tex.width - 1);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(cy - radius - halfT - 1), 0, tex.height - 1);
            int y1 = Mathf.Clamp(Mathf.CeilToInt(cy + radius + halfT + 1), 0, tex.height - 1);

            for (int y = y0; y <= y1; y++)
            {
                float dy = (y + 0.5f) - cy;
                for (int x = x0; x <= x1; x++)
                {
                    float dx = (x + 0.5f) - cx;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (Mathf.Abs(d - radius) <= halfT)
                    {
                        if (blend) PixelDraw.BlendPx(tex, x, y, c);
                        else PixelDraw.SetPx(tex, x, y, c);
                    }
                }
            }
        }

        private static void DrawPixelText(Texture2D tex, string text, int x, int y, Color col, int spacing = 1)
        {
            int curX = x;
            for (int i = 0; i < text.Length; i++)
            {
                DrawPixelGlyph(tex, text[i], curX, y, col);
                curX += 3 + spacing;
            }
        }

        /// <summary>
        /// Draws a crisp 3x5 pixel-art uppercase glyph at bottom-left (x, y) in Unity's bottom-up Texture2D coordinates.
        /// Row index 0 is the top row of the letter (y + 4); row index 4 is the bottom row (y + 0).
        /// </summary>
        private static void DrawPixelGlyph(Texture2D tex, char ch, int x, int y, Color col)
        {
            byte[] rows;
            switch (ch)
            {
                case 'A': rows = new byte[] { 2, 5, 7, 5, 5 }; break;
                case 'B': rows = new byte[] { 6, 5, 6, 5, 6 }; break;
                case 'E': rows = new byte[] { 7, 4, 6, 4, 7 }; break;
                case 'L': rows = new byte[] { 4, 4, 4, 4, 7 }; break;
                case 'R': rows = new byte[] { 6, 5, 6, 5, 5 }; break;
                case 'S': rows = new byte[] { 3, 4, 2, 1, 6 }; break;
                case 'T': rows = new byte[] { 7, 2, 2, 2, 2 }; break;
                case 'X': rows = new byte[] { 5, 5, 2, 5, 5 }; break;
                case 'Y': rows = new byte[] { 5, 5, 2, 2, 2 }; break;
                default: return;
            }

            for (int r = 0; r < 5; r++)
            {
                byte bits = rows[r];
                int py = y + (4 - r);
                if ((bits & 4) != 0) PixelDraw.SetPx(tex, x, py, col);
                if ((bits & 2) != 0) PixelDraw.SetPx(tex, x + 1, py, col);
                if ((bits & 1) != 0) PixelDraw.SetPx(tex, x + 2, py, col);
            }
        }
    }
}
