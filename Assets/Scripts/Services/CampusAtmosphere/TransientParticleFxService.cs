using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Owns pooled transient particles with zero-GC reuse, 3-point color gradients,
    /// ease curves, velocity-aligned directional stretch, turbulence, and organic shimmer.
    /// </summary>
    internal sealed class TransientParticleFxService
    {
        private const int MaxTransientParticles = AtmosphereLimits.MaxTransientParticles;

        private readonly AtmosphereContext _ctx;
        private readonly List<TransientParticle> _transientParticles = new List<TransientParticle>(MaxTransientParticles);
        private readonly Stack<TransientParticle> _pool = new Stack<TransientParticle>(MaxTransientParticles);

        public TransientParticleFxService(AtmosphereContext ctx)
        {
            _ctx = ctx;
        }

        internal TransientParticle Acquire()
        {
            TransientParticle p = _pool.Count > 0 ? _pool.Pop() : new TransientParticle();
            p.Reset();
            return p;
        }

        internal void UpdateTransientParticles(float dt)
        {
            for (int i = _transientParticles.Count - 1; i >= 0; i--)
            {
                TransientParticle p = _transientParticles[i];
                p.Life -= dt;
                if (p.Life <= 0f || p.Sr == null)
                {
                    _ctx.ReleaseTransientRenderer(p.Sr);
                    Recycle(p);
                    _transientParticles.RemoveAt(i);
                    continue;
                }

                float elapsed = p.MaxLife - p.Life;
                float t = Mathf.Clamp01(elapsed / p.MaxLife);

                if (p.Kind == TransientKind.SpiralStar)
                {
                    float ang = p.Phase + elapsed * p.OrbitSpeed;
                    float easeOut = 1f - (1f - t) * (1f - t);
                    float rad = p.OrbitRadius * Mathf.Lerp(0.32f, 1.18f, easeOut);
                    p.Pos = new Vector2(
                        p.Anchor.x + Mathf.Cos(ang) * rad,
                        p.Anchor.y + elapsed * p.RiseSpeed + Mathf.Sin(ang) * (rad * 0.42f)
                    );
                }
                else if (p.Kind == TransientKind.VortexSwirl)
                {
                    float ang = p.Phase + elapsed * p.OrbitSpeed * (1f + 0.85f * t);
                    float smooth = t * t * (3f - 2f * t);
                    float rad = Mathf.Lerp(p.OrbitRadius, p.EndOrbitRadius, smooth);
                    float lift = elapsed * p.RiseSpeed;
                    p.Pos = new Vector2(
                        p.Anchor.x + Mathf.Cos(ang) * rad,
                        p.Anchor.y + Mathf.Sin(ang) * (rad * 0.62f) + lift
                    );
                }
                else
                {
                    if (p.Drag > 0f)
                        p.Vel *= Mathf.Max(0f, 1f - p.Drag * dt);
                    if (Mathf.Abs(p.Gravity) > 0.001f)
                        p.Vel.y -= p.Gravity * dt;

                    if (p.TurbulenceAmp > 0.001f && p.TurbulenceFreq > 0.001f)
                    {
                        float curlA = elapsed * p.TurbulenceFreq + p.Phase;
                        float curlB = elapsed * (p.TurbulenceFreq * 1.73f) + p.Phase * 2.1f;
                        p.Vel.x += (Mathf.Sin(curlA) * 0.7f + Mathf.Cos(curlB) * 0.3f) * p.TurbulenceAmp * dt;
                        p.Vel.y += (Mathf.Cos(curlA * 0.85f) * 0.5f) * p.TurbulenceAmp * dt;
                    }

                    p.Pos += p.Vel * dt;

                    if (p.Kind == TransientKind.Heart)
                        p.Pos.x += Mathf.Sin(elapsed * 7.2f + p.Phase) * 0.48f * dt;
                    else if (p.Kind == TransientKind.MiniBat)
                        p.Pos.y += Mathf.Sin(elapsed * 15f + p.Phase) * 0.78f * dt;
                    else if (p.Kind == TransientKind.Feather)
                        p.Pos.x += Mathf.Sin(elapsed * 5.2f + p.Phase) * 0.65f * dt;
                }

                Transform tr = p.Sr.transform;
                tr.position = new Vector3(p.Pos.x, p.Pos.y, 0f);

                if (p.OrientToVelocity && p.Vel.sqrMagnitude > 0.002f)
                {
                    float angDeg = Mathf.Atan2(p.Vel.y, p.Vel.x) * Mathf.Rad2Deg;
                    tr.localRotation = Quaternion.Euler(0f, 0f, angDeg);
                }
                else if (Mathf.Abs(p.RotSpeed) > 0.01f)
                {
                    tr.Rotate(0f, 0f, p.RotSpeed * dt);
                }

                float scale = EvaluateScale(p, t);
                float scaleX = scale;
                float scaleY = scale;

                if (p.StretchBySpeed > 0.001f)
                {
                    float speed = p.Vel.magnitude;
                    float stretch = Mathf.Clamp(1f + speed * p.StretchBySpeed, 1f, 2.35f);
                    scaleX = scale * stretch;
                    scaleY = scale / Mathf.Sqrt(stretch);
                }
                else if (p.TumbleSpeed > 0.01f)
                {
                    float tumble = Mathf.Cos(elapsed * p.TumbleSpeed + p.Phase);
                    scaleX = scale * (0.28f + 0.72f * Mathf.Abs(tumble));
                }

                tr.localScale = new Vector3(scaleX, scaleY, 1f);

                // 2-point or 3-point lifetime color gradient
                Color col;
                if (p.UseMidColor)
                {
                    col = t < 0.42f
                        ? Color.Lerp(p.StartColor, p.MidColor, t / 0.42f)
                        : Color.Lerp(p.MidColor, p.EndColor, (t - 0.42f) / 0.58f);
                }
                else
                {
                    col = Color.Lerp(p.StartColor, p.EndColor, t);
                }

                if (p.TwinkleAmp > 0.001f && p.TwinkleSpeed > 0.01f)
                {
                    float shimmer = 1f - p.TwinkleAmp * 0.5f + Mathf.Sin(elapsed * p.TwinkleSpeed + p.Phase) * (p.TwinkleAmp * 0.5f);
                    col.a = Mathf.Clamp01(col.a * shimmer);
                }
                p.Sr.color = col;

                // Frame animations
                if (p.Frames != null)
                {
                    int count = p.Frames.Length;
                    int frame = p.FrameFps > 0f
                        ? Mathf.FloorToInt(elapsed * p.FrameFps + p.Phase) % count
                        : Mathf.Min(count - 1, Mathf.FloorToInt(t * count));
                    p.Sr.sprite = p.Frames[frame];
                    if (p.FrameFps > 0f) p.Sr.flipX = p.Vel.x < -0.05f;
                }
                else if (p.Kind == TransientKind.Dust)
                {
                    int frame = Mathf.Clamp(Mathf.FloorToInt(t * 3f), 0, 2);
                    p.Sr.sprite = VfxSpriteAtlas.GetDustPuffSprite(frame);
                }
                else if (p.Kind == TransientKind.Sparkle || p.Kind == TransientKind.SpiralStar)
                {
                    int frame = t < 0.24f ? 0 : (t < 0.66f ? 1 : 2);
                    p.Sr.sprite = VfxSpriteAtlas.GetSparkleSprite(frame);
                }
                else if (p.Kind == TransientKind.MiniBat)
                {
                    int frame = Mathf.FloorToInt((elapsed + p.Phase) * 16f) & 1;
                    p.Sr.sprite = VfxSpriteAtlas.GetMiniBatSprite(frame);
                    p.Sr.flipX = p.Vel.x < -0.05f;
                }
            }
        }

        private static float EvaluateScale(TransientParticle p, float t)
        {
            float baseScale;
            switch (p.ScaleMode)
            {
                case ScaleCurve.PopOut:
                    if (t < 0.16f)
                    {
                        float u = t / 0.16f;
                        float overshoot = 1f - (1f - u) * (1f - u);
                        baseScale = Mathf.Lerp(p.StartScale * 0.35f, p.StartScale * 1.18f, overshoot);
                    }
                    else
                    {
                        float u = (t - 0.16f) / 0.84f;
                        baseScale = Mathf.Lerp(p.StartScale * 1.18f, p.EndScale, u * u);
                    }
                    break;

                case ScaleCurve.BellPulse:
                {
                    float bell = Mathf.Sin(t * Mathf.PI);
                    baseScale = Mathf.Lerp(p.EndScale, p.StartScale, Mathf.Pow(bell, 0.65f));
                    break;
                }

                case ScaleCurve.EaseOut:
                {
                    float ease = 1f - (1f - t) * (1f - t);
                    baseScale = Mathf.Lerp(p.StartScale, p.EndScale, ease);
                    break;
                }

                default:
                    baseScale = Mathf.Lerp(p.StartScale, p.EndScale, t);
                    if (p.Kind == TransientKind.Heart && t < 0.16f)
                        baseScale *= Mathf.Lerp(0.4f, 1.18f, t / 0.16f);
                    break;
            }
            return baseScale;
        }

        internal void AddTransientParticle(TransientParticle p)
        {
            if (_transientParticles.Count >= MaxTransientParticles)
            {
                TransientParticle oldest = _transientParticles[0];
                _ctx.ReleaseTransientRenderer(oldest.Sr);
                Recycle(oldest);
                _transientParticles.RemoveAt(0);
            }

            p.Sr.transform.position = new Vector3(p.Pos.x, p.Pos.y, 0f);
            if (p.OrientToVelocity && p.Vel.sqrMagnitude > 0.002f)
            {
                float angDeg = Mathf.Atan2(p.Vel.y, p.Vel.x) * Mathf.Rad2Deg;
                p.Sr.transform.localRotation = Quaternion.Euler(0f, 0f, angDeg);
            }
            p.Sr.transform.localScale = Vector3.one * p.StartScale;
            p.Sr.color = p.StartColor;
            _transientParticles.Add(p);
        }

        internal void Clear()
        {
            for (int i = 0; i < _transientParticles.Count; i++)
            {
                _ctx.ReleaseTransientRenderer(_transientParticles[i].Sr);
                Recycle(_transientParticles[i]);
            }
            _transientParticles.Clear();
        }

        private void Recycle(TransientParticle p)
        {
            p.Sr = null;
            if (_pool.Count < MaxTransientParticles) _pool.Push(p);
        }
    }
}
