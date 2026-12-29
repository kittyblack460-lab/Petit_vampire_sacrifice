using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Owns pooled soul wisp FX with organic Bezier flutter, velocity stretch, and arrival pop.</summary>
    internal sealed class SoulWispFxService
    {
        private const int MaxSoulWisps = AtmosphereLimits.MaxSoulWisps;

        private readonly AtmosphereContext _ctx;
        private readonly TransientParticleFxService _particles;
        private readonly List<SoulWispFx> _soulWisps = new List<SoulWispFx>(MaxSoulWisps);
        private readonly Stack<SoulWispFx> _pool = new Stack<SoulWispFx>(MaxSoulWisps);

        public SoulWispFxService(AtmosphereContext ctx, TransientParticleFxService particles)
        {
            _ctx = ctx;
            _particles = particles;
        }

        internal void SpawnSoulWisp(Vector2 startPos, Vector2 targetPos, Color tint)
        {
            _ctx.EnsureContainers();

            if (_soulWisps.Count >= MaxSoulWisps)
            {
                SoulWispFx oldest = _soulWisps[0];
                _ctx.ReleaseTransientRenderer(oldest.Sr);
                Recycle(oldest);
                _soulWisps.RemoveAt(0);
            }

            Vector2 mid = (startPos + targetPos) * 0.5f;
            Vector2 delta = targetPos - startPos;
            Vector2 perp = delta.sqrMagnitude > 0.001f
                ? new Vector2(-delta.y, delta.x).normalized
                : Vector2.right;
            float arcSide = Random.value < 0.5f ? -1f : 1f;
            float bow = Mathf.Clamp(delta.magnitude * 0.44f, 1.15f, 3.8f);
            Vector2 control = mid + perp * (arcSide * bow) + Vector2.up * Random.Range(0.85f, 2.15f);

            Color resolvedTint = new Color(tint.r, tint.g, tint.b, 1f);
            SpriteRenderer sr = _ctx.AcquireTransientRenderer("SoulWisp", VfxSpriteAtlas.GetSoulWispSprite(), 5720);
            CrimsonHdrMaterials.ApplyMagicPulse(sr);
            sr.transform.position = new Vector3(startPos.x, startPos.y, 0f);
            sr.color = resolvedTint;

            SoulWispFx fx = _pool.Count > 0 ? _pool.Pop() : new SoulWispFx();
            fx.Sr = sr;
            fx.StartPos = startPos;
            fx.ControlPos = control;
            fx.TargetPos = targetPos;
            fx.Tint = resolvedTint;
            fx.Elapsed = 0f;
            fx.Duration = Random.Range(0.52f, 0.74f);
            fx.TrailAccum = 0f;
            fx.BaseScale = Random.Range(0.88f, 1.18f);
            fx.Phase = Random.Range(0f, Mathf.PI * 2f);
            _soulWisps.Add(fx);
        }

        internal void UpdateSoulWisps(float dt)
        {
            for (int i = _soulWisps.Count - 1; i >= 0; i--)
            {
                SoulWispFx w = _soulWisps[i];
                if (w.Sr == null)
                {
                    Recycle(w);
                    _soulWisps.RemoveAt(i);
                    continue;
                }

                w.Elapsed += dt;
                float t = Mathf.Clamp01(w.Elapsed / w.Duration);
                // Accelerating pull-in toward target (smooth ease-in-out weighted toward arrival snap)
                float eased = t * t * (2.6f - 1.6f * t);

                // Quadratic Bezier position & tangent
                float omt = 1f - eased;
                Vector2 pos = omt * omt * w.StartPos
                            + 2f * omt * eased * w.ControlPos
                            + eased * eased * w.TargetPos;
                Vector2 tangent = 2f * omt * (w.ControlPos - w.StartPos)
                                + 2f * eased * (w.TargetPos - w.ControlPos);

                // Organic sinuous flutter perpendicular to travel, tapering smoothly at start & end
                float flutterEnvelope = Mathf.Sin(t * Mathf.PI);
                if (tangent.sqrMagnitude > 0.001f)
                {
                    Vector2 tNorm = tangent.normalized;
                    Vector2 perp = new Vector2(-tNorm.y, tNorm.x);
                    pos += perp * (Mathf.Sin(w.Elapsed * 14f + w.Phase) * 0.24f * flutterEnvelope);

                    float ang = Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg + 90f;
                    w.Sr.transform.localRotation = Quaternion.Euler(0f, 0f, ang);
                }

                w.Sr.transform.position = new Vector3(pos.x, pos.y, 0f);

                float pulse = 1f + Mathf.Sin(w.Elapsed * 20f + w.Phase) * 0.14f;
                float scale = w.BaseScale * pulse * Mathf.Lerp(0.92f, 0.52f, eased);
                float stretchY = 1f + flutterEnvelope * 0.28f;
                w.Sr.transform.localScale = new Vector3(scale / Mathf.Sqrt(stretchY), scale * stretchY, 1f);

                // Brightens toward white-hot core just before impact
                Color c = Color.Lerp(w.Tint, Color.white, Mathf.Pow(t, 2.2f) * 0.55f);
                c.a = Mathf.Clamp01(1.18f - t * 0.35f);
                w.Sr.color = c;

                // Trailing luminous motes along the Bezier arc
                w.TrailAccum += dt;
                if (w.TrailAccum >= 0.11f && t < 0.88f)
                {
                    w.TrailAccum = 0f;
                    TransientParticle trail = _particles.Acquire();
                    trail.Sr = _ctx.AcquireTransientRenderer("WispTrail", VfxSpriteAtlas.GetSparkleSprite(0), 5710);
                    trail.Kind = TransientKind.Sparkle;
                    trail.ScaleMode = ScaleCurve.EaseOut;
                    trail.Pos = pos;
                    trail.Vel = Vector2.up * 0.48f - tangent.normalized * 0.45f;
                    trail.Drag = 2.4f;
                    trail.Life = 0.28f;
                    trail.MaxLife = 0.28f;
                    trail.StartScale = 0.52f;
                    trail.EndScale = 0.10f;
                    trail.TwinkleSpeed = 24f;
                    trail.TwinkleAmp = 0.35f;
                    trail.UseMidColor = true;
                    trail.StartColor = Color.Lerp(w.Tint, Color.white, 0.4f);
                    trail.MidColor = w.Tint;
                    trail.EndColor = PixelDraw.Alpha(w.Tint, 0f);
                    _particles.AddTransientParticle(trail);
                }

                if (t >= 1f)
                {
                    // Arrival glint pop + 2 radial spark needles
                    TransientParticle arrive = _particles.Acquire();
                    arrive.Sr = _ctx.AcquireTransientRenderer("WispArrive", VfxSpriteAtlas.GetSparkleSprite(1), 5730);
                    arrive.Kind = TransientKind.Sparkle;
                    arrive.ScaleMode = ScaleCurve.PopOut;
                    arrive.Pos = w.TargetPos;
                    arrive.Vel = Vector2.up * 0.55f;
                    arrive.Drag = 3.2f;
                    arrive.Life = 0.34f;
                    arrive.MaxLife = 0.34f;
                    arrive.StartScale = 1.05f;
                    arrive.EndScale = 0.14f;
                    arrive.RotSpeed = 120f;
                    arrive.UseMidColor = true;
                    arrive.StartColor = Color.white;
                    arrive.MidColor = w.Tint;
                    arrive.EndColor = PixelDraw.Alpha(w.Tint, 0f);
                    _particles.AddTransientParticle(arrive);

                    for (int k = 0; k < 2; k++)
                    {
                        float ang = Random.Range(0f, Mathf.PI * 2f);
                        float spd = Random.Range(2.2f, 3.8f);
                        TransientParticle spk = _particles.Acquire();
                        spk.Sr = _ctx.AcquireTransientRenderer("WispSpark", VfxSpriteAtlas.GetSparkStreakSprite(), 5728);
                        spk.Kind = TransientKind.SparkStreak;
                        spk.ScaleMode = ScaleCurve.EaseOut;
                        spk.Pos = w.TargetPos;
                        spk.Vel = new Vector2(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd);
                        spk.Drag = 4.2f;
                        spk.Life = 0.22f;
                        spk.MaxLife = 0.22f;
                        spk.StartScale = 0.62f;
                        spk.EndScale = 0.12f;
                        spk.OrientToVelocity = true;
                        spk.StretchBySpeed = 0.18f;
                        spk.StartColor = Color.white;
                        spk.EndColor = PixelDraw.Alpha(w.Tint, 0f);
                        _particles.AddTransientParticle(spk);
                    }

                    _ctx.ReleaseTransientRenderer(w.Sr);
                    Recycle(w);
                    _soulWisps.RemoveAt(i);
                }
            }
        }

        internal bool TryGet(int i, out Vector2 pos)
        {
            bool found = i < _soulWisps.Count;
            pos = found && _soulWisps[i].Sr != null ? (Vector2)_soulWisps[i].Sr.transform.position : Vector2.zero;
            return found;
        }

        internal void Clear()
        {
            for (int i = 0; i < _soulWisps.Count; i++)
            {
                _ctx.ReleaseTransientRenderer(_soulWisps[i].Sr);
                Recycle(_soulWisps[i]);
            }
            _soulWisps.Clear();
        }

        private void Recycle(SoulWispFx fx)
        {
            fx.Sr = null;
            if (_pool.Count < MaxSoulWisps) _pool.Push(fx);
        }
    }
}
