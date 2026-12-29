using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Cible meteo calculee a partir de l'etat courant de la nuit, des evenements et de la carte.
    /// </summary>
    internal readonly struct WeatherStateTarget
    {
        public readonly float RainDensity;
        public readonly float RainSpeed;
        public readonly float RainAngleDeg;
        public readonly bool HeavyRain;
        public readonly float PuddleRippleRate;
        public readonly bool LightningEnabled;
        public readonly float LightningIntervalMin;
        public readonly float LightningIntervalMax;
        public readonly bool IsBloodRain;
        public readonly Color RainTint;
        public readonly Color RippleTint;
        public readonly Color ScreenVeilColor;
        public readonly float ScreenVeilAlpha;

        public WeatherStateTarget(
            float rainDensity,
            float rainSpeed,
            float rainAngleDeg,
            bool heavyRain,
            float puddleRippleRate,
            bool lightningEnabled,
            float lightningIntervalMin,
            float lightningIntervalMax,
            bool isBloodRain,
            Color rainTint,
            Color rippleTint,
            Color screenVeilColor,
            float screenVeilAlpha)
        {
            RainDensity = Mathf.Clamp01(rainDensity);
            RainSpeed = Mathf.Max(0f, rainSpeed);
            RainAngleDeg = rainAngleDeg;
            HeavyRain = heavyRain;
            PuddleRippleRate = Mathf.Max(0f, puddleRippleRate);
            LightningEnabled = lightningEnabled;
            LightningIntervalMin = Mathf.Max(0f, lightningIntervalMin);
            LightningIntervalMax = Mathf.Max(LightningIntervalMin, lightningIntervalMax);
            IsBloodRain = isBloodRain;
            RainTint = rainTint;
            RippleTint = rippleTint;
            ScreenVeilColor = screenVeilColor;
            ScreenVeilAlpha = Mathf.Clamp01(screenVeilAlpha);
        }
    }

    /// <summary>
    /// Evalue le profil meteo gothique cible en fonction de la phase nocturne,
    /// de la Lune de Sang, des raids d'Inquisition, de la Nuit Eternelle et de la carte.
    /// Tous les effets restent 100 % in-game (ScreenVeilAlpha = 0f).
    /// </summary>
    internal static class WeatherProfiles
    {
        // Palette pluie nocturne (argent bleute gothique)
        private static readonly Color CalmRainTint = new Color(0.90f, 0.95f, 1.00f, 0.84f);
        private static readonly Color HeavyRainTint = new Color(0.86f, 0.94f, 1.00f, 0.92f);
        private static readonly Color NormalRippleTint = new Color(0.86f, 0.94f, 1.00f, 0.76f);
        private static readonly Color NormalVeilColor = new Color(0.09f, 0.15f, 0.27f, 1.00f);

        // Palette pluie de sang (blanc legerement rose pour preserver les pixels #3b0718/#dc2626/#fb7185/#fff1f2)
        private static readonly Color BloodRainTint = new Color(1.00f, 0.96f, 0.97f, 0.96f);
        private static readonly Color BloodRippleTint = new Color(0.957f, 0.247f, 0.369f, 0.86f);
        private static readonly Color BloodVeilColor = new Color(0.42f, 0.05f, 0.13f, 1.00f);

        private static readonly WeatherStateTarget EternalNightTarget = new WeatherStateTarget(
            rainDensity: 0f,
            rainSpeed: 12.0f,
            rainAngleDeg: -10.0f,
            heavyRain: false,
            puddleRippleRate: 0f,
            lightningEnabled: false,
            lightningIntervalMin: 0f,
            lightningIntervalMax: 0f,
            isBloodRain: false,
            rainTint: CalmRainTint,
            rippleTint: NormalRippleTint,
            screenVeilColor: NormalVeilColor,
            screenVeilAlpha: 0f);

        public static WeatherStateTarget Evaluate(in AtmosphereFrameState frame)
        {
            if (frame.EternalNightActive)
                return EternalNightTarget;

            float rainDensity;
            float rainSpeed;
            float rainAngleDeg;
            bool heavyRain;
            float puddleRippleRate;

            switch (frame.NightPhase)
            {
                case 1:
                    // 2h : bruine fine in-game (~32 gouttes)
                    rainDensity = 0.34f;
                    rainSpeed = 13.5f;
                    rainAngleDeg = -12.0f;
                    heavyRain = false;
                    puddleRippleRate = 0.85f;
                    break;

                case 2:
                    // 4h : pluie soutenue in-game (~60 gouttes)
                    rainDensity = 0.62f;
                    rainSpeed = 16.5f;
                    rainAngleDeg = -16.0f;
                    heavyRain = true;
                    puddleRippleRate = 1.35f;
                    break;

                case 3:
                    // Pre-Aube : averse dense in-game (~77 gouttes)
                    rainDensity = 0.80f;
                    rainSpeed = 18.5f;
                    rainAngleDeg = -19.0f;
                    heavyRain = true;
                    puddleRippleRate = 1.75f;
                    break;

                default:
                    // 0 (Minuit) : nuit calme
                    rainDensity = 0f;
                    rainSpeed = 12.0f;
                    rainAngleDeg = -10.0f;
                    heavyRain = false;
                    puddleRippleRate = 0f;
                    break;
            }

            bool lightningEnabled = false;
            float lightningIntervalMin = 0f;
            float lightningIntervalMax = 0f;

            if (frame.InquisitionRaidActive)
            {
                lightningEnabled = true;
                lightningIntervalMin = 3.2f;
                lightningIntervalMax = 5.4f;
                rainDensity = Mathf.Clamp01(Mathf.Max(rainDensity, 0.42f) + 0.20f);
                puddleRippleRate = Mathf.Max(puddleRippleRate, 1.25f);
                rainSpeed = Mathf.Max(rainSpeed, 15.5f);
                rainAngleDeg = Mathf.Min(rainAngleDeg, -15.5f);
            }

            bool isBloodRain = false;
            Color rainTint = heavyRain ? HeavyRainTint : CalmRainTint;
            Color rippleTint = NormalRippleTint;
            Color screenVeilColor = NormalVeilColor;

            if (frame.BloodMoonActive)
            {
                isBloodRain = true;
                // Lune de Sang bien lisible : pluie de traits fins de sang qui tombent et eclaboussent au sol
                rainDensity = Mathf.Max(rainDensity, 0.86f);
                puddleRippleRate = Mathf.Max(puddleRippleRate, 1.55f);
                heavyRain = true;
                rainSpeed = Mathf.Max(rainSpeed, 17.0f);
                rainAngleDeg = Mathf.Min(rainAngleDeg, -14.0f);
                rainTint = BloodRainTint;
                rippleTint = BloodRippleTint;
                screenVeilColor = BloodVeilColor;
            }

            // Modulateurs propres a chaque carte
            switch (frame.MapId)
            {
                case "cloister":
                    rainDensity *= 0.95f;
                    puddleRippleRate *= 1.25f;
                    break;

                case "alleys":
                    rainDensity *= 1.15f;
                    puddleRippleRate *= 1.22f;
                    break;

                case "ballroom":
                    rainDensity *= 0.88f;
                    break;
            }

            // Duel de Morgana : une bruine claire suffit, meme sous la Lune de Sang (le rouge annonce les attaques)
            if (frame.MorganaDuelActive)
            {
                rainDensity = Mathf.Min(rainDensity, 0.20f);
                puddleRippleRate = Mathf.Min(puddleRippleRate, 0.4f);
                heavyRain = false;
                isBloodRain = false;
                rainTint = CalmRainTint;
                rippleTint = NormalRippleTint;
                screenVeilColor = NormalVeilColor;
            }

            rainDensity = Mathf.Clamp01(rainDensity);

            return new WeatherStateTarget(
                rainDensity: rainDensity,
                rainSpeed: rainSpeed,
                rainAngleDeg: rainAngleDeg,
                heavyRain: heavyRain,
                puddleRippleRate: puddleRippleRate,
                lightningEnabled: lightningEnabled,
                lightningIntervalMin: lightningIntervalMin,
                lightningIntervalMax: lightningIntervalMax,
                isBloodRain: isBloodRain,
                rainTint: rainTint,
                rippleTint: rippleTint,
                screenVeilColor: screenVeilColor,
                screenVeilAlpha: 0f);
        }
    }
}
