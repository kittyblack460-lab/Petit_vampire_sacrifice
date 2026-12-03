using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Screen-space GUI overlay: vignette, Blood Moon edge glow, crimson flash.</summary>
    internal sealed class AtmosphereScreenOverlay
    {
        private readonly AtmosphereContext _ctx;

        // Cached GUI overlay textures
        private Texture2D _edgeGlowTex;
        private Texture2D _chronoRingTex;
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
            bool bloodFormActive = false)
        {
            EnsureOverlayTextures();

            Color prevColor = GUI.color;
            Rect fullScreen = new Rect(0f, 0f, Screen.width, Screen.height);

            // 0. Teinte progressive des Sceaux Lunaires -> Nuit Eternelle (halo indigo-cramoisi serein)
            if (eternalNight && _flatWhiteTex != null)
            {
                float shimmer = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 1.4f);
                GUI.color = new Color(0.16f, 0.06f, 0.28f, 0.14f + 0.04f * shimmer);
                GUI.DrawTexture(fullScreen, _flatWhiteTex, ScaleMode.StretchToFill);
                if (_edgeGlowTex != null)
                {
                    GUI.color = new Color(0.75f, 0.58f, 0.96f, 0.18f + 0.07f * shimmer);
                    GUI.DrawTexture(fullScreen, _edgeGlowTex, ScaleMode.StretchToFill);
                }
            }
            else if (lunarSealStage > 0 && _flatWhiteTex != null)
            {
                float stageT = Mathf.Clamp01(lunarSealStage / 5f);
                GUI.color = new Color(0.20f, 0.03f, 0.18f, 0.05f * stageT);
                GUI.DrawTexture(fullScreen, _flatWhiteTex, ScaleMode.StretchToFill);
            }

            // 0b. Teinte subtile de Pre-Aube (lueur ambre/rose sur les bords a partir de 4h / Pre-Aube)
            if (!eternalNight && nightPhase >= 2 && _edgeGlowTex != null)
            {
                float dawnAlpha = nightPhase >= 3 ? 0.16f : 0.07f;
                GUI.color = new Color(0.95f, 0.52f, 0.24f, dawnAlpha);
                GUI.DrawTexture(fullScreen, _edgeGlowTex, ScaleMode.StretchToFill);
            }

            // 0c. Alerte visuelle projecteur solaire ou eau benite
            if (solarWarning && _edgeGlowTex != null)
            {
                float sp = 0.22f + 0.12f * Mathf.Sin(Time.unscaledTime * 10f);
                GUI.color = new Color(1f, 0.88f, 0.30f, sp);
                GUI.DrawTexture(fullScreen, _edgeGlowTex, ScaleMode.StretchToFill);
            }
            if (holyWarning && _edgeGlowTex != null)
            {
                float hp = 0.26f + 0.14f * Mathf.Sin(Time.unscaledTime * 12f);
                GUI.color = new Color(0.32f, 0.82f, 1f, hp);
                GUI.DrawTexture(fullScreen, _edgeGlowTex, ScaleMode.StretchToFill);
            }

            // 1. Subtle atmospheric gothic vignette
            Texture2D vig = VfxSpriteAtlas.GetVignetteTexture();
            if (vig != null)
            {
                float vigAlpha = Mathf.Lerp(0.56f, 0.72f, _ctx.BloodMoonBlend);
                GUI.color = new Color(1f, 1f, 1f, vigAlpha);
                GUI.DrawTexture(fullScreen, vig, ScaleMode.StretchToFill);
            }

            // 2. Blood Moon pulsing crimson edge glow + light blood tint
            float moonIntensity = bloodMoonActive ? Mathf.Max(_ctx.BloodMoonBlend, 0.35f) : _ctx.BloodMoonBlend;
            if (moonIntensity > 0.005f)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.1f);

                if (_flatWhiteTex != null)
                {
                    GUI.color = new Color(0.76f, 0.05f, 0.18f, (0.06f + 0.03f * pulse) * moonIntensity);
                    GUI.DrawTexture(fullScreen, _flatWhiteTex, ScaleMode.StretchToFill);
                }

                if (_edgeGlowTex != null)
                {
                    float edgeAlpha = (0.24f + 0.18f * pulse) * moonIntensity;
                    GUI.color = new Color(0.90f, 0.09f, 0.24f, edgeAlpha);
                    GUI.DrawTexture(fullScreen, _edgeGlowTex, ScaleMode.StretchToFill);
                }
            }

            // 2b. Active super-power screen overlays (invisible mist, chrono slow-mo ring, blood form frenzy)
            if (invisActive)
            {
                float t = Time.unscaledTime;
                float invisPulse = 0.5f + 0.5f * Mathf.Sin(t * 3.4f);
                float hueWave = 0.5f + 0.5f * Mathf.Sin(t * 2.1f);
                Color spectralSky = new Color(0.220f, 0.741f, 0.973f, 1f);  // #38bdf8
                Color spectralCyan = new Color(0.404f, 0.910f, 0.976f, 1f); // #67e8f9
                Color accentCol = Color.Lerp(spectralSky, spectralCyan, hueWave);

                // Voile nocturne froid discret sur tout l'ecran
                if (_flatWhiteTex != null)
                {
                    GUI.color = new Color(0.08f, 0.16f, 0.34f, 0.08f);
                    GUI.DrawTexture(fullScreen, _flatWhiteTex, ScaleMode.StretchToFill);
                }
                // Vignette de bordure bleu nuit indigo profonde
                if (_edgeGlowTex != null)
                {
                    GUI.color = new Color(0.08f, 0.16f, 0.42f, 0.36f + 0.12f * invisPulse);
                    GUI.DrawTexture(fullScreen, _edgeGlowTex, ScaleMode.StretchToFill);
                }
                // Accent lumineux cyan spectral pulsant sur le cadre interieur
                if (_chronoRingTex != null)
                {
                    GUI.color = new Color(accentCol.r, accentCol.g, accentCol.b, 0.24f + 0.10f * invisPulse);
                    GUI.DrawTexture(fullScreen, _chronoRingTex, ScaleMode.StretchToFill);
                }
            }

            if (slowMoActive)
            {
                float t = Time.unscaledTime;
                float slowPulse = 0.5f + 0.5f * Mathf.Sin(t * 4.8f);
                float wobbleX = Mathf.Sin(t * 14f) * 5f;
                float wobbleY = Mathf.Cos(t * 11f) * 3f;
                Color chronoCyan = new Color(0.220f, 0.741f, 0.973f, 1f);   // #38bdf8
                Color chronoViolet = new Color(0.659f, 0.333f, 0.969f, 1f); // #a855f7

                // Voile ardoise-indigo sombre et froid (desature sans eblouir)
                if (_flatWhiteTex != null)
                {
                    GUI.color = new Color(0.18f, 0.24f, 0.36f, 0.15f + 0.03f * slowPulse);
                    GUI.DrawTexture(fullScreen, _flatWhiteTex, ScaleMode.StretchToFill);

                    // Fines bandes de distorsion cyan sombre animees
                    for (int b = 0; b < 5; b++)
                    {
                        float by = Mathf.Repeat(b * 0.21f + t * 0.35f, 1.0f) * Screen.height;
                        float bh = 2f + (b % 2) * 2f;
                        GUI.color = new Color(0.14f, 0.44f, 0.60f, 0.055f);
                        GUI.DrawTexture(new Rect(0f, by, Screen.width, bh), _flatWhiteTex);
                    }
                }
                // Double anneau de distorsion chromatique decale (cyan gauche / violet droite)
                if (_chronoRingTex != null)
                {
                    Rect leftShift = new Rect(-5f + wobbleX, wobbleY, Screen.width + 10f, Screen.height);
                    Rect rightShift = new Rect(5f - wobbleX, -wobbleY, Screen.width + 10f, Screen.height);
                    GUI.color = new Color(chronoCyan.r, chronoCyan.g, chronoCyan.b, 0.28f + 0.10f * slowPulse);
                    GUI.DrawTexture(leftShift, _chronoRingTex, ScaleMode.StretchToFill);
                    GUI.color = new Color(chronoViolet.r, chronoViolet.g, chronoViolet.b, 0.28f + 0.10f * slowPulse);
                    GUI.DrawTexture(rightShift, _chronoRingTex, ScaleMode.StretchToFill);
                }
            }

            if (bloodFormActive)
            {
                float t = Time.unscaledTime;
                float beat = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 5.2f), 1.6f);
                Color darkCrimson = new Color(0.54f, 0.05f, 0.10f, 1f);
                Color arterialCrimson = new Color(0.76f, 0.08f, 0.16f, 1f);
                Color vigCol = Color.Lerp(darkCrimson, arterialCrimson, beat);

                // Aucun voile plein ecran ici (DrawFollowerBloodScreenFx gere deja le voile de meute) :
                // uniquement une bordure cramoisie sombre nette pour eviter toute surcharge rouge.
                if (_edgeGlowTex != null)
                {
                    GUI.color = new Color(vigCol.r, vigCol.g, vigCol.b, 0.16f + 0.08f * beat);
                    GUI.DrawTexture(fullScreen, _edgeGlowTex, ScaleMode.StretchToFill);
                }
            }

            // 3. Crimson impact flash (sacrifice climax / damage) — weighted toward edges so center pixel art stays legible
            if (crimsonFlashAlpha > 0.001f)
            {
                float flash = Mathf.Clamp01(crimsonFlashAlpha);
                if (_flatWhiteTex != null)
                {
                    GUI.color = new Color(0.88f, 0.07f, 0.22f, flash * 0.58f);
                    GUI.DrawTexture(fullScreen, _flatWhiteTex, ScaleMode.StretchToFill);
                }
                if (_edgeGlowTex != null)
                {
                    GUI.color = new Color(0.98f, 0.14f, 0.30f, Mathf.Clamp01(flash * 1.15f));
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
            if (_flatWhiteTex != null)
            {
                Object.Destroy(_flatWhiteTex);
                _flatWhiteTex = null;
            }
        }
    }
}
