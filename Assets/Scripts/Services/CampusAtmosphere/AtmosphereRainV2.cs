using UnityEngine;
using URandom = UnityEngine.Random;

namespace CrimsonCampus
{
    /// <summary>
    /// Pluie de la map v2, eau et sang : beaucoup de traits fins et inclines sur trois profondeurs, impacts en couronne,
    /// ondes dans les flaques et petites taches de sang qui s'effacent. La meteo (densite, vent, melange) reste
    /// decidee par AtmosphereWeatherService ; ici on ne fait que la dessiner, un mesh par image.
    /// </summary>
    internal sealed class AtmosphereRainV2
    {
        // ---- Reglages d'image -------------------------------------------------------------------------
        /// <summary>Nombre de gouttes en l'air pour une densite de 1 et des effets normaux.</summary>
        private const float WaterDrops = 430f, BloodDrops = 400f;
        /// <summary>Transparence des gouttes lointaines, moyennes et proches : les proches ne cachent jamais un ennemi.</summary>
        private const float FarAlpha = 0.68f, MidAlpha = 0.95f, NearAlpha = 0.50f;
        private const float WaterSplashAlpha = 0.56f, BloodSplashAlpha = 0.95f;
        private const float StainAlpha = 0.74f;
        private const float StainChance = 0.09f, ShowerStainChance = 0.45f;
        private const float StainMinLife = 4f, StainMaxLife = 7f;
        private const float SplashFrameTime = 0.055f;

        /// <summary>Sous la couche de lumiere (4250) : les gouttes s'allument en passant pres des lampes.</summary>
        private const int DropOrder = 4245;
        private const int StainOrder = -9982, RippleOrder = -9982, SplashOrder = -9979;
        private const float Cell = 60f / EnvArtV2.Ppu;
        private const float RippleCell = 112f / EnvArtV2.Ppu;
        private const float DropPivotY = 5f / 60f, SplashPivotY = 22f / 60f;
        private const int SplashFrames = 6;

        private static readonly Color WaterSplashTint = new Color(0.86f, 0.94f, 1.00f, 1f);
        private static readonly Color StainTint = new Color(0.82f, 0.76f, 0.80f, 1f);

        private struct Drop
        {
            public Vector2 Impact;
            public float Height, Speed, Gravity, Slope, Cos, Sin, Scale, Alpha, Age;
            public int Layer; // 0 lointaine, 1 moyenne, 2 proche
            public bool Active, Blood, OneShot;
        }

        private struct Splash
        {
            public Vector2 Pos;
            public float Age, Scale;
            public bool Active, Blood, Flip;
        }

        private struct Stain
        {
            public Vector2 Pos;
            public float Age, Life, Scale;
            public int Frame;
            public bool Active, Flip;
        }

        private struct Ripple
        {
            public Vector2 Pos;
            public float Age, Life, Scale;
            public bool Active;
        }

        private readonly Drop[] _drops = new Drop[AtmosphereLimits.MaxRainDropsV2];
        private readonly Splash[] _splashes = new Splash[AtmosphereLimits.MaxSplashesV2];
        private readonly Stain[] _stains = new Stain[AtmosphereLimits.MaxBloodStains];
        private readonly Ripple[] _ripples = new Ripple[AtmosphereLimits.MaxRipplesV2];
        private readonly AtmosphereQuadBatch _water = new AtmosphereQuadBatch();
        private readonly AtmosphereQuadBatch _blood = new AtmosphereQuadBatch();
        private readonly AtmosphereQuadBatch _waterSplash = new AtmosphereQuadBatch();
        private readonly AtmosphereQuadBatch _bloodSplash = new AtmosphereQuadBatch();
        private readonly AtmosphereQuadBatch _stainBatch = new AtmosphereQuadBatch();
        private readonly AtmosphereQuadBatch _rippleBatch = new AtmosphereQuadBatch();
        private readonly AtmosphereWeatherService _weather;
        private int _splashCursor, _stainCursor, _rippleCursor;
        private bool _enabled;

        public AtmosphereRainV2(AtmosphereWeatherService weather)
        {
            _weather = weather;
        }

        /// <summary>Faux si une planche de gouttes ou le shader manque : l'ancienne pluie continue alors.</summary>
        public bool Active => _enabled && _water.Ready && _blood.Ready;

