using UnityEngine;

namespace CrimsonCampus
{
    public static partial class BossMysterySpriteAtlas
    {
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
    }
}
