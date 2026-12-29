using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Footstep and Bat Dash multilayer VFX recipes (pooled, zero-GC).</summary>
    internal sealed class AtmosphereMovementVfx
    {
        private static readonly Color CrimsonFlash = new Color(0.882f, 0.114f, 0.282f, 1f);
        private static readonly Color WhiteHot = new Color(1f, 0.95f, 0.97f, 1f);

        private readonly AtmosphereContext _ctx;
        private readonly AtmosphereTransientFx _fx;

        public AtmosphereMovementVfx(AtmosphereContext ctx, AtmosphereTransientFx fx)
        {
            _ctx = ctx;
            _fx = fx;
        }

        public void SpawnFootstepDust(Vector2 pos, Color tint)
        {
            _ctx.EnsureContainers();
            int count = Random.value < 0.45f ? 2 : 1;
            int order = Mathf.RoundToInt(-pos.y * 100f) - 12;

            for (int i = 0; i < count; i++)
            {
                Vector2 offset = new Vector2(Random.Range(-0.22f, 0.22f), Random.Range(-0.08f, 0.12f));
                Vector2 vel = new Vector2(Random.Range(-0.68f, 0.68f), Random.Range(0.28f, 0.88f));
                float life = Random.Range(0.26f, 0.42f);
                Color startCol = new Color(tint.r, tint.g, tint.b, Mathf.Clamp(tint.a, 0.35f, 0.72f));
                Color endCol = new Color(tint.r, tint.g, tint.b, 0f);

                TransientParticle p = _fx.AcquireParticle();
                p.Sr = _ctx.AcquireTransientRenderer("FootstepDust", VfxSpriteAtlas.GetDustPuffSprite(0), order);
                p.Kind = TransientKind.Dust;
                p.ScaleMode = ScaleCurve.EaseOut;
                p.Pos = pos + offset;
                p.Vel = vel;
                p.Drag = 3.4f;
                p.Life = life;
                p.MaxLife = life;
                p.StartScale = Random.Range(0.42f, 0.62f);
                p.EndScale = Random.Range(0.88f, 1.15f);
                p.RotSpeed = Random.Range(-50f, 50f);
                p.StartColor = startCol;
                p.EndColor = endCol;
                _fx.AddTransientParticle(p);
            }

            // Subtle crimson ember speck during Blood Moon footsteps
            if (_ctx.BloodMoonBlend > 0.35f && Random.value < 0.32f)
            {
                float life = Random.Range(0.28f, 0.45f);
                TransientParticle e = _fx.AcquireParticle();
                e.Sr = _ctx.AcquireTransientRenderer("StepEmber", VfxSpriteAtlas.GetEmberSprite(), order + 4);
                e.Kind = TransientKind.Ember;
                e.ScaleMode = ScaleCurve.EaseOut;
                e.Pos = pos + new Vector2(Random.Range(-0.18f, 0.18f), 0.08f);
                e.Vel = new Vector2(Random.Range(-0.35f, 0.35f), Random.Range(0.7f, 1.3f));
                e.Drag = 2.0f;
                e.TurbulenceAmp = 1.6f;
                e.TurbulenceFreq = 6.5f;
                e.Phase = Random.Range(0f, Mathf.PI * 2f);
                e.Life = life;
                e.MaxLife = life;
                e.StartScale = 0.48f;
                e.EndScale = 0.10f;
                e.UseMidColor = true;
                e.StartColor = WhiteHot;
                e.MidColor = CrimsonFlash;
                e.EndColor = PixelDraw.Alpha(CrimsonFlash, 0f);
                _fx.AddTransientParticle(e);
            }
        }

        /// <summary>
        /// Depart : 4 mini chauves-souris qui s'ecartent en eventail et un peu de brume sombre.
        /// Arrivee : 2 qui s'envolent derriere le vampire, brume aux pieds seulement, pour ne jamais le cacher.
        /// Style neon : mini chauves-souris au trait lumineux et breve etincelle, sans brume.
        /// </summary>
        public void SpawnDashBurst(Vector2 pos, Vector2 dashDir, bool isStart)
        {
            _ctx.EnsureContainers();
            Vector2 dir = dashDir.sqrMagnitude > 0.001f ? dashDir.normalized : Vector2.down;
            Vector2 feet = pos - Vector2.up * 0.4f;
            int order = Mathf.RoundToInt(-feet.y * 100f) + (isStart ? -20 : -6);

            bool neon = DashStyle.Neon;
            if (neon)
            {
                SpawnDashSpark(pos + Vector2.up * 0.35f, dir, order - 1, true);
                SpawnDashSpark(pos + Vector2.up * 0.35f, dir, order, false);
            }

            Sprite[] mini = neon ? NeonBatDashSpriteService.GetMiniBatFrames() : BatDashSpriteService.GetMiniBatFrames();
            int batCount = mini != null ? CrimsonVfxSettings.ScaleCount(isStart ? 4 : (neon ? 3 : 2), 1) : 0;
            float startOffset = isStart ? (neon ? 0.55f : 0.45f) : (neon ? 1.15f : 0.60f);
            // Eventail autour de l'arriere du dash au depart, vers le haut a l'arrivee
            float baseAngle = isStart ? Mathf.Atan2(-dir.y, -dir.x) : Mathf.PI * 0.5f;
            float spread = (isStart ? 230f : (neon ? 150f : 116f)) * Mathf.Deg2Rad;
            for (int i = 0; i < batCount; i++)
            {
                float u = batCount > 1 ? i / (batCount - 1f) - 0.5f : 0f;
                float ang = baseAngle + u * spread + Random.Range(-0.12f, 0.12f);
                Vector2 way = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                float life = neon ? Random.Range(0.42f, 0.56f) : Random.Range(0.46f, 0.60f);

                TransientParticle b = _fx.AcquireParticle();
                b.Frames = mini;
                b.FrameFps = 17f;
                b.Phase = i * 1.4f;
                b.Sr = _ctx.AcquireTransientRenderer("DashMiniBat", mini[i % mini.Length], order);
                b.Sr.flipX = way.x < 0f;
                b.Pos = pos + Vector2.up * 0.35f + way * startOffset;
                b.Vel = way * Random.Range(6.4f, 7.6f);
                b.Drag = 3.0f;
                b.Gravity = -1.6f;
                b.Life = life;
                b.MaxLife = life;
                b.StartScale = 1f;
                b.EndScale = neon ? 1f : 0.86f;
                b.UseMidColor = true;
                b.StartColor = Color.white;
                b.MidColor = Color.white;
                b.EndColor = neon ? new Color(0.55f, 0.35f, 0.70f, 0f) : new Color(0.62f, 0.45f, 0.80f, 0f);
                _fx.AddTransientParticle(b);
            }

            if (neon) return;
            int mistCount = CrimsonVfxSettings.ScaleCount(isStart ? 4 : 2, 1);
            for (int i = 0; i < mistCount; i++)
            {
                Sprite[] mist = BatDashSpriteService.GetMistFrames(i);
                if (mist == null) break;
                float u = mistCount > 1 ? i / (mistCount - 1f) * 2f - 1f : 0f;
                float life = Random.Range(0.34f, 0.46f);

                TransientParticle d = _fx.AcquireParticle();
                d.Frames = mist;
                d.Sr = _ctx.AcquireTransientRenderer("DashMist", mist[0], isStart ? order - 10 : order);
                d.Sr.flipX = i % 2 == 1;
                d.Pos = feet + (isStart
                    ? new Vector2(u * 0.34f, 0.14f + 0.34f * i)
                    : new Vector2(u * 0.42f, 0.10f));
                d.Vel = isStart ? -dir * Random.Range(0.5f, 1.3f) + new Vector2(u * 0.7f, 0.25f) : new Vector2(u * 1.7f, 0.15f);
                d.Drag = 3.2f;
                d.Life = life;
                d.MaxLife = life;
                d.StartScale = 1f;
                d.EndScale = 1f;
                d.UseMidColor = true;
                d.StartColor = new Color(1f, 1f, 1f, 0.95f);
                d.MidColor = new Color(1f, 1f, 1f, 0.85f);
                d.EndColor = new Color(1f, 1f, 1f, 0.15f);
                _fx.AddTransientParticle(d);
            }
        }

        // Quatre images nettes, couchees dans le sens du dash ; le halo les accompagne en lumiere additive
        private void SpawnDashSpark(Vector2 at, Vector2 dir, int order, bool halo)
        {
            Sprite[] frames = NeonBatDashSpriteService.GetSparkFrames(halo);
            if (frames == null || CrimsonVfxSettings.ScaleCount(1, 0) == 0) return;
            TransientParticle p = _fx.AcquireParticle();
            p.Frames = frames;
            p.Sr = _ctx.AcquireTransientRenderer("DashSpark", frames[0], order);
            if (halo) CrimsonHdrMaterials.ApplyGlow(p.Sr);
            p.Pos = at;
            p.Life = 0.15f;
            p.MaxLife = 0.15f;
            p.StartScale = 1f;
            p.EndScale = 1f;
            p.StartColor = halo ? new Color(1f, 1f, 1f, 0.5f) : Color.white;
            p.EndColor = p.StartColor;
            _fx.AddTransientParticle(p);
            bool vertical = Mathf.Abs(dir.y) > Mathf.Abs(dir.x);
            p.Sr.transform.localRotation = Quaternion.Euler(0f, 0f, vertical ? 90f : 0f);
        }
    }
}
