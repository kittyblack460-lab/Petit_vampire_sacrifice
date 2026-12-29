using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Pooled one-shot FX facade: delegates to cohesive sub-services.</summary>
    internal sealed class AtmosphereTransientFx
    {
        private readonly AfterimageFxService _afterimages;
        private readonly TransientParticleFxService _transientParticles;
        private readonly RingFxService _rings;
        private readonly SoulWispFxService _soulWisps;
        private readonly CueFxService _cueFx;

        public AtmosphereTransientFx(AtmosphereContext ctx)
        {
            _afterimages = new AfterimageFxService(ctx);
            _transientParticles = new TransientParticleFxService(ctx);
            _rings = new RingFxService(ctx);
            _soulWisps = new SoulWispFxService(ctx, _transientParticles);
            _cueFx = new CueFxService(ctx);
        }

        public void SpawnAfterimage(Sprite sprite, Vector3 worldPos, bool flipX, Color tint, float duration = 0.24f, int sortingOrder = 0, Vector3? scale = null, float rotZ = 0f, Color? endTint = null)
            => _afterimages.SpawnAfterimage(sprite, worldPos, flipX, tint, duration, sortingOrder, scale, rotZ, endTint);

        public void SpawnSoulWisp(Vector2 startPos, Vector2 targetPos, Color tint)
            => _soulWisps.SpawnSoulWisp(startPos, targetPos, tint);

        internal bool TryGetSoulWisp(int i, out Vector2 pos) => _soulWisps.TryGet(i, out pos);

        public void ClearTransientFx()
        {
            _afterimages.Clear();
            _transientParticles.Clear();
            _rings.Clear();
            _soulWisps.Clear();
            _cueFx.Clear();
        }

        internal void UpdateAfterimages(float dt) => _afterimages.UpdateAfterimages(dt);
        internal void UpdateTransientParticles(float dt) => _transientParticles.UpdateTransientParticles(dt);
        internal void UpdateRings(float dt) => _rings.UpdateRings(dt);
        internal void UpdateSoulWisps(float dt) => _soulWisps.UpdateSoulWisps(dt);
        internal void UpdateCueFx(float dt) => _cueFx.UpdateCueFx(dt);
        internal TransientParticle AcquireParticle() => _transientParticles.Acquire();
        internal void AddTransientParticle(TransientParticle p) => _transientParticles.AddTransientParticle(p);

        internal void SpawnRing(Vector2 pos, string key, Color col, int texSize, float startR, float endR, float duration, float delay, int sortingOrder, float rotSpeed)
            => _rings.SpawnRing(pos, key, col, texSize, startR, endR, duration, delay, sortingOrder, rotSpeed);

        internal void SpawnSoftRing(Vector2 pos, string key, Color col, int texSize, float startR, float endR, float duration, float delay, int sortingOrder, float rotSpeed, float peakAlpha = 0.62f)
            => _rings.SpawnSoftRing(pos, key, col, texSize, startR, endR, duration, delay, sortingOrder, rotSpeed, peakAlpha);

        internal void SpawnCue(Sprite sprite, Vector2 pos, Vector2 travelVel, float startRotDeg, float startScale, float peakScale, float endScale, float rotSpeed, Color startCol, Color endCol, float duration, int sortingOrder)
            => _cueFx.SpawnCue(sprite, pos, travelVel, startRotDeg, startScale, peakScale, endScale, rotSpeed, startCol, endCol, duration, sortingOrder);
    }
}
