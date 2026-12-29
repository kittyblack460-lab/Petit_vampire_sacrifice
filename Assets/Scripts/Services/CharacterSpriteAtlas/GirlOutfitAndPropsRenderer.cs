using UnityEngine;
using static CrimsonCampus.CharacterSpriteCommon;

namespace CrimsonCampus
{
    /// <summary>Procedural front/back outfit details and held props adapted to body metrics.</summary>
    internal static class GirlOutfitAndPropsRenderer
    {
        internal static void DrawGirlOutfitDetailsFrontBack(
            Texture2D tex, string archId, GirlBodyMetrics m, GirlPalette pal,
            bool isBack, int style, int bob, int skirtBot, int sway)
        {
            int cx = m.Cx;
            int yOff = m.YOffset;
            int bodiceY = 17 + yOff + bob;
            int hemHalf = Mathf.RoundToInt((archId == "queen" || archId == "goth") ? m.LongSkirtHalfBot : m.SkirtHalfBot);
            int hemX = cx - hemHalf + sway;
            int hemW = hemHalf * 2;

            switch (archId)
            {
                case "study":
                    if (!isBack)
                    {
                        int shirtW = Mathf.Min(6, m.BodiceW - 2);
                        int shirtX = cx - shirtW / 2;
                        PixelDraw.FillRect(tex, shirtX, bodiceY + 3, shirtW, 4, PixelDraw.Hex("#f8fafc"));
                        PixelDraw.FillRect(tex, cx - 1, bodiceY + 2, 2, 4, pal.AccentBase);
                        if (style == 0)
                        {
                            PixelDraw.SetPx(tex, shirtX - 1, bodiceY + 2, pal.AccentBase);
                            PixelDraw.SetPx(tex, shirtX + shirtW, bodiceY + 2, pal.AccentBase);
                        }
                        else if (style == 1)
                        {
                            PixelDraw.FillRect(tex, cx - 2, bodiceY + 4, 4, 2, PixelDraw.Hex("#f43f5e"));
                        }
                        else
                        {
                            PixelDraw.FillRect(tex, m.BodiceX + 1, bodiceY + 1, m.BodiceW - 2, 1, pal.AccentBase);
                            PixelDraw.FillRect(tex, m.BodiceX + 2, bodiceY, m.BodiceW - 4, 1, pal.DressDark);
                        }
                    }
                    else
                    {
                        int colW = Mathf.Min(8, m.BodiceW - 2);
                        PixelDraw.FillRect(tex, cx - colW / 2, bodiceY + 5, colW, 2, PixelDraw.Hex("#f8fafc"));
                    }
                    PixelDraw.FillRect(tex, hemX + 1, skirtBot + 1, hemW - 2, 1, pal.AccentBase);
                    break;

                case "barista":
                {
                    Color apronCol = style == 1 ? PixelDraw.Hex("#451a03") : pal.AccentBase;
                    Color apronShade = PixelDraw.Shade(apronCol, 0.78f);
                    int apronW = Mathf.Max(6, m.BodiceW - 2);
                    int apronX = cx - apronW / 2;
                    if (!isBack)
                    {
                        PixelDraw.FillRect(tex, apronX, skirtBot + 1, apronW, 11, apronCol);
                        PixelDraw.FillRect(tex, apronX, skirtBot + 1, 1, 11, apronShade);
                        PixelDraw.FillRect(tex, apronX + apronW - 1, skirtBot + 1, 1, 11, apronShade);
                        // Apron pocket
                        int pockW = Mathf.Max(4, apronW - 4);
                        int pockX = cx - pockW / 2;
                        PixelDraw.FillRect(tex, pockX, skirtBot + 2, pockW, 3, apronShade);
                        PixelDraw.FillRect(tex, pockX + 1, skirtBot + 3, pockW - 2, 2, apronCol);
                        // Neck straps
                        PixelDraw.FillRect(tex, apronX + 1, bodiceY + 5, 1, 2, apronCol);
                        PixelDraw.FillRect(tex, apronX + apronW - 2, bodiceY + 5, 1, 2, apronCol);
                        if (style == 2)
                        {
                            PixelDraw.SetPx(tex, cx - 1, bodiceY + 3, PixelDraw.Hex("#d97706"));
                            PixelDraw.SetPx(tex, cx + 1, bodiceY + 3, PixelDraw.Hex("#d97706"));
                            PixelDraw.SetPx(tex, cx, bodiceY + 2, PixelDraw.Hex("#d97706"));
                        }
                    }
                    else
                    {
                        PixelDraw.FillRect(tex, m.BodiceX, bodiceY - 1, m.BodiceW, 2, apronCol);
                        PixelDraw.FillRect(tex, cx - 2, bodiceY - 3, 4, 4, apronCol);
                        PixelDraw.SetPx(tex, cx - 1, bodiceY - 2, apronShade);
                    }
                    break;
                }

                case "artist":
                {
                    Color scarf = style == 1 ? PixelDraw.Hex("#fbbf24") : pal.AccentBase;
                    PixelDraw.FillRect(tex, m.BodiceX + 1, bodiceY + 5, m.BodiceW - 2, 2, scarf);
                    if (!isBack)
                    {
                        PixelDraw.FillRect(tex, cx + 1, bodiceY, 3, 5, scarf);
                        PixelDraw.SetPx(tex, cx + 2, bodiceY, pal.AccentDark);
                    }
                    else
                    {
                        PixelDraw.FillRect(tex, cx - 3, bodiceY + 1, 3, 5, scarf);
                    }
                    PixelDraw.SetPx(tex, cx - 3, skirtBot + 3, PixelDraw.Hex("#38bdf8"));
                    PixelDraw.SetPx(tex, cx - 1, skirtBot + 1, PixelDraw.Hex("#fde047"));
                    PixelDraw.SetPx(tex, cx + 3, skirtBot + 2, PixelDraw.Hex("#fb7185"));
                    PixelDraw.SetPx(tex, m.BodiceX + 2, bodiceY + 1, PixelDraw.Hex("#4ade80"));
                    break;
                }

                case "goth":
                {
                    Color lace = style == 2 ? PixelDraw.Hex("#e2e8f0") : pal.AccentBase;
                    for (int lx = hemX + 1; lx < hemX + hemW - 1; lx += 2)
                    {
                        PixelDraw.SetPx(tex, lx, skirtBot, lace);
                        PixelDraw.SetPx(tex, lx + 1, skirtBot + 3, pal.DressDark);
                    }
                    if (!isBack)
                    {
                        int corW = m.Body == GirlBodyType.Curvy ? 6 : 4;
                        int corX = cx - corW / 2;
                        PixelDraw.FillRect(tex, corX, bodiceY, corW, 6, PixelDraw.Hex("#18181b"));
                        PixelDraw.SetPx(tex, cx - 1, bodiceY + 5, lace);
                        PixelDraw.SetPx(tex, cx, bodiceY + 4, lace);
                        PixelDraw.SetPx(tex, cx - 1, bodiceY + 3, lace);
                        PixelDraw.SetPx(tex, cx, bodiceY + 2, lace);
                        PixelDraw.SetPx(tex, cx - 1, bodiceY + 1, lace);
                    }
                    else
                    {
                        PixelDraw.FillRect(tex, cx - 3, bodiceY - 1, 6, 3, pal.AccentBase);
                        PixelDraw.SetPx(tex, cx - 1, bodiceY, pal.AccentDark);
                    }
                    break;
                }

                case "cheer":
                case "cheer_junior":
                {
                    bool isCaptain = archId == "cheer";
                    // Pleated cheer skirt stripe
                    PixelDraw.FillRect(tex, hemX + 1, skirtBot + 1, hemW - 2, 2, pal.AccentBase);
                    PixelDraw.FillRect(tex, hemX + 1, skirtBot + 2, hemW - 2, 1, pal.DressDark);
                    if (!isBack)
                    {
                        int leftV = m.BodiceX + 1;
                        int rightV = m.BodiceX + m.BodiceW - 2;
                        PixelDraw.DrawLine(tex, leftV, bodiceY + 6, cx, bodiceY + 2, pal.AccentBase);
                        PixelDraw.DrawLine(tex, rightV, bodiceY + 6, cx, bodiceY + 2, pal.AccentBase);
                        PixelDraw.FillRect(tex, cx - 2, bodiceY + 5, 4, 2, pal.SkinMid);
                        if (isCaptain)
                        {
                            // Golden captain star emblem & waistband trim
                            PixelDraw.FillRect(tex, m.BodiceX + 1, bodiceY, m.BodiceW - 2, 1, PixelDraw.Hex("#fef08a"));
                            PixelDraw.SetPx(tex, cx, bodiceY + 3, PixelDraw.Hex("#fef08a"));
                            PixelDraw.SetPx(tex, cx - 1, bodiceY + 2, PixelDraw.Hex("#fbbf24"));
                            PixelDraw.SetPx(tex, cx + 1, bodiceY + 2, PixelDraw.Hex("#fbbf24"));
                        }
                        else if (style == 1)
                        {
                            PixelDraw.FillRect(tex, m.BodiceX + 1, bodiceY, m.BodiceW - 2, 1, pal.AccentBase);
                        }
                    }
                    else
                    {
                        PixelDraw.FillRect(tex, m.BodiceX + 1, bodiceY + 5, m.BodiceW - 2, 1, pal.AccentBase);
                        if (isCaptain)
                            PixelDraw.FillRect(tex, m.BodiceX + 1, bodiceY, m.BodiceW - 2, 1, PixelDraw.Hex("#fef08a"));
                    }
                    break;
                }

                case "queen":
                {
                    Color gold = pal.AccentBase;
                    Color goldHi = PixelDraw.Hex("#fef08a");
                    PixelDraw.FillRect(tex, hemX, skirtBot, hemW, 2, gold);
                    PixelDraw.SetPx(tex, cx - 4 + sway, skirtBot + 1, goldHi);
                    PixelDraw.SetPx(tex, cx + 3 + sway, skirtBot + 1, goldHi);
                    Color stole = style == 1 ? PixelDraw.Hex("#9f1239") : PixelDraw.Hex("#fff1f2");
                    PixelDraw.FillRect(tex, m.BodiceX - 1, bodiceY + 4, m.BodiceW + 2, 3, stole);
                    PixelDraw.FillRect(tex, m.BodiceX, bodiceY + 4, m.BodiceW, 1, PixelDraw.Shade(stole, 0.85f));
                    if (!isBack)
                    {
                        PixelDraw.FillRect(tex, cx - 1, bodiceY + 4, 2, 2, gold);
                        PixelDraw.SetPx(tex, cx - 1, bodiceY + 5, goldHi);
                        if (style == 2)
                        {
                            PixelDraw.DrawLine(tex, m.BodiceX + 1, bodiceY + 4, m.BodiceX + m.BodiceW - 3, skirtBot + 4, gold);
                        }
                    }
                    break;
                }

                case "geek":
                {
                    // Cozy geek graphic hoodie/cardigan + pleated plaid hem
                    Color hemStripe = PixelDraw.Hex("#f8fafc");
                    PixelDraw.FillRect(tex, hemX + 1, skirtBot + 1, hemW - 2, 1, pal.AccentBase);
                    for (int px = hemX + 2; px < hemX + hemW - 2; px += 3)
                        PixelDraw.SetPx(tex, px, skirtBot + 2, pal.DressDark);

                    if (!isBack)
                    {
                        // White collar / hoodie drawstrings
                        PixelDraw.FillRect(tex, cx - 2, bodiceY + 5, 4, 2, hemStripe);
                        PixelDraw.FillRect(tex, cx - 2, bodiceY + 3, 1, 2, hemStripe);
                        PixelDraw.FillRect(tex, cx + 1, bodiceY + 3, 1, 2, hemStripe);
                        // Petite etoile sur la poitrine
                        PixelDraw.SetPx(tex, cx - 1, bodiceY + 2, pal.AccentBase);
                        PixelDraw.SetPx(tex, cx + 1, bodiceY + 2, pal.AccentBase);
                        PixelDraw.SetPx(tex, cx, bodiceY + 1, pal.AccentBase);
                        PixelDraw.SetPx(tex, cx, bodiceY + 2, PixelDraw.Hex("#fef08a"));
                        PixelDraw.SetPx(tex, cx, bodiceY + 3, PixelDraw.Hex("#fef08a"));
                    }
                    else
                    {
                        // Folded hoodie hood resting on upper back
                        int hoodW = Mathf.Max(6, m.BodiceW - 2);
                        PixelDraw.FillRect(tex, cx - hoodW / 2, bodiceY + 4, hoodW, 3, pal.DressDark);
                        PixelDraw.FillRect(tex, cx - hoodW / 2 + 1, bodiceY + 5, hoodW - 2, 1, pal.AccentBase);
                    }
                    break;
                }

                case "goth_junior":
                {
                    // Modern campus goth: pleated black mini-skirt, silver chain belt, crimson/violet corset lacing
                    Color silver = PixelDraw.Hex("#cbd5e1");
                    for (int lx = hemX + 1; lx < hemX + hemW - 1; lx += 2)
                        PixelDraw.SetPx(tex, lx, skirtBot + 1, pal.AccentBase);
                    // Silver chain belt across waist/hips
                    for (int bx = m.BodiceX; bx < m.BodiceX + m.BodiceW; bx += 2)
                        PixelDraw.SetPx(tex, bx, bodiceY, silver);
                    PixelDraw.FillRect(tex, cx - 1, bodiceY, 2, 1, pal.AccentBase);

                    if (!isBack)
                    {
                        // Laced gothic top panel
                        PixelDraw.SetPx(tex, cx - 1, bodiceY + 5, pal.AccentBase);
                        PixelDraw.SetPx(tex, cx, bodiceY + 4, pal.AccentBase);
                        PixelDraw.SetPx(tex, cx - 1, bodiceY + 3, pal.AccentBase);
                        PixelDraw.SetPx(tex, cx, bodiceY + 2, pal.AccentBase);
                        // Silver belt chain draping slightly on right hip
                        PixelDraw.SetPx(tex, cx + 2, skirtBot + 4, silver);
                        PixelDraw.SetPx(tex, cx + 3, skirtBot + 3, silver);
                        PixelDraw.SetPx(tex, cx + 4, skirtBot + 4, silver);
                    }
                    else
                    {
                        // Cute little bat-wing motif on back of top
                        PixelDraw.FillRect(tex, cx - 3, bodiceY + 3, 2, 2, pal.AccentBase);
                        PixelDraw.FillRect(tex, cx + 1, bodiceY + 3, 2, 2, pal.AccentBase);
                        PixelDraw.SetPx(tex, cx, bodiceY + 3, silver);
                    }
                    break;
                }

                case "hipster":
                {
                    // Open plaid flannel overshirt over cream vintage tee + denim skirt with leather belt
                    Color denim = PixelDraw.Hex("#1e3a8a");
                    Color denimHi = PixelDraw.Hex("#3b82f6");
                    Color belt = PixelDraw.Hex("#451a03");
                    Color tee = PixelDraw.Hex("#fef3c7");

                    // Recolor skirt to vintage denim + belt
                    PixelDraw.FillRect(tex, hemX + 1, skirtBot + 1, hemW - 2, 4, denim);
                    PixelDraw.FillRect(tex, hemX + 2, skirtBot + 2, hemW - 4, 1, denimHi);
                    PixelDraw.FillRect(tex, m.BodiceX, bodiceY, m.BodiceW, 1, belt);
                    PixelDraw.FillRect(tex, cx - 1, bodiceY, 2, 1, PixelDraw.Hex("#fbbf24"));

                    // Plaid checker pattern on flannel bodice
                    for (int py = bodiceY + 1; py < bodiceY + 7; py += 2)
                        for (int px = m.BodiceX + 1; px < m.BodiceX + m.BodiceW - 1; px += 2)
                            PixelDraw.SetPx(tex, px, py, pal.DressDark);

                    if (!isBack)
                    {
                        // Cream vintage tee peeking inside open flannel
                        int teeW = Mathf.Min(4, m.BodiceW - 4);
                        PixelDraw.FillRect(tex, cx - teeW / 2, bodiceY + 1, teeW, 6, tee);
                        PixelDraw.SetPx(tex, cx, bodiceY + 4, pal.AccentBase);
                        PixelDraw.SetPx(tex, cx - 1, bodiceY + 3, pal.AccentBase);
                    }
                    break;
                }
            }
        }

