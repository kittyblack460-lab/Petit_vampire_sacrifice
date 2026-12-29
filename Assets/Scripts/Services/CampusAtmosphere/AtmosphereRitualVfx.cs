using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Sacrifice, altar vortex, fang bite, ascension, and upgrade multilayer VFX recipes.</summary>
    internal sealed class AtmosphereRitualVfx
    {
        private static readonly Color Crimson = new Color(0.882f, 0.114f, 0.282f, 1f);
        private static readonly Color DeepBlood = new Color(0.624f, 0.071f, 0.224f, 1f);
        private static readonly Color Gold = new Color(0.992f, 0.878f, 0.278f, 1f);
        private static readonly Color WarmIvory = new Color(1f, 0.984f, 0.922f, 1f);
        private static readonly Color RubyViolet = new Color(0.753f, 0.149f, 0.827f, 1f);
        private static readonly Color Rose = new Color(0.984f, 0.443f, 0.522f, 1f);
        private static readonly Color HotRose = new Color(0.957f, 0.247f, 0.369f, 1f);
        private static readonly Color FlameOrange = new Color(0.976f, 0.451f, 0.086f, 1f);

        private readonly AtmosphereContext _ctx;
        private readonly AtmosphereTransientFx _fx;
        private readonly AtmosphereSacrificeTierVfx _tierVfx;

        public AtmosphereRitualVfx(AtmosphereContext ctx, AtmosphereTransientFx fx)
        {
            _ctx = ctx;
            _fx = fx;
            _tierVfx = new AtmosphereSacrificeTierVfx(ctx, fx);
        }

        public void SpawnSacrificeClimax(Vector2 center, int count, bool atAltar, bool calmSingleColor = false)
        {
            _ctx.EnsureContainers();
            if (calmSingleColor)
            {
                // Single thin, calm crimson wave expanding cleanly from the sacrifice altar
                _fx.SpawnSoftRing(center, "sac_duel_crimson_thin", Crimson, 96, 0.70f, 6.6f, 0.78f, 0f, 5150, 8f, 0.50f);

                int calmDropCount = CrimsonVfxSettings.ScaleCount(3, 2);
                for (int i = 0; i < calmDropCount; i++)
                {
                    float ang = (i / (float)Mathf.Max(1, calmDropCount)) * Mathf.PI * 2f + Random.Range(-0.25f, 0.25f);
                    float spd = Random.Range(1.6f, 3.0f);
                    float life = Random.Range(0.36f, 0.55f);

                    TransientParticle dr = _fx.AcquireParticle();
                    dr.Sr = _ctx.AcquireTransientRenderer("SacBloodDrop", EnvArtV2.Fit("goutte_sang", 1, VfxSpriteAtlas.GetBloodDropSprite(1)), 5745);
                    dr.Kind = TransientKind.BloodDrop;
                    dr.ScaleMode = ScaleCurve.PopOut;
                    dr.Pos = center + Vector2.up * 0.28f + Random.insideUnitCircle * 0.28f;
                    dr.Vel = new Vector2(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd * 0.65f + Random.Range(1.0f, 2.0f));
                    dr.Drag = 2.0f;
                    dr.Gravity = 7.0f;
                    dr.OrientToVelocity = true;
                    dr.StretchBySpeed = 0.10f;
                    dr.Life = life;
                    dr.MaxLife = life;
                    dr.StartScale = Random.Range(0.60f, 0.80f);
                    dr.EndScale = 0.22f;
                    dr.UseMidColor = true;
                    dr.StartColor = PixelDraw.Alpha(Crimson, 0.65f);
                    dr.MidColor = PixelDraw.Alpha(Crimson, 0.55f);
                    dr.EndColor = PixelDraw.Alpha(DeepBlood, 0f);
                    _fx.AddTransientParticle(dr);
                }
                return;
            }

            SacrificeImpactProfile profile = SacrificeImpactCalculator.Evaluate(count, atAltar);
            float scaleBoost = profile.ScaleBoost;
            int tierIndex = (int)profile.Tier;
            int rawCount = profile.RawCount;
            float ringScale = Mathf.Min(scaleBoost, 2.25f);
            float bloomScale = Mathf.Min(scaleBoost, 2.15f);

            // Layer 1: Staggered crimson, gold, and ruby-violet shockwaves
            _fx.SpawnRing(center, "sac_crimson", Crimson, 96, 0.50f, 8.4f * ringScale, 0.62f, 0f, 5150, 32f);
            _fx.SpawnRing(center, "sac_gold", Gold, 96, 0.40f, 6.6f * ringScale, 0.58f, 0.06f, 5151, -46f);
            if (atAltar || rawCount >= 3)
            {
                _fx.SpawnRing(center, "sac_ruby", RubyViolet, 96, 0.30f, 4.9f * ringScale, 0.54f, 0.13f, 5152, 62f);
            }

            // Layer 2: Central radiant bloom + crisp pixel-art impact flash
            Color bloomCol = atAltar ? Gold : Crimson;
            _fx.SpawnCue(
                EnvArtV2.Fit("halo_rond", 0, VfxSpriteAtlas.GetSoftGlowSprite("sac_climax_bloom", bloomCol, 64)),
                center + Vector2.up * 0.35f,
                Vector2.zero,
                0f,
                1.2f,
                5.6f * bloomScale,
                7.2f * bloomScale,
                0f,
                PixelDraw.Alpha(bloomCol, 0.86f),
                PixelDraw.Alpha(Crimson, 0f),
                0.56f,
                5145
            );

            _fx.SpawnCue(
                EnvArtV2.Fit("onde_sacrifice", 0, VfxSpriteAtlas.GetPixelHaloSprite("sac_impact_halo", atAltar ? WarmIvory : Rose, 48)),
                center + Vector2.up * 0.35f,
                Vector2.zero,
                0f,
                0.6f,
                3.4f * bloomScale,
                4.2f * bloomScale,
                120f,
                new Color(1f, 0.96f, 0.90f, 0.92f),
                PixelDraw.Alpha(Crimson, 0f),
                0.30f,
                5155
            );

            // Layer 3: Swirling blood vortex droplets spiraling inward into the ritual core
            int vortexBase = Mathf.Clamp(5 + rawCount / 3 + tierIndex, 5, 8 + tierIndex);
            int vortexCount = CrimsonVfxSettings.ScaleCount(vortexBase, 3);
            for (int i = 0; i < vortexCount; i++)
            {
                float startAng = (i / (float)vortexCount) * Mathf.PI * 2f + Random.Range(-0.2f, 0.2f);
                float life = Random.Range(0.45f, 0.72f);

                TransientParticle vx = _fx.AcquireParticle();
                vx.Sr = _ctx.AcquireTransientRenderer("SacVortex", EnvArtV2.Fit("goutte_sang", i % 3, VfxSpriteAtlas.GetBloodDropSprite(i % 3)), 5735);
                vx.Kind = TransientKind.VortexSwirl;
                vx.ScaleMode = ScaleCurve.BellPulse;
                vx.Anchor = center + Vector2.up * 0.25f;
                vx.Pos = vx.Anchor;
                vx.Phase = startAng;
                vx.OrbitRadius = Random.Range(2.4f, 3.8f) * scaleBoost;
                vx.EndOrbitRadius = 0.18f;
                vx.OrbitSpeed = Random.Range(5.5f, 8.2f) * (atAltar ? 1.15f : 1f);
                vx.RiseSpeed = Random.Range(0.6f, 1.6f);
                vx.RotSpeed = Random.Range(-220f, 220f);
                vx.Life = life;
                vx.MaxLife = life;
                vx.StartScale = Random.Range(0.95f, 1.35f);
                vx.EndScale = 0.22f;
                vx.UseMidColor = true;
                vx.StartColor = Rose;
                vx.MidColor = Crimson;
                vx.EndColor = PixelDraw.Alpha(Gold, 0f);
                _fx.AddTransientParticle(vx);
            }

            // Layer 4: Rising orbiting arcane gothic rune fragments
            int runeBase = atAltar
                ? Mathf.Clamp(4 + rawCount / 4 + tierIndex, 4, 7 + tierIndex)
                : Mathf.Clamp(3 + rawCount / 4 + tierIndex, 3, 6 + tierIndex);
            int runeCount = CrimsonVfxSettings.ScaleCount(runeBase, 2);
            for (int i = 0; i < runeCount; i++)
            {
                float ang = (i / (float)runeCount) * Mathf.PI * 2f;
                float life = Random.Range(0.75f, 1.25f);
                Color runeCol = (i % 2 == 0) ? Gold : Rose;

                TransientParticle rn = _fx.AcquireParticle();
                rn.Sr = _ctx.AcquireTransientRenderer("SacRune", EnvArtV2.Fit("rune_volante", i % 4, VfxSpriteAtlas.GetRuneFragmentSprite(i % 4)), 5755);
                rn.Kind = TransientKind.SpiralStar;
                rn.ScaleMode = ScaleCurve.PopOut;
                rn.Anchor = center + Vector2.up * 0.25f;
                rn.Pos = rn.Anchor;
                rn.Phase = ang;
                rn.OrbitRadius = Random.Range(1.2f, 2.5f) * scaleBoost;
                rn.OrbitSpeed = (atAltar ? 3.4f : 2.6f) * (i % 2 == 0 ? 1f : -0.85f);
                rn.RiseSpeed = Random.Range(2.2f, 3.6f);
                rn.TumbleSpeed = Random.Range(4.0f, 7.5f);
                rn.TwinkleSpeed = 16f;
                rn.TwinkleAmp = 0.35f;
                rn.Life = life;
                rn.MaxLife = life;
                rn.StartScale = Random.Range(0.85f, 1.25f);
                rn.EndScale = 0.24f;
                rn.UseMidColor = true;
                rn.StartColor = WarmIvory;
                rn.MidColor = runeCol;
                rn.EndColor = PixelDraw.Alpha(Crimson, 0f);
                _fx.AddTransientParticle(rn);
            }

            // Layer 5: Crimson blood splash droplets arcing outward with gravity
            int dropBase = Mathf.Clamp(5 + rawCount / 3 + tierIndex, 5, 8 + tierIndex);
            int dropCount = CrimsonVfxSettings.ScaleCount(dropBase, 3);
            for (int i = 0; i < dropCount; i++)
            {
                float ang = Random.Range(0f, Mathf.PI * 2f);
                float spd = Random.Range(2.2f, 5.2f) * scaleBoost;
                float life = Random.Range(0.45f, 0.80f);

                TransientParticle dr = _fx.AcquireParticle();
                dr.Sr = _ctx.AcquireTransientRenderer("SacBloodDrop", EnvArtV2.Fit("goutte_sang", 1, VfxSpriteAtlas.GetBloodDropSprite(1)), 5745);
                dr.Kind = TransientKind.BloodDrop;
                dr.ScaleMode = ScaleCurve.PopOut;
                dr.Pos = center + Vector2.up * 0.35f + Random.insideUnitCircle * 0.45f;
                dr.Vel = new Vector2(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd * 0.65f + Random.Range(2.0f, 4.2f));
                dr.Drag = 1.6f;
                dr.Gravity = 7.2f;
                dr.OrientToVelocity = true;
                dr.StretchBySpeed = 0.14f;
                dr.Life = life;
                dr.MaxLife = life;
                dr.StartScale = Random.Range(0.75f, 1.15f);
                dr.EndScale = 0.30f;
                dr.UseMidColor = true;
                dr.StartColor = Color.white;
                dr.MidColor = Crimson;
                dr.EndColor = PixelDraw.Alpha(DeepBlood, 0f);
                _fx.AddTransientParticle(dr);
            }

            // Layer 6: Ascending 3-stage heat ember fountain (white-hot -> flame -> crimson ash)
            int emberBase = Mathf.Clamp(7 + rawCount / 2 + tierIndex * 2, 7, 10 + tierIndex * 2);
            int emberCount = CrimsonVfxSettings.ScaleCount(emberBase, 4);
            for (int i = 0; i < emberCount; i++)
            {
                float ang = Random.Range(0f, Mathf.PI * 2f);
                float spread = Random.Range(0.45f, 3.4f) * scaleBoost;
                float life = Random.Range(0.68f, 1.30f);

                TransientParticle em = _fx.AcquireParticle();
                em.Sr = _ctx.AcquireTransientRenderer("SacEmber", EnvArtV2.Fit("braise", i % 4, VfxSpriteAtlas.GetEmberSprite()), 5740);
                em.Kind = TransientKind.Ember;
                em.ScaleMode = ScaleCurve.PopOut;
                em.Pos = center + Random.insideUnitCircle * 0.85f;
                em.Vel = new Vector2(Mathf.Cos(ang) * spread, Random.Range(2.5f, 5.6f));
                em.Drag = 1.45f;
                em.Gravity = -0.85f;
                em.TurbulenceAmp = 2.2f;
                em.TurbulenceFreq = 5.4f;
                em.TwinkleSpeed = 20f;
                em.TwinkleAmp = 0.32f;
                em.Phase = Random.Range(0f, Mathf.PI * 2f);
                em.Life = life;
                em.MaxLife = life;
                em.StartScale = Random.Range(0.80f, 1.38f);
                em.EndScale = 0.22f;
                em.UseMidColor = true;
                em.StartColor = WarmIvory;
                em.MidColor = FlameOrange;
                em.EndColor = PixelDraw.Alpha(Crimson, 0f);
                _fx.AddTransientParticle(em);
            }

            // Layer 7: Ascending golden & rose star glints
            int sparkBase = Mathf.Clamp(5 + rawCount / 3 + tierIndex, 5, 8 + tierIndex);
            int sparkCount = CrimsonVfxSettings.ScaleCount(sparkBase, 3);
            for (int i = 0; i < sparkCount; i++)
            {
                float ang = (i / (float)sparkCount) * Mathf.PI * 2f + Random.Range(-0.2f, 0.2f);
                float radSpd = Random.Range(1.9f, 4.6f);
                Color sCol = (i % 2 == 0) ? Gold : Rose;
                float life = Random.Range(0.55f, 1.05f);

                TransientParticle sp = _fx.AcquireParticle();
                sp.Sr = _ctx.AcquireTransientRenderer("SacSparkle", EnvArtV2.Fit("etincelle", i % 6, VfxSpriteAtlas.GetSparkleSprite(1)), 5760);
                sp.Kind = TransientKind.Sparkle;
                sp.ScaleMode = ScaleCurve.PopOut;
                sp.Pos = center + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * Random.Range(0.2f, 1.0f);
                sp.Vel = new Vector2(Mathf.Cos(ang) * radSpd, Mathf.Sin(ang) * radSpd * 0.6f + Random.Range(1.6f, 3.8f));
                sp.Drag = 2.0f;
                sp.TwinkleSpeed = 24f;
                sp.TwinkleAmp = 0.40f;
                sp.Phase = Random.Range(0f, Mathf.PI * 2f);
                sp.Life = life;
                sp.MaxLife = life;
                sp.StartScale = Random.Range(0.85f, 1.35f);
                sp.EndScale = 0.16f;
                sp.RotSpeed = Random.Range(-130f, 130f);
                sp.UseMidColor = true;
                sp.StartColor = Color.white;
                sp.MidColor = sCol;
                sp.EndColor = PixelDraw.Alpha(sCol, 0f);
                _fx.AddTransientParticle(sp);
            }

            // Layer 8: Tier-specific climax escalation (Grand 10 / Major 20 / Cataclysm 30+)
            if (profile.Tier >= SacrificeImpactTier.Grand10)
            {
                _tierVfx.SpawnTierEscalation(center, profile);
            }
        }

        public void SpawnFangBiteImpact(Vector2 pos)
        {
            _ctx.EnsureContainers();

            // Crisp crimson bite snap ring + blood droplet splash
            _fx.SpawnRing(pos, "bite_snap_ring", Crimson, 64, 0.25f, 2.2f, 0.32f, 0f, 5765, -80f);

            for (int i = 0; i < 8; i++)
            {
                float ang = Random.Range(0f, Mathf.PI * 2f);
                float spd = Random.Range(2.4f, 5.0f);
                float life = Random.Range(0.32f, 0.58f);

                TransientParticle d = _fx.AcquireParticle();
                d.Sr = _ctx.AcquireTransientRenderer("BiteBlood", EnvArtV2.Fit("goutte_sang", i % 2, VfxSpriteAtlas.GetBloodDropSprite(i % 2)), 5770);
                d.Kind = TransientKind.BloodDrop;
                d.ScaleMode = ScaleCurve.PopOut;
                d.Pos = pos + Random.insideUnitCircle * 0.25f;
                d.Vel = new Vector2(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd * 0.7f + 1.4f);
                d.Drag = 2.2f;
                d.Gravity = 6.8f;
                d.OrientToVelocity = true;
                d.StretchBySpeed = 0.16f;
                d.Life = life;
                d.MaxLife = life;
                d.StartScale = Random.Range(0.70f, 1.08f);
                d.EndScale = 0.25f;
                d.UseMidColor = true;
                d.StartColor = Rose;
                d.MidColor = Crimson;
                d.EndColor = PixelDraw.Alpha(DeepBlood, 0f);
                _fx.AddTransientParticle(d);
            }
        }

        public void SpawnAscensionClimax(Vector2 pos)
        {
            _ctx.EnsureContainers();

            // Grand golden-crimson ascension rings + ascending rune vortex + radiant streaks
            _fx.SpawnRing(pos, "ascend_gold_1", Gold, 96, 0.5f, 7.5f, 0.72f, 0f, 5580, 40f);
            _fx.SpawnRing(pos, "ascend_crimson", Crimson, 96, 0.35f, 5.4f, 0.66f, 0.09f, 5581, -55f);
            _fx.SpawnRing(pos, "ascend_gold_2", WarmIvory, 64, 0.25f, 3.6f, 0.52f, 0.16f, 5582, 80f);

            for (int i = 0; i < 10; i++)
            {
                float ang = (i / 10f) * Mathf.PI * 2f;
                float life = Random.Range(0.85f, 1.35f);

                TransientParticle rn = _fx.AcquireParticle();
                rn.Sr = _ctx.AcquireTransientRenderer("AscendRune", VfxSpriteAtlas.GetRuneFragmentSprite(i % 4), 5790);
                rn.Kind = TransientKind.SpiralStar;
                rn.ScaleMode = ScaleCurve.PopOut;
                rn.Anchor = pos;
                rn.Pos = pos;
                rn.Phase = ang;
                rn.OrbitRadius = Random.Range(1.0f, 2.2f);
                rn.OrbitSpeed = 4.5f;
                rn.RiseSpeed = Random.Range(2.8f, 4.4f);
                rn.TumbleSpeed = 6.5f;
                rn.TwinkleSpeed = 18f;
                rn.TwinkleAmp = 0.35f;
                rn.Life = life;
                rn.MaxLife = life;
                rn.StartScale = Random.Range(0.90f, 1.30f);
                rn.EndScale = 0.22f;
                rn.UseMidColor = true;
                rn.StartColor = WarmIvory;
                rn.MidColor = Gold;
                rn.EndColor = PixelDraw.Alpha(HotRose, 0f);
                _fx.AddTransientParticle(rn);
            }
        }

        public void SpawnUpgradeBurst(Vector2 pos)
        {
            _ctx.EnsureContainers();

            // Layer 1: Expanding golden & rose shockwaves + radiant bloom + crisp halo
            _fx.SpawnRing(pos + Vector2.up * 0.4f, "upgrade_gold", Gold, 96, 0.35f, 3.4f, 0.52f, 0f, 5260, 52f);
            _fx.SpawnRing(pos + Vector2.up * 0.4f, "upgrade_rose", HotRose, 64, 0.25f, 2.3f, 0.46f, 0.08f, 5261, -66f);
            _fx.SpawnCue(
                EnvArtV2.Fit("halo_rond", 0, VfxSpriteAtlas.GetSoftGlowSprite("upgrade_bloom", Gold, 64)),
                pos + Vector2.up * 0.6f,
                Vector2.zero,
                0f,
                0.8f,
                3.0f,
                3.6f,
                0f,
                PixelDraw.Alpha(Gold, 0.78f),
                PixelDraw.Alpha(Gold, 0f),
                0.48f,
                5255
            );

            // Layer 2: Ascending gothic rune fragments
            for (int i = 0; i < 5; i++)
            {
                float ang = (i / 5f) * Mathf.PI * 2f;
                float life = Random.Range(0.72f, 1.05f);

                TransientParticle rn = _fx.AcquireParticle();
                rn.Sr = _ctx.AcquireTransientRenderer("UpgradeRune", EnvArtV2.Fit("rune_volante", i % 4, VfxSpriteAtlas.GetRuneFragmentSprite(i % 4)), 5785);
                rn.Kind = TransientKind.SpiralStar;
                rn.ScaleMode = ScaleCurve.PopOut;
                rn.Anchor = pos + Vector2.up * 0.35f;
                rn.Pos = rn.Anchor;
                rn.Phase = ang;
                rn.OrbitRadius = Random.Range(0.75f, 1.25f);
                rn.OrbitSpeed = -4.2f;
                rn.RiseSpeed = Random.Range(2.1f, 3.1f);
                rn.TumbleSpeed = 5.5f;
                rn.Life = life;
                rn.MaxLife = life;
                rn.StartScale = Random.Range(0.78f, 1.05f);
                rn.EndScale = 0.20f;
                rn.UseMidColor = true;
                rn.StartColor = WarmIvory;
                rn.MidColor = Gold;
                rn.EndColor = PixelDraw.Alpha(HotRose, 0f);
                _fx.AddTransientParticle(rn);
            }

            // Layer 3: Spiral rising golden stars
            for (int i = 0; i < 12; i++)
            {
                float startAng = (i / 12f) * Mathf.PI * 2f;
                float life = Random.Range(0.75f, 1.15f);
                Color starCol = (i % 3 == 0) ? WarmIvory : Gold;

                TransientParticle st = _fx.AcquireParticle();
                st.Sr = _ctx.AcquireTransientRenderer("UpgradeSpiralStar", EnvArtV2.Fit("etincelle", i % 6, VfxSpriteAtlas.GetSparkleSprite(i % 3)), 5780);
                st.Kind = TransientKind.SpiralStar;
                st.ScaleMode = ScaleCurve.PopOut;
                st.Pos = pos + Vector2.up * 0.25f;
                st.Anchor = pos + Vector2.up * 0.25f;
                st.Life = life;
                st.MaxLife = life;
                st.StartScale = Random.Range(0.75f, 1.15f);
                st.EndScale = 0.18f;
                st.Phase = startAng;
                st.OrbitRadius = Random.Range(0.65f, 1.38f);
                st.OrbitSpeed = Random.Range(4.8f, 6.8f);
                st.RiseSpeed = Random.Range(2.0f, 3.2f);
                st.RotSpeed = Random.Range(-140f, 140f);
                st.TwinkleSpeed = 22f;
                st.TwinkleAmp = 0.35f;
                st.UseMidColor = true;
                st.StartColor = WarmIvory;
                st.MidColor = starCol;
                st.EndColor = PixelDraw.Alpha(HotRose, 0f);
                _fx.AddTransientParticle(st);
            }

            // Layer 4: Radial velocity-stretched golden spark streaks
            for (int i = 0; i < 8; i++)
            {
                float ang = (i / 8f) * Mathf.PI * 2f + Random.Range(-0.18f, 0.18f);
                float spd = Random.Range(2.4f, 4.4f);
                float life = Random.Range(0.34f, 0.58f);

                TransientParticle em = _fx.AcquireParticle();
                em.Sr = _ctx.AcquireTransientRenderer("UpgradeStreak", EnvArtV2.Fit("trainee_etincelle", 0, VfxSpriteAtlas.GetSparkStreakSprite()), 5770);
                em.Kind = TransientKind.SparkStreak;
                em.ScaleMode = ScaleCurve.EaseOut;
                em.Pos = pos + Vector2.up * 0.55f;
                em.Vel = new Vector2(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd + 0.8f);
                em.Drag = 3.2f;
                em.OrientToVelocity = true;
                em.StretchBySpeed = 0.20f;
                em.Life = life;
                em.MaxLife = life;
                em.StartScale = Random.Range(0.78f, 1.10f);
                em.EndScale = 0.18f;
                em.UseMidColor = true;
                em.StartColor = WarmIvory;
                em.MidColor = Gold;
                em.EndColor = PixelDraw.Alpha(HotRose, 0f);
                _fx.AddTransientParticle(em);
            }
        }
    }
}
