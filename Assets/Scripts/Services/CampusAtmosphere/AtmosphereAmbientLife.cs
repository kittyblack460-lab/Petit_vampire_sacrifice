using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Ambient life: lamp fireflies, mist, sakura petals, brazier embers (pooled, zero-GC).</summary>
    internal sealed partial class AtmosphereAmbientLife
    {
        private const int MaxSakuraPetals = AtmosphereLimits.MaxSakuraPetals;
        private const int MaxBrazierEmbers = AtmosphereLimits.MaxBrazierEmbers;
        private const int MaxMistWisps = AtmosphereLimits.MaxMistWisps;

        private readonly AtmosphereContext _ctx;

        private readonly List<LampFirefly> _fireflies = new List<LampFirefly>(32);
        private readonly List<EmitterPoint> _brazierPoints = new List<EmitterPoint>(16);
        private readonly List<EmitterPoint> _cherryTreePoints = new List<EmitterPoint>(16);
        private readonly List<MistWisp> _mistWisps = new List<MistWisp>(MaxMistWisps);
        private readonly List<AmbientParticle> _sakuraPetals = new List<AmbientParticle>(MaxSakuraPetals);
        private readonly List<AmbientParticle> _brazierEmbers = new List<AmbientParticle>(MaxBrazierEmbers);
        private readonly Stack<AmbientParticle> _ambientParticlePool = new Stack<AmbientParticle>(MaxSakuraPetals + MaxBrazierEmbers);

        public AtmosphereAmbientLife(AtmosphereContext ctx)
        {
            _ctx = ctx;
        }

        public void ClearWorldBoundEmitters()
        {
            for (int i = _fireflies.Count - 1; i >= 0; i--)
            {
                if (!_fireflies[i].IsAmbientWanderer)
                {
                    if (_fireflies[i].Sr != null)
                        Object.Destroy(_fireflies[i].Sr.gameObject);
                    _fireflies.RemoveAt(i);
                }
            }
            _brazierPoints.Clear();
            _cherryTreePoints.Clear();
        }

        private AmbientParticle AcquireAmbientParticle()
        {
            return _ambientParticlePool.Count > 0 ? _ambientParticlePool.Pop() : new AmbientParticle();
        }

        private void RecycleAmbientParticle(AmbientParticle p)
        {
            p.Sr = null;
            if (_ambientParticlePool.Count < MaxSakuraPetals + MaxBrazierEmbers)
                _ambientParticlePool.Push(p);
        }

        public void RegisterLampPoint(Vector2 pos)
        {
            _ctx.EnsureContainers();
            Vector2 lanternCenter = pos + new Vector2(0f, 1.55f);
            int order = Mathf.RoundToInt(-pos.y * 100f) + 80;

            for (int i = 0; i < 2; i++)
            {
                SpriteRenderer sr = _ctx.CreateAmbientRenderer("LampFirefly", VfxSpriteAtlas.GetFireflySprite(), order);
                CrimsonHdrMaterials.ApplyGlow(sr);
                float dir = i == 0 ? 1f : -1f;
                LampFirefly ff = new LampFirefly
                {
                    Sr = sr,
                    Anchor = lanternCenter,
                    OrbitRx = Random.Range(0.42f, 0.88f),
                    OrbitRy = Random.Range(0.24f, 0.50f),
                    Angle = Random.Range(0f, Mathf.PI * 2f),
                    AngularSpeed = dir * Random.Range(1.20f, 2.25f),
                    BobSpeed = Random.Range(2.1f, 3.5f),
                    TwinkleSpeed = Random.Range(2.8f, 5.2f),
                    Phase = Random.Range(0f, Mathf.PI * 2f),
                    BaseScale = Random.Range(0.55f, 0.88f),
                    IsAmbientWanderer = false
                };
                sr.transform.position = new Vector3(lanternCenter.x, lanternCenter.y, 0f);
                _fireflies.Add(ff);
            }
        }

        public void RegisterBrazierPoint(Vector2 pos)
        {
            _ctx.EnsureContainers();
            _brazierPoints.Add(new EmitterPoint
            {
                Pos = pos,
                Timer = Random.Range(0.05f, 0.42f)
            });
        }

        public void RegisterCherryTreePoint(Vector2 pos)
        {
            _ctx.EnsureContainers();
            _cherryTreePoints.Add(new EmitterPoint
            {
                Pos = pos,
                Timer = Random.Range(0.1f, 0.80f)
            });
        }

        internal void SpawnInitialMistWisps()
        {
            Sprite mistSprite = VfxSpriteAtlas.GetMistWispSprite();
            Vector2 origin = WorldConfig.PlayerStartPos;

            for (int i = 0; i < MaxMistWisps; i++)
            {
                float depth = Mathf.Lerp(0.65f, 1.35f, i / (float)Mathf.Max(1, MaxMistWisps - 1));
                int order = depth > 1.05f ? 4540 : 4480;
                SpriteRenderer sr = _ctx.CreateAmbientRenderer("MistWisp", mistSprite, order);
                Vector2 pos = new Vector2(
                    Mathf.Clamp(origin.x + Random.Range(-22f, 22f), 3f, WorldConfig.WorldW - 3f),
                    Mathf.Clamp(origin.y + Random.Range(-14f, 14f), 3f, WorldConfig.WorldH - 3f)
                );
                float sx = Random.Range(1.50f, 2.70f) * Mathf.Lerp(0.85f, 1.18f, depth - 0.65f);
                float sy = Random.Range(0.95f, 1.60f) * Mathf.Lerp(0.88f, 1.12f, depth - 0.65f);
                sr.transform.position = new Vector3(pos.x, pos.y, 0f);
                sr.transform.localScale = new Vector3(sx, sy, 1f);

                _mistWisps.Add(new MistWisp
                {
                    Sr = sr,
                    Pos = pos,
                    SpeedX = Random.Range(0.30f, 0.72f) * depth * (i % 3 == 0 ? -0.68f : 1f),
                    BobAmp = Random.Range(0.18f, 0.46f),
                    BobSpeed = Random.Range(0.40f, 0.85f),
                    Phase = Random.Range(0f, Mathf.PI * 2f),
                    BaseAlpha = Random.Range(0.09f, 0.16f),
                    BaseScale = new Vector2(sx, sy),
                    DepthFactor = depth
                });
            }
        }

        internal void SpawnAmbientFireflies()
        {
            Sprite ffSprite = VfxSpriteAtlas.GetFireflySprite();
            Vector2 center = WorldConfig.AltarPos;

            for (int i = 0; i < 10; i++)
            {
                SpriteRenderer sr = _ctx.CreateAmbientRenderer("AmbientFirefly", ffSprite, 4300);
                Vector2 anchor = new Vector2(
                    Mathf.Clamp(center.x + Random.Range(-19f, 19f), 6f, WorldConfig.WorldW - 6f),
                    Mathf.Clamp(center.y + Random.Range(-14f, 14f), 6f, WorldConfig.WorldH - 6f)
                );
                sr.transform.position = new Vector3(anchor.x, anchor.y, 0f);

                _fireflies.Add(new LampFirefly
                {
                    Sr = sr,
                    Anchor = anchor,
                    OrbitRx = Random.Range(1.05f, 2.35f),
                    OrbitRy = Random.Range(0.70f, 1.55f),
                    Angle = Random.Range(0f, Mathf.PI * 2f),
                    AngularSpeed = (Random.value < 0.5f ? 1f : -1f) * Random.Range(0.50f, 1.15f),
                    BobSpeed = Random.Range(1.3f, 2.4f),
                    TwinkleSpeed = Random.Range(2.0f, 3.8f),
                    Phase = Random.Range(0f, Mathf.PI * 2f),
                    BaseScale = Random.Range(0.55f, 0.92f),
                    IsAmbientWanderer = true,
                    WanderVel = Random.insideUnitCircle.normalized * Random.Range(0.32f, 0.72f)
                });
            }
        }
    }
}
