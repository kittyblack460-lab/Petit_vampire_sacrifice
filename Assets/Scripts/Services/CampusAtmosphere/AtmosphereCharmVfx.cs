using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Baiser de Charme : empreinte de levres qui s'envole, onde unique en vrais pixels et eclats autour des tetes.
    /// Les eclats suivent la fille et passent derriere les personnages, donc jamais devant un visage.
    /// </summary>
    internal sealed class AtmosphereCharmVfx
    {
        private static readonly Color Blush = new Color(0.992f, 0.643f, 0.686f, 1f);
        private static readonly Color SoftGold = new Color(0.992f, 0.902f, 0.541f, 1f);

        private const int MaxFloaters = 96;
        private const int MaxWaves = 3;
        private const float WaveExpand = 0.62f;
        private const float WaveHold = 0.12f;
        private const float WaveFade = 0.26f;
        private const float WaveMargin = 3f; // texels autour de l'anneau
        private const int BehindCharacters = 600; // 6 unites de profondeur : derriere toute la troupe

        private static readonly int PropSize = Shader.PropertyToID("_Size");
        private static readonly int PropRadius = Shader.PropertyToID("_Radius");
        private static readonly int PropTrail = Shader.PropertyToID("_TrailLen");
        private static readonly int PropDissolve = Shader.PropertyToID("_Dissolve");

        // Places des eclats autour de la tete : gauche, droite, puis au-dessus
        private static readonly Vector2[] GlintSpots = { new Vector2(-0.66f, 1.22f), new Vector2(0.68f, 1.42f), new Vector2(0.30f, 2.02f) };

        private enum FloaterKind { Lips, Glint, Crumb }

        private sealed class Floater
        {
            public FloaterKind Kind;
            public SpriteRenderer Sr;
            public Transform Follow;
            public Vector2 Anchor;
            public Vector2 Offset;
            public Vector2 Travel;
            public float Delay;
            public float Age;
            public float Life;
            public float Phase;
        }

        private sealed class Wave
        {
            public SpriteRenderer Sr;
            public float Age;
            public float MaxRadius;
        }

        private readonly AtmosphereContext _ctx;
        private readonly AtmosphereTransientFx _fx;
        private readonly List<Floater> _floaters = new List<Floater>(MaxFloaters);
        private readonly Stack<Floater> _floaterPool = new Stack<Floater>(MaxFloaters);
        private readonly List<Wave> _waves = new List<Wave>(MaxWaves);
        private readonly Stack<Wave> _wavePool = new Stack<Wave>(MaxWaves);
        private MaterialPropertyBlock _props;
        private static Material _ringMat;

        public AtmosphereCharmVfx(AtmosphereContext ctx, AtmosphereTransientFx fx)
        {
            _ctx = ctx;
            _fx = fx;
        }

        /// <summary>Rayon de l'onde a cet age (0 a 1 de sa portee) et ce qu'il reste d'elle : la lumiere au sol la suit.</summary>
        internal static float GetWaveReach01(float age, out float left01)
        {
            left01 = 1f - Mathf.Clamp01((age - WaveExpand) / (WaveHold + WaveFade));
            return Mathf.Sin(Mathf.Clamp01(age / WaveExpand) * Mathf.PI * 0.5f);
        }

        /// <summary>Instant ou l'onde atteint une fille : ses eclats s'allument au passage.</summary>
        internal static float GetWaveArrival(float distance, float maxRadius)
        {
            float k = Mathf.Clamp01(distance / Mathf.Max(0.1f, maxRadius));
            return Mathf.Asin(k) / (Mathf.PI * 0.5f) * WaveExpand;
        }

        public void SpawnCharmSparkle(Vector2 pos)
        {
            _ctx.EnsureContainers();
            int count = Random.value < 0.45f ? 2 : 1;

            for (int i = 0; i < count; i++)
            {
                Color roseGold = Color.Lerp(Blush, SoftGold, Random.value);
                float side = (i + (Random.value < 0.5f ? 0 : 1)) % 2 == 0 ? -1f : 1f; // sur les cotes : le visage reste degage
                Vector2 p = pos + new Vector2(side * Random.Range(0.38f, 0.62f), Random.Range(0.1f, 1.0f));
                Vector2 vel = new Vector2(side * Random.Range(0.05f, 0.30f), Random.Range(0.75f, 1.35f));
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
                sp.StartScale = Random.Range(0.34f, 0.56f);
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

        /// <summary>Deux ou trois eclats qui s'allument a cote et au-dessus de la tete, puis montent doucement.</summary>
        public void SpawnCharmBurst(Transform girl, Vector2 feet, int count, float delay)
        {
            count = Mathf.Min(GlintSpots.Length, CrimsonVfxSettings.ScaleCount(count, 1));
            int order = Mathf.RoundToInt(-feet.y * 100f) - BehindCharacters;
            for (int i = 0; i < count; i++)
            {
                Floater f = Add(FloaterKind.Glint, girl, feet, GlintSpots[i], order);
                f.Travel = new Vector2(GlintSpots[i].x * 0.22f, 0.62f);
                f.Delay = delay + i * 0.07f;
                f.Life = 0.95f + i * 0.08f;
            }
        }

        /// <summary>Le baiser quitte la main du vampire, monte en grandissant et seme trois petits coeurs.</summary>
        public void SpawnKiss(Transform player, Vector2 feet, bool left, float delay)
        {
            float side = left ? -1f : 1f;
            Vector2 start = new Vector2(side * 0.72f, 0.92f);
            Vector2 travel = new Vector2(side * 1.95f, 1.75f);
            Floater lips = Add(FloaterKind.Lips, player, feet, start, 5900);
            lips.Travel = travel;
            lips.Delay = delay;
            lips.Life = 1.05f;
            lips.Sr.flipX = left;

            int crumbs = CrimsonVfxSettings.ScaleCount(3, 0);
            for (int i = 0; i < crumbs; i++)
            {
                float u = (i + 1f) / (crumbs + 1f);
                Floater c = Add(FloaterKind.Crumb, player, feet, start + travel * EaseOut(u * 0.62f) + new Vector2(0f, (i & 1) == 0 ? -0.24f : 0.20f), 5890);
                c.Travel = new Vector2(side * 0.10f, 0.34f);
                c.Delay = delay + u * 0.62f * lips.Life;
                c.Life = 0.52f;
            }
        }

        /// <summary>Une seule onde, qui s'arrete exactement a la portee du pouvoir.</summary>
        public void SpawnWinkWave(Vector2 pos, float maxRadius)
        {
            Material mat = GetRingMaterial();
            if (mat == null)
            {
                _fx.SpawnRing(pos, "wink_outer", new Color(0.957f, 0.247f, 0.369f, 1f), 96, 0.45f, maxRadius, WaveExpand, 0f, -9958, 0f);
                return;
            }
            if (_waves.Count >= MaxWaves) ReleaseWave(0);

            Wave w = _wavePool.Count > 0 ? _wavePool.Pop() : new Wave();
            w.Sr = _ctx.AcquireTransientRenderer("CharmWave", CharmKissSprites.GetUnitQuad(), -9958);
            w.Sr.sharedMaterial = mat;
            w.Sr.transform.position = new Vector3(pos.x, pos.y, 0f);
            w.Age = 0f;
            w.MaxRadius = Mathf.Max(1f, maxRadius);
            _waves.Add(w);
            DrawWave(w);
        }

        internal void Update(float dt)
        {
            for (int i = _waves.Count - 1; i >= 0; i--)
            {
                Wave w = _waves[i];
                w.Age += dt;
                if (w.Sr == null || w.Age >= WaveExpand + WaveHold + WaveFade) ReleaseWave(i);
                else DrawWave(w);
            }

            for (int i = _floaters.Count - 1; i >= 0; i--)
            {
                Floater f = _floaters[i];
                if (f.Delay > 0f) f.Delay -= dt;
                else f.Age += dt;
                if (f.Sr == null || f.Age >= f.Life) ReleaseFloater(i);
                else DrawFloater(f);
            }
        }

        internal void Clear()
        {
            for (int i = _waves.Count - 1; i >= 0; i--) ReleaseWave(i);
            for (int i = _floaters.Count - 1; i >= 0; i--) ReleaseFloater(i);
        }

        private static float EaseOut(float t) => 1f - (1f - t) * (1f - t);

        private void DrawWave(Wave w)
        {
            float k = Mathf.Sin(Mathf.Clamp01(w.Age / WaveExpand) * Mathf.PI * 0.5f);
            float radius = Mathf.Lerp(0.35f, w.MaxRadius, k) * CharmKissSprites.Ppu;
            float size = Mathf.Ceil(radius + WaveMargin) * 2f; // nombre pair : le centre tombe entre deux pixels
            float dissolve = Mathf.Clamp01((w.Age - WaveExpand - WaveHold) / WaveFade);

            w.Sr.transform.localScale = Vector3.one * (size / CharmKissSprites.Ppu);
            if (_props == null) _props = new MaterialPropertyBlock();
            w.Sr.GetPropertyBlock(_props);
            _props.SetFloat(PropSize, size);
            _props.SetFloat(PropRadius, radius);
            _props.SetFloat(PropTrail, Mathf.Lerp(20f, 9f, k) * (1f - dissolve));
            _props.SetFloat(PropDissolve, dissolve);
            w.Sr.SetPropertyBlock(_props);
        }

        private void DrawFloater(Floater f)
        {
            bool visible = f.Delay <= 0f;
            f.Sr.enabled = visible;
            if (f.Follow != null && (f.Kind == FloaterKind.Glint || !visible)) // le baiser se detache du vampire en partant
                f.Anchor = f.Follow.position;
            if (!visible) return;

            float t = Mathf.Clamp01(f.Age / f.Life);
            Vector2 p = f.Anchor + f.Offset + f.Travel * EaseOut(t);
            if (f.Kind == FloaterKind.Lips)
            {
                f.Sr.sprite = CharmKissSprites.GetLips(t);
                p.y += Mathf.Sin(t * Mathf.PI * 2f) * 0.10f;
            }
            else
            {
                f.Sr.sprite = f.Kind == FloaterKind.Crumb
                    ? CharmKissSprites.GetHeart(0, t)
                    : VfxSpriteAtlas.GetSparkleSprite(t < 0.18f || t > 0.85f ? 0 : (t < 0.60f ? 1 : 2));
                p.x += Mathf.Sin(f.Age * 5.5f + f.Phase) * 0.05f;
            }
            f.Sr.transform.position = new Vector3(p.x, p.y, 0f);
        }

        private Floater Add(FloaterKind kind, Transform follow, Vector2 anchor, Vector2 offset, int order)
        {
            if (_floaters.Count >= MaxFloaters) ReleaseFloater(0);
            Floater f = _floaterPool.Count > 0 ? _floaterPool.Pop() : new Floater();
            f.Kind = kind;
            f.Follow = follow;
            f.Anchor = anchor;
            f.Offset = offset;
            f.Travel = Vector2.zero;
            f.Delay = 0f;
            f.Age = 0f;
            f.Life = 1f;
            f.Phase = Random.Range(0f, Mathf.PI * 2f);
            f.Sr = _ctx.AcquireTransientRenderer("CharmFloater", null, order);
            f.Sr.enabled = false;
            _floaters.Add(f);
            return f;
        }

        private void ReleaseFloater(int i)
        {
            Floater f = _floaters[i];
            _ctx.ReleaseTransientRenderer(f.Sr);
            f.Sr = null;
            f.Follow = null;
            _floaters.RemoveAt(i);
            _floaterPool.Push(f);
        }

        private void ReleaseWave(int i)
        {
            Wave w = _waves[i];
            if (w.Sr != null) w.Sr.SetPropertyBlock(null); // le renderer est partage avec les autres effets
            _ctx.ReleaseTransientRenderer(w.Sr);
            w.Sr = null;
            _waves.RemoveAt(i);
            _wavePool.Push(w);
        }

        private static Material GetRingMaterial()
        {
            if (_ringMat != null) return _ringMat;
            Shader sh = Resources.Load<Shader>("GothicArt/Shaders/CrimsonPixelRing");
            if (sh == null || !sh.isSupported) return null;
            _ringMat = new Material(sh) { name = "Crimson_PixelRing", hideFlags = HideFlags.HideAndDontSave };
            return _ringMat;
        }
    }
}
