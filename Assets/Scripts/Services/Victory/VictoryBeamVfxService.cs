using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Real-time world VFX service for the in-game victory climax ("La lune s'est revelee"):
    /// spawns 6 well-spaced sky beams (1 moonlit silver-gold hero spotlight + 5 soft royal amethyst-crimson
    /// flanking beams), gold-and-silver shockwaves, and rising golden/lunar light embers.
    /// </summary>
    internal sealed class VictoryBeamVfxService
    {
        private const int GroundPoolSortingOrder = -9965;
        private const int GroundRuneSortingOrder = -9962;
        private const int ShockwaveSortingOrder = -9955;
        private const int SkyBeamSortingOrder = 5560;
        private const int RisingEmberSortingOrder = 5602;

        private static Sprite _volumetricBeamSprite;

        private sealed class BeamSite
        {
            public bool IsHero;
            public Color BaseTint;
            public Vector2 Pos;
            public float DelaySec;
            public float BaseScale;
            public float TiltDeg;
            public float SwayPhase;
            public float SwaySpeed;
            public bool ImpactFired;
            public GameObject PoolGo;
            public SpriteRenderer PoolSr;
            public GameObject RuneGo;
            public SpriteRenderer RuneSr;
            public GameObject BeamGo;
            public SpriteRenderer BeamSr;
        }

        private sealed class ShockwaveRing
        {
            public Vector2 Center;
            public float DelaySec;
            public float Duration;
            public float MaxScale;
            public Color Tint;
            public GameObject Go;
            public SpriteRenderer Sr;
        }

        private sealed class RisingEmber
        {
            public Vector2 Pos;
            public Vector2 Vel;
            public float Age;
            public float MaxLife;
            public float Scale;
            public Color Tint;
            public GameObject Go;
            public SpriteRenderer Sr;
        }

        private Transform _root;
        private readonly List<BeamSite> _beams = new List<BeamSite>();
        private readonly List<ShockwaveRing> _waves = new List<ShockwaveRing>();
        private readonly List<RisingEmber> _embers = new List<RisingEmber>();

        private float _elapsed;
        private float _emberAccum;
        private bool _active;

        public bool IsActive => _active;

        public void Begin(Transform parentHost, Vector2 playerPos, Vector2 altarPos, Camera cam)
        {
            Cleanup();

            GameObject rootGo = new GameObject("VictoryMoonBeamsVfx");
            if (parentHost != null)
                rootGo.transform.SetParent(parentHost, false);
            _root = rootGo.transform;
            _elapsed = 0f;
            _emberAccum = 0f;
            _active = true;

            Sprite poolSprite = VfxSpriteAtlas.GetSoftGlowSprite("victory_royal_pool_white", Color.white, 64);
            Sprite beamSprite = GetVolumetricBeamSprite();
            Sprite runeSprite = PixelSpriteFactory.GetRingSprite(
                "victory_royal_rune_ring",
                64,
                new Color(0.96f, 0.88f, 0.64f, 0.05f),
                new Color(1.00f, 0.94f, 0.76f, 0.86f),
                2.4f);
            Sprite waveSprite = PixelSpriteFactory.GetRingSprite(
                "victory_royal_shockwave",
                64,
                new Color(0.96f, 0.92f, 0.76f, 0.04f),
                new Color(1.00f, 0.96f, 0.84f, 0.92f),
                2.8f);

            float halfH = cam != null ? cam.orthographicSize : 8.5f;
            float halfW = halfH * (cam != null ? cam.aspect : 1.77f);
            Vector2 viewCenter = cam != null
                ? new Vector2(cam.transform.position.x, cam.transform.position.y)
                : playerPos;

            // 6 well-spaced beams: 1 moonlit silver-gold hero spotlight + 5 royal amethyst-crimson flanking beams
            List<Vector2> positions = BuildBeamPositions(playerPos, altarPos, viewCenter, halfW, halfH);
            for (int i = 0; i < positions.Count; i++)
            {
                bool isHero = (i == 0);
                Vector2 p = positions[i];
                float delay = isHero ? 0.0f : Mathf.Min(0.95f, 0.12f + i * 0.14f);
                float baseScale = isHero ? 1.38f : UnityEngine.Random.Range(0.90f, 1.18f);
                float tiltDeg = isHero ? 0f : UnityEngine.Random.Range(-8.5f, 8.5f);
                Color baseTint = isHero
                    ? new Color(1.00f, 0.94f, 0.78f, 1f)
                    : Color.Lerp(
                        new Color(0.56f, 0.18f, 0.62f, 1f),
                        new Color(0.82f, 0.16f, 0.38f, 1f),
                        (i % 2 == 0) ? 0.38f : 0.68f);

                BeamSite site = new BeamSite
                {
                    IsHero = isHero,
                    BaseTint = baseTint,
                    Pos = p,
                    DelaySec = delay,
                    BaseScale = baseScale,
                    TiltDeg = tiltDeg,
                    SwayPhase = i * 1.37f,
                    SwaySpeed = 1.6f + (i % 4) * 0.30f,
                    ImpactFired = false
                };

                site.PoolGo = new GameObject("VictoryGroundPool_" + i);
                site.PoolGo.transform.SetParent(_root, false);
                site.PoolGo.transform.position = new Vector3(p.x, p.y, 0f);
                site.PoolSr = site.PoolGo.AddComponent<SpriteRenderer>();
                site.PoolSr.sprite = poolSprite;
                site.PoolSr.sortingOrder = GroundPoolSortingOrder;
                site.PoolSr.color = new Color(baseTint.r, baseTint.g, baseTint.b, 0f);

                site.RuneGo = new GameObject("VictoryGroundRune_" + i);
                site.RuneGo.transform.SetParent(_root, false);
                site.RuneGo.transform.position = new Vector3(p.x, p.y, 0f);
                site.RuneSr = site.RuneGo.AddComponent<SpriteRenderer>();
                site.RuneSr.sprite = runeSprite;
                site.RuneSr.sortingOrder = GroundRuneSortingOrder;
                site.RuneSr.color = new Color(baseTint.r, baseTint.g, baseTint.b, 0f);
                CrimsonHdrMaterials.ApplyMagicPulse(site.RuneSr);

                site.BeamGo = new GameObject("VictorySkyBeam_" + i);
                site.BeamGo.transform.SetParent(_root, false);
                site.BeamGo.transform.position = new Vector3(p.x, p.y - 0.12f, 0f);
                site.BeamSr = site.BeamGo.AddComponent<SpriteRenderer>();
                site.BeamSr.sprite = beamSprite;
                site.BeamSr.sortingOrder = SkyBeamSortingOrder;
                site.BeamSr.color = new Color(baseTint.r, baseTint.g, baseTint.b, 0f);
                CrimsonHdrMaterials.ApplyGlow(site.BeamSr);

                _beams.Add(site);
            }

            // 3 concentric gold-and-silver shockwaves from the player + 1 from the Altar if on/near screen
            AddShockwave(playerPos, 0.00f, 1.35f, 11.5f, new Color(0.99f, 0.86f, 0.44f, 0.58f), waveSprite);
            AddShockwave(playerPos, 0.45f, 1.65f, 15.0f, new Color(0.92f, 0.95f, 1.00f, 0.50f), waveSprite);
            AddShockwave(playerPos, 1.15f, 1.85f, 18.5f, new Color(0.95f, 0.80f, 0.45f, 0.46f), waveSprite);
            if (Vector2.Distance(altarPos, playerPos) > 2.2f && Vector2.Distance(altarPos, viewCenter) < halfW * 1.45f)
            {
                AddShockwave(altarPos, 0.24f, 1.55f, 12.0f, new Color(0.96f, 0.91f, 0.72f, 0.44f), waveSprite);
            }
        }

        public void Tick(float dt, float fadeOutMul)
        {
            if (!_active || _root == null) return;
            _elapsed += dt;
            float masterAlpha = Mathf.Clamp01(fadeOutMul);

            // 1. Update cascading beams & ground pools
            for (int i = 0; i < _beams.Count; i++)
            {
                BeamSite b = _beams[i];
                float age = _elapsed - b.DelaySec;
                if (age < 0f)
                {
                    if (b.PoolSr != null) b.PoolSr.color = new Color(b.BaseTint.r, b.BaseTint.g, b.BaseTint.b, 0f);
                    if (b.RuneSr != null) b.RuneSr.color = new Color(b.BaseTint.r, b.BaseTint.g, b.BaseTint.b, 0f);
                    if (b.BeamSr != null) b.BeamSr.color = new Color(b.BaseTint.r, b.BaseTint.g, b.BaseTint.b, 0f);
                    continue;
                }

                if (!b.ImpactFired)
                {
                    b.ImpactFired = true;
                    SpawnEmberBurst(b.Pos, b.IsHero ? 6 : 4);
                }

                float slamT = Mathf.Clamp01(age / 0.24f);
                float slamEase = 1f - Mathf.Pow(1f - slamT, 3f);
                float impactFlash = Mathf.Exp(-age * 5.2f);
                float pulse = 0.84f + 0.16f * Mathf.Sin(_elapsed * (b.SwaySpeed * 2.1f) + b.SwayPhase);
                float flicker = 0.92f + 0.08f * Mathf.Sin(_elapsed * 14.5f + b.SwayPhase * 2.3f);

                if (b.PoolGo != null && b.PoolSr != null)
                {
                    float px = b.BaseScale * (0.85f + 1.15f * slamEase) * (0.94f + 0.08f * pulse);
                    float py = px * 0.68f;
                    b.PoolGo.transform.localScale = new Vector3(px, py, 1f);
                    float pAlpha = b.IsHero
                        ? Mathf.Clamp01((0.30f * slamEase + 0.06f * impactFlash) * pulse) * masterAlpha
                        : Mathf.Clamp01((0.24f * slamEase + 0.08f * impactFlash) * pulse) * masterAlpha;
                    b.PoolSr.color = new Color(b.BaseTint.r, b.BaseTint.g, b.BaseTint.b, pAlpha);
                }

                if (b.RuneGo != null && b.RuneSr != null)
                {
                    float rScale = b.BaseScale * (0.55f + 0.62f * slamEase) * (0.95f + 0.07f * Mathf.Sin(_elapsed * 3.8f + b.SwayPhase));
                    b.RuneGo.transform.localScale = new Vector3(rScale * 1.12f, rScale * 0.64f, 1f);
                    b.RuneGo.transform.Rotate(0f, 0f, dt * (i % 2 == 0 ? 44f : -38f));
                    float rAlpha = b.IsHero
                        ? Mathf.Clamp01((0.34f + 0.14f * impactFlash) * slamEase) * masterAlpha
                        : Mathf.Clamp01((0.24f + 0.10f * impactFlash) * slamEase) * masterAlpha;
                    Color runeCol = b.IsHero
                        ? new Color(1.00f, 0.94f, 0.76f, rAlpha)
                        : new Color(
                            Mathf.Lerp(b.BaseTint.r, 0.96f, 0.35f),
                            Mathf.Lerp(b.BaseTint.g, 0.80f, 0.35f),
                            Mathf.Lerp(b.BaseTint.b, 0.88f, 0.35f),
                            rAlpha);
                    b.RuneSr.color = runeCol;
                }

                if (b.BeamGo != null && b.BeamSr != null)
                {
                    float widthScale = b.BaseScale * (0.64f + 0.36f * impactFlash) * (0.94f + 0.08f * flicker);
                    float heightScale = Mathf.Lerp(2.3f, 1.52f, slamEase) * (1.24f + 0.14f * b.BaseScale);
                    float swayDeg = b.TiltDeg + Mathf.Sin(_elapsed * b.SwaySpeed + b.SwayPhase) * 2.1f;
                    b.BeamGo.transform.localScale = new Vector3(widthScale, heightScale, 1f);
                    b.BeamGo.transform.rotation = Quaternion.Euler(0f, 0f, swayDeg);
                    float bAlpha = b.IsHero
                        ? Mathf.Clamp01((0.46f * slamEase + 0.14f * impactFlash) * flicker) * masterAlpha
                        : Mathf.Clamp01((0.26f * slamEase + 0.08f * impactFlash) * flicker) * masterAlpha;
                    b.BeamSr.color = new Color(b.BaseTint.r, b.BaseTint.g, b.BaseTint.b, bAlpha);
                }
            }

            // 2. Update expanding scarlet shockwaves
            for (int i = 0; i < _waves.Count; i++)
            {
                ShockwaveRing w = _waves[i];
                if (w.Go == null || w.Sr == null) continue;
                float age = _elapsed - w.DelaySec;
                if (age < 0f || age > w.Duration)
                {
                    w.Sr.color = new Color(w.Tint.r, w.Tint.g, w.Tint.b, 0f);
                    continue;
                }
                float u = Mathf.Clamp01(age / w.Duration);
                float ease = 1f - Mathf.Pow(1f - u, 2.4f);
                float sc = Mathf.Lerp(0.45f, w.MaxScale, ease);
                w.Go.transform.localScale = new Vector3(sc, sc * 0.66f, 1f);
                float alpha = w.Tint.a * Mathf.Pow(1f - u, 1.35f) * masterAlpha;
                w.Sr.color = new Color(w.Tint.r, w.Tint.g, w.Tint.b, alpha);
            }

            // 3. Spawn & animate ascending crimson light embers from active ground pools
            _emberAccum += dt;
            if (_emberAccum >= 0.045f && _embers.Count < 72 && masterAlpha > 0.15f)
            {
                _emberAccum = 0f;
                int activeCount = 0;
                for (int i = 0; i < _beams.Count; i++)
                    if (_beams[i].ImpactFired) activeCount++;
                if (activeCount > 0)
                {
                    int pick = UnityEngine.Random.Range(0, activeCount);
                    for (int i = 0; i < _beams.Count; i++)
                    {
                        if (!_beams[i].ImpactFired) continue;
                        if (pick-- == 0)
                        {
                            SpawnEmberBurst(_beams[i].Pos, 1);
                            break;
                        }
                    }
                }
            }

            for (int i = _embers.Count - 1; i >= 0; i--)
            {
                RisingEmber em = _embers[i];
                em.Age += dt;
                if (em.Age >= em.MaxLife || em.Go == null || em.Sr == null)
                {
                    if (em.Go != null) Object.Destroy(em.Go);
                    _embers.RemoveAt(i);
                    continue;
                }
                float u = em.Age / em.MaxLife;
                em.Pos += em.Vel * dt;
                em.Pos.x += Mathf.Sin(_elapsed * 6.5f + i * 1.9f) * 0.45f * dt;
                em.Go.transform.position = new Vector3(em.Pos.x, em.Pos.y, 0f);
                float sc = em.Scale * (1f - 0.38f * u);
                em.Go.transform.localScale = new Vector3(sc, sc * 1.45f, 1f);
                float a = Mathf.Sin(u * Mathf.PI) * em.Tint.a * masterAlpha;
                em.Sr.color = new Color(em.Tint.r, em.Tint.g, em.Tint.b, a);
            }
        }

        public void Cleanup()
        {
            _active = false;
            _beams.Clear();
            _waves.Clear();
            _embers.Clear();
            if (_root != null)
            {
                Object.Destroy(_root.gameObject);
                _root = null;
            }
        }

        private void AddShockwave(Vector2 center, float delaySec, float duration, float maxScale, Color tint, Sprite sprite)
        {
            GameObject go = new GameObject("CrimsonShockwave_" + _waves.Count);
            go.transform.SetParent(_root, false);
            go.transform.position = new Vector3(center.x, center.y, 0f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = ShockwaveSortingOrder;
            sr.color = new Color(tint.r, tint.g, tint.b, 0f);

            _waves.Add(new ShockwaveRing
            {
                Center = center,
                DelaySec = delaySec,
                Duration = duration,
                MaxScale = maxScale,
                Tint = tint,
                Go = go,
                Sr = sr
            });
        }

        private void SpawnEmberBurst(Vector2 center, int count)
        {
            if (_root == null) return;
            Sprite emberSprite = VfxSpriteAtlas.GetSoftGlowSprite("victory_ember_white", new Color(1f, 1f, 1f, 0.95f), 24);
            for (int i = 0; i < count; i++)
            {
                Vector2 offset = new Vector2(UnityEngine.Random.Range(-1.45f, 1.45f), UnityEngine.Random.Range(-0.55f, 0.45f));
                GameObject go = new GameObject("VictoryEmber");
                go.transform.SetParent(_root, false);
                Vector2 pos = center + offset;
                go.transform.position = new Vector3(pos.x, pos.y, 0f);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = emberSprite;
                sr.sortingOrder = RisingEmberSortingOrder;

                float roll = UnityEngine.Random.value;
                Color tint;
                if (roll < 0.30f)
                    tint = new Color(0.992f, 0.878f, 0.278f, 0.88f); // #fde047 warm bright gold
                else if (roll < 0.60f)
                    tint = new Color(0.949f, 0.800f, 0.447f, 0.86f); // #f2cc72 antique royal gold
                else if (roll < 0.80f)
                    tint = new Color(0.94f, 0.96f, 1.00f, 0.82f);    // moonlit silver
                else
                    tint = new Color(0.84f, 0.26f, 0.54f, 0.80f);    // royal amethyst-crimson

                _embers.Add(new RisingEmber
                {
                    Pos = pos,
                    Vel = new Vector2(UnityEngine.Random.Range(-0.45f, 0.45f), UnityEngine.Random.Range(2.4f, 5.2f)),
                    Age = 0f,
                    MaxLife = UnityEngine.Random.Range(0.75f, 1.55f),
                    Scale = UnityEngine.Random.Range(0.24f, 0.54f),
                    Tint = tint,
                    Go = go,
                    Sr = sr
                });
            }
        }

        private static Sprite GetVolumetricBeamSprite()
        {
            if (_volumetricBeamSprite != null) return _volumetricBeamSprite;

            const int w = 64;
            const int h = 160;
            Texture2D tex = PixelDraw.CreateBlank(w, h, FilterMode.Bilinear);

            for (int y = 0; y < h; y++)
            {
                float tUp = (y + 0.5f) / h;
                float baseFade = Mathf.Clamp01(tUp / 0.08f);
                float topFade = Mathf.Pow(Mathf.Clamp01((1f - tUp) / 0.88f), 0.72f);
                float vFade = baseFade * (0.18f + 0.82f * topFade);
                float halfW = Mathf.Lerp(w * 0.24f, w * 0.44f, Mathf.Pow(tUp, 0.85f));

                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs((x + 0.5f) - w * 0.5f);
                    float nx = dx / Mathf.Max(1f, halfW);
                    if (nx >= 1f) continue;

                    float edgeSoft = Mathf.Pow(1f - nx * nx, 1.9f);
                    float coreBeam = Mathf.Exp(-nx * nx * 11.0f);
                    float groundBloom = Mathf.Exp(-tUp * 4.5f) * Mathf.Exp(-nx * nx * 3.5f);
                    float lum = Mathf.Clamp01(0.78f + 0.22f * (coreBeam + groundBloom * 0.5f));
                    float alpha = Mathf.Clamp01((edgeSoft * 0.60f + coreBeam * 0.52f + groundBloom * 0.30f) * vFade);
                    tex.SetPixel(x, y, new Color(lum, lum, lum, alpha));
                }
            }

            _volumetricBeamSprite = PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.04f));
            return _volumetricBeamSprite;
        }

        private static List<Vector2> BuildBeamPositions(Vector2 playerPos, Vector2 altarPos, Vector2 viewCenter, float halfW, float halfH)
        {
            const int targetCount = 6;
            List<Vector2> pts = new List<Vector2>(targetCount);
            pts.Add(playerPos);

            if (Vector2.Distance(altarPos, playerPos) > 3.2f && Vector2.Distance(altarPos, viewCenter) < halfW * 1.25f)
                pts.Add(altarPos);

            float spanX = Mathf.Max(6.5f, halfW * 0.84f);
            float spanY = Mathf.Max(4.2f, halfH * 0.76f);
            int flankNeeded = targetCount - pts.Count;

            for (int k = 0; k < flankNeeded; k++)
            {
                float ang = (k / (float)Mathf.Max(1, flankNeeded)) * Mathf.PI * 2f + 0.32f + UnityEngine.Random.Range(-0.18f, 0.18f);
                float radFrac = Mathf.Lerp(0.64f, 0.90f, (k % 2 == 0) ? 0.25f : 0.85f);
                Vector2 cand = new Vector2(
                    viewCenter.x + Mathf.Cos(ang) * spanX * radFrac,
                    viewCenter.y + Mathf.Sin(ang) * spanY * radFrac);

                Vector2 away = cand - playerPos;
                if (away.magnitude < 3.6f)
                    cand = playerPos + (away.sqrMagnitude > 0.01f ? away.normalized : new Vector2(Mathf.Cos(ang), Mathf.Sin(ang))) * 3.8f;

                cand.x = Mathf.Clamp(cand.x, WorldConfig.BorderPad + 1.2f, WorldConfig.WorldW - WorldConfig.BorderPad - 1.2f);
                cand.y = Mathf.Clamp(cand.y, WorldConfig.BorderPad + 1.2f, WorldConfig.WorldH - WorldConfig.BorderPad - 1.2f);
                pts.Add(cand);
            }
            return pts;
        }
    }
}
