using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Paliers d'impact sensoriel pour creer un ecart franc entre sacrifices de 1-9, 10-19, 20-29 et 30+ fideles.
    /// </summary>
    public enum SacrificeImpactTier
    {
        Standard = 0,
        Grand10 = 1,
        Major20 = 2,
        Cataclysm30 = 3
    }

    /// <summary>
    /// Profil complet d'impact d'un sacrifice (camera, hitstop, flash, ondes, memoire sol, audio, haptique).
    /// </summary>
    public readonly struct SacrificeImpactProfile
    {
        public readonly SacrificeImpactTier Tier;
        public readonly int RawCount;
        public readonly bool AtAltar;
        public readonly float ScaleBoost;

        public readonly float ShakeDuration;
        public readonly float ShakeIntensity;
        public readonly float AftershockDelay;
        public readonly float AftershockIntensity;

        public readonly float CameraZoomFactor;
        public readonly float CameraZoomDuration;

        public readonly float HitstopDuration;
        public readonly float HitstopTimeScale;

        public readonly float FlashAlpha;
        public readonly float CataclysmDarkenDuration;

        public readonly float Wave1Radius;
        public readonly float Wave2Radius;

        public readonly int GroundPetalCount;
        public readonly int GroundRuneCount;
        public readonly int GroundMajorSealCount;
        public readonly int GroundEclipseGlyphCount;

        public readonly string SfxKey;

        public readonly float HapticStrength;
        public readonly float HapticLowFreq;
        public readonly float HapticDuration;
        public readonly float HapticAftershockDelay;
        public readonly float HapticAftershockStrength;
        public readonly float LedDuration;

        public readonly Color BannerColor;

        public SacrificeImpactProfile(
            SacrificeImpactTier tier,
            int rawCount,
            bool atAltar,
            float scaleBoost,
            float shakeDuration,
            float shakeIntensity,
            float aftershockDelay,
            float aftershockIntensity,
            float cameraZoomFactor,
            float cameraZoomDuration,
            float hitstopDuration,
            float hitstopTimeScale,
            float flashAlpha,
            float cataclysmDarkenDuration,
            float wave1Radius,
            float wave2Radius,
            int groundPetalCount,
            int groundRuneCount,
            int groundMajorSealCount,
            int groundEclipseGlyphCount,
            string sfxKey,
            float hapticStrength,
            float hapticLowFreq,
            float hapticDuration,
            float hapticAftershockDelay,
            float hapticAftershockStrength,
            float ledDuration,
            Color bannerColor)
        {
            Tier = tier;
            RawCount = rawCount;
            AtAltar = atAltar;
            ScaleBoost = scaleBoost;
            ShakeDuration = shakeDuration;
            ShakeIntensity = shakeIntensity;
            AftershockDelay = aftershockDelay;
            AftershockIntensity = aftershockIntensity;
            CameraZoomFactor = cameraZoomFactor;
            CameraZoomDuration = cameraZoomDuration;
            HitstopDuration = hitstopDuration;
            HitstopTimeScale = hitstopTimeScale;
            FlashAlpha = flashAlpha;
            CataclysmDarkenDuration = cataclysmDarkenDuration;
            Wave1Radius = wave1Radius;
            Wave2Radius = wave2Radius;
            GroundPetalCount = groundPetalCount;
            GroundRuneCount = groundRuneCount;
            GroundMajorSealCount = groundMajorSealCount;
            GroundEclipseGlyphCount = groundEclipseGlyphCount;
            SfxKey = sfxKey;
            HapticStrength = hapticStrength;
            HapticLowFreq = hapticLowFreq;
            HapticDuration = hapticDuration;
            HapticAftershockDelay = hapticAftershockDelay;
            HapticAftershockStrength = hapticAftershockStrength;
            LedDuration = ledDuration;
            BannerColor = bannerColor;
        }

        public string GetLocalizedTierBanner()
        {
            switch (Tier)
            {
                case SacrificeImpactTier.Grand10:
                    return CrimsonLoc.Pick6(
                        $"GRAND SACRIFICE x{RawCount} !",
                        $"GRAND SACRIFICE x{RawCount}!",
                        $"GRAN SACRIFICIO x{RawCount}!",
                        $"GROSSES OPFER x{RawCount}!",
                        $"GRANDE SACRIFICIO x{RawCount}!",
                        $"GRANDE SACRIFICIO x{RawCount}!");
                case SacrificeImpactTier.Major20:
                    return CrimsonLoc.Pick6(
                        $"RITUEL MAJEUR x{RawCount} !",
                        $"MAJOR RITUAL x{RawCount}!",
                        $"RITUAL MAYOR x{RawCount}!",
                        $"GROSSES RITUAL x{RawCount}!",
                        $"RITUALE MAGGIORE x{RawCount}!",
                        $"RITUAL MAIOR x{RawCount}!");
                case SacrificeImpactTier.Cataclysm30:
                    return CrimsonLoc.Pick6(
                        $"CATACLYSME DE SANG x{RawCount} !",
                        $"BLOOD CATACLYSM x{RawCount}!",
                        $"CATACLISMO DE SANGRE x{RawCount}!",
                        $"BLUTKATAKLYSMUS x{RawCount}!",
                        $"CATACLISMA DI SANGUE x{RawCount}!",
                        $"CATACLISMO DE SANGUE x{RawCount}!");
                default:
                    return "";
            }
        }
    }

    /// <summary>
    /// Evalue le palier d'impact exact d'un sacrifice en fonction du nombre de fideles offertes.
    /// </summary>
    public static class SacrificeImpactCalculator
    {
        public static SacrificeImpactTier GetTier(int count)
        {
            if (count >= 30) return SacrificeImpactTier.Cataclysm30;
            if (count >= 20) return SacrificeImpactTier.Major20;
            if (count >= 10) return SacrificeImpactTier.Grand10;
            return SacrificeImpactTier.Standard;
        }

        public static SacrificeImpactProfile Evaluate(int count, bool atAltar)
        {
            int safeCount = Mathf.Max(1, count);
            SacrificeImpactTier tier = GetTier(safeCount);
            float altarBoost = atAltar ? 0.16f : 0f;

            switch (tier)
            {
                case SacrificeImpactTier.Cataclysm30:
                {
                    float extra = Mathf.Min(0.25f, (safeCount - 30) * 0.015f);
                    return new SacrificeImpactProfile(
                        tier: tier,
                        rawCount: safeCount,
                        atAltar: atAltar,
                        scaleBoost: 1.92f + extra + altarBoost,
                        shakeDuration: 0.74f,
                        shakeIntensity: 0.90f,
                        aftershockDelay: 0.22f,
                        aftershockIntensity: 0.52f,
                        cameraZoomFactor: 0.912f,
                        cameraZoomDuration: 0.56f,
                        hitstopDuration: 0.095f,
                        hitstopTimeScale: 0.08f,
                        flashAlpha: 0.38f,
                        cataclysmDarkenDuration: 0f,
                        wave1Radius: 17.5f,
                        wave2Radius: 13.5f,
                        groundPetalCount: 4,
                        groundRuneCount: 4,
                        groundMajorSealCount: 1,
                        groundEclipseGlyphCount: 1,
                        sfxKey: "sacrifice_boom_30",
                        hapticStrength: 1.00f,
                        hapticLowFreq: 0.22f,
                        hapticDuration: 0.60f,
                        hapticAftershockDelay: 0.18f,
                        hapticAftershockStrength: 0.72f,
                        ledDuration: 0.95f,
                        bannerColor: new Color(0.92f, 0.55f, 1.00f, 1f));
                }

                case SacrificeImpactTier.Major20:
                {
                    float sub = (safeCount - 20) / 10f;
                    return new SacrificeImpactProfile(
                        tier: tier,
                        rawCount: safeCount,
                        atAltar: atAltar,
                        scaleBoost: 1.54f + sub * 0.16f + altarBoost,
                        shakeDuration: 0.54f,
                        shakeIntensity: 0.68f,
                        aftershockDelay: 0.16f,
                        aftershockIntensity: 0.32f,
                        cameraZoomFactor: 0.946f,
                        cameraZoomDuration: 0.40f,
                        hitstopDuration: 0.045f,
                        hitstopTimeScale: 0.18f,
                        flashAlpha: 0.30f,
                        cataclysmDarkenDuration: 0f,
                        wave1Radius: 14.0f,
                        wave2Radius: 10.4f,
                        groundPetalCount: 3,
                        groundRuneCount: 2,
                        groundMajorSealCount: 1,
                        groundEclipseGlyphCount: 0,
                        sfxKey: "sacrifice_boom_20",
                        hapticStrength: 0.86f,
                        hapticLowFreq: 0.30f,
                        hapticDuration: 0.44f,
                        hapticAftershockDelay: 0.14f,
                        hapticAftershockStrength: 0.48f,
                        ledDuration: 0.78f,
                        bannerColor: new Color(1.00f, 0.84f, 0.28f, 1f));
                }

                case SacrificeImpactTier.Grand10:
                {
                    float sub = (safeCount - 10) / 10f;
                    return new SacrificeImpactProfile(
                        tier: tier,
                        rawCount: safeCount,
                        atAltar: atAltar,
                        scaleBoost: 1.24f + sub * 0.14f + altarBoost,
                        shakeDuration: 0.40f,
                        shakeIntensity: 0.48f,
                        aftershockDelay: 0f,
                        aftershockIntensity: 0f,
                        cameraZoomFactor: 0.972f,
                        cameraZoomDuration: 0.28f,
                        hitstopDuration: 0f,
                        hitstopTimeScale: 1f,
                        flashAlpha: 0.22f,
                        cataclysmDarkenDuration: 0f,
                        wave1Radius: 11.2f,
                        wave2Radius: 8.2f,
                        groundPetalCount: 2,
                        groundRuneCount: 1,
                        groundMajorSealCount: 0,
                        groundEclipseGlyphCount: 0,
                        sfxKey: "sacrifice_boom_10",
                        hapticStrength: 0.72f,
                        hapticLowFreq: 0.38f,
                        hapticDuration: 0.34f,
                        hapticAftershockDelay: 0f,
                        hapticAftershockStrength: 0f,
                        ledDuration: 0.62f,
                        bannerColor: new Color(1.00f, 0.93f, 0.60f, 1f));
                }

                default:
                {
                    float sub = Mathf.Clamp01((safeCount - 1) / 9f);
                    return new SacrificeImpactProfile(
                        tier: tier,
                        rawCount: safeCount,
                        atAltar: atAltar,
                        scaleBoost: 0.96f + sub * 0.16f + altarBoost,
                        shakeDuration: Mathf.Lerp(0.24f, 0.30f, sub),
                        shakeIntensity: Mathf.Lerp(0.24f, 0.33f, sub),
                        aftershockDelay: 0f,
                        aftershockIntensity: 0f,
                        cameraZoomFactor: 1.000f,
                        cameraZoomDuration: 0f,
                        hitstopDuration: 0f,
                        hitstopTimeScale: 1f,
                        flashAlpha: 0.14f,
                        cataclysmDarkenDuration: 0f,
                        wave1Radius: Mathf.Lerp(7.8f, 9.0f, sub),
                        wave2Radius: Mathf.Lerp(5.4f, 6.4f, sub),
                        groundPetalCount: safeCount >= 5 ? 1 : 0,
                        groundRuneCount: 0,
                        groundMajorSealCount: 0,
                        groundEclipseGlyphCount: 0,
                        sfxKey: "sacrifice_boom",
                        hapticStrength: Mathf.Lerp(0.46f, 0.56f, sub),
                        hapticLowFreq: 0.44f,
                        hapticDuration: 0.22f,
                        hapticAftershockDelay: 0f,
                        hapticAftershockStrength: 0f,
                        ledDuration: 0.48f,
                        bannerColor: new Color(1.00f, 0.92f, 0.48f, 1f));
                }
            }
        }
    }
}
