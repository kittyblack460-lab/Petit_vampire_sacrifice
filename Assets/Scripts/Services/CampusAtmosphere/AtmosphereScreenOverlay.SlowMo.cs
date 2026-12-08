using UnityEngine;

namespace CrimsonCampus
{
    internal sealed partial class AtmosphereScreenOverlay
    {
        private static readonly Color ChronoNight = new Color(0.110f, 0.078f, 0.161f, 1f);    // #1c1429
        private static readonly Color ChronoAmethyst = new Color(0.486f, 0.227f, 0.929f, 1f); // #7c3aed
        private static readonly Color ChronoWarmGold = new Color(0.984f, 0.749f, 0.141f, 1f); // #fbbf24

        private float _slowMoOverlayEnterTime = -99f;
        private float _slowMoOverlayLastDrawTime = -99f;

        private void DrawSlowMoOverlay(Rect fullScreen, Rect edgeScreen, float ovScale, float slowMoClockPulse, float slowMoTimeLeft)
        {
            if (ovScale <= 0.005f) return;

            float now = Time.unscaledTime;
            if (now - _slowMoOverlayLastDrawTime > 0.15f)
                _slowMoOverlayEnterTime = now;
            _slowMoOverlayLastDrawTime = now;

            float enterElapsed = Mathf.Max(0f, now - _slowMoOverlayEnterTime);
            float fadeIn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(enterElapsed / 0.22f));
            float fadeOut = slowMoTimeLeft > 0f
                ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(slowMoTimeLeft / 0.15f))
                : 0f;
            float fade = fadeIn * fadeOut;
            if (fade <= 0.004f) return;

            // 1. Whisper-light sepia/amethyst veil keeping center 100% crisp and readable
            if (_flatWhiteTex != null)
            {
                GUI.color = new Color(ChronoNight.r, ChronoNight.g, ChronoNight.b, 0.065f * ovScale * fade);
                GUI.DrawTexture(fullScreen, _flatWhiteTex, ScaleMode.StretchToFill);
            }

            // 2. Single soft peripheral vignette, subtly warming to gold in the final 0.65s (non-strobing)
            if (_edgeGlowTex != null)
            {
                Color edgeTint = Color.Lerp(ChronoNight, ChronoAmethyst, 0.25f);
                float warnBlend = 0f;
                if (slowMoTimeLeft < 0.65f && slowMoTimeLeft > 0f)
                {
                    float rawWarn = 1f - Mathf.Clamp01(slowMoTimeLeft / 0.65f);
                    warnBlend = Mathf.SmoothStep(0f, 1f, rawWarn);
                    edgeTint = Color.Lerp(edgeTint, ChronoWarmGold, warnBlend * 0.52f);
                }

                float pulse = Mathf.Clamp01(slowMoClockPulse);
                float edgeAlpha = (0.185f + 0.018f * pulse + 0.017f * warnBlend) * ovScale * fade;
                GUI.color = new Color(edgeTint.r, edgeTint.g, edgeTint.b, edgeAlpha);
                GUI.DrawTexture(edgeScreen, _edgeGlowTex, ScaleMode.StretchToFill);
            }
        }
    }
}
