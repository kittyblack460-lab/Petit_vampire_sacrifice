using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Responsive OnGUI overlay for the in-game victory climax ("La lune s'est revelee"):
    /// draws the gothic crimson-and-gold calligraphic banner and the smooth crimson -> sepia leather
    /// curtain fade into Page I of the Victory storybook cinematic. Zero emoji, strictly in UiW x UiH space.
    /// </summary>
    public partial class CrimsonCampusManager
    {
        private static readonly Color VictoryCurtainLeather = CatalogColors.Hex("#120b09");
        private static readonly Color VictoryBannerCrimson = CatalogColors.Hex("#d91e3a");
        private static readonly Color VictoryBannerGold = CatalogColors.Hex("#f2cc72");
        private static readonly Color VictoryBannerCream = CatalogColors.Hex("#fff3e2");
        private static readonly Color VictoryBannerInk = CatalogColors.Hex("#18070c");

        private bool _victoryBannerStylesInit;
        private GUIStyle _victoryBannerTitleStyle;
        private GUIStyle _victoryBannerSubStyle;

        private void EnsureVictoryBannerStyles()
        {
            if (_victoryBannerStylesInit && _victoryBannerTitleStyle != null && _victoryBannerSubStyle != null)
                return;

            GUIStyle baseLbl = GUI.skin != null ? GUI.skin.label : GUIStyle.none;
            Font display = _gothicDisplayFont ?? _gothicBodyBoldFont ?? (baseLbl != null ? baseLbl.font : null);
            Font body = _gothicBodyBoldFont ?? _gothicBodyFont ?? display;

            _victoryBannerTitleStyle = new GUIStyle(baseLbl)
            {
                font = display,
                fontStyle = display != null ? FontStyle.Normal : FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                clipping = TextClipping.Overflow
            };
            _victoryBannerTitleStyle.normal.textColor = Color.white;

            _victoryBannerSubStyle = new GUIStyle(baseLbl)
            {
                font = body,
                fontStyle = body != null ? FontStyle.Normal : FontStyle.Italic,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
                clipping = TextClipping.Overflow
            };
            _victoryBannerSubStyle.normal.textColor = Color.white;

            _victoryBannerStylesInit = true;
        }

        private void DrawVictorySequenceHud()
        {
            if (!IsVictorySequenceActive() || _whiteTex == null) return;
            EnsureVictoryBannerStyles();

            Color prevColor = GUI.color;
            float t = _victorySeqElapsed;
            float scale = Mathf.Clamp(UiH / 720f, 0.72f, 1.35f);

            // 1. Gothic banner "La lune s'est revelee" appearing at t = 0.25s
            if (t >= 0.25f)
            {
                float appear = Mathf.Clamp01((t - 0.25f) / 0.55f);
                float appearEase = 1f - Mathf.Pow(1f - appear, 3f);
                float fadeOut = t > VictoryAwakeningDuration - 0.25f
                    ? Mathf.Clamp01(1f - (t - (VictoryAwakeningDuration - 0.25f)) / 0.55f)
                    : 1f;
                float alpha = appearEase * fadeOut;

                if (alpha > 0.005f)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(t * 4.4f);
                    float cx = UiW * 0.5f;
                    float bannerW = Mathf.Min(UiW - 36f * scale, 740f * scale);
                    float bannerH = 126f * scale;
                    float slideY = Mathf.Lerp(-24f * scale, 0f, appearEase);
                    float bannerY = Mathf.Clamp(UiH * 0.13f, 44f * scale, 118f * scale) + slideY;
                    Rect bandRect = new Rect(cx - bannerW * 0.5f, bannerY, bannerW, bannerH);

                    // Soft dark ink-velvet horizontal ribbon behind calligraphy for high contrast
                    GUI.color = new Color(VictoryBannerInk.r, VictoryBannerInk.g, VictoryBannerInk.b, 0.74f * alpha);
                    GUI.DrawTexture(new Rect(bandRect.x, bandRect.y + 8f * scale, bandRect.width, bandRect.height - 16f * scale), _whiteTex);

                    // Crimson-gold outer glow bloom around banner
                    GUI.color = new Color(VictoryBannerCrimson.r, VictoryBannerCrimson.g, VictoryBannerCrimson.b, (0.24f + 0.12f * pulse) * alpha);
                    GUI.DrawTexture(new Rect(bandRect.x - 10f * scale, bandRect.y + 2f * scale, bandRect.width + 20f * scale, bandRect.height - 4f * scale), _whiteTex);

                    // Expanding crimson horizontal rules + central golden diamond (top & bottom)
                    float lineHalfW = (bannerW * 0.45f) * appearEase;
                    float diamond = 7.5f * scale;
                    DrawVictoryOrnamentLine(cx, bandRect.y + 11f * scale, lineHalfW, diamond, alpha, pulse, scale);
                    DrawVictoryOrnamentLine(cx, bandRect.yMax - 11f * scale, lineHalfW * 0.82f, diamond * 0.85f, alpha, pulse, scale);

                    // Main title: "La lune s'est revelee" (trilingual)
                    _victoryBannerTitleStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(42f * scale), 24, 58);
                    _victoryBannerSubStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(17.5f * scale), 12, 24);

                    string title = CrimsonLoc.Pick(
                        "La lune s'est révélée",
                        "The Moon Has Revealed Itself",
                        "La luna se ha revelado");
                    string subtitle = CrimsonLoc.Pick(
                        "La nuit éternelle s'abat — vos ennemis fuient la lune de sang",
                        "Eternal Night descends — your foes flee the Blood Moon",
                        "La noche eterna desciende — tus enemigos huyen de la luna de sangre");

                    Rect titleRect = new Rect(bandRect.x + 12f * scale, bandRect.y + 22f * scale, bandRect.width - 24f * scale, 54f * scale);

                    // Soft crimson halo + dark ink shadow + luminous cream-gold main calligraphy
                    GUI.color = new Color(VictoryBannerCrimson.r, VictoryBannerCrimson.g, VictoryBannerCrimson.b, (0.65f + 0.20f * pulse) * alpha);
                    GUI.Label(new Rect(titleRect.x, titleRect.y + 2.5f * scale, titleRect.width, titleRect.height), title, _victoryBannerTitleStyle);
                    GUI.color = new Color(0.05f, 0.01f, 0.03f, 0.90f * alpha);
                    GUI.Label(new Rect(titleRect.x + 1.8f * scale, titleRect.y + 2.0f * scale, titleRect.width, titleRect.height), title, _victoryBannerTitleStyle);
                    GUI.color = Color.Lerp(VictoryBannerCream, VictoryBannerGold, 0.36f + 0.22f * pulse) * new Color(1f, 1f, 1f, alpha);
                    GUI.Label(titleRect, title, _victoryBannerTitleStyle);

                    // Discreet subtitle fading in slightly after the title
                    float subAppear = Mathf.Clamp01((t - 0.62f) / 0.48f);
                    float subAlpha = subAppear * alpha;
                    if (subAlpha > 0.01f)
                    {
                        Rect subRect = new Rect(bandRect.x + 28f * scale, titleRect.yMax + 2f * scale, bandRect.width - 56f * scale, 32f * scale);
                        GUI.color = new Color(0.05f, 0.01f, 0.03f, 0.85f * subAlpha);
                        GUI.Label(new Rect(subRect.x + 1.2f * scale, subRect.y + 1.2f * scale, subRect.width, subRect.height), subtitle, _victoryBannerSubStyle);
                        GUI.color = new Color(0.98f, 0.84f, 0.86f, 0.94f * subAlpha);
                        GUI.Label(subRect, subtitle, _victoryBannerSubStyle);
                    }
                }
            }

            // 2. Smooth curtain transition (t = 3.70s -> 4.55s): deep crimson -> #120b09 (exact InkStoryAnimator DeskLeather)
            if (t >= VictoryAwakeningDuration)
            {
                float u = Mathf.Clamp01((t - VictoryAwakeningDuration) / VictoryTransitionFadeDuration);
                float smoothU = u * u * (3f - 2f * u);
                Color deepBlood = new Color(0.32f, 0.02f, 0.07f, 1f);
                Color curtain = Color.Lerp(deepBlood, VictoryCurtainLeather, Mathf.Clamp01((u - 0.25f) / 0.75f));
                GUI.color = new Color(curtain.r, curtain.g, curtain.b, smoothU);
                GUI.DrawTexture(new Rect(0f, 0f, UiW, UiH), _whiteTex);
            }

            GUI.color = prevColor;
        }

        private void DrawVictoryOrnamentLine(float cx, float y, float halfW, float diamond, float alpha, float pulse, float scale)
        {
            float lineH = Mathf.Max(1.5f, 2.0f * scale);
            float gap = diamond * 1.9f;
            float sideW = Mathf.Max(0f, halfW - gap);

            if (sideW > 1f)
            {
                GUI.color = new Color(VictoryBannerCrimson.r, VictoryBannerCrimson.g, VictoryBannerCrimson.b, 0.88f * alpha);
                GUI.DrawTexture(new Rect(cx - halfW, y - lineH * 0.5f, sideW, lineH), _whiteTex);
                GUI.DrawTexture(new Rect(cx + gap, y - lineH * 0.5f, sideW, lineH), _whiteTex);

                GUI.color = new Color(VictoryBannerGold.r, VictoryBannerGold.g, VictoryBannerGold.b, (0.55f + 0.25f * pulse) * alpha);
                GUI.DrawTexture(new Rect(cx - halfW + sideW * 0.28f, y - 0.5f, sideW * 0.72f, 1f), _whiteTex);
                GUI.DrawTexture(new Rect(cx + gap, y - 0.5f, sideW * 0.72f, 1f), _whiteTex);
            }

            // Central rotated gold diamond ornament
            Matrix4x4 prevMat = GUI.matrix;
            GUIUtility.RotateAroundPivot(45f, new Vector2(cx, y));
            try
            {
                GUI.color = new Color(VictoryBannerGold.r, VictoryBannerGold.g, VictoryBannerGold.b, (0.90f + 0.10f * pulse) * alpha);
                GUI.DrawTexture(new Rect(cx - diamond * 0.5f, y - diamond * 0.5f, diamond, diamond), _whiteTex);
            }
            finally
            {
                GUI.matrix = prevMat;
            }
        }
    }
}
