using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Owns pooled afterimage FX with chromatic shadow-shift and smooth ease-out fade.</summary>
    internal sealed class AfterimageFxService
    {
        private const int MaxAfterimages = AtmosphereLimits.MaxAfterimages;
        private static readonly Color ShadowViolet = new Color(0.28f, 0.08f, 0.44f, 1f);

        private readonly AtmosphereContext _ctx;
        private readonly List<AfterimageFx> _afterimages = new List<AfterimageFx>(MaxAfterimages);
        private readonly Stack<AfterimageFx> _pool = new Stack<AfterimageFx>(MaxAfterimages);

        public AfterimageFxService(AtmosphereContext ctx)
        {
            _ctx = ctx;
        }

        internal void SpawnAfterimage(Sprite sprite, Vector3 worldPos, bool flipX, Color tint, float duration = 0.24f, int sortingOrder = 0, Vector3? scale = null, float rotZ = 0f, Color? endTint = null)
        {
            if (sprite == null) return;
            _ctx.EnsureContainers();

            if (_afterimages.Count >= MaxAfterimages)
            {
                AfterimageFx oldest = _afterimages[0];
                _ctx.ReleaseTransientRenderer(oldest.Sr);
                Recycle(oldest);
                _afterimages.RemoveAt(0);
            }

            Vector3 initScale = scale ?? Vector3.one;
            int resolvedOrder = sortingOrder == 0 ? Mathf.RoundToInt(-worldPos.y * 100f) - 2 : sortingOrder;
            SpriteRenderer sr = _ctx.AcquireTransientRenderer("Afterimage", sprite, resolvedOrder);
            sr.transform.position = worldPos;
            sr.transform.localRotation = Mathf.Abs(rotZ) > 0.01f ? Quaternion.Euler(0f, 0f, rotZ) : Quaternion.identity;
            sr.transform.localScale = initScale;
            sr.flipX = flipX;
            sr.color = tint;

            AfterimageFx fx = _pool.Count > 0 ? _pool.Pop() : new AfterimageFx();
            fx.Sr = sr;
            fx.StartColor = tint;
            fx.MidColor = endTint ?? Color.Lerp(tint, ShadowViolet, 0.58f);
            fx.StartScale = initScale;
            float clampedDur = Mathf.Max(0.05f, duration);
            fx.Life = clampedDur;
            fx.MaxLife = clampedDur;
            _afterimages.Add(fx);
        }

        internal void UpdateAfterimages(float dt)
        {
            for (int i = _afterimages.Count - 1; i >= 0; i--)
            {
                AfterimageFx a = _afterimages[i];
                a.Life -= dt;
                if (a.Life <= 0f || a.Sr == null)
                {
                    _ctx.ReleaseTransientRenderer(a.Sr);
                    Recycle(a);
                    _afterimages.RemoveAt(i);
                    continue;
                }

                float t = 1f - (a.Life / a.MaxLife);
                float inv = 1f - t;
                float alpha = a.StartColor.a * (inv * (0.55f + 0.45f * inv));
                Color c = Color.Lerp(a.StartColor, a.MidColor, Mathf.Clamp01(t * 1.25f));
                c.a = alpha;
                a.Sr.color = c;

                // Subtle ghostly compression keeping multi-frame silhouettes crisp
                float sx = a.StartScale.x * Mathf.Lerp(1.00f, 0.92f, t);
                float sy = a.StartScale.y * Mathf.Lerp(1.00f, 1.02f, t);
                a.Sr.transform.localScale = new Vector3(sx, sy, 1f);
            }
        }

        internal void Clear()
        {
            for (int i = 0; i < _afterimages.Count; i++)
            {
                _ctx.ReleaseTransientRenderer(_afterimages[i].Sr);
                Recycle(_afterimages[i]);
            }
            _afterimages.Clear();
        }

        private void Recycle(AfterimageFx fx)
        {
            fx.Sr = null;
            if (_pool.Count < MaxAfterimages) _pool.Push(fx);
        }
    }
}