        public void SetEnabled(bool enabled, Transform host)
        {
            _enabled = enabled;
            Clear();
            if (!enabled) return;
            _water.Create(host, "RainWater", "goutte_pluie", _drops.Length, DropOrder, false, false);
            _blood.Create(host, "RainBlood", "goutte_pluie_sang", _drops.Length, DropOrder, false, false);
            _waterSplash.Create(host, "RainWaterSplash", "eclaboussure", _splashes.Length, SplashOrder, false, false);
            _bloodSplash.Create(host, "RainBloodSplash", "eclaboussure_sang", _splashes.Length, SplashOrder, false, false);
            _stainBatch.Create(host, "RainBloodStains", "tache_sang", _stains.Length, StainOrder, false, false);
            _rippleBatch.Create(host, "RainRipples", "onde_flaque", _ripples.Length, RippleOrder, false, true);
        }

        public void Clear()
        {
            for (int i = 0; i < _drops.Length; i++) _drops[i].Active = false;
            for (int i = 0; i < _splashes.Length; i++) _splashes[i].Active = false;
            for (int i = 0; i < _stains.Length; i++) _stains[i].Active = false;
            for (int i = 0; i < _ripples.Length; i++) _ripples[i].Active = false;
            _water.Hide();
            _blood.Hide();
            _waterSplash.Hide();
            _bloodSplash.Hide();
            _stainBatch.Hide();
            _rippleBatch.Hide();
        }

        public void Tick(float dt, Vector2 camera, Vector2 viewHalf, float density, float speed, float angleDeg, bool bloodRain, Color rainTint, Color rippleTint)
        {
            if (CrimsonVfxSettings.VfxLevel <= CrimsonVfxSettings.LevelOff)
            {
                Clear();
                return;
            }
            // Vue tres large (carte entiere) : on garde l'averse autour du centre plutot que de l'etaler
            Vector2 half = new Vector2(Mathf.Min(viewHalf.x, 26f) + 2.5f, Mathf.Min(viewHalf.y, 15f) + 1.5f);
            float slope = Mathf.Tan(angleDeg * Mathf.Deg2Rad);
            UpdateDrops(dt, camera, half, density, speed, slope, bloodRain, rainTint);
            UpdateSplashes(dt);
            UpdateStains(dt);
            UpdateRipples(dt, rippleTint);
        }

        /// <summary>Averse ponctuelle des grands sacrifices, dans un disque.</summary>
        public void SpawnShower(Vector2 center, int count, float radius, float angleDeg)
        {
            float slope = angleDeg < -1f ? Mathf.Clamp(Mathf.Tan(angleDeg * Mathf.Deg2Rad), -0.32f, -0.06f) : -0.10f;
            radius = Mathf.Max(0.8f, radius);
            int slot = _drops.Length - 1;
            for (int k = 0; k < count; k++)
            {
                while (slot >= 0 && _drops[slot].Active) slot--;
                if (slot < 0) return;
                float angle = URandom.Range(0f, Mathf.PI * 2f);
                float dist = Mathf.Lerp(0.16f, 1f, Mathf.Sqrt(URandom.value)) * radius;
                ref Drop d = ref _drops[slot];
                Launch(ref d, new Vector2(center.x + Mathf.Cos(angle) * dist, center.y + Mathf.Sin(angle) * dist),
                    URandom.Range(4.5f, 10.5f), URandom.Range(15f, 19.5f), slope + URandom.Range(-0.03f, 0.03f), k % 3 == 0 ? 2 : 1, true);
                d.OneShot = true;
                d.Alpha = MidAlpha;
            }
        }

