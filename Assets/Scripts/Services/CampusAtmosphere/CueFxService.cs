using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Owns pooled cue sprite FX with punchy pop-in and smooth ease-out decay.</summary>
    internal sealed class CueFxService
    {
        private const int MaxCueFx = AtmosphereLimits.MaxCueFx;

        private readonly AtmosphereContext _ctx;
        private readonly List<CueFx> _cueFx = new List<CueFx>(MaxCueFx);
        private readonly Stack<CueFx> _pool = new Stack<CueFx>(MaxCueFx);

        public CueFxService(AtmosphereContext ctx)
        {
            _ctx = ctx;
        }

        internal void UpdateCueFx(float dt)
        {
            for (int i = _cueFx.Count - 1; i >= 0; i--)
            {
                CueFx fx = _cueFx[i];
                if (fx.Sr == null)
                {
                    Recycle(fx);
                    _cueFx.RemoveAt(i);
                    continue;
                }

                fx.Elapsed += dt;
                float t = Mathf.Clamp01(fx.Elapsed / fx.Duration);
                if (t >= 1f)
                {
                    _ctx.ReleaseTransientRenderer(fx.Sr);
                    Recycle(fx);
                    _cueFx.RemoveAt(i);
                    continue;
                }

                // Decelerating travel along vector
                Vector2 pos = fx.StartPos + fx.TravelVel * (fx.Elapsed * (1f - 0.38f * t));
                fx.Sr.transform.position = new Vector3(pos.x, pos.y, 0f);
                if (Mathf.Abs(fx.RotSpeed) > 0.01f)
                    fx.Sr.transform.Rotate(0f, 0f, fx.RotSpeed * dt);

                float scale;
                if (t < 0.24f)
                {
                    float u = t / 0.24f;
                    float easeOut = 1f - (1f - u) * (1f - u);
                    scale = Mathf.Lerp(fx.StartScale, fx.PeakScale, easeOut);
                }
                else
                {
                    float u = (t - 0.24f) / 0.76f;
                    scale = Mathf.Lerp(fx.PeakScale, fx.EndScale, u * u);
                }
                fx.Sr.transform.localScale = Vector3.one * scale;

                // Keep crisp silhouette through peak, then dissolve cleanly
                float colT = t < 0.30f ? t * 0.25f : 0.075f + Mathf.Pow((t - 0.30f) / 0.70f, 1.55f) * 0.925f;
                fx.Sr.color = Color.Lerp(fx.StartColor, fx.EndColor, colT);
            }
        }

        internal void SpawnCue(Sprite sprite, Vector2 pos, Vector2 travelVel, float startRotDeg, float startScale, float peakScale, float endScale, float rotSpeed, Color startCol, Color endCol, float duration, int sortingOrder)
        {
            if (sprite == null) return;
            if (_cueFx.Count >= MaxCueFx)
            {
                CueFx oldest = _cueFx[0];
                _ctx.ReleaseTransientRenderer(oldest.Sr);
                Recycle(oldest);
                _cueFx.RemoveAt(0);
            }

            SpriteRenderer sr = _ctx.AcquireTransientRenderer("CueFx", sprite, sortingOrder);
            sr.transform.position = new Vector3(pos.x, pos.y, 0f);
            sr.transform.localRotation = Quaternion.Euler(0f, 0f, startRotDeg);
            sr.transform.localScale = Vector3.one * startScale;
            sr.color = startCol;

            CueFx fx = _pool.Count > 0 ? _pool.Pop() : new CueFx();
            fx.Sr = sr;
            fx.StartPos = pos;
            fx.TravelVel = travelVel;
            fx.StartScale = startScale;
            fx.PeakScale = peakScale;
            fx.EndScale = endScale;
            fx.RotSpeed = rotSpeed;
            fx.StartColor = startCol;
            fx.EndColor = endCol;
            fx.Elapsed = 0f;
            fx.Duration = Mathf.Max(0.08f, duration);
            _cueFx.Add(fx);
        }

        internal void Clear()
        {
            for (int i = 0; i < _cueFx.Count; i++)
            {
                _ctx.ReleaseTransientRenderer(_cueFx[i].Sr);
                Recycle(_cueFx[i]);
            }
            _cueFx.Clear();
        }

        private void Recycle(CueFx fx)
        {
            fx.Sr = null;
            if (_pool.Count < MaxCueFx) _pool.Push(fx);
        }
    }
}
