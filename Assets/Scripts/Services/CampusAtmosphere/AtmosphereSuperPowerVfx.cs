using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Super-power VFX recipes (Ethereal Invisibility, Chrono Slow-Mo, Glacial Freeze)
    /// built on top of pooled AtmosphereTransientFx (zero-GC).
    /// </summary>
    internal sealed class AtmosphereSuperPowerVfx
    {
        // Ethereal Invisibility palette (moonlight opal & pale turquoise)
        private static readonly Color OpalDecoyTint = new Color(0.84f, 0.96f, 0.98f, 0.62f);
        private static readonly Color OpalPearl = new Color(0.973f, 0.980f, 0.988f, 1f);      // #f8fafc
        private static readonly Color OpalSilver = new Color(0.886f, 0.910f, 0.941f, 1f);     // #e2e8f0
        private static readonly Color OpalTurquoise = new Color(0.600f, 0.965f, 0.894f, 1f);  // #99f6e4

        // Chrono Slow-Mo palette (antique gold & dark amethyst)
        private static readonly Color ChronoWhiteGold = new Color(1.000f, 0.984f, 0.922f, 1f); // #fffbeb
        private static readonly Color ChronoAmber = new Color(0.992f, 0.902f, 0.541f, 1f);     // #fde68a
        private static readonly Color ChronoGold = new Color(0.984f, 0.749f, 0.141f, 1f);      // #fbbf24
        private static readonly Color ChronoAmethyst = new Color(0.486f, 0.227f, 0.929f, 1f);  // #7c3aed
        private static readonly Color ChronoEnemyTrail = new Color(0.98f, 0.78f, 0.34f, 0.42f);
        private static readonly Color ChronoProjTrail = new Color(0.66f, 0.44f, 0.96f, 0.44f);

        // Glacial Freeze palette (abyss glacier blue & diamond boreal frost)
        private static readonly Color FrostDiamond = new Color(0.941f, 0.976f, 1.000f, 1f);   // #f0f9ff
        private static readonly Color FrostPaleIce = new Color(0.878f, 0.949f, 0.996f, 1f);   // #e0f2fe
        private static readonly Color FrostMint = new Color(0.812f, 0.980f, 0.996f, 1f);      // #cffafe
        private static readonly Color FrostSky = new Color(0.220f, 0.741f, 0.973f, 1f);       // #38bdf8

        private readonly AtmosphereContext _ctx;
        private readonly AtmosphereTransientFx _fx;

        public AtmosphereSuperPowerVfx(AtmosphereContext ctx, AtmosphereTransientFx fx)
        {
            _ctx = ctx;
            _fx = fx;
        }

        public void SpawnInvisMistWisp(Vector2 pos, Color tint)
        {
            _ctx.EnsureContainers();
            int count = Random.value < 0.55f ? 2 : 1;
            Color safeTint = new Color(tint.r, tint.g, tint.b, 1f);
            float baseAlpha = Mathf.Clamp(tint.a > 0.01f ? tint.a : 0.65f, 0.42f, 0.80f);

            for (int i = 0; i < count; i++)
            {
                float life = Random.Range(0.58f, 0.94f);
                TransientParticle p = _fx.AcquireParticle();
                p.Sr = _ctx.AcquireTransientRenderer("InvisMistWisp", VfxSpriteAtlas.GetEtherWispSprite(Random.Range(0, 2)), 5602);
                p.Kind = TransientKind.RuneFragment;
                p.ScaleMode = ScaleCurve.EaseOut;
                p.Pos = pos + new Vector2(Random.Range(-0.42f, 0.42f), Random.Range(0.06f, 0.76f));
                p.Vel = new Vector2(Random.Range(-0.34f, 0.34f), Random.Range(0.55f, 1.15f));
                p.Drag = 1.15f;
                p.TurbulenceAmp = 1.55f;
                p.TurbulenceFreq = Random.Range(3.4f, 4.8f);
                p.RotSpeed = Random.Range(-34f, 34f);
                p.Phase = Random.Range(0f, Mathf.PI * 2f);
                p.Life = life;
                p.MaxLife = life;
                p.StartScale = Random.Range(0.74f, 1.08f);
                p.EndScale = Random.Range(1.18f, 1.54f);
                p.UseMidColor = true;
                p.StartColor = PixelDraw.Alpha(Color.Lerp(safeTint, OpalPearl, 0.32f), baseAlpha);
                p.MidColor = PixelDraw.Alpha(Color.Lerp(safeTint, OpalTurquoise, 0.25f), baseAlpha * 0.65f);
                p.EndColor = PixelDraw.Alpha(safeTint, 0f);
                _fx.AddTransientParticle(p);
            }
        }

        public void SpawnInvisDecoyFade(Sprite sprite, Vector3 worldPos, bool flipX)
        {
            _ctx.EnsureContainers();

            // Opal/silver ghost silhouette lingering briefly where the vampire vanished
            _fx.SpawnAfterimage(sprite, worldPos, flipX, OpalDecoyTint, 0.85f, 5596);

            // Soft lunar veil bloom at decoy origin
            Vector2 basePos = new Vector2(worldPos.x, worldPos.y + 0.50f);
            _fx.SpawnCue(
                VfxSpriteAtlas.GetSoftGlowSprite("invis_decoy_bloom", OpalTurquoise, 64),
                basePos,
                Vector2.up * 0.25f,
                0f,
                0.75f,
                1.90f,
                2.45f,
                0f,
                PixelDraw.Alpha(OpalSilver, 0.48f),
                PixelDraw.Alpha(OpalTurquoise, 0f),
                0.55f,
                5594
            );

            // 6 ascending lunar mist wisps rising off the decoy silhouette
            for (int i = 0; i < 6; i++)
            {
                float frac = i / 6f;
                float life = Random.Range(0.72f, 1.10f);
                TransientParticle w = _fx.AcquireParticle();
                w.Sr = _ctx.AcquireTransientRenderer("DecoyEtherWisp", VfxSpriteAtlas.GetEtherWispSprite(i & 1), 5605);
                w.Kind = TransientKind.RuneFragment;
                w.ScaleMode = ScaleCurve.EaseOut;
                w.Pos = new Vector2(
                    worldPos.x + Mathf.Lerp(-0.36f, 0.36f, frac) + Random.Range(-0.10f, 0.10f),
                    worldPos.y + Random.Range(0.12f, 1.05f));
                w.Vel = new Vector2(Random.Range(-0.36f, 0.36f), Random.Range(0.85f, 1.62f));
                w.Drag = 1.25f;
                w.TurbulenceAmp = 1.70f;
                w.TurbulenceFreq = Random.Range(3.2f, 4.6f);
                w.RotSpeed = Random.Range(-42f, 42f);
                w.Phase = Random.Range(0f, Mathf.PI * 2f);
                w.Life = life;
                w.MaxLife = life;
                w.StartScale = Random.Range(0.78f, 1.14f);
                w.EndScale = Random.Range(1.26f, 1.66f);
                w.UseMidColor = true;
                w.StartColor = PixelDraw.Alpha(OpalPearl, 0.78f);
                w.MidColor = PixelDraw.Alpha(i % 2 == 0 ? OpalSilver : OpalTurquoise, 0.52f);
                w.EndColor = PixelDraw.Alpha(OpalTurquoise, 0f);
                _fx.AddTransientParticle(w);
            }
        }

        public void SpawnConfusionCue(Vector2 pos)
        {
            _ctx.EnsureContainers();
            Vector2 markPos = pos + Vector2.up * 0.28f;

            // Subtle opal pop halo behind the "?" so it reads cleanly on dark/bright areas
            _fx.SpawnCue(
                VfxSpriteAtlas.GetPixelHaloSprite("confusion_opal_halo", OpalTurquoise, 32),
                markPos,
                Vector2.up * 0.45f,
                0f,
                0.28f,
                0.95f,
                1.15f,
                30f,
                PixelDraw.Alpha(OpalSilver, 0.48f),
                PixelDraw.Alpha(OpalTurquoise, 0f),
                0.32f,
                5715
            );

            TransientParticle q = _fx.AcquireParticle();
            q.Sr = _ctx.AcquireTransientRenderer("ConfusionMark", VfxSpriteAtlas.GetConfusionMarkSprite(), 5720);
            q.Kind = TransientKind.RuneFragment;
            q.ScaleMode = ScaleCurve.PopOut;
            q.Pos = markPos;
            q.Vel = new Vector2(Random.Range(-0.10f, 0.10f), 0.72f);
            q.Drag = 1.35f;
            q.TurbulenceAmp = 0.42f;
            q.TurbulenceFreq = 4.2f;
            q.Phase = Random.Range(0f, Mathf.PI * 2f);
            q.Life = 0.95f;
            q.MaxLife = 0.95f;
            q.StartScale = 1.05f;
            q.EndScale = 0.80f;
            q.UseMidColor = true;
            q.StartColor = OpalSilver;
            q.MidColor = OpalTurquoise;
            q.EndColor = PixelDraw.Alpha(OpalTurquoise, 0f);
            _fx.AddTransientParticle(q);
        }

        public void SpawnChronoWave(Vector2 center, bool isEnter)
        {
            _ctx.EnsureContainers();

            float goldEndR = isEnter ? 8.5f : 6.0f;
            float amethystEndR = isEnter ? 7.2f : 5.0f;
            float goldDur = isEnter ? 0.52f : 0.30f;
            float amethystDur = isEnter ? 0.48f : 0.26f;

            // Double horological shockwave: antique gold outer + dark amethyst inner echo
            _fx.SpawnRing(center, "chrono_gold_ring", ChronoGold, 96, 0.35f, goldEndR, goldDur, 0f, 5608, isEnter ? 46f : -68f);
            _fx.SpawnRing(center, "chrono_amethyst_ring", ChronoAmethyst, 96, 0.25f, amethystEndR, amethystDur, isEnter ? 0.05f : 0.025f, 5605, isEnter ? -58f : 78f);

            // Warm horological flash core
            _fx.SpawnCue(
                VfxSpriteAtlas.GetSoftGlowSprite("chrono_wave_bloom", ChronoGold, 64),
                center,
                Vector2.zero,
                0f,
                0.65f,
                isEnter ? 3.8f : 2.6f,
                isEnter ? 4.8f : 3.2f,
                0f,
                PixelDraw.Alpha(ChronoAmber, isEnter ? 0.62f : 0.48f),
                PixelDraw.Alpha(ChronoAmethyst, 0f),
                isEnter ? 0.38f : 0.24f,
                5600
            );

            // 10-14 golden 4-point horological sparks bursting out and sharply braking in suspended time
            int sparkCount = isEnter ? 14 : 10;
            for (int i = 0; i < sparkCount; i++)
            {
                float ang = (i / (float)sparkCount) * Mathf.PI * 2f + Random.Range(-0.18f, 0.18f);
                float spd = isEnter ? Random.Range(4.8f, 9.2f) : Random.Range(3.6f, 6.8f);
                float life = isEnter ? Random.Range(0.75f, 1.15f) : Random.Range(0.38f, 0.62f);

                TransientParticle sp = _fx.AcquireParticle();
                sp.Sr = _ctx.AcquireTransientRenderer("ChronoSpark", VfxSpriteAtlas.GetChronoSparkSprite(), 5625);
                sp.Kind = TransientKind.RuneFragment;
                sp.ScaleMode = ScaleCurve.PopOut;
                sp.Pos = center + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 0.28f;
                sp.Vel = new Vector2(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd);
                sp.Drag = isEnter ? 5.6f : 4.8f;
                sp.RotSpeed = Random.Range(-130f, 130f);
                sp.TwinkleSpeed = 20f;
                sp.TwinkleAmp = 0.42f;
                sp.Phase = Random.Range(0f, Mathf.PI * 2f);
                sp.Life = life;
                sp.MaxLife = life;
                sp.StartScale = Random.Range(0.85f, 1.28f);
                sp.EndScale = 0.22f;
                sp.UseMidColor = true;
                sp.StartColor = ChronoWhiteGold;
                sp.MidColor = (i % 3 == 0) ? ChronoAmethyst : ChronoGold;
                sp.EndColor = PixelDraw.Alpha(ChronoAmber, 0f);
                _fx.AddTransientParticle(sp);
            }
        }

        public void SpawnChronoGhostTrail(Sprite sprite, Vector3 worldPos, bool flipX, bool isProjectile = false)
        {
            _ctx.EnsureContainers();
            float duration = isProjectile ? 0.22f : 0.30f;
            Color tint = isProjectile ? ChronoProjTrail : ChronoEnemyTrail;
            _fx.SpawnAfterimage(sprite, worldPos, flipX, tint, duration, 5395);
        }

        public void SpawnFrostWave(Vector2 center)
        {
            _ctx.EnsureContainers();

            // Fast screen-sweeping double glacial ring
            _fx.SpawnRing(center, "frost_wave_outer", FrostSky, 96, 0.40f, 13.5f, 0.56f, 0f, 5606, 40f);
            _fx.SpawnRing(center, "frost_wave_inner", FrostMint, 96, 0.30f, 11.0f, 0.48f, 0.045f, 5610, -54f);

            // Crisp glacial bloom at cast center
            _fx.SpawnCue(
                VfxSpriteAtlas.GetSoftGlowSprite("frost_wave_bloom", FrostMint, 64),
                center,
                Vector2.zero,
                0f,
                0.70f,
                4.2f,
                5.4f,
                0f,
                PixelDraw.Alpha(FrostDiamond, 0.65f),
                PixelDraw.Alpha(FrostSky, 0f),
                0.34f,
                5600
            );

            // 14 radial hexagonal frost flakes sweeping outward
            const int flakeCount = 14;
            for (int i = 0; i < flakeCount; i++)
            {
                float ang = (i / (float)flakeCount) * Mathf.PI * 2f + Random.Range(-0.16f, 0.16f);
                float spd = Random.Range(4.6f, 9.6f);
                float life = Random.Range(0.55f, 0.92f);

                TransientParticle f = _fx.AcquireParticle();
                f.Sr = _ctx.AcquireTransientRenderer("FrostWaveFlake", VfxSpriteAtlas.GetFrostFlakeSprite(i & 1), 5624);
                f.Kind = TransientKind.RuneFragment;
                f.ScaleMode = ScaleCurve.PopOut;
                f.Pos = center + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 0.35f;
                f.Vel = new Vector2(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd);
                f.Drag = 3.2f;
                f.RotSpeed = Random.Range(-180f, 180f);
                f.TwinkleSpeed = 24f;
                f.TwinkleAmp = 0.40f;
                f.Phase = Random.Range(0f, Mathf.PI * 2f);
                f.Life = life;
                f.MaxLife = life;
                f.StartScale = Random.Range(0.88f, 1.35f);
                f.EndScale = 0.22f;
                f.UseMidColor = true;
                f.StartColor = FrostDiamond;
                f.MidColor = (i % 2 == 0) ? FrostMint : FrostSky;
                f.EndColor = PixelDraw.Alpha(FrostSky, 0f);
                _fx.AddTransientParticle(f);
            }
        }

        public void SpawnFrostCrystalFlake(Vector2 pos, bool nearPlayer = false)
        {
            _ctx.EnsureContainers();
            float life = Random.Range(0.75f, 1.28f);
            Vector2 offset = nearPlayer
                ? new Vector2(Random.Range(-0.88f, 0.88f), Random.Range(0.32f, 1.42f))
                : new Vector2(Random.Range(-0.62f, 0.62f), Random.Range(0.18f, 1.15f));
            float startAlpha = nearPlayer ? 0.70f : 0.92f;
            Color tintMid = Random.value < 0.5f ? FrostMint : FrostPaleIce;

            TransientParticle f = _fx.AcquireParticle();
            f.Sr = _ctx.AcquireTransientRenderer("FrostCrystalFlake", VfxSpriteAtlas.GetFrostFlakeSprite(Random.Range(0, 2)), 5618);
            f.Kind = TransientKind.RuneFragment;
            f.ScaleMode = ScaleCurve.BellPulse;
            f.Pos = pos + offset;
            f.Vel = new Vector2(Random.Range(-0.42f, 0.42f), Random.Range(-0.65f, -0.22f));
            f.Drag = 0.65f;
            f.TurbulenceAmp = 1.15f;
            f.TurbulenceFreq = Random.Range(2.8f, 4.0f);
            f.RotSpeed = Random.Range(-68f, 68f);
            f.TwinkleSpeed = Random.Range(12f, 20f);
            f.TwinkleAmp = 0.45f;
            f.Phase = Random.Range(0f, Mathf.PI * 2f);
            f.Life = life;
            f.MaxLife = life;
            f.StartScale = nearPlayer ? Random.Range(0.60f, 0.88f) : Random.Range(0.72f, 1.08f);
            f.EndScale = 0.16f;
            f.UseMidColor = true;
            f.StartColor = PixelDraw.Alpha(Color.Lerp(FrostDiamond, FrostMint, Random.value), startAlpha);
            f.MidColor = PixelDraw.Alpha(tintMid, startAlpha * 0.85f);
            f.EndColor = PixelDraw.Alpha(FrostSky, 0f);
            _fx.AddTransientParticle(f);
        }

        public void SpawnIceShardsBurst(Vector2 pos, int count = 10)
        {
            _ctx.EnsureContainers();
            int n = Mathf.Clamp(count, 1, 24);

            // Crisp micro-shatter ring at break point
            _fx.SpawnRing(pos + Vector2.up * 0.35f, "ice_shatter_ring", FrostMint, 64, 0.18f, 1.65f, 0.24f, 0f, 5612, 85f);

            for (int i = 0; i < n; i++)
            {
                float fanDeg = Mathf.Lerp(18f, 162f, (i + 0.5f) / n) + Random.Range(-12f, 12f);
                float rad = fanDeg * Mathf.Deg2Rad;
                float spd = Random.Range(2.9f, 6.2f);
                float life = Random.Range(0.45f, 0.78f);
                float spinSign = (i % 2 == 0) ? 1f : -1f;

                TransientParticle sh = _fx.AcquireParticle();
                sh.Sr = _ctx.AcquireTransientRenderer("IceShard", VfxSpriteAtlas.GetIceShardSprite(i % 3), 5628);
                sh.Kind = TransientKind.BloodDrop;
                sh.ScaleMode = ScaleCurve.PopOut;
                sh.Pos = pos + new Vector2(Random.Range(-0.24f, 0.24f), Random.Range(0.18f, 0.62f));
                sh.Vel = new Vector2(Mathf.Cos(rad) * spd, Mathf.Sin(rad) * spd + Random.Range(0.55f, 1.65f));
                sh.Drag = 0.85f;
                sh.Gravity = 9.5f;
                sh.RotSpeed = spinSign * Random.Range(240f, 540f);
                sh.TumbleSpeed = Random.Range(6.5f, 11.5f);
                sh.Phase = Random.Range(0f, Mathf.PI * 2f);
                sh.Life = life;
                sh.MaxLife = life;
                sh.StartScale = Random.Range(0.84f, 1.30f);
                sh.EndScale = 0.24f;
                sh.UseMidColor = true;
                sh.StartColor = FrostDiamond;
                sh.MidColor = FrostSky;
                sh.EndColor = PixelDraw.Alpha(FrostSky, 0f);
                _fx.AddTransientParticle(sh);
            }
        }
    }
}
