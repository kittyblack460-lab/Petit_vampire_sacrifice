using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Rayons de clair de lune de la map v2. Tous partent de la meme lune, loin hors de l'ecran en haut a droite :
    /// leur sommet n'est jamais visible, et chacun finit en flaque de lumiere au sol. Lueur douce dans le coin du ciel.
    /// Des rayons fixes sur les lieux forts, d'autres qui derivent avec les nuages.
    /// Dessines au-dessus de la couche de lumiere (4250), donc jamais assombris ; en melange ecran, donc jamais brules.
    /// </summary>
    internal sealed class AtmosphereMoonRays
    {
        // ---- Reglages d'image -------------------------------------------------------------------------
        private const float BeamStrength = 0.50f;
        private const float PoolStrength = 0.44f;
        /// <summary>Lumiere ajoutee au decor et aux personnages dans la flaque.</summary>
        private const float GroundLight = 0.30f;
        private const float DustStrength = 0.85f;
        /// <summary>La lune, depuis le bord haut et droit de l'ecran. Loin : les rayons convergent a peine.</summary>
        private const float MoonRight = 6f, MoonUp = 34f;
        private const float SkyGlowStrength = 0.20f;
        private const float MinWidth = 3.8f, MaxWidth = 6.0f;
        /// <summary>Longueur, en demi-hauteurs d'ecran : le sommet sort toujours du cadre.</summary>
        private const float LengthInViews = 3.7f;
        private const float DustHeight = 11f;
        /// <summary>Force d'un rayon fixe quand un nuage passe : il faiblit sans s'eteindre.</summary>
        private const float CloudFloor = 0.38f;
        private const float RaidScale = 0.50f, BloodScale = 0.80f;
        /// <summary>Pluie d'eau : les rayons baissent entre ces deux densites (2 h = 0,34 ; 4 h = 0,62).</summary>
        private const float RainFadeStart = 0.25f, RainFadeEnd = 0.66f;

        private const int BeamOrder = 4255; // sous les halos (4260), lucioles et brume
        private const int DustOrder = 4256;
        private const int PoolOrder = -9980; // sous l'autel, les ombres, les zones de danger et les personnages

        private static readonly Color Silver = new Color(0.62f, 0.78f, 1.00f, 1f);
        private static readonly Color Lavender = new Color(0.76f, 0.72f, 1.00f, 1f);
        private static readonly Color Violet = new Color(0.68f, 0.36f, 1.00f, 1f);
        private static readonly Color Crimson = new Color(1.00f, 0.20f, 0.30f, 1f);

        private const float DriftHalfW = 24f, DriftHalfH = 16f;
        private const float BeamPivotY = 16f / 256f;
        private const float BeamCellFill = 0.94f;
        private const float DustSize = 1.2f;

        private struct Ray
        {
            public Vector2 Pos;
            public Vector2 Vel;
            public float Width, Power, Phase, BreathSpeed;
            public int Variant;
            public bool Drifts;
        }

        // Places et allees : a l'ecart de l'autel et des portes
        private static readonly Vector2[] OpenSites =
        {
            new Vector2(46.4f, 33.2f), new Vector2(58.6f, 41.0f), new Vector2(51.6f, 20.4f), new Vector2(52.4f, 53.8f)
        };

        private readonly Ray[] _rays = new Ray[AtmosphereLimits.MaxMoonRays];
        private readonly AtmosphereQuadBatch _beams = new AtmosphereQuadBatch();
        private readonly AtmosphereQuadBatch _pools = new AtmosphereQuadBatch();
        private readonly AtmosphereQuadBatch _dust = new AtmosphereQuadBatch();
        private readonly AtmosphereQuadBatch _sky = new AtmosphereQuadBatch();
        private int _count;
        private bool _enabled;
        private bool _snap;
        private float _time;
        private float _mood = 1f;
        private Color _tint = Silver;

        /// <summary>Faux si une image ou le shader manque : les anciennes taches de lune restent alors en place.</summary>
        public bool Active => _enabled && _beams.Ready;

        public void SetEnabled(bool enabled, Transform host)
        {
            _enabled = enabled;
            _snap = true;
            if (!enabled)
            {
                Hide();
                return;
            }
            if (!_beams.Create(host, "MoonBeams", "rayon_lune", AtmosphereLimits.MaxMoonRays * 2, BeamOrder, true, true)) return;
            _pools.Create(host, "MoonPools", "flaque_lune", AtmosphereLimits.MaxMoonRays, PoolOrder, true, true);
            _dust.Create(host, "MoonDust", "poussiere", AtmosphereLimits.MaxMoonRays * AtmosphereLimits.MoonDustPerRay, DustOrder, false, false);
            _sky.Create(host, "MoonSkyGlow", "halo_rond", 1, BeamOrder, true, true);
            SeedRays();
        }

        public void Tick(float dt, Vector2 camera, Vector2 viewHalf, in AtmosphereFrameState frame, float waterRain, float bloodRain,
            CampusLightLayer light)
        {
            if (!Active) return;
            if (!light.Visible)
            {
                Hide();
                return;
            }

            dt = Mathf.Clamp(dt, 0f, 0.1f);
            _time += dt;
            float step = _snap ? 1f : 1f - Mathf.Exp(-dt * 1.5f);
            _snap = false;
            _tint = Color.Lerp(_tint, TargetTint(in frame), step);
            float rain = Mathf.InverseLerp(RainFadeStart, RainFadeEnd, waterRain);
            rain = rain * rain * (3f - 2f * rain) * (1f - bloodRain);
            float mood = (1f - rain) * (frame.InquisitionRaidActive ? RaidScale : 1f) * (frame.BloodMoonActive ? BloodScale : 1f);
            _mood = Mathf.Lerp(_mood, mood, step);

            _beams.Begin();
            _pools.Begin();
            _dust.Begin();
            _sky.Begin();
            if (_mood > 0.01f)
            {
                if (_sky.Ready)
                {
                    float size = viewHalf.y * 3.4f;
                    _sky.Add(0, camera.x + viewHalf.x * 0.92f, camera.y + viewHalf.y * 1.25f, size, size, AtmosphereQuadBatch.Tint(_tint, SkyGlowStrength * _mood));
                }
                for (int i = 0; i < _count; i++) DrawRay(ref _rays[i], i, dt, camera, viewHalf, light);
            }
            _beams.End();
            _pools.End();
            _dust.End();
            _sky.End();
        }

        private void DrawRay(ref Ray r, int index, float dt, Vector2 camera, Vector2 viewHalf, CampusLightLayer light)
        {
            float edge = 1f;
            if (r.Drifts)
            {
                r.Pos += r.Vel * dt;
                float dx = Wrap(ref r.Pos.x, camera.x, Mathf.Max(DriftHalfW, viewHalf.x + 7f));
                float dy = Wrap(ref r.Pos.y, camera.y, Mathf.Max(DriftHalfH, viewHalf.y + 6f));
                // Le recyclage se fait a force nulle, et rien n'eclaire hors du campus
                edge = Mathf.Clamp01((1f - Mathf.Abs(dx)) * 5f) * Mathf.Clamp01((1f - Mathf.Abs(dy)) * 5f)
                    * Mathf.Clamp01(Mathf.Min(r.Pos.x, WorldConfig.WorldW - r.Pos.x) * 0.5f)
                    * Mathf.Clamp01(Mathf.Min(r.Pos.y, WorldConfig.WorldH - r.Pos.y) * 0.5f);
            }

            // Un rayon s'efface quand son pied quitte l'ecran : on voit toujours ou la lumiere se pose
            edge *= Mathf.Clamp01((viewHalf.x + 4f - Mathf.Abs(r.Pos.x - camera.x)) * 0.25f)
                * Mathf.Clamp01((viewHalf.y + 4f - Mathf.Abs(r.Pos.y - camera.y)) * 0.25f);
            if (edge <= 0f) return;
            Vector2 toMoon = (camera + viewHalf + new Vector2(MoonRight, MoonUp) - r.Pos).normalized;
            float cos = toMoon.y, sin = -toMoon.x;

            // Un meme nuage couvre les rayons voisins : le champ de bruit est commun a tout le campus
            float cloud = Mathf.Clamp01((Mathf.PerlinNoise(r.Pos.x * 0.035f + _time * 0.030f, r.Pos.y * 0.035f + 7.3f) - 0.28f) / 0.34f);
            cloud = cloud * cloud * (3f - 2f * cloud);
            if (!r.Drifts) cloud = Mathf.Lerp(CloudFloor, 1f, cloud);
            float breath = 0.90f + 0.10f * Mathf.Sin(_time * r.BreathSpeed + r.Phase);
            float power = r.Power * cloud * breath * edge * _mood;
            if (power <= 0.01f) return;

            // Deux dessins de stries en fondu croise : la lumiere bouge doucement a l'interieur du rayon
            float mix = 0.5f + 0.5f * Mathf.Sin(_time * 0.33f + r.Phase * 1.7f);
            float w = r.Width * 2f;
            float h = viewHalf.y * LengthInViews / BeamCellFill;
            float beam = BeamStrength * power;
            _beams.Add(r.Variant, r.Pos.x, r.Pos.y, w, h, cos, sin, 0.5f, BeamPivotY, AtmosphereQuadBatch.Tint(_tint, beam * mix), false);
            _beams.Add((r.Variant + 1) % 3, r.Pos.x, r.Pos.y, w, h, cos, sin, 0.5f, BeamPivotY, AtmosphereQuadBatch.Tint(_tint, beam * (1f - mix)), false);
            if (_pools.Ready)
                _pools.Add(0, r.Pos.x, r.Pos.y, r.Width * 1.45f, r.Width * 0.80f, 1f, 0f, 0.5f, 0.5f, AtmosphereQuadBatch.Tint(_tint, PoolStrength * power), (index & 1) == 1);
            light.AddFreeLight(r.Pos, r.Width * 0.95f, r.Width * 0.62f, _tint, GroundLight * power, 0f);
            if (_dust.Ready) DrawDust(in r, index, power, cos, sin);
        }

        // Positions calculees depuis le temps et l'indice : aucune poussiere a memoriser
        private void DrawDust(in Ray r, int index, float power, float cos, float sin)
        {
            for (int j = 0; j < AtmosphereLimits.MoonDustPerRay; j++)
            {
                float a = Frac((index * 7 + j) * 0.61803f + 0.13f);
                float b = Frac((index * 5 + j) * 0.75488f + 0.41f);
                float c = Frac((index * 3 + j) * 0.56984f + 0.77f);
                float fall = Frac(_time * Mathf.Lerp(0.030f, 0.055f, a) + b);
                float along = Mathf.Lerp(DustHeight, 0.3f, fall);
                float across = (c - 0.5f) * r.Width * 0.62f + Mathf.Sin(_time * 0.55f + a * 6.3f) * 0.22f;
                float twinkle = Frac(_time * Mathf.Lerp(0.30f, 0.62f, c) + a);
                if (twinkle >= 0.72f) continue;
                float alpha = DustStrength * Mathf.Sin(fall * Mathf.PI) * Mathf.Clamp01(power * 1.5f);
                _dust.Add((int)(twinkle / 0.72f * 6f), r.Pos.x + across * cos - along * sin, r.Pos.y + across * sin + along * cos,
                    DustSize, DustSize, AtmosphereQuadBatch.Tint(Color.Lerp(Color.white, _tint, 0.45f), alpha));
            }
        }

        // =====================================================================
        // EMPLACEMENTS
        // =====================================================================
        private void SeedRays()
        {
            _count = 0;
            int fixedMax = AtmosphereLimits.MaxMoonRays - AtmosphereLimits.DriftingMoonRays;
            MapVariantDefinition map = ClassicMapVariantV2.Get();
            for (int i = 0; i < map.Props.Length; i++)
            {
                string asset = EnvArtV2.AssetForProp(map.Props[i].Kind);
                if (asset == "statue_ange" || asset == "fontaine") AddFixed(map.Props[i].Pos + new Vector2(0f, -0.25f), fixedMax, 4f);
            }
            for (int i = 0; i < OpenSites.Length; i++) AddFixed(OpenSites[i], fixedMax, 4f);

            for (int k = 0; k < AtmosphereLimits.DriftingMoonRays && _count < _rays.Length; k++)
            {
                float u = Frac(k * 0.618034f + 0.21f);
                float v = Frac(k * 0.754877f + 0.62f);
                Ray r = MakeRay(WorldConfig.PlayerStartPos + new Vector2((u - 0.5f) * 2f * DriftHalfW, (v - 0.5f) * 2f * DriftHalfH), _count);
                r.Drifts = true;
                r.Power *= 0.90f;
                r.Vel = new Vector2(-Mathf.Lerp(0.22f, 0.42f, u), -Mathf.Lerp(0.05f, 0.14f, v));
                _rays[_count++] = r;
            }
        }

        private void AddFixed(Vector2 pos, int max, float spacing)
        {
            if (_count >= max) return;
            for (int i = 0; i < _count; i++)
                if ((_rays[i].Pos - pos).sqrMagnitude < spacing * spacing) return;
            _rays[_count] = MakeRay(pos, _count);
            _count++;
        }

        private static Ray MakeRay(Vector2 pos, int index)
        {
            float g = Frac(index * 0.618034f);
            float k = Frac(index * 0.381966f + 0.3f);
            return new Ray
            {
                Pos = pos,
                Width = Mathf.Lerp(MinWidth, MaxWidth, g),
                Power = Mathf.Lerp(0.72f, 1f, k),
                Phase = g * Mathf.PI * 2f,
                BreathSpeed = Mathf.Lerp(0.35f, 0.70f, k),
                Variant = index % 3
            };
        }

        /// <summary>Ramene la valeur dans la fenetre centree sur la camera ; renvoie l'ecart de -1 a 1.</summary>
        private static float Wrap(ref float value, float center, float half)
        {
            float d = value - center;
            if (d > half || d < -half)
            {
                d -= Mathf.Floor((d + half) / (half * 2f)) * half * 2f;
                value = center + d;
            }
            return d / half;
        }

        private static Color TargetTint(in AtmosphereFrameState frame)
        {
            Color c = Color.Lerp(Silver, Lavender, frame.EternalNightActive ? 0.75f : frame.NightPhase * 0.18f);
            float morgana = frame.MorganaDuelActive ? 1f : frame.MorganaProximity01 * 0.7f;
            c = Color.Lerp(c, Violet, morgana);
            return frame.BloodMoonActive ? Color.Lerp(c, Crimson, frame.MorganaDuelActive ? 0.55f : 1f) : c;
        }

        private static float Frac(float v) => v - Mathf.Floor(v);

        private void Hide()
        {
            _beams.Hide();
            _pools.Hide();
            _dust.Hide();
            _sky.Hide();
        }

        public void Dispose()
        {
            _enabled = false;
            _beams.Dispose();
            _pools.Dispose();
            _dust.Dispose();
            _sky.Dispose();
        }
    }
}
