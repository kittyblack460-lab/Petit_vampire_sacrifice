using System.Collections.Generic;
using UnityEngine;
using URandom = UnityEngine.Random;

namespace CrimsonCampus
{
    /// <summary>
    /// Lune de Sang : nuees de chauves-souris (image Blender chauve_souris) avec leur ombre au sol, et reflets de la lune
    /// dans les flaques, fontaines et etangs. La nuee s'ouvre autour du vampire et des monstres : rien n'est cache.
    /// </summary>
    internal sealed partial class AtmosphereNightStage
    {
        private const int MaxBats = 96;
        private const int BatOrder = 4245;       // juste sous la couche de lumiere
        private const int WaterOrder = -9973;
        private const int BatShadowOrder = -9972; // sous les zones de danger
        private const float BatCell = 60f / 37.5f;
        private const float WavePause = 3.9f;
        private const float PlayerClear = 2.5f;
        private const float EnemyClear = 2.3f;
        private const int MaxClear = 16;
        private static readonly Vector2 ShadowOffset = new Vector2(-1.5f, -2.3f); // la lune est en haut a droite
        private static readonly Color BatTint = new Color(1f, 0.92f, 0.94f, 1f);

        // Sens des vagues ; la premiere jaillit du cote de la lune
        private static readonly Vector2[] WaveDirs =
        {
            new Vector2(-0.88f, -0.47f), new Vector2(-0.97f, 0.24f), new Vector2(0.90f, -0.44f), new Vector2(-0.80f, -0.60f)
        };

        private struct Bat
        {
            public Vector2 Pos, Vel;
            public float Wobble, WobbleSpeed, Phase, Flap, Scale, Life;
        }

        private struct Water
        {
            public SpriteRenderer Sr;
            public Vector2 Pos;
            public float Phase;
            public Sprite[] Frames;
        }

        private readonly Bat[] _flock = new Bat[MaxBats];
        private readonly AtmosphereQuadBatch _bats = new AtmosphereQuadBatch();
        private readonly AtmosphereQuadBatch _batShadows = new AtmosphereQuadBatch();
        private readonly List<Water> _waters = new List<Water>(32);
        private readonly Vector3[] _clear = new Vector3[MaxClear]; // x, y, rayon a laisser libre
        private int _clearCount;
        private int _batCount;
        private bool _batsTried;
        private float _waveTimer;
        private int _waveIndex;
        private bool _farewell;

        // =====================================================================
        // PLACE LAISSEE LIBRE
        // =====================================================================
        public void BeginClear(Vector2 player)
        {
            _clear[0] = new Vector3(player.x, player.y + 0.6f, PlayerClear);
            _clearCount = 1;
        }

        public void AddClear(Vector2 feet)
        {
            if (_clearCount < MaxClear) _clear[_clearCount++] = new Vector3(feet.x, feet.y + 0.6f, EnemyClear);
        }

        // =====================================================================
        // NUEES
        // =====================================================================
        private void TickBats(float dt, Vector2 camera, Vector2 viewHalf, bool allowed)
        {
            if (!allowed)
            {
                _batCount = 0;
                _bats.Hide();
                _batShadows.Hide();
                return;
            }

            if (_moonTime >= 0f && _presence > 0f || _hush > 0f)
            {
                _waveTimer -= dt;
                bool leaving = _timeLeft >= 0f && _timeLeft < 2.1f && _moonTime > 3f;
                if (leaving && !_farewell)
                {
                    // Le depart : toute la nuee repart vers la lune qui se couche
                    _farewell = true;
                    LaunchWave(camera, viewHalf, new Vector2(-0.84f, 0.54f), 44);
                }
                else if (!leaving && _waveTimer <= 0f)
                {
                    LaunchWave(camera, viewHalf, WaveDirs[_waveIndex % WaveDirs.Length], _waveIndex == 0 ? 72 : 26);
                    _waveIndex++;
                    _waveTimer = _waveIndex == 1 ? WavePause + 1.2f : WavePause;
                }
            }
            if (_batCount == 0)
            {
                _bats.Hide();
                _batShadows.Hide();
                return;
            }

            _bats.Begin();
            _batShadows.Begin();
            for (int i = _batCount - 1; i >= 0; i--)
            {
                ref Bat b = ref _flock[i];
                b.Life -= dt;
                if (b.Life <= 0f)
                {
                    _flock[i] = _flock[--_batCount];
                    continue;
                }
                b.Pos += b.Vel * dt;
                b.Phase += b.WobbleSpeed * dt;
                b.Flap += dt;
                Vector2 side = new Vector2(-b.Vel.y, b.Vel.x).normalized;
                Vector2 p = MakeRoom(b.Pos + side * (Mathf.Sin(b.Phase) * b.Wobble));
                if (Mathf.Abs(p.x - camera.x) > viewHalf.x + 4f || Mathf.Abs(p.y - camera.y) > viewHalf.y + 4f) continue;

                int frame = (int)Mathf.Repeat(b.Flap * 15f + b.Phase, 8f);
                float tilt = Mathf.Cos(b.Phase) * 0.22f;
                float cos = 1f - tilt * tilt * 0.5f;
                float size = BatCell * b.Scale;
                _batShadows.Add(frame, p.x + ShadowOffset.x, p.y + ShadowOffset.y, size * 0.95f, size * 0.62f, AtmosphereQuadBatch.Tint(Color.black, 0.5f));
                _bats.Add(frame, p.x, p.y, size, size, cos, tilt, 0.5f, 0.5f, AtmosphereQuadBatch.Tint(BatTint, 1f), b.Vel.x < 0f);
            }
            _bats.End();
            _batShadows.End();
        }

