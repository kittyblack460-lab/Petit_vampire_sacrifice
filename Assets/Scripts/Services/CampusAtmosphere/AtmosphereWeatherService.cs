using System;
using System.Collections.Generic;
using UnityEngine;
using URandom = UnityEngine.Random;

namespace CrimsonCampus
{
    /// <summary>
    /// Service meteo gothique 100 % in-game zero-GC : pluie physique ancree dans le monde
    /// (gouttes d'eau et traits fins de pluie de sang avec gravite et depth-sorting Y dynamique),
    /// eclaboussures au sol animees, clapotis sur flaques et eclairs ancres au sol.
    /// </summary>
    internal sealed class AtmosphereWeatherService
    {
        private const int MaxRainDrops = 96, MaxBloodRainDrops = 88, MaxGroundSplashes = 56, MaxPuddleRipples = 28, MaxLightningBolts = 2;
        private const int GroundSplashSortingOrder = -9982, RippleSortingOrder = -9982;
        private const int LightningGroundSortingOrder = -9970, LightningRingSortingOrder = -9969;

        private const float FieldHalfW = 19.5f, FieldHalfH = 11.5f, PuddleVisibleDistSq = 24f * 24f;
        private const float SplashAnimFrameDur = 0.06f, SplashAnimTotalDur = SplashAnimFrameDur * 3f;
        private const float LightningTotalDuration = 0.58f, LightningRingDuration = 0.26f;

        private static readonly Color BoltCoreColor = new Color(0.92f, 0.98f, 1.00f, 1f);
        private static readonly Color BoltEdgeColor = new Color(0.220f, 0.741f, 0.973f, 1f);
        private static readonly Color BoltRingColor = new Color(0.75f, 0.90f, 1.00f, 1f);
        private static readonly Color BloodDropTint = new Color(1.00f, 0.97f, 0.98f, 1f);
        private static readonly Color WaterSplashTint = new Color(0.92f, 0.96f, 1.00f, 1f);

        private struct RainDrop
        {
            public SpriteRenderer Sr;
            public Vector2 ImpactPos;
            public float Height, FallSpeed, Gravity, WindSlopeX, Scale, AlphaMul, LifeTime;
            public bool Active, IsBlood, Heavy, UsingGlowMat, OneShot;
            public int Variant;
            public bool AppliedBlood, AppliedHeavy;
            public int AppliedVariant;
        }

        private struct GroundSplash
        {
            public SpriteRenderer Sr;
            public float Age, StainDuration, Scale, BaseAlpha;
            public bool Active, IsBlood, UsingGlowMat;
            public int LastFrameIdx;
        }

        private struct PuddleRipple
        {
            public SpriteRenderer Sr;
            public float Age, Duration, BaseScale, MaxScaleMul;
            public bool Active, IsBlood, UsingGlowMat;
            public int LastFrameIdx;
        }

        private Transform _host, _weatherRoot, _rainRoot, _splashRoot, _rippleRoot, _lightningRoot;
        private Material _defaultSpriteMaterial;
        private Sprite _lightningRingSprite;

        private readonly RainDrop[] _rainDrops = new RainDrop[MaxRainDrops];
        private readonly GroundSplash[] _groundSplashes = new GroundSplash[MaxGroundSplashes];
        private readonly PuddleRipple[] _ripples = new PuddleRipple[MaxPuddleRipples];

        private readonly SpriteRenderer[] _boltRenderers = new SpriteRenderer[MaxLightningBolts];
        private readonly SpriteRenderer[] _boltGroundSr = new SpriteRenderer[MaxLightningBolts];
        private readonly SpriteRenderer[] _boltRingSr = new SpriteRenderer[MaxLightningBolts];
        private readonly Vector2[] _boltImpactWorldPos = new Vector2[MaxLightningBolts];
        private readonly float[] _boltAlphaMuls = new float[MaxLightningBolts];

        private readonly List<PuddleAnchor> _puddles = new List<PuddleAnchor>(64);
        private readonly List<int> _visiblePuddleIndices = new List<int>(64);

        private bool _stateSeeded, _hasCameraPos, _lightningActive, _pendingImmediateLightning, _wasLightningEnabled;
        private float _currentRainSpeed = 14f, _currentRainAngleDeg = -14f, _currentRippleRate, _rippleSpawnAccum;
        private float _lightningElapsed, _lightningCooldown;
        private int _activeBoltCount;
        private Vector2 _lastCameraPos;
        private Color _currentRainTint = new Color(0.90f, 0.95f, 1.00f, 0.84f);
        private Color _currentRippleTint = new Color(0.86f, 0.94f, 1.00f, 0.76f);

        private AtmosphereRainV2 _rainV2;
        private readonly List<PuddleAnchor> _rainPuddles = new List<PuddleAnchor>(24);

        /// <summary>Flaques de pluie (CampusWetGround) : 0 = absentes, 1 = pleines. Les gouttes n'y font des ronds que si elles existent.</summary>
        internal float RainPuddleFill { get; set; }

        public Action OnLightningTriggered;

        public float CurrentRainDensity { get; private set; }
        public bool IsBloodRainActive { get; private set; }
        public float BloodRainBlend { get; private set; }
        public float LightningFlash01 { get; private set; }
        public float LightningReveal01 { get; private set; }
        public Color CurrentScreenVeilColor { get; private set; } = new Color(0.09f, 0.15f, 0.27f, 1f);
        public float CurrentScreenVeilAlpha { get; private set; }

        public void Initialize(Transform worldRoot, Transform host)
        {
            _host = host != null ? host : _host;
            EnsureContainers(worldRoot);
        }

