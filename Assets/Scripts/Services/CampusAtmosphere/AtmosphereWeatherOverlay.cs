using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Surcouche ecran meteo ultra-legere : zero voile plein ecran, zero assombrissement Cataclysme,
    /// uniquement une lueur de bordure bleutee ultra-breve sur les eclairs de Battue.
    /// </summary>
    internal sealed class AtmosphereWeatherOverlay
    {
        // Flash electrique d'Inquisition (#bae6fd / #38bdf8)
        private static readonly Color LightningPaleSky = new Color(0.729f, 0.902f, 0.992f, 1f);
        private static readonly Color LightningElectricBlue = new Color(0.220f, 0.741f, 0.973f, 1f);
        private const float MaxLightningBorderAlpha = 0.16f;

        public void Draw(
            Rect fullScreen,
            Rect edgeScreen,
            Texture2D flatWhiteTex,
            Texture2D edgeGlowTex,
            float rainDensity,
            bool isBloodRain,
            Color veilColor,
            float veilAlpha,
            float lightningFlash01,
            float cataclysmDarken01)
        {
            // Voile de pluie plein ecran et assombrissement Cataclysme 30+ supprimes (100 % in-game).
            // Seule subsiste une lueur de bordure bleutee ultra-breve sur les eclairs de Battue,
            // strictement coupee si !ScreenShakeEnabled.
            if (!CrimsonVfxSettings.ScreenShakeEnabled || edgeGlowTex == null || lightningFlash01 <= 0.003f)
                return;

            float flashScale = CrimsonVfxSettings.FlashIntensity;
            if (flashScale <= 0.01f)
                return;

            float linearScale = QualitySettings.activeColorSpace == ColorSpace.Linear ? 0.88f : 1.0f;
            float flash = Mathf.Clamp01(lightningFlash01 * flashScale) * linearScale;
            float alpha = Mathf.Min(MaxLightningBorderAlpha, flash * MaxLightningBorderAlpha);
            if (alpha <= 0.002f)
                return;

            Color prevColor = GUI.color;
            Color edgeBoltColor = Color.Lerp(LightningElectricBlue, LightningPaleSky, flash * 0.55f);
            GUI.color = new Color(edgeBoltColor.r, edgeBoltColor.g, edgeBoltColor.b, alpha);
            GUI.DrawTexture(edgeScreen, edgeGlowTex, ScaleMode.StretchToFill);
            GUI.color = prevColor;
        }
    }
}
