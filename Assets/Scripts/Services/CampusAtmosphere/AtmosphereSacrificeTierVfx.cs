using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Tier-specific sacrifice climax VFX escalation creating a crisp visual leap
    /// between Grand (10-19), Major (20-29), and Cataclysm (30+) offerings.
    /// Zero-GC via pooled AtmosphereTransientFx renderers and particles.
    /// </summary>
    internal sealed class AtmosphereSacrificeTierVfx
    {
        private static readonly Color Crimson = new Color(0.882f, 0.114f, 0.282f, 1f);
        private static readonly Color DeepBlood = new Color(0.624f, 0.071f, 0.224f, 1f);
        private static readonly Color Gold = new Color(0.992f, 0.878f, 0.278f, 1f);
        private static readonly Color GoldRuby = new Color(0.980f, 0.420f, 0.240f, 1f);
        private static readonly Color WarmIvory = new Color(1.000f, 0.984f, 0.922f, 1f);
        private static readonly Color EclipsePurple = new Color(0.753f, 0.518f, 0.988f, 1f); // #c084fc
        private static readonly Color EclipseDeepViolet = new Color(0.580f, 0.145f, 0.780f, 1f);
        private static readonly Color DarkPetalObsidian = new Color(0.165f, 0.024f, 0.086f, 1f); // #2a0616
        private static readonly Color DarkPetalCrimson = new Color(0.298f, 0.020f, 0.098f, 1f);  // #4c0519
        private static readonly Color FlameOrange = new Color(0.976f, 0.451f, 0.086f, 1f);

        private static Texture2D _eclipseVortexTex;
        private static Sprite _eclipseVortexSprite;

        private static readonly Vector2[] AltarCornerOffsets =
        {
            new Vector2(-4.16f, -3.93f),
            new Vector2(4.16f, -3.93f),
            new Vector2(-4.16f, 3.93f),
            new Vector2(4.16f, 3.93f)
        };

        private readonly AtmosphereContext _ctx;
        private readonly AtmosphereTransientFx _fx;

        public AtmosphereSacrificeTierVfx(AtmosphereContext ctx, AtmosphereTransientFx fx)
        {
            _ctx = ctx;
            _fx = fx;
        }

        public static void GetBloodRainShowerParams(SacrificeImpactTier tier, out int count, out float radius)
        {
            switch (tier)
            {
                case SacrificeImpactTier.Grand10:
                    count = 12;
                    radius = 6.2f;
                    break;
                case SacrificeImpactTier.Major20:
                    count = 22;
                    radius = 8.8f;
                    break;
                case SacrificeImpactTier.Cataclysm30:
                    count = 36;
                    radius = 12.0f;
                    break;
                default:
                    count = 0;
                    radius = 0f;
                    break;
            }
        }

        public void SpawnTierEscalation(Vector2 center, SacrificeImpactProfile profile)
        {
            if (profile.Tier < SacrificeImpactTier.Grand10) return;
            _ctx.EnsureContainers();

            switch (profile.Tier)
            {
                case SacrificeImpactTier.Grand10:
                    SpawnGrand10(center, profile);
                    break;
                case SacrificeImpactTier.Major20:
                    SpawnMajor20(center);
                    break;
                case SacrificeImpactTier.Cataclysm30:
                    SpawnCataclysm30(center, profile);
                    break;
            }
        }

        private void SpawnGrand10(Vector2 center, SacrificeImpactProfile profile)
        {
            // Iconic 3rd expanded gold-ruby shockwave pair (11.2f / 8.4f)
            _fx.SpawnRing(center, "sac_t10_goldruby", GoldRuby, 96, 0.55f, 11.2f, 0.68f, 0.04f, 5153, -58f);
            _fx.SpawnRing(center, "sac_t10_echo", Gold, 96, 0.42f, 8.4f, 0.58f, 0.11f, 5154, 72f);

            // 10-14 radial gold/ivory SparkStreaks
            int baseSparks = Mathf.Clamp(10 + (profile.RawCount - 10) / 2, 10, 14);
            SpawnRadialSparkStreaks(center, baseSparks, 18, 1.05f, Gold);

            // 8 extra golden runes in a fast outward spiral
            SpawnSpiralRunes(center, 8, 10, 1.0f, false);

            // Physical arcing blood droplets falling around the Altar
            SpawnFallingBloodRainBurst(center, 12, 6.2f);

            // Crisp contained central HDR halo (spawned last so never evicted)
            SpawnCentralHdrHalo(center, 2.4f, 3.4f, 0.48f, WarmIvory, Gold, GoldRuby);
        }

        private void SpawnMajor20(Vector2 center)
        {
            // Amplified gold wave (13.8f) + gold-ruby echo
            _fx.SpawnRing(center, "sac_t20_gold", Gold, 96, 0.65f, 13.8f, 0.74f, 0.02f, 5153, -46f);
            _fx.SpawnRing(center, "sac_t20_ruby", GoldRuby, 96, 0.48f, 10.4f, 0.64f, 0.09f, 5154, 66f);

            // Amplified tier-10 radial sparks & fast golden runes
            SpawnRadialSparkStreaks(center, 12, 16, 1.24f, Gold);
            SpawnSpiralRunes(center, 8, 10, 1.18f, false);

            // Crown of 14 obsidian / deep-crimson petals ejected in spiral
            SpawnDarkPetalSpiral(center, 14, 18, 4.4f, 6.8f, 0.76f, 1.18f);

            // 14 high-velocity crimson blood droplets + physical falling blood burst
            SpawnHighSpeedBloodDrops(center, 14, 18, 1.25f);
            SpawnFallingBloodRainBurst(center, 22, 8.8f);

            // Iconic Major20 elements (always preserved even in Low/Normal VFX)
            SpawnConvergingRitualBeams(center, GoldRuby, WarmIvory, 4.3f, 0.54f);
            SpawnAltarLightColumn(center, 0.62f);
            SpawnCentralHdrHalo(center, 2.8f, 4.0f, 0.56f, WarmIvory, Gold, Crimson);
        }

        private void SpawnCataclysm30(Vector2 center, SacrificeImpactProfile profile)
        {
            // Iconic 4th titanic purple-ivory shockwave (17.5f + 13.5f echo, sortingOrder 5153)
            _fx.SpawnRing(center, "sac_t30_titanic", EclipsePurple, 96, 0.75f, 17.5f, 0.88f, 0.02f, 5153, -38f);
            _fx.SpawnRing(center, "sac_t30_echo", WarmIvory, 96, 0.55f, 13.5f, 0.76f, 0.10f, 5154, 54f);

            // Storm of 22 dark obsidian-crimson petals
            SpawnDarkPetalSpiral(center, 22, 26, 5.6f, 9.2f, 0.88f, 1.36f);

            // 18 HDR runes in a counter-rotating double helix (gold + #c084fc purple)
            SpawnSpiralRunes(center, 18, 22, 1.38f, true);

            // Amplified radial ivory/purple sparks, high-velocity spray & physical falling blood burst
            SpawnRadialSparkStreaks(center, 14, 16, 1.42f, EclipsePurple);
            SpawnHighSpeedBloodDrops(center, 8, 10, 1.42f);
            SpawnFallingBloodRainBurst(center, 36, 12.0f);

            // 4 ember fountains erupting from the 4 Altar braziers when performed at the Altar
            if (profile.AtAltar)
            {
                SpawnAltarCornerEmberFountains(center);
            }

            // Iconic Cataclysm30 centerpieces (spawned last so never evicted from pool)
            SpawnConvergingRitualBeams(center, EclipsePurple, WarmIvory, 5.0f, 0.64f);
            SpawnEclipseGroundVortex(center, 1.35f);
            SpawnEclipseGroundPool(center, 0.95f);
            SpawnEclipseDoubleSkyBeam(center, 0.88f);
            SpawnCentralHdrHalo(center, 3.2f, 4.6f, 0.68f, WarmIvory, EclipsePurple, Crimson);
        }

        private void SpawnRadialSparkStreaks(Vector2 center, int baseCount, int highCap, float speedMul, Color secondaryColor)
        {
            int count = ScaledCapped(baseCount, 6, highCap);
            for (int i = 0; i < count; i++)
            {
                float ang = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.14f, 0.14f);
                float spd = Random.Range(4.8f, 8.6f) * speedMul;
                float life = Random.Range(0.36f, 0.62f);

                TransientParticle sp = _fx.AcquireParticle();
                sp.Sr = _ctx.AcquireTransientRenderer("SacTierStreak", EnvArtV2.Fit("trainee_etincelle", 0, VfxSpriteAtlas.GetSparkStreakSprite()), 5762);
                CrimsonHdrMaterials.ApplyGlow(sp.Sr);
                sp.Kind = TransientKind.SparkStreak;
                sp.ScaleMode = ScaleCurve.EaseOut;
                sp.Pos = center + Vector2.up * 0.35f + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 0.35f;
                sp.Vel = new Vector2(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd * 0.78f + Random.Range(0.4f, 1.4f));
                sp.Drag = 2.75f;
                sp.OrientToVelocity = true;
                sp.StretchBySpeed = 0.24f;
                sp.Life = life;
                sp.MaxLife = life;
                sp.StartScale = Random.Range(0.92f, 1.38f);
                sp.EndScale = 0.18f;
                sp.UseMidColor = true;
                sp.StartColor = WarmIvory;
                sp.MidColor = (i % 2 == 0) ? Gold : secondaryColor;
                sp.EndColor = PixelDraw.Alpha(secondaryColor, 0f);
                _fx.AddTransientParticle(sp);
            }
        }

        private void SpawnCentralHdrHalo(Vector2 center, float startScale, float endScale, float duration, Color coreColor, Color midColor, Color fadeColor)
        {
            TransientParticle halo = _fx.AcquireParticle();
            halo.Sr = _ctx.AcquireTransientRenderer("SacTierHdrHalo", EnvArtV2.Fit("halo_rond", 0, VfxSpriteAtlas.GetContrastedHaloSprite("sac_tier_hdr_halo", midColor, 64)), 5156);
            CrimsonHdrMaterials.ApplySubtleRim(halo.Sr);
            halo.Kind = TransientKind.RuneFragment;
            halo.ScaleMode = ScaleCurve.EaseOut;
            halo.Pos = center + Vector2.up * 0.24f;
            halo.RotSpeed = 48f;
            halo.Life = duration;
            halo.MaxLife = duration;
            halo.StartScale = startScale;
            halo.EndScale = endScale;
            halo.UseMidColor = true;
            halo.StartColor = PixelDraw.Alpha(coreColor, 0.62f);
            halo.MidColor = PixelDraw.Alpha(midColor, 0.42f);
            halo.EndColor = PixelDraw.Alpha(fadeColor, 0f);
            _fx.AddTransientParticle(halo);
        }

        private void SpawnSpiralRunes(Vector2 center, int baseCount, int highCap, float radiusMul, bool doubleHelix)
        {
            int count = ScaledCapped(baseCount, 4, highCap);
            for (int i = 0; i < count; i++)
            {
                bool secondStrand = doubleHelix && ((i & 1) == 1);
                float strandIndex = doubleHelix ? (i / 2) : i;
                float strandCount = doubleHelix ? Mathf.Max(1f, count * 0.5f) : count;
                float phase = (strandIndex / strandCount) * Mathf.PI * 2f + (secondStrand ? Mathf.PI : 0f);
                float spinDir = secondStrand ? -1f : 1f;
                float life = Random.Range(0.72f, 1.18f);

                TransientParticle rn = _fx.AcquireParticle();
                rn.Sr = _ctx.AcquireTransientRenderer("SacTierRune", EnvArtV2.Fit("rune_volante", i % 4, VfxSpriteAtlas.GetRuneFragmentSprite(i % 4)), 5759);
                if (secondStrand) CrimsonHdrMaterials.ApplyMagicPulse(rn.Sr);
                else CrimsonHdrMaterials.ApplyGlow(rn.Sr);
                rn.Kind = TransientKind.VortexSwirl;
                rn.ScaleMode = ScaleCurve.PopOut;
                rn.Anchor = center + Vector2.up * 0.25f;
                rn.Pos = rn.Anchor;
                rn.Phase = phase;
                rn.OrbitRadius = (secondStrand ? 1.25f : 0.85f) * radiusMul;
                rn.EndOrbitRadius = Random.Range(3.2f, 4.8f) * radiusMul;
                rn.OrbitSpeed = Random.Range(6.2f, 8.2f) * spinDir;
                rn.RiseSpeed = Random.Range(2.6f, 4.3f);
                rn.TumbleSpeed = Random.Range(5.0f, 8.2f);
                rn.TwinkleSpeed = 20f;
                rn.TwinkleAmp = 0.36f;
                rn.Life = life;
                rn.MaxLife = life;
                rn.StartScale = Random.Range(0.95f, 1.38f);
                rn.EndScale = 0.26f;
                rn.UseMidColor = true;
                rn.StartColor = WarmIvory;
                rn.MidColor = secondStrand ? EclipsePurple : Gold;
                rn.EndColor = PixelDraw.Alpha(secondStrand ? EclipseDeepViolet : Crimson, 0f);
                _fx.AddTransientParticle(rn);
            }
        }

        private void SpawnDarkPetalSpiral(Vector2 center, int baseCount, int highCap, float minEndR, float maxEndR, float lifeMin, float lifeMax)
        {
            int count = ScaledCapped(baseCount, 6, highCap);
            for (int i = 0; i < count; i++)
            {
                float phase = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.18f, 0.18f);
                float life = Random.Range(lifeMin, lifeMax);
                Color petalCol = (i % 2 == 0) ? DarkPetalObsidian : DarkPetalCrimson;

                TransientParticle pt = _fx.AcquireParticle();
                Sprite pinkPetal = VfxSpriteAtlas.GetSakuraPetalSprite(i % 3);
                Sprite petalSprite = EnvArtV2.Fit("autel_petale_noir", i % 3, pinkPetal);
                pt.Sr = _ctx.AcquireTransientRenderer("SacDarkPetal", petalSprite, 5752);
                pt.Kind = TransientKind.VortexSwirl;
                pt.ScaleMode = ScaleCurve.PopOut;
                pt.Anchor = center + Vector2.up * 0.28f;
                pt.Pos = pt.Anchor;
                pt.Phase = phase;
                pt.OrbitRadius = Random.Range(0.55f, 1.25f);
                pt.EndOrbitRadius = Random.Range(minEndR, maxEndR);
                pt.OrbitSpeed = Random.Range(3.4f, 5.6f) * (i % 3 == 0 ? -1f : 1f);
                pt.RiseSpeed = Random.Range(1.1f, 2.6f);
                pt.RotSpeed = Random.Range(-280f, 280f);
                pt.TumbleSpeed = Random.Range(6.0f, 10.2f);
                pt.Life = life;
                pt.MaxLife = life;
                pt.StartScale = Random.Range(1.10f, 1.62f);
                pt.EndScale = 0.42f;
                pt.UseMidColor = true;
                pt.StartColor = DarkPetalCrimson;
                pt.MidColor = petalCol;
                pt.EndColor = PixelDraw.Alpha(DarkPetalObsidian, 0f);
                if (petalSprite != pinkPetal) // image v2 deja noire : la teinter la rendrait invisible
                {
                    pt.StartColor = pt.MidColor = Color.white;
                    pt.EndColor = new Color(1f, 1f, 1f, 0f);
                }
                _fx.AddTransientParticle(pt);
            }
        }

        private void SpawnHighSpeedBloodDrops(Vector2 center, int baseCount, int highCap, float speedMul)
        {
            int count = ScaledCapped(baseCount, 5, highCap);
            for (int i = 0; i < count; i++)
            {
                float ang = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.22f, 0.22f);
                float spd = Random.Range(5.6f, 9.8f) * speedMul;
                float life = Random.Range(0.46f, 0.82f);

                TransientParticle dr = _fx.AcquireParticle();
                dr.Sr = _ctx.AcquireTransientRenderer("SacTierBloodDrop", EnvArtV2.Fit("goutte_sang", i % 3, VfxSpriteAtlas.GetBloodDropSprite(i % 3)), 5748);
                dr.Kind = TransientKind.BloodDrop;
                dr.ScaleMode = ScaleCurve.PopOut;
                dr.Pos = center + Vector2.up * 0.35f + Random.insideUnitCircle * 0.45f;
                dr.Vel = new Vector2(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd * 0.68f + Random.Range(2.4f, 4.8f));
                dr.Drag = 1.35f;
                dr.Gravity = 8.4f;
                dr.OrientToVelocity = true;
                dr.StretchBySpeed = 0.22f;
                dr.Life = life;
                dr.MaxLife = life;
                dr.StartScale = Random.Range(0.85f, 1.28f);
                dr.EndScale = 0.28f;
                dr.UseMidColor = true;
                dr.StartColor = WarmIvory;
                dr.MidColor = Crimson;
                dr.EndColor = PixelDraw.Alpha(DarkPetalCrimson, 0f);
                _fx.AddTransientParticle(dr);
            }
        }

        private void SpawnConvergingRitualBeams(Vector2 center, Color startTint, Color peakTint, float startRadius, float duration)
        {
            const int beamCount = 6;
            Sprite beamSprite = EnvArtV2.Fit("rayon_rituel", 0, VfxSpriteAtlas.GetLightBeamSprite());
            for (int i = 0; i < beamCount; i++)
            {
                float angDeg = i * 60f + 15f;
                float angRad = angDeg * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(angRad), Mathf.Sin(angRad));

                TransientParticle b = _fx.AcquireParticle();
                b.Sr = _ctx.AcquireTransientRenderer("SacConvergeBeam", beamSprite, 5158);
                CrimsonHdrMaterials.ApplyGlow(b.Sr);
                b.Sr.transform.localRotation = Quaternion.Euler(0f, 0f, angDeg + 90f);
                b.Kind = TransientKind.RuneFragment;
                b.ScaleMode = ScaleCurve.BellPulse;
                b.Pos = center + new Vector2(dir.x * startRadius, dir.y * startRadius * 0.78f);
                b.Vel = new Vector2(-dir.x * (startRadius * 1.55f), -dir.y * (startRadius * 1.20f));
                b.Drag = 2.05f;
                b.TwinkleSpeed = 24f;
                b.TwinkleAmp = 0.26f;
                b.Phase = i * 0.8f;
                b.Life = duration;
                b.MaxLife = duration;
                b.StartScale = 1.22f;
                b.EndScale = 0.45f;
                b.UseMidColor = true;
                b.StartColor = PixelDraw.Alpha(startTint, 0.62f);
                b.MidColor = PixelDraw.Alpha(peakTint, 0.98f);
                b.EndColor = PixelDraw.Alpha(startTint, 0f);
                _fx.AddTransientParticle(b);
            }
        }

        private void SpawnAltarLightColumn(Vector2 center, float duration)
        {
            TransientParticle col = _fx.AcquireParticle();
            col.Sr = _ctx.AcquireTransientRenderer("SacAltarColumn", EnvArtV2.Fit("rayon_rituel", 0, VfxSpriteAtlas.GetCrimsonSkyBeamSprite()), 5160);
            CrimsonHdrMaterials.ApplyGlow(col.Sr);
            col.Kind = TransientKind.RuneFragment;
            col.ScaleMode = ScaleCurve.PopOut;
            col.Pos = center + Vector2.down * 0.16f;
            col.Vel = Vector2.zero;
            col.Drag = 0f;
            col.TwinkleSpeed = 22f;
            col.TwinkleAmp = 0.24f;
            col.Life = duration;
            col.MaxLife = duration;
            col.StartScale = 1.48f;
            col.EndScale = 1.78f;
            col.UseMidColor = true;
            col.StartColor = new Color(1.00f, 0.92f, 0.56f, 0.96f);
            col.MidColor = new Color(1.00f, 0.42f, 0.24f, 0.88f);
            col.EndColor = PixelDraw.Alpha(Crimson, 0f);
            _fx.AddTransientParticle(col);
        }

        private void SpawnEclipseDoubleSkyBeam(Vector2 center, float duration)
        {
            Sprite skyBeam = EnvArtV2.Fit("rayon_rituel", 0, VfxSpriteAtlas.GetCrimsonSkyBeamSprite());

            // Outer wide blood-purple sheath anchored squarely on the Altar dais
            TransientParticle sheath = _fx.AcquireParticle();
            sheath.Sr = _ctx.AcquireTransientRenderer("SacEclipseSheath", skyBeam, 5160);
            CrimsonHdrMaterials.ApplyGlow(sheath.Sr);
            sheath.Kind = TransientKind.RuneFragment;
            sheath.ScaleMode = ScaleCurve.PopOut;
            sheath.Pos = center + Vector2.down * 0.24f;
            sheath.Vel = Vector2.zero;
            sheath.Drag = 0f;
            sheath.TwinkleSpeed = 16f;
            sheath.TwinkleAmp = 0.18f;
            sheath.Life = duration;
            sheath.MaxLife = duration;
            sheath.StartScale = 2.05f;
            sheath.EndScale = 2.45f;
            sheath.UseMidColor = true;
            sheath.StartColor = new Color(0.95f, 0.22f, 0.56f, 0.94f);
            sheath.MidColor = new Color(0.753f, 0.240f, 0.920f, 0.86f);
            sheath.EndColor = PixelDraw.Alpha(DeepBlood, 0f);
            _fx.AddTransientParticle(sheath);

            // Inner narrow incandescent white-gold core pulsing while rooted at the Altar base
            TransientParticle core = _fx.AcquireParticle();
            core.Sr = _ctx.AcquireTransientRenderer("SacEclipseCore", skyBeam, 5162);
            CrimsonHdrMaterials.ApplyMagicPulse(core.Sr);
            core.Kind = TransientKind.RuneFragment;
            core.ScaleMode = ScaleCurve.BellPulse;
            core.Pos = center + Vector2.down * 0.10f;
            core.Vel = Vector2.zero;
            core.Drag = 0f;
            core.TwinkleSpeed = 30f;
            core.TwinkleAmp = 0.36f;
            core.Life = duration;
            core.MaxLife = duration;
            core.StartScale = 1.36f;
            core.EndScale = 0.55f;
            core.UseMidColor = true;
            core.StartColor = WarmIvory;
            core.MidColor = new Color(1.00f, 0.91f, 0.48f, 0.96f);
            core.EndColor = PixelDraw.Alpha(EclipsePurple, 0f);
            _fx.AddTransientParticle(core);
        }

        private void SpawnEclipseGroundVortex(Vector2 center, float duration)
        {
            // In-world obsidian-indigo swirling eclipse vortex with purple-gold rim around the Altar
            TransientParticle vortex = _fx.AcquireParticle();
            vortex.Sr = _ctx.AcquireTransientRenderer("SacEclipseGroundVortex", EnvArtV2.Fit("vortex_eclipse", 0, GetEclipseGroundVortexSprite()), -9971);
            vortex.Kind = TransientKind.RuneFragment;
            vortex.ScaleMode = ScaleCurve.EaseOut;
            vortex.Pos = center;
            vortex.RotSpeed = -78f;
            vortex.Life = duration;
            vortex.MaxLife = duration;
            vortex.StartScale = 0.95f;
            vortex.EndScale = 2.65f;
            vortex.UseMidColor = true;
            vortex.StartColor = new Color(1f, 1f, 1f, 0.92f);
            vortex.MidColor = new Color(0.95f, 0.88f, 1f, 0.82f);
            vortex.EndColor = new Color(0.70f, 0.45f, 0.90f, 0f);
            _fx.AddTransientParticle(vortex);

            // Counter-rotating purple-gold outer ring anchored on the same ground layer
            _fx.SpawnRing(center, "sac_t30_eclipse_rim", Gold, 96, 1.35f, 7.4f, duration * 0.86f, 0.03f, -9971, 64f);
        }

        private void SpawnFallingBloodRainBurst(Vector2 center, int count, float spreadRadius)
        {
            int highCap = Mathf.Min(36, Mathf.CeilToInt(count * 1.15f));
            int actualCount = ScaledCapped(count, Mathf.Min(count, 6), highCap);
            if (actualCount <= 0) return;

            for (int i = 0; i < actualCount; i++)
            {
                float ang = (i / (float)actualCount) * Mathf.PI * 2f + Random.Range(-0.26f, 0.26f);
                float life = Random.Range(0.56f, 0.94f);
                float gravity = Random.Range(16.0f, 21.0f);
                float targetDist = Random.Range(1.1f, spreadRadius * 0.86f);
                float startJitter = Random.Range(0.20f, 0.72f);

                float vx = Mathf.Cos(ang) * (targetDist / life) * 1.10f;
                float vyGround = Mathf.Sin(ang) * (targetDist * 0.56f / life);
                float vyArc = gravity * life * Random.Range(0.47f, 0.56f);

                TransientParticle drop = _fx.AcquireParticle();
                drop.Sr = _ctx.AcquireTransientRenderer("SacFallingBloodDrop", EnvArtV2.Fit("goutte_sang", i % 3, VfxSpriteAtlas.GetBloodDropSprite(i % 3)), 5749);
                drop.Kind = TransientKind.BloodDrop;
                drop.ScaleMode = ScaleCurve.PopOut;
                drop.Pos = center + Vector2.up * 0.42f + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang) * 0.65f) * startJitter;
                drop.Vel = new Vector2(vx, vyGround + vyArc);
                drop.Drag = 0.36f;
                drop.Gravity = gravity;
                drop.OrientToVelocity = true;
                drop.StretchBySpeed = 0.22f;
                drop.Life = life;
                drop.MaxLife = life;
                drop.StartScale = Random.Range(0.88f, 1.34f);
                drop.EndScale = 0.44f;
                drop.UseMidColor = true;
                drop.StartColor = new Color(0.98f, 0.18f, 0.32f, 0.98f);
                drop.MidColor = Crimson;
                drop.EndColor = PixelDraw.Alpha(DeepBlood, 0f);
                _fx.AddTransientParticle(drop);
            }
        }

        private static Sprite GetEclipseGroundVortexSprite()
        {
            if (_eclipseVortexSprite != null) return _eclipseVortexSprite;

            const int size = 96;
            _eclipseVortexTex = PixelDraw.CreateBlank(size, size, FilterMode.Bilinear);
            float cx = size * 0.5f;
            float cy = size * 0.5f;
            float radius = size * 0.48f;

            Color obsidianCore = new Color(0.035f, 0.014f, 0.082f, 1f);
            Color deepIndigo = new Color(0.118f, 0.055f, 0.245f, 1f);
            Color rimPurple = new Color(0.659f, 0.333f, 0.969f, 1f); // #a855f7
            Color rimGold = new Color(0.984f, 0.749f, 0.141f, 1f);   // #fbbf24

            for (int y = 0; y < size; y++)
            {
                float dy = ((y + 0.5f) - cy) / radius;
                for (int x = 0; x < size; x++)
                {
                    float dx = ((x + 0.5f) - cx) / radius;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d >= 1f) continue;

                    float ang = Mathf.Atan2(dy, dx);
                    float spiralPhase = ang * 5f + d * 10.5f;
                    float spiralWave = 0.5f + 0.5f * Mathf.Sin(spiralPhase);
                    float secondaryArm = 0.5f + 0.5f * Mathf.Cos(ang * 3f - d * 7.0f);

                    // Dark obsidian-indigo swirling ring (softly recessed center so Altar remains clear)
                    float outerMask = Mathf.SmoothStep(1f, 0f, Mathf.Clamp01((d - 0.86f) / 0.14f));
                    float ringEnvelope = Mathf.SmoothStep(0.16f, 0.44f, d) * outerMask;
                    float darkDensity = ringEnvelope * (0.62f + 0.38f * (spiralWave * 0.7f + secondaryArm * 0.3f));
                    float centerShade = Mathf.Exp(-d * d * 4.5f) * 0.34f;

                    // Crisp luminous purple-gold border wrapping the outer rim
                    float rimBand = Mathf.Exp(-Mathf.Pow((d - 0.84f) / 0.052f, 2f)) * outerMask;
                    float goldAccent = Mathf.Exp(-Mathf.Pow((d - 0.87f) / 0.024f, 2f)) * (0.45f + 0.55f * spiralWave) * outerMask;

                    Color baseCol = Color.Lerp(obsidianCore, deepIndigo, spiralWave * 0.55f + d * 0.25f);
                    Color rimCol = Color.Lerp(rimPurple, rimGold, Mathf.Clamp01(goldAccent * 1.45f));
                    float rimWeight = Mathf.Clamp01(rimBand * 0.92f + goldAccent * 0.85f);

                    Color finalCol = Color.Lerp(baseCol, rimCol, rimWeight);
                    float alpha = Mathf.Clamp01(Mathf.Max(darkDensity * 0.76f + centerShade, rimWeight * 0.90f));
                    if (alpha <= 0.004f) continue;

                    finalCol.a = alpha;
                    _eclipseVortexTex.SetPixel(x, y, finalCol);
                }
            }

            _eclipseVortexSprite = PixelDraw.ToSprite(_eclipseVortexTex, 16f, new Vector2(0.5f, 0.5f));
            return _eclipseVortexSprite;
        }

        private void SpawnEclipseGroundPool(Vector2 center, float duration)
        {
            TransientParticle pool = _fx.AcquireParticle();
            pool.Sr = _ctx.AcquireTransientRenderer("SacEclipseGroundPool", EnvArtV2.Fit("nappe_sang", 0, VfxSpriteAtlas.GetCrimsonGroundPoolSprite()), -9969);
            CrimsonHdrMaterials.ApplySubtleRim(pool.Sr);
            pool.Kind = TransientKind.RuneFragment;
            pool.ScaleMode = ScaleCurve.EaseOut;
            pool.Pos = center;
            pool.Life = duration;
            pool.MaxLife = duration;
            pool.StartScale = 1.10f;
            pool.EndScale = 6.50f;
            pool.UseMidColor = true;
            pool.StartColor = new Color(1.00f, 0.88f, 0.96f, 0.92f);
            pool.MidColor = new Color(0.86f, 0.24f, 0.68f, 0.78f);
            pool.EndColor = PixelDraw.Alpha(DarkPetalCrimson, 0f);
            _fx.AddTransientParticle(pool);
        }

        private void SpawnAltarCornerEmberFountains(Vector2 center)
        {
            int perCorner = ScaledCapped(4, 2, 5);
            Sprite emberSprite = EnvArtV2.Fit("braise", 0, VfxSpriteAtlas.GetEmberSprite());

            for (int c = 0; c < AltarCornerOffsets.Length; c++)
            {
                Vector2 offset = AltarCornerOffsets[c];
                Vector2 cornerPos = center + offset;

                // Crisp ignition ring on each Altar corner brazier
                _fx.SpawnRing(cornerPos, "sac_t30_brazier", Gold, 64, 0.25f, 2.6f, 0.46f, 0.05f, 5156, (c % 2 == 0) ? 70f : -70f);

                for (int i = 0; i < perCorner; i++)
                {
                    float life = Random.Range(0.75f, 1.25f);
                    bool purpleSpark = ((c + i) & 1) == 1;

                    TransientParticle em = _fx.AcquireParticle();
                    em.Sr = _ctx.AcquireTransientRenderer("SacAltarCornerEmber", emberSprite, 5742);
                    CrimsonHdrMaterials.ApplyGlow(em.Sr);
                    em.Kind = TransientKind.Ember;
                    em.ScaleMode = ScaleCurve.PopOut;
                    em.Pos = cornerPos + Random.insideUnitCircle * 0.32f;
                    em.Vel = new Vector2(
                        Random.Range(-1.35f, 1.35f) - offset.x * 0.16f,
                        Random.Range(4.4f, 7.6f));
                    em.Drag = 1.25f;
                    em.Gravity = -1.15f;
                    em.TurbulenceAmp = 2.5f;
                    em.TurbulenceFreq = 5.8f;
                    em.TwinkleSpeed = 22f;
                    em.TwinkleAmp = 0.36f;
                    em.Phase = Random.Range(0f, Mathf.PI * 2f);
                    em.Life = life;
                    em.MaxLife = life;
                    em.StartScale = Random.Range(0.95f, 1.52f);
                    em.EndScale = 0.24f;
                    em.UseMidColor = true;
                    em.StartColor = WarmIvory;
                    em.MidColor = purpleSpark ? EclipsePurple : FlameOrange;
                    em.EndColor = PixelDraw.Alpha(Crimson, 0f);
                    _fx.AddTransientParticle(em);
                }
            }
        }

        private static int ScaledCapped(int baseCount, int minWhenEnabled, int highCap)
        {
            int scaled = CrimsonVfxSettings.ScaleCount(baseCount, minWhenEnabled);
            return scaled > highCap ? highCap : scaled;
        }
    }
}