        public void PrepareWorldRebuild()
        {
            if (_weatherRoot != null && _host != null && _weatherRoot.parent != _host)
                _weatherRoot.SetParent(_host, false);

            _puddles.Clear();
            _rainPuddles.Clear();
            _visiblePuddleIndices.Clear();
            _rippleSpawnAccum = 0f;
            _lightningActive = false;
            LightningFlash01 = 0f;
            LightningReveal01 = 0f;

            _rainV2?.Clear();
            for (int i = 0; i < MaxRainDrops; i++)
                if (_rainDrops[i].Active) DeactivateRainDrop(ref _rainDrops[i]);

            for (int i = 0; i < MaxGroundSplashes; i++)
            {
                if (!_groundSplashes[i].Active) continue;
                _groundSplashes[i].Active = false;
                if (_groundSplashes[i].Sr != null) _groundSplashes[i].Sr.gameObject.SetActive(false);
            }

            for (int i = 0; i < MaxPuddleRipples; i++)
            {
                if (!_ripples[i].Active) continue;
                _ripples[i].Active = false;
                if (_ripples[i].Sr != null) _ripples[i].Sr.gameObject.SetActive(false);
            }

            DeactivateLightningRenderers();
        }

        public void RegisterPuddleAnchor(PuddleAnchor anchor) => _puddles.Add(anchor);

        internal void SetRainPuddles(List<PuddleAnchor> puddles)
        {
            _rainPuddles.Clear();
            _rainPuddles.AddRange(puddles);
        }

        internal void SpawnRainRipple(Vector2 pos) => SpawnRippleAt(pos, BloodRainBlend > 0.35f);

        /// <summary>Map v2 : gouttes, impacts et ondes passent par AtmosphereRainV2. Meteo et eclairs ne changent pas.</summary>
        public void SetWorldV2(bool enabled, Transform host)
        {
            if (_rainV2 == null)
            {
                if (!enabled) return;
                _rainV2 = new AtmosphereRainV2(this);
            }
            _rainV2.SetEnabled(enabled, host);
        }

        private bool UsesRainV2 => _rainV2 != null && _rainV2.Active;

        public void Dispose() => _rainV2?.Dispose();

        public void TriggerRaidStartLightning()
        {
            if (_hasCameraPos && _weatherRoot != null) StartLightningStrike(_lastCameraPos, 3.2f, 5.4f);
            else _pendingImmediateLightning = true;
        }

        /// <summary>
        /// Declenche une averse physique ponctuelle de gouttes de sang qui tombent et
        /// eclaboussent dans le disque (center, radius) — utilisee sur les sacrifices 10/20/30.
        /// </summary>
        public void SpawnBloodRainShowerAround(Vector2 center, int count, float radius)
        {
            if (count <= 0 || CrimsonVfxSettings.VfxLevel <= CrimsonVfxSettings.LevelOff) return;
            if (_weatherRoot == null && _host != null) EnsureContainers(null);
            if (_rainRoot == null) return;
            if (UsesRainV2)
            {
                _rainV2.SpawnShower(center, Mathf.Clamp(Mathf.RoundToInt(count * CrimsonVfxSettings.ParticleScale), 1, 96), radius, _currentRainAngleDeg);
                return;
            }

            float pScale = Mathf.Max(0.45f, CrimsonVfxSettings.ParticleScale);
            int spawnCount = Mathf.Clamp(Mathf.Max(Mathf.Min(count, 8), Mathf.RoundToInt(count * pScale)), 1, MaxRainDrops);
            float safeRadius = Mathf.Max(0.8f, radius);
            float baseSlope = _currentRainAngleDeg < -1f
                ? Mathf.Clamp(Mathf.Tan(_currentRainAngleDeg * Mathf.Deg2Rad), -0.32f, -0.06f)
                : -0.10f;

            for (int k = 0; k < spawnCount; k++)
            {
                int slot = AcquireOneShotRainSlot();
                if (slot < 0) break;

                float ang = URandom.Range(0f, Mathf.PI * 2f);
                float dist = Mathf.Lerp(0.16f, 1.0f, Mathf.Sqrt(URandom.value)) * safeRadius;
                Vector2 impact = new Vector2(center.x + Mathf.Cos(ang) * dist, center.y + Mathf.Sin(ang) * dist);
                float layerT = spawnCount > 1 ? (float)k / (spawnCount - 1) : 0.5f;
                float startHeight = Mathf.Clamp(Mathf.Lerp(4.5f, 10.5f, layerT) + URandom.Range(-0.45f, 0.45f), 4.5f, 10.5f);

                ConfigureRainDrop(ref _rainDrops[slot], impact, startHeight,
                    URandom.Range(15.0f, 19.5f), URandom.Range(11.0f, 15.0f),
                    baseSlope + URandom.Range(-0.04f, 0.04f), URandom.Range(0.88f, 1.20f),
                    URandom.Range(0.84f, 1.00f), true, true, true, URandom.Range(0, 2));
            }
        }

        public void Tick(float dt, Vector2 cameraPos, Vector2 viewHalf, in AtmosphereFrameState frame)
        {
            float safeDt = dt <= 0f ? 0f : Mathf.Min(dt, 0.1f);
            _lastCameraPos = cameraPos;
            _hasCameraPos = true;
            if (_weatherRoot == null && _host != null) EnsureContainers(null);

            WeatherStateTarget target = WeatherProfiles.Evaluate(in frame);
            UpdateWeatherState(safeDt, in target);
            UpdateRainDrops(safeDt, cameraPos, in target);
            if (UsesRainV2)
                _rainV2.Tick(safeDt, cameraPos, viewHalf, CurrentRainDensity, _currentRainSpeed, _currentRainAngleDeg, BloodRainBlend > 0.35f, _currentRainTint, _currentRippleTint);
            UpdateGroundSplashes(safeDt);
            UpdatePuddleRipples(safeDt, cameraPos);
            UpdateLightning(safeDt, cameraPos, in target);
        }