        /// <summary>Chaque point a proteger repousse la nuee en douceur : elle le contourne au lieu de le couvrir.</summary>
        private Vector2 MakeRoom(Vector2 p)
        {
            for (int i = 0; i < _clearCount; i++)
            {
                Vector3 c = _clear[i];
                float dx = p.x - c.x, dy = p.y - c.y;
                float d2 = dx * dx + dy * dy;
                if (d2 > c.z * c.z * 9f) continue;
                float d = Mathf.Sqrt(d2) + 0.001f;
                float fade = 1f - d / (c.z * 3f);
                float k = Mathf.Lerp(d, Mathf.Sqrt(d2 + c.z * c.z), Mathf.Clamp01(fade * 2f)) / d;
                p.x = c.x + dx * k;
                p.y = c.y + dy * k;
            }
            return p;
        }

        private void LaunchWave(Vector2 camera, Vector2 viewHalf, Vector2 dir, int count)
        {
            if (!_batsTried)
            {
                _batsTried = true;
                _bats.Create(_host, "BloodMoonBats", "chauve_souris", MaxBats, BatOrder, false, false);
                _batShadows.Create(_host, "BloodMoonBatShadows", "chauve_souris", MaxBats, BatShadowOrder, false, false);
            }
            if (!_bats.Ready || !_batShadows.Ready) return;

            dir.Normalize();
            Vector2 side = new Vector2(-dir.y, dir.x);
            float reach = Mathf.Abs(dir.x) * viewHalf.x + Mathf.Abs(dir.y) * viewHalf.y + 2f;
            float spread = count > 40 ? viewHalf.y * 0.85f : viewHalf.y * 0.42f;
            float length = count > 40 ? 15f : 7f;
            Vector2 aim = camera + side * (count > 40 ? 0f : URandom.Range(-0.35f, 0.35f) * viewHalf.y);
            for (int i = 0; i < count && _batCount < MaxBats; i++)
            {
                // Tete serree, queue qui s'effiloche
                float back = Mathf.Pow(URandom.value, 1.5f);
                float across = (URandom.value + URandom.value + URandom.value - 1.5f) * 1.33f * spread * Mathf.Lerp(0.55f, 1.1f, back);
                float speed = URandom.Range(15.5f, 18.5f);
                float start = -reach - back * length;
                _flock[_batCount++] = new Bat
                {
                    Pos = aim + dir * start + side * across,
                    Vel = dir * speed + side * (across * -0.10f),
                    Wobble = URandom.Range(0.25f, 0.8f),
                    WobbleSpeed = URandom.Range(3.5f, 7f),
                    Phase = URandom.Range(0f, 6.28f),
                    Flap = URandom.value,
                    Scale = URandom.Range(0.88f, 1.35f),
                    Life = (reach * 2f + back * length + 3f) / speed
                };
            }
        }

        // =====================================================================
        // REFLETS DANS L'EAU
        // =====================================================================
        public void RegisterWater(in PuddleAnchor anchor, Transform host)
        {
            _host = host;
            if (_waters.Count >= 32) return;
            bool pond = anchor.IsLargeWater && anchor.RadiusX > 1.6f;
            _waters.Add(new Water
            {
                // Fontaine : l'eau visible est dans le bassin, au-dessus du pied
                Pos = anchor.Pos + (pond ? new Vector2(0.5f, 0.1f) : anchor.IsLargeWater ? new Vector2(0.42f, 0.86f) : new Vector2(0.05f, 0.02f)),
                Phase = _waters.Count * 1.7f,
                Frames = EnvArtV2.GetFrames(pond ? "lune_sang_reflet" : "lune_sang_flaque"),
                Sr = CreateWaterRenderer(anchor, pond)
            });
        }

        private SpriteRenderer CreateWaterRenderer(in PuddleAnchor anchor, bool pond)
        {
            if (_host == null) return null;
            GameObject go = new GameObject("BloodMoonWater");
            go.transform.SetParent(_host, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            bool fountain = anchor.IsLargeWater && !pond;
            sr.sortingOrder = fountain ? Mathf.RoundToInt(-anchor.Pos.y * 100f) + 1 : WaterOrder;
            if (fountain) go.transform.localScale = new Vector3(1f, 0.72f, 1f);
            sr.enabled = false;
            return sr;
        }

        /// <summary>La carte se reconstruit : ses points d'eau vont etre declares a nouveau.</summary>
        public void PrepareWorldRebuild()
        {
            for (int i = 0; i < _waters.Count; i++)
                if (_waters[i].Sr != null) Object.Destroy(_waters[i].Sr.gameObject);
            _waters.Clear();
            _batCount = 0;
            _clearCount = 0;
        }

        private void TickWater(Vector2 camera, Vector2 viewHalf)
        {
            for (int i = 0; i < _waters.Count; i++)
            {
                Water w = _waters[i];
                if (w.Sr == null || w.Frames == null) continue;
                bool show = _presence > 0.01f && Mathf.Abs(w.Pos.x - camera.x) < viewHalf.x + 2f && Mathf.Abs(w.Pos.y - camera.y) < viewHalf.y + 2f;
                if (w.Sr.enabled != show) w.Sr.enabled = show;
                if (!show) continue;
                w.Sr.sprite = w.Frames[(int)Mathf.Repeat(_time * 7f + w.Phase, w.Frames.Length)];
                w.Sr.transform.position = new Vector3(w.Pos.x + _moonAt.x * 0.25f, w.Pos.y, 0f);
                w.Sr.color = new Color(1f, 1f, 1f, _presence);
            }
        }
    }
}
