using UnityEngine;

namespace CrimsonCampus
{
    internal sealed partial class AtmosphereSuperPowerVfx
    {
        // Chrono Slow-Mo palette (antique gold & dark amethyst)
        private static readonly Color ChronoWhiteGold = new Color(1.000f, 0.984f, 0.922f, 1f); // #fffbeb
        private static readonly Color ChronoAmber = new Color(0.992f, 0.902f, 0.541f, 1f);     // #fde68a
        private static readonly Color ChronoGold = new Color(0.984f, 0.749f, 0.141f, 1f);      // #fbbf24
        private static readonly Color ChronoAmethyst = new Color(0.486f, 0.227f, 0.929f, 1f);  // #7c3aed
        private static readonly Color ChronoEnemyTrail = new Color(0.98f, 0.78f, 0.34f, 0.42f);
        private static readonly Color ChronoProjTrail = new Color(0.66f, 0.44f, 0.96f, 0.44f);

        public void SpawnChronoWave(Vector2 center, bool isEnter)
        {
            _ctx.EnsureContainers();

            if (isEnter)
            {
                // Single crisp golden shockwave expanding into suspended time
                _fx.SpawnRing(center, "chrono_gold_ring", ChronoGold, 96, 0.35f, 8.8f, 0.42f, 0f, 5608, 42f);

                // Discreet warm golden halo
                _fx.SpawnCue(
                    VfxSpriteAtlas.GetSoftGlowSprite("chrono_wave_bloom", ChronoGold, 64),
                    center,
                    Vector2.zero,
                    0f,
                    0.55f,
                    2.8f,
                    3.4f,
                    0f,
                    PixelDraw.Alpha(ChronoAmber, 0.38f),
                    PixelDraw.Alpha(ChronoGold, 0f),
                    0.32f,
                    5600
                );

                // 8 fine horological sparks braking sharply into suspended time
                const int enterSparkCount = 8;
                for (int i = 0; i < enterSparkCount; i++)
                {
                    float ang = (i / (float)enterSparkCount) * Mathf.PI * 2f + Random.Range(-0.16f, 0.16f);
                    float spd = Random.Range(5.2f, 8.2f);
                    float life = Random.Range(0.75f, 1.10f);

                    TransientParticle sp = _fx.AcquireParticle();
                    sp.Sr = _ctx.AcquireTransientRenderer("ChronoSpark", VfxSpriteAtlas.GetChronoSparkSprite(), 5625);
                    CrimsonHdrMaterials.ApplyGlow(sp.Sr);
                    sp.Kind = TransientKind.RuneFragment;
                    sp.ScaleMode = ScaleCurve.PopOut;
                    sp.Pos = center + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 0.25f;
                    sp.Vel = new Vector2(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd);
                    sp.Drag = 6.2f;
                    sp.RotSpeed = Random.Range(-95f, 95f);
                    sp.TwinkleSpeed = 14f;
                    sp.TwinkleAmp = 0.34f;
                    sp.Phase = Random.Range(0f, Mathf.PI * 2f);
                    sp.Life = life;
                    sp.MaxLife = life;
                    sp.StartScale = Random.Range(0.62f, 0.92f);
                    sp.EndScale = 0.16f;
                    sp.UseMidColor = true;
                    sp.StartColor = ChronoWhiteGold;
                    sp.MidColor = (i % 4 == 0) ? ChronoAmethyst : ChronoGold;
                    sp.EndColor = PixelDraw.Alpha(ChronoAmber, 0f);
                    _fx.AddTransientParticle(sp);
                }
            }
            else
            {
                // Reverse contracting implosion ring snapping back to the vampire
                _fx.SpawnRing(center, "chrono_exit_ring", ChronoAmber, 96, 7.2f, 0.25f, 0.28f, 0f, 5608, -82f);

                // Compact golden snap bloom at the center
                _fx.SpawnCue(
                    VfxSpriteAtlas.GetSoftGlowSprite("chrono_wave_bloom", ChronoGold, 64),
                    center,
                    Vector2.zero,
                    0f,
                    1.8f,
                    0.95f,
                    0.25f,
                    0f,
                    PixelDraw.Alpha(ChronoWhiteGold, 0.34f),
                    PixelDraw.Alpha(ChronoGold, 0f),
                    0.26f,
                    5600
                );

                // 6 converging horological sparks snapping inward toward the vampire
                const int exitSparkCount = 6;
                for (int i = 0; i < exitSparkCount; i++)
                {
                    float ang = (i / (float)exitSparkCount) * Mathf.PI * 2f + Random.Range(-0.18f, 0.18f);
                    Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                    const float life = 0.29f;

                    TransientParticle sp = _fx.AcquireParticle();
                    sp.Sr = _ctx.AcquireTransientRenderer("ChronoSpark", VfxSpriteAtlas.GetChronoSparkSprite(), 5625);
                    CrimsonHdrMaterials.ApplyGlow(sp.Sr);
                    sp.Kind = TransientKind.RuneFragment;
                    sp.ScaleMode = ScaleCurve.EaseOut;
                    sp.Pos = center + dir * 2.6f;
                    sp.Vel = -dir * 8.5f;
                    sp.Drag = 0f;
                    sp.OrientToVelocity = true;
                    sp.StretchBySpeed = 0.10f;
                    sp.Phase = Random.Range(0f, Mathf.PI * 2f);
                    sp.Life = life;
                    sp.MaxLife = life;
                    sp.StartScale = 0.45f;
                    sp.EndScale = 0.82f;
                    sp.UseMidColor = true;
                    sp.StartColor = PixelDraw.Alpha(ChronoAmber, 0.25f);
                    sp.MidColor = ChronoGold;
                    sp.EndColor = PixelDraw.Alpha(ChronoWhiteGold, 0f);
                    _fx.AddTransientParticle(sp);
                }
            }
        }

