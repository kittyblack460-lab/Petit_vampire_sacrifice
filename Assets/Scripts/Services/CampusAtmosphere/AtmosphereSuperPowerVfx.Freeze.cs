using UnityEngine;

namespace CrimsonCampus
{
    internal sealed partial class AtmosphereSuperPowerVfx
    {
        // Glacial Freeze palette (abyss glacier blue & diamond boreal frost)
        private static readonly Color FrostDiamond = new Color(0.941f, 0.976f, 1.000f, 1f);   // #f0f9ff
        private static readonly Color FrostPaleIce = new Color(0.878f, 0.949f, 0.996f, 1f);   // #e0f2fe
        private static readonly Color FrostMint = new Color(0.812f, 0.980f, 0.996f, 1f);      // #cffafe
        private static readonly Color FrostSky = new Color(0.220f, 0.741f, 0.973f, 1f);       // #38bdf8

        public void SpawnFrostWave(Vector2 center)
        {
            _ctx.EnsureContainers();

            // 1 crisp outer glacial wave + 1 fine inner frost echo (RingFxService applies HDR MagicPulse)
            _fx.SpawnRing(center, "frost_wave_outer", FrostSky, 96, 0.42f, 13.5f, 0.54f, 0f, 5606, 36f);
            _fx.SpawnRing(center, "frost_wave_inner", FrostMint, 96, 0.28f, 10.2f, 0.44f, 0.045f, 5610, -48f);

            _fx.SpawnCue(
                VfxSpriteAtlas.GetSoftGlowSprite("frost_wave_bloom", FrostMint, 64),
                center,
                Vector2.zero,
                0f,
                0.65f,
                3.2f,
                3.9f,
                0f,
                PixelDraw.Alpha(FrostDiamond, 0.58f),
                PixelDraw.Alpha(FrostSky, 0f),
                0.24f,
                5600
            );

            // 10 radial crystal flakes with HDR glow and calm shimmer (no frantic flicker)
            const int flakeCount = 10;
            for (int i = 0; i < flakeCount; i++)
            {
                float ang = (i / (float)flakeCount) * Mathf.PI * 2f + Random.Range(-0.14f, 0.14f);
                float spd = Random.Range(4.8f, 9.2f);
                float life = Random.Range(0.52f, 0.82f);

                TransientParticle f = _fx.AcquireParticle();
                f.Sr = _ctx.AcquireTransientRenderer("FrostWaveFlake", VfxSpriteAtlas.GetFrostFlakeSprite(i & 1), 5624);
                CrimsonHdrMaterials.ApplyGlow(f.Sr);
                f.Kind = TransientKind.RuneFragment;
                f.ScaleMode = ScaleCurve.PopOut;
                f.Pos = center + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 0.35f;
                f.Vel = new Vector2(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd);
                f.Drag = 3.2f;
                f.RotSpeed = Random.Range(-75f, 75f);
                f.TwinkleSpeed = Random.Range(4.5f, 7.0f);
                f.TwinkleAmp = 0.18f;
                f.Phase = Random.Range(0f, Mathf.PI * 2f);
                f.Life = life;
                f.MaxLife = life;
                f.StartScale = Random.Range(0.86f, 1.24f);
                f.EndScale = 0.20f;
                f.UseMidColor = true;
                f.StartColor = FrostDiamond;
                f.MidColor = (i % 2 == 0) ? FrostMint : FrostSky;
                f.EndColor = PixelDraw.Alpha(FrostSky, 0f);
                _fx.AddTransientParticle(f);
            }
        }

