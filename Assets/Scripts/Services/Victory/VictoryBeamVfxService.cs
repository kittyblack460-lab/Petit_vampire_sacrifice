using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Real-time world VFX service for the in-game victory climax ("La lune s'est revelee"):
    /// spawns 10 cascading blood-red sky beams with pulsing crimson ground pools &amp; lunar rune halos,
    /// concentric scarlet shockwaves expanding from the player and Altar, and rising red light embers.
    /// </summary>
    internal sealed class VictoryBeamVfxService
    {
        private const int GroundPoolSortingOrder = -9965;
        private const int GroundRuneSortingOrder = -9962;
        private const int ShockwaveSortingOrder = -9955;
        private const int SkyBeamSortingOrder = 5615;
        private const int RisingEmberSortingOrder = 5625;

        private sealed class BeamSite
        {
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

            Sprite poolSprite = VfxSpriteAtlas.GetCrimsonGroundPoolSprite();
            Sprite beamSprite = VfxSpriteAtlas.GetCrimsonSkyBeamSprite();
            Sprite runeSprite = PixelSpriteFactory.GetRingSprite(
                "victory_crimson_rune_ring",
                64,
                new Color(0.95f, 0.12f, 0.26f, 0.08f),
                new Color(1.00f, 0.42f, 0.48f, 0.92f),
                2.6f);
            Sprite waveSprite = PixelSpriteFactory.GetRingSprite(
                "victory_crimson_shockwave",
                64,
                new Color(0.92f, 0.08f, 0.22f, 0.05f),
                new Color(1.00f, 0.26f, 0.36f, 0.96f),
                3.2f);

            float halfH = cam != null ? cam.orthographicSize : 8.5f;
            float halfW = halfH * (cam != null ? cam.aspect : 1.77f);
            Vector2 viewCenter = cam != null
                ? new Vector2(cam.transform.position.x, cam.transform.position.y)
                : playerPos;

            // 10 cascading beams covering the player, Altar (if nearby), and visible campus floor
            List<Vector2> positions = BuildBeamPositions(playerPos, altarPos, viewCenter, halfW, halfH);
            for (int i = 0; i < positions.Count; i++)
            {
                Vector2 p = positions[i];
                float delay = i == 0 ? 0.0f : Mathf.Min(1.18f, 0.07f + i * 0.115f);
                float baseScale = i == 0 ? 1.48f : UnityEngine.Random.Range(0.92f, 1.32f);
                float tiltDeg = i == 0 ? 0f : UnityEngine.Random.Range(-10.5f, 10.5f);

                BeamSite site = new BeamSite
                {
                    Pos = p,
                    DelaySec = delay,
                    BaseScale = baseScale,
                    TiltDeg = tiltDeg,
                    SwayPhase = i * 1.37f,
                    SwaySpeed = 1.8f + (i % 4) * 0.35f,
                    ImpactFired = false
                };

                site.PoolGo = new GameObject("CrimsonGroundPool_" + i);
                site.PoolGo.transform.SetParent(_root, false);
                site.PoolGo.transform.position = new Vector3(p.x, p.y, 0f);
                site.PoolSr = site.PoolGo.AddComponent<SpriteRenderer>();
                site.PoolSr.sprite = poolSprite;
                site.PoolSr.sortingOrder = GroundPoolSortingOrder;
                site.PoolSr.color = new Color(1f, 1f, 1f, 0f);

                site.RuneGo = new GameObject("CrimsonGroundRune_" + i);
                site.RuneGo.transform.SetParent(_root, false);
                site.RuneGo.transform.position = new Vector3(p.x, p.y, 0f);
                site.RuneSr = site.RuneGo.AddComponent<SpriteRenderer>();
                site.RuneSr.sprite = runeSprite;
                site.RuneSr.sortingOrder = GroundRuneSortingOrder;
                site.RuneSr.color = new Color(1f, 0.60f, 0.66f, 0f);
                CrimsonHdrMaterials.ApplyMagicPulse(site.RuneSr);

                site.BeamGo = new GameObject("CrimsonSkyBeam_" + i);
                site.BeamGo.transform.SetParent(_root, false);
                site.BeamGo.transform.position = new Vector3(p.x, p.y - 0.12f, 0f);
                site.BeamSr = site.BeamGo.AddComponent<SpriteRenderer>();
                site.BeamSr.sprite = beamSprite;
                site.BeamSr.sortingOrder = SkyBeamSortingOrder;
                site.BeamSr.color = new Color(1f, 1f, 1f, 0f);
                CrimsonHdrMaterials.ApplyGlow(site.BeamSr);

                _beams.Add(site);
            }

            // 3 concentric scarlet shockwaves from the player + 1 from the Altar if on/near screen
            AddShockwave(playerPos, 0.00f, 1.35f, 11.5f, new Color(1.00f, 0.24f, 0.36f, 0.92f), waveSprite);
            AddShockwave(playerPos, 0.45f, 1.65f, 15.0f, new Color(0.95f, 0.14f, 0.28f, 0.85f), waveSprite);
            AddShockwave(playerPos, 1.15f, 1.85f, 18.5f, new Color(0.98f, 0.72f, 0.42f, 0.78f), waveSprite);
            if (Vector2.Distance(altarPos, playerPos) > 2.2f && Vector2.Distance(altarPos, viewCenter) < halfW * 1.45f)
            {
                AddShockwave(altarPos, 0.24f, 1.55f, 12.0f, new Color(1.00f, 0.30f, 0.38f, 0.82f), waveSprite);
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
                    if (b.PoolSr != null) b.PoolSr.color = new Color(1f, 1f, 1f, 0f);
                    if (b.RuneSr != null) b.RuneSr.color = new Color(1f, 0.65f, 0.70f, 0f);
                    if (b.BeamSr != null) b.BeamSr.color = new Color(1f, 1f, 1f, 0f);
                    continue;
                }

                if (!b.ImpactFired)
                {
                    b.ImpactFired = true;
                    SpawnEmberBurst(b.Pos, 5);
                }

                float slamT = Mathf.Clamp01(age / 0.24f);
                float slamEase = 1f - Mathf.Pow(1f - slamT, 3f);
                float impactFlash = Mathf.Exp(-age * 5.2f);
                float pulse = 0.84f + 0.16f * Mathf.Sin(_elapsed * (b.SwaySpeed * 2.1f) + b.SwayPhase);
                float flicker = 0.90f + 0.10f * Mathf.Sin(_elapsed * 16.5f + b.SwayPhase * 2.3f);

                if (b.PoolGo != null && b.PoolSr != null)
                {
                    float px = b.BaseScale * (0.45f + 0.68f * slamEase) * (0.94f + 0.08f * pulse);
                    float py = px * 0.78f;
                    b.PoolGo.transform.localScale = new Vector3(px, py, 1f);
                    float pAlpha = Mathf.Clamp01((0.76f * slamEase + 0.24f * impactFlash) * pulse) * masterAlpha;
                    b.PoolSr.color = new Color(1f, 0.92f + 0.08f * impactFlash, 0.92f + 0.08f * impactFlash, pAlpha);
                }

                if (b.RuneGo != null && b.RuneSr != null)
                {
                    float rScale = b.BaseScale * (0.55f + 0.62f * slamEase) * (0.95f + 0.07f * Mathf.Sin(_elapsed * 3.8f + b.SwayPhase));
                    b.RuneGo.transform.localScale = new Vector3(rScale * 1.12f, rScale * 0.64f, 1f);
                    b.RuneGo.transform.Rotate(0f, 0f, dt * (i % 2 == 0 ? 48f : -42f));
                    float rAlpha = Mathf.Clamp01((0.54f + 0.36f * impactFlash) * slamEase) * masterAlpha;
                    b.RuneSr.color = new Color(1.00f, 0.56f + 0.35f * impactFlash, 0.60f + 0.30f * impactFlash, rAlpha);
                }

                if (b.BeamGo != null && b.BeamSr != null)
                {
                    float widthScale = b.BaseScale * (0.68f + 0.48f * impactFlash) * (0.92f + 0.12f * flicker);
                    float heightScale = Mathf.Lerp(2.4f, 1.55f, slamEase) * (1.28f + 0.14f * b.BaseScale);
                    float swayDeg = b.TiltDeg + Mathf.Sin(_elapsed * b.SwaySpeed + b.SwayPhase) * 2.4f;
                    b.BeamGo.transform.localScale = new Vector3(widthScale, heightScale, 1f);
                    b.BeamGo.transform.rotation = Quaternion.Euler(0f, 0f, swayDeg);
                    float bAlpha = Mathf.Clamp01((0.68f * slamEase + 0.32f * impactFlash) * flicker) * masterAlpha;
                    b.BeamSr.color = new Color(1f, 0.88f + 0.12f * impactFlash, 0.90f + 0.10f * impactFlash, bAlpha);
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
            Sprite emberSprite = VfxSpriteAtlas.GetSoftGlowSprite("victory_ember_glow", new Color(1f, 0.24f, 0.34f, 0.95f), 24);
            for (int i = 0; i < count; i++)
            {
                Vector2 offset = new Vector2(UnityEngine.Random.Range(-1.45f, 1.45f), UnityEngine.Random.Range(-0.55f, 0.45f));
                GameObject go = new GameObject("CrimsonEmber");
                go.transform.SetParent(_root, false);
                Vector2 pos = center + offset;
                go.transform.position = new Vector3(pos.x, pos.y, 0f);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = emberSprite;
                sr.sortingOrder = RisingEmberSortingOrder;

                bool goldAccent = UnityEngine.Random.value < 0.22f;
                Color tint = goldAccent
                    ? new Color(1.00f, 0.82f, 0.44f, 0.88f)
                    : new Color(1.00f, 0.22f, 0.34f, 0.92f);

                _embers.Add(new RisingEmber
                {
                    Pos = pos,
                    Vel = new Vector2(UnityEngine.Random.Range(-0.45f, 0.45f), UnityEngine.Random.Range(2.4f, 5.2f)),
                    Age = 0f,
                    MaxLife = UnityEngine.Random.Range(0.75f, 1.55f),
                    Scale = UnityEngine.Random.Range(0.24f, 0.56f),
                    Tint = tint,
                    Go = go,
                    Sr = sr
                });
            }
        }

        private static List<Vector2> BuildBeamPositions(Vector2 playerPos, Vector2 altarPos, Vector2 viewCenter, float halfW, float halfH)
        {
            List<Vector2> pts = new List<Vector2>(10);
            pts.Add(playerPos);

            if (Vector2.Distance(altarPos, playerPos) > 2.6f && Vector2.Distance(altarPos, viewCenter) < halfW * 1.25f)
                pts.Add(altarPos);

            float spanX = Mathf.Max(6.5f, halfW * 0.86f);
            float spanY = Mathf.Max(4.2f, halfH * 0.78f);
            int targetCount = 10;

            for (int i = pts.Count; i < targetCount; i++)
            {
                float ringIndex = i - 1;
                float ang = ringIndex * 2.39996f + UnityEngine.Random.Range(-0.22f, 0.22f);
                float radFrac = Mathf.Lerp(0.38f, 0.96f, (ringIndex % 4) / 3f);
                Vector2 cand = new Vector2(
                    viewCenter.x + Mathf.Cos(ang) * spanX * radFrac,
                    viewCenter.y + Mathf.Sin(ang) * spanY * radFrac);
                cand.x = Mathf.Clamp(cand.x, WorldConfig.BorderPad + 1.2f, WorldConfig.WorldW - WorldConfig.BorderPad - 1.2f);
                cand.y = Mathf.Clamp(cand.y, WorldConfig.BorderPad + 1.2f, WorldConfig.WorldH - WorldConfig.BorderPad - 1.2f);
                pts.Add(cand);
            }
            return pts;
        }
    }
}