        public void SpawnChronoAmbientMote(Vector2 pos)
        {
            _ctx.EnsureContainers();

            float ang = Random.Range(0f, Mathf.PI * 2f);
            float spd = Random.Range(0.08f, 0.18f);
            float life = Random.Range(1.10f, 1.70f);

            TransientParticle p = _fx.AcquireParticle();
            p.Sr = _ctx.AcquireTransientRenderer("ChronoAmbientMote", VfxSpriteAtlas.GetChronoSparkSprite(), 5585);
            CrimsonHdrMaterials.ApplyGlow(p.Sr);
            p.Kind = TransientKind.RuneFragment;
            p.ScaleMode = ScaleCurve.BellPulse;
            p.Pos = pos;
            p.Vel = new Vector2(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd);
            p.Drag = 0.25f;
            p.RotSpeed = Random.Range(-18f, 18f);
            p.TwinkleSpeed = Random.Range(3.2f, 5.4f);
            p.TwinkleAmp = 0.30f;
            p.Phase = Random.Range(0f, Mathf.PI * 2f);
            p.Life = life;
            p.MaxLife = life;
            p.StartScale = Random.Range(0.38f, 0.68f);
            p.EndScale = 0.08f;
            p.UseMidColor = true;
            p.StartColor = PixelDraw.Alpha(ChronoWhiteGold, 0.05f);
            p.MidColor = PixelDraw.Alpha(ChronoAmber, Random.Range(0.68f, 0.88f));
            p.EndColor = PixelDraw.Alpha(ChronoGold, 0f);
            _fx.AddTransientParticle(p);
        }

        public void SpawnChronoGhostTrail(Sprite sprite, Vector3 worldPos, bool flipX, bool isProjectile = false)
        {
            _ctx.EnsureContainers();
            float duration = isProjectile ? 0.20f : 0.28f;
            Color tint = isProjectile ? ChronoProjTrail : ChronoEnemyTrail;
            Color endTint = isProjectile
                ? PixelDraw.Alpha(ChronoAmethyst, 0f)
                : PixelDraw.Alpha(ChronoAmber, 0f);
            _fx.SpawnAfterimage(sprite, worldPos, flipX, tint, duration, 5395, null, 0f, endTint);
        }
    }
}
