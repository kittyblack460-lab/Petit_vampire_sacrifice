using UnityEngine;

namespace CrimsonCampus
{
    internal sealed partial class AtmosphereScreenOverlay
    {
        private static readonly Color InvisNightTint = new Color(0.118f, 0.106f, 0.294f, 1f);  // #1e1b4b
        private static readonly Color InvisOpalTint = new Color(0.600f, 0.965f, 0.894f, 1f);   // #99f6e4
        private static readonly Color InvisSilverTint = new Color(0.886f, 0.910f, 0.941f, 1f); // #e2e8f0
        private static readonly Color InvisPearlTint = new Color(0.973f, 0.980f, 0.988f, 1f);  // #f8fafc

        private void DrawInvisOverlay(Rect fullScreen, Rect edgeScreen, float ovScale, float invisTimeLeft)
        {
            if (ovScale <= 0.001f) return;

            float invisElapsed = Mathf.Max(0f, 5.5f - invisTimeLeft);
            float fadeT = invisTimeLeft > 0f ? Mathf.Clamp01(invisElapsed / 0.25f) : 1f;
            float entryEnv = fadeT * fadeT * (3f - 2f * fadeT);

            bool warningPhase = invisTimeLeft > 0f && invisTimeLeft < 1.0f;
            float warnT = warningPhase ? (1f - Mathf.Clamp01(invisTimeLeft / 1.0f)) : 0f;
            float shimmer = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.2f);

            // 1. Single gentle midnight-indigo full-screen wash
            if (_flatWhiteTex != null)
            {
                float washFade = warningPhase ? Mathf.Lerp(1f, 0.35f, warnT) : 1f;
                GUI.color = new Color(
                    InvisNightTint.r,
                    InvisNightTint.g,
                    InvisNightTint.b,
                    0.045f * washFade * entryEnv * ovScale);
                GUI.DrawTexture(fullScreen, _flatWhiteTex, ScaleMode.StretchToFill);
            }

            // 2. Single soft lunar opal-silver vignette (zero side filaments)
            if (_edgeGlowTex != null)
            {
                Color edgeCol = Color.Lerp(InvisOpalTint, InvisSilverTint, 0.48f + 0.24f * shimmer);
                float edgeAlpha;

                if (warningPhase)
                {
                    // 2.5 Hz smooth silver rematerialization beats (2-3 crisp soft pulses, zero strobe)
                    float beat = 0.5f - 0.5f * Mathf.Cos(warnT * Mathf.PI * 5f);
                    float softEnv = 0.45f + 0.55f * Mathf.Sin(warnT * Mathf.PI);
                    float pulse = beat * softEnv;
                    edgeCol = Color.Lerp(edgeCol, InvisPearlTint, 0.25f + 0.50f * pulse);
                    edgeAlpha = (Mathf.Lerp(0.18f, 0.14f, warnT) + 0.16f * pulse) * entryEnv * ovScale;
                }
                else
                {
                    edgeAlpha = (0.18f + 0.06f * shimmer) * entryEnv * ovScale;
                }

                GUI.color = new Color(edgeCol.r, edgeCol.g, edgeCol.b, edgeAlpha);
                GUI.DrawTexture(edgeScreen, _edgeGlowTex, ScaleMode.StretchToFill);
            }
        }
    }
}