        public void SpawnFrostCrystalImpact(Vector2 pos, bool isBoss = false)
        {
            _ctx.EnsureContainers();

            // Crisp diamond-white specular flash (0.12s) at the exact moment the frost wave locks the target
            TransientParticle flash = _fx.AcquireParticle();
            flash.Sr = _ctx.AcquireTransientRenderer("FrostImpactFlash", VfxSpriteAtlas.GetSparkleSprite(0), 5632);
            CrimsonHdrMaterials.ApplyGlow(flash.Sr);
            flash.Kind = TransientKind.Sparkle;
            flash.ScaleMode = ScaleCurve.PopOut;
            flash.Pos = pos;
            flash.Vel = Vector2.zero;
            flash.RotSpeed = 45f;
            flash.Life = 0.12f;
            flash.MaxLife = 0.12f;
            flash.StartScale = isBoss ? 2.15f : 1.45f;
            flash.EndScale = 0.20f;
            flash.UseMidColor = true;
            flash.StartColor = Color.white;
            flash.MidColor = FrostDiamond;
            flash.EndColor = PixelDraw.Alpha(FrostMint, 0f);
            _fx.AddTransientParticle(flash);

            _fx.SpawnCue(
                VfxSpriteAtlas.GetSoftGlowSprite("frost_impact_glow", FrostDiamond, 64),
                pos,
                Vector2.zero,
                0f,
                0.40f,
                isBoss ? 1.95f : 1.25f,
                isBoss ? 2.25f : 1.45f,
                0f,
                PixelDraw.Alpha(Color.white, 0.72f),
                PixelDraw.Alpha(FrostSky, 0f),
                0.12f,
                5622
            );

            // 3-4 crisp angular crystal splinters (5 for boss)
            int shardCount = isBoss ? 5 : Random.Range(3, 5);
            float bossMult = isBoss ? 1.25f : 1.0f;
            for (int i = 0; i < shardCount; i++)
            {
                float fanDeg = Mathf.Lerp(24f, 156f, (i + 0.5f) / shardCount) + Random.Range(-10f, 10f);
                float rad = fanDeg * Mathf.Deg2Rad;
                float spd = Random.Range(2.4f, 4.4f) * bossMult;
                float life = Random.Range(0.26f, 0.42f);
                float spinSign = (i % 2 == 0) ? 1f : -1f;

                TransientParticle sh = _fx.AcquireParticle();
                sh.Sr = _ctx.AcquireTransientRenderer("FrostImpactShard", VfxSpriteAtlas.GetIceShardSprite(i % 3), 5629);
                if (i % 2 == 0)
                    CrimsonHdrMaterials.ApplyGlow(sh.Sr);
                else
                    CrimsonHdrMaterials.ApplySubtleRim(sh.Sr);
                sh.Kind = TransientKind.BloodDrop;
                sh.ScaleMode = ScaleCurve.PopOut;
                sh.Pos = pos + new Vector2(Random.Range(-0.18f, 0.18f), Random.Range(-0.12f, 0.22f));
                sh.Vel = new Vector2(Mathf.Cos(rad) * spd, Mathf.Sin(rad) * spd + Random.Range(0.35f, 1.05f));
                sh.Drag = 1.15f;
                sh.Gravity = 7.6f;
                sh.RotSpeed = spinSign * Random.Range(210f, 420f);
                sh.TumbleSpeed = Random.Range(6.0f, 9.5f);
                sh.Phase = Random.Range(0f, Mathf.PI * 2f);
                sh.Life = life;
                sh.MaxLife = life;
                sh.StartScale = Random.Range(0.58f, 0.88f) * bossMult;
                sh.EndScale = 0.14f;
                sh.UseMidColor = true;
                sh.StartColor = Color.white;
                sh.MidColor = FrostMint;
                sh.EndColor = PixelDraw.Alpha(FrostSky, 0f);
                _fx.AddTransientParticle(sh);
            }
        }

