using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Architecture Sacree Octogonale Vivante autour de l'Autel Cramoisi :
    /// - 8 Noeuds Satellites geometriques fixes (4 cardinaux a r=6.15u, 4 diagonaux externes a r=7.85u)
    ///   dotee chacun d'un anneau externe et d'une geometrie interne contre-rotative.
    /// - 8 Lignes Ley lumineuses reliant le bord du dais (r=3.6u) aux noeuds actifs + impulsions
    ///   d'energie glissant vers l'Autel.
    /// - Couronne de 24 grappes de petales noirs organiques autour des marches et du pied des noeuds.
    /// - Reaction temps reel a la charge du sacrifice et aux surges d'impact. Zero-GC dans Tick.
    /// </summary>
    internal sealed class AltarGroundMemoryService
    {
        public const int MaxGroundMarks = 64;

        private const int NodeCount = 8;
        private const int CardinalCount = 4;
        private const int MaxPetals = 24;
        private const int DaisPetalCount = 12;

        private const float DaisEdgeRadius = 3.60f;
        private const float CardinalRadius = 6.15f;
        private const float DiagonalRadius = 7.85f;
        private const float LeySpriteNativeLength = 4.0f; // 96px / 24ppu
        private const float FadeDuration = 0.55f;

        private const int SortingOrderPetal = -9976;
        private const int SortingOrderLeyLine = -9975;
        private const int SortingOrderNodeOuter = -9974;
        private const int SortingOrderNodeInner = -9973;
        private const int SortingOrderLeyPulse = -9972;

        // Activation order: N, S, E, W (cardinals) then NE, SW, NW, SE (diagonals) for constant symmetry
        private static readonly float[] NodeAnglesDeg = { 90f, 270f, 0f, 180f, 45f, 225f, 135f, 315f };
        private static readonly int[] NodeOctagonSlots = { 2, 6, 0, 4, 1, 5, 3, 7 };

        // Base counter-rotation speeds per tier (deg/s)
        private static readonly float[] OuterSpeedByTier = { 14f, 18f, 22f };
        private static readonly float[] InnerSpeedByTier = { -20f, -26f, -32f };
        private static readonly float[] BaseScaleByTier = { 0.94f, 1.06f, 1.18f };

        // Color palettes per node tier + incandescent gold surge target
        private static readonly Color Tier0Base = new Color(1.00f, 0.72f, 0.78f, 1.00f);
        private static readonly Color Tier0Peak = new Color(1.00f, 0.90f, 0.66f, 1.00f);
        private static readonly Color Tier1Base = new Color(1.00f, 0.78f, 0.44f, 1.00f);
        private static readonly Color Tier1Peak = new Color(1.00f, 0.96f, 0.68f, 1.00f);
        private static readonly Color Tier2Base = new Color(0.90f, 0.54f, 1.00f, 1.00f);
        private static readonly Color Tier2Peak = new Color(1.00f, 0.86f, 0.52f, 1.00f);
        private static readonly Color IncandescentGold = new Color(1.00f, 0.95f, 0.66f, 1.00f);
        private static readonly Color SurgeIvory = new Color(1.00f, 0.98f, 0.90f, 1.00f);
        private static readonly Color PetalTint = new Color(1.00f, 0.94f, 0.96f, 1.00f);

        private struct SatelliteNode
        {
            public bool Active;
            public int Tier; // 0 = Runic, 1 = Major Seal, 2 = Eclipse Seal
            public int OctagonSlot;
            public float AngleDeg;
            public float Radius;
            public Vector2 Dir;
            public Vector2 Position;
            public float OuterAngleDeg;
            public float InnerAngleDeg;
            public float PulsePhase;
            public float FadeTimer;
            public bool FadeDone;
            public SpriteRenderer OuterSr;
            public SpriteRenderer InnerSr;
            public SpriteRenderer LeyLineSr;
            public SpriteRenderer LeyPulseSr;
        }

        private struct PetalSlot
        {
            public bool Active;
            public float BaseAngleDeg;
            public float BaseScale;
            public float BaseAlpha;
            public float Phase;
            public float FadeTimer;
            public bool FadeDone;
            public SpriteRenderer Sr;
        }

        private readonly SatelliteNode[] _nodes = new SatelliteNode[NodeCount];
        private readonly PetalSlot[] _petals = new PetalSlot[MaxPetals];

        private GameObject _container;
        private Material _defaultSpriteMat;
        private Vector2 _altarPos;
        private bool _hasAltarPos;

        private int _minorProgress;
        private int _majorProgress;
        private int _eclipseProgress;

        private float _time;
        private float _internalSurge01;
        private float _internalSurgeDecayRate = 0.8f;
        private float _surgeWaveTimer;
        private bool _surgeWaveActive;
        private bool _containerVisible = true;

        public void Initialize(Transform worldRoot)
        {
            if (_container != null)
            {
                Object.Destroy(_container);
                _container = null;
            }

            for (int i = 0; i < NodeCount; i++)
                _nodes[i] = default;
            for (int i = 0; i < MaxPetals; i++)
                _petals[i] = default;

            _minorProgress = 0;
            _majorProgress = 0;
            _eclipseProgress = 0;
            _time = 0f;
            _internalSurge01 = 0f;
            _surgeWaveTimer = 0f;
            _surgeWaveActive = false;
            _hasAltarPos = false;
            _defaultSpriteMat = null;

            if (worldRoot == null) return;

            _container = new GameObject("AltarGroundMemory");
            _container.transform.SetParent(worldRoot, false);
            _container.transform.localPosition = Vector3.zero;
            _containerVisible = CrimsonVfxSettings.VfxLevel > CrimsonVfxSettings.LevelOff;
            _container.SetActive(_containerVisible);
        }

        public void RecordSacrifice(Vector2 altarPos, SacrificeImpactProfile impact)
        {
            if (_container == null) return;

            _altarPos = altarPos;
            _hasAltarPos = true;

            _minorProgress = Mathf.Min(MaxGroundMarks, _minorProgress + impact.GroundPetalCount + impact.GroundRuneCount);
            _majorProgress = Mathf.Min(12, _majorProgress + impact.GroundMajorSealCount);
            _eclipseProgress = Mathf.Min(6, _eclipseProgress + impact.GroundEclipseGlyphCount);

            SyncSacredOctagon(false);
            TriggerSacrificeSurge(impact.Tier);
        }

        public void RebuildFromSave(Vector2 altarPos, int minorMarks, int majorSeals, int eclipseGlyphs)
        {
            Clear();
            if (_container == null) return;

            _altarPos = altarPos;
            _hasAltarPos = true;

            _minorProgress = Mathf.Clamp(minorMarks, 0, MaxGroundMarks);
            _majorProgress = Mathf.Clamp(majorSeals, 0, 12);
            _eclipseProgress = Mathf.Clamp(eclipseGlyphs, 0, 6);

            SyncSacredOctagon(true);
        }

        public void TriggerSacrificeSurge(SacrificeImpactTier tier)
        {
            float strength;
            float duration;
            switch (tier)
            {
                case SacrificeImpactTier.Cataclysm30:
                    strength = 1.00f;
                    duration = 1.80f;
                    break;
                case SacrificeImpactTier.Major20:
                    strength = 0.94f;
                    duration = 1.52f;
                    break;
                case SacrificeImpactTier.Grand10:
                    strength = 0.78f;
                    duration = 1.30f;
                    break;
                default:
                    strength = 0.56f;
                    duration = 1.10f;
                    break;
            }

            _internalSurge01 = Mathf.Max(_internalSurge01, strength);
            _internalSurgeDecayRate = 1f / duration;
            _surgeWaveTimer = 0f;
            _surgeWaveActive = true;
        }

        public void Tick(float dt)
        {
            Tick(dt, 0f, 0f);
        }

        public void Tick(float dt, float chargeProgress01, float climaxSurge01 = 0f)
        {
            if (_container == null) return;

            int vfxLevel = CrimsonVfxSettings.VfxLevel;
            bool shouldShow = vfxLevel > CrimsonVfxSettings.LevelOff;
            if (shouldShow != _containerVisible)
            {
                _containerVisible = shouldShow;
                _container.SetActive(shouldShow);
            }
            if (!shouldShow) return;

            float safeDt = Mathf.Max(0f, dt);
            _time += safeDt;

            if (_internalSurge01 > 0f)
                _internalSurge01 = Mathf.Max(0f, _internalSurge01 - safeDt * _internalSurgeDecayRate);

            if (_surgeWaveActive)
            {
                _surgeWaveTimer += safeDt;
                if (_surgeWaveTimer > 1.85f)
                    _surgeWaveActive = false;
            }

            float charge01 = Mathf.Clamp01(chargeProgress01);
            float surge01 = Mathf.Clamp01(Mathf.Max(climaxSurge01, _internalSurge01));
            float energy01 = Mathf.Clamp01(Mathf.Max(charge01, surge01));
            float rotMult = 1f + energy01 * 2.5f; // Up to x3.5 rotation speed
            float pulseScale = vfxLevel == CrimsonVfxSettings.LevelLow ? 0.55f : 1.0f;

            TickSatelliteNodes(safeDt, charge01, surge01, energy01, rotMult, pulseScale);
            TickPetals(safeDt, pulseScale);
        }

        public void Clear()
        {
            for (int i = 0; i < NodeCount; i++)
            {
                _nodes[i].Active = false;
                _nodes[i].Tier = 0;
                _nodes[i].FadeTimer = 0f;
                _nodes[i].FadeDone = false;
                SetRendererActive(_nodes[i].OuterSr, false);
                SetRendererActive(_nodes[i].InnerSr, false);
                SetRendererActive(_nodes[i].LeyLineSr, false);
                SetRendererActive(_nodes[i].LeyPulseSr, false);
            }

            for (int i = 0; i < MaxPetals; i++)
            {
                _petals[i].Active = false;
                _petals[i].FadeTimer = 0f;
                _petals[i].FadeDone = false;
                SetRendererActive(_petals[i].Sr, false);
            }

            _minorProgress = 0;
            _majorProgress = 0;
            _eclipseProgress = 0;
            _time = 0f;
            _internalSurge01 = 0f;
            _surgeWaveTimer = 0f;
            _surgeWaveActive = false;
        }

        // =====================================================================
        // DETERMINISTIC SYMMETRIC OCTAGON PROGRESSION
        // =====================================================================
        private void SyncSacredOctagon(bool instantFade)
        {
            if (!_hasAltarPos) return;

            // 4 Cardinal nodes (indices 0..3): awaken from 5+ / 10+ sacrifices, promote through Tier 0 -> 1 -> 2
            int cardinalAwake = Mathf.Clamp(_minorProgress + _majorProgress * 4 + _eclipseProgress * 4, 0, CardinalCount);
            int cardinalTier1 = Mathf.Clamp(_majorProgress * 2 + _eclipseProgress * 4 + Mathf.Max(0, (_minorProgress - 6) / 4), 0, CardinalCount);
            int cardinalTier2 = Mathf.Clamp(_eclipseProgress * 2, 0, CardinalCount);

            for (int i = 0; i < CardinalCount; i++)
            {
                if (i >= cardinalAwake) continue;
                int targetTier = i < cardinalTier2 ? 2 : (i < cardinalTier1 ? 1 : 0);
                ActivateOrUpgradeNode(i, targetTier, instantFade);
            }

            // 4 Outer Diagonal nodes (indices 4..7): awaken on 20+ and 30+ sacrifices to complete the octagon
            int diagAwake = Mathf.Clamp(_majorProgress * 2 + _eclipseProgress * 4, 0, CardinalCount);
            int diagTier1 = Mathf.Clamp(_majorProgress * 2 + _eclipseProgress * 4, 0, CardinalCount);
            int diagTier2 = Mathf.Clamp(_eclipseProgress * 2, 0, CardinalCount);

            for (int d = 0; d < CardinalCount; d++)
            {
                if (d >= diagAwake) continue;
                int nodeIndex = CardinalCount + d;
                int targetTier = d < diagTier2 ? 2 : (d < diagTier1 ? 1 : 0);
                ActivateOrUpgradeNode(nodeIndex, targetTier, instantFade);
            }

            SyncPetals(instantFade);
        }

        private void ActivateOrUpgradeNode(int index, int targetTier, bool instantFade)
        {
            bool wasActive = _nodes[index].Active;
            int prevTier = _nodes[index].Tier;

            if (wasActive && prevTier >= targetTier)
                return;

            EnsureNodeRenderers(index);

            float angleDeg = NodeAnglesDeg[index];
            float angleRad = angleDeg * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad));
            float radius = index < CardinalCount ? CardinalRadius : DiagonalRadius;
            Vector2 nodePos = _altarPos + dir * radius;

            _nodes[index].Active = true;
            _nodes[index].Tier = targetTier;
            _nodes[index].OctagonSlot = NodeOctagonSlots[index];
            _nodes[index].AngleDeg = angleDeg;
            _nodes[index].Radius = radius;
            _nodes[index].Dir = dir;
            _nodes[index].Position = nodePos;

            if (!wasActive)
            {
                _nodes[index].OuterAngleDeg = angleDeg;
                _nodes[index].InnerAngleDeg = -angleDeg;
                _nodes[index].PulsePhase = (NodeOctagonSlots[index] * 0.125f) % 1f;
            }

            _nodes[index].FadeTimer = instantFade ? FadeDuration : 0f;
            _nodes[index].FadeDone = instantFade;

            Sprite outerSp = EnvArtV2.Fit("autel_noeud", targetTier, EnvAltarEvolutionSprites.GetSatelliteNodeOuterSprite(targetTier));
            Sprite innerSp = EnvArtV2.Fit("autel_noeud_int", targetTier, EnvAltarEvolutionSprites.GetSatelliteNodeInnerSprite(targetTier));
            Sprite leySp = EnvArtV2.Fit("autel_ligne", 0, EnvAltarEvolutionSprites.GetLeyLineSegmentSprite());
            Sprite pulseSp = EnvArtV2.Fit("autel_impulsion", 0, EnvAltarEvolutionSprites.GetLeyEnergyPulseSprite());

            float baseScale = BaseScaleByTier[targetTier];
            float initScale = instantFade ? baseScale : baseScale * 0.78f;

            // Outer ring
            SpriteRenderer outerSr = _nodes[index].OuterSr;
            if (outerSr != null)
            {
                outerSr.gameObject.SetActive(true);
                outerSr.enabled = true;
                outerSr.sprite = outerSp;
                outerSr.sortingOrder = SortingOrderNodeOuter;
                ApplyNodeMaterial(outerSr, targetTier, false);
                outerSr.transform.position = new Vector3(nodePos.x, nodePos.y, 0f);
                outerSr.transform.localScale = new Vector3(initScale, initScale, 1f);
                outerSr.transform.localRotation = Quaternion.Euler(0f, 0f, _nodes[index].OuterAngleDeg);
            }

            // Counter-rotating inner geometry
            SpriteRenderer innerSr = _nodes[index].InnerSr;
            if (innerSr != null)
            {
                innerSr.gameObject.SetActive(true);
                innerSr.enabled = true;
                innerSr.sprite = innerSp;
                innerSr.sortingOrder = SortingOrderNodeInner;
                ApplyNodeMaterial(innerSr, targetTier, true);
                innerSr.transform.position = new Vector3(nodePos.x, nodePos.y, 0f);
                innerSr.transform.localScale = new Vector3(initScale, initScale, 1f);
                innerSr.transform.localRotation = Quaternion.Euler(0f, 0f, _nodes[index].InnerAngleDeg);
            }

            // Ley line connecting dais rim (r=3.6f) to node at nodeRadius
            SpriteRenderer leySr = _nodes[index].LeyLineSr;
            if (leySr != null)
            {
                leySr.gameObject.SetActive(true);
                leySr.enabled = true;
                leySr.sprite = leySp;
                leySr.sortingOrder = SortingOrderLeyLine;
                ResetAndApplyMaterial(leySr, targetTier >= 2 ? 2 : 0);
                Vector2 daisAnchor = _altarPos + dir * DaisEdgeRadius;
                float leyScaleX = Mathf.Max(0.25f, (radius - DaisEdgeRadius) / LeySpriteNativeLength);
                float leyScaleY = 0.85f + targetTier * 0.14f;
                leySr.transform.position = new Vector3(daisAnchor.x, daisAnchor.y, 0f);
                leySr.transform.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
                leySr.transform.localScale = new Vector3(leyScaleX, leyScaleY, 1f);
            }

            // Ley energy pulse gliding from node toward dais
            SpriteRenderer pulseSr = _nodes[index].LeyPulseSr;
            if (pulseSr != null)
            {
                pulseSr.gameObject.SetActive(true);
                pulseSr.enabled = true;
                pulseSr.sprite = pulseSp;
                pulseSr.sortingOrder = SortingOrderLeyPulse;
                ResetAndApplyMaterial(pulseSr, 1);
                pulseSr.transform.localRotation = Quaternion.Euler(0f, 0f, angleDeg + 180f);
            }

            // Apply an immediate visual color so even before first Tick there is no white flash
            ApplySingleNodeVisual(index, 0f, 0f, 0f, instantFade ? 1f : 0f, 1f);
        }

        private void SyncPetals(bool instantFade)
        {
            int targetPetals = Mathf.Clamp(_minorProgress * 2 + _majorProgress * 3 + _eclipseProgress * 4, 0, MaxPetals);

            // First 12 petals: delicate crown hugging the octagonal dais steps (r ~ 4.35f)
            int daisTargets = Mathf.Min(targetPetals, DaisPetalCount);
            for (int i = 0; i < daisTargets; i++)
            {
                if (_petals[i].Active) continue;
                float angleDeg = i * 30f + 15f;
                float angleRad = angleDeg * Mathf.Deg2Rad;
                float rad = 4.25f + (i % 3) * 0.14f;
                Vector2 pos = _altarPos + new Vector2(Mathf.Cos(angleRad) * rad, Mathf.Sin(angleRad) * rad);
                ActivatePetalSlot(i, pos, false, angleDeg + 42f, 0.86f + (i % 3) * 0.11f, instantFade);
            }

            // Next 12 petals: nestled gracefully at the feet of active satellite nodes
            int footBudget = Mathf.Max(0, targetPetals - DaisPetalCount);
            for (int f = 0; f < footBudget; f++)
            {
                int slotIdx = DaisPetalCount + f;
                if (_petals[slotIdx].Active) continue;

                int nodeIdx = f % NodeCount;
                if (!_nodes[nodeIdx].Active) continue;

                int side = f < NodeCount ? 1 : -1;
                float nodeAngRad = _nodes[nodeIdx].AngleDeg * Mathf.Deg2Rad;
                float tangentRad = nodeAngRad + side * 0.92f;
                float footOffset = 1.08f + (f % 2) * 0.22f;
                Vector2 pos = _nodes[nodeIdx].Position + new Vector2(Mathf.Cos(tangentRad) * footOffset, Mathf.Sin(tangentRad) * footOffset);
                ActivatePetalSlot(slotIdx, pos, true, _nodes[nodeIdx].AngleDeg + side * 55f, 0.78f + (f % 3) * 0.10f, instantFade);
            }
        }

        private void ActivatePetalSlot(int slotIdx, Vector2 pos, bool isNodeFoot, float angleDeg, float scale, bool instantFade)
        {
            SpriteRenderer sr = EnsurePetalRenderer(slotIdx);
            if (sr == null) return;

            Sprite sp = EnvArtV2.Fit("autel_petale_noir", slotIdx % 3, EnvAltarEvolutionSprites.GetGroundMemorySprite(0, slotIdx % 3));
            if (sp == null) return;

            sr.gameObject.SetActive(true);
            sr.enabled = true;
            sr.sprite = sp;
            sr.sortingOrder = SortingOrderPetal;
            if (_defaultSpriteMat != null)
                sr.sharedMaterial = _defaultSpriteMat;

            Transform tr = sr.transform;
            tr.position = new Vector3(pos.x, pos.y, 0f);
            tr.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
            float startScale = instantFade ? scale : scale * 0.75f;
            tr.localScale = new Vector3(startScale, startScale, 1f);

            float baseAlpha = isNodeFoot ? 0.80f : 0.86f;
            Color c = PetalTint;
            c.a = instantFade ? baseAlpha : 0f;
            sr.color = c;

            _petals[slotIdx].Active = true;
            _petals[slotIdx].BaseAngleDeg = angleDeg;
            _petals[slotIdx].BaseScale = scale;
            _petals[slotIdx].BaseAlpha = baseAlpha;
            _petals[slotIdx].Phase = slotIdx * 0.67f;
            _petals[slotIdx].FadeTimer = instantFade ? FadeDuration : 0f;
            _petals[slotIdx].FadeDone = instantFade;
        }

        // =====================================================================
        // ZERO-GC CONTINUOUS ANIMATION TICK
        // =====================================================================
        private void TickSatelliteNodes(float dt, float charge01, float surge01, float energy01, float rotMult, float pulseScale)
        {
            for (int i = 0; i < NodeCount; i++)
            {
                if (!_nodes[i].Active) continue;

                float fade01 = 1f;
                if (!_nodes[i].FadeDone)
                {
                    _nodes[i].FadeTimer += dt;
                    if (_nodes[i].FadeTimer >= FadeDuration)
                    {
                        _nodes[i].FadeTimer = FadeDuration;
                        _nodes[i].FadeDone = true;
                    }
                    else
                    {
                        float t = _nodes[i].FadeTimer / FadeDuration;
                        fade01 = t * (2f - t);
                    }
                }

                int tier = _nodes[i].Tier;
                float outerAngle = _nodes[i].OuterAngleDeg + OuterSpeedByTier[tier] * rotMult * dt;
                if (outerAngle >= 360f) outerAngle -= 360f;
                _nodes[i].OuterAngleDeg = outerAngle;

                float innerAngle = _nodes[i].InnerAngleDeg + InnerSpeedByTier[tier] * rotMult * dt;
                if (innerAngle <= -360f) innerAngle += 360f;
                _nodes[i].InnerAngleDeg = innerAngle;

                float pulseSpeed = Mathf.Lerp(0.40f + tier * 0.06f, 1.45f, energy01);
                float nextPulse = _nodes[i].PulsePhase + dt * pulseSpeed;
                if (nextPulse >= 1f) nextPulse -= Mathf.Floor(nextPulse);
                _nodes[i].PulsePhase = nextPulse;

                ApplySingleNodeVisual(i, charge01, surge01, energy01, fade01, pulseScale);
            }
        }

        private void ApplySingleNodeVisual(int index, float charge01, float surge01, float energy01, float fade01, float pulseScale)
        {
            int tier = _nodes[index].Tier;
            int octSlot = _nodes[index].OctagonSlot;

            // Circular breathing wave around the 8 octagonal stations
            float breathWave = 0.5f + 0.5f * Mathf.Sin(_time * 2.1f - octSlot * (Mathf.PI * 0.25f));

            // Optional radial shockwave ripple during a sacrifice surge
            float rippleBoost = 0f;
            if (_surgeWaveActive)
            {
                float waveRadius = 3.2f + _surgeWaveTimer * 9.5f;
                float distToWave = Mathf.Abs(_nodes[index].Radius - waveRadius);
                if (distToWave < 2.2f)
                {
                    float w = 1f - distToWave / 2.2f;
                    rippleBoost = w * w * surge01;
                }
            }

            float goldPull = Mathf.Clamp01(energy01 * 0.78f + rippleBoost * 0.55f);
            Color baseCol = tier == 0 ? Tier0Base : (tier == 1 ? Tier1Base : Tier2Base);
            Color peakCol = tier == 0 ? Tier0Peak : (tier == 1 ? Tier1Peak : Tier2Peak);

            Color outerCol = Color.Lerp(baseCol, peakCol, breathWave * 0.58f * pulseScale);
            if (goldPull > 0.005f)
                outerCol = Color.Lerp(outerCol, IncandescentGold, goldPull);
            if (rippleBoost > 0.05f)
                outerCol = Color.Lerp(outerCol, SurgeIvory, rippleBoost * 0.45f);

            float baseAlpha = tier == 0 ? 0.78f : (tier == 1 ? 0.86f : 0.92f);
            float scaleBreath = 1f + (breathWave - 0.5f) * 0.065f * pulseScale + energy01 * 0.075f + rippleBoost * 0.11f;
            float nodeScale = BaseScaleByTier[tier] * Mathf.Lerp(0.78f, 1f, fade01) * scaleBreath;

            // Outer ring renderer
            SpriteRenderer outerSr = _nodes[index].OuterSr;
            if (outerSr != null)
            {
                Color c = outerCol;
                c.a = Mathf.Clamp01(baseAlpha + (breathWave - 0.5f) * 0.22f * pulseScale + energy01 * 0.18f + rippleBoost * 0.22f) * fade01;
                outerSr.color = c;
                Transform tr = outerSr.transform;
                tr.localScale = new Vector3(nodeScale, nodeScale, 1f);
                tr.localRotation = Quaternion.Euler(0f, 0f, _nodes[index].OuterAngleDeg);
            }

            // Counter-rotating inner geometry renderer
            SpriteRenderer innerSr = _nodes[index].InnerSr;
            if (innerSr != null)
            {
                Color ic = Color.Lerp(peakCol, IncandescentGold, Mathf.Clamp01(0.25f + breathWave * 0.35f + goldPull * 0.75f));
                if (rippleBoost > 0.05f)
                    ic = Color.Lerp(ic, SurgeIvory, rippleBoost * 0.55f);
                ic.a = Mathf.Clamp01((baseAlpha + 0.06f) + (breathWave - 0.5f) * 0.26f * pulseScale + energy01 * 0.20f) * fade01;
                innerSr.color = ic;
                Transform tr = innerSr.transform;
                float innerScale = nodeScale * (1f + charge01 * 0.05f);
                tr.localScale = new Vector3(innerScale, innerScale, 1f);
                tr.localRotation = Quaternion.Euler(0f, 0f, _nodes[index].InnerAngleDeg);
            }

            // Ley line connecting dais to node
            SpriteRenderer leySr = _nodes[index].LeyLineSr;
            if (leySr != null)
            {
                Color lc = Color.Lerp(baseCol, IncandescentGold, Mathf.Clamp01(breathWave * 0.32f + goldPull * 0.85f));
                lc.a = Mathf.Clamp01((0.36f + tier * 0.09f) + breathWave * 0.18f * pulseScale + energy01 * 0.36f + rippleBoost * 0.30f) * fade01;
                leySr.color = lc;
            }

            // Ley energy pulse gliding smoothly from node into the dais
            SpriteRenderer pulseSr = _nodes[index].LeyPulseSr;
            if (pulseSr != null)
            {
                float p = _nodes[index].PulsePhase;
                float curR = Mathf.Lerp(_nodes[index].Radius - 0.25f, DaisEdgeRadius, p);
                Vector2 pos = _altarPos + _nodes[index].Dir * curR;
                Transform ptr = pulseSr.transform;
                ptr.position = new Vector3(pos.x, pos.y, 0f);

                float env = Mathf.Sin(p * Mathf.PI);
                float sx = Mathf.Lerp(0.76f, 1.34f, energy01) * (0.85f + env * 0.25f);
                float sy = Mathf.Lerp(0.70f, 1.06f, energy01);
                ptr.localScale = new Vector3(sx, sy, 1f);

                Color pc = Color.Lerp(peakCol, SurgeIvory, Mathf.Clamp01(0.35f + energy01 * 0.55f));
                pc.a = Mathf.Clamp01(env * (0.62f + tier * 0.10f + energy01 * 0.32f) * pulseScale) * fade01;
                pulseSr.color = pc;
            }
        }

        private void TickPetals(float dt, float pulseScale)
        {
            for (int i = 0; i < MaxPetals; i++)
            {
                if (!_petals[i].Active) continue;
                SpriteRenderer sr = _petals[i].Sr;
                if (sr == null)
                {
                    _petals[i].Active = false;
                    continue;
                }

                float fade01 = 1f;
                if (!_petals[i].FadeDone)
                {
                    _petals[i].FadeTimer += dt;
                    if (_petals[i].FadeTimer >= FadeDuration)
                    {
                        _petals[i].FadeTimer = FadeDuration;
                        _petals[i].FadeDone = true;
                        float s = _petals[i].BaseScale;
                        sr.transform.localScale = new Vector3(s, s, 1f);
                    }
                    else
                    {
                        float t = _petals[i].FadeTimer / FadeDuration;
                        fade01 = t * (2f - t);
                        float s = _petals[i].BaseScale * Mathf.Lerp(0.75f, 1f, fade01);
                        sr.transform.localScale = new Vector3(s, s, 1f);
                    }

                    Color c = PetalTint;
                    c.a = _petals[i].BaseAlpha * fade01;
                    sr.color = c;
                }

                // Delicate organic micro-sway
                float sway = Mathf.Sin(_time * 1.15f + _petals[i].Phase) * 3.6f * pulseScale;
                sr.transform.localRotation = Quaternion.Euler(0f, 0f, _petals[i].BaseAngleDeg + sway);
            }
        }

        // =====================================================================
        // RENDERER POOLING & MATERIAL HELPERS
        // =====================================================================
        private void EnsureNodeRenderers(int index)
        {
            if (_nodes[index].OuterSr == null)
                _nodes[index].OuterSr = CreateChildRenderer("SatNodeOuter_" + index);
            if (_nodes[index].InnerSr == null)
                _nodes[index].InnerSr = CreateChildRenderer("SatNodeInner_" + index);
            if (_nodes[index].LeyLineSr == null)
                _nodes[index].LeyLineSr = CreateChildRenderer("SatLeyLine_" + index);
            if (_nodes[index].LeyPulseSr == null)
                _nodes[index].LeyPulseSr = CreateChildRenderer("SatLeyPulse_" + index);
        }

        private SpriteRenderer EnsurePetalRenderer(int slotIndex)
        {
            if (_petals[slotIndex].Sr != null)
                return _petals[slotIndex].Sr;
            SpriteRenderer sr = CreateChildRenderer("AltarPetal_" + slotIndex);
            _petals[slotIndex].Sr = sr;
            return sr;
        }

        private SpriteRenderer CreateChildRenderer(string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(_container.transform, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            if (_defaultSpriteMat == null)
                _defaultSpriteMat = sr.sharedMaterial;
            return sr;
        }

        private void ApplyNodeMaterial(SpriteRenderer sr, int tier, bool isInner)
        {
            if (isInner)
                ResetAndApplyMaterial(sr, tier >= 1 ? 2 : 1);
            else
                ResetAndApplyMaterial(sr, tier == 0 ? 0 : (tier == 1 ? 1 : 2));
        }

        private void ResetAndApplyMaterial(SpriteRenderer sr, int mode)
        {
            if (sr == null) return;
            if (_defaultSpriteMat != null)
                sr.sharedMaterial = _defaultSpriteMat;

            if (mode == 0) CrimsonHdrMaterials.ApplySubtleRim(sr);
            else if (mode == 1) CrimsonHdrMaterials.ApplyGlow(sr);
            else CrimsonHdrMaterials.ApplyMagicPulse(sr);
        }

        private static void SetRendererActive(SpriteRenderer sr, bool active)
        {
            if (sr == null) return;
            sr.enabled = active;
            sr.gameObject.SetActive(active);
        }
    }
}
