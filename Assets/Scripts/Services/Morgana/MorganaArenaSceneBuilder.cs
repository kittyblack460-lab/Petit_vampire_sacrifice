using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Builds and animates the Gothic Eclipse Sanctum around the Crimson Altar
    /// during the Morgana Final Duel: 8 octagonal obelisk pillars, 8 reactive
    /// barrier arc segments, dual counter-rotating runic floor mandalas, the
    /// hovering Altar Eclipse Cage with shatter FX, and 12 pooled ambient embers.
    /// </summary>
    internal sealed class MorganaArenaSceneBuilder
    {
        private const int PillarCount = 8;
        private const int EmberCount = 12;
        private const int CageShardCount = 6;
        private const float PillarBaseScale = 1.55f;
        private const float CageShatterDuration = 0.65f;

        private struct EmberMote
        {
            public Transform Tr;
            public SpriteRenderer Sr;
            public float BaseAngle;
            public float RadiusOffset;
            public float Phase;
            public float CyclePeriod;
            public float RiseHeight;
            public float BaseScale;
        }

        private struct CageShard
        {
            public Transform Tr;
            public SpriteRenderer Sr;
            public Vector2 Dir;
            public float Speed;
        }

        private GameObject _root;

        // Dual counter-rotating floor mandalas + outer perimeter glow rim
        private Transform _outerMandalaTr;
        private SpriteRenderer _outerMandalaSr;
        private float _outerMandalaBaseScale = 1f;

        private Transform _innerMandalaTr;
        private SpriteRenderer _innerMandalaSr;
        private float _innerMandalaBaseScale = 1f;

        private Transform _outerRimTr;
        private SpriteRenderer _outerRimSr;

        // 8 octagonal gothic obelisks + ground halos
        private readonly Transform[] _pillarTrs = new Transform[PillarCount];
        private readonly SpriteRenderer[] _pillarSrs = new SpriteRenderer[PillarCount];
        private readonly Transform[] _pillarHaloTrs = new Transform[PillarCount];
        private readonly SpriteRenderer[] _pillarHaloSrs = new SpriteRenderer[PillarCount];
        private readonly Vector2[] _pillarPositions = new Vector2[PillarCount];

        // 8 barrier arc segments (outer beam + bright inner filament)
        private readonly Transform[] _barrierOuterTrs = new Transform[PillarCount];
        private readonly SpriteRenderer[] _barrierOuterSrs = new SpriteRenderer[PillarCount];
        private readonly Transform[] _barrierCoreTrs = new Transform[PillarCount];
        private readonly SpriteRenderer[] _barrierCoreSrs = new SpriteRenderer[PillarCount];
        private readonly float[] _barrierLengths = new float[PillarCount];

        // Altar Eclipse Cage + shatter animation state
        private Transform _altarCageTr;
        private SpriteRenderer _altarCageSr;
        private float _altarCageBaseScale = 1f;
        private bool _cageWasVisible;
        private float _cageLockInTimer;
        private bool _cageShatterActive;
        private float _cageShatterTimer;
        private Vector2 _cageShatterOrigin;
        private readonly CageShard[] _cageShards = new CageShard[CageShardCount];

        // 12 pooled floating eclipse embers (zero per-frame allocations)
        private readonly EmberMote[] _embers = new EmberMote[EmberCount];

        public void Build(
            Vector2 altarPos,
            float arenaRadius,
            string themeKey,
            Color primary,
            Color secondary,
            Color accent)
        {
            Destroy();

            _root = new GameObject("MorganaEclipseSanctumRoot");
            _root.transform.position = Vector3.zero;

            BuildFloorMandalas(altarPos, arenaRadius, themeKey, primary, secondary);
            BuildObeliskPillarsAndBarriers(altarPos, arenaRadius, themeKey, primary, secondary, accent);
            BuildAltarEclipseCage(altarPos, themeKey, primary, accent);
            BuildAmbientEmbers(altarPos, arenaRadius);

            _cageWasVisible = false;
            _cageLockInTimer = 0f;
            _cageShatterActive = false;
            _cageShatterTimer = 0f;
            _cageShatterOrigin = altarPos;
        }

        public void Update(
            float realDt,
            float animT,
            int duelPhase,
            bool introActive,
            float introProgress01,
            bool altarSealed,
            Vector2 playerPos,
            Vector2 altarPos,
            float arenaRadius,
            Color primary,
            Color secondary,
            Color accent,
            bool decorativeFxEnabled)
        {
            if (_root == null) return;

            float dt = Mathf.Clamp(realDt, 0f, 0.08f);
            float introT = Mathf.Clamp01(introProgress01);

            UpdateFloorMandalas(dt, animT, duelPhase, introActive, introT, primary, secondary);
            UpdateObelisksAndBarriers(dt, animT, duelPhase, introActive, introT, playerPos, altarPos, arenaRadius, primary, secondary, accent);
            UpdateAltarEclipseCage(dt, animT, duelPhase, introActive, introT, altarSealed, altarPos, primary, secondary, accent);
            UpdateAmbientEmbers(animT, duelPhase, introActive, introT, altarPos, arenaRadius, primary, secondary, accent, decorativeFxEnabled);
        }

        public void TriggerAltarCageShatter(Vector2 altarPos)
        {
            if (_root == null) return;

            _cageShatterActive = true;
            _cageShatterTimer = 0f;
            _cageShatterOrigin = altarPos;
            _cageWasVisible = false;

            if (_altarCageTr != null)
            {
                _altarCageTr.gameObject.SetActive(true);
                _altarCageTr.position = new Vector3(altarPos.x, altarPos.y + 0.18f, 0f);
                _altarCageTr.localScale = Vector3.one * _altarCageBaseScale;
            }

            for (int i = 0; i < CageShardCount; i++)
            {
                if (_cageShards[i].Tr == null || _cageShards[i].Sr == null) continue;
                _cageShards[i].Sr.enabled = true;
                _cageShards[i].Tr.position = new Vector3(altarPos.x, altarPos.y + 0.25f, 0f);
                _cageShards[i].Tr.localScale = Vector3.one * 0.72f;
            }
        }

        public void Destroy()
        {
            if (_root != null)
                Object.Destroy(_root);

            _root = null;
            _outerMandalaTr = null;
            _outerMandalaSr = null;
            _innerMandalaTr = null;
            _innerMandalaSr = null;
            _outerRimTr = null;
            _outerRimSr = null;
            _altarCageTr = null;
            _altarCageSr = null;
            _cageShatterActive = false;
            _cageWasVisible = false;

            for (int i = 0; i < PillarCount; i++)
            {
                _pillarTrs[i] = null;
                _pillarSrs[i] = null;
                _pillarHaloTrs[i] = null;
                _pillarHaloSrs[i] = null;
                _barrierOuterTrs[i] = null;
                _barrierOuterSrs[i] = null;
                _barrierCoreTrs[i] = null;
                _barrierCoreSrs[i] = null;
            }

            for (int i = 0; i < EmberCount; i++)
            {
                _embers[i].Tr = null;
                _embers[i].Sr = null;
            }

            for (int i = 0; i < CageShardCount; i++)
            {
                _cageShards[i].Tr = null;
                _cageShards[i].Sr = null;
            }
        }

        private void BuildFloorMandalas(
            Vector2 altarPos,
            float arenaRadius,
            string themeKey,
            Color primary,
            Color secondary)
        {
            Sprite mandalaSp = MorganaAnchorSprites.GetArenaMandalaSprite(themeKey, primary, secondary);
            float spriteWidth = (mandalaSp != null && mandalaSp.bounds.size.x > 0.05f)
                ? mandalaSp.bounds.size.x
                : 1f;

            // Outer floor runic mandala (sprawling beneath the battleground)
            GameObject outerGo = new GameObject("EclipseMandalaOuter");
            outerGo.transform.SetParent(_root.transform, false);
            outerGo.transform.position = new Vector3(altarPos.x, altarPos.y, 0f);
            _outerMandalaBaseScale = (arenaRadius * 1.92f) / spriteWidth;
            outerGo.transform.localScale = Vector3.one * _outerMandalaBaseScale;
            _outerMandalaTr = outerGo.transform;
            _outerMandalaSr = outerGo.AddComponent<SpriteRenderer>();
            _outerMandalaSr.sprite = mandalaSp;
            _outerMandalaSr.color = new Color(primary.r, primary.g, primary.b, 0.34f);
            _outerMandalaSr.sortingOrder = -9964;

            // Inner counter-rotating floor mandala framing the altar sanctuary
            GameObject innerGo = new GameObject("EclipseMandalaInner");
            innerGo.transform.SetParent(_root.transform, false);
            innerGo.transform.position = new Vector3(altarPos.x, altarPos.y, 0f);
            _innerMandalaBaseScale = (arenaRadius * 1.04f) / spriteWidth;
            innerGo.transform.localScale = Vector3.one * _innerMandalaBaseScale;
            _innerMandalaTr = innerGo.transform;
            _innerMandalaSr = innerGo.AddComponent<SpriteRenderer>();
            _innerMandalaSr.sprite = mandalaSp;
            _innerMandalaSr.color = new Color(secondary.r, secondary.g, secondary.b, 0.28f);
            _innerMandalaSr.sortingOrder = -9962;

            // Outer rim halo ring hugging the arena boundary
            GameObject rimGo = new GameObject("EclipseArenaRimRing");
            rimGo.transform.SetParent(_root.transform, false);
            rimGo.transform.position = new Vector3(altarPos.x, altarPos.y, 0f);
            rimGo.transform.localScale = Vector3.one * ((arenaRadius + 0.35f) / 0.96f);
            _outerRimTr = rimGo.transform;
            _outerRimSr = rimGo.AddComponent<SpriteRenderer>();
            _outerRimSr.sprite = PixelSpriteFactory.GetRingSprite(
                "morgana_sanctum_rim_" + themeKey,
                128,
                new Color(primary.r, primary.g, primary.b, 0.025f),
                primary,
                2.8f);
            _outerRimSr.color = new Color(primary.r, primary.g, primary.b, 0.45f);
            _outerRimSr.sortingOrder = -9963;
        }

        private void BuildObeliskPillarsAndBarriers(
            Vector2 altarPos,
            float arenaRadius,
            string themeKey,
            Color primary,
            Color secondary,
            Color accent)
        {
            Sprite pillarSp = MorganaAnchorSprites.GetArenaPillarSprite(themeKey, primary, accent);
            Sprite haloSp = PixelSpriteFactory.GetRingSprite(
                "morgana_obelisk_halo_" + themeKey,
                32,
                new Color(primary.r, primary.g, primary.b, 0.26f),
                accent,
                2.2f);
            Sprite rectSp = PixelSpriteFactory.GetSolidRectSprite(
                "morgana_barrier_arc_rect",
                8,
                8,
                Color.white,
                8f);

            const float angleOffset = Mathf.PI * 0.125f;
            for (int i = 0; i < PillarCount; i++)
            {
                float ang = angleOffset + i * (Mathf.PI * 2f / PillarCount);
                Vector2 p = altarPos + new Vector2(Mathf.Cos(ang) * arenaRadius, Mathf.Sin(ang) * arenaRadius);
                _pillarPositions[i] = p;

                GameObject haloGo = new GameObject("EclipseObeliskHalo_" + i);
                haloGo.transform.SetParent(_root.transform, false);
                haloGo.transform.position = new Vector3(p.x, p.y - 0.18f, 0f);
                haloGo.transform.localScale = new Vector3(1.65f, 1.05f, 1f);
                SpriteRenderer haloSr = haloGo.AddComponent<SpriteRenderer>();
                haloSr.sprite = haloSp;
                haloSr.color = new Color(primary.r, primary.g, primary.b, 0.55f);
                haloSr.sortingOrder = -9956;
                _pillarHaloTrs[i] = haloGo.transform;
                _pillarHaloSrs[i] = haloSr;

                GameObject pillarGo = new GameObject("EclipseObelisk_" + i);
                pillarGo.transform.SetParent(_root.transform, false);
                pillarGo.transform.position = new Vector3(p.x, p.y, 0f);
                pillarGo.transform.localScale = Vector3.one * PillarBaseScale;
                SpriteRenderer pillarSr = pillarGo.AddComponent<SpriteRenderer>();
                pillarSr.sprite = pillarSp;
                pillarSr.color = Color.white;
                pillarSr.sortingOrder = Mathf.RoundToInt(-p.y * 100f) + 6;
                _pillarTrs[i] = pillarGo.transform;
                _pillarSrs[i] = pillarSr;
            }

            // 8 octagonal barrier arc segments connecting pillar i -> (i + 1) % 8
            for (int i = 0; i < PillarCount; i++)
            {
                Vector2 a = _pillarPositions[i];
                Vector2 b = _pillarPositions[(i + 1) % PillarCount];
                Vector2 delta = b - a;
                float len = Mathf.Max(0.5f, delta.magnitude);
                float deg = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
                Vector3 mid = new Vector3((a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f, 0f);
                Quaternion rot = Quaternion.Euler(0f, 0f, deg);
                _barrierLengths[i] = len;

                GameObject outerSeg = new GameObject("EclipseBarrierOuter_" + i);
                outerSeg.transform.SetParent(_root.transform, false);
                outerSeg.transform.position = mid;
                outerSeg.transform.rotation = rot;
                outerSeg.transform.localScale = new Vector3(len, 0.28f, 1f);
                SpriteRenderer outerSr = outerSeg.AddComponent<SpriteRenderer>();
                outerSr.sprite = rectSp;
                outerSr.color = new Color(primary.r, primary.g, primary.b, 0.42f);
                outerSr.sortingOrder = -9958;
                _barrierOuterTrs[i] = outerSeg.transform;
                _barrierOuterSrs[i] = outerSr;

                GameObject coreSeg = new GameObject("EclipseBarrierCore_" + i);
                coreSeg.transform.SetParent(_root.transform, false);
                coreSeg.transform.position = mid;
                coreSeg.transform.rotation = rot;
                coreSeg.transform.localScale = new Vector3(len, 0.10f, 1f);
                SpriteRenderer coreSr = coreSeg.AddComponent<SpriteRenderer>();
                coreSr.sprite = rectSp;
                coreSr.color = new Color(secondary.r, secondary.g, secondary.b, 0.55f);
                coreSr.sortingOrder = -9957;
                _barrierCoreTrs[i] = coreSeg.transform;
                _barrierCoreSrs[i] = coreSr;
            }
        }

        private void BuildAltarEclipseCage(Vector2 altarPos, string themeKey, Color primary, Color accent)
        {
            Sprite cageSp = MorganaAnchorSprites.GetAltarEclipseCageSprite(themeKey, primary, accent);
            float cageWidth = (cageSp != null && cageSp.bounds.size.x > 0.05f)
                ? cageSp.bounds.size.x
                : 1f;
            _altarCageBaseScale = (WorldConfig.AltarSanctuaryRadius * 2.24f) / cageWidth;

            GameObject cageGo = new GameObject("AltarEclipseCage");
            cageGo.transform.SetParent(_root.transform, false);
            cageGo.transform.position = new Vector3(altarPos.x, altarPos.y + 0.18f, 0f);
            cageGo.transform.localScale = Vector3.one * _altarCageBaseScale;
            _altarCageTr = cageGo.transform;
            _altarCageSr = cageGo.AddComponent<SpriteRenderer>();
            _altarCageSr.sprite = cageSp;
            _altarCageSr.color = new Color(1f, 1f, 1f, 0.92f);
            _altarCageSr.sortingOrder = -9939;
            cageGo.SetActive(false);

            Sprite beadSp = MorganaAnchorSprites.GetAnchorBeadSprite();
            for (int i = 0; i < CageShardCount; i++)
            {
                float ang = i * (Mathf.PI * 2f / CageShardCount) + 0.35f;
                GameObject shardGo = new GameObject("AltarCageShard_" + i);
                shardGo.transform.SetParent(_root.transform, false);
                shardGo.transform.position = new Vector3(altarPos.x, altarPos.y + 0.25f, 0f);
                SpriteRenderer sr = shardGo.AddComponent<SpriteRenderer>();
                sr.sprite = beadSp;
                sr.sortingOrder = 5460;
                sr.enabled = false;
                _cageShards[i] = new CageShard
                {
                    Tr = shardGo.transform,
                    Sr = sr,
                    Dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)),
                    Speed = 6.5f + (i % 3) * 1.4f
                };
            }
        }

        private void BuildAmbientEmbers(Vector2 altarPos, float arenaRadius)
        {
            Sprite emberSp = MorganaAnchorSprites.GetAnchorBeadSprite();
            for (int i = 0; i < EmberCount; i++)
            {
                float ang = (i * Mathf.PI * 2f / EmberCount) + 0.2f;
                float rOff = ((i % 3) - 1) * 1.35f;
                Vector2 basePos = altarPos + new Vector2(
                    Mathf.Cos(ang) * (arenaRadius + rOff),
                    Mathf.Sin(ang) * (arenaRadius + rOff));

                GameObject go = new GameObject("EclipseAmbientEmber_" + i);
                go.transform.SetParent(_root.transform, false);
                go.transform.position = new Vector3(basePos.x, basePos.y, 0f);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = emberSp;
                sr.sortingOrder = 5390;

                _embers[i] = new EmberMote
                {
                    Tr = go.transform,
                    Sr = sr,
                    BaseAngle = ang,
                    RadiusOffset = rOff,
                    Phase = i * 0.73f,
                    CyclePeriod = 2.8f + (i % 4) * 0.55f,
                    RiseHeight = 2.6f + (i % 3) * 0.85f,
                    BaseScale = 0.26f + (i % 3) * 0.08f
                };
            }
        }

        private void UpdateFloorMandalas(
            float dt,
            float animT,
            int duelPhase,
            bool introActive,
            float introT,
            Color primary,
            Color secondary)
        {
            float introReveal = introActive ? Mathf.Clamp01((introT - 0.02f) / 0.22f) : 1f;
            float speedMul = duelPhase >= 3 ? 1.65f : (duelPhase == 2 ? 1.25f : 1.0f);

            if (_outerMandalaTr != null && _outerMandalaSr != null)
            {
                _outerMandalaTr.Rotate(0f, 0f, dt * 4.2f * speedMul);
                float breathe = 1f + 0.015f * Mathf.Sin(animT * 1.9f);
                _outerMandalaTr.localScale = Vector3.one * (_outerMandalaBaseScale * Mathf.Lerp(0.75f, 1f, introReveal) * breathe);
                Color outerCol = duelPhase >= 3 ? Color.Lerp(primary, secondary, 0.50f) : primary;
                float outerAlpha = (0.28f + 0.10f * Mathf.Sin(animT * 2.4f)) * introReveal;
                _outerMandalaSr.color = new Color(outerCol.r, outerCol.g, outerCol.b, outerAlpha);
            }

            if (_innerMandalaTr != null && _innerMandalaSr != null)
            {
                _innerMandalaTr.Rotate(0f, 0f, -dt * 7.6f * speedMul);
                float breathe = 1f + 0.022f * Mathf.Sin(animT * 2.7f + 1.1f);
                _innerMandalaTr.localScale = Vector3.one * (_innerMandalaBaseScale * Mathf.Lerp(0.60f, 1f, introReveal) * breathe);
                Color innerCol = duelPhase >= 3 ? secondary : Color.Lerp(primary, secondary, 0.35f);
                float innerAlpha = (0.24f + 0.12f * Mathf.Sin(animT * 3.1f + 0.8f)) * introReveal;
                _innerMandalaSr.color = new Color(innerCol.r, innerCol.g, innerCol.b, innerAlpha);
            }

            if (_outerRimTr != null && _outerRimSr != null)
            {
                _outerRimTr.Rotate(0f, 0f, dt * (duelPhase >= 3 ? 8.5f : 4.5f));
                Color rimCol = duelPhase >= 3 ? Color.Lerp(primary, secondary, 0.6f) : primary;
                float rimAlpha = (0.36f + 0.18f * Mathf.Sin(animT * 3.2f)) * introReveal;
                _outerRimSr.color = new Color(rimCol.r, rimCol.g, rimCol.b, rimAlpha);
            }
        }

        private void UpdateObelisksAndBarriers(
            float dt,
            float animT,
            int duelPhase,
            bool introActive,
            float introT,
            Vector2 playerPos,
            Vector2 altarPos,
            float arenaRadius,
            Color primary,
            Color secondary,
            Color accent)
        {
            float playerDistFromAltar = Vector2.Distance(playerPos, altarPos);
            bool playerNearRim = !introActive && playerDistFromAltar > (arenaRadius - 4.2f);
            Color phaseBarrierCol = duelPhase >= 3
                ? Color.Lerp(primary, secondary, 0.72f)
                : (duelPhase == 2 ? Color.Lerp(primary, secondary, 0.35f) : primary);

            for (int i = 0; i < PillarCount; i++)
            {
                // Sequential ignition during intro (introProgress01 in [0.06 .. 0.24])
                float ignite = 1f;
                float popBoost = 0f;
                if (introActive)
                {
                    float startT = 0.06f + i * (0.18f / PillarCount);
                    ignite = Mathf.Clamp01((introT - startT) / 0.055f);
                    popBoost = Mathf.Sin(ignite * Mathf.PI) * 0.28f;
                }

                float pulse = 0.5f + 0.5f * Mathf.Sin(animT * 3.6f + i * 0.85f);
                if (_pillarTrs[i] != null && _pillarSrs[i] != null)
                {
                    float sc = introActive
                        ? Mathf.Lerp(0.32f, PillarBaseScale, EaseOutCubic(ignite)) * (1f + popBoost)
                        : PillarBaseScale * (1f + 0.028f * pulse);
                    _pillarTrs[i].localScale = Vector3.one * sc;

                    Color tint = Color.white;
                    if (introActive && ignite > 0f && ignite < 1f)
                        tint = Color.Lerp(accent, Color.white, ignite);
                    else if (duelPhase >= 3)
                        tint = Color.Lerp(Color.white, new Color(1f, 0.84f, 0.90f, 1f), 0.35f + 0.25f * pulse);

                    float alpha = introActive ? Mathf.Lerp(0.16f, 1f, ignite) : 1f;
                    _pillarSrs[i].color = new Color(tint.r, tint.g, tint.b, alpha);
                }

                if (_pillarHaloTrs[i] != null && _pillarHaloSrs[i] != null)
                {
                    float hScale = (1.52f + 0.26f * pulse + popBoost * 1.2f) * Mathf.Lerp(0.3f, 1f, ignite);
                    _pillarHaloTrs[i].localScale = new Vector3(hScale, hScale * 0.64f, 1f);
                    Color hc = Color.Lerp(phaseBarrierCol, accent, popBoost * 2.2f + (duelPhase >= 3 ? 0.25f * pulse : 0f));
                    _pillarHaloSrs[i].color = new Color(hc.r, hc.g, hc.b, (0.38f + 0.32f * pulse) * ignite);
                }

                // Barrier arc segment i -> (i + 1) % 8
                float segReveal = 1f;
                if (introActive)
                {
                    float segStart = 0.08f + i * (0.20f / PillarCount);
                    segReveal = Mathf.Clamp01((introT - segStart) / 0.055f);
                }

                float proxBoost = 0f;
                if (playerNearRim)
                {
                    Vector2 a = _pillarPositions[i];
                    Vector2 b = _pillarPositions[(i + 1) % PillarCount];
                    float segDist = DistancePointToSegment(playerPos, a, b);
                    proxBoost = Mathf.Clamp01(1f - (segDist / 4.4f));
                }

                float wave = 0.5f + 0.5f * Mathf.Sin(animT * 5.2f + i * 0.9f);
                if (_barrierOuterTrs[i] != null && _barrierOuterSrs[i] != null)
                {
                    float outerW = (0.22f + 0.09f * wave + 0.30f * proxBoost) * segReveal;
                    _barrierOuterTrs[i].localScale = new Vector3(_barrierLengths[i], Mathf.Max(0.02f, outerW), 1f);
                    Color oc = Color.Lerp(phaseBarrierCol, accent, proxBoost * 0.65f);
                    float oa = (0.32f + 0.20f * wave + 0.42f * proxBoost) * segReveal;
                    _barrierOuterSrs[i].color = new Color(oc.r, oc.g, oc.b, Mathf.Clamp01(oa));
                }

                if (_barrierCoreTrs[i] != null && _barrierCoreSrs[i] != null)
                {
                    float coreW = (0.08f + 0.04f * wave + 0.14f * proxBoost) * segReveal;
                    _barrierCoreTrs[i].localScale = new Vector3(_barrierLengths[i], Mathf.Max(0.01f, coreW), 1f);
                    Color cc = Color.Lerp(accent, Color.white, proxBoost * 0.72f);
                    float ca = (0.44f + 0.24f * wave + 0.32f * proxBoost) * segReveal;
                    _barrierCoreSrs[i].color = new Color(cc.r, cc.g, cc.b, Mathf.Clamp01(ca));
                }
            }
        }

        private void UpdateAltarEclipseCage(
            float dt,
            float animT,
            int duelPhase,
            bool introActive,
            float introT,
            bool altarSealed,
            Vector2 altarPos,
            Color primary,
            Color secondary,
            Color accent)
        {
            if (_altarCageTr == null || _altarCageSr == null) return;

            // Shatter animation takes priority until finished
            if (_cageShatterActive)
            {
                _cageShatterTimer += dt;
                float p = Mathf.Clamp01(_cageShatterTimer / CageShatterDuration);
                float ease = EaseOutCubic(p);

                _altarCageTr.gameObject.SetActive(true);
                _altarCageTr.position = new Vector3(_cageShatterOrigin.x, _cageShatterOrigin.y + 0.18f + ease * 0.45f, 0f);
                _altarCageTr.Rotate(0f, 0f, dt * 260f);
                _altarCageTr.localScale = Vector3.one * (_altarCageBaseScale * Mathf.Lerp(1.0f, 2.35f, ease));

                Color flash = Color.Lerp(Color.white, accent, p);
                _altarCageSr.color = new Color(flash.r, flash.g, flash.b, (1f - p * p) * 0.96f);

                for (int i = 0; i < CageShardCount; i++)
                {
                    if (_cageShards[i].Tr == null || _cageShards[i].Sr == null) continue;
                    Vector2 sp = _cageShatterOrigin + _cageShards[i].Dir * (_cageShards[i].Speed * ease * 0.75f);
                    _cageShards[i].Tr.position = new Vector3(sp.x, sp.y + 0.25f + ease * 0.85f, 0f);
                    _cageShards[i].Tr.localScale = Vector3.one * Mathf.Lerp(0.75f, 0.12f, p);
                    Color sc = Color.Lerp(accent, primary, p);
                    _cageShards[i].Sr.color = new Color(sc.r, sc.g, sc.b, 1f - p);
                }

                if (p >= 1f)
                {
                    _cageShatterActive = false;
                    _altarCageTr.gameObject.SetActive(false);
                    for (int i = 0; i < CageShardCount; i++)
                    {
                        if (_cageShards[i].Sr != null)
                            _cageShards[i].Sr.enabled = false;
                    }
                }
                return;
            }

            bool showCage = introActive ? (introT >= 0.75f) : altarSealed;
            if (!showCage)
            {
                if (_altarCageTr.gameObject.activeSelf)
                    _altarCageTr.gameObject.SetActive(false);
                _cageWasVisible = false;
                return;
            }

            if (!_cageWasVisible)
            {
                _cageWasVisible = true;
                _cageLockInTimer = 0f;
            }
            _cageLockInTimer = Mathf.Min(0.42f, _cageLockInTimer + dt);
            float lockP = Mathf.Clamp01(_cageLockInTimer / 0.42f);
            float lockScale = Mathf.Lerp(1.55f, 1.0f, EaseOutCubic(lockP));

            _altarCageTr.gameObject.SetActive(true);
            float hover = Mathf.Sin(animT * 3.8f) * 0.12f;
            _altarCageTr.position = new Vector3(altarPos.x, altarPos.y + 0.18f + hover, 0f);
            _altarCageTr.Rotate(0f, 0f, -dt * (duelPhase >= 3 ? 34f : 22f));
            float pulse = 1f + 0.035f * Mathf.Sin(animT * 5.8f);
            _altarCageTr.localScale = Vector3.one * (_altarCageBaseScale * lockScale * pulse);

            Color cageTint = Color.Lerp(
                Color.Lerp(primary, accent, 0.45f),
                duelPhase >= 3 ? secondary : accent,
                0.28f + 0.22f * Mathf.Sin(animT * 4.5f));
            float cageAlpha = Mathf.Clamp01((0.76f + 0.20f * Mathf.Sin(animT * 6.2f)) * Mathf.Lerp(0.35f, 1f, lockP));
            _altarCageSr.color = new Color(cageTint.r, cageTint.g, cageTint.b, cageAlpha);
        }

        private void UpdateAmbientEmbers(
            float animT,
            int duelPhase,
            bool introActive,
            float introT,
            Vector2 altarPos,
            float arenaRadius,
            Color primary,
            Color secondary,
            Color accent,
            bool decorativeFxEnabled)
        {
            float introGate = introActive ? Mathf.Clamp01((introT - 0.14f) / 0.20f) : 1f;
            bool visible = decorativeFxEnabled && introGate > 0.01f;

            for (int i = 0; i < EmberCount; i++)
            {
                EmberMote m = _embers[i];
                if (m.Tr == null || m.Sr == null) continue;

                if (!visible)
                {
                    if (m.Sr.enabled) m.Sr.enabled = false;
                    continue;
                }

                if (!m.Sr.enabled) m.Sr.enabled = true;

                float cycle = Mathf.Repeat((animT + m.Phase) / m.CyclePeriod, 1f);
                float driftAng = m.BaseAngle + Mathf.Sin(animT * 0.8f + m.Phase) * 0.08f;
                float rad = arenaRadius + m.RadiusOffset + Mathf.Cos(animT * 1.1f + m.Phase) * 0.45f;
                float x = altarPos.x + Mathf.Cos(driftAng) * rad;
                float y = altarPos.y + Mathf.Sin(driftAng) * rad + cycle * m.RiseHeight;

                m.Tr.position = new Vector3(x, y, 0f);
                float env = Mathf.Sin(cycle * Mathf.PI);
                m.Tr.localScale = Vector3.one * (m.BaseScale * (0.65f + 0.55f * env));

                Color col;
                if (i % 3 == 0) col = accent;
                else if (duelPhase >= 3 && i % 2 == 0) col = secondary;
                else col = primary;

                m.Sr.color = new Color(col.r, col.g, col.b, env * 0.78f * introGate);
            }
        }

        private static float EaseOutCubic(float t)
        {
            float inv = 1f - Mathf.Clamp01(t);
            return 1f - inv * inv * inv;
        }

        private static float DistancePointToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 0.0001f) return Vector2.Distance(p, a);
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            return Vector2.Distance(p, a + ab * t);
        }
    }
}