        private void EnsureContainers(Transform worldRoot)
        {
            Transform parent = worldRoot != null ? worldRoot : _host;
            if (_weatherRoot == null)
            {
                _weatherRoot = CreateContainer("AtmosphereWeather", parent);
                _rainRoot = CreateContainer("RainPool", _weatherRoot);
                _splashRoot = CreateContainer("GroundSplashPool", _weatherRoot);
                _rippleRoot = CreateContainer("RipplePool", _weatherRoot);
                _lightningRoot = CreateContainer("LightningBolts", _weatherRoot);
            }
            else if (worldRoot != null && _weatherRoot.parent != worldRoot)
            {
                _weatherRoot.SetParent(worldRoot, false);
            }
        }

        private static Transform CreateContainer(string name, Transform parent)
        {
            GameObject go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            return go.transform;
        }

        private void UpdateWeatherState(float dt, in WeatherStateTarget target)
        {
            if (!_stateSeeded)
            {
                _stateSeeded = true;
                _currentRainSpeed = target.RainSpeed;
                _currentRainAngleDeg = target.RainAngleDeg;
                _currentRainTint = target.RainTint;
                _currentRippleTint = target.RippleTint;
                CurrentScreenVeilColor = target.ScreenVeilColor;
            }
            CurrentRainDensity = Mathf.MoveTowards(CurrentRainDensity, target.RainDensity, dt * 0.42f);
            _currentRainSpeed = Mathf.MoveTowards(_currentRainSpeed, target.RainSpeed, dt * 8.0f);
            _currentRainAngleDeg = Mathf.MoveTowards(_currentRainAngleDeg, target.RainAngleDeg, dt * 18.0f);
            _currentRippleRate = Mathf.MoveTowards(_currentRippleRate, target.PuddleRippleRate, dt * 1.15f);
            BloodRainBlend = Mathf.MoveTowards(BloodRainBlend, target.IsBloodRain ? 1f : 0f, dt * 0.85f);
            IsBloodRainActive = target.IsBloodRain || BloodRainBlend > 0.25f;
            _currentRainTint = MoveColorTowards(_currentRainTint, target.RainTint, dt * 1.4f);
            _currentRippleTint = MoveColorTowards(_currentRippleTint, target.RippleTint, dt * 1.4f);
            CurrentScreenVeilColor = MoveColorTowards(CurrentScreenVeilColor, target.ScreenVeilColor, dt * 1.2f);
            CurrentScreenVeilAlpha = 0f;
        }

        // =====================================================================
        // RAIN DROPS (96 pool, world-anchored gravity + dynamic Y depth sorting)
        // =====================================================================
        private void UpdateRainDrops(float dt, Vector2 cameraPos, in WeatherStateTarget target)
        {
            if (_rainRoot == null) return;
            bool vfxOff = CrimsonVfxSettings.VfxLevel <= CrimsonVfxSettings.LevelOff;
            bool useBlood = BloodRainBlend > 0.35f;
            int densityCap = useBlood ? MaxBloodRainDrops : MaxRainDrops;
            int desiredDrops = (vfxOff || UsesRainV2 || CurrentRainDensity <= 0.005f) ? 0
                : Mathf.Clamp(Mathf.RoundToInt(densityCap * CurrentRainDensity * CrimsonVfxSettings.ParticleScale), 0, MaxRainDrops);

            bool useHeavy = target.HeavyRain || CurrentRainDensity >= 0.58f;
            float windSlope = Mathf.Tan(_currentRainAngleDeg * Mathf.Deg2Rad);
            float densityAlpha = Mathf.Lerp(0.72f, 1.0f, CurrentRainDensity);
            Camera cam = Camera.main;
            float fovScale = cam != null ? Mathf.Clamp(cam.orthographicSize / 9.8f, 1f, 1.5f) : 1f;
            float activeHalfW = FieldHalfW * fovScale;
            float activeHalfH = FieldHalfH * fovScale;

            for (int i = 0; i < MaxRainDrops; i++)
            {
                ref RainDrop drop = ref _rainDrops[i];
                if (!drop.Active)
                {
                    if (!vfxOff && i < desiredDrops)
                        SpawnAmbientRainDrop(ref drop, cameraPos, windSlope, useBlood, useHeavy, true, activeHalfW, activeHalfH);
                    continue;
                }
                if (vfxOff) { DeactivateRainDrop(ref drop); continue; }

                if (!drop.OneShot)
                {
                    if (Mathf.Abs(drop.ImpactPos.x - cameraPos.x) > activeHalfW + 5.5f
                        || Mathf.Abs(drop.ImpactPos.y - cameraPos.y) > activeHalfH + 5.5f)
                    {
                        if (i < desiredDrops) SpawnAmbientRainDrop(ref drop, cameraPos, windSlope, useBlood, useHeavy, true, activeHalfW, activeHalfH);
                        else DeactivateRainDrop(ref drop);
                        continue;
                    }
                }

                drop.FallSpeed += drop.Gravity * dt;
                drop.Height -= drop.FallSpeed * dt;
                drop.LifeTime += dt;

                if (drop.Height <= 0f)
                {
                    HandleRainDropImpact(drop.ImpactPos, drop.IsBlood);
                    if (drop.OneShot || i >= desiredDrops || CurrentRainDensity <= 0.005f)
                        DeactivateRainDrop(ref drop);
                    else
                        SpawnAmbientRainDrop(ref drop, cameraPos, windSlope, useBlood, useHeavy, false, activeHalfW, activeHalfH);
                    continue;
                }

                UpdateRainDropVisual(ref drop, densityAlpha);
            }
        }