        public void SpawnFrostCrackChip(Vector2 pos, int count = 2)
        {
            _ctx.EnsureContainers();
            int n = Mathf.Clamp(count, 1, 6);

            // Brief fracture glint synchronized with the crack jolt (0.09s)
            TransientParticle glint = _fx.AcquireParticle();
            glint.Sr = _ctx.AcquireTransientRenderer("FrostCrackGlint", VfxSpriteAtlas.GetSparkleSprite(0), 5631);
            CrimsonHdrMaterials.ApplyGlow(glint.Sr);
            glint.Kind = TransientKind.Sparkle;
            glint.ScaleMode = ScaleCurve.PopOut;
            glint.Pos = pos + new Vector2(Random.Range(-0.18f, 0.18f), Random.Range(-0.10f, 0.18f));
            glint.Vel = Vector2.zero;
            glint.Life = 0.09f;
            glint.MaxLife = 0.09f;
            glint.StartScale = 0.86f;
            glint.EndScale = 0.14f;
            glint.UseMidColor = true;
            glint.StartColor = Color.white;
            glint.MidColor = FrostDiamond;
            glint.EndColor = PixelDraw.Alpha(FrostMint, 0f);
            _fx.AddTransientParticle(glint);

            for (int i = 0; i < n; i++)
            {
                float fanDeg = Mathf.Lerp(20f, 160f, (i + 0.5f) / n) + Random.Range(-16f, 16f);
                float rad = fanDeg * Mathf.Deg2Rad;
                float spd = Random.Range(1.5f, 3.2f);
                float life = Random.Range(0.24f, 0.40f);
                float spinSign = (i % 2 == 0) ? 1f : -1f;

                TransientParticle ch = _fx.AcquireParticle();
                ch.Sr = _ctx.AcquireTransientRenderer("FrostCrackChip", VfxSpriteAtlas.GetIceShardSprite(i % 3), 5627);
                if (i == 0)
                    CrimsonHdrMaterials.ApplyGlow(ch.Sr);
                else
                    CrimsonHdrMaterials.ApplySubtleRim(ch.Sr);
                ch.Kind = TransientKind.BloodDrop;
                ch.ScaleMode = ScaleCurve.PopOut;
                ch.Pos = pos + new Vector2(Random.Range(-0.24f, 0.24f), Random.Range(-0.16f, 0.26f));
                ch.Vel = new Vector2(Mathf.Cos(rad) * spd, Mathf.Sin(rad) * spd + Random.Range(0.25f, 0.85f));
                ch.Drag = 0.90f;
                ch.Gravity = 8.4f;
                ch.RotSpeed = spinSign * Random.Range(220f, 440f);
                ch.TumbleSpeed = Random.Range(5.5f, 9.5f);
                ch.Phase = Random.Range(0f, Mathf.PI * 2f);
                ch.Life = life;
                ch.MaxLife = life;
                ch.StartScale = Random.Range(0.46f, 0.72f);
                ch.EndScale = 0.12f;
                ch.UseMidColor = true;
                ch.StartColor = Color.white;
                ch.MidColor = FrostMint;
                ch.EndColor = PixelDraw.Alpha(FrostSky, 0f);
                _fx.AddTransientParticle(ch);
            }
        }

        public void SpawnFrostCrystalFlake(Vector2 pos, bool nearPlayer = false)
        {
            _ctx.EnsureContainers();
            float life = Random.Range(0.95f, 1.48f);
            Vector2 offset = nearPlayer
                ? new Vector2(Random.Range(-0.88f, 0.88f), Random.Range(0.32f, 1.42f))
                : new Vector2(Random.Range(-0.62f, 0.62f), Random.Range(0.18f, 1.15f));
            float startAlpha = nearPlayer ? 0.64f : 0.84f;
            Color tintMid = Random.value < 0.5f ? FrostMint : FrostPaleIce;

            TransientParticle f = _fx.AcquireParticle();
            f.Sr = _ctx.AcquireTransientRenderer("FrostCrystalFlake", VfxSpriteAtlas.GetFrostFlakeSprite(Random.Range(0, 2)), 5618);
            CrimsonHdrMaterials.ApplySubtleRim(f.Sr);
            f.Kind = TransientKind.RuneFragment;
            f.ScaleMode = ScaleCurve.BellPulse;
            f.Pos = pos + offset;
            f.Vel = new Vector2(Random.Range(-0.24f, 0.24f), Random.Range(-0.46f, -0.18f));
            f.Drag = 0.55f;
            f.TurbulenceAmp = 0.52f;
            f.TurbulenceFreq = Random.Range(1.6f, 2.5f);
            f.RotSpeed = Random.Range(-28f, 28f);
            f.TwinkleSpeed = Random.Range(4f, 7f);
            f.TwinkleAmp = 0.20f;
            f.Phase = Random.Range(0f, Mathf.PI * 2f);
            f.Life = life;
            f.MaxLife = life;
            f.StartScale = nearPlayer ? Random.Range(0.58f, 0.84f) : Random.Range(0.68f, 0.98f);
            f.EndScale = 0.16f;
            f.UseMidColor = true;
            f.StartColor = PixelDraw.Alpha(Color.Lerp(FrostDiamond, FrostMint, Random.value), startAlpha);
            f.MidColor = PixelDraw.Alpha(tintMid, startAlpha * 0.82f);
            f.EndColor = PixelDraw.Alpha(FrostSky, 0f);
            _fx.AddTransientParticle(f);
        }

