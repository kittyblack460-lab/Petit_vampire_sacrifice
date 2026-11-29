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
            bool holyWarning = false)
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
        }

        internal void Dispose()
        {
            if (_edgeGlowTex != null)
            {
                Object.Destroy(_edgeGlowTex);
                _edgeGlowTex = null;
            }
            if (_flatWhiteTex != null)
            {
                Object.Destroy(_flatWhiteTex);
                _flatWhiteTex = null;
            }
        }
    }
}
