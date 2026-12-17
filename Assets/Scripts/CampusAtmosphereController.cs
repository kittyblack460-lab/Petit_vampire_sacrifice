using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Atmospheric &amp; action VFX controller for Crimson Campus (facade).
    /// Delegates to the sub-services in Assets/Scripts/Services/CampusAtmosphere:
    /// world props (sway/flicker/anim), ambient life (fireflies, mist, sakura, embers),
    /// pooled transient FX, action VFX recipes and the screen overlay.
    /// </summary>
    public class CampusAtmosphereController : MonoBehaviour
    {
        private readonly AtmosphereContext _ctx;
        private readonly AtmosphereWorldProps _props;
        private readonly AtmosphereAmbientLife _ambient;
        private readonly AtmosphereTransientFx _transient;
        private readonly AtmosphereActionVfx _actions;
        private readonly AtmosphereScreenOverlay _overlay;
        private readonly AtmosphereWeatherService _weather;
        private readonly AtmosphereGroundMoonlight _groundMoonlight;

        public System.Action OnLightningTriggered
        {
            get => _weather.OnLightningTriggered;
            set => _weather.OnLightningTriggered = value;
        }

        public float LightningRevealIntensity => _weather.LightningReveal01;

        public CampusAtmosphereController()
        {
            _ctx = new AtmosphereContext();
            _props = new AtmosphereWorldProps(_ctx);
            _ambient = new AtmosphereAmbientLife(_ctx);
            _transient = new AtmosphereTransientFx(_ctx);
            _actions = new AtmosphereActionVfx(_ctx, _transient);
            _overlay = new AtmosphereScreenOverlay(_ctx);
            _weather = new AtmosphereWeatherService();
            _groundMoonlight = new AtmosphereGroundMoonlight();
        }

        private void Awake()
        {
            _ctx.Host = transform;
        }

        // =====================================================================
        // INITIALIZATION & REGISTRATION
        // =====================================================================

        public void Initialize(Transform worldRoot)
        {
            _ctx.Host = transform;
            _ctx.EnsureContainers(worldRoot);
            _weather.Initialize(worldRoot, transform);
            _groundMoonlight.Initialize(worldRoot, transform);

            if (!_ctx.AmbientSeeded)
            {
                _ctx.AmbientSeeded = true;
                _ambient.SpawnInitialMistWisps();
                _ambient.SpawnAmbientFireflies();
            }
        }

        public void PrepareWorldRebuild()
        {
            _ctx.Host = transform;
            _ctx.DetachFromWorld();
            _props.ClearAll();
            _ambient.ClearWorldBoundEmitters();
            _weather.PrepareWorldRebuild();
            _groundMoonlight.PrepareWorldRebuild();
        }

        public void RegisterSwayObject(Transform t, float strength = 2.4f, float speed = 1.5f)
        {
            _props.RegisterSwayObject(t, strength, speed);
        }

        public void RegisterFlickerLight(SpriteRenderer sr, float baseAlpha, float baseScale, float speed = 4.5f, float amp = 0.14f)
        {
            _props.RegisterFlickerLight(sr, baseAlpha, baseScale, speed, amp);
        }

        public void RegisterAnimatedSprite(SpriteRenderer sr, Sprite[] frames, float fps = 5f)
        {
            _props.RegisterAnimatedSprite(sr, frames, fps);
        }

        public void RegisterLampPoint(Vector2 pos)
        {
            _ctx.Host = transform;
            _ambient.RegisterLampPoint(pos);
        }

        public void RegisterBrazierPoint(Vector2 pos)
        {
            _ctx.Host = transform;
            _ambient.RegisterBrazierPoint(pos);
        }

        public void RegisterCherryTreePoint(Vector2 pos)
        {
            _ctx.Host = transform;
            _ambient.RegisterCherryTreePoint(pos);
        }

        public void RegisterPuddleAnchor(PuddleAnchor anchor)
        {
            _ctx.Host = transform;
            _weather.RegisterPuddleAnchor(anchor);
        }

        public void TriggerRaidStartLightning()
        {
            _weather.TriggerRaidStartLightning();
        }

        public void TriggerCataclysmDarken(float duration)
        {
            if (duration <= 0.001f) return;
            if (_ctx.CataclysmDarkenTimer <= 0.001f || duration >= _ctx.CataclysmDarkenTimer)
            {
                _ctx.CataclysmDarkenDuration = duration;
                _ctx.CataclysmDarkenTimer = duration;
            }
        }

        // =====================================================================
        // MAIN UPDATE TICK
        // =====================================================================

        public void Tick(float dt, Vector2 cameraPos, bool bloodMoonActive)
        {
            Tick(dt, cameraPos, AtmosphereFrameState.FromLegacy(bloodMoonActive));
        }

        public void Tick(float dt, Vector2 cameraPos, in AtmosphereFrameState frame)
        {
            if (dt <= 0f) return;
            _ctx.Host = transform;
            _ctx.EnsureContainers();

            _ctx.Time += dt;
            bool moonVisual = frame.BloodMoonActive || frame.EternalNightActive;
            _ctx.BloodMoonBlend = Mathf.MoveTowards(_ctx.BloodMoonBlend, moonVisual ? 1f : 0f, dt * 1.4f);

            _props.UpdateSwayObjects();
            _props.UpdateFlickerLights();
            _props.UpdateAnimatedSprites(dt);
            _ambient.UpdateFireflies(dt, cameraPos);
            _ambient.UpdateMistWisps(dt, cameraPos);
            _ambient.UpdateSakuraSystem(dt, cameraPos);
            _ambient.UpdateBrazierEmbers(dt, cameraPos);

            _transient.UpdateAfterimages(dt);
            _transient.UpdateTransientParticles(dt);
            _transient.UpdateRings(dt);
            _transient.UpdateSoulWisps(dt);
            _transient.UpdateCueFx(dt);

            _weather.Tick(dt, cameraPos, in frame);
            _groundMoonlight.Tick(dt, cameraPos, in frame);
            _ctx.CataclysmDarkenTimer = Mathf.Max(0f, _ctx.CataclysmDarkenTimer - dt);

            _ctx.WeatherRainDensity = _weather.CurrentRainDensity;
            _ctx.WeatherIsBloodRain = _weather.IsBloodRainActive;
            _ctx.WeatherVeilColor = _weather.CurrentScreenVeilColor;
            _ctx.WeatherVeilAlpha = _weather.CurrentScreenVeilAlpha;
            _ctx.WeatherLightningFlash01 = _weather.LightningFlash01;
        }

        // =====================================================================
        // SCREEN OVERLAY (CALLED FROM OnGUI)
        // =====================================================================

        public void DrawScreenOverlay(
            bool bloodMoonActive,
            float crimsonFlashAlpha,
            int lunarSealStage = 0,
            bool eternalNight = false,
            int nightPhase = 0,
            bool solarWarning = false,
            bool holyWarning = false,
            bool invisActive = false,
            bool slowMoActive = false,
            bool freezeActive = false,
            float slowMoClockPulse = 0f,
            float victoryMoonAwakenIntensity = 0f,
            float invisTimeLeft = 0f,
            float slowMoTimeLeft = 0f,
            float freezeTimeLeft = 0f,
            float victoryDaylightIntensity = 0f,
            int morganaEclipsePhase = 0,
            float morganaEclipseIntensity = 0f,
            Color? morganaEclipseTint = null)
        {
            _overlay.DrawScreenOverlay(
                bloodMoonActive,
                crimsonFlashAlpha,
                lunarSealStage,
                eternalNight,
                nightPhase,
                solarWarning,
                holyWarning,
                invisActive,
                slowMoActive,
                freezeActive,
                slowMoClockPulse,
                victoryMoonAwakenIntensity,
                invisTimeLeft,
                slowMoTimeLeft,
                freezeTimeLeft,
                victoryDaylightIntensity,
                morganaEclipsePhase,
                morganaEclipseIntensity,
                morganaEclipseTint);
        }

        // =====================================================================
        // ACTION VFX API
        // =====================================================================

        public void SpawnAfterimage(Sprite sprite, Vector3 worldPos, bool flipX, Color tint, float duration = 0.24f, int sortingOrder = 0, Vector3? scale = null, float rotZ = 0f, Color? endTint = null)
        {
            if (!CrimsonVfxSettings.DecorativeFxEnabled) return;
            _ctx.Host = transform;
            _transient.SpawnAfterimage(sprite, worldPos, flipX, tint, duration, sortingOrder, scale, rotZ, endTint);
        }

        public void SpawnFootstepDust(Vector2 pos, Color tint)
        {
            if (!CrimsonVfxSettings.DecorativeFxEnabled) return;
            if (CrimsonVfxSettings.VfxLevel == CrimsonVfxSettings.LevelLow && Random.value < 0.5f) return;
            _ctx.Host = transform;
            _actions.SpawnFootstepDust(pos, tint);
        }

        public void SpawnCharmSparkle(Vector2 pos)
        {
            if (!CrimsonVfxSettings.DecorativeFxEnabled) return;
            if (CrimsonVfxSettings.VfxLevel == CrimsonVfxSettings.LevelLow && Random.value < 0.5f) return;
            _ctx.Host = transform;
            _actions.SpawnCharmSparkle(pos);
        }

        public void SpawnCharmBurst(Vector2 pos, Color accentColor)
        {
            if (!CrimsonVfxSettings.DecorativeFxEnabled) return;
            _ctx.Host = transform;
            _actions.SpawnCharmBurst(pos, accentColor);
        }

        public void SpawnWinkWave(Vector2 pos, float maxRadius)
        {
            if (!CrimsonVfxSettings.DecorativeFxEnabled) return;
            _ctx.Host = transform;
            _actions.SpawnWinkWave(pos, maxRadius);
        }

        public void SpawnDashBurst(Vector2 pos, Vector2 dashDir, bool isStart)
        {
            if (!CrimsonVfxSettings.DecorativeFxEnabled) return;
            _ctx.Host = transform;
            _actions.SpawnDashBurst(pos, dashDir, isStart);
        }

        public void SpawnWorldBloodSplashBurst(Vector2 center, int count, float radius)
        {
            if (!CrimsonVfxSettings.DecorativeFxEnabled) return;
            _ctx.Host = transform;
            _weather.SpawnBloodRainShowerAround(center, count, radius);
        }

        public void SpawnSacrificeClimax(Vector2 center, int count, bool atAltar, bool calmSingleColor = false)
        {
            if (!CrimsonVfxSettings.DecorativeFxEnabled) return;
            _ctx.Host = transform;
            _actions.SpawnSacrificeClimax(center, count, atAltar, calmSingleColor);
            if (calmSingleColor) return;
            SacrificeImpactProfile profile = SacrificeImpactCalculator.Evaluate(count, atAltar);
            AtmosphereSacrificeTierVfx.GetBloodRainShowerParams(profile.Tier, out int showerCount, out float showerRadius);
            if (showerCount > 0)
                _weather.SpawnBloodRainShowerAround(center, showerCount, showerRadius);
            if (profile.CataclysmDarkenDuration > 0f)
                TriggerCataclysmDarken(profile.CataclysmDarkenDuration);
        }

        public void SpawnSoftRing(Vector2 pos, string key, Color col, float startR, float endR, float duration, int sortingOrder = 5430, float peakAlpha = 0.62f)
        {
            _ctx.Host = transform;
            _ctx.EnsureContainers();
            _transient.SpawnSoftRing(pos, key, col, 96, startR, endR, duration, 0f, sortingOrder, 12f, peakAlpha);
        }

        public void SpawnSoulWisp(Vector2 startPos, Vector2 targetPos, Color tint)
        {
            if (!CrimsonVfxSettings.DecorativeFxEnabled) return;
            if (CrimsonVfxSettings.VfxLevel == CrimsonVfxSettings.LevelLow && Random.value < 0.45f) return;
            _ctx.Host = transform;
            _transient.SpawnSoulWisp(startPos, targetPos, tint);
        }

        public void SpawnEnemyCue(Vector2 pos, Vector2 dir, bool isHunter)
        {
            // Toujours actif pour la lisibilite des attaques ennemies
            _ctx.Host = transform;
            _actions.SpawnEnemyCue(pos, dir, isHunter);
        }

        public void SpawnPerfectDodgeBurst(Vector2 pos)
        {
            if (!CrimsonVfxSettings.DecorativeFxEnabled) return;
            _ctx.Host = transform;
            _actions.SpawnPerfectDodgeBurst(pos);
        }

        public void SpawnBloodShieldShatter(Vector2 pos)
        {
            if (!CrimsonVfxSettings.DecorativeFxEnabled) return;
            _ctx.Host = transform;
            _actions.SpawnBloodShieldShatter(pos);
        }

        public void SpawnFangBiteImpact(Vector2 pos)
        {
            if (!CrimsonVfxSettings.DecorativeFxEnabled) return;
            _ctx.Host = transform;
            _actions.SpawnFangBiteImpact(pos);
        }

        public void SpawnAscensionClimax(Vector2 pos)
        {
            if (!CrimsonVfxSettings.DecorativeFxEnabled) return;
            _ctx.Host = transform;
            _actions.SpawnAscensionClimax(pos);
        }

        public void SpawnUpgradeBurst(Vector2 pos)
        {
            if (!CrimsonVfxSettings.DecorativeFxEnabled) return;
            _ctx.Host = transform;
            _actions.SpawnUpgradeBurst(pos);
        }

        public void SpawnInvisMistWisp(Vector2 pos, Color tint)
        {
            if (!CrimsonVfxSettings.DecorativeFxEnabled) return;
            if (CrimsonVfxSettings.VfxLevel == CrimsonVfxSettings.LevelLow && Random.value < 0.45f) return;
            _ctx.Host = transform;
            _actions.SpawnInvisMistWisp(pos, tint);
        }

        public void SpawnInvisDecoyFade(Sprite sprite, Vector3 worldPos, bool flipX)
        {
            if (!CrimsonVfxSettings.DecorativeFxEnabled) return;
            _ctx.Host = transform;
            _actions.SpawnInvisDecoyFade(sprite, worldPos, flipX);
        }

        public void SpawnInvisRematerializeConverge(Vector2 targetPos)
        {
            if (!CrimsonVfxSettings.DecorativeFxEnabled) return;
            _ctx.Host = transform;
            _actions.SpawnInvisRematerializeConverge(targetPos);
        }

        public void SpawnInvisExitBurst(Vector2 pos)
        {
            if (!CrimsonVfxSettings.DecorativeFxEnabled) return;
            _ctx.Host = transform;
            _actions.SpawnInvisExitBurst(pos);
        }

        public void SpawnConfusionCue(Vector2 pos)
        {
            // Toujours actif pour la lisibilite de la perte d'aggro ennemie
            _ctx.Host = transform;
            _actions.SpawnConfusionCue(pos);
        }

        public void SpawnChronoWave(Vector2 center, bool isEnter)
        {
            if (!CrimsonVfxSettings.DecorativeFxEnabled) return;
            _ctx.Host = transform;
            _actions.SpawnChronoWave(center, isEnter);
        }

        public void SpawnChronoAmbientMote(Vector2 pos)
        {
            if (!CrimsonVfxSettings.DecorativeFxEnabled) return;
            if (CrimsonVfxSettings.VfxLevel == CrimsonVfxSettings.LevelLow && Random.value < 0.45f) return;
            _ctx.Host = transform;
            _actions.SpawnChronoAmbientMote(pos);
        }

        public void SpawnChronoGhostTrail(Sprite sprite, Vector3 worldPos, bool flipX, bool isProjectile = false)
        {
            if (!CrimsonVfxSettings.DecorativeFxEnabled) return;
            if (CrimsonVfxSettings.VfxLevel == CrimsonVfxSettings.LevelLow && Random.value < 0.45f) return;
            _ctx.Host = transform;
            _actions.SpawnChronoGhostTrail(sprite, worldPos, flipX, isProjectile);
        }

        public void SpawnFrostWave(Vector2 center)
        {
            if (!CrimsonVfxSettings.DecorativeFxEnabled) return;
            _ctx.Host = transform;
            _actions.SpawnFrostWave(center);
        }

        public void SpawnFrostCrystalImpact(Vector2 pos, bool isBoss = false)
        {
            if (!CrimsonVfxSettings.DecorativeFxEnabled) return;
            _ctx.Host = transform;
            _actions.SpawnFrostCrystalImpact(pos, isBoss);
        }

        public void SpawnFrostCrackChip(Vector2 pos, int count = 2)
        {
            if (!CrimsonVfxSettings.DecorativeFxEnabled) return;
            _ctx.Host = transform;
            _actions.SpawnFrostCrackChip(pos, count);
        }

        public void SpawnFrostCrystalFlake(Vector2 pos, bool nearPlayer = false)
        {
            if (!CrimsonVfxSettings.DecorativeFxEnabled) return;
            if (CrimsonVfxSettings.VfxLevel == CrimsonVfxSettings.LevelLow && Random.value < 0.50f) return;
            _ctx.Host = transform;
            _actions.SpawnFrostCrystalFlake(pos, nearPlayer);
        }

        public void SpawnIceShardsBurst(Vector2 pos, int count = 10, bool includeRing = true)
        {
            if (!CrimsonVfxSettings.DecorativeFxEnabled) return;
            _ctx.Host = transform;
            int scaledCount = CrimsonVfxSettings.ScaleCount(count, 3);
            _actions.SpawnIceShardsBurst(pos, scaledCount, includeRing);
        }

        public void ClearTransientFx()
        {
            _transient.ClearTransientFx();
        }

        private void OnDestroy()
        {
            _overlay.Dispose();
        }
    }
}
