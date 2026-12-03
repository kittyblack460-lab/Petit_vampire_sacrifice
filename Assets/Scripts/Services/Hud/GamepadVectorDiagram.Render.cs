using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Rendu temps reel des pieces mobiles SVG de la manette, version compacte animee
    /// pour le tutoriel, lignes vectorielles animees a impulsions lumineuses et cartes d'action.
    /// </summary>
    public static partial class GamepadVectorDiagram
    {
        private static void DrawAnimatedSvgController(Rect padR, bool isPs, float now, Texture2D whiteTex)
        {
            Color prev = GUI.color;
            float sx = padR.width / TexW;
            float sy = padR.height / TexH;

            Texture2D shellTex = GetGamepadShellTexture();
            Texture2D trigTex = GetTriggerTexture();
            Texture2D bumpTex = GetBumperTexture();
            Texture2D stickTex = GetStickCapTexture();
            Texture2D dpadTex = GetDpadCrossTexture();
            Texture2D armTex = GetDpadArmTexture();
            Texture2D pillTex = GetPillTexture();
            Texture2D faceTex = GetFaceBtnTexture();
            Texture2D rubyTex = GetRubyGemTexture();
            Texture2D glowTex = GetSoftGlowTex();
            Texture2D ringTex = GetRingTex();

            // 1. Halo ambiant doux derriere la manette
            float ambPulse = 0.78f + 0.22f * Mathf.Sin(now * 2.8f);
            GUI.color = new Color(0.75f, 0.10f, 0.30f, 0.14f * ambPulse);
            GUI.DrawTexture(new Rect(padR.x - 18f, padR.y - 10f, padR.width + 36f, padR.height + 24f), glowTex);

            // 2. Gachettes LT / RT (derriere la coque, coulissent vers le bas a l'appui)
            DrawTriggerPart(padR, AnchorLT, PressT[(int)DiagBtn.LT], sx, sy, trigTex);
            DrawTriggerPart(padR, AnchorRT, PressT[(int)DiagBtn.RT], sx, sy, trigTex);

            // 3. Bumpers LB / RB (s'enfoncent vers la coque a l'appui)
            DrawBumperPart(padR, AnchorLB, PressT[(int)DiagBtn.LB], isPs ? "L1" : "LB", sx, sy, bumpTex);
            DrawBumperPart(padR, AnchorRB, PressT[(int)DiagBtn.RB], isPs ? "R1" : "RB", sx, sy, bumpTex);

            // 4. Coque principale vectorielle SDF
            GUI.color = Color.white;
            GUI.DrawTexture(padR, shellTex, ScaleMode.StretchToFill);

            // 5. Rubis gothique central qui respire et s'illumine a chaque impulsion
            Vector2 pCrest = ToRectPt(padR, AnchorCrest);
            float crestBeat = 0.5f + 0.5f * Mathf.Sin(now * 3.6f);
            float crestScale = 1f + 0.08f * crestBeat + 0.18f * _crestFlash;
            float glowS = 34f * sx * crestScale;
            GUI.color = new Color(0.96f, 0.16f, 0.36f, 0.28f + 0.24f * crestBeat + 0.42f * _crestFlash);
            GUI.DrawTexture(new Rect(pCrest.x - glowS * 0.5f, pCrest.y - glowS * 0.5f, glowS, glowS), glowTex);
            float rubyS = 24f * sx * crestScale;
            GUI.color = Color.Lerp(Color.white, GameCatalog.Hex("#fde047"), _crestFlash * 0.45f);
            GUI.DrawTexture(new Rect(pCrest.x - rubyS * 0.5f, pCrest.y - rubyS * 0.5f, rubyS, rubyS), rubyTex);

            // 6. Stick gauche anime (se deplace reellement dans son puits !)
            Vector2 pLS = ToRectPt(padR, AnchorLStick);
            float lsPress = PressT[(int)DiagBtn.LStick];
            float maxTravel = 11.5f * sx;
            Vector2 stickCenter = pLS + new Vector2(_animStick.x * maxTravel, -_animStick.y * maxTravel);
            if (lsPress > 0.05f)
            {
                float haloS = (62f + 8f * Mathf.Sin(now * 9f)) * sx;
                GUI.color = new Color(0.96f, 0.80f, 0.44f, 0.34f * lsPress);
                GUI.DrawTexture(new Rect(stickCenter.x - haloS * 0.5f, stickCenter.y - haloS * 0.5f, haloS, haloS), glowTex);
            }
            float lsSize = 46f * sx * (1f + 0.05f * lsPress);
            GUI.color = Color.Lerp(GameCatalog.Hex("#4d3d68"), GameCatalog.Hex("#f5d68a"), lsPress * 0.65f);
            GUI.DrawTexture(new Rect(stickCenter.x - lsSize * 0.5f, stickCenter.y - lsSize * 0.5f, lsSize, lsSize), stickTex);
            DrawOnPadGlyph(stickCenter, "L", lsPress > 0.25f, GameCatalog.Hex("#f5e6e8"));

            // 7. Stick droit (decoratif avec legere respiration)
            Vector2 pRS = ToRectPt(padR, AnchorRStick);
            float rsSize = 36f * sx;
            GUI.color = GameCatalog.Hex("#2e2440");
            GUI.DrawTexture(new Rect(pRS.x - rsSize * 0.5f, pRS.y - rsSize * 0.5f, rsSize, rsSize), stickTex);

            // 8. Croix directionnelle (D-Pad) avec bras individuels qui s'illuminent et basculent
            DrawAnimatedDpad(padR, sx, sy, dpadTex, armTex, glowTex, now);

            // 9. Pilules Select & Start qui s'enfoncent
            DrawPillPart(padR, AnchorSelect, PressT[(int)DiagBtn.Select], sx, sy, pillTex, glowTex);
            DrawPillPart(padR, AnchorStart, PressT[(int)DiagBtn.Start], sx, sy, pillTex, glowTex);

            // 10. Boutons facade (A, B, X, Y ou Croix, Rond, Carre, Triangle vectoriels)
            DrawFaceButtonPart(padR, AnchorY, DiagBtn.Y, isPs, sx, sy, faceTex, glowTex);
            DrawFaceButtonPart(padR, AnchorX, DiagBtn.X, isPs, sx, sy, faceTex, glowTex);
            DrawFaceButtonPart(padR, AnchorB, DiagBtn.B, isPs, sx, sy, faceTex, glowTex);
            DrawFaceButtonPart(padR, AnchorA, DiagBtn.A, isPs, sx, sy, faceTex, glowTex);

            // 11. Ondes concentriques SVG en expansion
            for (int i = 0; i < Ripples.Count; i++)
            {
                SvgRipple rp = Ripples[i];
                float u = Mathf.Clamp01(rp.Age / rp.MaxAge);
                float ease = 1f - (1f - u) * (1f - u);
                float rad = Mathf.Lerp(9f, rp.MaxRadius, ease) * sx;
                float a = (1f - u) * (1f - u) * 0.85f;
                Vector2 pt = ToRectPt(padR, rp.Uv);
                GUI.color = new Color(rp.Col.r, rp.Col.g, rp.Col.b, a);
                GUI.DrawTexture(new Rect(pt.x - rad, pt.y - rad, rad * 2f, rad * 2f), ringTex);
            }

            GUI.color = prev;
        }

        private static void DrawTriggerPart(Rect padR, Vector2 uv, float press, float sx, float sy, Texture2D tex)
        {
            Vector2 pt = ToRectPt(padR, uv);
            float w = 64f * sx;
            float h = 30f * sy;
            float pressDrop = press * 5.0f * sy;
            Color col = Color.Lerp(GameCatalog.Hex("#2e2242"), GameCatalog.Hex("#d896ff"), press * 0.85f);
            GUI.color = col;
            GUI.DrawTexture(new Rect(pt.x - w * 0.5f, pt.y - h * 0.5f + pressDrop, w, h), tex);
        }

        private static void DrawBumperPart(Rect padR, Vector2 uv, float press, string label, float sx, float sy, Texture2D tex)
        {
            Vector2 pt = ToRectPt(padR, uv);
            float w = 102f * sx;
            float h = 30f * sy;
            float pressDrop = press * 3.8f * sy;
            Color col = Color.Lerp(GameCatalog.Hex("#473763"), GameCatalog.Hex("#d896ff"), press * 0.88f);
            GUI.color = col;
            GUI.DrawTexture(new Rect(pt.x - w * 0.5f, pt.y - h * 0.5f + pressDrop, w, h), tex);
            DrawOnPadGlyph(new Vector2(pt.x, pt.y + pressDrop), label, press > 0.25f, Color.white);
        }

        private static void DrawPillPart(Rect padR, Vector2 uv, float press, float sx, float sy, Texture2D tex, Texture2D glowTex)
        {
            Vector2 pt = ToRectPt(padR, uv);
            float pressY = press * 2.0f * sy;
            if (press > 0.05f)
            {
                float gs = 40f * sx;
                GUI.color = new Color(0.95f, 0.80f, 0.44f, 0.45f * press);
                GUI.DrawTexture(new Rect(pt.x - gs * 0.5f, pt.y - gs * 0.5f, gs, gs), glowTex);
            }
            float scale = 1f - press * 0.08f;
            float w = 36f * sx * scale;
            float h = 19f * sy * scale;
            GUI.color = Color.Lerp(GameCatalog.Hex("#4c3c6b"), GameCatalog.Hex("#fde047"), press * 0.88f);
            GUI.DrawTexture(new Rect(pt.x - w * 0.5f, pt.y - h * 0.5f + pressY, w, h), tex);
        }

        private static void DrawAnimatedDpad(Rect padR, float sx, float sy, Texture2D dpadTex, Texture2D armTex, Texture2D glowTex, float now)
        {
            Vector2 pDP = ToRectPt(padR, AnchorDpad);
            float up = PressT[(int)DiagBtn.DpadUp];
            float right = PressT[(int)DiagBtn.DpadRight];
            float down = PressT[(int)DiagBtn.DpadDown];
            float left = PressT[(int)DiagBtn.DpadLeft];
            float any = Mathf.Max(Mathf.Max(up, right), Mathf.Max(down, left));

            Vector2 tilt = new Vector2((right - left) * 2.0f * sx, (down - up) * 2.0f * sy);
            Vector2 c = pDP + tilt;

            if (any > 0.05f)
            {
                float gs = (56f + 6f * Mathf.Sin(now * 10f)) * sx;
                GUI.color = new Color(0.40f, 0.90f, 0.98f, 0.35f * any);
                GUI.DrawTexture(new Rect(c.x - gs * 0.5f, c.y - gs * 0.5f, gs, gs), glowTex);
            }

            float crossS = 54f * sx;
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(c.x - crossS * 0.5f, c.y - crossS * 0.5f, crossS, crossS), dpadTex);

            float armS = 14.5f * sx;
            float armOff = 14.5f * sx;
            Color cyan = GameCatalog.Hex("#67e8f9");
            if (up > 0.05f)
            {
                GUI.color = new Color(cyan.r, cyan.g, cyan.b, 0.92f * up);
                GUI.DrawTexture(new Rect(c.x - armS * 0.5f, c.y - armOff - armS * 0.5f, armS, armS), armTex);
            }
            if (right > 0.05f)
            {
                GUI.color = new Color(cyan.r, cyan.g, cyan.b, 0.92f * right);
                GUI.DrawTexture(new Rect(c.x + armOff - armS * 0.5f, c.y - armS * 0.5f, armS, armS), armTex);
            }
            if (down > 0.05f)
            {
                GUI.color = new Color(cyan.r, cyan.g, cyan.b, 0.92f * down);
                GUI.DrawTexture(new Rect(c.x - armS * 0.5f, c.y + armOff - armS * 0.5f, armS, armS), armTex);
            }
            if (left > 0.05f)
            {
                GUI.color = new Color(cyan.r, cyan.g, cyan.b, 0.92f * left);
                GUI.DrawTexture(new Rect(c.x - armOff - armS * 0.5f, c.y - armS * 0.5f, armS, armS), armTex);
            }
        }

        private static void DrawFaceButtonPart(Rect padR, Vector2 uv, DiagBtn btn, bool isPs, float sx, float sy, Texture2D faceTex, Texture2D glowTex)
        {
            Vector2 pt = ToRectPt(padR, uv);
            float press = PressT[(int)btn];
            Color accent = GetColorFor(btn, isPs);

            if (press > 0.05f)
            {
                float gs = (42f + 6f * press) * sx;
                GUI.color = new Color(accent.r, accent.g, accent.b, 0.52f * press);
                GUI.DrawTexture(new Rect(pt.x - gs * 0.5f, pt.y - gs * 0.5f, gs, gs), glowTex);
            }

            float scale = 1f - press * 0.11f;
            float pressY = press * 2.2f * sy;
            float btnS = 28.5f * sx * scale;
            Vector2 drawC = new Vector2(pt.x, pt.y + pressY);

            Color fill = isPs
                ? Color.Lerp(GameCatalog.Hex("#2a223b"), accent, 0.26f + press * 0.65f)
                : Color.Lerp(accent * 0.80f, Color.Lerp(accent, Color.white, 0.45f), press);
            fill.a = 1f;
            GUI.color = fill;
            GUI.DrawTexture(new Rect(drawC.x - btnS * 0.5f, drawC.y - btnS * 0.5f, btnS, btnS), faceTex);

            if (isPs)
            {
                Texture2D sym = btn == DiagBtn.Y ? GetPsTriangleTex()
                              : (btn == DiagBtn.X ? GetPsSquareTex()
                              : (btn == DiagBtn.B ? GetPsCircleTex() : GetPsCrossTex()));
                float symS = 16.5f * sx * scale;
                GUI.color = Color.Lerp(accent, Color.white, 0.35f + press * 0.65f);
                GUI.DrawTexture(new Rect(drawC.x - symS * 0.5f, drawC.y - symS * 0.5f, symS, symS), sym);
            }
            else
            {
                string glyph = btn == DiagBtn.Y ? "Y" : (btn == DiagBtn.X ? "X" : (btn == DiagBtn.B ? "B" : "A"));
                DrawOnPadGlyph(drawC, glyph, press > 0.25f, Color.white);
            }
        }

        /// <summary>
        /// Version compacte de la manette SVG animee pour le badge du tutoriel en jeu.
        /// Bitmask : 1=Stick gauche, 2=A, 4=B+LB/RB, 8=X/Y, 16=Select, 32=Start.
        /// </summary>
        public static void DrawMiniAnimatedGamepad(Rect area, int highlightMask, float alpha)
        {
            if (alpha <= 0.01f || area.width < 12f || area.height < 12f) return;

            float aspect = (float)TexW / TexH;
            float w = area.width;
            float h = w / aspect;
            if (h > area.height)
            {
                h = area.height;
                w = h * aspect;
            }
            float now = Time.unscaledTime;
            float bob = Mathf.Sin(now * 3.8f) * 1.1f;
            Rect r = new Rect(area.x + (area.width - w) * 0.5f, area.y + (area.height - h) * 0.5f + bob, w, h);

            float sx = r.width / TexW;
            float sy = r.height / TexH;
            bool isPs = CrimsonGamepad.IsPlayStation;
            float pulse = 0.5f + 0.5f * Mathf.Sin(now * 6.5f);

            bool hiStick = (highlightMask & 1) != 0;
            bool hiA = (highlightMask & 2) != 0;
            bool hiDash = (highlightMask & 4) != 0;
            bool hiXY = (highlightMask & 8) != 0;
            bool hiSel = (highlightMask & 16) != 0;
            bool hiStart = (highlightMask & 32) != 0;

            Color prev = GUI.color;
            Color gold = GameCatalog.Hex("#fde047");

            // Bumpers
            DrawMiniPart(r, AnchorLB, 102f * sx, 30f * sy, hiDash ? pulse * 2.5f * sy : 0f,
                hiDash ? Color.Lerp(GameCatalog.Hex("#c084fc"), gold, pulse) : GameCatalog.Hex("#473763"), alpha, GetBumperTexture());
            DrawMiniPart(r, AnchorRB, 102f * sx, 30f * sy, hiDash ? pulse * 2.5f * sy : 0f,
                hiDash ? Color.Lerp(GameCatalog.Hex("#c084fc"), gold, pulse) : GameCatalog.Hex("#473763"), alpha, GetBumperTexture());

            // Coque
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(r, GetGamepadShellTexture(), ScaleMode.StretchToFill);

            // Stick gauche (orbite fluide si mis en evidence)
            Vector2 lsBase = ToRectPt(r, AnchorLStick);
            Vector2 lsOff = hiStick ? new Vector2(Mathf.Cos(now * 4.5f), Mathf.Sin(now * 4.5f)) * (9f * sx) : Vector2.zero;
            float lsS = 46f * sx;
            GUI.color = (hiStick ? Color.Lerp(GameCatalog.Hex("#f2cc72"), gold, pulse) : GameCatalog.Hex("#4d3d68")) * new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(new Rect(lsBase.x + lsOff.x - lsS * 0.5f, lsBase.y + lsOff.y - lsS * 0.5f, lsS, lsS), GetStickCapTexture());

            // D-Pad
            Vector2 pDP = ToRectPt(r, AnchorDpad);
            float dpS = 54f * sx;
            GUI.color = new Color(1f, 1f, 1f, alpha * 0.9f);
            GUI.DrawTexture(new Rect(pDP.x - dpS * 0.5f, pDP.y - dpS * 0.5f, dpS, dpS), GetDpadCrossTexture());

            // Select / Start
            DrawMiniPart(r, AnchorSelect, 36f * sx, 19f * sy, hiSel ? pulse * 1.6f * sy : 0f,
                hiSel ? gold : GameCatalog.Hex("#4c3c6b"), alpha, GetPillTexture());
            DrawMiniPart(r, AnchorStart, 36f * sx, 19f * sy, hiStart ? pulse * 1.6f * sy : 0f,
                hiStart ? gold : GameCatalog.Hex("#4c3c6b"), alpha, GetPillTexture());

            // Face buttons
            DrawMiniPart(r, AnchorY, 28f * sx, 28f * sy, hiXY ? pulse * 1.8f * sy : 0f,
                hiXY ? gold : GetColorFor(DiagBtn.Y, isPs) * 0.65f, alpha, GetFaceBtnTexture());
            DrawMiniPart(r, AnchorX, 28f * sx, 28f * sy, hiXY ? pulse * 1.8f * sy : 0f,
                hiXY ? gold : GetColorFor(DiagBtn.X, isPs) * 0.65f, alpha, GetFaceBtnTexture());
            DrawMiniPart(r, AnchorB, 28f * sx, 28f * sy, hiDash ? pulse * 1.8f * sy : 0f,
                hiDash ? gold : GetColorFor(DiagBtn.B, isPs) * 0.65f, alpha, GetFaceBtnTexture());
            DrawMiniPart(r, AnchorA, 28f * sx, 28f * sy, hiA ? pulse * 1.8f * sy : 0f,
                hiA ? gold : GetColorFor(DiagBtn.A, isPs) * 0.65f, alpha, GetFaceBtnTexture());

            // Onde concentrique SVG sur la cible du tutoriel
            Vector2 rippleUv = hiStick ? AnchorLStick : (hiA ? AnchorA : (hiDash ? AnchorB : (hiXY ? AnchorX : (hiSel ? AnchorSelect : AnchorStart))));
            float wave = Mathf.Repeat(now * 1.35f, 1f);
            float rad = Mathf.Lerp(10f, 34f, wave) * sx;
            Vector2 rpPt = ToRectPt(r, rippleUv);
            GUI.color = new Color(gold.r, gold.g, gold.b, (1f - wave) * (1f - wave) * 0.92f * alpha);
            GUI.DrawTexture(new Rect(rpPt.x - rad, rpPt.y - rad, rad * 2f, rad * 2f), GetRingTex());

            GUI.color = prev;
        }

        private static void DrawMiniPart(Rect r, Vector2 uv, float w, float h, float dropY, Color col, float alpha, Texture2D tex)
        {
            Vector2 pt = ToRectPt(r, uv);
            GUI.color = new Color(col.r, col.g, col.b, alpha);
            GUI.DrawTexture(new Rect(pt.x - w * 0.5f, pt.y - h * 0.5f + dropY, w, h), tex);
        }

        private static Vector2 ToRectPt(Rect r, Vector2 uv)
        {
            return new Vector2(r.x + r.width * uv.x, r.y + r.height * uv.y);
        }

        private static void DrawOnPadGlyph(Vector2 pt, string txt, bool active, Color col)
        {
            Color prev = GUI.color;
            GUI.color = active ? GameCatalog.Hex("#fef08a") : col;
            GUI.Label(new Rect(pt.x - 14f, pt.y - 9f, 28f, 18f), txt, _glyphStyle);
            GUI.color = prev;
        }

        private static void DrawLeaderLine(Vector2 from, Vector2 to, Color col, float act, float now, Texture2D whiteTex, Texture2D dotTex)
        {
            Color prev = GUI.color;
            float a = Mathf.Lerp(0.55f, 1.0f, act);
            float thick = Mathf.Lerp(1.4f, 2.5f, act);

            float y0 = Mathf.Min(from.y, to.y);
            float h = Mathf.Abs(to.y - from.y);

            if (act > 0.1f)
            {
                GUI.color = new Color(col.r, col.g, col.b, 0.30f * act);
                GUI.DrawTexture(new Rect(to.x - 3f, y0, 6f, h), whiteTex);
            }

            GUI.color = new Color(col.r, col.g, col.b, a);
            GUI.DrawTexture(new Rect(to.x - thick * 0.5f, y0, thick, h), whiteTex);

            if (act > 0.15f && h > 4f)
            {
                for (int k = 0; k < 2; k++)
                {
                    float u = Mathf.Repeat(now * 1.45f + k * 0.5f, 1f);
                    float py = Mathf.Lerp(to.y, from.y, u);
                    float pr = 3.2f + 1.0f * act;
                    GUI.color = new Color(1f, 0.97f, 0.84f, act * Mathf.Sin(u * Mathf.PI));
                    GUI.DrawTexture(new Rect(to.x - pr, py - pr, pr * 2f, pr * 2f), dotTex);
                }
            }

            float dotR = Mathf.Lerp(3.0f, 4.8f, act);
            GUI.color = Color.Lerp(col, Color.white, act * 0.45f);
            GUI.DrawTexture(new Rect(to.x - dotR, to.y - dotR, dotR * 2f, dotR * 2f), dotTex);
            GUI.color = prev;
        }

        private static void DrawElbowLine(Vector2 from, Vector2 to, Color col, float act, float now, Texture2D whiteTex, Texture2D dotTex)
        {
            Color prev = GUI.color;
            float a = Mathf.Lerp(0.55f, 1.0f, act);
            float thick = Mathf.Lerp(1.4f, 2.5f, act);

            float midX = Mathf.Lerp(from.x, to.x, 0.52f);
            Vector2 p0 = to;
            Vector2 p1 = new Vector2(midX, to.y);
            Vector2 p2 = new Vector2(midX, from.y);
            Vector2 p3 = from;

            if (act > 0.1f)
            {
                GUI.color = new Color(col.r, col.g, col.b, 0.28f * act);
                DrawAxisSegment(p0, p1, 5.5f, whiteTex);
                DrawAxisSegment(p1, p2, 5.5f, whiteTex);
                DrawAxisSegment(p2, p3, 5.5f, whiteTex);
            }

            GUI.color = new Color(col.r, col.g, col.b, a);
            DrawAxisSegment(p0, p1, thick, whiteTex);
            DrawAxisSegment(p1, p2, thick, whiteTex);
            DrawAxisSegment(p2, p3, thick, whiteTex);

            if (act > 0.15f)
            {
                float d0 = Vector2.Distance(p0, p1);
                float d1 = Vector2.Distance(p1, p2);
                float d2 = Vector2.Distance(p2, p3);
                float total = Mathf.Max(1f, d0 + d1 + d2);
                for (int k = 0; k < 2; k++)
                {
                    float u = Mathf.Repeat(now * 1.35f + k * 0.5f, 1f);
                    float dist = u * total;
                    Vector2 sp;
                    if (dist <= d0) sp = Vector2.Lerp(p0, p1, d0 > 0.01f ? dist / d0 : 0f);
                    else if (dist <= d0 + d1) sp = Vector2.Lerp(p1, p2, d1 > 0.01f ? (dist - d0) / d1 : 0f);
                    else sp = Vector2.Lerp(p2, p3, d2 > 0.01f ? (dist - d0 - d1) / d2 : 0f);

                    float pr = 3.2f + 1.0f * act;
                    GUI.color = new Color(1f, 0.97f, 0.84f, act * Mathf.Sin(u * Mathf.PI));
                    GUI.DrawTexture(new Rect(sp.x - pr, sp.y - pr, pr * 2f, pr * 2f), dotTex);
                }
            }

            float dotR = Mathf.Lerp(3.0f, 4.8f, act);
            GUI.color = Color.Lerp(col, Color.white, act * 0.45f);
            GUI.DrawTexture(new Rect(to.x - dotR, to.y - dotR, dotR * 2f, dotR * 2f), dotTex);
            GUI.color = prev;
        }

        private static void DrawAxisSegment(Vector2 a, Vector2 b, float thick, Texture2D whiteTex)
        {
            if (Mathf.Abs(a.y - b.y) < 0.5f)
            {
                float x0 = Mathf.Min(a.x, b.x);
                GUI.DrawTexture(new Rect(x0, a.y - thick * 0.5f, Mathf.Abs(b.x - a.x), thick), whiteTex);
            }
            else
            {
                float y0 = Mathf.Min(a.y, b.y);
                GUI.DrawTexture(new Rect(a.x - thick * 0.5f, y0, thick, Mathf.Abs(b.y - a.y)), whiteTex);
            }
        }

        private static void DrawCalloutCard(
            Rect r,
            string badge,
            string action,
            string kbHint,
            Color accent,
            float act,
            GUIStyle cardStyle,
            Texture2D whiteTex)
        {
            Color prev = GUI.color;
            bool active = act > 0.2f;

            if (act > 0.05f)
            {
                float pad = 2.0f + act * 1.5f;
                GUI.color = new Color(accent.r, accent.g, accent.b, 0.24f * act);
                GUI.DrawTexture(new Rect(r.x - pad, r.y - pad, r.width + pad * 2f, r.height + pad * 2f), whiteTex);
            }

            GUI.color = Color.Lerp(new Color(1f, 1f, 1f, 0.94f), new Color(1f, 0.97f, 0.88f, 1f), act);
            GUI.Box(r, GUIContent.none, cardStyle);

            GUI.color = Color.Lerp(accent, GameCatalog.Hex("#fde047"), act * 0.65f);
            GUI.DrawTexture(new Rect(r.x, r.y + 2f, Mathf.Lerp(3f, 4.5f, act), r.height - 4f), whiteTex);
            if (act > 0.05f)
            {
                GUI.color = new Color(accent.r, accent.g, accent.b, 0.26f * act);
                GUI.DrawTexture(new Rect(r.x + 3f, r.y + 1f, r.width - 4f, r.height - 2f), whiteTex);
                GUI.color = new Color(accent.r, accent.g, accent.b, 0.72f * act);
                GUI.DrawTexture(new Rect(r.x, r.y, r.width, 1.5f), whiteTex);
                GUI.DrawTexture(new Rect(r.x, r.yMax - 1.5f, r.width, 1.5f), whiteTex);
            }

            Rect tagR = new Rect(r.x + 7f, r.y + (r.height - 19f) * 0.5f, 30f, 19f);
            GUI.color = new Color(accent.r, accent.g, accent.b, Mathf.Lerp(0.28f, 0.96f, act));
            GUI.DrawTexture(tagR, whiteTex);
            GUI.color = active ? new Color(0.08f, 0.04f, 0.10f, 1f) : Color.Lerp(accent, Color.white, 0.45f);
            GUI.Label(tagR, badge, _btnTagStyle);

            float tx = tagR.xMax + 6f;
            float tw = r.xMax - tx - 5f;
            GUI.color = Color.Lerp(GameCatalog.Hex("#f5e6e8"), GameCatalog.Hex("#fef08a"), act);
            GUI.Label(new Rect(tx, r.y + 2f, tw, r.height * 0.54f), action, _calloutTitleStyle);

            GUI.color = Color.Lerp(GameCatalog.Hex("#bfa3b3"), GameCatalog.Hex("#f5e6e8"), act * 0.55f);
            GUI.Label(new Rect(tx, r.y + r.height * 0.48f, tw, r.height * 0.48f), kbHint, _calloutSubStyle);

            GUI.color = prev;
        }
    }
}
