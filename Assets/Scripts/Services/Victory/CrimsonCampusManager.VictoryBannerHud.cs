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

            // 1. Gothic banner tailored to the active live ending (with Act 2 royal title reveal)
            if (t >= 0.25f)
            {
                float appear = Mathf.Clamp01((t - 0.25f) / 0.55f);
                float appearEase = 1f - Mathf.Pow(1f - appear, 3f);
                float fadeOut = t > _victoryAwakeningDuration - 0.25f
                    ? Mathf.Clamp01(1f - (t - (_victoryAwakeningDuration - 0.25f)) / 0.55f)
                    : 1f;
                float alpha = appearEase * fadeOut;

                if (alpha > 0.005f)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(t * 4.4f);
                    float cx = UiW * 0.5f;
                    float bannerW = Mathf.Min(UiW - 36f * scale, 760f * scale);
                    float bannerH = 126f * scale;
                    float slideY = Mathf.Lerp(-24f * scale, 0f, appearEase);
                    float bannerY = Mathf.Clamp(UiH * 0.10f, 36f * scale, 102f * scale) + slideY;
                    Rect bandRect = new Rect(cx - bannerW * 0.5f, bannerY, bannerW, bannerH);

                    bool isSolarDaylight = _activeVictoryEnding == VictoryEndingKind.BallroomSolarAscension && t >= 4.10f;
                    Color accent = isSolarDaylight ? VictoryBannerGold : VictoryBannerCrimson;

                    // Soft dark ink-velvet horizontal ribbon behind calligraphy for high contrast
                    GUI.color = new Color(VictoryBannerInk.r, VictoryBannerInk.g, VictoryBannerInk.b, 0.76f * alpha);
                    GUI.DrawTexture(new Rect(bandRect.x, bandRect.y + 8f * scale, bandRect.width, bandRect.height - 16f * scale), _whiteTex);

                    // Outer glow bloom around banner
                    GUI.color = new Color(accent.r, accent.g, accent.b, (0.26f + 0.14f * pulse) * alpha);
                    GUI.DrawTexture(new Rect(bandRect.x - 10f * scale, bandRect.y + 2f * scale, bandRect.width + 20f * scale, bandRect.height - 4f * scale), _whiteTex);

                    // Expanding horizontal rules + central golden diamond (top & bottom)
                    float lineHalfW = (bannerW * 0.45f) * appearEase;
                    float diamond = 7.5f * scale;
                    DrawVictoryOrnamentLine(cx, bandRect.y + 11f * scale, lineHalfW, diamond, alpha, pulse, scale);
                    DrawVictoryOrnamentLine(cx, bandRect.yMax - 11f * scale, lineHalfW * 0.82f, diamond * 0.85f, alpha, pulse, scale);

                    _victoryBannerTitleStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(40f * scale), 22, 54);
                    _victoryBannerSubStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(17.0f * scale), 12, 23);

                    GetVictoryBannerCopy(t, out string title, out string subtitle);

                    Rect titleRect = new Rect(bandRect.x + 12f * scale, bandRect.y + 22f * scale, bandRect.width - 24f * scale, 54f * scale);

                    // Soft halo + dark ink shadow + luminous cream-gold main calligraphy
                    GUI.color = new Color(accent.r, accent.g, accent.b, (0.65f + 0.20f * pulse) * alpha);
                    GUI.Label(new Rect(titleRect.x, titleRect.y + 2.5f * scale, titleRect.width, titleRect.height), title, _victoryBannerTitleStyle);
                    GUI.color = new Color(0.05f, 0.01f, 0.03f, 0.90f * alpha);
                    GUI.Label(new Rect(titleRect.x + 1.8f * scale, titleRect.y + 2.0f * scale, titleRect.width, titleRect.height), title, _victoryBannerTitleStyle);
                    GUI.color = Color.Lerp(VictoryBannerCream, VictoryBannerGold, (isSolarDaylight ? 0.65f : 0.36f) + 0.22f * pulse) * new Color(1f, 1f, 1f, alpha);
                    GUI.Label(titleRect, title, _victoryBannerTitleStyle);

                    float subAppear = Mathf.Clamp01((t - 0.55f) / 0.45f);
                    float subAlpha = subAppear * alpha;
                    if (subAlpha > 0.01f)
                    {
                        Rect subRect = new Rect(bandRect.x + 28f * scale, titleRect.yMax + 2f * scale, bandRect.width - 56f * scale, 32f * scale);
                        GUI.color = new Color(0.05f, 0.01f, 0.03f, 0.85f * subAlpha);
                        GUI.Label(new Rect(subRect.x + 1.2f * scale, subRect.y + 1.2f * scale, subRect.width, subRect.height), subtitle, _victoryBannerSubStyle);
                        GUI.color = new Color(0.98f, 0.88f, 0.86f, 0.95f * subAlpha);
                        GUI.Label(subRect, subtitle, _victoryBannerSubStyle);
                    }
                }
            }

            // 2. Smooth curtain transition into storybook (main) or Victory overlay (extra maps)
            if (t >= _victoryAwakeningDuration)
            {
                float u = Mathf.Clamp01((t - _victoryAwakeningDuration) / VictoryTransitionFadeDuration);
                float smoothU = u * u * (3f - 2f * u);
                Color startCol = _activeVictoryEnding == VictoryEndingKind.BallroomSolarAscension
                    ? new Color(0.95f, 0.78f, 0.36f, 1f)
                    : new Color(0.32f, 0.02f, 0.07f, 1f);
                Color curtain = Color.Lerp(startCol, VictoryCurtainLeather, Mathf.Clamp01((u - 0.22f) / 0.78f));
                GUI.color = new Color(curtain.r, curtain.g, curtain.b, smoothU);
                GUI.DrawTexture(new Rect(0f, 0f, UiW, UiH), _whiteTex);
            }

            GUI.color = prevColor;
        }

        private void GetVictoryBannerCopy(float t, out string title, out string subtitle)
        {
            switch (_activeVictoryEnding)
            {
                case VictoryEndingKind.MorganaKingCoronation:
                    if (t >= 4.95f)
                    {
                        title = CrimsonLoc.Pick("Le Roi des Vampires", "The Vampire King", "El Rey de los Vampiros");
                        subtitle = CrimsonLoc.Pick(
                            "Couronne et Cape Royale debloquees — votre peuple celebre son souverain",
                            "Royal Crown & Cape unlocked — your kin celebrate their sovereign",
                            "Corona y Capa Real desbloqueadas — tu pueblo celebra a su rey");
                    }
                    else
                    {
                        title = CrimsonLoc.Pick("La lune s'est revelee", "The Moon Has Revealed Itself", "La luna se ha revelado");
                        subtitle = CrimsonLoc.Pick(
                            "Morgana est vaincue — votre chateau surgit des profondeurs",
                            "Morgana is vanquished — your vampire castle rises from the earth",
                            "Morgana ha caido — tu castillo de vampiros emerge del piso");
                    }
                    break;

                case VictoryEndingKind.CloisterBloodFountains:
                    title = CrimsonLoc.Pick("Sortilege des Fontaines Brise", "Fountain Curse Shattered", "Hechizo de las Fuentes Roto");
                    subtitle = t >= 2.25f
                        ? CrimsonLoc.Pick(
                            "Nightmare rejoint votre quete ! (+5% de Sang sur toutes les cartes)",
                            "Nightmare joins your side! (+5% Blood across all maps)",
                            "Nightmare se une a ti! (+5% de Sangre en todos los mapas)")
                        : CrimsonLoc.Pick(
                            "L'eau benite se change en sang pourpre — les vampires celebrent !",
                            "Holy water turns crimson red — the vampires rejoice!",
                            "El agua bendita se vuelve roja — los vampiros celebran!");
                    break;

                case VictoryEndingKind.AlleysBlackRoses:
                    title = CrimsonLoc.Pick("Sortilege des Piques Brise", "Spike Curse Shattered", "Hechizo de los Picos Roto");
                    subtitle = t >= 2.45f
                        ? CrimsonLoc.Pick(
                            "Escorte de Chauves-Souris debloquee ! (+3% Vitesse sur toutes les cartes)",
                            "Bat Entourage unlocked! (+3% Speed across all maps)",
                            "Sequito de Murcielagos desbloqueado! (+3% Velocidad en todos los mapas)")
                        : CrimsonLoc.Pick(
                            "Le bois vole en eclats — des roses noires fleurissent sur les ruelles !",
                            "The wood shatters — black roses bloom across the floor!",
                            "La madera se parte en pedazos — brotan rosas negras del piso!");
                    break;

                default: // BallroomSolarAscension
                    if (t >= 4.15f)
                    {
                        title = CrimsonLoc.Pick("Souverain du Jour et de la Nuit", "Lord of Day and Night", "Soberano del Dia y la Noche");
                        subtitle = CrimsonLoc.Pick(
                            "Costume Dore Gothique debloque — meme le soleil ne peut plus vous bruler !",
                            "Golden Gothic Suit unlocked — now you can walk even in broad daylight!",
                            "Traje Dorado Gotico desbloqueado — ahora puedes caminar incluso de dia!");
                    }
                    else
                    {
                        title = CrimsonLoc.Pick("Dernier Sortilege : Le Soleil", "Final Curse: The Sun", "Ultimo Hechizo: El Sol");
                        subtitle = CrimsonLoc.Pick(
                            "Vous absorbez les rayons solaires dans les airs...",
                            "You absorb the lethal solar rays in mid-air...",
                            "Absorbes los rayos del sol en el aire...");
                    }
                    break;
            }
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
