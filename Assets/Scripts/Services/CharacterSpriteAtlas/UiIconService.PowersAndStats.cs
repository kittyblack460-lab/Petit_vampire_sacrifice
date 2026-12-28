using UnityEngine;
using static CrimsonCampus.CharacterSpriteCommon;

namespace CrimsonCampus
{
    internal static partial class UiIconService
    {
        private static bool TryDrawPowerAndStatIcon(string k, Texture2D tex)
        {
            switch (k)
            {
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
                    return true;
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
                    return true;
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
                    return true;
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
                    return true;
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
                    return true;
                }
                case "double_dash":
                {
                    // Twin layered violet/gold bat silhouettes gliding diagonally with speed lines
                    Color vDark = PixelDraw.Hex("#4c1d95");
                    Color vMid = PixelDraw.Hex("#9333ea");
                    Color vHi = PixelDraw.Hex("#d8b4fe");
                    Color gDark = PixelDraw.Hex("#b45309");
                    Color gMid = PixelDraw.Hex("#f59e0b");
                    Color gHi = PixelDraw.Hex("#fef08a");

                    // Diagonal speed trails (bottom-left)
                    PixelDraw.DrawLine(tex, 1, 7, 4, 10, vHi);
                    PixelDraw.DrawLine(tex, 1, 3, 5, 7, vMid);
                    PixelDraw.DrawLine(tex, 4, 1, 8, 5, gMid);

                    // Trailing violet shadow bat (lower-left)
                    PixelDraw.FillRect(tex, 5, 5, 3, 3, vDark);
                    PixelDraw.FillRect(tex, 2, 6, 4, 3, vMid);
                    PixelDraw.FillRect(tex, 6, 3, 4, 3, vMid);
                    PixelDraw.SetPx(tex, 3, 8, vHi);
                    PixelDraw.SetPx(tex, 8, 4, vHi);
                    PixelDraw.SetPx(tex, 6, 7, vHi);

                    // Leading golden bat gliding diagonally up-right
                    PixelDraw.FillRect(tex, 9, 9, 4, 3, gDark);
                    PixelDraw.FillRect(tex, 6, 10, 4, 4, gMid);
                    PixelDraw.FillRect(tex, 11, 7, 4, 4, gMid);
                    PixelDraw.FillRect(tex, 7, 12, 2, 2, gHi);
                    PixelDraw.FillRect(tex, 12, 8, 2, 2, gHi);
                    PixelDraw.SetPx(tex, 10, 12, gDark);
                    PixelDraw.SetPx(tex, 12, 12, gDark);
                    PixelDraw.SetPx(tex, 10, 10, Color.white);
                    PixelDraw.SetPx(tex, 12, 10, Color.white);
                    return true;
                }
                case "charm_plus":
                {
                    // Radiant ruby hypnotic eye with double magenta pulse arcs
                    Color arcOuter = PixelDraw.Hex("#c026d3");
                    Color arcInner = PixelDraw.Hex("#f472b6");
                    Color arcHi = PixelDraw.Hex("#fbcfe8");
                    Color sclera = PixelDraw.Hex("#fff1f2");
                    Color scleraShade = PixelDraw.Hex("#fecdd3");
                    Color iris = PixelDraw.Hex("#e11d48");
                    Color irisHi = PixelDraw.Hex("#ff4d7d");
                    Color pupil = PixelDraw.Hex("#14071a");

                    // Outer magenta pulse arcs (top & bottom)
                    PixelDraw.FillRect(tex, 5, 14, 6, 1, arcOuter);
                    PixelDraw.SetPx(tex, 3, 13, arcOuter);
                    PixelDraw.SetPx(tex, 4, 13, arcOuter);
                    PixelDraw.SetPx(tex, 11, 13, arcOuter);
                    PixelDraw.SetPx(tex, 12, 13, arcOuter);

                    PixelDraw.FillRect(tex, 5, 1, 6, 1, arcOuter);
                    PixelDraw.SetPx(tex, 3, 2, arcOuter);
                    PixelDraw.SetPx(tex, 4, 2, arcOuter);
                    PixelDraw.SetPx(tex, 11, 2, arcOuter);
                    PixelDraw.SetPx(tex, 12, 2, arcOuter);

                    // Inner pink pulse arcs
                    PixelDraw.FillRect(tex, 5, 12, 6, 1, arcInner);
                    PixelDraw.SetPx(tex, 7, 12, arcHi);
                    PixelDraw.SetPx(tex, 8, 12, arcHi);
                    PixelDraw.FillRect(tex, 5, 3, 6, 1, arcInner);
                    PixelDraw.SetPx(tex, 7, 3, arcHi);
                    PixelDraw.SetPx(tex, 8, 3, arcHi);

                    // Corner pulse sparkles
                    PixelDraw.SetPx(tex, 1, 11, arcHi);
                    PixelDraw.SetPx(tex, 14, 11, arcHi);
                    PixelDraw.SetPx(tex, 1, 4, arcInner);
                    PixelDraw.SetPx(tex, 14, 4, arcInner);

                    // Central hypnotic ruby eye
                    PixelDraw.FillEllipse(tex, 8f, 8f, 5.6f, 2.9f, sclera);
                    PixelDraw.FillRect(tex, 4, 6, 8, 1, scleraShade);
                    PixelDraw.FillCircle(tex, 8f, 8f, 2.5f, iris);
                    PixelDraw.SetPx(tex, 6, 8, irisHi);
                    PixelDraw.SetPx(tex, 9, 8, irisHi);
                    PixelDraw.FillRect(tex, 7, 6, 2, 4, pupil);
                    PixelDraw.SetPx(tex, 6, 9, Color.white);
                    PixelDraw.SetPx(tex, 9, 7, arcHi);
                    return true;
                }
                case "super_invis":
                {
                    // Ghostly cyan-indigo hooded phantom silhouette fading into wisps at the bottom
                    Color cloakDeep = PixelDraw.Hex("#1e1b4b");
                    Color cloakMid = PixelDraw.Hex("#4338ca");
                    Color cloakHi = PixelDraw.Hex("#6366f1");
                    Color cyanRim = PixelDraw.Hex("#67e8f9");
                    Color cyanSoft = PixelDraw.Hex("#a5f3fc");
                    Color faceVoid = PixelDraw.Hex("#09061a");

                    // Hooded upper silhouette
                    PixelDraw.FillRect(tex, 6, 13, 4, 2, cloakMid);
                    PixelDraw.FillRect(tex, 4, 9, 8, 4, cloakMid);
                    PixelDraw.FillRect(tex, 3, 6, 10, 4, cloakDeep);
                    PixelDraw.FillRect(tex, 4, 5, 8, 2, cloakMid);

                    // Spectral cyan hood edge & shoulder rim glow
                    PixelDraw.FillRect(tex, 7, 14, 2, 1, cyanSoft);
                    PixelDraw.SetPx(tex, 5, 13, cyanRim);
                    PixelDraw.SetPx(tex, 10, 13, cyanRim);
                    PixelDraw.FillRect(tex, 4, 10, 1, 3, cyanRim);
                    PixelDraw.FillRect(tex, 11, 10, 1, 3, cyanRim);
                    PixelDraw.FillRect(tex, 3, 7, 1, 3, cloakHi);
                    PixelDraw.FillRect(tex, 12, 7, 1, 3, cloakHi);

                    // Shadowy void beneath hood + blazing spectral eyes
                    PixelDraw.FillRect(tex, 5, 8, 6, 4, faceVoid);
                    PixelDraw.SetPx(tex, 6, 9, cyanRim);
                    PixelDraw.SetPx(tex, 9, 9, cyanRim);
                    PixelDraw.SetPx(tex, 6, 10, Color.white);
                    PixelDraw.SetPx(tex, 9, 10, Color.white);

                    // Fading spectral wisps at bottom
                    PixelDraw.FillRect(tex, 3, 3, 2, 3, cloakHi);
                    PixelDraw.SetPx(tex, 3, 2, cyanRim);
                    PixelDraw.FillRect(tex, 7, 2, 2, 4, cyanRim);
                    PixelDraw.SetPx(tex, 8, 1, cyanSoft);
                    PixelDraw.FillRect(tex, 11, 3, 2, 3, cloakHi);
                    PixelDraw.SetPx(tex, 12, 2, cyanRim);
                    PixelDraw.SetPx(tex, 5, 2, cloakHi);
                    PixelDraw.SetPx(tex, 10, 1, cyanRim);
                    return true;
                }
                case "super_slowmo":
                {
                    // Glowing cyan/violet chrono hourglass with crescent time-warp arcs
                    Color frameDark = PixelDraw.Hex("#5b21b6");
                    Color frameMid = PixelDraw.Hex("#8b5cf6");
                    Color frameHi = PixelDraw.Hex("#ddd6fe");
                    Color arcViolet = PixelDraw.Hex("#a855f7");
                    Color sandDark = PixelDraw.Hex("#0284c7");
                    Color sandMid = PixelDraw.Hex("#38bdf8");
                    Color sandHi = PixelDraw.Hex("#a5f3fc");

                    // Ornate top & bottom frame caps
                    PixelDraw.FillRect(tex, 4, 13, 8, 2, frameDark);
                    PixelDraw.FillRect(tex, 5, 14, 6, 1, frameHi);
                    PixelDraw.FillRect(tex, 4, 1, 8, 2, frameDark);
                    PixelDraw.FillRect(tex, 5, 2, 6, 1, frameHi);

                    // Hourglass bulbs & glowing cyan chrono sand
                    PixelDraw.FillRect(tex, 5, 11, 6, 2, sandDark);
                    PixelDraw.FillRect(tex, 6, 9, 4, 2, sandMid);
                    PixelDraw.FillRect(tex, 6, 10, 4, 2, sandHi);
                    PixelDraw.FillRect(tex, 7, 7, 2, 2, Color.white); // chrono pinch core
                    PixelDraw.FillRect(tex, 7, 5, 2, 2, sandHi);
                    PixelDraw.FillRect(tex, 6, 4, 4, 2, sandDark);
                    PixelDraw.FillRect(tex, 5, 3, 6, 2, sandMid);
                    PixelDraw.FillRect(tex, 6, 3, 4, 1, sandHi);
                    PixelDraw.SetPx(tex, 7, 4, Color.white);
                    PixelDraw.SetPx(tex, 8, 4, Color.white);

                    // Left crescent time-warp arc
                    PixelDraw.SetPx(tex, 3, 12, arcViolet);
                    PixelDraw.SetPx(tex, 2, 11, arcViolet);
                    PixelDraw.FillRect(tex, 1, 6, 1, 4, arcViolet);
                    PixelDraw.SetPx(tex, 2, 4, arcViolet);
                    PixelDraw.SetPx(tex, 3, 3, arcViolet);
                    PixelDraw.SetPx(tex, 2, 10, sandMid);
                    PixelDraw.FillRect(tex, 2, 7, 1, 2, sandHi);
                    PixelDraw.SetPx(tex, 2, 5, sandMid);

                    // Right crescent time-warp arc
                    PixelDraw.SetPx(tex, 12, 12, arcViolet);
                    PixelDraw.SetPx(tex, 13, 11, arcViolet);
                    PixelDraw.FillRect(tex, 14, 6, 1, 4, arcViolet);
                    PixelDraw.SetPx(tex, 13, 4, arcViolet);
                    PixelDraw.SetPx(tex, 12, 3, arcViolet);
                    PixelDraw.SetPx(tex, 13, 10, sandMid);
                    PixelDraw.FillRect(tex, 13, 7, 1, 2, sandHi);
                    PixelDraw.SetPx(tex, 13, 5, sandMid);

                    // Frame corner jewels
                    PixelDraw.SetPx(tex, 4, 13, frameMid);
                    PixelDraw.SetPx(tex, 11, 13, frameMid);
                    PixelDraw.SetPx(tex, 4, 2, frameMid);
                    PixelDraw.SetPx(tex, 11, 2, frameMid);
                    return true;
                }
                case "super_freeze":
                {
                    // Gothic ice crystal / snowflake in glacier blues with dazzling white core
                    Color deep = PixelDraw.Hex("#0284c7");
                    Color mid = PixelDraw.Hex("#38bdf8");
                    Color hi = PixelDraw.Hex("#bae6fd");
                    Color dark = PixelDraw.Hex("#0c4a6e");

                    // Subtle dark backing diamond for contrast on any HUD surface
                    PixelDraw.FillRect(tex, 5, 5, 6, 6, dark);

                    // Diagonal 45-degree crystal rays
                    PixelDraw.DrawLine(tex, 3, 3, 12, 12, deep);
                    PixelDraw.DrawLine(tex, 3, 12, 12, 3, deep);
                    PixelDraw.SetPx(tex, 4, 4, mid);
                    PixelDraw.SetPx(tex, 11, 11, mid);
                    PixelDraw.SetPx(tex, 4, 11, mid);
                    PixelDraw.SetPx(tex, 11, 4, mid);
                    PixelDraw.SetPx(tex, 3, 3, hi);
                    PixelDraw.SetPx(tex, 12, 12, hi);
                    PixelDraw.SetPx(tex, 3, 12, hi);
                    PixelDraw.SetPx(tex, 12, 3, hi);

                    // Vertical crystal axis (x = 7..8, y = 1..14)
                    PixelDraw.FillRect(tex, 7, 1, 2, 14, mid);
                    PixelDraw.SetPx(tex, 7, 14, hi);
                    PixelDraw.SetPx(tex, 8, 14, hi);
                    PixelDraw.SetPx(tex, 7, 1, hi);
                    PixelDraw.SetPx(tex, 8, 1, hi);
                    PixelDraw.SetPx(tex, 7, 13, Color.white);
                    PixelDraw.SetPx(tex, 8, 2, Color.white);

                    // Horizontal crystal axis (y = 7..8, x = 1..14)
                    PixelDraw.FillRect(tex, 1, 7, 14, 2, mid);
                    PixelDraw.SetPx(tex, 1, 7, hi);
                    PixelDraw.SetPx(tex, 1, 8, hi);
                    PixelDraw.SetPx(tex, 14, 7, hi);
                    PixelDraw.SetPx(tex, 14, 8, hi);
                    PixelDraw.SetPx(tex, 2, 8, Color.white);
                    PixelDraw.SetPx(tex, 13, 7, Color.white);

                    // Gothic crystal barbs on all 4 cardinal arms
                    // Top barbs
                    PixelDraw.SetPx(tex, 6, 11, hi);
                    PixelDraw.SetPx(tex, 5, 12, mid);
                    PixelDraw.SetPx(tex, 5, 13, deep);
                    PixelDraw.SetPx(tex, 9, 11, hi);
                    PixelDraw.SetPx(tex, 10, 12, mid);
                    PixelDraw.SetPx(tex, 10, 13, deep);
                    // Bottom barbs
                    PixelDraw.SetPx(tex, 6, 4, hi);
                    PixelDraw.SetPx(tex, 5, 3, mid);
                    PixelDraw.SetPx(tex, 5, 2, deep);
                    PixelDraw.SetPx(tex, 9, 4, hi);
                    PixelDraw.SetPx(tex, 10, 3, mid);
                    PixelDraw.SetPx(tex, 10, 2, deep);
                    // Left barbs
                    PixelDraw.SetPx(tex, 4, 9, hi);
                    PixelDraw.SetPx(tex, 3, 10, mid);
                    PixelDraw.SetPx(tex, 2, 10, deep);
                    PixelDraw.SetPx(tex, 4, 6, hi);
                    PixelDraw.SetPx(tex, 3, 5, mid);
                    PixelDraw.SetPx(tex, 2, 5, deep);
                    // Right barbs
                    PixelDraw.SetPx(tex, 11, 9, hi);
                    PixelDraw.SetPx(tex, 12, 10, mid);
                    PixelDraw.SetPx(tex, 13, 10, deep);
                    PixelDraw.SetPx(tex, 11, 6, hi);
                    PixelDraw.SetPx(tex, 12, 5, mid);
                    PixelDraw.SetPx(tex, 13, 5, deep);

                    // Faceted inner frost diamond & radiant white core
                    PixelDraw.FillRect(tex, 6, 6, 4, 4, hi);
                    PixelDraw.SetPx(tex, 6, 6, deep);
                    PixelDraw.SetPx(tex, 9, 6, deep);
                    PixelDraw.SetPx(tex, 6, 9, mid);
                    PixelDraw.SetPx(tex, 9, 9, mid);
                    PixelDraw.FillRect(tex, 7, 7, 2, 2, Color.white);
                    return true;
                }
                case "super_cd":
                {
                    // Crimson & rose-gold gothic hourglass (Sablier Ecarlate relic)
                    Color frameDark = PixelDraw.Hex("#881337");
                    Color roseGold = PixelDraw.Hex("#fb7185");
                    Color goldMid = PixelDraw.Hex("#f59e0b");
                    Color goldHi = PixelDraw.Hex("#fef08a");
                    Color glassRim = PixelDraw.Hex("#fda4af");
                    Color sandDark = PixelDraw.Hex("#9f1239");
                    Color sandMid = PixelDraw.Hex("#e11d48");
                    Color sandBright = PixelDraw.Hex("#ff2a55");
                    Color sandHi = PixelDraw.Hex("#ffe4e6");

                    // Ornate top & bottom rose-gold caps
                    PixelDraw.FillRect(tex, 3, 13, 10, 2, frameDark);
                    PixelDraw.FillRect(tex, 4, 14, 8, 1, goldMid);
                    PixelDraw.FillRect(tex, 5, 14, 6, 1, goldHi);
                    PixelDraw.FillRect(tex, 4, 13, 8, 1, roseGold);

                    PixelDraw.FillRect(tex, 3, 1, 10, 2, frameDark);
                    PixelDraw.FillRect(tex, 4, 2, 8, 1, roseGold);
                    PixelDraw.FillRect(tex, 4, 1, 8, 1, goldMid);
                    PixelDraw.FillRect(tex, 5, 1, 6, 1, goldHi);

                    // Twin slender rose-gold reliquary side pillars
                    PixelDraw.FillRect(tex, 3, 3, 1, 10, frameDark);
                    PixelDraw.FillRect(tex, 12, 3, 1, 10, frameDark);
                    PixelDraw.FillRect(tex, 3, 5, 1, 6, goldMid);
                    PixelDraw.FillRect(tex, 12, 5, 1, 6, goldMid);
                    PixelDraw.SetPx(tex, 3, 8, goldHi);
                    PixelDraw.SetPx(tex, 12, 8, goldHi);

                    // Upper glass chamber & crimson sand
                    PixelDraw.FillRect(tex, 5, 10, 6, 3, sandDark);
                    PixelDraw.FillRect(tex, 5, 11, 1, 2, glassRim);
                    PixelDraw.FillRect(tex, 10, 11, 1, 2, glassRim);
                    PixelDraw.FillRect(tex, 6, 10, 4, 2, sandMid);
                    PixelDraw.FillRect(tex, 6, 9, 4, 1, sandBright);
                    PixelDraw.SetPx(tex, 6, 11, sandHi);
                    PixelDraw.SetPx(tex, 7, 10, sandBright);

                    // Pinch waist & luminous scarlet sand stream
                    PixelDraw.FillRect(tex, 7, 7, 2, 2, sandBright);
                    PixelDraw.SetPx(tex, 7, 8, Color.white);
                    PixelDraw.SetPx(tex, 8, 7, sandHi);
                    PixelDraw.SetPx(tex, 7, 6, sandBright);
                    PixelDraw.SetPx(tex, 8, 6, sandMid);

                    // Lower glass chamber & rich crimson sand mound
                    PixelDraw.FillRect(tex, 5, 3, 6, 3, sandDark);
                    PixelDraw.FillRect(tex, 5, 4, 1, 2, glassRim);
                    PixelDraw.FillRect(tex, 10, 4, 1, 2, glassRim);
                    PixelDraw.FillRect(tex, 6, 3, 4, 2, sandMid);
                    PixelDraw.FillRect(tex, 7, 4, 2, 2, sandBright);
                    PixelDraw.SetPx(tex, 7, 4, sandHi);
                    PixelDraw.SetPx(tex, 8, 3, sandBright);
                    PixelDraw.SetPx(tex, 6, 3, Color.white);

                    // Corner ruby studs & glints
                    PixelDraw.SetPx(tex, 3, 14, sandBright);
                    PixelDraw.SetPx(tex, 12, 14, sandBright);
                    PixelDraw.SetPx(tex, 3, 1, sandBright);
                    PixelDraw.SetPx(tex, 12, 1, sandBright);
                    PixelDraw.SetPx(tex, 14, 12, goldHi);
                    PixelDraw.SetPx(tex, 1, 4, roseGold);
                    return true;
                }
                case "super_bloodform":
                {
                    // Fierce monstrous crimson horned demon skull with blazing eyes and blood fangs
                    Color hornDark = PixelDraw.Hex("#260512");
                    Color skullDark = PixelDraw.Hex("#5e081f");
                    Color skullMid = PixelDraw.Hex("#b91232");
                    Color skullHi = PixelDraw.Hex("#f43f5e");
                    Color skullSpec = PixelDraw.Hex("#fda4af");
                    Color eyeGlow = PixelDraw.Hex("#ff1e42");
                    Color mawDark = PixelDraw.Hex("#1a030c");

                    // Sweeping curved demon horns
                    PixelDraw.DrawLine(tex, 5, 11, 2, 13, hornDark, 2);
                    PixelDraw.SetPx(tex, 3, 14, skullHi);
                    PixelDraw.SetPx(tex, 2, 14, skullSpec);

                    PixelDraw.DrawLine(tex, 10, 11, 13, 13, hornDark, 2);
                    PixelDraw.SetPx(tex, 12, 14, skullHi);
                    PixelDraw.SetPx(tex, 13, 14, skullSpec);

                    // Crimson horned skull & cheekbones
                    PixelDraw.FillRect(tex, 4, 6, 8, 6, skullMid);
                    PixelDraw.FillRect(tex, 3, 6, 10, 4, skullDark);
                    PixelDraw.FillRect(tex, 4, 7, 8, 4, skullMid);
                    PixelDraw.FillRect(tex, 5, 10, 6, 2, skullHi);
                    PixelDraw.FillRect(tex, 6, 11, 4, 1, skullSpec);
                    PixelDraw.FillRect(tex, 4, 3, 8, 3, skullDark);

                    // Furrowed brow & blazing scarlet-white eyes
                    PixelDraw.FillRect(tex, 4, 9, 3, 1, mawDark);
                    PixelDraw.FillRect(tex, 9, 9, 3, 1, mawDark);
                    PixelDraw.FillRect(tex, 4, 7, 3, 2, eyeGlow);
                    PixelDraw.FillRect(tex, 9, 7, 3, 2, eyeGlow);
                    PixelDraw.SetPx(tex, 5, 8, Color.white);
                    PixelDraw.SetPx(tex, 6, 7, Color.white);
                    PixelDraw.SetPx(tex, 10, 8, Color.white);
                    PixelDraw.SetPx(tex, 9, 7, Color.white);

                    // Snarling dark maw + long blood-dripping ivory fangs
                    PixelDraw.FillRect(tex, 5, 3, 6, 2, mawDark);
                    PixelDraw.FillRect(tex, 5, 2, 1, 3, Color.white);
                    PixelDraw.FillRect(tex, 10, 2, 1, 3, Color.white);
                    PixelDraw.SetPx(tex, 7, 4, skullSpec);
                    PixelDraw.SetPx(tex, 8, 4, skullSpec);
                    PixelDraw.SetPx(tex, 5, 1, eyeGlow);
                    PixelDraw.SetPx(tex, 10, 1, eyeGlow);
                    return true;
                }
                case "stat_spawn":
                {
                    // 8-bit student girl silhouette + golden spawn '+' spark
                    Color hairDark = PixelDraw.Hex("#7c1d4b");
                    Color hairMid = PixelDraw.Hex("#db2777");
                    Color hairHi = PixelDraw.Hex("#f9a8d4");
                    Color skin = PixelDraw.Hex("#fde2d2");
                    Color dressDark = PixelDraw.Hex("#9f1239");
                    Color dressMid = PixelDraw.Hex("#fb7185");
                    Color gold = PixelDraw.Hex("#fde047");

                    // Hair crown & pigtails
                    PixelDraw.FillRect(tex, 4, 11, 5, 3, hairMid);
                    PixelDraw.FillRect(tex, 3, 9, 2, 3, hairDark);
                    PixelDraw.FillRect(tex, 8, 9, 2, 3, hairDark);
                    PixelDraw.SetPx(tex, 5, 13, hairHi);
                    PixelDraw.SetPx(tex, 6, 13, hairHi);

                    // Cute 8-bit face
                    PixelDraw.FillRect(tex, 5, 8, 3, 3, skin);
                    PixelDraw.SetPx(tex, 5, 9, hairDark);
                    PixelDraw.SetPx(tex, 7, 9, hairDark);

                    // Campus pleated skirt / dress
                    PixelDraw.FillRect(tex, 4, 4, 5, 4, dressMid);
                    PixelDraw.FillRect(tex, 3, 2, 7, 3, dressDark);
                    PixelDraw.FillRect(tex, 5, 4, 3, 3, dressMid);
                    PixelDraw.SetPx(tex, 6, 6, hairHi);

                    // Golden spawn '+' burst on upper-right
                    PixelDraw.FillRect(tex, 11, 10, 4, 2, gold);
                    PixelDraw.FillRect(tex, 12, 9, 2, 4, gold);
                    PixelDraw.SetPx(tex, 12, 11, Color.white);
                    PixelDraw.SetPx(tex, 12, 5, hairHi);
                    PixelDraw.SetPx(tex, 13, 6, gold);
                    return true;
                }
                case "lure":
                {
                    // Hypnotic rose heart surrounded by subtle inward attraction waves
                    Color waveOuter = PixelDraw.Hex("#a21caf");
                    Color waveMid = PixelDraw.Hex("#f472b6");
                    Color hDark = PixelDraw.Hex("#be123c");
                    Color hMid = PixelDraw.Hex("#fb7185");
                    Color hHi = PixelDraw.Hex("#ffe4e6");

                    // Outer attraction arcs (left & right curving inward)
                    PixelDraw.FillRect(tex, 1, 5, 1, 6, waveOuter);
                    PixelDraw.SetPx(tex, 2, 3, waveOuter);
                    PixelDraw.SetPx(tex, 2, 12, waveOuter);
                    PixelDraw.FillRect(tex, 14, 5, 1, 6, waveOuter);
                    PixelDraw.SetPx(tex, 13, 3, waveOuter);
                    PixelDraw.SetPx(tex, 13, 12, waveOuter);

                    // Inner hypnotic glow arcs
                    PixelDraw.FillRect(tex, 3, 6, 1, 4, waveMid);
                    PixelDraw.FillRect(tex, 12, 6, 1, 4, waveMid);
                    PixelDraw.SetPx(tex, 4, 4, waveMid);
                    PixelDraw.SetPx(tex, 11, 4, waveMid);
                    PixelDraw.SetPx(tex, 4, 11, waveMid);
                    PixelDraw.SetPx(tex, 11, 11, waveMid);

                    // Center glowing crimson heart
                    PixelDraw.FillRect(tex, 5, 8, 2, 2, hMid);
                    PixelDraw.FillRect(tex, 9, 8, 2, 2, hMid);
                    PixelDraw.FillRect(tex, 5, 6, 6, 3, hMid);
                    PixelDraw.FillRect(tex, 6, 5, 4, 1, hDark);
                    PixelDraw.FillRect(tex, 7, 4, 2, 1, hDark);
                    PixelDraw.SetPx(tex, 6, 9, hHi);
                    PixelDraw.SetPx(tex, 6, 8, Color.white);
                    return true;
                }
                case "cliques":
                {
                    // 3 stylized student silhouettes side by side in rose/crimson gradient + golden sparkle
                    Color sideDark = PixelDraw.Hex("#881337");
                    Color sideMid = PixelDraw.Hex("#be185d");
                    Color sideHi = PixelDraw.Hex("#f472b6");
                    Color centerDark = PixelDraw.Hex("#9f1239");
                    Color centerMid = PixelDraw.Hex("#fb7185");
                    Color centerHi = PixelDraw.Hex("#fda4af");
                    Color skin = PixelDraw.Hex("#fde2d2");
                    Color gold = PixelDraw.Hex("#fde047");

                    // Left silhouette (slightly behind)
                    PixelDraw.FillRect(tex, 2, 7, 3, 3, sideMid);
                    PixelDraw.SetPx(tex, 3, 9, sideHi);
                    PixelDraw.SetPx(tex, 3, 7, skin);
                    PixelDraw.FillRect(tex, 2, 3, 3, 4, sideMid);
                    PixelDraw.FillRect(tex, 1, 2, 4, 2, sideDark);

                    // Right silhouette (slightly behind)
                    PixelDraw.FillRect(tex, 11, 7, 3, 3, sideMid);
                    PixelDraw.SetPx(tex, 12, 9, sideHi);
                    PixelDraw.SetPx(tex, 12, 7, skin);
                    PixelDraw.FillRect(tex, 11, 3, 3, 4, sideMid);
                    PixelDraw.FillRect(tex, 11, 2, 4, 2, sideDark);

                    // Center leader silhouette (front & bright)
                    PixelDraw.FillRect(tex, 6, 9, 4, 3, centerMid);
                    PixelDraw.FillRect(tex, 7, 11, 2, 1, centerHi);
                    PixelDraw.FillRect(tex, 7, 8, 2, 2, skin);
                    PixelDraw.FillRect(tex, 6, 4, 4, 4, centerMid);
                    PixelDraw.FillRect(tex, 5, 2, 6, 3, centerDark);
                    PixelDraw.FillRect(tex, 7, 5, 2, 2, centerHi);
                    PixelDraw.SetPx(tex, 7, 6, Color.white);

                    // Golden sparkle crest above the group
                    PixelDraw.FillRect(tex, 7, 13, 2, 2, gold);
                    PixelDraw.SetPx(tex, 6, 13, gold);
                    PixelDraw.SetPx(tex, 9, 13, gold);
                    PixelDraw.SetPx(tex, 7, 13, Color.white);
                    PixelDraw.SetPx(tex, 3, 12, gold);
                    PixelDraw.SetPx(tex, 12, 12, gold);
                    return true;
                }
                case "fov":
                {
                    // Expanded gothic horizon eye framed by four golden outward corner brackets
                    Color goldDark = PixelDraw.Hex("#b45309");
                    Color gold = PixelDraw.Hex("#f59e0b");
                    Color goldHi = PixelDraw.Hex("#fef08a");
                    Color sclera = PixelDraw.Hex("#e0e7ff");
                    Color irisOuter = PixelDraw.Hex("#6366f1");
                    Color irisGlow = PixelDraw.Hex("#a5b4fc");
                    Color pupil = PixelDraw.Hex("#1e1b4b");
                    Color rim = PixelDraw.Hex("#4338ca");

                    // Top-left corner bracket (expanding outward)
                    PixelDraw.FillRect(tex, 1, 13, 4, 1, gold);
                    PixelDraw.FillRect(tex, 1, 10, 1, 3, gold);
                    PixelDraw.SetPx(tex, 1, 13, goldHi);
                    PixelDraw.SetPx(tex, 2, 12, goldDark);

                    // Top-right corner bracket
                    PixelDraw.FillRect(tex, 11, 13, 4, 1, gold);
                    PixelDraw.FillRect(tex, 14, 10, 1, 3, gold);
                    PixelDraw.SetPx(tex, 14, 13, goldHi);
                    PixelDraw.SetPx(tex, 13, 12, goldDark);

                    // Bottom-left corner bracket
                    PixelDraw.FillRect(tex, 1, 2, 4, 1, gold);
                    PixelDraw.FillRect(tex, 1, 3, 1, 3, gold);
                    PixelDraw.SetPx(tex, 1, 2, goldHi);
                    PixelDraw.SetPx(tex, 2, 3, goldDark);

                    // Bottom-right corner bracket
                    PixelDraw.FillRect(tex, 11, 2, 4, 1, gold);
                    PixelDraw.FillRect(tex, 14, 3, 1, 3, gold);
                    PixelDraw.SetPx(tex, 14, 2, goldHi);
                    PixelDraw.SetPx(tex, 13, 3, goldDark);

                    // Central wide vampire eye (almond shape)
                    PixelDraw.FillRect(tex, 5, 10, 6, 1, rim);
                    PixelDraw.FillRect(tex, 5, 5, 6, 1, rim);
                    PixelDraw.FillRect(tex, 4, 6, 8, 4, sclera);
                    PixelDraw.SetPx(tex, 3, 7, sclera);
                    PixelDraw.SetPx(tex, 3, 8, sclera);
                    PixelDraw.SetPx(tex, 12, 7, sclera);
                    PixelDraw.SetPx(tex, 12, 8, sclera);

                    // Luminous moonlit-indigo iris & vertical slit pupil
                    PixelDraw.FillRect(tex, 6, 6, 4, 4, irisOuter);
                    PixelDraw.FillRect(tex, 7, 7, 2, 2, irisGlow);
                    PixelDraw.FillRect(tex, 7, 6, 2, 4, pupil);
                    PixelDraw.SetPx(tex, 6, 9, Color.white);
                    PixelDraw.SetPx(tex, 9, 6, irisGlow);
                    return true;
                }
                default:
                    return false;
            }
        }
    }
}
