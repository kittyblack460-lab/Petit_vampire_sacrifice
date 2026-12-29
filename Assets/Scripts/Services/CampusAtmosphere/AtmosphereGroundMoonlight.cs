using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Service zero-GC projetant 12 douces taches de clair de lune au sol (sortingOrder -9981),
    /// strictement sous les personnages, arbres, lampadaires et batiments.
    /// Les troues nuageuses derivent lentement en coordonnees monde et se recyclent en tore
    /// autour de la camera sans jamais glisser avec elle.
    /// </summary>
    internal sealed class AtmosphereGroundMoonlight
    {
        private const int PatchCount = 12;
        private const int GroundSortingOrder = -9981;
        private const float TorusHalfWidth = 22f;
        private const float TorusHalfHeight = 14f;
        private const float TorusSpanWidth = TorusHalfWidth * 2f;
        private const float TorusSpanHeight = TorusHalfHeight * 2f;

        private const float MinAlpha = 0.055f;
        private const float MaxAlpha = 0.125f;

        private static readonly Color MoonSilverBlue = new Color(0.576f, 0.773f, 0.992f, 1f); // #93c5fd
        private static readonly Color MoonLavender = new Color(0.769f, 0.710f, 0.992f, 1f);   // #c4b5fd
        private static readonly Color MorganaPurple = new Color(0.659f, 0.333f, 0.969f, 1f);  // #a855f7
        private static readonly Color BloodCrimson = new Color(0.745f, 0.094f, 0.365f, 1f);   // #be185d

        private static Texture2D _cachedPatchTex;
        private static Sprite _cachedPatchSprite;

        private struct MoonPatch
        {
            public SpriteRenderer Sr;
            public Transform Tr;
            public Vector2 Pos;
            public Vector2 Vel;
            public float ScaleX;
            public float ScaleY;
            public float RotDeg;
            public float BaseAlpha;
            public float BreathSpeed;
            public float BreathPhase;
        }

        private readonly MoonPatch[] _patches = new MoonPatch[PatchCount];

        private Transform _fallbackParent;
        private Transform _root;
        private bool _poolCreated;
        private bool _positionsSeeded;
        private bool _isVisible = true;
        private float _elapsed;
        private float _raidDampBlend;
        /// <summary>Vrai quand les rayons de la map v2 remplacent ces taches.</summary>
        public bool Suppressed { get; set; }

        private Color _currentTint = MoonSilverBlue;
        private bool _tintSeeded;

        public void Initialize(Transform worldRoot, Transform fallbackParent)
        {
            if (fallbackParent != null)
                _fallbackParent = fallbackParent;

            EnsureRootAndPool(worldRoot);
        }

        public void PrepareWorldRebuild()
        {
            if (_root != null && _fallbackParent != null && _root.parent != _fallbackParent)
            {
                _root.SetParent(_fallbackParent, false);
            }
            _positionsSeeded = false;
        }

        public void Tick(float dt, Vector2 cameraPos, in AtmosphereFrameState frame)
        {
            float safeDt = dt <= 0f ? 0f : Mathf.Min(dt, 0.1f);

            if (!_poolCreated || _root == null)
            {
                if (_fallbackParent == null && _root == null) return;
                EnsureRootAndPool(null);
            }

            bool shouldShow = !Suppressed && CrimsonVfxSettings.DecorativeFxEnabled
                && CrimsonVfxSettings.VfxLevel > CrimsonVfxSettings.LevelLow;

            if (!shouldShow)
            {
                if (_isVisible)
                    SetPoolVisible(false);
                return;
            }

            if (!_isVisible)
                SetPoolVisible(true);

            if (!_positionsSeeded)
                SeedPatchPositions(cameraPos);

            _elapsed += safeDt;

            Color targetTint = EvaluateTargetTint(in frame);
            if (!_tintSeeded)
            {
                _currentTint = targetTint;
                _tintSeeded = true;
            }
            else if (safeDt > 0f)
            {
                float tintStep = 1f - Mathf.Exp(-safeDt * 1.65f);
                _currentTint.r = Mathf.Lerp(_currentTint.r, targetTint.r, tintStep);
                _currentTint.g = Mathf.Lerp(_currentTint.g, targetTint.g, tintStep);
                _currentTint.b = Mathf.Lerp(_currentTint.b, targetTint.b, tintStep);
                _currentTint.a = 1f;
            }

            float targetRaidDamp = frame.InquisitionRaidActive ? 1f : 0f;
            _raidDampBlend = Mathf.MoveTowards(_raidDampBlend, targetRaidDamp, safeDt * 1.15f);
            float raidFactor = Mathf.Lerp(1f, 0.42f, _raidDampBlend);

            // Legere respiration d'intensite selon la phase nocturne et la Lune de Sang
            float moodFactor = 1f;
            if (frame.BloodMoonActive || frame.MorganaDuelActive)
                moodFactor = 1.08f;
            else if (frame.EternalNightActive)
                moodFactor = 1.05f;
            else if (frame.NightPhase >= 3)
                moodFactor = 0.86f;

            float linearScale = QualitySettings.activeColorSpace == ColorSpace.Linear ? 0.90f : 1.0f;

            for (int i = 0; i < PatchCount; i++)
            {
                ref MoonPatch p = ref _patches[i];
                if (p.Sr == null || p.Tr == null) continue;

                // Derive lente en coordonnees monde (troues dans les nuages)
                p.Pos.x += p.Vel.x * safeDt;
                p.Pos.y += p.Vel.y * safeDt;

                // Recyclage en tore propre autour de cameraPos
                float dx = p.Pos.x - cameraPos.x;
                if (dx > TorusHalfWidth || dx < -TorusHalfWidth)
                {
                    dx -= Mathf.Floor((dx + TorusHalfWidth) / TorusSpanWidth) * TorusSpanWidth;
                    p.Pos.x = cameraPos.x + dx;
                }

                float dy = p.Pos.y - cameraPos.y;
                if (dy > TorusHalfHeight || dy < -TorusHalfHeight)
                {
                    dy -= Mathf.Floor((dy + TorusHalfHeight) / TorusSpanHeight) * TorusSpanHeight;
                    p.Pos.y = cameraPos.y + dy;
                }

                // Fondu doux pres des bords du tore pour masquer tout recyclage hors-champ
                float edgeX = SmoothEdgeFade(Mathf.Abs(dx) / TorusHalfWidth);
                float edgeY = SmoothEdgeFade(Mathf.Abs(dy) / TorusHalfHeight);
                float edgeFade = edgeX * edgeY;

                float breath = 0.88f + 0.12f * Mathf.Sin(_elapsed * p.BreathSpeed + p.BreathPhase);
                float rawAlpha = Mathf.Clamp(p.BaseAlpha * moodFactor * breath, MinAlpha, MaxAlpha);
                float finalAlpha = rawAlpha * raidFactor * linearScale * edgeFade;

                p.Tr.position = new Vector3(p.Pos.x, p.Pos.y, 0f);
                p.Sr.color = new Color(_currentTint.r, _currentTint.g, _currentTint.b, finalAlpha);
            }
        }

        private void EnsureRootAndPool(Transform worldRoot)
        {
            Transform targetParent = worldRoot != null ? worldRoot : _fallbackParent;

            if (_root == null)
            {
                GameObject rootGo = new GameObject("AtmosphereGroundMoonlight");
                if (targetParent != null)
                    rootGo.transform.SetParent(targetParent, false);
                _root = rootGo.transform;
                _poolCreated = false;
            }
            else if (worldRoot != null && _root.parent != worldRoot)
            {
                _root.SetParent(worldRoot, false);
            }

            if (_poolCreated) return;

            Sprite patchSprite = GetMoonPatchSprite();
            for (int i = 0; i < PatchCount; i++)
            {
                GameObject go = new GameObject("MoonPatch");
                go.transform.SetParent(_root, false);

                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = patchSprite;
                sr.sortingOrder = GroundSortingOrder;
                sr.color = new Color(MoonSilverBlue.r, MoonSilverBlue.g, MoonSilverBlue.b, 0f);

                // Angle oblique doux et vitesse lente (0.15..0.32 u/s)
                float seed = i * 1.618034f + 0.31f;
                float fracA = Frac(seed * 3.71f);
                float fracB = Frac(seed * 6.13f);
                float fracC = Frac(seed * 9.47f);

                float driftAngleRad = (-28f + (fracA - 0.5f) * 18f) * Mathf.Deg2Rad;
                float driftSpeed = Mathf.Lerp(0.15f, 0.32f, fracB);

                float scaleX = Mathf.Lerp(0.95f, 1.65f, fracC);
                float scaleY = scaleX * Mathf.Lerp(0.78f, 1.05f, fracA);
                float rotDeg = -20f + fracB * 40f;

                go.transform.localRotation = Quaternion.Euler(0f, 0f, rotDeg);
                go.transform.localScale = new Vector3(scaleX, scaleY, 1f);

                _patches[i] = new MoonPatch
                {
                    Sr = sr,
                    Tr = go.transform,
                    Pos = Vector2.zero,
                    Vel = new Vector2(Mathf.Cos(driftAngleRad) * driftSpeed, Mathf.Sin(driftAngleRad) * driftSpeed),
                    ScaleX = scaleX,
                    ScaleY = scaleY,
                    RotDeg = rotDeg,
                    BaseAlpha = Mathf.Lerp(0.068f, 0.112f, fracA),
                    BreathSpeed = Mathf.Lerp(0.32f, 0.68f, fracC),
                    BreathPhase = seed * 4.2f
                };
            }

            _poolCreated = true;
            _isVisible = true;
        }

        private void SeedPatchPositions(Vector2 cameraPos)
        {
            // Repartition stratifiee 4x3 couvrant le tore sans chevauchement monotone
            const int cols = 4;
            const int rows = 3;
            float cellW = TorusSpanWidth / cols;
            float cellH = TorusSpanHeight / rows;

            for (int i = 0; i < PatchCount; i++)
            {
                int col = i % cols;
                int row = i / cols;
                float jitterX = (Frac((i + 1) * 0.754877f) - 0.5f) * (cellW * 0.72f);
                float jitterY = (Frac((i + 1) * 0.569840f) - 0.5f) * (cellH * 0.72f);

                float ox = -TorusHalfWidth + (col + 0.5f) * cellW + jitterX;
                float oy = -TorusHalfHeight + (row + 0.5f) * cellH + jitterY;
                _patches[i].Pos = new Vector2(cameraPos.x + ox, cameraPos.y + oy);
            }

            _positionsSeeded = true;
        }

        private void SetPoolVisible(bool visible)
        {
            _isVisible = visible;
            if (_root != null)
                _root.gameObject.SetActive(visible);
        }

        private static Color EvaluateTargetTint(in AtmosphereFrameState frame)
        {
            // Glissement fluide : bleu argente (#93c5fd) -> lavande lunaire -> pourpre/cramoisi (#a855f7 / #be185d)
            float lavenderWeight = Mathf.Clamp01(frame.NightPhase * 0.20f + (frame.EternalNightActive ? 0.55f : 0f));
            Color col = Color.Lerp(MoonSilverBlue, MoonLavender, lavenderWeight);

            float morganaWeight = frame.MorganaDuelActive
                ? Mathf.Max(0.78f, frame.MorganaProximity01)
                : frame.MorganaProximity01 * 0.72f;
            if (morganaWeight > 0.001f)
            {
                col = Color.Lerp(col, MorganaPurple, Mathf.Clamp01(morganaWeight));
            }

            if (frame.BloodMoonActive)
            {
                float crimsonMix = frame.MorganaDuelActive ? 0.58f : 0.78f;
                col = Color.Lerp(col, BloodCrimson, crimsonMix);
            }

            col.a = 1f;
            return col;
        }

        private static float SmoothEdgeFade(float normDist)
        {
            if (normDist <= 0.78f) return 1f;
            if (normDist >= 1.00f) return 0f;
            float t = (1.00f - normDist) / 0.22f;
            return t * t * (3f - 2f * t);
        }

        private static float Frac(float v)
        {
            return v - Mathf.Floor(v);
        }

        private static Sprite GetMoonPatchSprite()
        {
            if (_cachedPatchSprite != null) return _cachedPatchSprite;

            const int w = 64;
            const int h = 48;
            _cachedPatchTex = PixelDraw.CreateBlank(w, h, FilterMode.Bilinear);

            float cx = w * 0.5f;
            float cy = h * 0.5f;
            float rx = w * 0.46f;
            float ry = h * 0.45f;

            for (int y = 0; y < h; y++)
            {
                float dy = ((y + 0.5f) - cy) / ry;
                for (int x = 0; x < w; x++)
                {
                    float dx = ((x + 0.5f) - cx) / rx;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d >= 1f) continue;

                    // Enveloppe radiale organique douce sans aucun bord dur
                    float inv = 1f - d;
                    float smoothEnv = inv * inv * (3f - 2f * inv);
                    float radial = Mathf.Pow(smoothEnv, 1.35f);

                    // Subtiles marbrures de feuillage / troues nuageuses
                    float mottleA = 0.5f + 0.5f * Mathf.Sin(dx * 4.1f + dy * 3.0f + 0.6f) * Mathf.Cos(dx * 2.5f - dy * 4.6f);
                    float mottleB = 0.5f + 0.5f * Mathf.Sin(dx * 7.2f - dy * 5.1f + 1.8f);
                    float mottle = Mathf.Lerp(0.74f, 1.00f, mottleA * 0.65f + mottleB * 0.35f);

                    float softCore = Mathf.Exp(-d * d * 2.4f) * 0.32f;
                    float alpha = Mathf.Clamp01((radial * 0.78f + softCore * smoothEnv) * mottle);
                    if (alpha <= 0.004f) continue;

                    _cachedPatchTex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            _cachedPatchSprite = PixelDraw.ToSprite(_cachedPatchTex, 12f, new Vector2(0.5f, 0.5f));
            return _cachedPatchSprite;
        }
    }
}
