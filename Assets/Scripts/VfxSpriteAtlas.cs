using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Procedural VFX sprite and texture atlas for Crimson Campus (facade).
    /// Delegates to the sub-generators in Services/VfxSpriteAtlas.
    /// </summary>
    public static class VfxSpriteAtlas
    {
        public static Sprite GetSoftGlowSprite(string key, Color color, int size = 64)
        {
            return VfxLightSprites.GetSoftGlowSprite(key, color, size);
        }

        public static Sprite GetPixelHaloSprite(string key, Color color, int size = 32)
        {
            return VfxLightSprites.GetPixelHaloSprite(key, color, size);
        }

        public static Sprite GetWindowSpillSprite(Color color)
        {
            return VfxLightSprites.GetWindowSpillSprite(color);
        }

        public static Sprite GetCrimsonGroundPoolSprite()
        {
            return VfxLightSprites.GetCrimsonGroundPoolSprite();
        }

        public static Sprite GetCrimsonSkyBeamSprite()
        {
            return VfxLightSprites.GetCrimsonSkyBeamSprite();
        }

        public static Sprite GetSakuraPetalSprite(int variant)
        {
            return VfxAmbientParticleSprites.GetSakuraPetalSprite(variant);
        }

        public static Sprite GetSparkleSprite(int frame)
        {
            return VfxAmbientParticleSprites.GetSparkleSprite(frame);
        }

        public static Sprite GetSparkStreakSprite()
        {
            return VfxAmbientParticleSprites.GetSparkStreakSprite();
        }

        public static Sprite GetFeatherSprite(int variant)
        {
            return VfxAmbientParticleSprites.GetFeatherSprite(variant);
        }

        public static Sprite GetFireflySprite()
        {
            return VfxAmbientParticleSprites.GetFireflySprite();
        }

        public static Sprite GetDustPuffSprite(int frame)
        {
            return VfxAmbientParticleSprites.GetDustPuffSprite(frame);
        }

        public static Sprite GetEmberSprite()
        {
            return VfxAmbientParticleSprites.GetEmberSprite();
        }

        public static Sprite GetSoulWispSprite()
        {
            return VfxSupernaturalSprites.GetSoulWispSprite();
        }

        public static Sprite GetMiniBatSprite(int frame)
        {
            return VfxSupernaturalSprites.GetMiniBatSprite(frame);
        }

        public static Sprite GetBloodOrbSprite()
        {
            return VfxSupernaturalSprites.GetBloodOrbSprite();
        }

        public static Sprite GetBloodDropSprite(int variant)
        {
            return VfxSupernaturalSprites.GetBloodDropSprite(variant);
        }

        public static Sprite GetRuneFragmentSprite(int variant)
        {
            return VfxSupernaturalSprites.GetRuneFragmentSprite(variant);
        }

        public static Sprite GetPixelHeartSprite(Color col)
        {
            return VfxSupernaturalSprites.GetPixelHeartSprite(col);
        }

        public static Sprite GetClawSlashSprite()
        {
            return VfxCombatCueSprites.GetClawSlashSprite();
        }

        public static Sprite GetSilverGlintSprite()
        {
            return VfxCombatCueSprites.GetSilverGlintSprite();
        }

        public static Sprite GetLungeChevronSprite()
        {
            return VfxCombatCueSprites.GetLungeChevronSprite();
        }

        public static Sprite GetFangBiteProceduralSprite()
        {
            return VfxCombatCueSprites.GetFangBiteProceduralSprite();
        }

        public static Sprite GetMistWispSprite()
        {
            return VfxAtmosphereSprites.GetMistWispSprite();
        }

        public static Sprite GetCharmAuraSprite(bool bloodMoon)
        {
            return VfxCharmAuraSprites.GetCharmAuraSprite(bloodMoon);
        }

        public static Sprite GetCharmAuraSprite(float power01)
        {
            return VfxCharmAuraSprites.GetCharmAuraSprite(power01);
        }

        public static Sprite GetAltarSanctuaryAuraSprite()
        {
            return VfxCharmAuraSprites.GetAltarSanctuaryAuraSprite();
        }

        public static Sprite GetShockwaveRingSprite(string key, Color col, int size = 96)
        {
            return VfxAtmosphereSprites.GetShockwaveRingSprite(key, col, size);
        }

        public static Sprite GetDelicateSingleRingSprite(string key, Color col, int size = 96)
        {
            return VfxAtmosphereSprites.GetDelicateSingleRingSprite(key, col, size);
        }

        public static Sprite GetLightBeamSprite()
        {
            return VfxAtmosphereSprites.GetLightBeamSprite();
        }

        public static Texture2D GetVignetteTexture()
        {
            return VfxAtmosphereSprites.GetVignetteTexture();
        }

        public static Sprite GetHolyWaterZoneSprite(bool active)
        {
            return VfxHazardSprites.GetHolyWaterZoneSprite(active);
        }

        public static Sprite GetSolarSpotlightBeamSprite()
        {
            return VfxHazardSprites.GetSolarSpotlightBeamSprite();
        }

        public static Sprite GetAimLineSprite()
        {
            return VfxHazardSprites.GetAimLineSprite();
        }

        public static Sprite GetClawSlashArcSprite()
        {
            return VfxHazardSprites.GetClawSlashArcSprite();
        }

        public static Sprite GetBossPowerCrestSprite()
        {
            return VfxHazardSprites.GetBossPowerCrestSprite();
        }

        public static Sprite GetEtherWispSprite(int variant)
        {
            return VfxSuperPowerSprites.GetEtherWispSprite(variant);
        }

        public static Sprite GetFrostFlakeSprite(int variant)
        {
            return VfxSuperPowerSprites.GetFrostFlakeSprite(variant);
        }

        public static Sprite GetIceShardSprite(int variant)
        {
            return VfxSuperPowerSprites.GetIceShardSprite(variant);
        }

        public static Sprite GetChronoSparkSprite()
        {
            return VfxSuperPowerSprites.GetChronoSparkSprite();
        }

        public static Sprite GetConfusionMarkSprite()
        {
            return VfxSuperPowerSprites.GetConfusionMarkSprite();
        }

        public static Sprite GetRainStreakSprite(bool bloodRain, bool heavy)
        {
            return VfxWeatherSprites.GetRainStreakSprite(bloodRain, heavy);
        }

        public static Sprite GetBloodRainDropSprite(int variant)
        {
            return VfxWeatherSprites.GetBloodRainDropSprite(variant);
        }

        public static Sprite GetWaterRainDropSprite(bool heavy)
        {
            return VfxWeatherSprites.GetWaterRainDropSprite(heavy);
        }

        public static Sprite GetGroundSplashSprite(int frame, bool bloodRain)
        {
            return VfxWeatherSprites.GetGroundSplashSprite(frame, bloodRain);
        }

        public static Sprite GetPuddleRippleSprite(int frame, bool bloodRain)
        {
            return VfxWeatherSprites.GetPuddleRippleSprite(frame, bloodRain);
        }

        public static Sprite GetLightningBoltSprite(int variant)
        {
            return VfxWeatherSprites.GetLightningBoltSprite(variant);
        }

        public static Sprite GetLightningImpactPoolSprite()
        {
            return VfxWeatherSprites.GetLightningImpactPoolSprite();
        }

        public static Sprite GetSilhouetteRevealSprite()
        {
            return VfxWeatherSprites.GetSilhouetteRevealSprite();
        }

        public static Sprite GetEnemyLightConeSprite()
        {
            return VfxMoonlightSprites.GetEnemyLightConeSprite();
        }

        public static Sprite GetContrastedHaloSprite(string key, Color color, int size = 64)
        {
            return VfxMoonlightSprites.GetContrastedHaloSprite(key, color, size);
        }

        public static Sprite GetDemonicPortalBodySprite(int frame)
        {
            return VfxDemonicPortalSprites.GetPortalBodySprite(frame);
        }

        public static Sprite GetDemonicRiftSlashSprite(int frame)
        {
            return VfxDemonicPortalSprites.GetRiftSlashSprite(frame);
        }

        public static Sprite GetDemonicPortalRuneRingSprite(int frame)
        {
            return VfxDemonicPortalSprites.GetPortalRuneRingSprite(frame);
        }

        public static Sprite GetDemonicPortalGroundPoolSprite(int frame)
        {
            return VfxDemonicPortalSprites.GetPortalGroundPoolSprite(frame);
        }

        public static Sprite GetDemonicPortalLightningSprite(int variant)
        {
            return VfxDemonicPortalSprites.GetPortalLightningSprite(variant);
        }

        public static Sprite GetDemonicPortalEmberSprite(int variant)
        {
            return VfxDemonicPortalSprites.GetPortalEmberSprite(variant);
        }
    }
}
