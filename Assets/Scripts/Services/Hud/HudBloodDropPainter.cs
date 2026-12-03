using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Renders the animated 12-frame bubbling liquid blood drop in OnGUI with a soft
    /// crimson liquid glow, gentle breathing float, and gain pop-scale (pure liquid,
    /// zero sparkles). Uses Time.unscaledTime so it stays fluid during x0.10 menus.
    /// </summary>
    internal static class HudBloodDropPainter
    {
        private static readonly Color CrimsonGlow = new Color(0.88f, 0.10f, 0.26f, 1f);
        private static readonly Color DeepBloodGlow = new Color(0.58f, 0.05f, 0.18f, 1f);
        private static readonly Color DangerPulseCol = new Color(0.96f, 0.76f, 0.34f, 1f);

        internal static void DrawAnimatedBlood(
            Rect rect,
            Texture2D whiteTex,
            float alpha = 1f,
            float popT = 0f,
            bool heroGlow = true,
            bool urgentPulse = false,
            float phaseOffset = 0f)
        {
            if (alpha <= 0.01f) return;

            float t = Time.unscaledTime + phaseOffset * 1.35f;
            float pulseSpeed = urgentPulse ? 6.0f : 3.2f;
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * pulseSpeed);
            float pop = Mathf.Sin(Mathf.Clamp01(popT) * Mathf.PI);

            float grow = pop * Mathf.Clamp(rect.width * 0.26f, 3f, 8f);
            float floatAmp = rect.width >= 24f ? 0.9f : 0.55f;
            float floatY = Mathf.Sin(t * 2.8f) * floatAmp - pop * 2.0f;

            Rect drawR = new Rect(
                rect.x - grow * 0.5f,
                rect.y - grow * 0.5f + floatY,
                rect.width + grow,
                rect.height + grow);

            Color prev = GUI.color;

            // 1. Soft breathing liquid-crimson glow behind the drop (no sparkles)
            if (whiteTex != null && (heroGlow || urgentPulse || pop > 0.02f))
            {
                float haloStrength = (heroGlow ? (0.12f + 0.08f * pulse) : 0f)
                    + (urgentPulse ? (0.14f + 0.14f * pulse) : 0f)
                    + pop * 0.30f;
                float cx = drawR.x + drawR.width * 0.5f;
                float cy = drawR.y + drawR.height * 0.54f;

                Color outerCol = urgentPulse ? Color.Lerp(CrimsonGlow, DangerPulseCol, 0.38f * pulse) : DeepBloodGlow;
                float outerS = drawR.width * (1.08f + 0.08f * pulse + 0.18f * pop);
                GUI.color = new Color(outerCol.r, outerCol.g, outerCol.b, haloStrength * 0.60f * alpha);
                GUI.DrawTexture(new Rect(cx - outerS * 0.5f, cy - outerS * 0.5f, outerS, outerS), whiteTex);

                float innerS = drawR.width * (0.68f + 0.06f * pulse + 0.12f * pop);
                GUI.color = new Color(CrimsonGlow.r, CrimsonGlow.g, CrimsonGlow.b, haloStrength * 0.44f * alpha);
                GUI.DrawTexture(new Rect(cx - innerS * 0.5f, cy - innerS * 0.5f, innerS, innerS), whiteTex);
            }

            // 2. Animated 12-frame bubbling liquid blood droplet sprite
            float fps = pop > 0.05f ? 14.0f : (urgentPulse ? 12.0f : BloodDropAnimService.DefaultFps);
            Texture2D tex = PixelSpriteFactory.GetBloodDropTexture(fps, phaseOffset);
            if (tex == null) tex = PixelSpriteFactory.GetUiIcon("blood");
            if (tex != null)
            {
                GUI.color = new Color(1f, 1f, 1f, alpha);
                GUI.DrawTexture(drawR, tex, ScaleMode.ScaleToFit);
            }

            GUI.color = prev;
        }
    }
}
