using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Screen-space GUI overlay: vignette, Blood Moon edge glow, crimson flash.</summary>
    internal sealed partial class AtmosphereScreenOverlay
    {
        private readonly AtmosphereContext _ctx;
        private readonly AtmosphereWeatherOverlay _weatherOverlay = new AtmosphereWeatherOverlay();

        // Cached GUI overlay textures
        private Texture2D _edgeGlowTex;
        private Texture2D _chronoRingTex;
        private Texture2D _frostEdgeTex;
        private Texture2D _flatWhiteTex;

        public AtmosphereScreenOverlay(AtmosphereContext ctx)
        {
            _ctx = ctx;
        }

        public void DrawScreenOverlay(
            bool bloodMoonActive,
            float crimsonFlashAlpha,
            int lunarSealStage = 0,
            bool eternalNight = false,
            int nightPhase = 0,
            bool solarWarning = false,
            bool holyWarning = false,
            bool invisActive = false,
            bool slowMoActive = false,
            bool freezeActive = false,
            float slowMoClockPulse = 0f,
            float victoryMoonAwakenIntensity = 0f,
            float invisTimeLeft = 0f,
            float slowMoTimeLeft = 0f,
            float freezeTimeLeft = 0f,
            float victoryDaylightIntensity = 0f,
            int morganaEclipsePhase = 0,
            float morganaEclipseIntensity = 0f,
            Color? morganaEclipseTint = null)
        {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            // Aucune interaction dans ces voiles. Les evenements tactiles et Layout
            // n'ont pas a recalculer les couleurs ni a soumettre les images.
            if (Event.current.type != EventType.Repaint) return;
#endif
            EnsureOverlayTextures();

            Color prevColor = GUI.color;
            Rect fullScreen = new Rect(0f, 0f, Screen.width, Screen.height);
            // Sur ecran Ultrawide (21:9 / 32:9), dilate legerement la largeur des halos radiaux pour eviter l'ecrasement ovale
            float aspect = Screen.width / Mathf.Max(1f, (float)Screen.height);
            float uwOverscanX = aspect > 1.95f ? Screen.width * Mathf.Clamp01((aspect - 1.95f) / 1.8f) * 0.08f : 0f;
            Rect edgeScreen = new Rect(-uwOverscanX, 0f, Screen.width + uwOverscanX * 2f, Screen.height);
            float linearOverlayScale = QualitySettings.activeColorSpace == ColorSpace.Linear ? 0.88f : 1.0f;
            float ovScale = CrimsonVfxSettings.OverlayIntensity;
            float flashScale = CrimsonVfxSettings.FlashIntensity;
            bool decorativeVfx = CrimsonVfxSettings.DecorativeFxEnabled;

            // 0. Teinte progressive des Sceaux Lunaires -> Nuit Eternelle (halo indigo-cramoisi serein)
            if (decorativeVfx && eternalNight && _flatWhiteTex != null)
            {
                float shimmer = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 1.4f);
                float nightVeil = Mathf.Lerp(1f, 0.25f, _ctx.NightShade01) * ovScale; // la nouvelle nuit est deja sombre : teinte legere
                GUI.color = new Color(0.16f, 0.06f, 0.28f, (0.14f + 0.04f * shimmer) * nightVeil);
                GUI.DrawTexture(fullScreen, _flatWhiteTex, ScaleMode.StretchToFill);
                if (_edgeGlowTex != null)
                {
                    GUI.color = new Color(0.75f, 0.58f, 0.96f, (0.18f + 0.07f * shimmer) * nightVeil);
                    GUI.DrawTexture(fullScreen, _edgeGlowTex, ScaleMode.StretchToFill);
                }
            }
            else if (decorativeVfx && lunarSealStage > 0 && _flatWhiteTex != null)
            {
                float stageT = Mathf.Clamp01(lunarSealStage / 5f);
                GUI.color = new Color(0.20f, 0.03f, 0.18f, 0.05f * stageT * ovScale);
                GUI.DrawTexture(fullScreen, _flatWhiteTex, ScaleMode.StretchToFill);
            }

            // 0b. Teinte subtile de Pre-Aube (lueur ambre/rose sur les bords a partir de 4h / Pre-Aube)
            if (decorativeVfx && !eternalNight && nightPhase >= 2 && _edgeGlowTex != null)
            {
                float dawnAlpha = (nightPhase >= 3 ? 0.16f : 0.07f) * ovScale;
                GUI.color = new Color(0.95f, 0.52f, 0.24f, dawnAlpha);
                GUI.DrawTexture(fullScreen, _edgeGlowTex, ScaleMode.StretchToFill);
            }

            // 0c. Alerte visuelle projecteur solaire ou eau benite (toujours lisible en gameplay)
            if (solarWarning && _edgeGlowTex != null)
            {
                float sp = (0.22f + 0.12f * Mathf.Sin(Time.unscaledTime * 10f)) * Mathf.Max(0.55f, ovScale);
                GUI.color = new Color(1f, 0.88f, 0.30f, sp);
                GUI.DrawTexture(fullScreen, _edgeGlowTex, ScaleMode.StretchToFill);
            }
            if (holyWarning && _edgeGlowTex != null)
            {
                float hp = (0.26f + 0.14f * Mathf.Sin(Time.unscaledTime * 12f)) * Mathf.Max(0.55f, ovScale);
                GUI.color = new Color(0.32f, 0.82f, 1f, hp);
                GUI.DrawTexture(fullScreen, _edgeGlowTex, ScaleMode.StretchToFill);
            }

            // 1. Subtle atmospheric gothic vignette (adapte Ultrawide + espace Lineaire / OLED)
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            // Le shader de nuit assombrit deja les bords. Retirer progressivement
            // la seconde vignette quand il est actif laisse les dangers bien nets.
            const float nightVignette = 0f;
#else
            const float nightVignette = 0.24f;
#endif
            float vigAlpha = Mathf.Clamp01(Mathf.Lerp(Mathf.Lerp(0.56f, 0.72f, _ctx.BloodMoonBlend), nightVignette, _ctx.NightShade01) * ovScale * linearOverlayScale);
            Texture2D vig = decorativeVfx && vigAlpha > 0f ? VfxSpriteAtlas.GetVignetteTexture() : null;
            if (vig != null)
            {
                GUI.color = new Color(1f, 1f, 1f, vigAlpha);
                GUI.DrawTexture(edgeScreen, vig, ScaleMode.StretchToFill);
            }

            // 2. Blood Moon pulsing crimson edge glow + whisper-light blood tint (lets world blood rain shine)
            float moonIntensity = bloodMoonActive ? Mathf.Max(_ctx.BloodMoonBlend, 0.35f) : _ctx.BloodMoonBlend;
            if (moonIntensity > 0.005f)
            {
                // Bords seuls : le rouge vient du sol et de la lune (AtmosphereNightStage), plus d'un voile
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.1f);

                if (_flatWhiteTex != null && decorativeVfx && _ctx.NightShade01 < 1f)
                {
                    GUI.color = new Color(0.76f, 0.05f, 0.18f, 0.012f * (1f - _ctx.NightShade01) * moonIntensity * ovScale);
                    GUI.DrawTexture(fullScreen, _flatWhiteTex, ScaleMode.StretchToFill);
                }

                if (_edgeGlowTex != null)
                {
                    float edgeAlpha = (0.15f + 0.08f * pulse) * Mathf.Lerp(1f, 0.25f, _ctx.NightShade01) * moonIntensity * ovScale;
                    GUI.color = new Color(0.90f, 0.09f, 0.24f, edgeAlpha);
                    GUI.DrawTexture(fullScreen, _edgeGlowTex, ScaleMode.StretchToFill);
                }
            }

            // 2a. Filtre d'Eclipse progressif pendant le Duel Final contre Morgana (Phase 1 / 2 / 3 & theme de carte)
            if (morganaEclipsePhase > 0 && morganaEclipseIntensity > 0.005f)
            {
                float ecl = Mathf.Clamp01(morganaEclipseIntensity);
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * (morganaEclipsePhase >= 3 ? 5.2f : 3.2f));
                Color tint = morganaEclipseTint ?? new Color(0.66f, 0.33f, 0.97f, 1f);
                float phaseDark = morganaEclipsePhase >= 3 ? 0.17f : (morganaEclipsePhase == 2 ? 0.12f : 0.07f);

                if (_flatWhiteTex != null && decorativeVfx)
                {
                    Color darkWash = Color.Lerp(new Color(0.05f, 0.01f, 0.10f, 1f), tint, 0.28f);
                    GUI.color = new Color(darkWash.r, darkWash.g, darkWash.b, (phaseDark + 0.03f * pulse) * ecl * ovScale);
                    GUI.DrawTexture(fullScreen, _flatWhiteTex, ScaleMode.StretchToFill);
                }

                if (_edgeGlowTex != null)
                {
                    float rimBase = morganaEclipsePhase >= 3 ? 0.42f : (morganaEclipsePhase == 2 ? 0.30f : 0.22f);
                    GUI.color = new Color(tint.r, tint.g, tint.b, (rimBase + 0.14f * pulse) * ecl * ovScale);
                    GUI.DrawTexture(edgeScreen, _edgeGlowTex, ScaleMode.StretchToFill);
                }

                if (morganaEclipsePhase >= 3 && _chronoRingTex != null && decorativeVfx)
                {
                    GUI.color = new Color(tint.r, tint.g, tint.b, (0.16f + 0.10f * pulse) * ecl * ovScale);
                    GUI.DrawTexture(edgeScreen, _chronoRingTex, ScaleMode.StretchToFill);
                }
            }

            // 2b. Active super-power screen overlays (implemented in partial files .Invis.cs, .SlowMo.cs, .Freeze.cs)
            if (invisActive)
                DrawInvisOverlay(fullScreen, edgeScreen, ovScale, invisTimeLeft);

            if (slowMoActive)
                DrawSlowMoOverlay(fullScreen, edgeScreen, ovScale, slowMoClockPulse, slowMoTimeLeft);

            if (freezeActive)
                DrawFreezeOverlay(fullScreen, edgeScreen, ovScale, freezeTimeLeft);

            // 2c. Gothic weather veil, Cataclysm 30+ peripheral darken & Inquisition lightning flash
            _weatherOverlay.Draw(
                fullScreen,
                edgeScreen,
                _flatWhiteTex,
                _edgeGlowTex,
                _ctx.WeatherRainDensity,
                _ctx.WeatherIsBloodRain,
                _ctx.WeatherVeilColor,
                _ctx.WeatherVeilAlpha,
                _ctx.WeatherLightningFlash01,
                _ctx.GetCataclysmDarken01());

            // 3. Crimson impact flash (sacrifice climax / damage) -- nearly transparent center, weighted toward edges
            if (crimsonFlashAlpha > 0.001f && flashScale > 0.01f)
            {
                float flash = Mathf.Clamp01(crimsonFlashAlpha * flashScale);
                if (_flatWhiteTex != null)
                {
                    float centerAlpha = flash * 0.14f;
                    if (victoryMoonAwakenIntensity > 0.05f)
                        centerAlpha = Mathf.Min(centerAlpha, flash * 0.22f);
                    GUI.color = new Color(0.88f, 0.07f, 0.22f, centerAlpha);
                    GUI.DrawTexture(fullScreen, _flatWhiteTex, ScaleMode.StretchToFill);
                }
                if (_edgeGlowTex != null)
                {
                    GUI.color = new Color(0.98f, 0.14f, 0.30f, Mathf.Clamp01(flash * 0.65f));
                    GUI.DrawTexture(fullScreen, _edgeGlowTex, ScaleMode.StretchToFill);
                }
            }

            // 4. Victory climax "La lune s'est revelee" -- Royal Indigo / Deep Night wash & gentle crimson-gold vignette
            if (victoryMoonAwakenIntensity > 0.004f)
            {
                float v = Mathf.Clamp01(victoryMoonAwakenIntensity);
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.8f);

                if (_flatWhiteTex != null)
                {
                    GUI.color = new Color(0.08f, 0.04f, 0.18f, (0.11f + 0.03f * pulse) * v);
                    GUI.DrawTexture(fullScreen, _flatWhiteTex, ScaleMode.StretchToFill);
                }
                if (_edgeGlowTex != null)
                {
                    Color rimCol = Color.Lerp(
                        new Color(0.68f, 0.10f, 0.24f, 1f),
                        new Color(0.95f, 0.78f, 0.36f, 1f),
                        0.35f + 0.25f * pulse);
                    GUI.color = new Color(rimCol.r, rimCol.g, rimCol.b, (0.24f + 0.08f * pulse) * v);
                    GUI.DrawTexture(edgeScreen, _edgeGlowTex, ScaleMode.StretchToFill);
                }
            }

            // 5. Extra Map 3 Grand Finale: Solar Absorption -> warm radiant golden daylight sky
            if (victoryDaylightIntensity > 0.004f)
            {
                float d = Mathf.Clamp01(victoryDaylightIntensity);
                float shimmer = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.8f);
                if (_flatWhiteTex != null)
                {
                    GUI.color = new Color(1.00f, 0.88f, 0.54f, (0.28f + 0.08f * shimmer) * d);
                    GUI.DrawTexture(fullScreen, _flatWhiteTex, ScaleMode.StretchToFill);
                }
                if (_edgeGlowTex != null)
                {
                    GUI.color = new Color(1.00f, 0.80f, 0.34f, (0.48f + 0.16f * shimmer) * d);
                    GUI.DrawTexture(fullScreen, _edgeGlowTex, ScaleMode.StretchToFill);
                }
            }

            GUI.color = prevColor;
        }

        private void EnsureOverlayTextures()
        {
            if (_flatWhiteTex == null)
            {
                _flatWhiteTex = PixelDraw.CreateBlank(2, 2, FilterMode.Point);
                for (int y = 0; y < 2; y++)
                    for (int x = 0; x < 2; x++)
                        _flatWhiteTex.SetPixel(x, y, Color.white);
                _flatWhiteTex.Apply(false, false);
            }

            if (_edgeGlowTex == null)
            {
                const int size = 128;
                _edgeGlowTex = PixelDraw.CreateBlank(size, size, FilterMode.Bilinear);
                for (int y = 0; y < size; y++)
                {
                    float ny = ((y + 0.5f) / size) * 2f - 1f;
                    for (int x = 0; x < size; x++)
                    {
                        float nx = ((x + 0.5f) / size) * 2f - 1f;
                        float r = Mathf.Sqrt(nx * nx + ny * ny);
                        float t = Mathf.Clamp01((r - 0.62f) / 0.78f);
                        float alpha = t * t * (3f - 2f * t);
                        _edgeGlowTex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                }
                _edgeGlowTex.Apply(false, false);
            }

            if (_chronoRingTex == null)
            {
                const int size = 128;
                _chronoRingTex = PixelDraw.CreateBlank(size, size, FilterMode.Bilinear);
                for (int y = 0; y < size; y++)
                {
                    float ny = ((y + 0.5f) / size) * 2f - 1f;
                    for (int x = 0; x < size; x++)
                    {
                        float nx = ((x + 0.5f) / size) * 2f - 1f;
                        float r = Mathf.Sqrt(nx * nx + ny * ny);
                        // Crisp chrono distortion ring band along the outer perimeter + faint inner echo
                        float outerBand = Mathf.Exp(-Mathf.Pow((r - 0.94f) / 0.085f, 2f));
                        float innerEcho = 0.45f * Mathf.Exp(-Mathf.Pow((r - 0.78f) / 0.045f, 2f));
                        float rimFill = Mathf.Clamp01((r - 0.88f) / 0.50f) * 0.55f;
                        float alpha = Mathf.Clamp01(outerBand + innerEcho + rimFill);
                        _chronoRingTex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                }
                _chronoRingTex.Apply(false, false);
            }

            if (_frostEdgeTex == null)
            {
                const int size = 128;
                _frostEdgeTex = PixelDraw.CreateBlank(size, size, FilterMode.Bilinear);
                for (int y = 0; y < size; y++)
                {
                    float ny = ((y + 0.5f) / size) * 2f - 1f;
                    for (int x = 0; x < size; x++)
                    {
                        float nx = ((x + 0.5f) / size) * 2f - 1f;
                        float edgeBox = Mathf.Max(Mathf.Abs(nx), Mathf.Abs(ny));
                        float ang = Mathf.Atan2(ny, nx);
                        float spikes = 0.032f * Mathf.Sin(ang * 18f) + 0.018f * Mathf.Cos(ang * 32f + 1.1f);
                        float tEdge = Mathf.Clamp01(((edgeBox + spikes) - 0.82f) / 0.22f);
                        float frostBand = tEdge * tEdge * (3f - 2f * tEdge);
                        float crystalLine = Mathf.Exp(-Mathf.Pow((edgeBox + spikes - 0.90f) / 0.032f, 2f)) * 0.65f;
                        float grit = PixelDraw.Hash01(x / 2, y / 2, 137) > 0.78f ? 0.28f * tEdge : 0f;
                        float alpha = Mathf.Clamp01(frostBand * 0.78f + crystalLine + grit);
                        _frostEdgeTex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                }
                _frostEdgeTex.Apply(false, false);
            }
        }

        internal void Dispose()
        {
            if (_edgeGlowTex != null)
            {
                Object.Destroy(_edgeGlowTex);
                _edgeGlowTex = null;
            }
            if (_chronoRingTex != null)
            {
                Object.Destroy(_chronoRingTex);
                _chronoRingTex = null;
            }
            if (_frostEdgeTex != null)
            {
                Object.Destroy(_frostEdgeTex);
                _frostEdgeTex = null;
            }
            if (_flatWhiteTex != null)
            {
                Object.Destroy(_flatWhiteTex);
                _flatWhiteTex = null;
            }
        }
    }
}
