using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Renders the animated 8-frame Ruby Crystal Eternal Rose in OnGUI with a subtle
    /// breathing ruby-gold crystal aura, gentle levitation, gain pop-scale, and orbiting
    /// pixel-art star sparkles. Uses Time.unscaledTime so it stays fluid during x0.10 menus.
    /// </summary>
    internal static class HudEternalRosePainter
    {
        private static readonly Color RubyGlow = new Color(0.92f, 0.14f, 0.34f, 1f);
        private static readonly Color GoldGlow = new Color(0.98f, 0.84f, 0.42f, 1f);
        private static readonly Color SparkCore = new Color(1f, 0.98f, 0.92f, 1f);

        internal static void DrawAnimatedRose(
            Rect rect,
            Texture2D whiteTex,
            float alpha = 1f,
            float popT = 0f,
            bool heroGlow = true,
            float phaseOffset = 0f)
        {
            if (alpha <= 0.01f) return;

            float t = Time.unscaledTime + phaseOffset * 1.45f;
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 3.6f);
            float pop = Mathf.Sin(Mathf.Clamp01(popT) * Mathf.PI);

            float grow = pop * Mathf.Clamp(rect.width * 0.28f, 3f, 9f);
            float floatAmp = rect.width >= 24f ? 1.35f : 0.75f;
            float floatY = Mathf.Sin(t * 2.8f) * floatAmp - pop * 2.2f;

            Rect drawR = new Rect(
                rect.x - grow * 0.5f,
                rect.y - grow * 0.5f + floatY,
                rect.width + grow,
                rect.height + grow);

            Color prev = GUI.color;

            // 1. Soft breathing ruby-gold aura behind the crystal rose
            if (whiteTex != null && (heroGlow || pop > 0.02f))
            {
                float haloStrength = (heroGlow ? (0.14f + 0.12f * pulse) : 0f) + pop * 0.32f;
                float cx = drawR.x + drawR.width * 0.5f;
                float cy = drawR.y + drawR.height * 0.44f;

                float outerS = drawR.width * (1.16f + 0.10f * pulse + 0.20f * pop);
                GUI.color = new Color(RubyGlow.r, RubyGlow.g, RubyGlow.b, haloStrength * 0.65f * alpha);
                GUI.DrawTexture(new Rect(cx - outerS * 0.5f, cy - outerS * 0.5f, outerS, outerS), whiteTex);

                float innerS = drawR.width * (0.76f + 0.08f * pulse + 0.14f * pop);
                GUI.color = new Color(GoldGlow.r, GoldGlow.g, GoldGlow.b, haloStrength * 0.55f * alpha);
                GUI.DrawTexture(new Rect(cx - innerS * 0.5f, cy - innerS * 0.5f, innerS, innerS), whiteTex);
            }

            // 2. Animated 8-frame Ruby Crystal Rose sprite
            float fps = pop > 0.05f ? 9.0f : 5.5f;
            Texture2D tex = PixelSpriteFactory.GetEternalRoseTexture(fps, phaseOffset);
            if (tex == null) tex = PixelSpriteFactory.GetUiIcon("prestige");
            if (tex != null)
            {
                GUI.color = new Color(1f, 1f, 1f, alpha);
                GUI.DrawTexture(drawR, tex, ScaleMode.ScaleToFit);
            }

            // 3. Delicate orbiting pixel-crisp crystal sparkles for hero / medium icons
            if (whiteTex != null && (heroGlow || pop > 0.05f) && rect.width >= 18f)
            {
                int sparkCount = rect.width >= 26f ? 3 : 2;
                float cx = drawR.x + drawR.width * 0.5f;
                float cy = drawR.y + drawR.height * 0.45f;
                float orbitRx = drawR.width * 0.52f;
                float orbitRy = drawR.height * 0.46f;

                for (int i = 0; i < sparkCount; i++)
                {
                    float ang = t * (1.45f + i * 0.35f) + i * (Mathf.PI * 2f / sparkCount);
                    float twk = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * (4.2f + i * 1.1f) + i * 2.1f), 2f);
                    float sa = (twk * 0.85f + pop * 0.35f) * alpha;
                    if (sa < 0.12f) continue;

                    float sx = Mathf.Round(cx + Mathf.Cos(ang) * orbitRx);
                    float sy = Mathf.Round(cy + Mathf.Sin(ang) * orbitRy);
                    Color sc = (i % 2 == 0) ? GoldGlow : Color.Lerp(RubyGlow, SparkCore, 0.55f);

                    GUI.color = new Color(sc.r, sc.g, sc.b, sa * 0.85f);
                    GUI.DrawTexture(new Rect(sx - 2f, sy, 5f, 1f), whiteTex);
                    GUI.DrawTexture(new Rect(sx, sy - 2f, 1f, 5f), whiteTex);

                    GUI.color = new Color(SparkCore.r, SparkCore.g, SparkCore.b, sa);
                    GUI.DrawTexture(new Rect(sx, sy, 1f, 1f), whiteTex);
                }
            }

            GUI.color = prev;
        }
    }
}