        internal static void DrawGirlPropFrontBack(
            Texture2D tex, string archId, GirlBodyMetrics m, GirlPalette pal,
            bool isBack, int f, int style, int bob, int lArmY, int rArmY)
        {
            int rightHandX = m.RightArmX + m.ArmW - 1;
            int leftHandX = m.LeftArmX;

            switch (archId)
            {
                case "study":
                {
                    Color bookCol = style == 0 ? PixelDraw.Hex("#dc2626") : (style == 1 ? PixelDraw.Hex("#059669") : PixelDraw.Hex("#4f46e5"));
                    int bx = rightHandX - 1;
                    int by = rArmY - 1;
                    PixelDraw.FillRect(tex, bx, by, 5, 6, bookCol);
                    PixelDraw.FillRect(tex, bx + 1, by + 1, 3, 4, PixelDraw.Tint(bookCol, Color.white, 0.2f));
                    PixelDraw.FillRect(tex, bx, by, 1, 6, PixelDraw.Hex("#fef3c7"));
                    PixelDraw.SetPx(tex, bx + 2, by - 1, pal.AccentBase);
                    break;
                }
                case "barista":
                {
                    int cx = rightHandX;
                    int cy = rArmY - 1;
                    PixelDraw.FillRect(tex, cx, cy, 4, 5, PixelDraw.Hex("#f8fafc"));
                    PixelDraw.FillRect(tex, cx, cy + 1, 4, 2, PixelDraw.Hex("#92400e"));
                    PixelDraw.FillRect(tex, cx - 1, cy + 4, 6, 1, PixelDraw.Hex("#e2e8f0"));
                    int st = (f & 1);
                    PixelDraw.BlendPx(tex, cx + 1 + st, cy + 6, new Color(1f, 1f, 1f, 0.7f));
                    PixelDraw.BlendPx(tex, cx + 2 - st, cy + 7, new Color(1f, 1f, 1f, 0.55f));
                    break;
                }
                case "artist":
                {
                    int px = leftHandX - 5;
                    int py = lArmY - 1;
                    PixelDraw.FillRect(tex, px, py, 6, 5, PixelDraw.Hex("#b45309"));
                    PixelDraw.FillRect(tex, px + 1, py + 1, 4, 3, PixelDraw.Hex("#d97706"));
                    PixelDraw.SetPx(tex, px + 1, py + 3, PixelDraw.Hex("#ef4444"));
                    PixelDraw.SetPx(tex, px + 3, py + 3, PixelDraw.Hex("#38bdf8"));
                    PixelDraw.SetPx(tex, px + 4, py + 2, PixelDraw.Hex("#fde047"));
                    PixelDraw.SetPx(tex, px + 2, py + 1, PixelDraw.Hex("#4ade80"));
                    PixelDraw.DrawLine(tex, rightHandX, rArmY, rightHandX + 4, rArmY + 4, PixelDraw.Hex("#78350f"));
                    PixelDraw.SetPx(tex, rightHandX + 4, rArmY + 4, pal.AccentBase);
                    break;
                }
                case "goth":
                {
                    if (style == 1)
                    {
                        PixelDraw.DrawLine(tex, rightHandX, rArmY - 1, rightHandX + 2, rArmY + 4, PixelDraw.Hex("#166534"));
                        PixelDraw.FillRect(tex, rightHandX + 1, rArmY + 4, 3, 3, PixelDraw.Hex("#881337"));
                        PixelDraw.SetPx(tex, rightHandX + 2, rArmY + 6, PixelDraw.Hex("#fb7185"));
                    }
                    else
                    {
                        int pTopX = Mathf.Min(GirlDiversity.CanvasW - 8, rightHandX + 3);
                        int pTopY = 33 + m.YOffset + bob;
                        PixelDraw.DrawLine(tex, rightHandX, rArmY, pTopX, pTopY, PixelDraw.Hex("#27272a"));
                        PixelDraw.FillRect(tex, pTopX - 5, pTopY, 10, 3, PixelDraw.Hex("#4c0519"));
                        PixelDraw.FillRect(tex, pTopX - 4, pTopY + 2, 8, 2, PixelDraw.Hex("#9f1239"));
                        PixelDraw.FillRect(tex, pTopX - 2, pTopY + 4, 4, 1, PixelDraw.Hex("#be123c"));
                        PixelDraw.SetPx(tex, pTopX, pTopY + 5, PixelDraw.Hex("#e2e8f0"));
                        for (int rx = pTopX - 5; rx < pTopX + 5; rx += 2)
                            PixelDraw.SetPx(tex, rx, pTopY - 1, pal.AccentBase);
                    }
                    break;
                }
                case "cheer":
                case "cheer_junior":
                {
                    bool isCaptain = archId == "cheer";
                    int bounceL = (f == 1 || f == 2) ? 2 : 0;
                    int bounceR = (f == 3 || f == 0) ? 2 : 0;

                    Color pomA = isCaptain ? PixelDraw.Hex("#fbbf24") : pal.DressBase;
                    Color pomB = isCaptain ? PixelDraw.Hex("#fef08a") : PixelDraw.Hex("#ffffff");
                    Color pomC = isCaptain ? PixelDraw.Hex("#e11d48") : pal.AccentBase;

                    // Left pom-pom dynamically anchored to left hand
                    float lcx = Mathf.Max(4.5f, leftHandX - 1.5f);
                    float lcy = lArmY - 0.5f + bounceL;
                    PixelDraw.FillCircle(tex, lcx, lcy, 3.2f, pomA);
                    PixelDraw.SetPx(tex, Mathf.RoundToInt(lcx) - 1, Mathf.RoundToInt(lcy) + 1, pomB);
                    PixelDraw.SetPx(tex, Mathf.RoundToInt(lcx) + 1, Mathf.RoundToInt(lcy) + 2, pomB);
                    PixelDraw.SetPx(tex, Mathf.RoundToInt(lcx) + 2, Mathf.RoundToInt(lcy), pomC);
                    PixelDraw.SetPx(tex, Mathf.RoundToInt(lcx), Mathf.RoundToInt(lcy) - 1, pomB);

                    // Right pom-pom dynamically anchored to right hand
                    float rcx = Mathf.Min(GirlDiversity.CanvasW - 5.5f, rightHandX + 2.0f);
                    float rcy = rArmY - 0.5f + bounceR;
                    PixelDraw.FillCircle(tex, rcx, rcy, 3.2f, pomA);
                    PixelDraw.SetPx(tex, Mathf.RoundToInt(rcx) + 1, Mathf.RoundToInt(rcy) + 1, pomB);
                    PixelDraw.SetPx(tex, Mathf.RoundToInt(rcx) - 1, Mathf.RoundToInt(rcy) + 2, pomB);
                    PixelDraw.SetPx(tex, Mathf.RoundToInt(rcx), Mathf.RoundToInt(rcy), pomC);
                    PixelDraw.SetPx(tex, Mathf.RoundToInt(rcx) + 2, Mathf.RoundToInt(rcy) - 1, pomB);
                    break;
                }
                case "queen":
                {
                    int sx = rightHandX + 1;
                    int sy = rArmY - 1;
                    PixelDraw.FillRect(tex, sx, sy, 2, 7, pal.AccentBase);
                    PixelDraw.SetPx(tex, sx, sy + 2, pal.AccentDark);
                    PixelDraw.FillRect(tex, sx - 1, sy + 7, 4, 2, PixelDraw.Hex("#fef08a"));
                    PixelDraw.SetPx(tex, sx, sy + 8, PixelDraw.Hex("#f43f5e"));
                    PixelDraw.SetPx(tex, sx + 1, sy + 8, PixelDraw.Hex("#f43f5e"));
                    PixelDraw.SetPx(tex, sx, sy + 6, pal.AccentBase);
                    if (!isBack)
                    {
                        int spY = (f & 1) == 0 ? 36 : 34;
                        PixelDraw.SetPx(tex, leftHandX - 3, spY + bob, Color.white);
                        PixelDraw.SetPx(tex, rightHandX + 4, (spY ^ 2) + bob, PixelDraw.Hex("#fef08a"));
                    }
                    break;
                }
                case "geek":
                {
                    // Prominent geek book / open tome / stacked books!
                    Color cover = style == 0 ? PixelDraw.Hex("#1d4ed8")
                        : (style == 1 ? PixelDraw.Hex("#9333ea") : PixelDraw.Hex("#b91c1c"));
                    Color coverHi = PixelDraw.Tint(cover, Color.white, 0.25f);
                    Color pages = PixelDraw.Hex("#fef3c7");
                    int bx = Mathf.Min(GirlDiversity.CanvasW - 8, rightHandX - 1);
                    int by = rArmY - 2;
                    if (style == 0)
                    {
                        // Large open book held clearly on right side (visible pages + emblem)
                        PixelDraw.FillRect(tex, bx, by, 7, 6, cover);
                        PixelDraw.FillRect(tex, bx + 1, by + 1, 2, 5, pages);
                        PixelDraw.FillRect(tex, bx + 4, by + 1, 2, 5, pages);
                        PixelDraw.FillRect(tex, bx + 3, by + 1, 1, 5, PixelDraw.Hex("#cbd5e1")); // spine crease
                        PixelDraw.SetPx(tex, bx + 5, by, PixelDraw.Hex("#f43f5e")); // ribbon bookmark
                    }
                    else
                    {
                        // Thick stack of 2 geek books (fantasy/manga)
                        PixelDraw.FillRect(tex, bx, by, 6, 7, cover);
                        PixelDraw.FillRect(tex, bx + 1, by + 1, 4, 5, coverHi);
                        PixelDraw.FillRect(tex, bx, by + 1, 1, 6, pages);
                        PixelDraw.FillRect(tex, bx + 2, by + 3, 2, 2, pal.AccentBase); // cover emblem
                        PixelDraw.SetPx(tex, bx + 3, by - 1, PixelDraw.Hex("#fde047")); // bookmark
                    }
                    break;
                }
                case "goth_junior":
                {
                    int gx = Mathf.Min(GirlDiversity.CanvasW - 7, rightHandX);
                    int gy = rArmY - 1;
                    if (style == 1)
                    {
                        // Black-crimson rose
                        PixelDraw.DrawLine(tex, gx, gy, gx + 2, gy + 5, PixelDraw.Hex("#14532d"));
                        PixelDraw.FillRect(tex, gx + 1, gy + 5, 3, 3, PixelDraw.Hex("#4c0519"));
                        PixelDraw.SetPx(tex, gx + 2, gy + 7, PixelDraw.Hex("#f43f5e"));
                    }
                    else if (style == 2)
                    {
                        // Mini gothic bat-wing handbag
                        PixelDraw.FillRect(tex, gx, gy - 1, 5, 4, PixelDraw.Hex("#18181b"));
                        PixelDraw.SetPx(tex, gx - 1, gy + 1, PixelDraw.Hex("#18181b"));
                        PixelDraw.SetPx(tex, gx + 5, gy + 1, PixelDraw.Hex("#18181b"));
                        PixelDraw.SetPx(tex, gx + 2, gy + 1, pal.AccentBase);
                        PixelDraw.DrawRectOutline(tex, gx + 1, gy + 3, 3, 2, PixelDraw.Hex("#cbd5e1"));
                    }
                    else
                    {
                        // Dark occult grimoire book
                        PixelDraw.FillRect(tex, gx - 1, gy - 1, 5, 6, PixelDraw.Hex("#18181b"));
                        PixelDraw.FillRect(tex, gx - 1, gy, 1, 5, PixelDraw.Hex("#e2e8f0"));
                        PixelDraw.SetPx(tex, gx + 1, gy + 2, pal.AccentBase);
                        PixelDraw.SetPx(tex, gx + 2, gy + 1, pal.AccentBase);
                        PixelDraw.SetPx(tex, gx + 2, gy + 3, pal.AccentBase);
                    }
                    break;
                }
                case "hipster":
                {
                    int hx = Mathf.Min(GirlDiversity.CanvasW - 8, rightHandX);
                    int hy = rArmY - 1;
                    if (style == 0)
                    {
                        // Retro vinyl record peeking out of vintage sleeve!
                        PixelDraw.FillRect(tex, hx - 1, hy - 1, 6, 6, PixelDraw.Hex("#f59e0b"));
                        PixelDraw.FillRect(tex, hx, hy, 4, 4, PixelDraw.Hex("#9f1239"));
                        PixelDraw.FillCircle(tex, hx + 4.5f, hy + 2f, 2.5f, PixelDraw.Hex("#18181b"));
                        PixelDraw.SetPx(tex, hx + 4, hy + 2, PixelDraw.Hex("#f43f5e")); // vinyl label
                    }
                    else if (style == 1)
                    {
                        // Vintage analog / polaroid camera
                        PixelDraw.FillRect(tex, hx - 1, hy, 6, 4, PixelDraw.Hex("#292524"));
                        PixelDraw.FillRect(tex, hx - 1, hy + 3, 6, 1, PixelDraw.Hex("#cbd5e1"));
                        PixelDraw.FillRect(tex, hx + 1, hy + 1, 2, 2, PixelDraw.Hex("#38bdf8")); // lens
                        PixelDraw.SetPx(tex, hx + 4, hy + 3, PixelDraw.Hex("#fde047")); // flash
                    }
                    else
                    {
                        // Artisanal iced matcha latte cup with straw
                        PixelDraw.FillRect(tex, hx, hy - 1, 4, 5, PixelDraw.Hex("#86efac"));
                        PixelDraw.FillRect(tex, hx, hy + 1, 4, 2, PixelDraw.Hex("#22c55e"));
                        PixelDraw.FillRect(tex, hx - 1, hy + 3, 6, 1, PixelDraw.Hex("#f8fafc"));
                        PixelDraw.DrawLine(tex, hx + 2, hy + 4, hx + 3, hy + 7, PixelDraw.Hex("#15803d"));
                    }
                    break;
                }
            }
        }
    }
}
