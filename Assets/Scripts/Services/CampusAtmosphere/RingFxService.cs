using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Owns pooled expanding ring FX with cubic ease-out expansion and crisp alpha decay.</summary>
    internal sealed class RingFxService
    {
        private const int MaxRings = AtmosphereLimits.MaxRings;

        private readonly AtmosphereContext _ctx;
        private readonly List<ExpandingRingFx> _rings = new List<ExpandingRingFx>(MaxRings);
        private readonly Stack<ExpandingRingFx> _pool = new Stack<ExpandingRingFx>(MaxRings);

        public RingFxService(AtmosphereContext ctx)
        {
            _ctx = ctx;
        }

        internal void UpdateRings(float dt)
        {
            for (int i = _rings.Count - 1; i >= 0; i--)
            {
                ExpandingRingFx r = _rings[i];
                if (r.Sr == null)
                {
                    Recycle(r);
                    _rings.RemoveAt(i);
                    continue;
                }

                if (r.Delay > 0f)
                {
                    r.Delay -= dt;
                    r.Sr.enabled = false;
                    continue;
                }

                r.Sr.enabled = true;
                r.Life -= dt;
                if (r.Life <= 0f)
                {
                    _ctx.ReleaseTransientRenderer(r.Sr);
                    Recycle(r);
                    _rings.RemoveAt(i);
                    continue;
                }

                float t = 1f - (r.Life / r.MaxLife);
                bool contracting = r.StartRadius > r.EndRadius;
                float eased;
                if (contracting)
                {
                    // Quadratic ease-in radius: gathers momentum into a crisp implosion snap
                    eased = t * t;
                }
                else
                {
                    // Cubic ease-out radius: snappy pop outward, graceful deceleration
                    float omt = 1f - t;
                    eased = 1f - omt * omt * omt;
                }

                float radius = Mathf.Lerp(r.StartRadius, r.EndRadius, eased);
                r.Sr.transform.localScale = Vector3.one * radius;
                if (Mathf.Abs(r.RotSpeed) > 0.01f)
                    r.Sr.transform.Rotate(0f, 0f, r.RotSpeed * dt);

                if (contracting)
                {
                    // Fast fade-in -> sharp bright implosion peak -> clean snap-out
                    float alpha;
                    if (t < 0.22f)
                    {
                        float u = t / 0.22f;
                        alpha = Mathf.Lerp(0.05f, 0.82f, u * (2f - u));
                    }
                    else if (t < 0.82f)
                    {
                        float u = (t - 0.22f) / 0.60f;
                        alpha = Mathf.Lerp(0.82f, 1.0f, u * u);
                    }
                    else
                    {
                        float u = (t - 0.82f) / 0.18f;
                        alpha = 1f - u * u;
                    }

                    Color col = r.StartColor;
                    col.a = r.StartColor.a * Mathf.Clamp01(alpha);
                    r.Sr.color = col;
                }
                else
                {
                    // Hold crisp brightness early, then fade cleanly
                    float fadeT = t < 0.25f ? t * 0.35f : 0.0875f + ((t - 0.25f) / 0.75f) * 0.9125f;
                    r.Sr.color = Color.Lerp(r.StartColor, r.EndColor, fadeT);
                }
            }
        }

        internal void SpawnRing(Vector2 pos, string key, Color col, int texSize, float startR, float endR, float duration, float delay, int sortingOrder, float rotSpeed)
        {
            SpawnRingInternal(pos, key, col, texSize, startR, endR, duration, delay, sortingOrder, rotSpeed, 1f, true);
        }

        internal void SpawnSoftRing(Vector2 pos, string key, Color col, int texSize, float startR, float endR, float duration, float delay, int sortingOrder, float rotSpeed, float peakAlpha = 0.62f)
        {
            SpawnRingInternal(pos, key, col, texSize, startR, endR, duration, delay, sortingOrder, rotSpeed, Mathf.Clamp01(peakAlpha), false);
        }

        // Sacrifice, morsure et amelioration ; l'Ascension garde ses anneaux
        private static bool IsRitualRing(string key)
        {
            return key.StartsWith("sac_", System.StringComparison.Ordinal)
                || key.StartsWith("bite_", System.StringComparison.Ordinal)
                || key.StartsWith("upgrade_", System.StringComparison.Ordinal);
        }

        private void SpawnRingInternal(Vector2 pos, string key, Color col, int texSize, float startR, float endR, float duration, float delay, int sortingOrder, float rotSpeed, float peakAlpha, bool useHdrPulse)
        {
            if (_rings.Count >= MaxRings)
            {
                ExpandingRingFx oldest = _rings[0];
                _ctx.ReleaseTransientRenderer(oldest.Sr);
                Recycle(oldest);
                _rings.RemoveAt(0);
            }

            Sprite sp = useHdrPulse
                ? VfxSpriteAtlas.GetShockwaveRingSprite(key, col, texSize)
                : VfxSpriteAtlas.GetDelicateSingleRingSprite(key, col, texSize);
            Color tint = Color.white;
            if (EnvArtV2.WorldActive && IsRitualRing(key))
                sp = AltarVisualService.GetWaveSprite(sp, col, out tint);
            SpriteRenderer sr = _ctx.AcquireTransientRenderer("RingFx", sp, sortingOrder);
            if (useHdrPulse)
                CrimsonHdrMaterials.ApplyMagicPulse(sr);
            sr.transform.position = new Vector3(pos.x, pos.y, 0f);
            sr.transform.localScale = Vector3.one * startR;
            Color startCol = new Color(tint.r, tint.g, tint.b, peakAlpha);
            sr.color = startR > endR ? new Color(tint.r, tint.g, tint.b, 0.05f * peakAlpha) : startCol;
            sr.enabled = delay <= 0f;

            ExpandingRingFx fx = _pool.Count > 0 ? _pool.Pop() : new ExpandingRingFx();
            fx.Sr = sr;
            fx.StartRadius = startR;
            fx.EndRadius = endR;
            float dur = Mathf.Max(0.08f, duration);
            fx.Life = dur;
            fx.MaxLife = dur;
            fx.Delay = Mathf.Max(0f, delay);
            fx.RotSpeed = rotSpeed;
            fx.StartColor = startCol;
            fx.EndColor = new Color(tint.r, tint.g, tint.b, 0f);
            _rings.Add(fx);
        }

        internal void Clear()
        {
            for (int i = 0; i < _rings.Count; i++)
            {
                _ctx.ReleaseTransientRenderer(_rings[i].Sr);
                Recycle(_rings[i]);
            }
            _rings.Clear();
        }

        private void Recycle(ExpandingRingFx fx)
        {
            fx.Sr = null;
            if (_pool.Count < MaxRings) _pool.Push(fx);
        }
    }
}
