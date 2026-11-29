using System.Collections.Generic;
using UnityEngine;
using static CrimsonCampus.CharacterSpriteCommon;

namespace CrimsonCampus
{
    /// <summary>16x16 procedural UI icons.</summary>
    internal static class UiIconService
    {
        // =====================================================================
        // 6. CRISP 16x16 SHADED & OUTLINED UI ICONS (ZERO EMOJI)
        // =====================================================================
        public static Texture2D GetUiIcon(string iconKey)
        {
            string k = string.IsNullOrEmpty(iconKey) ? "default" : iconKey;
            if (IconCache.TryGetValue(k, out Texture2D cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(16, 16);

            switch (k)
            {
                case "blood":
                {
                    // Glossy 3-tone ruby blood droplet
                    Color cDark = PixelDraw.Hex("#881337");
                    Color cMid = PixelDraw.Hex("#e11d48");
                    Color cHi = PixelDraw.Hex("#fb7185");
                    PixelDraw.FillCircle(tex, 8f, 5.5f, 4.5f, cMid);
                    PixelDraw.FillRect(tex, 5, 8, 6, 2, cMid);
                    PixelDraw.FillRect(tex, 6, 10, 4, 2, cMid);
                    PixelDraw.FillRect(tex, 7, 12, 2, 2, cHi);
                    // Bottom shadow crescent
                    PixelDraw.FillRect(tex, 5, 2, 6, 2, cDark);
                    PixelDraw.FillRect(tex, 10, 4, 2, 3, cDark);
                    // Specular highlight
                    PixelDraw.FillRect(tex, 5, 5, 2, 3, cHi);
                    PixelDraw.SetPx(tex, 5, 7, Color.white);
                    PixelDraw.SetPx(tex, 6, 6, Color.white);
                    break;
                }
                case "heart":
                {
                    Color cDark = PixelDraw.Hex("#be123c");
                    Color cMid = PixelDraw.Hex("#f43f5e");
                    Color cHi = PixelDraw.Hex("#fda4af");
                    PixelDraw.FillRect(tex, 3, 9, 4, 4, cMid);
                    PixelDraw.FillRect(tex, 9, 9, 4, 4, cMid);
                    PixelDraw.FillRect(tex, 2, 7, 12, 4, cMid);
                    PixelDraw.FillRect(tex, 3, 5, 10, 2, cMid);
                    PixelDraw.FillRect(tex, 5, 3, 6, 2, cDark);
                    PixelDraw.FillRect(tex, 7, 2, 2, 1, cDark);
                    PixelDraw.FillRect(tex, 11, 6, 2, 3, cDark);
                    PixelDraw.FillRect(tex, 4, 10, 2, 2, cHi);
                    PixelDraw.SetPx(tex, 4, 11, Color.white);
                    break;
                }
                case "star":
                {
                    // Radiant gothic glamour star
                    Color cOuter = PixelDraw.Hex("#c026d3");
                    Color cMid = PixelDraw.Hex("#f0abfc");
                    Color cGold = PixelDraw.Hex("#fde047");
                    PixelDraw.FillRect(tex, 7, 1, 2, 14, cOuter);
                    PixelDraw.FillRect(tex, 1, 7, 14, 2, cOuter);
                    PixelDraw.FillRect(tex, 6, 3, 4, 10, cMid);
                    PixelDraw.FillRect(tex, 3, 6, 10, 4, cMid);
                    PixelDraw.FillRect(tex, 5, 5, 6, 6, cGold);
                    PixelDraw.FillRect(tex, 6, 6, 4, 4, Color.white);
                    // Corner sparkle dots
                    PixelDraw.SetPx(tex, 3, 12, cGold);
                    PixelDraw.SetPx(tex, 12, 3, cGold);
                    break;
                }
                case "rose":
                {
                    // Layered crimson rose + green stem & leaves
                    Color stem = PixelDraw.Hex("#15803d");
                    Color leaf = PixelDraw.Hex("#22c55e");
                    Color rDark = PixelDraw.Hex("#881337");
                    Color rMid = PixelDraw.Hex("#e11d48");
                    Color rHi = PixelDraw.Hex("#fda4af");
                    PixelDraw.FillRect(tex, 7, 1, 2, 6, stem);
                    PixelDraw.FillRect(tex, 4, 3, 3, 2, leaf);
                    PixelDraw.FillRect(tex, 9, 4, 3, 2, leaf);
                    PixelDraw.FillCircle(tex, 8f, 10f, 4.2f, rDark);
                    PixelDraw.FillRect(tex, 5, 8, 6, 5, rMid);
                    PixelDraw.FillRect(tex, 6, 10, 4, 3, rHi);
                    PixelDraw.FillRect(tex, 7, 10, 2, 2, rDark);
                    PixelDraw.SetPx(tex, 7, 11, Color.white);
                    break;
                }
                case "eye":
                {
                    // Hypnotic ruby vampire eye
                    Color sclera = PixelDraw.Hex("#f8fafc");
                    Color scleraShade = PixelDraw.Hex("#cbd5e1");
                    Color iris = PixelDraw.Hex("#e11d48");
                    Color irisHi = PixelDraw.Hex("#ff4d7d");
                    Color pupil = PixelDraw.Hex("#14071a");
                    PixelDraw.FillEllipse(tex, 8f, 8f, 6.2f, 3.8f, sclera);
                    PixelDraw.FillRect(tex, 3, 5, 10, 1, scleraShade);
                    PixelDraw.FillCircle(tex, 8f, 8f, 2.9f, iris);
                    PixelDraw.SetPx(tex, 7, 7, irisHi);
                    PixelDraw.SetPx(tex, 9, 7, irisHi);
                    PixelDraw.FillRect(tex, 7, 6, 2, 4, pupil); // vertical slit pupil
                    PixelDraw.SetPx(tex, 6, 9, Color.white);
                    break;
                }
                case "cape":
                {
                    // High-collared velvet cape with crimson lining & gold clasp
                    Color outer = PixelDraw.Hex("#3b0720");
                    Color outerHi = PixelDraw.Hex("#6b143b");
                    Color inner = PixelDraw.Hex("#e11d48");
                    Color innerDark = PixelDraw.Hex("#9f1239");
                    Color gold = PixelDraw.Hex("#facc15");
                    // High collar points
                    PixelDraw.FillRect(tex, 3, 10, 3, 4, outer);
                    PixelDraw.FillRect(tex, 10, 10, 3, 4, outer);
                    PixelDraw.FillRect(tex, 4, 10, 2, 3, inner);
                    PixelDraw.FillRect(tex, 10, 10, 2, 3, inner);
                    // Flowing mantle
                    PixelDraw.FillRect(tex, 3, 2, 10, 9, outer);
                    PixelDraw.FillRect(tex, 2, 2, 12, 5, outer);
                    PixelDraw.FillRect(tex, 5, 2, 6, 8, inner);
                    PixelDraw.FillRect(tex, 6, 2, 4, 6, innerDark);
                    PixelDraw.FillRect(tex, 3, 6, 1, 4, outerHi);
                    // Gold clasp
                    PixelDraw.FillRect(tex, 6, 10, 4, 2, gold);
                    PixelDraw.SetPx(tex, 7, 11, Color.white);
                    break;
                }
                case "wings":
                {
                    // Spread scalloped gothic bat wings
                    Color bone = PixelDraw.Hex("#2e061d");
                    Color mem = PixelDraw.Hex("#be123c");
                    Color memHi = PixelDraw.Hex("#fb7185");
                    // Left wing
                    PixelDraw.FillRect(tex, 1, 6, 6, 5, mem);
                    PixelDraw.FillRect(tex, 2, 10, 4, 2, memHi);
                    PixelDraw.DrawLine(tex, 1, 11, 7, 8, bone);
                    PixelDraw.SetPx(tex, 3, 6, Color.clear);
                    // Right wing
                    PixelDraw.FillRect(tex, 9, 6, 6, 5, mem);
                    PixelDraw.FillRect(tex, 10, 10, 4, 2, memHi);
                    PixelDraw.DrawLine(tex, 14, 11, 8, 8, bone);
                    PixelDraw.SetPx(tex, 12, 6, Color.clear);
                    // Center bridge
                    PixelDraw.FillRect(tex, 6, 6, 4, 4, bone);
                    PixelDraw.SetPx(tex, 7, 8, memHi);
                    PixelDraw.SetPx(tex, 8, 8, memHi);
                    break;
                }
                case "boots":
                {
                    // Midnight-violet shadow boot with silver buckle
                    Color dark = PixelDraw.Hex("#3b0764");
                    Color mid = PixelDraw.Hex("#7e22ce");
                    Color hi = PixelDraw.Hex("#c084fc");
                    Color sole = PixelDraw.Hex("#18181b");
                    Color buckle = PixelDraw.Hex("#e2e8f0");
                    PixelDraw.FillRect(tex, 4, 4, 5, 10, mid);
                    PixelDraw.FillRect(tex, 4, 4, 1, 10, dark);
                    PixelDraw.FillRect(tex, 6, 6, 2, 7, hi);
                    PixelDraw.FillRect(tex, 4, 3, 9, 3, mid);
                    PixelDraw.FillRect(tex, 10, 3, 3, 2, dark);
                    PixelDraw.FillRect(tex, 4, 2, 9, 1, sole);
                    PixelDraw.FillRect(tex, 5, 9, 4, 1, buckle);
                    PixelDraw.SetPx(tex, 7, 10, Color.white);
                    break;
                }
                case "hunter":
                {
                    // Wide-brim inquisitor hat & glowing cyan eyes
                    Color hatDark = PixelDraw.Hex("#1c1917");
                    Color hatMid = PixelDraw.Hex("#44403c");
                    Color band = PixelDraw.Hex("#dc2626");
                    Color face = PixelDraw.Hex("#334155");
                    Color eye = PixelDraw.Hex("#38bdf8");
                    PixelDraw.FillRect(tex, 4, 3, 8, 6, face);
                    PixelDraw.FillRect(tex, 5, 5, 2, 2, eye);
                    PixelDraw.FillRect(tex, 9, 5, 2, 2, eye);
                    PixelDraw.SetPx(tex, 5, 6, Color.white);
                    PixelDraw.SetPx(tex, 9, 6, Color.white);
                    // Brim & crown
                    PixelDraw.FillRect(tex, 1, 8, 14, 2, hatDark);
                    PixelDraw.FillRect(tex, 4, 10, 8, 4, hatMid);
                    PixelDraw.FillRect(tex, 4, 10, 8, 1, band);
                    PixelDraw.SetPx(tex, 7, 10, PixelDraw.Hex("#f8fafc"));
                    break;
                }
                case "wolf":
                {
                    // Fierce werewolf head with amber eyes & fangs
                    Color furDark = PixelDraw.Hex("#272733");
                    Color furMid = PixelDraw.Hex("#525469");
                    Color furHi = PixelDraw.Hex("#94a3b8");
                    Color ear = PixelDraw.Hex("#9f1239");
                    Color eye = PixelDraw.Hex("#fde047");
                    PixelDraw.FillRect(tex, 3, 3, 10, 8, furMid);
                    PixelDraw.FillRect(tex, 4, 2, 8, 3, furDark);
                    PixelDraw.FillRect(tex, 5, 8, 6, 2, furHi);
                    // Ears
                    PixelDraw.FillRect(tex, 3, 10, 3, 4, furDark);
                    PixelDraw.SetPx(tex, 4, 11, ear);
                    PixelDraw.FillRect(tex, 10, 10, 3, 4, furDark);
                    PixelDraw.SetPx(tex, 11, 11, ear);
                    // Eyes & fangs
                    PixelDraw.FillRect(tex, 5, 7, 2, 2, eye);
                    PixelDraw.FillRect(tex, 9, 7, 2, 2, eye);
                    PixelDraw.FillRect(tex, 6, 3, 4, 2, PixelDraw.Hex("#b91c1c"));
                    PixelDraw.SetPx(tex, 6, 4, Color.white);
                    PixelDraw.SetPx(tex, 9, 4, Color.white);
                    break;
                }
                case "dash":
                {
                    // Sweeping crimson-violet bat + speed trails
                    Color trail = PixelDraw.Hex("#a855f7");
                    Color trailHi = PixelDraw.Hex("#f43f5e");
                    Color batDark = PixelDraw.Hex("#2e0621");
                    Color batRed = PixelDraw.Hex("#e11d48");
                    // Speed lines on left
                    PixelDraw.FillRect(tex, 1, 10, 4, 1, trail);
                    PixelDraw.FillRect(tex, 1, 7, 5, 1, trailHi);
                    PixelDraw.FillRect(tex, 2, 4, 3, 1, trail);
                    // Bat silhouette sweeping right
                    PixelDraw.FillRect(tex, 7, 5, 5, 6, batDark);
                    PixelDraw.FillRect(tex, 5, 8, 4, 4, batRed);
                    PixelDraw.FillRect(tex, 11, 8, 4, 4, batRed);
                    PixelDraw.SetPx(tex, 8, 11, batDark);
                    PixelDraw.SetPx(tex, 10, 11, batDark);
                    PixelDraw.SetPx(tex, 9, 8, Color.white);
                    PixelDraw.SetPx(tex, 11, 8, Color.white);
                    break;
                }
                case "altar":
                {
                    // Obsidian gothic altar + glowing crimson sacrificial flame
                    Color stoneDark = PixelDraw.Hex("#27273a");
                    Color stoneMid = PixelDraw.Hex("#475569");
                    Color stoneHi = PixelDraw.Hex("#94a3b8");
                    Color flameOuter = PixelDraw.Hex("#e11d48");
                    Color flameCore = PixelDraw.Hex("#fde047");
                    // Stone pedestal
                    PixelDraw.FillRect(tex, 2, 2, 12, 2, stoneDark);
                    PixelDraw.FillRect(tex, 4, 4, 8, 4, stoneMid);
                    PixelDraw.FillRect(tex, 3, 7, 10, 2, stoneHi);
                    PixelDraw.FillRect(tex, 7, 5, 2, 2, flameOuter); // rune
                    // Sacrificial flame
                    PixelDraw.FillRect(tex, 5, 9, 6, 3, flameOuter);
                    PixelDraw.FillRect(tex, 6, 12, 4, 2, flameOuter);
                    PixelDraw.FillRect(tex, 6, 9, 4, 3, flameCore);
                    PixelDraw.SetPx(tex, 7, 10, Color.white);
                    PixelDraw.SetPx(tex, 8, 10, Color.white);
                    break;
                }
                case "moon":
                {
                    // Luminous crimson Blood Moon orb with crater shading
                    Color mDark = PixelDraw.Hex("#881337");
                    Color mMid = PixelDraw.Hex("#e11d48");
                    Color mHi = PixelDraw.Hex("#fda4af");
                    PixelDraw.FillCircle(tex, 8f, 8f, 5.5f, mMid);
                    PixelDraw.FillCircle(tex, 9.5f, 6.5f, 3.2f, mDark);
                    PixelDraw.FillCircle(tex, 6.2f, 9.8f, 2.2f, mHi);
                    PixelDraw.SetPx(tex, 6, 10, Color.white);
                    // Subtle craters & glints
                    PixelDraw.SetPx(tex, 10, 9, mDark);
                    PixelDraw.SetPx(tex, 7, 5, mDark);
                    PixelDraw.SetPx(tex, 2, 13, PixelDraw.Hex("#fef08a"));
                    PixelDraw.SetPx(tex, 13, 3, PixelDraw.Hex("#fef08a"));
                    break;
                }
                case "stat_aura":
                {
                    // Concentric violet-magenta aura rings with radiant core
                    Color outer = PixelDraw.Hex("#9333ea");
                    Color mid = PixelDraw.Hex("#d946ef");
                    Color hi = PixelDraw.Hex("#f5d0fe");
                    for (int y = 1; y <= 14; y++)
                    {
                        for (int x = 1; x <= 14; x++)
                        {
                            float dx = x - 7.5f;
                            float dy = y - 7.5f;
                            float d = Mathf.Sqrt(dx * dx + dy * dy);
                            if (d >= 5.2f && d <= 6.3f)
                                PixelDraw.SetPx(tex, x, y, outer);
                            else if (d >= 3.0f && d <= 4.1f)
                                PixelDraw.SetPx(tex, x, y, mid);
                            else if (d <= 1.9f)
                                PixelDraw.SetPx(tex, x, y, hi);
                        }
                    }
                    PixelDraw.FillRect(tex, 7, 7, 2, 2, Color.white);
                    // Outer cardinal pulse sparks
                    PixelDraw.SetPx(tex, 7, 14, hi);
                    PixelDraw.SetPx(tex, 8, 14, hi);
                    PixelDraw.SetPx(tex, 7, 1, hi);
                    PixelDraw.SetPx(tex, 8, 1, hi);
                    break;
                }
                case "stat_speed":
                {
                    // Electric-cyan lightning bolt + wind speed trails
                    Color dark = PixelDraw.Hex("#0284c7");
                    Color mid = PixelDraw.Hex("#38bdf8");
                    Color hi = PixelDraw.Hex("#5eead4");
                    // Wind lines on left
                    PixelDraw.FillRect(tex, 1, 11, 4, 1, dark);
                    PixelDraw.FillRect(tex, 1, 8, 3, 1, mid);
                    PixelDraw.FillRect(tex, 2, 5, 3, 1, dark);
                    // Crisp diagonal speed bolt
                    PixelDraw.FillRect(tex, 8, 12, 4, 2, hi);
                    PixelDraw.FillRect(tex, 7, 10, 4, 2, mid);
                    PixelDraw.FillRect(tex, 5, 8, 8, 2, hi);
                    PixelDraw.FillRect(tex, 8, 6, 4, 2, mid);
                    PixelDraw.FillRect(tex, 7, 4, 4, 2, dark);
                    PixelDraw.FillRect(tex, 6, 2, 3, 2, hi);
                    PixelDraw.SetPx(tex, 9, 12, Color.white);
                    PixelDraw.SetPx(tex, 7, 9, Color.white);
                    break;
                }
                case "stat_combo":
                {
                    // Rising amber-gold multiplier chevrons & spark burst
                    Color dark = PixelDraw.Hex("#b45309");
                    Color mid = PixelDraw.Hex("#f59e0b");
                    Color hi = PixelDraw.Hex("#fde047");
                    // Lower chevron
                    PixelDraw.DrawLine(tex, 3, 4, 8, 8, dark);
                    PixelDraw.DrawLine(tex, 12, 4, 8, 8, dark);
                    PixelDraw.DrawLine(tex, 3, 5, 8, 9, mid);
                    PixelDraw.DrawLine(tex, 12, 5, 8, 9, mid);
                    // Upper bright chevron
                    PixelDraw.DrawLine(tex, 3, 8, 8, 12, mid);
                    PixelDraw.DrawLine(tex, 12, 8, 8, 12, mid);
                    PixelDraw.DrawLine(tex, 4, 9, 8, 13, hi);
                    PixelDraw.DrawLine(tex, 11, 9, 8, 13, hi);
                    PixelDraw.FillRect(tex, 7, 12, 2, 2, Color.white);
                    // Side sparks
                    PixelDraw.SetPx(tex, 2, 12, hi);
                    PixelDraw.SetPx(tex, 13, 12, hi);
                    break;
                }
                case "stat_tithe":
                {
                    // Passive blood/s: ruby drop + golden pulse sparkles
                    Color cDark = PixelDraw.Hex("#881337");
                    Color cMid = PixelDraw.Hex("#e11d48");
                    Color cHi = PixelDraw.Hex("#fb7185");
                    Color gold = PixelDraw.Hex("#fbbf24");
                    PixelDraw.FillCircle(tex, 6.5f, 5.5f, 3.8f, cMid);
                    PixelDraw.FillRect(tex, 4, 8, 5, 2, cMid);
                    PixelDraw.FillRect(tex, 5, 10, 3, 2, cHi);
                    PixelDraw.FillRect(tex, 6, 12, 1, 2, cHi);
                    PixelDraw.FillRect(tex, 4, 2, 5, 2, cDark);
                    PixelDraw.SetPx(tex, 5, 7, Color.white);
                    // Golden passive tick / plus on right
                    PixelDraw.FillRect(tex, 11, 8, 4, 2, gold);
                    PixelDraw.FillRect(tex, 12, 7, 2, 4, gold);
                    PixelDraw.SetPx(tex, 12, 9, Color.white);
                    PixelDraw.SetPx(tex, 12, 4, gold);
                    break;
                }
                case "stat_charm_speed":
                {
                    // Rapid pink-magenta charm wave / sparkle heart-burst
                    Color dark = PixelDraw.Hex("#be185d");
                    Color mid = PixelDraw.Hex("#f472b6");
                    Color hi = PixelDraw.Hex("#fbcfe8");
                    // Central pulsing diamond-heart
                    PixelDraw.FillRect(tex, 5, 5, 6, 6, mid);
                    PixelDraw.FillRect(tex, 6, 4, 4, 8, mid);
                    PixelDraw.FillRect(tex, 4, 6, 8, 4, dark);
                    PixelDraw.FillRect(tex, 6, 6, 4, 4, hi);
                    PixelDraw.FillRect(tex, 7, 7, 2, 2, Color.white);
                    // Twin speed arcs
                    PixelDraw.DrawLine(tex, 2, 11, 4, 13, hi);
                    PixelDraw.DrawLine(tex, 11, 13, 13, 11, hi);
                    PixelDraw.DrawLine(tex, 2, 4, 4, 2, mid);
                    PixelDraw.DrawLine(tex, 11, 2, 13, 4, mid);
                    break;
                }
                case "pact":
                {
                    // Crimson wax-sealed blood pact scroll
                    Color paperDark = PixelDraw.Hex("#78350f");
                    Color paperMid = PixelDraw.Hex("#d6c3a5");
                    Color paperHi = PixelDraw.Hex("#f5ebd6");
                    Color sealDark = PixelDraw.Hex("#881337");
                    Color sealMid = PixelDraw.Hex("#e11d48");
                    Color sealHi = PixelDraw.Hex("#fda4af");
                    PixelDraw.FillRect(tex, 3, 2, 10, 12, paperMid);
                    PixelDraw.FillRect(tex, 4, 3, 8, 10, paperHi);
                    PixelDraw.FillRect(tex, 2, 12, 12, 2, paperDark);
                    PixelDraw.FillRect(tex, 2, 2, 12, 2, paperDark);
                    // Ink lines
                    PixelDraw.FillRect(tex, 5, 10, 6, 1, paperDark);
                    PixelDraw.FillRect(tex, 5, 8, 5, 1, paperDark);
                    // Blood wax seal
                    PixelDraw.FillCircle(tex, 9f, 5.5f, 2.6f, sealMid);
                    PixelDraw.SetPx(tex, 8, 6, sealHi);
                    PixelDraw.SetPx(tex, 10, 4, sealDark);
                    break;
                }
                case "sun":
                {
                    // Blazing solar spotlight hazard emblem
                    Color sunDark = PixelDraw.Hex("#d97706");
                    Color sunMid = PixelDraw.Hex("#facc15");
                    Color sunHi = PixelDraw.Hex("#fef9c3");
                    PixelDraw.FillRect(tex, 7, 1, 2, 14, sunDark);
                    PixelDraw.FillRect(tex, 1, 7, 14, 2, sunDark);
                    PixelDraw.DrawLine(tex, 3, 3, 12, 12, sunMid);
                    PixelDraw.DrawLine(tex, 3, 12, 12, 3, sunMid);
                    PixelDraw.FillCircle(tex, 8f, 8f, 3.6f, sunMid);
                    PixelDraw.FillCircle(tex, 8f, 8f, 2.2f, sunHi);
                    PixelDraw.FillRect(tex, 7, 7, 2, 2, Color.white);
                    break;
                }
                default:
                {
                    // Faceted crimson gothic gem
                    Color gDark = PixelDraw.Hex("#881337");
                    Color gMid = PixelDraw.Hex("#e11d48");
                    Color gHi = PixelDraw.Hex("#fda4af");
                    for (int dy = -5; dy <= 5; dy++)
                    {
                        int half = 5 - Mathf.Abs(dy);
                        PixelDraw.FillRect(tex, 8 - half, 8 + dy, half * 2 + 1, 1, dy < 0 ? gDark : gMid);
                    }
                    PixelDraw.FillRect(tex, 6, 9, 3, 2, gHi);
                    PixelDraw.SetPx(tex, 7, 10, Color.white);
                    break;
                }
            }

            PixelDraw.AddPixelOutline(tex, OutlineCol, 0);
            tex.Apply(false, false);
            IconCache[k] = tex;
            return tex;
        }
    }
}
