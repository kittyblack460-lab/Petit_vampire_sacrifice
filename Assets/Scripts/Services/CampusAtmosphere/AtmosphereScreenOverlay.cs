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
            float victoryMoonAwakenIntensity = 0f)
        {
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
                GUI.color = new Color(0.16f, 0.06f, 0.28f, (0.14f + 0.04f * shimmer) * ovScale);
                GUI.DrawTexture(fullScreen, _flatWhiteTex, ScaleMode.StretchToFill);
                if (_edgeGlowTex != null)
                {
                    GUI.color = new Color(0.75f, 0.58f, 0.96f, (0.18f + 0.07f * shimmer) * ovScale);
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
            Texture2D vig = VfxSpriteAtlas.GetVignetteTexture();
            if (vig != null && decorativeVfx)
            {
                float vigAlpha = Mathf.Clamp01(Mathf.Lerp(0.56f, 0.72f, _ctx.BloodMoonBlend) * ovScale * linearOverlayScale);
                GUI.color = new Color(1f, 1f, 1f, vigAlpha);
                GUI.DrawTexture(edgeScreen, vig, ScaleMode.StretchToFill);
            }

            // 2. Blood Moon pulsing crimson edge glow + light blood tint
            float moonIntensity = bloodMoonActive ? Mathf.Max(_ctx.BloodMoonBlend, 0.35f) : _ctx.BloodMoonBlend;
            if (moonIntensity > 0.005f)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.1f);

                if (_flatWhiteTex != null && decorativeVfx)
                {
                    GUI.color = new Color(0.76f, 0.05f, 0.18f, (0.06f + 0.03f * pulse) * moonIntensity * ovScale);
                    GUI.DrawTexture(fullScreen, _flatWhiteTex, ScaleMode.StretchToFill);
                }

                if (_edgeGlowTex != null)
                {
                    float edgeAlpha = (0.24f + 0.18f * pulse) * moonIntensity * ovScale;
                    GUI.color = new Color(0.90f, 0.09f, 0.24f, edgeAlpha);
                    GUI.DrawTexture(fullScreen, _edgeGlowTex, ScaleMode.StretchToFill);
                }
            }

            // 2b. Active super-power screen overlays (ethereal invisibility, chrono slow-mo ring + clock pulse, glacial freeze)
            if (invisActive)
            {
                float t = Time.unscaledTime;
                float invisPulse = 0.5f + 0.5f * Mathf.Sin(t * 2.2f);
                float hueWave = 0.5f + 0.5f * Mathf.Sin(t * 1.6f);
                Color etherLavender = new Color(0.70f, 0.64f, 0.98f, 1f);  // lavande etheree
                Color etherPearl = new Color(0.84f, 0.94f, 1.00f, 1f);     // perle lunaire
                Color accentCol = Color.Lerp(etherLavender, etherPearl, hueWave);

                // Voile astral doux et vaporeux sur tout l'ecran
                if (_flatWhiteTex != null)
                {
                    GUI.color = new Color(0.14f, 0.13f, 0.30f, 0.07f + 0.02f * invisPulse);
                    GUI.DrawTexture(fullScreen, _flatWhiteTex, ScaleMode.StretchToFill);
                }
                // Vignette brumeuse indigo-lavande douce sur le pourtour
                if (_edgeGlowTex != null)
                {
                    GUI.color = new Color(0.24f, 0.22f, 0.54f, 0.30f + 0.10f * invisPulse);
                    GUI.DrawTexture(fullScreen, _edgeGlowTex, ScaleMode.StretchToFill);

                    // Nappe nacree respirante sur les bords exterieurs
                    float pad = Mathf.Sin(t * 1.9f) * 8f;
                    Rect softR = new Rect(-pad, -pad, Screen.width + pad * 2f, Screen.height + pad * 2f);
                    GUI.color = new Color(accentCol.r, accentCol.g, accentCol.b, 0.18f + 0.08f * invisPulse);
                    GUI.DrawTexture(softR, _edgeGlowTex, ScaleMode.StretchToFill);
                }

                // Particules d'ether nacrees qui s'elevent doucement le long des bords (sans gener le centre)
                if (_flatWhiteTex != null)
                {
                    float marginX = Mathf.Max(22f, Screen.width * 0.11f);
                    for (int m = 0; m < 18; m++)
                    {
                        float seed = m * 3.17f + 0.9f;
                        bool leftSide = (m % 2) == 0;
                        float lane = ((m * 0.37f) % 1f) * marginX;
                        float driftX = Mathf.Sin(t * (1.1f + (m % 3) * 0.35f) + seed) * 14f;
                        float mx = leftSide ? (10f + lane + driftX) : (Screen.width - 14f - lane + driftX);
                        float rise = Mathf.Repeat(t * (0.075f + (m % 4) * 0.022f) + m * 0.19f, 1f);
                        float my = Screen.height * (1.02f - rise * 1.06f);
                        float fade = Mathf.Sin(rise * Mathf.PI);
                        float twinkle = 0.55f + 0.45f * Mathf.Sin(t * 3.8f + seed * 2f);
                        float sz = (m % 3 == 0) ? 4f : 2.5f;
                        Color moteCol = (m % 3 == 0) ? etherPearl : etherLavender;

                        // Halo vaporeux + coeur lumineux
                        GUI.color = new Color(moteCol.r, moteCol.g, moteCol.b, 0.18f * fade * twinkle);
                        GUI.DrawTexture(new Rect(mx - sz, my - sz, sz * 3f, sz * 3f), _flatWhiteTex);
                        GUI.color = new Color(1f, 0.98f, 1f, 0.58f * fade * twinkle);
                        GUI.DrawTexture(new Rect(mx, my, sz, sz), _flatWhiteTex);
                    }
                }
            }

            if (slowMoActive)
            {
                float t = Time.unscaledTime;
                float slowPulse = 0.5f + 0.5f * Mathf.Sin(t * 4.8f);
                float clockPulse = Mathf.Clamp01(slowMoClockPulse);
                float wobbleX = Mathf.Sin(t * 14f) * 5f;
                float wobbleY = Mathf.Cos(t * 11f) * 3f;
                Color chronoCyan = new Color(0.220f, 0.741f, 0.973f, 1f);   // #38bdf8
                Color chronoViolet = new Color(0.659f, 0.333f, 0.969f, 1f); // #a855f7
                Color chronoGold = new Color(0.984f, 0.749f, 0.141f, 1f);   // #fbbf24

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
                        GUI.color = new Color(0.14f, 0.44f, 0.60f, 0.055f + 0.025f * clockPulse);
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

                    // Pulsation d'anneau chrono dore/cyan synchronisee sur chaque tic-tac d'horloge
                    if (clockPulse > 0.01f)
                    {
                        float expand = (1f - clockPulse) * 22f;
                        Rect pulseRect = new Rect(-expand, -expand * 0.6f, Screen.width + expand * 2f, Screen.height + expand * 1.2f);
                        Color beatCol = Color.Lerp(chronoCyan, chronoGold, 0.55f + 0.45f * clockPulse);
                        GUI.color = new Color(beatCol.r, beatCol.g, beatCol.b, clockPulse * 0.36f);
                        GUI.DrawTexture(pulseRect, _chronoRingTex, ScaleMode.StretchToFill);
                    }
                }
            }

            if (freezeActive)
            {
                float t = Time.unscaledTime;
                float shimmer = 0.5f + 0.5f * Mathf.Sin(t * 3.8f);
                Color glacierDeep = new Color(0.008f, 0.518f, 0.780f, 1f);  // #0284c7
                Color glacierSky = new Color(0.220f, 0.741f, 0.973f, 1f);   // #38bdf8
                Color frostWhite = new Color(0.878f, 0.949f, 0.996f, 1f);   // #e0f2fe

                // Leger voile givre discret (laisse le centre parfaitement lisible)
                if (_flatWhiteTex != null)
                {
                    GUI.color = new Color(0.14f, 0.48f, 0.78f, 0.065f + 0.02f * shimmer);
                    GUI.DrawTexture(fullScreen, _flatWhiteTex, ScaleMode.StretchToFill);
                }

                // Bordure glaciale bleu glacier
                if (_edgeGlowTex != null)
                {
                    Color edgeCol = Color.Lerp(glacierDeep, glacierSky, 0.5f + 0.5f * shimmer);
                    GUI.color = new Color(edgeCol.r, edgeCol.g, edgeCol.b, 0.30f + 0.09f * shimmer);
                    GUI.DrawTexture(fullScreen, _edgeGlowTex, ScaleMode.StretchToFill);
                }

                // Couronne cristalline givree bleu-blanc sur les bords de l'ecran
                if (_frostEdgeTex != null)
                {
                    GUI.color = new Color(frostWhite.r, frostWhite.g, frostWhite.b, 0.40f + 0.12f * shimmer);
                    GUI.DrawTexture(fullScreen, _frostEdgeTex, ScaleMode.StretchToFill);
                }

                // Fins eclats & flocons de givre animes le long des bordures (en pixels natifs)
                if (_flatWhiteTex != null)
                {
                    DrawFreezeEdgeFlakes(t, glacierSky, frostWhite);
                }
            }

            // 3. Crimson impact flash (sacrifice climax / damage) — weighted toward edges so center pixel art stays legible
            if (crimsonFlashAlpha > 0.001f && flashScale > 0.01f)
            {
                float flash = Mathf.Clamp01(crimsonFlashAlpha * flashScale);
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

            // 4. Victory climax "La lune s'est revelee" crimson atmospheric blaze & pulsing scarlet vignette
            if (victoryMoonAwakenIntensity > 0.004f)
            {
                float v = Mathf.Clamp01(victoryMoonAwakenIntensity);
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5.6f);
                float fastBeat = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 11.4f + 0.8f);

                if (_flatWhiteTex != null)
                {
                    GUI.color = new Color(0.76f, 0.04f, 0.14f, (0.20f + 0.09f * pulse) * v);
                    GUI.DrawTexture(fullScreen, _flatWhiteTex, ScaleMode.StretchToFill);
                }
                if (_edgeGlowTex != null)
                {
                    GUI.color = new Color(0.96f, 0.08f, 0.20f, Mathf.Clamp01((0.52f + 0.24f * pulse + 0.08f * fastBeat) * v));
                    GUI.DrawTexture(fullScreen, _edgeGlowTex, ScaleMode.StretchToFill);
                }
                if (_chronoRingTex != null)
                {
                    GUI.color = new Color(1.00f, 0.24f, 0.32f, (0.24f + 0.16f * fastBeat) * v);
                    GUI.DrawTexture(fullScreen, _chronoRingTex, ScaleMode.StretchToFill);
                }
            }

            GUI.color = prevColor;
        }

        private void DrawFreezeEdgeFlakes(float t, Color glacierSky, Color frostWhite)
        {
            float sw = Screen.width;
            float sh = Screen.height;
            float unit = Mathf.Max(1.5f, Mathf.Round(sh / 360f));
            const int count = 16;

            for (int i = 0; i < count; i++)
            {
                float seed = i * 1.618034f;
                float speed = 0.055f + (i % 4) * 0.018f;
                float phase = Mathf.Repeat(seed * 0.37f + t * speed, 1f);
                float twinkle = 0.45f + 0.55f * Mathf.Sin(t * (3.2f + (i % 5) * 0.7f) + seed * 4.1f);
                float sway = Mathf.Sin(t * 2.4f + seed * 3.1f) * unit * 4f;

                float px;
                float py;
                int side = i % 4;
                float margin = 0.018f + (i % 3) * 0.022f;
                if (side == 0)
                {
                    // Bord gauche
                    px = sw * margin + sway;
                    py = phase * sh;
                }
                else if (side == 1)
                {
                    // Bord droit
                    px = sw * (1f - margin) - sway;
                    py = phase * sh;
                }
                else if (side == 2)
                {
                    // Bord superieur
                    px = Mathf.Repeat(seed * 0.53f + t * 0.025f, 1f) * sw;
                    py = sh * margin + Mathf.Abs(sway) * 0.6f;
                }
                else
                {
                    // Bord inferieur
                    px = Mathf.Repeat(seed * 0.71f - t * 0.022f, 1f) * sw;
                    py = sh * (1f - margin) - Mathf.Abs(sway) * 0.6f;
                }

                float arm = ((i % 2) == 0 ? 3f : 2f) * unit;
                float thick = unit;
                float alpha = (0.35f + 0.42f * twinkle);

                GUI.color = new Color(glacierSky.r, glacierSky.g, glacierSky.b, alpha * 0.85f);
                GUI.DrawTexture(new Rect(px - arm, py - thick * 0.5f, arm * 2f, thick), _flatWhiteTex);
                GUI.DrawTexture(new Rect(px - thick * 0.5f, py - arm, thick, arm * 2f), _flatWhiteTex);

                GUI.color = new Color(frostWhite.r, frostWhite.g, frostWhite.b, alpha);
                GUI.DrawTexture(new Rect(px - thick * 0.5f, py - thick * 0.5f, thick, thick), _flatWhiteTex);
            }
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