        private void SpawnAmbientRainDrop(ref RainDrop drop, Vector2 cameraPos, float windSlope, bool isBlood, bool heavy, bool staggerHeight, float halfW, float halfH)
        {
            Vector2 impact = new Vector2(cameraPos.x + URandom.Range(-halfW, halfW), cameraPos.y + URandom.Range(-halfH, halfH));
            float startHeight = staggerHeight ? URandom.Range(1.5f, 11.0f) : URandom.Range(6.0f, 11.0f);
            float baseSpeed = isBlood ? Mathf.Max(15.5f, _currentRainSpeed * 1.10f) : Mathf.Max(11.5f, _currentRainSpeed);
            ConfigureRainDrop(ref drop, impact, startHeight,
                baseSpeed * URandom.Range(0.86f, 1.18f),
                isBlood ? URandom.Range(10.0f, 14.5f) : URandom.Range(6.5f, 10.5f),
                windSlope + URandom.Range(-0.035f, 0.035f),
                isBlood ? URandom.Range(0.86f, 1.18f) : URandom.Range(0.86f, 1.16f),
                isBlood ? URandom.Range(0.76f, 0.98f) : URandom.Range(0.68f, 0.96f),
                isBlood, heavy, false, URandom.Range(0, 2));
        }

        private void ConfigureRainDrop(ref RainDrop drop, Vector2 impactPos, float startHeight, float fallSpeed,
            float gravity, float windSlopeX, float scale, float alphaMul, bool isBlood, bool heavy, bool oneShot, int variant)
        {
            if (drop.Sr == null) drop.Sr = CreatePooledRenderer("RainDrop", _rainRoot, 0);

            drop.ImpactPos = impactPos;
            drop.Height = startHeight;
            drop.FallSpeed = fallSpeed;
            drop.Gravity = gravity;
            drop.WindSlopeX = windSlopeX;
            drop.Scale = scale;
            drop.AlphaMul = alphaMul;
            drop.LifeTime = 0f;
            drop.Active = true;
            drop.IsBlood = isBlood;
            drop.Heavy = heavy;
            drop.OneShot = oneShot;
            drop.Variant = variant & 1;

            SpriteRenderer sr = drop.Sr;
            if (sr.sprite == null || drop.AppliedBlood != drop.IsBlood || drop.AppliedHeavy != drop.Heavy || drop.AppliedVariant != drop.Variant)
            {
                sr.sprite = drop.IsBlood
                    ? VfxWeatherSprites.GetBloodRainDropSprite(drop.Variant)
                    : VfxWeatherSprites.GetWaterRainDropSprite(drop.Heavy);
                drop.AppliedBlood = drop.IsBlood;
                drop.AppliedHeavy = drop.Heavy;
                drop.AppliedVariant = drop.Variant;
            }

            bool wantGlow = drop.IsBlood && QualitySettings.activeColorSpace == ColorSpace.Linear;
            if (drop.UsingGlowMat != wantGlow)
            {
                if (wantGlow) CrimsonHdrMaterials.ApplySubtleRim(sr); else ResetMaterialToDefault(sr);
                drop.UsingGlowMat = wantGlow;
            }

            sr.sortingOrder = Mathf.RoundToInt(-drop.ImpactPos.y * 100f) + 55;
            if (!sr.gameObject.activeSelf) sr.gameObject.SetActive(true);
            UpdateRainDropVisual(ref drop, 1f);
        }

        private void UpdateRainDropVisual(ref RainDrop drop, float densityAlpha)
        {
            SpriteRenderer sr = drop.Sr;
            if (sr == null) return;

            Vector2 pos = new Vector2(drop.ImpactPos.x - drop.Height * drop.WindSlopeX, drop.ImpactPos.y + drop.Height);
            Transform tr = sr.transform;
            tr.position = new Vector3(pos.x, pos.y, 0f);
            tr.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan(drop.WindSlopeX) * Mathf.Rad2Deg);
            if (drop.IsBlood)
            {
                float speedStretch = Mathf.Clamp(0.88f + drop.FallSpeed * 0.014f, 0.96f, 1.32f);
                tr.localScale = new Vector3(drop.Scale * 0.92f, drop.Scale * speedStretch, 1f);
            }
            else
            {
                tr.localScale = new Vector3(drop.Scale, drop.Scale, 1f);
            }

            float fadeIn = Mathf.Clamp01(drop.LifeTime / 0.08f);
            Color baseCol = drop.IsBlood ? BloodDropTint : _currentRainTint;
            float a = baseCol.a * drop.AlphaMul * fadeIn * (drop.OneShot ? 1f : densityAlpha);
            sr.color = new Color(baseCol.r, baseCol.g, baseCol.b, Mathf.Clamp01(a));
        }

        private void DeactivateRainDrop(ref RainDrop drop)
        {
            drop.Active = false;
            drop.OneShot = false;
            if (drop.Sr != null && drop.Sr.gameObject.activeSelf) drop.Sr.gameObject.SetActive(false);
        }

        private int AcquireOneShotRainSlot()
        {
            for (int i = MaxRainDrops - 1; i >= 0; i--) if (!_rainDrops[i].Active) return i;
            for (int i = MaxRainDrops - 1; i >= 0; i--) if (!_rainDrops[i].OneShot) return i;
            return -1;
        }

        private void HandleRainDropImpact(Vector2 impactPos, bool isBlood)
        {
            if (TryFindContainingPuddle(impactPos, out bool isLargeWater))
                SpawnRippleAt(impactPos, isBlood, isLargeWater);
            else
                SpawnGroundSplash(impactPos, isBlood);
        }

