using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Atmospheric &amp; action VFX controller for Crimson Campus (facade).
    /// Delegates to the sub-services in Assets/Scripts/Services/CampusAtmosphere:
    /// world props (sway/flicker/anim), ambient life (fireflies, mist, sakura, embers),
    /// pooled transient FX, action VFX recipes and the screen overlay.
    /// </summary>
    public partial class CampusAtmosphereController : MonoBehaviour
    {
        private readonly AtmosphereContext _ctx;
        private readonly AtmosphereWorldProps _props;
        private readonly AtmosphereAmbientLife _ambient;
        private readonly AtmosphereTransientFx _transient;
        private readonly AtmosphereActionVfx _actions;
        private readonly AtmosphereScreenOverlay _overlay;
        private readonly AtmosphereWeatherService _weather;
        private readonly AtmosphereGroundMoonlight _groundMoonlight;
        private readonly CampusLightLayer _lightLayer;
        private readonly AtmosphereMoonRays _moonRays;
        private readonly AtmosphereWildlife _wildlife;
        private readonly AtmosphereNightStage _nightStage;
        private Camera _viewCam;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        private float _decorElapsed, _decorWait;
#endif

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
            _lightLayer = new CampusLightLayer();
            _moonRays = new AtmosphereMoonRays();
            _wildlife = new AtmosphereWildlife();
            _nightStage = new AtmosphereNightStage(_lightLayer);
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
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            _decorElapsed = _decorWait = 0f;
#endif
            _props.ClearAll();
            _ambient.ClearWorldBoundEmitters();
            _weather.PrepareWorldRebuild();
            _nightStage.PrepareWorldRebuild();
            _groundMoonlight.PrepareWorldRebuild();
            _lightLayer.PrepareWorldRebuild();
            _wetGround.PrepareWorldRebuild();
            _wildlife.PrepareWorldRebuild();
            ClearDecorWorld();
        }

        /// <summary>
        /// Active toute l'ambiance de la map v2 : lumiere, ombres portees, rayons de lune, nouvelle pluie, petite vie.
        /// Inactif par defaut. A appeler avant de declarer lampes et flaques, apres EnvArtV2.WorldActive.
        /// </summary>
        public void SetLightLayerEnabled(bool enabled)
        {
            _lightLayer.SetEnabled(enabled);
            CampusGroundShadows.SyncVisibility(enabled);
            _moonRays.SetEnabled(false, transform); // rayons de lune coupes a la demande de la creatrice
            _groundMoonlight.Suppressed = enabled;  // et pas de taches de lune au sol non plus
            _weather.SetWorldV2(enabled, transform);
            _ambient.SetWorldV2(enabled);
            _wildlife.SetEnabled(enabled, transform);
            SetDecorLifeEnabled(enabled);
        }

        /// <summary>Demi-taille de la vue en unites, pour ne dessiner que ce qui se voit.</summary>
        private Vector2 GetViewHalf()
        {
            if (_viewCam == null) _viewCam = Camera.main;
            return _viewCam != null && _viewCam.orthographic
                ? new Vector2(_viewCam.orthographicSize * _viewCam.aspect, _viewCam.orthographicSize)
                : new Vector2(17.5f, 9.8f);
        }

        /// <summary>
        /// Vrai si lumieres et halos s'affichent vraiment (couche active, shaders prets, effets Normal ou Eleve).
        /// Se lit a chaque image : les shaders ne sont charges qu'au premier Tick apres l'activation.
        /// </summary>
        public bool LightLayerVisible => _lightLayer.Visible;

        /// <summary>
        /// Ajoute une lampe du monde. pos = la flamme ; halo = force du halo dans l'air, 0 = lumiere au sol seule.
        /// Renvoie son indice pour SetWorldLight, valable jusqu'a PrepareWorldRebuild(), ou -1 si refusee.
        /// </summary>
        public int RegisterWorldLight(Vector2 pos, float radius, Color color, float intensity = 1f, float flicker = 0.1f, float aspectY = 0.75f, float halo = 1f)
        {
            return _lightLayer.RegisterLight(pos, radius, color, intensity, flicker, aspectY, halo);
        }

        /// <summary>Change couleur et intensite d'une lampe. Indice invalide ignore ; intensite 0 = eteinte, halo compris.</summary>
        public void SetWorldLight(int id, Color color, float intensity)
        {
            _lightLayer.SetLight(id, color, intensity);
        }

        /// <summary>Aura du joueur, a rappeler a chaque image. Rayon ou intensite a 0 : aucune aura.</summary>
        public void SetPlayerLight(Vector2 pos, float radius, float intensity)
        {
            _lightLayer.SetPlayerLight(pos, radius, intensity);
            _wildlife.SetPlayer(pos);
        }

        public void RegisterSwayObject(Transform t, float strength = 2.4f, float speed = 1.5f)
        {
            _props.RegisterSwayObject(t, strength, speed);
        }

        public void RegisterFlickerLight(SpriteRenderer sr, float baseAlpha, float baseScale, float speed = 4.5f, float amp = 0.14f)
        {
            _props.RegisterFlickerLight(sr, baseAlpha, baseScale, speed, amp);
        }

        public void RegisterAnimatedSprite(SpriteRenderer sr, Sprite[] frames, float fps = 5f, SpriteRenderer lightSr = null, Sprite[] lightFrames = null)
        {
            _props.RegisterAnimatedSprite(sr, frames, fps, lightSr, lightFrames);
        }

        public void RegisterLampPoint(Vector2 pos)
        {
            _ctx.Host = transform;
            _ambient.RegisterLampPoint(pos);
            _wildlife.RegisterLamp(pos);
        }

        public void SetBraziersCold(bool cold)
        {
            if (_ambient != null) _ambient.BraziersCold = cold;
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
            _wildlife.RegisterPuddle(in anchor);
            _nightStage.RegisterWater(in anchor, transform);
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

            Vector2 viewHalf = GetViewHalf();
            CampusWind.Tick(dt, _ctx.WeatherRainDensity, _ctx.BloodMoonBlend);
            TickAmbientSprites(dt, cameraPos, viewHalf);

            _transient.UpdateAfterimages(dt);
            _transient.UpdateTransientParticles(dt);
            _transient.UpdateRings(dt);
            _transient.UpdateSoulWisps(dt);
            _transient.UpdateCueFx(dt);
            _actions.UpdateCharm(dt);

            _weather.Tick(dt, cameraPos, viewHalf, in frame);
            _wetGround.Tick(dt, cameraPos, viewHalf, in frame, _weather);
            SetWindowPaneWetness(GroundWetness); // sous la pluie, les reflets remplacent en partie les carreaux
            _groundMoonlight.Tick(dt, cameraPos, in frame);
            _lightLayer.ClearFreeLights();
            _moonRays.Tick(dt, cameraPos, viewHalf, in frame, _weather.CurrentRainDensity, _weather.BloodRainBlend, _lightLayer);
            _wildlife.Tick(dt, cameraPos, viewHalf, _ctx.BloodMoonBlend, _weather.CurrentRainDensity);
            TickDecorLife(dt, cameraPos, viewHalf, in frame);
            _lightLayer.Tick(dt, in frame, _weather.LightningFlash01, transform);
            _nightStage.Tick(dt, cameraPos, viewHalf, in frame, transform);
            _ctx.NightShade01 = _nightStage.Shade01;
            CampusGroundShadows.SyncVisibility(_lightLayer.Enabled);
            _ctx.CataclysmDarkenTimer = Mathf.Max(0f, _ctx.CataclysmDarkenTimer - dt);

            _ctx.WeatherRainDensity = _weather.CurrentRainDensity;
            _ctx.WeatherIsBloodRain = _weather.IsBloodRainActive;
            _ctx.WeatherVeilColor = _weather.CurrentScreenVeilColor;
            _ctx.WeatherVeilAlpha = _weather.CurrentScreenVeilAlpha;
            _ctx.WeatherLightningFlash01 = _weather.LightningFlash01;
        }

        private void TickAmbientSprites(float dt, Vector2 cameraPos, Vector2 viewHalf)
        {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            // Decor lent a 30 Hz. Conserver le temps ecoule sans rattraper les images
            // perdues en rafale. Les effets d'action et la camera restent a pleine cadence.
            const float interval = 1f / 30f;
            _decorElapsed += dt;
            _decorWait -= dt;
            if (_decorWait > 0.0001f) return;
            _decorWait = _decorWait <= -interval ? interval : _decorWait + interval;
            dt = _decorElapsed;
            _decorElapsed = 0f;
#endif
            _props.UpdateSwayObjects();
            _props.UpdateFlickerLights();
            _props.UpdateAnimatedSprites(dt);
            _ambient.UpdateFireflies(dt, cameraPos, viewHalf);
            _ambient.UpdateMistWisps(dt, cameraPos);
            _ambient.UpdateSakuraSystem(dt, cameraPos);
            _ambient.UpdateBrazierEmbers(dt, cameraPos);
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

        public void SpawnCharmBurst(Transform girl, Vector2 feet, int count, float delay = 0f)
        {
            if (!CrimsonVfxSettings.DecorativeFxEnabled) return;
            _ctx.Host = transform;
            _actions.SpawnCharmBurst(girl, feet, count, delay);
        }

        public void SpawnCharmKiss(Transform player, Vector2 feet, bool left, float delay)
        {
            if (!CrimsonVfxSettings.DecorativeFxEnabled) return;
            _ctx.Host = transform;
            _actions.SpawnCharmKiss(player, feet, left, delay);
        }

        // Toujours visible, meme effets desactives : c'est elle qui montre la portee du Baiser
        public void SpawnWinkWave(Vector2 pos, float maxRadius)
        {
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
            _actions.ClearCharm();
            if (_doubleDash != null) _doubleDash.Clear();
        }

        private void OnDestroy()
        {
            _overlay.Dispose();
            _nightStage.Dispose();
            _lightLayer.Dispose();
            _moonRays.Dispose();
            _weather.Dispose();
            _wetGround.Dispose();
            _groundRelief.Dispose();
            _wildlife.Dispose();
            DisposeDecorLife();
            CampusGroundShadows.SyncVisibility(false);
        }
    }
}
