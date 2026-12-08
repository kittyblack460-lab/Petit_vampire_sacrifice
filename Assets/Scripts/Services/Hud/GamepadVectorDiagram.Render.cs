using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Rendu temps reel des pieces mobiles SVG de la manette (Xbox, DualSense, Steam Deck),
    /// version compacte animee pour le tutoriel, lignes vectorielles animees a impulsions
    /// lumineuses et cartes d'action.
    /// </summary>
    public static partial class GamepadVectorDiagram
    {
        private static void DrawAnimatedSvgController(Rect padR, InputPromptProfile profile, float now, Texture2D whiteTex)
        {
            Color prev = GUI.color;
            float sx = padR.width / TexW;
            float sy = padR.height / TexH;

            DiagramAnchors anchors = GetAnchors(profile);
            bool isPs = profile == InputPromptProfile.PlayStation;
            bool isDeck = profile == InputPromptProfile.SteamDeck;
            bool useL1R1 = isPs || isDeck;

            Texture2D shellTex = GetShellTextureFor(profile);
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

            // 2. Gachettes LT/RT ou L2/R2 (derriere la coque, coulissent vers le bas a l'appui)
            DrawTriggerPart(padR, anchors.LT, anchors.TriggerW, anchors.TriggerH, PressT[(int)DiagBtn.LT], useL1R1 ? "L2" : "LT", sx, sy, trigTex);
            DrawTriggerPart(padR, anchors.RT, anchors.TriggerW, anchors.TriggerH, PressT[(int)DiagBtn.RT], useL1R1 ? "R2" : "RT", sx, sy, trigTex);

            // 3. Bumpers LB/RB ou L1/R1 (s'enfoncent vers la coque a l'appui)
            DrawBumperPart(padR, anchors.LB, anchors.BumperW, anchors.BumperH, PressT[(int)DiagBtn.LB], useL1R1 ? "L1" : "LB", sx, sy, bumpTex);
            DrawBumperPart(padR, anchors.RB, anchors.BumperW, anchors.BumperH, PressT[(int)DiagBtn.RB], useL1R1 ? "R1" : "RB", sx, sy, bumpTex);

            // 4. Coque principale vectorielle SDF (Xbox / DualSense / Steam Deck)
            GUI.color = Color.white;
            GUI.DrawTexture(padR, shellTex, ScaleMode.StretchToFill);

            // 4b. Sur Steam Deck : lueur cramoisie gothique animee dans l'ecran portable central
            if (anchors.HasScreen)
            {
                DrawSteamDeckScreenGlow(padR, anchors.ScreenUvRect, now, 0.24f + 0.30f * _crestFlash, 1f, glowTex, whiteTex);
            }

            // 5. Rubis gothique central qui respire et s'illumine a chaque impulsion
            Vector2 pCrest = ToRectPt(padR, anchors.Crest);
            float crestBeat = 0.5f + 0.5f * Mathf.Sin(now * 3.6f);
            float crestScale = 1f + 0.08f * crestBeat + 0.18f * _crestFlash;
            float glowS = (anchors.CrestSize * 1.45f) * sx * crestScale;
            GUI.color = new Color(0.96f, 0.16f, 0.36f, 0.28f + 0.24f * crestBeat + 0.42f * _crestFlash);
            GUI.DrawTexture(new Rect(pCrest.x - glowS * 0.5f, pCrest.y - glowS * 0.5f, glowS, glowS), glowTex);
            float rubyS = anchors.CrestSize * sx * crestScale;
            GUI.color = Color.Lerp(Color.white, GameCatalog.Hex("#fde047"), _crestFlash * 0.45f);
            GUI.DrawTexture(new Rect(pCrest.x - rubyS * 0.5f, pCrest.y - rubyS * 0.5f, rubyS, rubyS), rubyTex);

            // 6. Stick gauche anime (se deplace reellement dans son puits !)
            Vector2 pLS = ToRectPt(padR, anchors.LStick);
            float lsPress = PressT[(int)DiagBtn.LStick];
            float maxTravel = (11.5f * (anchors.LStickSize / 46f)) * sx;
            Vector2 stickCenter = pLS + new Vector2(_animStick.x * maxTravel, -_animStick.y * maxTravel);
            if (lsPress > 0.05f)
            {
                float haloS = (anchors.LStickSize * 1.35f + 8f * Mathf.Sin(now * 9f)) * sx;
                GUI.color = new Color(0.96f, 0.80f, 0.44f, 0.34f * lsPress);
                GUI.DrawTexture(new Rect(stickCenter.x - haloS * 0.5f, stickCenter.y - haloS * 0.5f, haloS, haloS), glowTex);
            }
            float lsSize = anchors.LStickSize * sx * (1f + 0.05f * lsPress);
            GUI.color = Color.Lerp(GameCatalog.Hex("#4d3d68"), GameCatalog.Hex("#f5d68a"), lsPress * 0.65f);
            GUI.DrawTexture(new Rect(stickCenter.x - lsSize * 0.5f, stickCenter.y - lsSize * 0.5f, lsSize, lsSize), stickTex);
            DrawOnPadGlyph(stickCenter, "L", lsPress > 0.25f, GameCatalog.Hex("#f5e6e8"), isDeck);

            // 7. Stick droit (decoratif)
            Vector2 pRS = ToRectPt(padR, anchors.RStick);
            float rsSize = anchors.RStickSize * sx;
            GUI.color = GameCatalog.Hex("#2e2440");
            GUI.DrawTexture(new Rect(pRS.x - rsSize * 0.5f, pRS.y - rsSize * 0.5f, rsSize, rsSize), stickTex);

            // 8. Croix directionnelle (D-Pad) avec bras individuels qui s'illuminent et basculent
            DrawAnimatedDpad(padR, anchors.Dpad, anchors.DpadSize, sx, sy, dpadTex, armTex, glowTex, now);

            // 9. Select (Pave Tactile sur PlayStation, bouton View sur Xbox/Steam Deck) & Start (Options / Menu)
            if (anchors.HasTouchpad)
            {
                DrawPsTouchpadPart(padR, anchors.Select, PressT[(int)DiagBtn.Select], sx, sy, now, whiteTex, glowTex);
            }
            else
            {
                DrawPillPart(padR, anchors.Select, anchors.PillW, anchors.PillH, PressT[(int)DiagBtn.Select], sx, sy, pillTex, glowTex, drawViewIcon: true, whiteTex);
            }
            DrawPillPart(padR, anchors.Start, anchors.PillW, anchors.PillH, PressT[(int)DiagBtn.Start], sx, sy, pillTex, glowTex, drawViewIcon: false, whiteTex);

            // 10. Boutons facade (Xbox colores, DualSense symboles SDF, Steam Deck anthracite graves + anneau or)
            DrawFaceButtonPart(padR, anchors.Y, anchors.FaceBtnSize, DiagBtn.Y, profile, sx, sy, faceTex, glowTex, ringTex);
            DrawFaceButtonPart(padR, anchors.X, anchors.FaceBtnSize, DiagBtn.X, profile, sx, sy, faceTex, glowTex, ringTex);
            DrawFaceButtonPart(padR, anchors.B, anchors.FaceBtnSize, DiagBtn.B, profile, sx, sy, faceTex, glowTex, ringTex);
            DrawFaceButtonPart(padR, anchors.A, anchors.FaceBtnSize, DiagBtn.A, profile, sx, sy, faceTex, glowTex, ringTex);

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

        private static void DrawSteamDeckScreenGlow(
            Rect padR,
            Rect screenUv,
            float now,
            float intensity,
            float alpha,
            Texture2D glowTex,
            Texture2D whiteTex)
        {
            Rect scrR = new Rect(
                padR.x + padR.width * screenUv.x,
                padR.y + padR.height * screenUv.y,
                padR.width * screenUv.width,
                padR.height * screenUv.height);
            float pulse = 0.72f + 0.28f * Mathf.Sin(now * 3.2f);
            float a = Mathf.Clamp01(intensity * pulse) * alpha;
            GUI.color = new Color(0.86f, 0.14f, 0.34f, a);
            GUI.DrawTexture(scrR, glowTex, ScaleMode.StretchToFill);

            if (whiteTex != null && scrR.width > 24f)
            {
                GUI.color = new Color(0.96f, 0.36f, 0.52f, 0.38f * pulse * alpha);
                GUI.DrawTexture(new Rect(scrR.x + 2f, scrR.y + 1f, scrR.width - 4f, 1.2f), whiteTex);
                GUI.DrawTexture(new Rect(scrR.x + 2f, scrR.yMax - 2.2f, scrR.width - 4f, 1.2f), whiteTex);
            }
        }

        private static void DrawTriggerPart(Rect padR, Vector2 uv, float baseW, float baseH, float press, string label, float sx, float sy, Texture2D tex)
        {
            Vector2 pt = ToRectPt(padR, uv);
            float w = baseW * sx;
            float h = baseH * sy;
            float pressDrop = press * 5.0f * sy;
            Color col = Color.Lerp(GameCatalog.Hex("#2e2242"), GameCatalog.Hex("#d896ff"), press * 0.85f);
            GUI.color = col;
            GUI.DrawTexture(new Rect(pt.x - w * 0.5f, pt.y - h * 0.5f + pressDrop, w, h), tex);
            if (!string.IsNullOrEmpty(label) && h >= 13f)
            {
                DrawOnPadGlyph(new Vector2(pt.x, pt.y - h * 0.14f + pressDrop), label, press > 0.25f, new Color(0.88f, 0.80f, 0.96f, 0.82f), small: true);
            }
        }

        private static void DrawBumperPart(Rect padR, Vector2 uv, float baseW, float baseH, float press, string label, float sx, float sy, Texture2D tex)
        {
            Vector2 pt = ToRectPt(padR, uv);
            float w = baseW * sx;
            float h = baseH * sy;
            float pressDrop = press * 3.8f * sy;
            Color col = Color.Lerp(GameCatalog.Hex("#473763"), GameCatalog.Hex("#d896ff"), press * 0.88f);
            GUI.color = col;
            GUI.DrawTexture(new Rect(pt.x - w * 0.5f, pt.y - h * 0.5f + pressDrop, w, h), tex);
            DrawOnPadGlyph(new Vector2(pt.x, pt.y + pressDrop), label, press > 0.25f, Color.white, baseH < 26f);
        }

        private static void DrawPsTouchpadPart(
            Rect padR,
            Vector2 uv,
            float press,
            float sx,
            float sy,
            float now,
            Texture2D whiteTex,
            Texture2D glowTex)
        {
            Vector2 pt = ToRectPt(padR, uv);
            float pressY = press * 2.2f * sy;
            float scale = 1f - press * 0.045f;
            float w = 96f * sx * scale;
            float h = 46f * sy * scale;

            if (press > 0.05f)
            {
                float gw = 118f * sx;
                float gh = 64f * sy;
                GUI.color = new Color(0.98f, 0.82f, 0.44f, 0.44f * press);
                GUI.DrawTexture(new Rect(pt.x - gw * 0.5f, pt.y - gh * 0.5f, gw, gh), glowTex);
            }

            Color padFill = Color.Lerp(GameCatalog.Hex("#3a2d54"), GameCatalog.Hex("#f5d68a"), press * 0.72f);
            GUI.color = padFill;
            GUI.DrawTexture(new Rect(pt.x - w * 0.5f, pt.y - h * 0.5f + pressY, w, h), GetPsTouchpadTexture());

            // Barre lumineuse LED superieure DualSense (bleue/cramoisie au repos, doree brillante a l'appui)
            float ledPulse = 0.72f + 0.28f * Mathf.Sin(now * 4.4f);
            Color ledCol = Color.Lerp(GameCatalog.Hex("#60a5fa"), GameCatalog.Hex("#fde047"), press);
            if (whiteTex != null)
            {
                float ledW = w * 0.62f;
                float ledH = Mathf.Max(2.0f, 3.0f * sy);
                float ledY = pt.y - h * 0.34f + pressY;
                GUI.color = new Color(ledCol.r, ledCol.g, ledCol.b, (0.45f + 0.55f * press) * ledPulse);
                GUI.DrawTexture(new Rect(pt.x - ledW * 0.5f, ledY, ledW, ledH), whiteTex);
            }
        }

        private static void DrawPillPart(
            Rect padR,
            Vector2 uv,
            float baseW,
            float baseH,
            float press,
            float sx,
            float sy,
            Texture2D tex,
            Texture2D glowTex,
            bool drawViewIcon,
            Texture2D whiteTex)
        {
            Vector2 pt = ToRectPt(padR, uv);
            float pressY = press * 2.0f * sy;
            if (press > 0.05f)
            {
                float gs = (baseW * 1.15f) * sx;
                GUI.color = new Color(0.95f, 0.80f, 0.44f, 0.45f * press);
                GUI.DrawTexture(new Rect(pt.x - gs * 0.5f, pt.y - gs * 0.5f, gs, gs), glowTex);
            }
            float scale = 1f - press * 0.08f;
            float w = baseW * sx * scale;
            float h = baseH * sy * scale;
            GUI.color = Color.Lerp(GameCatalog.Hex("#4c3c6b"), GameCatalog.Hex("#fde047"), press * 0.88f);
            GUI.DrawTexture(new Rect(pt.x - w * 0.5f, pt.y - h * 0.5f + pressY, w, h), tex);

            if (drawViewIcon && h >= 8f)
            {
                float icS = Mathf.Min(w * 0.72f, h * 0.88f);
                GUI.color = press > 0.25f ? new Color(0.10f, 0.05f, 0.14f, 0.95f) : new Color(0.96f, 0.92f, 1f, 0.85f);
                GUI.DrawTexture(new Rect(pt.x - icS * 0.5f, pt.y - icS * 0.5f + pressY, icS, icS), GetViewIconTexture());
            }
            else if (!drawViewIcon && whiteTex != null && w >= 12f)
            {
                // 3 petites barres Menu / Options
                float bw = w * 0.44f;
                float bh = Mathf.Max(1.0f, h * 0.11f);
                float gap = Mathf.Max(1.6f, h * 0.22f);
                GUI.color = press > 0.25f ? new Color(0.10f, 0.05f, 0.14f, 0.95f) : new Color(0.96f, 0.92f, 1f, 0.80f);
                for (int k = -1; k <= 1; k++)
                {
                    GUI.DrawTexture(new Rect(pt.x - bw * 0.5f, pt.y + pressY + k * gap - bh * 0.5f, bw, bh), whiteTex);
                }
            }
        }

        private static void DrawAnimatedDpad(
            Rect padR,
            Vector2 dpadUv,
            float baseSize,
            float sx,
            float sy,
            Texture2D dpadTex,
            Texture2D armTex,
            Texture2D glowTex,
            float now)
        {
            Vector2 pDP = ToRectPt(padR, dpadUv);
            float up = PressT[(int)DiagBtn.DpadUp];
            float right = PressT[(int)DiagBtn.DpadRight];
            float down = PressT[(int)DiagBtn.DpadDown];
            float left = PressT[(int)DiagBtn.DpadLeft];
            float any = Mathf.Max(Mathf.Max(up, right), Mathf.Max(down, left));

            float sizeScale = baseSize / 54f;
            Vector2 tilt = new Vector2((right - left) * 2.0f * sizeScale * sx, (down - up) * 2.0f * sizeScale * sy);
            Vector2 c = pDP + tilt;

            if (any > 0.05f)
            {
                float gs = (baseSize * 1.05f + 6f * Mathf.Sin(now * 10f)) * sx;
                GUI.color = new Color(0.40f, 0.90f, 0.98f, 0.35f * any);
                GUI.DrawTexture(new Rect(c.x - gs * 0.5f, c.y - gs * 0.5f, gs, gs), glowTex);
            }

            float crossS = baseSize * sx;
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(c.x - crossS * 0.5f, c.y - crossS * 0.5f, crossS, crossS), dpadTex);

            float armS = 14.5f * sizeScale * sx;
            float armOff = 14.5f * sizeScale * sx;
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

        private static void DrawFaceButtonPart(
            Rect padR,
            Vector2 uv,
            float baseBtnSize,
            DiagBtn btn,
            InputPromptProfile profile,
            float sx,
            float sy,
            Texture2D faceTex,
            Texture2D glowTex,
            Texture2D ringTex)
        {
            Vector2 pt = ToRectPt(padR, uv);
            float press = PressT[(int)btn];
            bool isPs = profile == InputPromptProfile.PlayStation;
            bool isDeck = profile == InputPromptProfile.SteamDeck;
            Color accent = GetColorFor(btn, profile);
            Color gold = GameCatalog.Hex("#f2cc72");

            if (press > 0.05f)
            {
                Color glowCol = isDeck ? GameCatalog.Hex("#fde047") : accent;
                float gs = (baseBtnSize * 1.48f + 6f * press) * sx;
                GUI.color = new Color(glowCol.r, glowCol.g, glowCol.b, 0.52f * press);
                GUI.DrawTexture(new Rect(pt.x - gs * 0.5f, pt.y - gs * 0.5f, gs, gs), glowTex);
            }

            float scale = 1f - press * 0.11f;
            float pressY = press * 2.2f * sy;
            float btnS = baseBtnSize * sx * scale;
            Vector2 drawC = new Vector2(pt.x, pt.y + pressY);

            Color fill;
            if (isPs)
            {
                fill = Color.Lerp(GameCatalog.Hex("#2a223b"), accent, 0.26f + press * 0.65f);
            }
            else if (isDeck)
            {
                // Steam Deck : boutons sombres anthracite graves a lettre blanche + anneau dore
                fill = Color.Lerp(GameCatalog.Hex("#252230"), GameCatalog.Hex("#473d58"), press * 0.85f);
            }
            else
            {
                fill = Color.Lerp(accent * 0.80f, Color.Lerp(accent, Color.white, 0.45f), press);
            }
            fill.a = 1f;
            GUI.color = fill;
            GUI.DrawTexture(new Rect(drawC.x - btnS * 0.5f, drawC.y - btnS * 0.5f, btnS, btnS), faceTex);

            if (isDeck)
            {
                float ringS = btnS * 1.12f;
                Color ringCol = Color.Lerp(gold, GameCatalog.Hex("#fde047"), press);
                GUI.color = new Color(ringCol.r, ringCol.g, ringCol.b, Mathf.Lerp(0.32f, 0.96f, press));
                GUI.DrawTexture(new Rect(drawC.x - ringS * 0.5f, drawC.y - ringS * 0.5f, ringS, ringS), ringTex);
            }

            if (isPs)
            {
                Texture2D sym = btn == DiagBtn.Y ? GetPsTriangleTex()
                              : (btn == DiagBtn.X ? GetPsSquareTex()
                              : (btn == DiagBtn.B ? GetPsCircleTex() : GetPsCrossTex()));
                float symS = (baseBtnSize * 0.58f) * sx * scale;
                GUI.color = Color.Lerp(accent, Color.white, 0.35f + press * 0.65f);
                GUI.DrawTexture(new Rect(drawC.x - symS * 0.5f, drawC.y - symS * 0.5f, symS, symS), sym);
            }
            else
            {
                string glyph = btn == DiagBtn.Y ? "Y" : (btn == DiagBtn.X ? "X" : (btn == DiagBtn.B ? "B" : "A"));
                DrawOnPadGlyph(drawC, glyph, press > 0.25f, Color.white, isDeck);
            }
        }

        /// <summary>
        /// Version compacte de la manette SVG animee pour le badge du tutoriel en jeu.
        /// Utilise le profil manette courant et le bitmask non-chevauchant.
        /// </summary>
        public static void DrawMiniAnimatedGamepad(Rect area, int highlightMask, float alpha)
        {
            DrawMiniAnimatedGamepad(area, highlightMask, alpha, ResolveGamepadProfile(), null);
        }

        /// <summary>
        /// Version compacte multi-profils (Xbox / PlayStation / Steam Deck) de la manette SVG animee.
        /// Bitmask : 1=Stick gauche, 2=A/Croix, 4=B/Rond, 8=X/Carre, 16=Select/View/Pave Tactile,
        /// 32=Start/Menu/Options, 64=LB+RB (L1+R1), 128=LT+RT (L2+R2), 256=Y/Triangle, 512=D-Pad Gauche+Droite.
        /// </summary>
        public static void DrawMiniAnimatedGamepad(
            Rect area,
            int highlightMask,
            float alpha,
            InputPromptProfile profile,
            Vector2? stickDirOverride = null)
        {
            if (alpha <= 0.01f || area.width < 12f || area.height < 12f) return;

            InputPromptProfile padProfile = profile == InputPromptProfile.KeyboardMouse
                ? ResolveGamepadProfile()
                : profile;
            DiagramAnchors anchors = GetAnchors(padProfile);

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
            float pulse = 0.5f + 0.5f * Mathf.Sin(now * 6.5f);

            bool hiStick = (highlightMask & 1) != 0;
            bool hiA = (highlightMask & 2) != 0;
            bool hiB = (highlightMask & 4) != 0;
            bool hiX = (highlightMask & 8) != 0;
            bool hiSel = (highlightMask & 16) != 0;
            bool hiStart = (highlightMask & 32) != 0;
            bool hiBumpers = (highlightMask & 64) != 0;
            bool hiTriggers = (highlightMask & 128) != 0;
            bool hiY = (highlightMask & 256) != 0;
            bool hiDpadLR = (highlightMask & 512) != 0;

            Color prev = GUI.color;
            Color gold = GameCatalog.Hex("#fde047");
            Texture2D ringTex = GetRingTex();

            // Gachettes LT / RT (L2 / R2)
            Color trigCol = hiTriggers ? Color.Lerp(GameCatalog.Hex("#c084fc"), gold, pulse) : GameCatalog.Hex("#2e2242");
            float trigDrop = hiTriggers ? pulse * 3.2f * sy : 0f;
            DrawMiniPart(r, anchors.LT, anchors.TriggerW * sx, anchors.TriggerH * sy, trigDrop, trigCol, alpha, GetTriggerTexture());
            DrawMiniPart(r, anchors.RT, anchors.TriggerW * sx, anchors.TriggerH * sy, trigDrop, trigCol, alpha, GetTriggerTexture());

            // Bumpers LB / RB (L1 / R1)
            Color bumpCol = hiBumpers ? Color.Lerp(GameCatalog.Hex("#c084fc"), gold, pulse) : GameCatalog.Hex("#473763");
            float bumpDrop = hiBumpers ? pulse * 2.5f * sy : 0f;
            DrawMiniPart(r, anchors.LB, anchors.BumperW * sx, anchors.BumperH * sy, bumpDrop, bumpCol, alpha, GetBumperTexture());
            DrawMiniPart(r, anchors.RB, anchors.BumperW * sx, anchors.BumperH * sy, bumpDrop, bumpCol, alpha, GetBumperTexture());

            // Coque adaptee au profil (Xbox / DualSense / Steam Deck)
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(r, GetShellTextureFor(padProfile), ScaleMode.StretchToFill);

            // Lueur cramoisie de l'ecran central sur Steam Deck
            if (anchors.HasScreen)
            {
                DrawSteamDeckScreenGlow(r, anchors.ScreenUvRect, now, highlightMask != 0 ? 0.42f : 0.22f, alpha, GetSoftGlowTex(), null);
            }

            // Stick gauche (oscille dans la direction cible si fournie, sinon orbite 360)
            Vector2 lsBase = ToRectPt(r, anchors.LStick);
            Vector2 lsOff = Vector2.zero;
            if (hiStick)
            {
                float travel = (9.5f * (anchors.LStickSize / 46f)) * sx;
                if (stickDirOverride.HasValue && stickDirOverride.Value.sqrMagnitude > 0.0001f)
                {
                    Vector2 dir = stickDirOverride.Value.normalized;
                    float osc = 0.20f + 0.80f * (0.5f + 0.5f * Mathf.Sin(now * 5.4f));
                    lsOff = new Vector2(dir.x, -dir.y) * (osc * travel * 1.15f);
                }
                else
                {
                    lsOff = new Vector2(Mathf.Cos(now * 4.5f), Mathf.Sin(now * 4.5f)) * travel;
                }
            }
            float lsS = anchors.LStickSize * sx;
            Color lsCol = hiStick ? Color.Lerp(GameCatalog.Hex("#f2cc72"), gold, pulse) : GameCatalog.Hex("#4d3d68");
            GUI.color = new Color(lsCol.r, lsCol.g, lsCol.b, alpha);
            GUI.DrawTexture(new Rect(lsBase.x + lsOff.x - lsS * 0.5f, lsBase.y + lsOff.y - lsS * 0.5f, lsS, lsS), GetStickCapTexture());

            // Stick droit discret
            Vector2 rsBase = ToRectPt(r, anchors.RStick);
            float rsS = anchors.RStickSize * sx;
            Color rsCol = GameCatalog.Hex("#2e2440");
            GUI.color = new Color(rsCol.r, rsCol.g, rsCol.b, alpha);
            GUI.DrawTexture(new Rect(rsBase.x - rsS * 0.5f, rsBase.y - rsS * 0.5f, rsS, rsS), GetStickCapTexture());

            // D-Pad (+ alternance Gauche/Droite si bit 512)
            Vector2 pDP = ToRectPt(r, anchors.Dpad);
            float dpS = anchors.DpadSize * sx;
            float dpTiltX = hiDpadLR ? Mathf.Sin(now * 6.0f) * 2.0f * sx : 0f;
            GUI.color = new Color(1f, 1f, 1f, alpha * 0.92f);
            GUI.DrawTexture(new Rect(pDP.x + dpTiltX - dpS * 0.5f, pDP.y - dpS * 0.5f, dpS, dpS), GetDpadCrossTexture());
            if (hiDpadLR)
            {
                bool rightPhase = Mathf.Sin(now * 6.0f) >= 0f;
                float armS = (anchors.DpadSize * 0.30f) * sx;
                float armOff = (anchors.DpadSize * 0.27f) * sx * (rightPhase ? 1f : -1f);
                Color cyan = Color.Lerp(GameCatalog.Hex("#67e8f9"), gold, pulse * 0.5f);
                GUI.color = new Color(cyan.r, cyan.g, cyan.b, alpha * 0.95f);
                GUI.DrawTexture(new Rect(pDP.x + dpTiltX + armOff - armS * 0.5f, pDP.y - armS * 0.5f, armS, armS), GetDpadArmTexture());
            }

            // Select (Pave Tactile DualSense ou View) & Start (Options / Menu)
            if (anchors.HasTouchpad)
            {
                Color tpCol = hiSel ? Color.Lerp(GameCatalog.Hex("#60a5fa"), gold, pulse) : GameCatalog.Hex("#3a2d54");
                DrawMiniPart(r, anchors.Select, 96f * sx, 46f * sy, hiSel ? pulse * 1.8f * sy : 0f, tpCol, alpha, GetPsTouchpadTexture());
            }
            else
            {
                DrawMiniPart(r, anchors.Select, anchors.PillW * sx, anchors.PillH * sy, hiSel ? pulse * 1.6f * sy : 0f,
                    hiSel ? gold : GameCatalog.Hex("#4c3c6b"), alpha, GetPillTexture());
            }
            DrawMiniPart(r, anchors.Start, anchors.PillW * sx, anchors.PillH * sy, hiStart ? pulse * 1.6f * sy : 0f,
                hiStart ? gold : GameCatalog.Hex("#4c3c6b"), alpha, GetPillTexture());

            // Boutons facade (avec vrais symboles SDF sur PlayStation et anneau or sur Steam Deck)
            DrawMiniFaceBtn(r, anchors.Y, anchors.FaceBtnSize, DiagBtn.Y, padProfile, hiY, pulse, alpha, sx, sy, gold, ringTex);
            DrawMiniFaceBtn(r, anchors.X, anchors.FaceBtnSize, DiagBtn.X, padProfile, hiX, pulse, alpha, sx, sy, gold, ringTex);
            DrawMiniFaceBtn(r, anchors.B, anchors.FaceBtnSize, DiagBtn.B, padProfile, hiB, pulse, alpha, sx, sy, gold, ringTex);
            DrawMiniFaceBtn(r, anchors.A, anchors.FaceBtnSize, DiagBtn.A, padProfile, hiA, pulse, alpha, sx, sy, gold, ringTex);

            // Onde concentrique SVG sur la cible du tutoriel
            if (highlightMask != 0)
            {
                float wave = Mathf.Repeat(now * 1.35f, 1f);
                float rad = Mathf.Lerp(10f, 34f, wave) * sx;
                float ringA = (1f - wave) * (1f - wave) * 0.92f * alpha;
                GUI.color = new Color(gold.r, gold.g, gold.b, ringA);

                if (hiBumpers && !hiStick && !hiA && !hiB && !hiX && !hiY && !hiSel && !hiStart)
                {
                    Vector2 rpL = ToRectPt(r, anchors.LB);
                    Vector2 rpR = ToRectPt(r, anchors.RB);
                    GUI.DrawTexture(new Rect(rpL.x - rad, rpL.y - rad, rad * 2f, rad * 2f), ringTex);
                    GUI.DrawTexture(new Rect(rpR.x - rad, rpR.y - rad, rad * 2f, rad * 2f), ringTex);
                }
                else if (hiTriggers && !hiStick && !hiA && !hiB && !hiX && !hiY && !hiSel && !hiStart)
                {
                    Vector2 rpL = ToRectPt(r, anchors.LT);
                    Vector2 rpR = ToRectPt(r, anchors.RT);
                    GUI.DrawTexture(new Rect(rpL.x - rad, rpL.y - rad, rad * 2f, rad * 2f), ringTex);
                    GUI.DrawTexture(new Rect(rpR.x - rad, rpR.y - rad, rad * 2f, rad * 2f), ringTex);
                }
                else
                {
                    Vector2 rippleUv = hiStick ? anchors.LStick
                        : (hiA ? anchors.A
                        : (hiB ? anchors.B
                        : (hiX ? anchors.X
                        : (hiY ? anchors.Y
                        : (hiSel ? anchors.Select
                        : (hiStart ? anchors.Start
                        : (hiDpadLR ? anchors.Dpad : anchors.LB)))))));
                    Vector2 rpPt = ToRectPt(r, rippleUv);
                    GUI.DrawTexture(new Rect(rpPt.x - rad, rpPt.y - rad, rad * 2f, rad * 2f), ringTex);
                }
            }

            GUI.color = prev;
        }

        private static void DrawMiniFaceBtn(
            Rect r,
            Vector2 uv,
            float baseSize,
            DiagBtn btn,
            InputPromptProfile profile,
            bool highlighted,
            float pulse,
            float alpha,
            float sx,
            float sy,
            Color gold,
            Texture2D ringTex)
        {
            bool isPs = profile == InputPromptProfile.PlayStation;
            bool isDeck = profile == InputPromptProfile.SteamDeck;
            Color accent = GetColorFor(btn, profile);
            float dropY = highlighted ? pulse * 1.8f * sy : 0f;
            float s = baseSize * sx;

            Color fill;
            if (isPs)
            {
                fill = highlighted ? Color.Lerp(accent, gold, pulse * 0.55f) : GameCatalog.Hex("#2a223b");
            }
            else if (isDeck)
            {
                fill = highlighted ? Color.Lerp(GameCatalog.Hex("#3a334a"), gold, pulse * 0.55f) : GameCatalog.Hex("#262332");
            }
            else
            {
                fill = highlighted ? Color.Lerp(accent, gold, pulse * 0.75f) : accent * 0.68f;
            }

            Vector2 pt = ToRectPt(r, uv);
            GUI.color = new Color(fill.r, fill.g, fill.b, alpha);
            GUI.DrawTexture(new Rect(pt.x - s * 0.5f, pt.y - s * 0.5f + dropY, s, s), GetFaceBtnTexture());

            if (isDeck)
            {
                float rs = s * 1.15f;
                GUI.color = new Color(gold.r, gold.g, gold.b, (highlighted ? 0.92f : 0.30f) * alpha);
                GUI.DrawTexture(new Rect(pt.x - rs * 0.5f, pt.y - rs * 0.5f + dropY, rs, rs), ringTex);
            }

            if (isPs)
            {
                Texture2D sym = btn == DiagBtn.Y ? GetPsTriangleTex()
                              : (btn == DiagBtn.X ? GetPsSquareTex()
                              : (btn == DiagBtn.B ? GetPsCircleTex() : GetPsCrossTex()));
                float symS = s * 0.62f;
                Color symCol = highlighted ? Color.white : Color.Lerp(accent, Color.white, 0.35f);
                GUI.color = new Color(symCol.r, symCol.g, symCol.b, alpha);
                GUI.DrawTexture(new Rect(pt.x - symS * 0.5f, pt.y - symS * 0.5f + dropY, symS, symS), sym);
            }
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

        private static void DrawOnPadGlyph(Vector2 pt, string txt, bool active, Color col, bool small = false)
        {
            Color prev = GUI.color;
            GUI.color = active ? GameCatalog.Hex("#fef08a") : col;
            GUIStyle style = small && _glyphSmallStyle != null ? _glyphSmallStyle : _glyphStyle;
            GUI.Label(new Rect(pt.x - 14f, pt.y - 9f, 28f, 18f), txt, style);
            GUI.color = prev;
        }

        private static void DrawLeaderLine(Vector2 from, Vector2 to, Color col, float act, float now, Texture2D whiteTex, Texture2D dotTex)
        {
            Color prev = GUI.color;
            float a = Mathf.Lerp(0.55f, 1.0f, act);
            float thick = Mathf.Lerp(1.4f, 2.5f, act);

            if (Mathf.Abs(from.x - to.x) > 1.5f)
            {
                float midY = Mathf.Lerp(from.y, to.y, 0.48f);
                Vector2 p0 = to;
                Vector2 p1 = new Vector2(to.x, midY);
                Vector2 p2 = new Vector2(from.x, midY);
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
                        float u = Mathf.Repeat(now * 1.45f + k * 0.5f, 1f);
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
            }
            else
            {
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

            int badgeLen = string.IsNullOrEmpty(badge) ? 0 : badge.Length;
            bool compactTag = badgeLen > 4;
            float tagW = badgeLen <= 3
                ? 30f
                : Mathf.Clamp(14f + badgeLen * (compactTag ? 5.2f : 6.4f), 34f, Mathf.Min(74f, r.width * 0.44f));
            Rect tagR = new Rect(r.x + 7f, r.y + (r.height - 19f) * 0.5f, tagW, 19f);
            GUI.color = new Color(accent.r, accent.g, accent.b, Mathf.Lerp(0.28f, 0.96f, act));
            GUI.DrawTexture(tagR, whiteTex);
            GUI.color = active ? new Color(0.08f, 0.04f, 0.10f, 1f) : Color.Lerp(accent, Color.white, 0.45f);
            GUI.Label(tagR, badge, compactTag && _btnTagSmallStyle != null ? _btnTagSmallStyle : _btnTagStyle);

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