        public void SpawnIceShardsBurst(Vector2 pos, int count = 10, bool includeRing = true)
        {
            _ctx.EnsureContainers();
            int n = Mathf.Clamp(count, 1, 24);
            Vector2 burstCenter = pos + Vector2.up * 0.30f;

            if (includeRing)
            {
                _fx.SpawnRing(pos + Vector2.up * 0.35f, "ice_shatter_ring", FrostMint, 64, 0.18f, 1.55f, 0.22f, 0f, 5612, 65f);
                _fx.SpawnCue(
                    VfxSpriteAtlas.GetSoftGlowSprite("frost_shatter_flash", FrostDiamond, 64),
                    burstCenter,
                    Vector2.zero,
                    0f,
                    0.35f,
                    1.35f,
                    1.55f,
                    0f,
                    PixelDraw.Alpha(Color.white, 0.72f),
                    PixelDraw.Alpha(FrostSky, 0f),
                    0.09f,
                    5620
                );
            }

            // Very brief diamond-white shatter glint (0.09s) at the breaking point
            TransientParticle flash = _fx.AcquireParticle();
            flash.Sr = _ctx.AcquireTransientRenderer("IceShatterFlash", VfxSpriteAtlas.GetSparkleSprite(0), 5633);
            CrimsonHdrMaterials.ApplyGlow(flash.Sr);
            flash.Kind = TransientKind.Sparkle;
            flash.ScaleMode = ScaleCurve.PopOut;
            flash.Pos = burstCenter;
            flash.Vel = Vector2.zero;
            flash.RotSpeed = 60f;
            flash.Life = 0.09f;
            flash.MaxLife = 0.09f;
            flash.StartScale = includeRing ? 1.55f : 0.95f;
            flash.EndScale = 0.18f;
            flash.UseMidColor = true;
            flash.StartColor = Color.white;
            flash.MidColor = FrostDiamond;
            flash.EndColor = PixelDraw.Alpha(FrostMint, 0f);
            _fx.AddTransientParticle(flash);

            for (int i = 0; i < n; i++)
            {
                float fanDeg = Mathf.Lerp(18f, 162f, (i + 0.5f) / n) + Random.Range(-12f, 12f);
                float rad = fanDeg * Mathf.Deg2Rad;
                float spd = Random.Range(2.9f, 6.2f);
                float life = Random.Range(0.42f, 0.72f);
                float spinSign = (i % 2 == 0) ? 1f : -1f;

                TransientParticle sh = _fx.AcquireParticle();
                sh.Sr = _ctx.AcquireTransientRenderer("IceShard", VfxSpriteAtlas.GetIceShardSprite(i % 3), 5628);
                if (i % 2 == 0)
                    CrimsonHdrMaterials.ApplyGlow(sh.Sr);
                else
                    CrimsonHdrMaterials.ApplySubtleRim(sh.Sr);
                sh.Kind = TransientKind.BloodDrop;
                sh.ScaleMode = ScaleCurve.PopOut;
                sh.Pos = pos + new Vector2(Random.Range(-0.22f, 0.22f), Random.Range(0.16f, 0.58f));
                sh.Vel = new Vector2(Mathf.Cos(rad) * spd, Mathf.Sin(rad) * spd + Random.Range(0.55f, 1.55f));
                sh.Drag = 0.85f;
                sh.Gravity = 9.5f;
                sh.RotSpeed = spinSign * Random.Range(240f, 520f);
                sh.TumbleSpeed = Random.Range(6.5f, 11.0f);
                sh.Phase = Random.Range(0f, Mathf.PI * 2f);
                sh.Life = life;
                sh.MaxLife = life;
                sh.StartScale = Random.Range(0.80f, 1.24f);
                sh.EndScale = 0.22f;
                sh.UseMidColor = true;
                sh.StartColor = (i % 2 == 0) ? Color.white : FrostDiamond;
                sh.MidColor = (i % 2 == 0) ? FrostMint : FrostSky;
                sh.EndColor = PixelDraw.Alpha(FrostSky, 0f);
                _fx.AddTransientParticle(sh);
            }
        }
    }
}
