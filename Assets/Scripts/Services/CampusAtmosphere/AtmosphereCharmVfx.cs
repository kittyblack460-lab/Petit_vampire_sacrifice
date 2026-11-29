using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Charm and wink multilayer VFX recipes (pooled, zero-GC).</summary>
    internal sealed class AtmosphereCharmVfx
    {
        private static readonly Color Rose = new Color(0.984f, 0.443f, 0.522f, 1f);
        private static readonly Color HotRose = new Color(0.957f, 0.247f, 0.369f, 1f);
        private static readonly Color Blush = new Color(0.992f, 0.643f, 0.686f, 1f);
        private static readonly Color PaleBlush = new Color(1f, 0.894f, 0.902f, 1f);
        private static readonly Color WarmGold = new Color(0.992f, 0.878f, 0.278f, 1f);
        private static readonly Color SoftGold = new Color(0.992f, 0.902f, 0.541f, 1f);

        private readonly AtmosphereContext _ctx;
        private readonly AtmosphereTransientFx _fx;

        public AtmosphereCharmVfx(AtmosphereContext ctx, AtmosphereTransientFx fx)
        {
            _ctx = ctx;
            _fx = fx;
        }

        public void SpawnCharmSparkle(Vector2 pos)
        {
            _ctx.EnsureContainers();
            int count = Random.value < 0.45f ? 2 : 1;

            for (int i = 0; i < count; i++)
            {
                Color roseGold = Color.Lerp(Blush, SoftGold, Random.value);
                Vector2 p = pos + new Vector2(Random.Range(-0.48f, 0.48f), Random.Range(0.2f, 1.15f));
                Vector2 vel = new Vector2(Random.Range(-0.38f, 0.38f), Random.Range(0.85f, 1.60f));
                float life = Random.Range(0.42f, 0.68f);

                TransientParticle sp = _fx.AcquireParticle();
                sp.Sr = _ctx.AcquireTransientRenderer("CharmSparkle", VfxSpriteAtlas.GetSparkleSprite(0), 5600);
                sp.Kind = TransientKind.Sparkle;
                sp.ScaleMode = ScaleCurve.PopOut;
                sp.Pos = p;
                sp.Vel = vel;
                sp.Drag = 1.65f;
                sp.TurbulenceAmp = 1.1f;
                sp.TurbulenceFreq = 5.0f;
                sp.TwinkleSpeed = 22f;
                sp.TwinkleAmp = 0.38f;
                sp.Life = life;
                sp.MaxLife = life;
                sp.StartScale = Random.Range(0.55f, 0.90f);
                sp.EndScale = 0.18f;
                sp.RotSpeed = Random.Range(-65f, 65f);
                sp.Phase = Random.Range(0f, Mathf.PI * 2f);
                sp.UseMidColor = true;
                sp.StartColor = Color.white;
                sp.MidColor = roseGold;
                sp.EndColor = PixelDraw.Alpha(roseGold, 0f);
                _fx.AddTransientParticle(sp);
            }
        }

        public void SpawnCharmBurst(Vector2 pos, Color accentColor)
        {
            _ctx.EnsureContainers();
            Vector2 center = pos + Vector2.up * 0.55f;

            // Layer 1: Luminous rose ring + crisp pixel-art blush flash
            _fx.SpawnRing(center, "charm_mini_ring", Rose, 64, 0.28f, 2.05f, 0.42f, 0f, 5250, 52f);
            _fx.SpawnCue(
                VfxSpriteAtlas.GetPixelHaloSprite("charm_pop_halo", Blush, 32),
                center,
                Vector2.up * 0.35f,
                0f,
                0.30f,
                1.45f,
                1.75f,
                40f,
                new Color(1f, 0.92f, 0.95f, 0.72f),
                PixelDraw.Alpha(Rose, 0f),
                0.24f,
                5245
            );

            // Layer 2: Springy pop-in shaded pixel hearts
            for (int i = 0; i < 6; i++)
            {
                float ang = (i / 6f) * Mathf.PI * 2f + Random.Range(-0.28f, 0.28f);
                float spd = Random.Range(1.45f, 2.75f);
                Color hCol = (i % 2 == 0) ? Rose : Color.Lerp(accentColor, Rose, 0.35f);
                float life = Random.Range(0.60f, 0.92f);

                TransientParticle h = _fx.AcquireParticle();
                h.Sr = _ctx.AcquireTransientRenderer("CharmHeart", VfxSpriteAtlas.GetPixelHeartSprite(hCol), 5650);
                h.Kind = TransientKind.Heart;
                h.ScaleMode = ScaleCurve.PopOut;
                h.Pos = pos + Vector2.up * 0.65f;
                h.Vel = new Vector2(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd * 0.65f + 1.45f);
                h.Drag = 2.05f;
                h.Life = life;
                h.MaxLife = life;
                h.StartScale = Random.Range(0.75f, 1.08f);
                h.EndScale = 0.42f;
                h.Phase = Random.Range(0f, Mathf.PI * 2f);
                h.StartColor = Color.white;
                h.EndColor = new Color(1f, 1f, 1f, 0f);
                _fx.AddTransientParticle(h);
            }

            // Layer 3: Twinkling rose-gold stardust sparkles
            for (int i = 0; i < 7; i++)
            {
                float ang = Random.Range(0f, Mathf.PI * 2f);
                float spd = Random.Range(1.2f, 3.0f);
                Color sCol = Color.Lerp(Blush, Color.Lerp(accentColor, WarmGold, 0.45f), Random.value);
                float life = Random.Range(0.45f, 0.76f);

                TransientParticle s = _fx.AcquireParticle();
                s.Sr = _ctx.AcquireTransientRenderer("CharmBurstSparkle", VfxSpriteAtlas.GetSparkleSprite(0), 5660);
                s.Kind = TransientKind.Sparkle;
                s.ScaleMode = ScaleCurve.PopOut;
                s.Pos = center + Random.insideUnitCircle * 0.30f;
                s.Vel = new Vector2(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd + 0.80f);
                s.Drag = 2.6f;
                s.TurbulenceAmp = 1.2f;
                s.TurbulenceFreq = 5.5f;
                s.TwinkleSpeed = 24f;
                s.TwinkleAmp = 0.42f;
                s.Life = life;
                s.MaxLife = life;
                s.StartScale = Random.Range(0.65f, 1.02f);
                s.EndScale = 0.16f;
                s.RotSpeed = Random.Range(-100f, 100f);
                s.Phase = Random.Range(0f, Mathf.PI * 2f);
                s.UseMidColor = true;
                s.StartColor = Color.white;
                s.MidColor = sCol;
                s.EndColor = PixelDraw.Alpha(sCol, 0f);
                _fx.AddTransientParticle(s);
            }

            // Layer 4: 3 delicate tumbling sakura petals
            for (int i = 0; i < 3; i++)
            {
                float ang = Random.Range(0f, Mathf.PI * 2f);
                float spd = Random.Range(1.0f, 2.2f);
                float life = Random.Range(0.55f, 0.85f);

                TransientParticle pt = _fx.AcquireParticle();
                pt.Sr = _ctx.AcquireTransientRenderer("CharmPetal", VfxSpriteAtlas.GetSakuraPetalSprite(i % 3), 5640);
                pt.Kind = TransientKind.SakuraSwirl;
                pt.ScaleMode = ScaleCurve.EaseOut;
                pt.Pos = center + Random.insideUnitCircle * 0.25f;
                pt.Vel = new Vector2(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd + 0.9f);
                pt.Drag = 2.2f;
                pt.Gravity = 0.45f;
                pt.TurbulenceAmp = 1.4f;
                pt.TurbulenceFreq = 4.2f;
                pt.TumbleSpeed = Random.Range(6f, 10f);
                pt.RotSpeed = Random.Range(-180f, 180f);
                pt.Phase = Random.Range(0f, Mathf.PI * 2f);
                pt.Life = life;
                pt.MaxLife = life;
                pt.StartScale = Random.Range(0.82f, 1.12f);
                pt.EndScale = 0.45f;
                pt.StartColor = Color.white;
                pt.EndColor = new Color(1f, 0.80f, 0.88f, 0f);
                _fx.AddTransientParticle(pt);
            }
        }

        public void SpawnWinkWave(Vector2 pos, float maxRadius)
        {
            _ctx.EnsureContainers();
            float r = Mathf.Max(2f, maxRadius);

            // Layer 1: Luminous double shockwave rings + warm central pulse bloom
            _fx.SpawnRing(pos, "wink_outer", HotRose, 96, 0.45f, r, 0.48f, 0f, -9958, 38f);
            _fx.SpawnRing(pos, "wink_inner", Blush, 96, 0.30f, r * 0.82f, 0.52f, 0.06f, -9957, -56f);
            _fx.SpawnRing(pos, "wink_gold", WarmGold, 64, 0.25f, r * 0.52f, 0.36f, 0.02f, -9956, 70f);
            _fx.SpawnCue(
                VfxSpriteAtlas.GetSoftGlowSprite("wink_bloom", Rose, 64),
                pos + Vector2.up * 0.35f,
                Vector2.zero,
                0f,
                0.7f,
                r * 0.62f,
                r * 0.78f,
                0f,
                PixelDraw.Alpha(Blush, 0.55f),
                PixelDraw.Alpha(HotRose, 0f),
                0.34f,
                -9959
            );

            // Layer 2: Swirling sakura petals with 3D flutter tumble tracing the charm reach
            for (int i = 0; i < 12; i++)
            {
                float ang = (i / 12f) * Mathf.PI * 2f + Random.Range(-0.18f, 0.18f);
                Vector2 radial = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                Vector2 tangent = new Vector2(-radial.y, radial.x);
                float spd = r * Random.Range(1.25f, 1.80f);
                float life = Random.Range(0.55f, 0.86f);

                TransientParticle pt = _fx.AcquireParticle();
                pt.Sr = _ctx.AcquireTransientRenderer("WinkPetal", VfxSpriteAtlas.GetSakuraPetalSprite(i % 3), 5520);
                pt.Kind = TransientKind.SakuraSwirl;
                pt.ScaleMode = ScaleCurve.PopOut;
                pt.Pos = pos + radial * 0.50f + Vector2.up * 0.35f;
                pt.Vel = radial * spd + tangent * Random.Range(1.1f, 2.3f);
                pt.Drag = 2.85f;
                pt.TurbulenceAmp = 1.5f;
                pt.TurbulenceFreq = 5.2f;
                pt.TumbleSpeed = Random.Range(7f, 12f);
                pt.Phase = Random.Range(0f, Mathf.PI * 2f);
                pt.Life = life;
                pt.MaxLife = life;
                pt.StartScale = Random.Range(0.92f, 1.28f);
                pt.EndScale = 0.42f;
                pt.RotSpeed = Random.Range(-260f, 260f);
                pt.StartColor = Color.white;
                pt.EndColor = new Color(1f, 0.80f, 0.88f, 0f);
                _fx.AddTransientParticle(pt);
            }

            // Layer 3: Radiant sparkling motes + 4 floating charm hearts around the wave
            for (int i = 0; i < 10; i++)
            {
                float ang = (i / 10f) * Mathf.PI * 2f + Random.Range(-0.2f, 0.2f);
                float dist = Random.Range(0.55f, r * 0.65f);
                Vector2 p = pos + new Vector2(Mathf.Cos(ang) * dist, Mathf.Sin(ang) * dist + 0.35f);
                float life = Random.Range(0.38f, 0.64f);
                Color sCol = i % 2 == 0 ? PaleBlush : WarmGold;

                TransientParticle s = _fx.AcquireParticle();
                s.Sr = _ctx.AcquireTransientRenderer("WinkSparkle", VfxSpriteAtlas.GetSparkleSprite(1), 5530);
                s.Kind = TransientKind.Sparkle;
                s.ScaleMode = ScaleCurve.PopOut;
                s.Pos = p;
                s.Vel = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * Random.Range(1.4f, 3.0f);
                s.Drag = 3.2f;
                s.TwinkleSpeed = 26f;
                s.TwinkleAmp = 0.45f;
                s.Phase = Random.Range(0f, Mathf.PI * 2f);
                s.Life = life;
                s.MaxLife = life;
                s.StartScale = Random.Range(0.75f, 1.18f);
                s.EndScale = 0.14f;
                s.RotSpeed = Random.Range(-120f, 120f);
                s.UseMidColor = true;
                s.StartColor = Color.white;
                s.MidColor = sCol;
                s.EndColor = PixelDraw.Alpha(HotRose, 0f);
                _fx.AddTransientParticle(s);
            }

            for (int i = 0; i < 4; i++)
            {
                float ang = (i / 4f) * Mathf.PI * 2f + Random.Range(-0.3f, 0.3f);
                float spd = r * Random.Range(0.70f, 1.05f);
                float life = Random.Range(0.52f, 0.78f);

                TransientParticle h = _fx.AcquireParticle();
                h.Sr = _ctx.AcquireTransientRenderer("WinkHeart", VfxSpriteAtlas.GetPixelHeartSprite(i % 2 == 0 ? HotRose : Blush), 5540);
                h.Kind = TransientKind.Heart;
                h.ScaleMode = ScaleCurve.PopOut;
                h.Pos = pos + Vector2.up * 0.55f + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 0.45f;
                h.Vel = new Vector2(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd * 0.75f + 1.1f);
                h.Drag = 2.6f;
                h.Phase = Random.Range(0f, Mathf.PI * 2f);
                h.Life = life;
                h.MaxLife = life;
                h.StartScale = Random.Range(0.68f, 0.92f);
                h.EndScale = 0.32f;
                h.StartColor = Color.white;
                h.EndColor = new Color(1f, 1f, 1f, 0f);
                _fx.AddTransientParticle(h);
            }
        }
    }
}
