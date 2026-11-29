using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Progressive red screen effect when many followers trail the player.</summary>
    public static class HudBloodScreenFx
    {
        public static void Draw(float intensity, float washMaxAlpha, float vignetteMaxAlpha, bool hunterThresholdReached, Texture2D whiteTex, Texture2D vignetteTex)
        {
            if (intensity <= 0.005f) return;

            float pulseFreq = Mathf.Lerp(2.4f, 6.8f, intensity);
            float beat = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(Time.time * pulseFreq), 2f);

            if (intensity > 0.12f)
            {
                float washT = Mathf.Clamp01((intensity - 0.12f) / 0.88f);
                float washAlpha = washT * washMaxAlpha * (0.82f + 0.28f * beat);
                GUI.color = new Color(0.62f, 0.02f, 0.08f, washAlpha);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), whiteTex);
            }

            float vigAlpha = Mathf.Clamp01(intensity * vignetteMaxAlpha * (0.78f + 0.28f * beat));
            if (vignetteTex != null)
            {
                float creep = Mathf.Lerp(32f, -18f, intensity) - beat * 10f * intensity;
                Rect vr = new Rect(-creep, -creep, Screen.width + creep * 2f, Screen.height + creep * 2f);
                GUI.color = new Color(1f, 0.92f, 0.94f, vigAlpha);
                GUI.DrawTexture(vr, vignetteTex, ScaleMode.StretchToFill);
            }
            else
            {
                float border = Mathf.Lerp(18f, 90f, intensity);
                GUI.color = new Color(0.75f, 0.03f, 0.10f, vigAlpha * 0.65f);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, border), whiteTex);
                GUI.DrawTexture(new Rect(0, Screen.height - border, Screen.width, border), whiteTex);
                GUI.DrawTexture(new Rect(0, 0, border, Screen.height), whiteTex);
                GUI.DrawTexture(new Rect(Screen.width - border, 0, border, Screen.height), whiteTex);
            }

            if (hunterThresholdReached)
            {
                float rimA = (0.14f + 0.16f * beat) * intensity;
                GUI.color = new Color(0.95f, 0.05f, 0.15f, rimA);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, 4f), whiteTex);
                GUI.DrawTexture(new Rect(0, Screen.height - 4f, Screen.width, 4f), whiteTex);
            }

            GUI.color = Color.white;
        }
    }
}