        internal bool TryFindContainingPuddle(Vector2 pos, out bool isLargeWater)
        {
            int count = _puddles.Count;
            for (int i = 0; i < count; i++)
            {
                PuddleAnchor p = _puddles[i];
                float dx = pos.x - p.Pos.x;
                float dy = pos.y - p.Pos.y;
                if (Mathf.Abs(dx) > p.RadiusX * 1.08f || Mathf.Abs(dy) > p.RadiusY * 1.08f) continue;
                float nx = dx / p.RadiusX;
                float ny = dy / p.RadiusY;
                if (nx * nx + ny * ny <= 1.15f) { isLargeWater = p.IsLargeWater; return true; }
            }
            isLargeWater = false;
            for (int i = 0; i < _rainPuddles.Count && RainPuddleFill > 0.35f; i++)
            {
                PuddleAnchor p = _rainPuddles[i];
                float reach = 0.72f * RainPuddleFill;
                float nx = (pos.x - p.Pos.x) / (p.RadiusX * reach);
                float ny = (pos.y - p.Pos.y) / (p.RadiusY * reach);
                if (nx * nx + ny * ny <= 1f) return true;
            }
            return false;
        }

        // =====================================================================
        // GROUND SPLASHES (56 pool, 4 frames, persistent blood stain / water glint)
        // =====================================================================
        private void SpawnGroundSplash(Vector2 impactPos, bool isBlood)
        {
            if (_splashRoot == null) return;
            int slot = -1, oldestIdx = 0;
            float oldestAge = -1f;
            for (int i = 0; i < MaxGroundSplashes; i++)
            {
                if (!_groundSplashes[i].Active) { slot = i; break; }
                if (_groundSplashes[i].Age > oldestAge) { oldestAge = _groundSplashes[i].Age; oldestIdx = i; }
            }
            if (slot < 0) slot = oldestIdx;

            ref GroundSplash sp = ref _groundSplashes[slot];
            if (sp.Sr == null) sp.Sr = CreatePooledRenderer("GroundSplash", _splashRoot, GroundSplashSortingOrder);

            sp.Age = 0f;
            sp.StainDuration = isBlood ? URandom.Range(1.3f, 2.2f) : URandom.Range(0.25f, 0.42f);
            sp.Scale = isBlood ? URandom.Range(0.68f, 0.94f) : URandom.Range(0.78f, 1.06f);
            sp.BaseAlpha = isBlood ? URandom.Range(0.88f, 1.00f) : URandom.Range(0.58f, 0.80f);
            sp.IsBlood = isBlood;
            sp.LastFrameIdx = 0;
            sp.Active = true;

            SpriteRenderer sr = sp.Sr;
            bool wantGlow = isBlood && QualitySettings.activeColorSpace == ColorSpace.Linear;
            if (sp.UsingGlowMat != wantGlow)
            {
                if (wantGlow) CrimsonHdrMaterials.ApplySubtleRim(sr); else ResetMaterialToDefault(sr);
                sp.UsingGlowMat = wantGlow;
            }

            sr.sprite = VfxWeatherSprites.GetGroundSplashSprite(0, isBlood);
            sr.flipX = URandom.value < 0.5f;
            Transform tr = sr.transform;
            tr.position = new Vector3(impactPos.x, impactPos.y, 0f);
            tr.localScale = new Vector3(sp.Scale, sp.Scale, 1f);
            Color c = isBlood ? BloodDropTint : WaterSplashTint;
            sr.color = new Color(c.r, c.g, c.b, sp.BaseAlpha);
            if (!sr.gameObject.activeSelf) sr.gameObject.SetActive(true);
        }

        private void UpdateGroundSplashes(float dt)
        {
            if (_splashRoot == null) return;
            bool vfxOff = CrimsonVfxSettings.VfxLevel <= CrimsonVfxSettings.LevelOff;

            for (int i = 0; i < MaxGroundSplashes; i++)
            {
                ref GroundSplash sp = ref _groundSplashes[i];
                if (!sp.Active) continue;
                sp.Age += dt;
                if (vfxOff || sp.Age >= SplashAnimTotalDur + sp.StainDuration)
                {
                    sp.Active = false;
                    if (sp.Sr != null && sp.Sr.gameObject.activeSelf) sp.Sr.gameObject.SetActive(false);
                    continue;
                }

                int frameIdx;
                float alpha;
                if (sp.Age < SplashAnimFrameDur) { frameIdx = 0; alpha = sp.BaseAlpha; }
                else if (sp.Age < SplashAnimFrameDur * 2f) { frameIdx = 1; alpha = sp.BaseAlpha; }
                else if (sp.Age < SplashAnimTotalDur) { frameIdx = 2; alpha = sp.BaseAlpha * 0.94f; }
                else
                {
                    frameIdx = 3;
                    float stainT = Mathf.Clamp01((sp.Age - SplashAnimTotalDur) / Mathf.Max(0.05f, sp.StainDuration));
                    if (sp.IsBlood)
                    {
                        float fadeT = stainT < 0.42f ? 0f : (stainT - 0.42f) / 0.58f;
                        alpha = sp.BaseAlpha * 0.90f * (1f - fadeT * fadeT * (3f - 2f * fadeT));
                    }
                    else
                    {
                        alpha = sp.BaseAlpha * 0.58f * (1f - stainT * stainT * (3f - 2f * stainT));
                    }
                }

                SpriteRenderer sr = sp.Sr;
                if (sr == null) continue;
                if (sp.LastFrameIdx != frameIdx || sr.sprite == null)
                {
                    sr.sprite = VfxWeatherSprites.GetGroundSplashSprite(frameIdx, sp.IsBlood);
                    sp.LastFrameIdx = frameIdx;
                }
                Color c = sp.IsBlood ? BloodDropTint : WaterSplashTint;
                sr.color = new Color(c.r, c.g, c.b, Mathf.Clamp01(alpha));
            }
        }

