using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Effets de sang et de chauves-souris autour de l'ascension du vampire 3D (ses ailes de sang sont dans ses images).
    /// Tout reste derriere lui ou loin de son visage.
    /// </summary>
    internal sealed class AtmosphereAscensionVfx
    {
        private static readonly Color Blood = new Color(0.902f, 0.161f, 0.314f, 1f);
        private static readonly Color DeepBlood = new Color(0.533f, 0.075f, 0.216f, 1f);
        private const int Behind = 5600; // le vampire est a 5610
        private const int Front = 5640;
        private const float WingRadius = 1.9f; // rien ne part de plus pres : l'ouverture des ailes doit rester visible

        private readonly AtmosphereContext _ctx;
        private readonly AtmosphereTransientFx _fx;
        private Sprite[] _oldBats;

        internal AtmosphereAscensionVfx(AtmosphereContext ctx, AtmosphereTransientFx fx)
        {
            _ctx = ctx;
            _fx = fx;
        }

        /// <summary>Montee : le sang du sol est aspire en spirale vers lui.</summary>
        internal void SpawnGather(Vector2 feet, float strength)
        {
            int n = CrimsonVfxSettings.ScaleCount(3, 1);
            for (int i = 0; i < n; i++)
            {
                float life = Random.Range(0.70f, 1.05f);
                TransientParticle p = Drop(feet + Vector2.up * 0.10f, life, Random.Range(0.32f, 0.52f), Behind);
                p.Kind = TransientKind.VortexSwirl;
                p.Anchor = feet + Vector2.up * 0.10f;
                p.Phase = Random.Range(0f, Mathf.PI * 2f);
                p.OrbitRadius = Random.Range(1.7f, 2.6f);
                p.EndOrbitRadius = 0.30f;
                p.OrbitSpeed = 3.4f;
                p.RiseSpeed = Mathf.Lerp(0.5f, 1.4f, strength);
                p.Pos = p.Anchor + new Vector2(Mathf.Cos(p.Phase) * p.OrbitRadius, Mathf.Sin(p.Phase) * p.OrbitRadius * 0.62f);
                _fx.AddTransientParticle(p);
            }
        }

        /// <summary>Les ailes s'ouvrent : ondes de sang, gerbe et nuee projetee.</summary>
        internal void SpawnWingsBurst(Vector2 heart)
        {
            _fx.SpawnRing(heart, "asc_wings_hot", Blood, 96, 0.4f, 7.0f, 0.55f, 0f, Behind - 2, 46f);
            _fx.SpawnRing(heart, "asc_wings_deep", DeepBlood, 96, 0.3f, 5.2f, 0.62f, 0.08f, Behind - 3, -38f);
            Splash(heart, WingRadius, CrimsonVfxSettings.ScaleCount(16, 8), 3.4f, 6.4f, Behind);
            Scatter(heart, WingRadius, CrimsonVfxSettings.ScaleCount(10, 5), 2.4f, 4.4f, 0.4f, 1.1f, false);
        }

        /// <summary>En vol : une grande ronde de chauves-souris, loin derriere les ailes.</summary>
        internal void SpawnSwarm(Vector2 heart)
        {
            int n = CrimsonVfxSettings.ScaleCount(2, 1);
            for (int i = 0; i < n; i++)
            {
                float life = Random.Range(1.3f, 1.8f);
                TransientParticle b = Bat(heart, life, Random.Range(0.42f, 0.68f), Behind);
                b.Kind = TransientKind.VortexSwirl;
                b.Anchor = heart;
                b.Phase = Random.Range(0f, Mathf.PI * 2f);
                b.OrbitRadius = Random.Range(2.4f, 3.1f);
                b.EndOrbitRadius = Random.Range(2.2f, 3.4f);
                b.OrbitSpeed = Random.value < 0.5f ? 1.5f : -1.5f;
                b.RiseSpeed = Random.Range(0.05f, 0.35f);
                b.Vel = new Vector2(-Mathf.Sin(b.Phase) * b.OrbitSpeed, 0f); // sert seulement a orienter les ailes
                b.Pos = heart + new Vector2(Mathf.Cos(b.Phase) * b.OrbitRadius, Mathf.Sin(b.Phase) * b.OrbitRadius * 0.62f);
                _fx.AddTransientParticle(b);
            }
        }

        /// <summary>Il se disperse : la nuee s'envole vers le ciel, le sang retombe.</summary>
        internal void SpawnDissolve(Vector2 heart)
        {
            _fx.SpawnRing(heart, "asc_gone_blood", Blood, 96, 0.35f, 7.6f, 0.72f, 0f, Behind - 2, 40f);
            _fx.SpawnRing(heart, "asc_gone_deep", DeepBlood, 96, 0.30f, 5.0f, 0.66f, 0.10f, Behind - 3, -55f);
            Splash(heart, 0.6f, CrimsonVfxSettings.ScaleCount(20, 8), 2.2f, 5.4f, Front);
            Scatter(heart, 0.7f, CrimsonVfxSettings.ScaleCount(20, 9), 1.6f, 4.6f, 2.6f, 1.6f, true);
        }

        private void Splash(Vector2 from, float radius, int n, float slow, float fast, int order)
        {
            for (int i = 0; i < n; i++)
            {
                float ang = (i + Random.value) / n * Mathf.PI * 2f;
                float spd = Random.Range(slow, fast);
                Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang) * 0.75f);
                TransientParticle p = Drop(from + dir * radius, Random.Range(0.55f, 0.90f), Random.Range(0.34f, 0.60f), order);
                p.Kind = TransientKind.BloodDrop;
                p.Vel = dir * spd + Vector2.up * 1.6f;
                p.Drag = 1.4f;
                p.Gravity = 9f;
                p.OrientToVelocity = true;
                p.StretchBySpeed = 0.12f;
                _fx.AddTransientParticle(p);
            }
        }

        private void Scatter(Vector2 from, float radius, int n, float slow, float fast, float lift, float life, bool someInFront)
        {
            for (int i = 0; i < n; i++)
            {
                float ang = (i + Random.value * 0.7f) / n * Mathf.PI * 2f;
                Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang) * 0.6f);
                TransientParticle b = Bat(from + dir * radius, life * Random.Range(0.75f, 1.15f), Random.Range(0.42f, 0.78f), someInFront && i % 3 == 0 ? Front : Behind);
                b.Kind = TransientKind.Feather; // leger balancement
                b.Vel = dir * Random.Range(slow, fast) + Vector2.up * Random.Range(lift * 0.5f, lift);
                b.Drag = 0.5f;
                b.TurbulenceAmp = 5f;
                b.TurbulenceFreq = 6f;
                b.Phase = Random.Range(0f, 6f);
                _fx.AddTransientParticle(b);
            }
        }

        private TransientParticle Drop(Vector2 pos, float life, float scale, int order)
        {
            _ctx.EnsureContainers();
            TransientParticle p = _fx.AcquireParticle();
            p.Sr = _ctx.AcquireTransientRenderer("AscBloodDrop", VfxSpriteAtlas.GetBloodDropSprite(Random.Range(0, 3)), order);
            p.ScaleMode = ScaleCurve.PopOut;
            p.Pos = pos;
            p.Life = p.MaxLife = life;
            p.StartScale = scale;
            p.EndScale = scale * 0.35f;
            p.UseMidColor = true;
            p.StartColor = Color.white;
            p.MidColor = Color.white;
            p.EndColor = new Color(0.75f, 0.45f, 0.5f, 0f);
            return p;
        }

        private TransientParticle Bat(Vector2 pos, float life, float scale, int order)
        {
            _ctx.EnsureContainers();
            Sprite[] frames = BatDashSpriteService.GetMiniBatFrames();
            if (frames == null || frames.Length == 0 || frames[0] == null)
                frames = _oldBats ??= new[] { VfxSpriteAtlas.GetMiniBatSprite(0), VfxSpriteAtlas.GetMiniBatSprite(1) };
            TransientParticle b = _fx.AcquireParticle();
            b.Sr = _ctx.AcquireTransientRenderer("AscBat", frames[0], order);
            b.Frames = frames;
            b.FrameFps = 14f;
            b.ScaleMode = ScaleCurve.PopOut;
            b.Pos = pos;
            b.Life = b.MaxLife = life;
            b.StartScale = scale;
            b.EndScale = scale * 0.55f;
            b.UseMidColor = true;
            b.StartColor = Color.white;
            b.MidColor = Color.white;
            b.EndColor = new Color(1f, 1f, 1f, 0f);
            return b;
        }
    }
}
