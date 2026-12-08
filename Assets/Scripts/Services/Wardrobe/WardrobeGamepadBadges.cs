using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Mini indicateurs vectoriels SDF (Retina) de touches manette adaptes automatiquement
    /// a la manette detectee (Xbox, PlayStation DualSense/DS4, Steam Deck) pour l'Armoire du Chateau.
    /// Zero emoji : symboles vectoriels purs (Croix/Rond/Carre/Triangle ou A/B/X/Y, L1/R1/L2/R2 ou LB/RB/LT/RT).
    /// </summary>
    internal static class WardrobeGamepadBadges
    {
        public enum BadgeKind
        {
            South,   // Xbox A / PS Cross
            East,    // Xbox B / PS Circle
            West,    // Xbox X / PS Square
            North,   // Xbox Y / PS Triangle
            LB,      // Xbox LB / PS L1 / Deck L1
            RB,      // Xbox RB / PS R1 / Deck R1
            LT,      // Xbox LT / PS L2 / Deck L2
            RT,      // Xbox RT / PS R2 / Deck R2
            Select,  // Xbox View / PS Touchpad
            Start    // Xbox MENU / PS OPT
        }

        private static GUIStyle _faceLetterStyle;
        private static GUIStyle _shoulderTextStyle;
        private static GUIStyle _pillTextStyle;

        private static readonly Color ColXboxA = GameCatalog.Hex("#22c55e");
        private static readonly Color ColXboxB = GameCatalog.Hex("#ef4444");
        private static readonly Color ColXboxX = GameCatalog.Hex("#3b82f6");
        private static readonly Color ColXboxY = GameCatalog.Hex("#eab308");

        private static readonly Color ColPsBody = GameCatalog.Hex("#231c36");
        private static readonly Color ColPsCross = GameCatalog.Hex("#60a5fa");
        private static readonly Color ColPsCircle = GameCatalog.Hex("#f87171");
        private static readonly Color ColPsSquare = GameCatalog.Hex("#f472b6");
        private static readonly Color ColPsTriangle = GameCatalog.Hex("#2dd4bf");

        private static readonly Color ColBumperFill = GameCatalog.Hex("#473763");
        private static readonly Color ColTriggerFill = GameCatalog.Hex("#3b2c56");
        private static readonly Color ColGold = GameCatalog.Hex("#fde047");
        private static readonly Color ColCream = GameCatalog.Hex("#f5ecee");

        private static void EnsureStyles()
        {
            if (_faceLetterStyle != null) return;
            Font font = PixelSpriteFactory.GetGothicFont("CrimsonPro-Bold");

            _faceLetterStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 10,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                clipping = TextClipping.Overflow,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0),
                fontStyle = font != null ? FontStyle.Normal : FontStyle.Bold,
                font = font
            };
            _faceLetterStyle.normal.textColor = Color.white;

            _shoulderTextStyle = new GUIStyle(_faceLetterStyle) { fontSize = 8 };
            _pillTextStyle = new GUIStyle(_faceLetterStyle) { fontSize = 8 };
        }

        public static bool ShouldShowGamepadBadges(bool usingGamepad)
        {
            return usingGamepad || CrimsonGamepad.IsConnected;
        }

        public static float MeasureWidth(BadgeKind kind, float height)
        {
            switch (kind)
            {
                case BadgeKind.South:
                case BadgeKind.East:
                case BadgeKind.West:
                case BadgeKind.North:
                    return height;
                case BadgeKind.LB:
                case BadgeKind.RB:
                    return Mathf.Round(height * 1.55f);
                case BadgeKind.LT:
                case BadgeKind.RT:
                    return Mathf.Round(height * 1.38f);
                case BadgeKind.Select:
                    return CrimsonGamepad.IsPlayStation ? Mathf.Round(height * 1.55f) : Mathf.Round(height * 1.15f);
                case BadgeKind.Start:
                    return Mathf.Round(height * 1.85f);
                default:
                    return height;
            }
        }

        /// <summary>
        /// Dessine le mini badge manette adapte au profil detecte (PlayStation / Xbox / Steam Deck)
        /// centre dans le rectangle fourni.
        /// </summary>
        public static void DrawBadge(Rect rect, BadgeKind kind, Texture2D whiteTex, float alpha = 1f)
        {
            if (alpha <= 0.01f || rect.width < 4f || rect.height < 4f) return;
            EnsureStyles();

            InputPromptProfile profile = CrimsonInputPrompt.ResolveGamepadOnly(0);
            bool isPs = profile == InputPromptProfile.PlayStation;
            bool isDeck = profile == InputPromptProfile.SteamDeck;
            bool liveHeld = IsBadgeHeld(kind);
            Color prev = GUI.color;

            switch (kind)
            {
                case BadgeKind.South:
                case BadgeKind.East:
                case BadgeKind.West:
                case BadgeKind.North:
                    DrawFaceBadge(rect, kind, isPs, liveHeld, alpha);
                    break;

                case BadgeKind.LB:
                case BadgeKind.RB:
                {
                    string lbl = (isPs || isDeck)
                        ? (kind == BadgeKind.LB ? "L1" : "R1")
                        : (kind == BadgeKind.LB ? "LB" : "RB");
                    DrawShoulderBadge(rect, lbl, isTrigger: false, liveHeld, alpha);
                    break;
                }

                case BadgeKind.LT:
                case BadgeKind.RT:
                {
                    string lbl = (isPs || isDeck)
                        ? (kind == BadgeKind.LT ? "L2" : "R2")
                        : (kind == BadgeKind.LT ? "LT" : "RT");
                    DrawShoulderBadge(rect, lbl, isTrigger: true, liveHeld, alpha);
                    break;
                }

                case BadgeKind.Select:
                    DrawSelectBadge(rect, isPs, liveHeld, whiteTex, alpha);
                    break;

                case BadgeKind.Start:
                {
                    string lbl = isPs ? "OPT" : "MENU";
                    DrawMiniPillBadge(rect, lbl, liveHeld, whiteTex, alpha);
                    break;
                }
            }

            GUI.color = prev;
        }

        public static void DrawFocusFrame(Rect r, Texture2D whiteTex, Color accent)
        {
            if (whiteTex == null) return;
            Color prev = GUI.color;
            float pulse = 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 7.5f);
            GUI.color = new Color(accent.r, accent.g, accent.b, 0.20f * pulse);
            GUI.DrawTexture(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), whiteTex);

            GUI.color = Color.Lerp(accent, ColGold, 0.35f * pulse);
            const float bw = 2f;
            GUI.DrawTexture(new Rect(r.x - 1f, r.y - 1f, r.width + 2f, bw), whiteTex);
            GUI.DrawTexture(new Rect(r.x - 1f, r.yMax - bw + 1f, r.width + 2f, bw), whiteTex);
            GUI.DrawTexture(new Rect(r.x - 1f, r.y - 1f, bw, r.height + 2f), whiteTex);
            GUI.DrawTexture(new Rect(r.xMax - bw + 1f, r.y - 1f, bw, r.height + 2f), whiteTex);
            GUI.color = prev;
        }

        private static bool IsBadgeHeld(BadgeKind kind)
        {
            switch (kind)
            {
                case BadgeKind.South: return CrimsonGamepad.GetButton(PadButton.A);
                case BadgeKind.East: return CrimsonGamepad.GetButton(PadButton.B);
                case BadgeKind.West: return CrimsonGamepad.GetButton(PadButton.X);
                case BadgeKind.North: return CrimsonGamepad.GetButton(PadButton.Y);
                case BadgeKind.LB: return CrimsonGamepad.GetButton(PadButton.LB);
                case BadgeKind.RB: return CrimsonGamepad.GetButton(PadButton.RB);
                case BadgeKind.LT: return CrimsonGamepad.GetButton(PadButton.LT);
                case BadgeKind.RT: return CrimsonGamepad.GetButton(PadButton.RT);
                case BadgeKind.Select: return CrimsonGamepad.GetButton(PadButton.Select);
                case BadgeKind.Start: return CrimsonGamepad.GetButton(PadButton.Start);
                default: return false;
            }
        }

        private static void DrawFaceBadge(Rect rect, BadgeKind kind, bool isPs, bool held, float alpha)
        {
            float sz = Mathf.Min(rect.width, rect.height);
            Rect sq = new Rect(
                rect.x + (rect.width - sz) * 0.5f,
                rect.y + (rect.height - sz) * 0.5f,
                sz, sz);

            Color bodyCol;
            Color glyphCol;
            string xboxLetter;
            Texture2D psSym;

            switch (kind)
            {
                case BadgeKind.South:
                    bodyCol = isPs ? ColPsBody : ColXboxA;
                    glyphCol = isPs ? ColPsCross : Color.white;
                    xboxLetter = "A";
                    psSym = TutorialInputPromptTextures.GetPsCrossTex();
                    break;
                case BadgeKind.East:
                    bodyCol = isPs ? ColPsBody : ColXboxB;
                    glyphCol = isPs ? ColPsCircle : Color.white;
                    xboxLetter = "B";
                    psSym = TutorialInputPromptTextures.GetPsCircleTex();
                    break;
                case BadgeKind.West:
                    bodyCol = isPs ? ColPsBody : ColXboxX;
                    glyphCol = isPs ? ColPsSquare : Color.white;
                    xboxLetter = "X";
                    psSym = TutorialInputPromptTextures.GetPsSquareTex();
                    break;
                default:
                    bodyCol = isPs ? ColPsBody : ColXboxY;
                    glyphCol = isPs ? ColPsTriangle : new Color(0.10f, 0.06f, 0.04f, 1f);
                    xboxLetter = "Y";
                    psSym = TutorialInputPromptTextures.GetPsTriangleTex();
                    break;
            }

            if (held)
            {
                bodyCol = Color.Lerp(bodyCol, ColGold, 0.42f);
                if (isPs) glyphCol = Color.Lerp(glyphCol, Color.white, 0.45f);
            }

            Texture2D circleTex = TutorialInputPromptTextures.GetFaceButtonTex();
            if (circleTex != null)
            {
                GUI.color = new Color(bodyCol.r, bodyCol.g, bodyCol.b, alpha);
                GUI.DrawTexture(sq, circleTex, ScaleMode.ScaleToFit, true);
            }

            if (isPs && psSym != null)
            {
                float symSz = sz * 0.62f;
                Rect symR = new Rect(
                    sq.x + (sz - symSz) * 0.5f,
                    sq.y + (sz - symSz) * 0.5f - 0.5f,
                    symSz, symSz);
                GUI.color = new Color(glyphCol.r, glyphCol.g, glyphCol.b, alpha);
                GUI.DrawTexture(symR, psSym, ScaleMode.ScaleToFit, true);
            }
            else
            {
                _faceLetterStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(sz * 0.60f), 8, 12);
                GUI.color = new Color(glyphCol.r, glyphCol.g, glyphCol.b, alpha);
                GUI.Label(new Rect(sq.x, sq.y - 0.5f, sq.width, sq.height), xboxLetter, _faceLetterStyle);
            }
        }

        private static void DrawShoulderBadge(Rect rect, string label, bool isTrigger, bool held, float alpha)
        {
            Texture2D tex = isTrigger
                ? TutorialInputPromptTextures.GetPromptTriggerTex()
                : TutorialInputPromptTextures.GetPromptBumperTex();
            Color fill = isTrigger ? ColTriggerFill : ColBumperFill;
            if (held) fill = Color.Lerp(fill, ColGold, 0.55f);

            if (tex != null)
            {
                GUI.color = new Color(fill.r, fill.g, fill.b, alpha);
                GUI.DrawTexture(rect, tex, ScaleMode.StretchToFill, true);
            }

            _shoulderTextStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(rect.height * 0.54f), 8, 11);
            Color txtCol = held ? new Color(0.10f, 0.05f, 0.06f, alpha) : new Color(ColCream.r, ColCream.g, ColCream.b, alpha);
            GUI.color = txtCol;
            GUI.Label(new Rect(rect.x, rect.y - 0.5f, rect.width, rect.height), label, _shoulderTextStyle);
        }

        private static void DrawSelectBadge(Rect rect, bool isPs, bool held, Texture2D whiteTex, float alpha)
        {
            if (isPs)
            {
                Texture2D padTex = TutorialInputPromptTextures.GetPsTouchpadTex();
                Texture2D ledTex = TutorialInputPromptTextures.GetPsTouchpadLedTex();
                Color fill = held ? Color.Lerp(ColPsBody, ColGold, 0.45f) : ColPsBody;
                if (padTex != null)
                {
                    GUI.color = new Color(fill.r, fill.g, fill.b, alpha);
                    GUI.DrawTexture(rect, padTex, ScaleMode.ScaleToFit, true);
                }
                if (ledTex != null)
                {
                    Color ledCol = held ? ColGold : ColPsCross;
                    GUI.color = new Color(ledCol.r, ledCol.g, ledCol.b, alpha);
                    GUI.DrawTexture(rect, ledTex, ScaleMode.ScaleToFit, true);
                }
            }
            else
            {
                if (whiteTex != null)
                {
                    Color bg = held ? Color.Lerp(ColBumperFill, ColGold, 0.45f) : new Color(0.18f, 0.13f, 0.27f, 0.96f);
                    GUI.color = new Color(bg.r, bg.g, bg.b, alpha);
                    GUI.DrawTexture(rect, whiteTex);
                    GUI.color = new Color(0.86f, 0.72f, 0.42f, 0.75f * alpha);
                    GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, 1f), whiteTex);
                    GUI.DrawTexture(new Rect(rect.x, rect.yMax - 1f, rect.width, 1f), whiteTex);
                    GUI.DrawTexture(new Rect(rect.x, rect.y, 1f, rect.height), whiteTex);
                    GUI.DrawTexture(new Rect(rect.xMax - 1f, rect.y, 1f, rect.height), whiteTex);
                }
                Texture2D viewTex = TutorialInputPromptTextures.GetViewWindowsTex();
                if (viewTex != null)
                {
                    float s = Mathf.Min(rect.width, rect.height) * 0.78f;
                    Rect iconR = new Rect(rect.x + (rect.width - s) * 0.5f, rect.y + (rect.height - s) * 0.5f, s, s);
                    Color ic = held ? new Color(0.10f, 0.05f, 0.06f, alpha) : new Color(ColCream.r, ColCream.g, ColCream.b, alpha);
                    GUI.color = ic;
                    GUI.DrawTexture(iconR, viewTex, ScaleMode.ScaleToFit, true);
                }
            }
        }

        private static void DrawMiniPillBadge(Rect rect, string label, bool held, Texture2D whiteTex, float alpha)
        {
            if (whiteTex != null)
            {
                Color bg = held ? Color.Lerp(ColBumperFill, ColGold, 0.48f) : new Color(0.22f, 0.16f, 0.32f, 0.96f);
                GUI.color = new Color(bg.r, bg.g, bg.b, alpha);
                GUI.DrawTexture(rect, whiteTex);
                GUI.color = new Color(0.90f, 0.74f, 0.42f, 0.80f * alpha);
                GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, 1f), whiteTex);
                GUI.DrawTexture(new Rect(rect.x, rect.yMax - 1f, rect.width, 1f), whiteTex);
                GUI.DrawTexture(new Rect(rect.x, rect.y, 1f, rect.height), whiteTex);
                GUI.DrawTexture(new Rect(rect.xMax - 1f, rect.y, 1f, rect.height), whiteTex);
            }
            _pillTextStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(rect.height * 0.54f), 8, 10);
            GUI.color = held ? new Color(0.10f, 0.05f, 0.06f, alpha) : new Color(ColCream.r, ColCream.g, ColCream.b, alpha);
            GUI.Label(new Rect(rect.x, rect.y - 0.5f, rect.width, rect.height), label, _pillTextStyle);
        }
    }
}