        // =====================================================================
        // PUDDLE RIPPLES (28 pool, triggered on puddle impacts + light puddle fill)
        // =====================================================================
        private void SpawnRippleAt(Vector2 pos, bool isBlood, bool isLargeWater = false)
        {
            if (_rippleRoot == null) return;
            if (UsesRainV2)
            {
                _rainV2.SpawnRipple(pos, isLargeWater);
                return;
            }
            int slot = -1, oldestIdx = 0;
            float oldestAge = -1f;
            for (int i = 0; i < MaxPuddleRipples; i++)
            {
                if (!_ripples[i].Active) { slot = i; break; }
                if (_ripples[i].Age > oldestAge) { oldestAge = _ripples[i].Age; oldestIdx = i; }
            }
            if (slot < 0) slot = oldestIdx;

            ref PuddleRipple r = ref _ripples[slot];
            if (r.Sr == null) r.Sr = CreatePooledRenderer("PuddleRipple", _rippleRoot, RippleSortingOrder);

            bool wantGlow = isBlood && QualitySettings.activeColorSpace == ColorSpace.Linear;
            r.Age = 0f;
            r.Duration = URandom.Range(0.36f, 0.56f);
            r.BaseScale = isLargeWater ? URandom.Range(0.94f, 1.28f) : URandom.Range(0.76f, 1.06f);
            r.MaxScaleMul = URandom.Range(1.22f, 1.44f);
            r.IsBlood = isBlood;
            r.LastFrameIdx = 0;
            r.Active = true;

            SpriteRenderer sr = r.Sr;
            if (r.UsingGlowMat != wantGlow)
            {
                if (wantGlow) CrimsonHdrMaterials.ApplySubtleRim(sr); else ResetMaterialToDefault(sr);
                r.UsingGlowMat = wantGlow;
            }
            sr.sprite = VfxWeatherSprites.GetPuddleRippleSprite(0, isBlood);
            sr.transform.position = new Vector3(pos.x, pos.y, 0f);
            float initScale = r.BaseScale * 0.74f;
            sr.transform.localScale = new Vector3(initScale, initScale, 1f);
            sr.color = new Color(_currentRippleTint.r, _currentRippleTint.g, _currentRippleTint.b, 0f);
            if (!sr.gameObject.activeSelf) sr.gameObject.SetActive(true);
        }

        private void UpdatePuddleRipples(float dt, Vector2 cameraPos)
        {
            if (_rippleRoot == null) return;
            bool vfxOff = CrimsonVfxSettings.VfxLevel <= CrimsonVfxSettings.LevelOff;
            int activeCount = 0;

            for (int i = 0; i < MaxPuddleRipples; i++)
            {
                ref PuddleRipple r = ref _ripples[i];
                if (!r.Active) continue;
                r.Age += dt;
                if (vfxOff || r.Age >= r.Duration)
                {
                    r.Active = false;
                    if (r.Sr != null && r.Sr.gameObject.activeSelf) r.Sr.gameObject.SetActive(false);
                    continue;
                }

                activeCount++;
                float t = r.Age / Mathf.Max(0.01f, r.Duration);
                int frameIdx = t < 0.34f ? 0 : (t < 0.68f ? 1 : 2);
                SpriteRenderer sr = r.Sr;
                if (sr == null) continue;
                if (r.LastFrameIdx != frameIdx || sr.sprite == null)
                {
                    sr.sprite = VfxWeatherSprites.GetPuddleRippleSprite(frameIdx, r.IsBlood);
                    r.LastFrameIdx = frameIdx;
                }

                float scale = r.BaseScale * Mathf.Lerp(0.74f, r.MaxScaleMul, t);
                sr.transform.localScale = new Vector3(scale, scale, 1f);
                float env = t < 0.20f ? (t / 0.20f) : Mathf.Clamp01((1f - t) / 0.80f);
                Color col = _currentRippleTint;
                col.a *= env * env * (3f - 2f * env);
                sr.color = col;
            }

            if (vfxOff || _currentRippleRate <= 0.01f || _puddles.Count == 0 || activeCount >= 14) return;
            _visiblePuddleIndices.Clear();
            for (int i = 0; i < _puddles.Count; i++)
                if ((_puddles[i].Pos - cameraPos).sqrMagnitude < PuddleVisibleDistSq)
                    _visiblePuddleIndices.Add(i);
            if (_visiblePuddleIndices.Count == 0) return;

            float spawnsPerSec = _currentRippleRate * Mathf.Clamp(Mathf.Sqrt(_visiblePuddleIndices.Count) * 2.2f, 1.4f, 9.0f) * CrimsonVfxSettings.ParticleScale;
            _rippleSpawnAccum = Mathf.Min(_rippleSpawnAccum + dt * spawnsPerSec, 3f);

            int spawned = 0;
            bool isBlood = BloodRainBlend > 0.35f;
            while (_rippleSpawnAccum >= 1f && spawned < 2 && activeCount < 14)
            {
                _rippleSpawnAccum -= 1f;
                spawned++;
                activeCount++;
                PuddleAnchor puddle = _puddles[_visiblePuddleIndices[URandom.Range(0, _visiblePuddleIndices.Count)]];
                float ang = URandom.Range(0f, Mathf.PI * 2f);
                float rad = Mathf.Sqrt(URandom.Range(0f, 1f)) * 0.80f;
                SpawnRippleAt(new Vector2(puddle.Pos.x + Mathf.Cos(ang) * puddle.RadiusX * rad,
                    puddle.Pos.y + Mathf.Sin(ang) * puddle.RadiusY * rad), isBlood, puddle.IsLargeWater);
            }
        }

