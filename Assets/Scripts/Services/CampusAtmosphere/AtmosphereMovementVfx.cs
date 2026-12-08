using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Footstep and Bat Dash multilayer VFX recipes (pooled, zero-GC).</summary>
    internal sealed class AtmosphereMovementVfx
    {
        private static readonly Color VioletFlash = new Color(0.659f, 0.333f, 0.969f, 1f);
        private static readonly Color CrimsonFlash = new Color(0.882f, 0.114f, 0.282f, 1f);
        private static readonly Color HotRose = new Color(0.984f, 0.443f, 0.522f, 1f);
        private static readonly Color DustViolet = new Color(0.576f, 0.200f, 0.918f, 1f);
        private static readonly Color ShadowPlum = new Color(0.28f, 0.08f, 0.44f, 0f);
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

        public void SpawnDashBurst(Vector2 pos, Vector2 dashDir, bool isStart)
        {
            _ctx.EnsureContainers();
            Vector2 dir = dashDir.sqrMagnitude > 0.001f ? dashDir.normalized : Vector2.down;
            int batCount = CrimsonVfxSettings.ScaleCount(isStart ? 6 : 4, 1);
            int dustCount = CrimsonVfxSettings.ScaleCount(isStart ? 5 : 3, 1);
            int featherCount = CrimsonVfxSettings.ScaleCount(isStart ? 6 : 4, 1);
            int streakCount = CrimsonVfxSettings.ScaleCount(isStart ? 5 : 3, 1);

            Color flashCol = isStart ? VioletFlash : CrimsonFlash;
            Vector2 burstCenter = pos + Vector2.up * 0.45f;

            // Layer 1: Soft aura bloom + crisp pixel-art burst halo + compact shock ring
            _fx.SpawnCue(
                VfxSpriteAtlas.GetSoftGlowSprite("dash_flash", flashCol, 64),
                burstCenter,
                isStart ? -dir * 0.6f : Vector2.zero,
                0f,
                0.7f,
                isStart ? 2.5f : 2.0f,
                isStart ? 3.2f : 2.4f,
                0f,
                PixelDraw.Alpha(flashCol, 0.65f),
                PixelDraw.Alpha(flashCol, 0f),
                0.24f,
                5350
            );

            _fx.SpawnCue(
                VfxSpriteAtlas.GetPixelHaloSprite("dash_halo", isStart ? HotRose : CrimsonFlash, 32),
                burstCenter,
                Vector2.zero,
                0f,
                0.35f,
                isStart ? 1.55f : 1.25f,
                isStart ? 1.85f : 1.50f,
                isStart ? 95f : -95f,
                new Color(1f, 0.92f, 0.96f, 0.85f),
                PixelDraw.Alpha(flashCol, 0f),
                0.18f,
                5355
            );

            _fx.SpawnRing(
                burstCenter,
                isStart ? "dash_start_ring" : "dash_end_ring",
                isStart ? VioletFlash : CrimsonFlash,
                64,
                0.22f,
                isStart ? 1.65f : 1.35f,
                0.26f,
                0f,
                5345,
                isStart ? 75f : -75f
            );

            // Layer 2: Directional velocity-stretched crimson-rose spark streaks
            for (int i = 0; i < streakCount; i++)
            {
                Vector2 cone = isStart
                    ? (-dir * Random.Range(3.2f, 6.2f) + Random.insideUnitCircle * 1.9f)
                    : (Random.insideUnitCircle.normalized * Random.Range(2.4f, 4.6f));
                float life = Random.Range(0.16f, 0.28f);

                TransientParticle sp = _fx.AcquireParticle();
                sp.Sr = _ctx.AcquireTransientRenderer("DashStreak", VfxSpriteAtlas.GetSparkStreakSprite(), 5685);
                sp.Kind = TransientKind.SparkStreak;
                sp.ScaleMode = ScaleCurve.EaseOut;
                sp.Pos = burstCenter + Random.insideUnitCircle * 0.25f;
                sp.Vel = cone;
                sp.Drag = 4.6f;
                sp.Life = life;
                sp.MaxLife = life;
                sp.StartScale = Random.Range(0.75f, 1.15f);
                sp.EndScale = 0.16f;
                sp.OrientToVelocity = true;
                sp.StretchBySpeed = 0.22f;
                sp.UseMidColor = true;
                sp.StartColor = WhiteHot;
                sp.MidColor = i % 2 == 0 ? HotRose : VioletFlash;
                sp.EndColor = PixelDraw.Alpha(CrimsonFlash, 0f);
                _fx.AddTransientParticle(sp);
            }

            // Layer 3: Tumbling gothic shadow-crimson feathers/plumes
            for (int i = 0; i < featherCount; i++)
            {
                Vector2 vel = isStart
                    ? (-dir * Random.Range(1.3f, 3.3f) + Random.insideUnitCircle * 1.85f)
                    : (Random.insideUnitCircle.normalized * Random.Range(1.1f, 2.7f));
                vel.y += Random.Range(0.25f, 0.85f);
                float life = Random.Range(0.46f, 0.78f);

                TransientParticle f = _fx.AcquireParticle();
                f.Sr = _ctx.AcquireTransientRenderer("DashFeather", VfxSpriteAtlas.GetFeatherSprite(i & 1), 5660);
                f.Kind = TransientKind.Feather;
                f.ScaleMode = ScaleCurve.PopOut;
                f.Pos = burstCenter + Random.insideUnitCircle * 0.34f;
                f.Vel = vel;
                f.Drag = 2.6f;
                f.Gravity = 0.65f;
                f.TurbulenceAmp = 1.4f;
                f.TurbulenceFreq = 4.8f;
                f.Life = life;
                f.MaxLife = life;
                f.StartScale = Random.Range(0.82f, 1.18f);
                f.EndScale = 0.45f;
                f.RotSpeed = Random.Range(-150f, 150f);
                f.TumbleSpeed = Random.Range(6.5f, 11f);
                f.Phase = Random.Range(0f, Mathf.PI * 2f);
                f.StartColor = Color.white;
                f.EndColor = ShadowPlum;
                _fx.AddTransientParticle(f);
            }

            // Layer 4: Flapping 2-frame mini-bats with slight curl
            for (int i = 0; i < batCount; i++)
            {
                Vector2 vel = isStart
                    ? (-dir * Random.Range(1.5f, 3.6f) + Random.insideUnitCircle * 2.2f)
                    : (Random.insideUnitCircle.normalized * Random.Range(1.7f, 3.4f));
                vel.y += Random.Range(0.25f, 0.95f);
                float life = Random.Range(0.38f, 0.66f);

                TransientParticle b = _fx.AcquireParticle();
                b.Sr = _ctx.AcquireTransientRenderer("DashMiniBat", VfxSpriteAtlas.GetMiniBatSprite(i & 1), 5700);
                b.Kind = TransientKind.MiniBat;
                b.ScaleMode = ScaleCurve.PopOut;
                b.Pos = pos + Vector2.up * 0.5f + Random.insideUnitCircle * 0.32f;
                b.Vel = vel;
                b.Drag = 1.45f;
                b.TurbulenceAmp = 1.8f;
                b.TurbulenceFreq = 5.5f;
                b.Life = life;
                b.MaxLife = life;
                b.StartScale = Random.Range(0.75f, 1.12f);
                b.EndScale = 0.32f;
                b.Phase = Random.Range(0f, 10f);
                b.StartColor = Color.white;
                b.EndColor = new Color(1f, 0.70f, 0.84f, 0f);
                _fx.AddTransientParticle(b);
            }

            // Layer 5: Billowing crimson-violet shadow smoke puffs
            for (int i = 0; i < dustCount; i++)
            {
                Color c = Color.Lerp(DustViolet, CrimsonFlash, Random.value);
                Vector2 vel = isStart
                    ? (-dir * Random.Range(0.8f, 2.3f) + Random.insideUnitCircle * 1.15f)
                    : (Random.insideUnitCircle * 1.65f);
                float life = Random.Range(0.30f, 0.48f);

                TransientParticle d = _fx.AcquireParticle();
                d.Sr = _ctx.AcquireTransientRenderer("DashDust", VfxSpriteAtlas.GetDustPuffSprite(0), 5480);
                d.Kind = TransientKind.Dust;
                d.ScaleMode = ScaleCurve.EaseOut;
                d.Pos = pos + Vector2.up * 0.35f + Random.insideUnitCircle * 0.35f;
                d.Vel = vel;
                d.Drag = 3.1f;
                d.Life = life;
                d.MaxLife = life;
                d.StartScale = Random.Range(0.68f, 1.02f);
                d.EndScale = Random.Range(1.40f, 1.85f);
                d.RotSpeed = Random.Range(-75f, 75f);
                d.StartColor = PixelDraw.Alpha(c, 0.78f);
                d.EndColor = PixelDraw.Alpha(c, 0f);
                _fx.AddTransientParticle(d);
            }
        }
    }
}