        // =====================================================================
        // GOUTTES
        // =====================================================================
        private void UpdateDrops(float dt, Vector2 camera, Vector2 half, float density, float speed, float slope, bool bloodRain, Color rainTint)
        {
            int desired = density <= 0.005f ? 0
                : Mathf.Clamp(Mathf.RoundToInt((bloodRain ? BloodDrops : WaterDrops) * density * CrimsonVfxSettings.ParticleScale), 0, _drops.Length - 40);
            float baseSpeed = bloodRain ? Mathf.Max(16f, speed * 1.10f) : Mathf.Max(15f, speed * 1.15f);
            Color bloodTint = Color.white;

            _water.Begin();
            _blood.Begin();
            for (int i = 0; i < _drops.Length; i++)
            {
                ref Drop d = ref _drops[i];
                bool wanted = i < desired;
                if (!d.Active)
                {
                    if (!wanted) continue;
                    LaunchAmbient(ref d, i, camera, half, baseSpeed, slope, bloodRain, true);
                }
                else
                {
                    d.Speed += d.Gravity * dt;
                    d.Height -= d.Speed * dt;
                    d.Age += dt;
                    bool lost = !d.OneShot && (Mathf.Abs(d.Impact.x - camera.x) > half.x + 5f || Mathf.Abs(d.Impact.y - camera.y) > half.y + 5f);
                    if (d.Height <= 0f || lost)
                    {
                        if (!lost && d.Layer < 2) Land(in d);
                        d.Active = false;
                        if (!wanted || d.OneShot) continue;
                        LaunchAmbient(ref d, i, camera, half, baseSpeed, slope, bloodRain, lost);
                    }
                }

                float alpha = d.Alpha * Mathf.Clamp01(d.Age * 14f + 0.15f);
                float stretch = Mathf.Clamp(0.72f + d.Speed * 0.018f, 0.9f, 1.3f);
                (d.Blood ? _blood : _water).Add(d.Layer, d.Impact.x - d.Height * d.Slope, d.Impact.y + d.Height, Cell * d.Scale, Cell * d.Scale * stretch,
                    d.Cos, d.Sin, 0.5f, DropPivotY, AtmosphereQuadBatch.Tint(d.Blood ? bloodTint : rainTint, alpha), false);
            }
            _water.End();
            _blood.End();
        }

        private static void LaunchAmbient(ref Drop d, int index, Vector2 camera, Vector2 half, float baseSpeed, float slope, bool blood, bool midAir)
        {
            // Sur 10 gouttes : 5 lointaines, 4 moyennes, 1 proche
            int k = index % 10;
            int layer = k < 5 ? 0 : (k < 9 ? 1 : 2);
            float pace = layer == 0 ? 0.80f : (layer == 1 ? 1f : 1.30f);
            Vector2 impact = new Vector2(camera.x + URandom.Range(-half.x, half.x), camera.y + URandom.Range(-half.y - (layer == 2 ? 3f : 0f), half.y));
            Launch(ref d, impact, midAir ? URandom.Range(0.5f, 11f) : URandom.Range(7f, 11f), baseSpeed * pace * URandom.Range(0.88f, 1.14f),
                slope + URandom.Range(-0.02f, 0.02f), layer, blood);
        }

        private static void Launch(ref Drop d, Vector2 impact, float height, float speed, float slope, int layer, bool blood)
        {
            float length = Mathf.Sqrt(1f + slope * slope);
            d.Impact = impact;
            d.Height = height;
            d.Speed = speed;
            d.Gravity = URandom.Range(7f, 12f);
            d.Slope = slope;
            d.Cos = 1f / length;
            d.Sin = slope / length;
            d.Layer = layer;
            d.Scale = (layer == 2 ? 1.20f : 1f) * URandom.Range(0.90f, 1.08f);
            d.Alpha = (layer == 0 ? FarAlpha : (layer == 1 ? MidAlpha : NearAlpha)) * URandom.Range(0.80f, 1f);
            d.Age = 0f;
            d.Blood = blood;
            d.OneShot = false;
            d.Active = true;
        }

        private void Land(in Drop d)
        {
            if (_weather.TryFindContainingPuddle(d.Impact, out bool large))
            {
                SpawnRipple(d.Impact, large);
                return;
            }
            if (TryFreeSlot(_splashes.Length, ref _splashCursor, out int slot, true))
            {
                _splashes[slot] = new Splash
                {
                    Pos = d.Impact,
                    Scale = (d.Layer == 0 ? 0.62f : 0.88f) * URandom.Range(0.88f, 1.12f),
                    Blood = d.Blood,
                    Flip = URandom.value < 0.5f,
                    Active = true
                };
            }
            if (d.Blood && URandom.value < (d.OneShot ? ShowerStainChance : StainChance) && TryFreeSlot(_stains.Length, ref _stainCursor, out slot, false))
            {
                _stains[slot] = new Stain
                {
                    Pos = d.Impact,
                    Life = URandom.Range(StainMinLife, StainMaxLife),
                    Scale = URandom.Range(0.62f, 0.95f),
                    Frame = URandom.Range(0, 4),
                    Flip = URandom.value < 0.5f,
                    Active = true
                };
            }
        }