        // =====================================================================
        // WORLD-ANCHORED LIGHTNING (bolt + ground electric pool + shockwave ring)
        // =====================================================================
        private void UpdateLightning(float dt, Vector2 cameraPos, in WeatherStateTarget target)
        {
            if (target.LightningEnabled && !_wasLightningEnabled && !_lightningActive)
                _lightningCooldown = URandom.Range(0.85f, 2.0f);
            _wasLightningEnabled = target.LightningEnabled;

            if (_pendingImmediateLightning)
            {
                _pendingImmediateLightning = false;
                StartLightningStrike(cameraPos,
                    target.LightningIntervalMin > 0f ? target.LightningIntervalMin : 3.2f,
                    target.LightningIntervalMax > 0f ? target.LightningIntervalMax : 5.4f);
            }
            else if (target.LightningEnabled && !_lightningActive && (_lightningCooldown -= dt) <= 0f)
            {
                StartLightningStrike(cameraPos, target.LightningIntervalMin, target.LightningIntervalMax);
            }

            if (!_lightningActive) { LightningFlash01 = 0f; LightningReveal01 = 0f; return; }

            _lightningElapsed += dt;
            if (_lightningElapsed >= LightningTotalDuration)
            {
                _lightningActive = false;
                LightningFlash01 = 0f;
                LightningReveal01 = 0f;
                DeactivateLightningRenderers();
                return;
            }

            float e = _lightningElapsed;
            // Double impulsion realiste : pic1 -> creux -> pic2 -> decay
            float flash = e < 0.045f ? e / 0.045f
                : e < 0.115f ? Mathf.Lerp(1.0f, 0.18f, (e - 0.045f) / 0.070f)
                : e < 0.165f ? Mathf.Lerp(0.18f, 0.86f, (e - 0.115f) / 0.050f)
                : e < 0.44f ? 0.86f * Mathf.Pow(1f - (e - 0.165f) / 0.275f, 2f)
                : 0f;

            // Revelation soutenue ~0.45s pour lire les silhouettes des chasseurs
            float reveal = e < 0.04f ? e / 0.04f
                : e < 0.41f ? Mathf.Lerp(1.0f, 0.84f, (e - 0.04f) / 0.37f)
                : 0.84f * Mathf.Clamp01(1f - (e - 0.41f) / (LightningTotalDuration - 0.41f));

            LightningFlash01 = Mathf.Clamp01(flash);
            LightningReveal01 = Mathf.Clamp01(reveal);

            bool vfxOn = CrimsonVfxSettings.VfxLevel > CrimsonVfxSettings.LevelOff;
            float comfortScale = CrimsonVfxSettings.ScreenShakeEnabled ? 1.0f : 0.42f;
            Color boltTint = Color.Lerp(BoltEdgeColor, BoltCoreColor, LightningFlash01);

            float groundTail = Mathf.Clamp01(1f - e / LightningTotalDuration);
            float groundEnv = Mathf.Max(LightningFlash01, groundTail * groundTail * 0.52f);
            float ringT = Mathf.Clamp01(e / LightningRingDuration);
            bool showRing = vfxOn && e < LightningRingDuration;
            float ringRadius = Mathf.Lerp(0.35f, 2.80f, 1f - (1f - ringT) * (1f - ringT));
            float ringAlphaBase = (1f - ringT) * (1f - ringT * 0.35f) * 0.90f * comfortScale;

            for (int i = 0; i < MaxLightningBolts; i++)
            {
                bool inUse = vfxOn && i < _activeBoltCount;
                float mul = _boltAlphaMuls[i];

                SpriteRenderer boltSr = _boltRenderers[i];
                if (boltSr != null)
                {
                    bool boltActive = inUse && LightningFlash01 > 0.02f;
                    if (boltSr.gameObject.activeSelf != boltActive) boltSr.gameObject.SetActive(boltActive);
                    if (boltActive)
                        boltSr.color = new Color(boltTint.r, boltTint.g, boltTint.b, Mathf.Clamp01(LightningFlash01 * 1.15f) * mul * comfortScale);
                }

                SpriteRenderer groundSr = _boltGroundSr[i];
                if (groundSr != null)
                {
                    bool groundActive = inUse && groundEnv > 0.015f;
                    if (groundSr.gameObject.activeSelf != groundActive) groundSr.gameObject.SetActive(groundActive);
                    if (groundActive)
                    {
                        float poolScale = Mathf.Lerp(0.92f, 1.24f, 1f - groundTail);
                        groundSr.transform.localScale = new Vector3(poolScale, poolScale, 1f);
                        groundSr.color = new Color(boltTint.r, boltTint.g, boltTint.b, Mathf.Clamp01(groundEnv * 0.92f) * mul * comfortScale);
                    }
                }

                SpriteRenderer ringSr = _boltRingSr[i];
                if (ringSr != null)
                {
                    bool ringActive = inUse && showRing && ringAlphaBase > 0.01f;
                    if (ringSr.gameObject.activeSelf != ringActive) ringSr.gameObject.SetActive(ringActive);
                    if (ringActive)
                    {
                        ringSr.transform.localScale = new Vector3(ringRadius, ringRadius * 0.62f, 1f);
                        ringSr.color = new Color(BoltRingColor.r, BoltRingColor.g, BoltRingColor.b, ringAlphaBase * mul);
                    }
                }
            }
        }

