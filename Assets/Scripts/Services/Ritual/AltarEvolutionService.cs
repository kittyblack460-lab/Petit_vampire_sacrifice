using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Pilote l'evolution visuelle en 4 paliers de l'Autel Cramoisi vers les 10T Sang :
    /// 0 = Pierre froide, 1 = Bougies allumees, 2 = Fissures incandescentes, 3 = Halo d'eclipse.
    /// Zero allocation par frame dans Tick.
    /// </summary>
    internal sealed class AltarEvolutionService
    {
        private const int CandleCount = 8;
        private const int CandleFrameCount = 3;
        private const int CandleFrameCountV2 = 4;
        private const float CandleRadiusBase = 2.95f;
        private const float CandleFps = 6.5f;
        private const float EclipseOuterDegPerSec = -10f;
        private const float EclipseInnerDegPerSec = 16f;
        private const float EclipseCrownScaleMult = 1.04f;

        private const float Tier1Threshold = 0.25f;
        private const float Tier2Threshold = 0.55f;
        private const float Tier3Threshold = 0.82f;

        private const int SortingOrderFissures = -9977;
        private const int SortingOrderEclipseHalo = -9977;
        private const int SortingOrderEclipseInner = -9976;
        private const int SortingOrderCandleGlow = -9977;
        private const int SortingOrderCandles = -9973;

        private static readonly Color ColdGlowTint = new Color(0.54f, 0.58f, 0.72f, 0.28f);
        private static readonly Color WarmGlowTint = new Color(1.00f, 0.80f, 0.68f, 0.70f);
        private static readonly Color EmberGlowTint = new Color(1.00f, 0.66f, 0.42f, 0.88f);
        private static readonly Color EclipseGlowTint = new Color(0.86f, 0.36f, 0.98f, 0.96f);
        private static readonly Color FlashIvory = new Color(1.00f, 0.96f, 0.84f, 1.00f);

        private static readonly Color CandleGlowSpriteColor = new Color(1.00f, 0.52f, 0.22f, 1.00f);
        private static readonly Color CandleHaloAmber = new Color(1.00f, 0.66f, 0.28f, 1.00f);
        private static readonly Color CandleHaloCrimson = new Color(0.96f, 0.28f, 0.38f, 1.00f);
        private static readonly Color CandleHaloEclipse = new Color(0.78f, 0.30f, 0.96f, 1.00f);

        private static readonly Color FissureDeep = new Color(0.95f, 0.28f, 0.34f, 1.00f);
        private static readonly Color FissureMolten = new Color(1.00f, 0.86f, 0.52f, 1.00f);
        private static readonly Color FissureEclipse = new Color(0.86f, 0.42f, 1.00f, 1.00f);

        private static readonly Color EclipseGoldCrimson = new Color(1.00f, 0.86f, 0.68f, 1.00f);
        private static readonly Color EclipseInnerRoseGold = new Color(1.00f, 0.90f, 0.76f, 1.00f);
        private static readonly Color EclipsePurple = new Color(0.86f, 0.54f, 1.00f, 1.00f);

        private readonly Sprite[] _candleFrames = new Sprite[CandleFrameCountV2];
        private readonly SpriteRenderer[] _candleRenderers = new SpriteRenderer[CandleCount];
        private readonly SpriteRenderer[] _candleGlowRenderers = new SpriteRenderer[CandleCount];
        private readonly float[] _candlePhases = new float[CandleCount];
        private readonly int[] _candleLastFrame = new int[CandleCount];

        private Transform _altarRoot;
        private SpriteRenderer _altarBaseSr, _altarGlowSr, _fissuresSr, _eclipseHaloSr, _eclipseInnerSr;
        private GameObject _candlesRoot;
        private Sprite _coldStoneSprite, _warmStoneSprite, _fissuresSprite, _eclipseHaloSprite, _eclipseInnerSprite, _candleGlowSprite;
        private float _altarScale = 1f, _animTime, _eclipseAngle, _eclipseInnerAngle, _transitionFlash, _emberTimer, _duelBlend;
        private int _emberStep;
        private bool _designShown;
        private int _candleFrameTotal = CandleFrameCount;
        // Halos blancs de la map v2 : la couleur peinte dans les halos actuels passe dans la teinte
        private Color _altarGlowBase = Color.white, _candleGlowBase = Color.white;

        public int CurrentTier { get; private set; }

        public void Bind(Transform altarRoot, SpriteRenderer altarBaseSr, SpriteRenderer altarGlowSr, float altarScale, float initialProgress01, bool initialMorganaDuel)
        {
            CleanupChildren();
            _altarRoot = altarRoot;
            _altarBaseSr = altarBaseSr;
            _altarGlowSr = altarGlowSr;
            _altarGlowBase = altarGlowSr != null ? altarGlowSr.color : Color.white;
            _altarScale = Mathf.Max(0.25f, altarScale);

            CacheSprites();
            if (_altarRoot != null) BuildEvolutionChildren();
            ResetForRun(initialProgress01, initialMorganaDuel);
        }

        public void ResetForRun(float initialProgress01, bool morganaDuelActive)
        {
            float clampedProgress = Mathf.Clamp01(initialProgress01);
            CurrentTier = ComputeTier(clampedProgress, morganaDuelActive);
            _transitionFlash = 0f;
            _emberTimer = 0.45f;
            _eclipseAngle = 0f;
            _eclipseInnerAngle = 0f;
            _duelBlend = morganaDuelActive ? 1f : 0f;
            _emberStep = 0;

            ApplyTierVisibility();
            ApplyVisualFrame(clampedProgress, morganaDuelActive);
            ApplyCharacterDesign();
        }

        public bool Tick(float dt, float bloodGoalProgress01, bool morganaDuelActive, CampusAtmosphereController fx, out int newTier)
        {
            if (_altarRoot == null)
            {
                newTier = CurrentTier;
                return false;
            }

            float safeDt = Mathf.Max(0f, dt);
            float progress = Mathf.Clamp01(bloodGoalProgress01);

            _animTime += safeDt;
            if (_transitionFlash > 0f)
                _transitionFlash = Mathf.Max(0f, _transitionFlash - safeDt * 1.45f);

            _duelBlend = Mathf.MoveTowards(_duelBlend, morganaDuelActive ? 1f : 0f, safeDt * 1.8f);

            int targetTier = ComputeTier(progress, morganaDuelActive);
            bool tierIncreased = false;
            if (targetTier != CurrentTier)
            {
                int prevTier = CurrentTier;
                CurrentTier = targetTier;
                ApplyTierVisibility();

                if (targetTier > prevTier)
                {
                    tierIncreased = true;
                    _transitionFlash = 1f;
                    EmitTierUpFeedback(fx, targetTier, morganaDuelActive);
                }
            }

            if (CurrentTier >= 3)
            {
                _eclipseAngle += EclipseOuterDegPerSec * safeDt;
                if (_eclipseAngle <= -360f) _eclipseAngle += 360f;

                _eclipseInnerAngle += EclipseInnerDegPerSec * safeDt;
                if (_eclipseInnerAngle >= 360f) _eclipseInnerAngle -= 360f;
            }

            ApplyVisualFrame(progress, morganaDuelActive);
            ApplyCharacterDesign();

            if (CurrentTier >= 2 && fx != null && safeDt > 0f)
                TickFissureEmbers(safeDt, progress, morganaDuelActive, fx);

            newTier = CurrentTier;
            return tierIncreased;
        }

        public static string GetTierLocalizedToast(int tier)
        {
            switch (tier)
            {
                case 1:
                    return CrimsonLoc.Pick6(
                        "Les bougies de l'Autel s'embrasent...",
                        "The Altar candles ignite...",
                        "Las velas del Altar se encienden...",
                        "Die Altarkerzen entflammen...",
                        "Le candele dell'Altare si accendono...",
                        "As velas do Altar se acendem...");
                case 2:
                    return CrimsonLoc.Pick6(
                        "Des fissures incandescentes dechirent l'Autel !",
                        "Incandescent fissures tear across the Altar!",
                        "Fisuras incandescentes desgarran el Altar!",
                        "Gluhende Risse durchziehen den Altar!",
                        "Fessure incandescenti squarciano l'Altare!",
                        "Fissuras incandescentes rasgam o Altar!");
                case 3:
                    return CrimsonLoc.Pick6(
                        "Le Halo d'Eclipse couronne l'Autel Cramoisi !",
                        "The Eclipse Halo crowns the Crimson Altar!",
                        "El Halo de Eclipse corona el Altar Carmesi!",
                        "Der Finsternis-Halo kront den Karmesin-Altar!",
                        "L'Alone d'Eclissi corona l'Altare Cremisi!",
                        "O Halo de Eclipse coroa o Altar Carmesim!");
                default:
                    return string.Empty;
            }
        }

        private static int ComputeTier(float progress01, bool morganaDuel)
        {
            if (morganaDuel || progress01 >= Tier3Threshold) return 3;
            if (progress01 >= Tier2Threshold) return 2;
            if (progress01 >= Tier1Threshold) return 1;
            return 0;
        }

        private void CacheSprites()
        {
            _coldStoneSprite = EnvArtV2.Fit("autel_socle", 0, EnvAltarEvolutionSprites.GetAltarColdStoneBaseSprite());
            _warmStoneSprite = EnvArtV2.Fit("autel_socle", 1, EnvironmentSpriteAtlas.GetAltarBaseSprite());
            _fissuresSprite = EnvArtV2.Fit("autel_fissures", 0, EnvAltarEvolutionSprites.GetAltarFissuresOverlaySprite());
            _eclipseHaloSprite = EnvArtV2.Fit("autel_couronne", 0, EnvAltarEvolutionSprites.GetAltarEclipseHaloSprite());
            _eclipseInnerSprite = EnvArtV2.Fit("autel_couronne_int", 0, EnvAltarEvolutionSprites.GetAltarInnerCrownSprite());
            Sprite paintedGlow = VfxSpriteAtlas.GetSoftGlowSprite("altar_candle_glow", CandleGlowSpriteColor, 64);
            _candleGlowSprite = EnvArtV2.Fit("halo_rond", 0, paintedGlow);
            _candleGlowBase = _candleGlowSprite != paintedGlow ? CandleGlowSpriteColor : Color.white;

            _candleFrameTotal = EnvArtV2.WorldActive && EnvArtV2.Has("autel_bougie") ? CandleFrameCountV2 : CandleFrameCount;
            for (int i = 0; i < _candleFrameTotal; i++)
                _candleFrames[i] = EnvArtV2.Fit("autel_bougie", i, EnvAltarEvolutionSprites.GetAltarCandleSprite(i % CandleFrameCount));
        }

        private void CleanupChildren()
        {
            if (_candlesRoot != null) Object.Destroy(_candlesRoot);
            if (_fissuresSr != null) Object.Destroy(_fissuresSr.gameObject);
            if (_eclipseHaloSr != null) Object.Destroy(_eclipseHaloSr.gameObject);
            if (_eclipseInnerSr != null) Object.Destroy(_eclipseInnerSr.gameObject);

            _candlesRoot = null;
            _fissuresSr = null;
            _eclipseHaloSr = null;
            _eclipseInnerSr = null;
            for (int i = 0; i < CandleCount; i++)
            {
                _candleRenderers[i] = null;
                _candleGlowRenderers[i] = null;
                _candleLastFrame[i] = -1;
            }
        }

        private void BuildEvolutionChildren()
        {
            _candlesRoot = new GameObject("AltarCandles");
            _candlesRoot.transform.SetParent(_altarRoot, false);
            _candlesRoot.transform.localPosition = Vector3.zero;

            float radius = CandleRadiusBase * _altarScale;
            float glowScale = 1.32f * _altarScale;
            float glowOffsetY = 0.68f * _altarScale;

            for (int i = 0; i < CandleCount; i++)
            {
                float angle = i * (Mathf.PI * 0.25f) + (Mathf.PI * 0.125f);
                float px = Mathf.Cos(angle) * radius;
                float py = Mathf.Sin(angle) * radius;

                GameObject candleGo = new GameObject("AltarCandle_" + i);
                candleGo.transform.SetParent(_candlesRoot.transform, false);
                candleGo.transform.localPosition = new Vector3(px, py, 0f);
                candleGo.transform.localScale = Vector3.one * _altarScale;
                SpriteRenderer candleSr = candleGo.AddComponent<SpriteRenderer>();
                candleSr.sprite = _candleFrames[i % _candleFrameTotal];
                candleSr.sortingOrder = SortingOrderCandles;

                GameObject glowGo = new GameObject("AltarCandleGlow_" + i);
                glowGo.transform.SetParent(_candlesRoot.transform, false);
                glowGo.transform.localPosition = new Vector3(px, py + glowOffsetY, 0f);
                glowGo.transform.localScale = Vector3.one * glowScale;
                SpriteRenderer glowSr = glowGo.AddComponent<SpriteRenderer>();
                glowSr.sprite = _candleGlowSprite;
                glowSr.sortingOrder = SortingOrderCandleGlow;
                CrimsonHdrMaterials.ApplyGlow(glowSr);

                _candleRenderers[i] = candleSr;
                _candleGlowRenderers[i] = glowSr;
                _candlePhases[i] = i * 0.41f;
                _candleLastFrame[i] = i % _candleFrameTotal;
            }

            GameObject fissuresGo = new GameObject("AltarFissures");
            fissuresGo.transform.SetParent(_altarRoot, false);
            fissuresGo.transform.localPosition = Vector3.zero;
            fissuresGo.transform.localScale = Vector3.one * _altarScale;
            _fissuresSr = fissuresGo.AddComponent<SpriteRenderer>();
            _fissuresSr.sprite = _fissuresSprite;
            _fissuresSr.sortingOrder = SortingOrderFissures;
            CrimsonHdrMaterials.ApplyGlow(_fissuresSr);

            float crownScale = _altarScale * EclipseCrownScaleMult;

            GameObject eclipseGo = new GameObject("AltarEclipseHalo");
            eclipseGo.transform.SetParent(_altarRoot, false);
            eclipseGo.transform.localPosition = Vector3.zero;
            eclipseGo.transform.localScale = Vector3.one * crownScale;
            _eclipseHaloSr = eclipseGo.AddComponent<SpriteRenderer>();
            _eclipseHaloSr.sprite = _eclipseHaloSprite;
            _eclipseHaloSr.sortingOrder = SortingOrderEclipseHalo;
            CrimsonHdrMaterials.ApplyMagicPulse(_eclipseHaloSr);

            GameObject eclipseInnerGo = new GameObject("AltarEclipseInnerCrown");
            eclipseInnerGo.transform.SetParent(_altarRoot, false);
            eclipseInnerGo.transform.localPosition = Vector3.zero;
            eclipseInnerGo.transform.localScale = Vector3.one * crownScale;
            _eclipseInnerSr = eclipseInnerGo.AddComponent<SpriteRenderer>();
            _eclipseInnerSr.sprite = _eclipseInnerSprite;
            _eclipseInnerSr.sortingOrder = SortingOrderEclipseInner;
            CrimsonHdrMaterials.ApplyGlow(_eclipseInnerSr);
        }

        private void ApplyTierVisibility()
        {
            if (_altarBaseSr != null)
            {
                Sprite targetBase = CurrentTier == 0 && _coldStoneSprite != null ? _coldStoneSprite : _warmStoneSprite;
                if (targetBase != null && _altarBaseSr.sprite != targetBase)
                    _altarBaseSr.sprite = targetBase;
            }

            if (_candlesRoot != null) _candlesRoot.SetActive(CurrentTier >= 1);
            if (_fissuresSr != null) _fissuresSr.enabled = CurrentTier >= 2 && _fissuresSprite != null;
            if (_eclipseHaloSr != null) _eclipseHaloSr.enabled = CurrentTier >= 3 && _eclipseHaloSprite != null;
            if (_eclipseInnerSr != null) _eclipseInnerSr.enabled = CurrentTier >= 3 && _eclipseInnerSprite != null;
        }

        /// <summary>Map v2 avec son socle Blender : il s'affiche avec tous les designs, bougies comprises.</summary>
        public static bool UsesV2Base => EnvArtV2.WorldActive && EnvArtV2.Has("autel_socle");

        /// <summary>Halos au sol des bougies, que la couche de lumiere v2 peut remplacer.</summary>
        internal SpriteRenderer[] CandleGlows => _candleGlowRenderers;

        // Design de test : cercle anime a la place de la pierre, bougies deja dessinees dedans
        private void ApplyCharacterDesign()
        {
            Sprite circle = UsesV2Base ? null : CharacterDesignArt.GetCircle(CharacterDesignArt.Mode, Mathf.FloorToInt(_animTime / 0.12f));
            if (circle != null && _altarBaseSr != null)
            {
                _altarBaseSr.sprite = circle;
                if (_candlesRoot != null) _candlesRoot.SetActive(false);
                _designShown = true;
            }
            else if (_designShown)
            {
                _designShown = false;
                ApplyTierVisibility();
            }
        }

        private void ApplyVisualFrame(float progress01, bool morganaDuelActive)
        {
            float flash = _transitionFlash * _transitionFlash;
            float fissureRamp = CurrentTier >= 3
                ? 1f
                : Mathf.Clamp01((progress01 - Tier2Threshold) / (Tier3Threshold - Tier2Threshold));

            UpdateBaseGlow(fissureRamp, flash);
            if (CurrentTier >= 1) UpdateCandles(flash);
            if (CurrentTier >= 2 && _fissuresSr != null && _fissuresSr.enabled) UpdateFissures(fissureRamp, flash);
            if (CurrentTier >= 3) UpdateEclipseHalo(flash, morganaDuelActive);
        }

        private void UpdateBaseGlow(float fissureRamp, float flash)
        {
            if (_altarGlowSr == null) return;

            float wave = Mathf.Sin(_animTime * 2.4f) * 0.06f;
            Color tint;
            switch (CurrentTier)
            {
                case 0:
                    tint = ColdGlowTint;
                    tint.a = Mathf.Clamp01(ColdGlowTint.a + wave * 0.35f);
                    break;
                case 1:
                    tint = WarmGlowTint;
                    tint.a = Mathf.Clamp01(WarmGlowTint.a + wave);
                    break;
                case 2:
                    tint = Color.Lerp(WarmGlowTint, EmberGlowTint, 0.35f + fissureRamp * 0.65f);
                    tint.a = Mathf.Clamp01(Mathf.Lerp(0.76f, 0.94f, fissureRamp) + wave);
                    break;
                default:
                    tint = Color.Lerp(EmberGlowTint, EclipseGlowTint, _duelBlend);
                    tint.a = Mathf.Clamp01(0.92f + wave);
                    break;
            }

            if (flash > 0.005f)
            {
                tint = Color.Lerp(tint, FlashIvory, flash * 0.65f);
                tint.a = Mathf.Clamp01(Mathf.Max(tint.a, 0.85f + flash * 0.15f));
            }
            _altarGlowSr.color = tint * _altarGlowBase;
        }

        private void UpdateCandles(float flash)
        {
            float tierBoost = CurrentTier >= 3 ? 1.15f : (CurrentTier == 2 ? 1.07f : 1.0f);
            float baseGlowScale = 1.32f * _altarScale * tierBoost;

            for (int i = 0; i < CandleCount; i++)
            {
                SpriteRenderer candleSr = _candleRenderers[i];
                if (candleSr != null)
                {
                    int frameIdx = Mathf.FloorToInt(_animTime * CandleFps + _candlePhases[i] * _candleFrameTotal) % _candleFrameTotal;
                    if (frameIdx < 0) frameIdx += _candleFrameTotal;
                    if (frameIdx != _candleLastFrame[i])
                    {
                        _candleLastFrame[i] = frameIdx;
                        Sprite sp = _candleFrames[frameIdx];
                        if (sp != null) candleSr.sprite = sp;
                    }
                }

                SpriteRenderer glowSr = _candleGlowRenderers[i];
                if (glowSr != null)
                {
                    float phase = _candlePhases[i] * 6.2831853f;
                    float flicker = Mathf.Sin(_animTime * 7.2f + phase) * 0.6f
                                  + Mathf.Sin(_animTime * 13.4f + phase * 1.37f) * 0.4f;
                    Color col = Color.Lerp(CandleHaloAmber, CandleHaloCrimson, 0.35f + 0.35f * Mathf.Sin(_animTime * 3.1f + phase));
                    if (_duelBlend > 0.01f) col = Color.Lerp(col, CandleHaloEclipse, _duelBlend * 0.55f);
                    if (flash > 0.005f) col = Color.Lerp(col, FlashIvory, flash * 0.50f);

                    col.a = Mathf.Clamp01((0.52f + CurrentTier * 0.07f) + flicker * 0.11f + flash * 0.25f);
                    glowSr.color = col * _candleGlowBase;

                    float scale = baseGlowScale * (1f + flicker * 0.08f + flash * 0.16f);
                    glowSr.transform.localScale = new Vector3(scale, scale, 1f);
                }
            }
        }

        private void UpdateFissures(float fissureRamp, float flash)
        {
            // Organic dual-harmonic volcanic breathing
            float freq = Mathf.Lerp(1.95f, 3.45f, fissureRamp);
            float pulse01 = Mathf.Clamp01(0.50f
                + 0.34f * Mathf.Sin(_animTime * freq)
                + 0.16f * Mathf.Sin(_animTime * (freq * 1.73f) + 0.85f));
            float intensity = Mathf.Lerp(0.48f, 1.00f, fissureRamp);

            Color col = Color.Lerp(FissureDeep, FissureMolten, pulse01 * (0.45f + fissureRamp * 0.55f));
            if (_duelBlend > 0.01f) col = Color.Lerp(col, FissureEclipse, _duelBlend * 0.65f);
            if (flash > 0.005f) col = Color.Lerp(col, FlashIvory, flash * 0.60f);

            col.a = Mathf.Clamp01(intensity * Mathf.Lerp(0.52f, 0.96f, pulse01) + flash * 0.30f);
            _fissuresSr.color = col;

            float fissureScale = _altarScale * (1.00f + (pulse01 - 0.5f) * 0.016f + flash * 0.024f);
            _fissuresSr.transform.localScale = new Vector3(fissureScale, fissureScale, 1f);
        }

        private void UpdateEclipseHalo(float flash, bool morganaDuelActive)
        {
            float freq = morganaDuelActive ? 2.65f : 1.80f;
            float baseCrownScale = _altarScale * EclipseCrownScaleMult;

            if (_eclipseHaloSr != null && _eclipseHaloSr.enabled)
            {
                float breathOuter = Mathf.Sin(_animTime * freq);
                float outerScale = baseCrownScale * (1.00f + breathOuter * 0.026f + flash * 0.07f);

                Transform tr = _eclipseHaloSr.transform;
                tr.localScale = new Vector3(outerScale, outerScale, 1f);
                tr.localRotation = Quaternion.Euler(0f, 0f, _eclipseAngle);

                Color col = Color.Lerp(EclipseGoldCrimson, EclipsePurple, _duelBlend);
                if (flash > 0.005f) col = Color.Lerp(col, FlashIvory, flash * 0.55f);
                col.a = Mathf.Clamp01(0.80f + breathOuter * 0.12f + flash * 0.20f);
                _eclipseHaloSr.color = col;
            }

            if (_eclipseInnerSr != null && _eclipseInnerSr.enabled)
            {
                float breathInner = Mathf.Sin(_animTime * freq + 1.15f);
                float innerScale = baseCrownScale * (1.00f + breathInner * 0.022f + flash * 0.06f);

                Transform tr = _eclipseInnerSr.transform;
                tr.localScale = new Vector3(innerScale, innerScale, 1f);
                tr.localRotation = Quaternion.Euler(0f, 0f, _eclipseInnerAngle);

                Color col = Color.Lerp(EclipseInnerRoseGold, EclipsePurple, _duelBlend * 0.80f);
                if (flash > 0.005f) col = Color.Lerp(col, FlashIvory, flash * 0.60f);
                col.a = Mathf.Clamp01(0.76f + breathInner * 0.14f + flash * 0.22f);
                _eclipseInnerSr.color = col;
            }
        }

        private void TickFissureEmbers(float dt, float progress01, bool morganaDuelActive, CampusAtmosphereController fx)
        {
            if (!CrimsonVfxSettings.DecorativeFxEnabled) return;

            _emberTimer -= dt;
            if (_emberTimer > 0f) return;

            float ramp = CurrentTier >= 3 ? 1f : Mathf.Clamp01((progress01 - Tier2Threshold) / (Tier3Threshold - Tier2Threshold));
            float interval = CurrentTier >= 3 ? (morganaDuelActive ? 0.30f : 0.40f) : Mathf.Lerp(0.82f, 0.44f, ramp);
            if (CrimsonVfxSettings.VfxLevel == CrimsonVfxSettings.LevelLow) interval *= 1.85f;

            _emberTimer = interval * Random.Range(0.78f, 1.22f);
            _emberStep++;

            // Visit the exact 8 fissure cracks (angle = k * PI/4 + PI/8) in a star sequence
            int fissureIdx = (_emberStep * 3) & 7;
            float baseAngle = fissureIdx * (Mathf.PI * 0.25f) + (Mathf.PI * 0.125f);
            float jitterAngle = baseAngle + Random.Range(-0.065f, 0.065f);
            float rad = Random.Range(1.05f, 3.12f) * _altarScale;

            Vector2 center = _altarRoot.position;
            Vector2 fissurePos = center + new Vector2(Mathf.Cos(jitterAngle) * rad, Mathf.Sin(jitterAngle) * rad);
            fx.SpawnCharmSparkle(fissurePos);

            // Periodic rising molten/eclipse ember wisp escaping from the outer crack tip toward the altar crest
            if ((_emberStep & 3) == 0 && CrimsonVfxSettings.VfxLevel > CrimsonVfxSettings.LevelLow)
            {
                Color emberTint = morganaDuelActive ? FissureEclipse : (CurrentTier >= 3 ? EclipseGoldCrimson : FissureMolten);
                Vector2 riseTarget = fissurePos + new Vector2(Random.Range(-0.35f, 0.35f), Random.Range(1.15f, 1.85f) * _altarScale);
                fx.SpawnSoulWisp(fissurePos, riseTarget, emberTint);
            }
        }

        private void EmitTierUpFeedback(CampusAtmosphereController fx, int tier, bool morganaDuelActive)
        {
            if (fx == null || _altarRoot == null || !CrimsonVfxSettings.DecorativeFxEnabled) return;

            Vector2 center = _altarRoot.position;
            float radius = CandleRadiusBase * _altarScale;
            Color wispTint = tier >= 3
                ? (morganaDuelActive ? EclipsePurple : EclipseGoldCrimson)
                : (tier == 2 ? FissureMolten : CandleHaloAmber);

            int wispCount = tier >= 3 ? 6 : 4;
            for (int i = 0; i < wispCount; i++)
            {
                float angle = (i / (float)wispCount) * Mathf.PI * 2f + 0.39f;
                Vector2 startPos = center + new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius);
                fx.SpawnSoulWisp(startPos, center + Vector2.up * 0.2f, wispTint);
            }
        }
    }
}