        /// <summary>Essaie quelques places a la suite. Tout est pris : la goutte tombe sans trace, rien ne saute a l'ecran.</summary>
        private bool TryFreeSlot(int length, ref int cursor, out int slot, bool splash)
        {
            for (int k = 0; k < 6; k++)
            {
                cursor = (cursor + 1) % length;
                if (splash ? _splashes[cursor].Active : _stains[cursor].Active) continue;
                slot = cursor;
                return true;
            }
            slot = -1;
            return false;
        }

        // =====================================================================
        // IMPACTS, TACHES, ONDES
        // =====================================================================
        private void UpdateSplashes(float dt)
        {
            _waterSplash.Begin();
            _bloodSplash.Begin();
            Color32 water = AtmosphereQuadBatch.Tint(WaterSplashTint, WaterSplashAlpha);
            Color32 blood = AtmosphereQuadBatch.Tint(Color.white, BloodSplashAlpha);
            for (int i = 0; i < _splashes.Length; i++)
            {
                ref Splash s = ref _splashes[i];
                if (!s.Active) continue;
                int frame = (int)(s.Age / SplashFrameTime);
                s.Age += dt;
                if (frame >= SplashFrames)
                {
                    s.Active = false;
                    continue;
                }
                float size = Cell * s.Scale;
                (s.Blood ? _bloodSplash : _waterSplash).Add(frame, s.Pos.x, s.Pos.y, size, size, 1f, 0f, 0.5f, SplashPivotY, s.Blood ? blood : water, s.Flip);
            }
            _waterSplash.End();
            _bloodSplash.End();
        }

        private void UpdateStains(float dt)
        {
            _stainBatch.Begin();
            for (int i = 0; i < _stains.Length; i++)
            {
                ref Stain s = ref _stains[i];
                if (!s.Active) continue;
                s.Age += dt;
                if (s.Age >= s.Life)
                {
                    s.Active = false;
                    continue;
                }
                float grow = Mathf.Clamp01(s.Age / 0.14f);
                float fade = Mathf.Clamp01((s.Life - s.Age) / (s.Life * 0.45f));
                float size = Cell * s.Scale * Mathf.Lerp(0.55f, 1f, grow);
                _stainBatch.Add(s.Frame, s.Pos.x, s.Pos.y, size, size, 1f, 0f, 0.5f, 0.5f,
                    AtmosphereQuadBatch.Tint(StainTint, StainAlpha * grow * fade * fade * (3f - 2f * fade)), s.Flip);
            }
            _stainBatch.End();
        }

        public void SpawnRipple(Vector2 pos, bool large)
        {
            // Au plus fort de l'averse, la plus ancienne onde laisse sa place
            _rippleCursor = (_rippleCursor + 1) % _ripples.Length;
            _ripples[_rippleCursor] = new Ripple
            {
                Pos = pos,
                Life = URandom.Range(0.50f, 0.72f),
                Scale = large ? URandom.Range(0.42f, 0.56f) : URandom.Range(0.30f, 0.42f),
                Active = true
            };
        }

        private void UpdateRipples(float dt, Color tint)
        {
            _rippleBatch.Begin();
            for (int i = 0; i < _ripples.Length; i++)
            {
                ref Ripple r = ref _ripples[i];
                if (!r.Active) continue;
                r.Age += dt;
                float t = r.Age / r.Life;
                if (t >= 1f)
                {
                    r.Active = false;
                    continue;
                }
                float size = RippleCell * r.Scale;
                _rippleBatch.Add((int)(t * 6f), r.Pos.x, r.Pos.y, size, size, AtmosphereQuadBatch.Tint(tint, tint.a * (1f - t * t * 0.6f)));
            }
            _rippleBatch.End();
        }

        public void Dispose()
        {
            _enabled = false;
            _water.Dispose();
            _blood.Dispose();
            _waterSplash.Dispose();
            _bloodSplash.Dispose();
            _stainBatch.Dispose();
            _rippleBatch.Dispose();
        }
    }
}