        private void StartLightningStrike(Vector2 cameraPos, float intervalMin, float intervalMax)
        {
            _lightningActive = true;
            _lightningElapsed = 0f;
            float safeMin = Mathf.Max(1.2f, intervalMin);
            _lightningCooldown = URandom.Range(safeMin, Mathf.Max(safeMin + 0.5f, intervalMax));
            _activeBoltCount = URandom.value < 0.42f ? 2 : 1;

            if (_lightningRoot != null)
            {
                if (_lightningRingSprite == null)
                    _lightningRingSprite = VfxSpriteAtlas.GetShockwaveRingSprite("lightning_ground_ring", BoltRingColor, 64);

                float firstSideSign = 0f;
                for (int i = 0; i < MaxLightningBolts; i++)
                {
                    if (i >= _activeBoltCount) { SetBoltSlotActive(i, false); continue; }
                    EnsureBoltSlotRenderers(i);

                    Vector2 offset = PickVisibleStrikeOffset(i == 0 ? 0f : -firstSideSign);
                    if (i == 0) firstSideSign = offset.x >= 0f ? 1f : -1f;
                    Vector2 impactPos = cameraPos + offset;
                    _boltImpactWorldPos[i] = impactPos;
                    _boltAlphaMuls[i] = i == 0 ? 1.0f : URandom.Range(0.68f, 0.88f);

                    SpriteRenderer boltSr = _boltRenderers[i];
                    boltSr.sprite = VfxWeatherSprites.GetLightningBoltSprite(URandom.Range(0, 3));
                    boltSr.flipX = URandom.value < 0.5f;
                    boltSr.sortingOrder = Mathf.RoundToInt(-impactPos.y * 100f) + 120;
                    float scale = URandom.Range(1.30f, 1.72f);
                    Transform boltTr = boltSr.transform;
                    boltTr.position = new Vector3(impactPos.x, impactPos.y, 0f);
                    boltTr.localRotation = Quaternion.Euler(0f, 0f, URandom.Range(-7.5f, 7.5f));
                    boltTr.localScale = new Vector3(scale, scale * 1.15f, 1f);
                    boltSr.color = Color.clear;

                    SpriteRenderer groundSr = _boltGroundSr[i];
                    groundSr.sprite = VfxWeatherSprites.GetLightningImpactPoolSprite();
                    groundSr.transform.position = new Vector3(impactPos.x, impactPos.y, 0f);
                    groundSr.transform.localScale = new Vector3(0.92f, 0.92f, 1f);
                    groundSr.color = Color.clear;

                    SpriteRenderer ringSr = _boltRingSr[i];
                    ringSr.sprite = _lightningRingSprite;
                    ringSr.transform.position = new Vector3(impactPos.x, impactPos.y, 0f);
                    ringSr.transform.localScale = new Vector3(0.35f, 0.35f * 0.62f, 1f);
                    ringSr.color = Color.clear;
                }
            }

            OnLightningTriggered?.Invoke();
        }

        private static Vector2 PickVisibleStrikeOffset(float forcedHorizontalSign)
        {
            const float minDist = 4.0f, maxDist = 14.0f;
            float dy = URandom.Range(-6.6f, 5.8f);
            float minDx = Mathf.Sqrt(Mathf.Max(0f, minDist * minDist - dy * dy));
            float maxDx = Mathf.Min(13.2f, Mathf.Sqrt(Mathf.Max(minDx * minDx, maxDist * maxDist - dy * dy)));
            if (maxDx < minDx) maxDx = minDx;
            float sign = forcedHorizontalSign != 0f ? (forcedHorizontalSign > 0f ? 1f : -1f) : (URandom.value < 0.5f ? -1f : 1f);
            return new Vector2(sign * URandom.Range(minDx, maxDx), dy);
        }

        private void EnsureBoltSlotRenderers(int i)
        {
            if (_boltRenderers[i] == null) { _boltRenderers[i] = CreatePooledRenderer("LightningBolt", _lightningRoot, 0); CrimsonHdrMaterials.ApplyGlow(_boltRenderers[i]); }
            if (_boltGroundSr[i] == null) { _boltGroundSr[i] = CreatePooledRenderer("LightningImpactPool", _lightningRoot, LightningGroundSortingOrder); CrimsonHdrMaterials.ApplyGlow(_boltGroundSr[i]); }
            if (_boltRingSr[i] == null) { _boltRingSr[i] = CreatePooledRenderer("LightningImpactRing", _lightningRoot, LightningRingSortingOrder); CrimsonHdrMaterials.ApplyGlow(_boltRingSr[i]); }
        }

        private void SetBoltSlotActive(int i, bool active)
        {
            if (_boltRenderers[i] != null && _boltRenderers[i].gameObject.activeSelf != active) _boltRenderers[i].gameObject.SetActive(active);
            if (_boltGroundSr[i] != null && _boltGroundSr[i].gameObject.activeSelf != active) _boltGroundSr[i].gameObject.SetActive(active);
            if (_boltRingSr[i] != null && _boltRingSr[i].gameObject.activeSelf != active) _boltRingSr[i].gameObject.SetActive(active);
        }

        private void DeactivateLightningRenderers()
        {
            for (int i = 0; i < MaxLightningBolts; i++) SetBoltSlotActive(i, false);
        }

        private SpriteRenderer CreatePooledRenderer(string objName, Transform parent, int sortingOrder)
        {
            GameObject go = new GameObject(objName);
            go.transform.SetParent(parent, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = sortingOrder;
            if (_defaultSpriteMaterial == null) _defaultSpriteMaterial = sr.sharedMaterial;
            return sr;
        }

        private void ResetMaterialToDefault(SpriteRenderer sr)
        {
            if (sr != null && _defaultSpriteMaterial != null && sr.sharedMaterial != _defaultSpriteMaterial)
                sr.sharedMaterial = _defaultSpriteMaterial;
        }

        private static Color MoveColorTowards(Color c, Color t, float maxDelta) => new Color(
            Mathf.MoveTowards(c.r, t.r, maxDelta), Mathf.MoveTowards(c.g, t.g, maxDelta),
            Mathf.MoveTowards(c.b, t.b, maxDelta), Mathf.MoveTowards(c.a, t.a, maxDelta));
    }
}
