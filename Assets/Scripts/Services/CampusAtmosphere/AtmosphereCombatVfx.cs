using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Enemy telegraph cues, perfect dodge, and blood shield shatter VFX recipes.</summary>
    internal sealed class AtmosphereCombatVfx
    {
        private static readonly Color HunterCyan = new Color(0.220f, 0.741f, 0.973f, 1f);
        private static readonly Color SilverIce = new Color(0.729f, 0.902f, 0.992f, 1f);
        private static readonly Color WolfAmber = new Color(0.976f, 0.451f, 0.086f, 1f);
        private static readonly Color WolfCrimson = new Color(0.882f, 0.114f, 0.282f, 1f);
        private static readonly Color DodgeGold = new Color(0.992f, 0.878f, 0.278f, 1f);
        private static readonly Color WhiteHot = new Color(1f, 0.984f, 0.922f, 1f);
        private static readonly Color ShieldRose = new Color(1f, 0.271f, 0.388f, 1f);

        private readonly AtmosphereContext _ctx;
        private readonly AtmosphereTransientFx _fx;

        public AtmosphereCombatVfx(AtmosphereContext ctx, AtmosphereTransientFx fx)
        {
            _ctx = ctx;
            _fx = fx;
        }

        public void SpawnEnemyCue(Vector2 pos, Vector2 dir, bool isHunter)
        {
            _ctx.EnsureContainers();
            Vector2 normDir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;
            float angleDeg = Mathf.Atan2(normDir.y, normDir.x) * Mathf.Rad2Deg;

            if (isHunter)
            {
                // Sharp silver-cyan crossbow sightline glint + locking ring + forward trajectory needles
                Vector2 glintPos = pos + normDir * 0.48f + Vector2.up * 0.85f;

                _fx.SpawnCue(
                    VfxSpriteAtlas.GetSilverGlintSprite(),
                    glintPos,
                    normDir * 1.1f,
                    Random.Range(-15f, 15f),
                    0.35f,
                    1.48f,
                    0.22f,
                    220f,
                    Color.white,
                    PixelDraw.Alpha(HunterCyan, 0f),
                    0.38f,
                    5240
                );

                // Expanding precision shock ring
                _fx.SpawnRing(glintPos, "hunter_glint_ring", HunterCyan, 64, 0.18f, 1.95f, 0.30f, 0f, 5230, -110f);

                // Forward sightline spark needles showing shot line cleanly without text
                for (int i = 0; i < 4; i++)
                {
                    float spread = Random.Range(-7f, 7f) * Mathf.Deg2Rad;
                    float cos = Mathf.Cos(spread);
                    float sin = Mathf.Sin(spread);
                    Vector2 shotDir = new Vector2(normDir.x * cos - normDir.y * sin, normDir.x * sin + normDir.y * cos);
                    float spd = Random.Range(4.8f, 8.2f);
                    float life = Random.Range(0.18f, 0.30f);

                    TransientParticle sp = _fx.AcquireParticle();
                    sp.Sr = _ctx.AcquireTransientRenderer("HunterSightSpark", VfxSpriteAtlas.GetSparkStreakSprite(), 5245);
                    sp.Kind = TransientKind.SparkStreak;
                    sp.ScaleMode = ScaleCurve.EaseOut;
                    sp.Pos = glintPos + normDir * (i * 0.22f);
                    sp.Vel = shotDir * spd;
                    sp.Drag = 3.8f;
                    sp.OrientToVelocity = true;
                    sp.StretchBySpeed = 0.24f;
                    sp.Life = life;
                    sp.MaxLife = life;
                    sp.StartScale = Random.Range(0.70f, 1.05f);
                    sp.EndScale = 0.14f;
                    sp.UseMidColor = true;
                    sp.StartColor = Color.white;
                    sp.MidColor = SilverIce;
                    sp.EndColor = PixelDraw.Alpha(HunterCyan, 0f);
                    _fx.AddTransientParticle(sp);
                }
            }
            else
            {
                // Dramatic triple curved werewolf claw slash arc + forward danger chevron + fiery sparks
                Vector2 slashPos = pos + normDir * 0.74f + Vector2.up * 0.45f;

                _fx.SpawnCue(
                    VfxSpriteAtlas.GetClawSlashSprite(),
                    slashPos,
                    normDir * 2.6f,
                    angleDeg,
                    0.55f,
                    1.46f,
                    1.18f,
                    0f,
                    Color.white,
                    PixelDraw.Alpha(WolfAmber, 0f),
                    0.30f,
                    5240
                );

                // Subtle directional danger chevron sweeping forward for instant readability
                _fx.SpawnCue(
                    VfxSpriteAtlas.GetLungeChevronSprite(),
                    slashPos + normDir * 0.35f,
                    normDir * 3.4f,
                    angleDeg,
                    0.45f,
                    1.12f,
                    0.82f,
                    0f,
                    new Color(1f, 0.92f, 0.85f, 0.88f),
                    PixelDraw.Alpha(WolfCrimson, 0f),
                    0.24f,
                    5238
                );

                // Fiery stretched slash spark needles + embers
                for (int i = 0; i < 6; i++)
                {
                    float spreadAng = (angleDeg + Random.Range(-42f, 42f)) * Mathf.Deg2Rad;
                    float spd = Random.Range(2.6f, 5.4f);
                    float life = Random.Range(0.20f, 0.38f);
                    bool isNeedle = i < 3;

                    TransientParticle p = _fx.AcquireParticle();
                    p.Sr = _ctx.AcquireTransientRenderer(
                        "SlashFx",
                        isNeedle ? VfxSpriteAtlas.GetSparkStreakSprite() : VfxSpriteAtlas.GetEmberSprite(),
                        5245);
                    p.Kind = isNeedle ? TransientKind.SparkStreak : TransientKind.Ember;
                    p.ScaleMode = ScaleCurve.EaseOut;
                    p.Pos = slashPos + Random.insideUnitCircle * 0.24f;
                    p.Vel = new Vector2(Mathf.Cos(spreadAng) * spd, Mathf.Sin(spreadAng) * spd);
                    p.Drag = 3.4f;
                    p.OrientToVelocity = isNeedle;
                    p.StretchBySpeed = isNeedle ? 0.20f : 0f;
                    p.Life = life;
                    p.MaxLife = life;
                    p.StartScale = Random.Range(0.75f, 1.12f);
                    p.EndScale = 0.16f;
                    p.UseMidColor = true;
                    p.StartColor = WhiteHot;
                    p.MidColor = WolfAmber;
                    p.EndColor = PixelDraw.Alpha(WolfCrimson, 0f);
                    _fx.AddTransientParticle(p);
                }
            }
        }

        public void SpawnPerfectDodgeBurst(Vector2 pos)
        {
            _ctx.EnsureContainers();

            // Snappy golden-white shockwave + counter-rotating echo + pixel halo pop
            _fx.SpawnRing(pos, "perfect_dodge_outer", DodgeGold, 96, 0.30f, 3.1f, 0.38f, 0f, 5610, 95f);
            _fx.SpawnRing(pos, "perfect_dodge_inner", WhiteHot, 64, 0.20f, 2.0f, 0.28f, 0.04f, 5612, -130f);

            _fx.SpawnCue(
                VfxSpriteAtlas.GetPixelHaloSprite("perfect_dodge_halo", DodgeGold, 32),
                pos,
                Vector2.zero,
                0f,
                0.40f,
                1.85f,
                2.20f,
                160f,
                new Color(1f, 0.98f, 0.88f, 0.92f),
                PixelDraw.Alpha(DodgeGold, 0f),
                0.22f,
                5615
            );

            // Electric radial golden spark needles
            for (int i = 0; i < 10; i++)
            {
                float ang = (i / 10f) * Mathf.PI * 2f + Random.Range(-0.18f, 0.18f);
                float spd = Random.Range(3.6f, 6.8f);
                float life = Random.Range(0.22f, 0.38f);

                TransientParticle sp = _fx.AcquireParticle();
                sp.Sr = _ctx.AcquireTransientRenderer("DodgeSpark", VfxSpriteAtlas.GetSparkStreakSprite(), 5625);
                sp.Kind = TransientKind.SparkStreak;
                sp.ScaleMode = ScaleCurve.EaseOut;
                sp.Pos = pos + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 0.18f;
                sp.Vel = new Vector2(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd);
                sp.Drag = 4.8f;
                sp.OrientToVelocity = true;
                sp.StretchBySpeed = 0.25f;
                sp.Life = life;
                sp.MaxLife = life;
                sp.StartScale = Random.Range(0.85f, 1.25f);
                sp.EndScale = 0.16f;
                sp.UseMidColor = true;
                sp.StartColor = WhiteHot;
                sp.MidColor = DodgeGold;
                sp.EndColor = PixelDraw.Alpha(WolfAmber, 0f);
                _fx.AddTransientParticle(sp);
            }

            // 4 crisp twinkling star glints
            for (int i = 0; i < 4; i++)
            {
                float ang = Random.Range(0f, Mathf.PI * 2f);
                float spd = Random.Range(1.4f, 2.8f);
                float life = Random.Range(0.32f, 0.52f);

                TransientParticle st = _fx.AcquireParticle();
                st.Sr = _ctx.AcquireTransientRenderer("DodgeGlint", VfxSpriteAtlas.GetSparkleSprite(1), 5630);
                st.Kind = TransientKind.Sparkle;
                st.ScaleMode = ScaleCurve.PopOut;
                st.Pos = pos + Random.insideUnitCircle * 0.35f;
                st.Vel = new Vector2(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd + 0.65f);
                st.Drag = 2.8f;
                st.RotSpeed = Random.Range(-150f, 150f);
                st.TwinkleSpeed = 28f;
                st.TwinkleAmp = 0.45f;
                st.Life = life;
                st.MaxLife = life;
                st.StartScale = Random.Range(0.80f, 1.18f);
                st.EndScale = 0.14f;
                st.UseMidColor = true;
                st.StartColor = Color.white;
                st.MidColor = DodgeGold;
                st.EndColor = PixelDraw.Alpha(DodgeGold, 0f);
                _fx.AddTransientParticle(st);
            }
        }

        public void SpawnBloodShieldShatter(Vector2 pos)
        {
            _ctx.EnsureContainers();

            // Dramatic crimson-gold protective shockwave clearing space around the player
            _fx.SpawnRing(pos, "shield_shatter_outer", ShieldRose, 96, 0.40f, 6.2f, 0.48f, 0f, 5605, 65f);
            _fx.SpawnRing(pos, "shield_shatter_gold", DodgeGold, 96, 0.30f, 4.4f, 0.42f, 0.05f, 5608, -85f);

            _fx.SpawnCue(
                VfxSpriteAtlas.GetSoftGlowSprite("shield_shatter_bloom", ShieldRose, 64),
                pos,
                Vector2.zero,
                0f,
                0.8f,
                4.2f,
                5.4f,
                0f,
                PixelDraw.Alpha(ShieldRose, 0.80f),
                PixelDraw.Alpha(WolfCrimson, 0f),
                0.38f,
                5600
            );

            // Outward burst of blood droplets & crimson-gold rune shards
            for (int i = 0; i < 12; i++)
            {
                float ang = (i / 12f) * Mathf.PI * 2f + Random.Range(-0.15f, 0.15f);
                float spd = Random.Range(3.2f, 6.4f);
                float life = Random.Range(0.35f, 0.62f);
                bool isShard = i % 2 == 0;

                TransientParticle p = _fx.AcquireParticle();
                p.Sr = _ctx.AcquireTransientRenderer(
                    "ShieldShard",
                    isShard ? VfxSpriteAtlas.GetRuneFragmentSprite(i % 4) : VfxSpriteAtlas.GetBloodDropSprite(1),
                    5620);
                p.Kind = isShard ? TransientKind.RuneFragment : TransientKind.BloodDrop;
                p.ScaleMode = ScaleCurve.PopOut;
                p.Pos = pos + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 0.45f;
                p.Vel = new Vector2(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd + 0.9f);
                p.Drag = 2.6f;
                p.Gravity = isShard ? 2.5f : 5.8f;
                p.OrientToVelocity = !isShard;
                p.StretchBySpeed = isShard ? 0f : 0.16f;
                p.RotSpeed = isShard ? Random.Range(-280f, 280f) : 0f;
                p.TumbleSpeed = isShard ? 9.5f : 0f;
                p.Life = life;
                p.MaxLife = life;
                p.StartScale = Random.Range(0.85f, 1.25f);
                p.EndScale = 0.22f;
                p.UseMidColor = true;
                p.StartColor = WhiteHot;
                p.MidColor = isShard ? DodgeGold : ShieldRose;
                p.EndColor = PixelDraw.Alpha(WolfCrimson, 0f);
                _fx.AddTransientParticle(p);
            }
        }
    }
}
