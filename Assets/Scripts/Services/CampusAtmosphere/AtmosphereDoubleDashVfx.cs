using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Second Dash : double ruban amethyste redessine a chaque image en vrais pixels (37,5 px/unite), images fantomes
    /// espacees regulierement, croissant de lune au depart et petite nuee qui accompagne puis se disperse.
    /// Se met a jour seul (vit donc aussi pendant les menus au ralenti) et se desactive des que tout est eteint.
    /// </summary>
    internal sealed class AtmosphereDoubleDashVfx : MonoBehaviour
    {
        private const float Ppu = VfxDoubleDashSprites.Ppu;
        private const int Size = 320;
        private const int MaxSamples = 96;
        private const int MaxBats = 6;
        private const float TrailLife = 0.36f;
        private const float ScatterLife = 0.44f;
        private const float GhostLife = 0.34f;
        private const float CrescentLife = 0.24f;
        private const float SparkLife = 0.30f;
        private const float ReadyLife = 0.55f;
        private const float TeleportDist = 2.5f;

        // Lisere, coeur, dessous : quatre ages, du plus frais au plus vieux
        private static readonly Color32[] GothicMainRamp =
        {
            new Color32(243, 234, 255, 255), new Color32(184, 132, 255, 255), new Color32(124, 58, 237, 255),
            new Color32(201, 167, 255, 255), new Color32(139, 79, 240, 255), new Color32(90, 38, 184, 255),
            new Color32(158, 112, 242, 255), new Color32(106, 50, 207, 255), new Color32(67, 32, 138, 255),
            new Color32(112, 68, 200, 255), new Color32(78, 40, 158, 255), new Color32(56, 26, 110, 255)
        };
        private static readonly Color32[] GothicMoonRamp =
        {
            new Color32(255, 250, 255, 255), new Color32(222, 214, 255, 255), new Color32(172, 156, 246, 255), new Color32(110, 84, 200, 255)
        };
        // Style neon : tube violet a coeur presque blanc et tube cyan
        private static readonly Color32[] NeonMainRamp =
        {
            new Color32(238, 228, 255, 255), new Color32(186, 140, 255, 255), new Color32(110, 48, 230, 255),
            new Color32(172, 116, 255, 255), new Color32(139, 74, 255, 255), new Color32(78, 34, 170, 255),
            new Color32(120, 62, 235, 255), new Color32(92, 40, 200, 255), new Color32(52, 24, 112, 255),
            new Color32(78, 36, 170, 255), new Color32(58, 28, 128, 255), new Color32(40, 18, 88, 255)
        };
        private static readonly Color32[] NeonMoonRamp =
        {
            new Color32(176, 246, 255, 255), new Color32(54, 211, 240, 255), new Color32(30, 138, 188, 255), new Color32(23, 89, 127, 255)
        };

        // Formation : ecart lateral (unites), retard sur le joueur (s), angle de dispersion (degres)
        private static readonly Vector3[] Formation =
        {
            new Vector3(0.62f, 0.050f, 62f), new Vector3(-0.58f, 0.075f, -58f), new Vector3(1.02f, 0.115f, 118f),
            new Vector3(-0.96f, 0.140f, -112f), new Vector3(0.18f, 0.175f, 172f), new Vector3(-1.32f, 0.200f, -150f)
        };

        private struct Sample { public Vector2 Pos; public float T; public float Dist; }

        private AtmosphereContext _ctx;
        private AtmosphereTransientFx _fx;
        private readonly Sample[] _samples = new Sample[MaxSamples];
        private int _count;
        private readonly SpriteRenderer[] _bats = new SpriteRenderer[MaxBats];
        private readonly Vector2[] _batPos = new Vector2[MaxBats];
        private int _batCount;
        private SpriteRenderer _readyBat;
        private float _readyT;

        private SpriteRenderer _canvas;
        private Texture2D _tex;
        private readonly Color32[] _px = new Color32[Size * Size];
        private int _ox, _oy; // coin bas gauche du canevas, en pixels du monde

        private Transform _player;
        private SpriteRenderer _playerSr;
        private Sprite _pose;
        private Vector2 _dir, _start, _end, _lastPlayer;
        private float _t, _duration, _nextGhost;
        private bool _active, _ended, _calm, _full;
        private int _order;
        private bool _neon, _readyNeon;
        private Color32[] _mainRamp = GothicMainRamp, _moonRamp = GothicMoonRamp;

        internal void Setup(AtmosphereContext ctx, AtmosphereTransientFx fx)
        {
            _ctx = ctx;
            _fx = fx;
        }

        internal void Begin(Transform player, SpriteRenderer playerSr, Vector2 dir, float duration, bool calm)
        {
            StopDash();
            _neon = DashStyle.Neon;
            _mainRamp = _neon ? NeonMainRamp : GothicMainRamp;
            _moonRamp = _neon ? NeonMoonRamp : GothicMoonRamp;
            _player = player;
            _playerSr = playerSr;
            _dir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;
            _duration = Mathf.Max(0.05f, duration);
            _calm = calm;
            _full = CrimsonVfxSettings.VfxLevel >= CrimsonVfxSettings.LevelNormal;
            _t = 0f;
            _ended = false;
            _count = 0;
            _nextGhost = GhostStep() * 0.75f;
            _lastPlayer = player.position;
            _order = playerSr.sortingOrder;
            _start = Center();
            AddSample(_start);
            _batCount = Mathf.Min(MaxBats, CrimsonVfxSettings.ScaleCount(calm ? 3 : 5, 2));
            EnsureCanvas();
            _active = true;
            enabled = true;
        }

        internal void SetPose(Sprite raw)
        {
            _pose = raw;
        }

        internal void SpawnReady(Transform player, SpriteRenderer playerSr)
        {
            _player = player;
            _playerSr = playerSr;
            _lastPlayer = player.position;
            _readyT = 0f;
            _readyNeon = DashStyle.Neon;
            if (_readyBat == null)
                _readyBat = _ctx.AcquireTransientRenderer("DoubleDashReady", VfxDoubleDashSprites.GetMiniBat(0, _readyNeon), playerSr.sortingOrder + 1);
            enabled = true;
        }

        internal void Clear()
        {
            StopDash();
            StopReady();
        }

        private void LateUpdate()
        {
            float dt = Mathf.Min(0.08f, Time.deltaTime);
            if (_player == null || _playerSr == null) { Clear(); enabled = false; return; }

            // Nouvelle run, changement de carte : le joueur saute ailleurs, rien ne doit rester derriere lui
            Vector2 now = _player.position;
            if ((now - _lastPlayer).sqrMagnitude > TeleportDist * TeleportDist) Clear();
            _lastPlayer = now;

            if (_active) TickDash(dt);
            if (_readyBat != null) TickReady(dt);
            if (!_active && _readyBat == null) enabled = false;
        }

        private void OnDestroy()
        {
            if (_tex != null) Destroy(_tex);
        }

        // Coeur de la chauve-souris : hauteur fixe, sinon le ruban sauterait avec les ailes
        private Vector2 Center()
        {
            return (Vector2)_player.position + Vector2.up * (_neon ? NeonBatDashSpriteService.BodyRise / Ppu : BatDashSpriteService.BodyHeight);
        }

        private void AddSample(Vector2 pos)
        {
            if (_count >= MaxSamples) return;
            float dist = _count > 0 ? _samples[_count - 1].Dist + Vector2.Distance(_samples[_count - 1].Pos, pos) : 0f;
            _samples[_count++] = new Sample { Pos = pos, T = _t, Dist = dist };
        }

        private void TickDash(float dt)
        {
            _t += dt;
            _order = _playerSr.sortingOrder; // relu a chaque image : le ruban reste derriere le vampire, meme apres l'arrivee
            if (!_ended)
            {
                Vector2 c = Center();
                AddSample(c);
                EmitGhosts();
                if (_t >= _duration)
                {
                    _ended = true;
                    _end = c;
                }
            }

            TickBats(dt);
            Paint();
            if (_t > _duration + Mathf.Max(TrailLife, ScatterLife) + 0.02f) StopDash();
        }

        private void EmitGhosts()
        {
            float dist = _samples[_count - 1].Dist;
            // Aucune image fantome juste avant l'arrivee : elle cacherait le vampire
            if (_pose == null || dist < _nextGhost || _t > _duration * 0.8f) return;
            _nextGhost = dist + GhostStep() * (_full ? 1f : 1.6f);
            _fx.SpawnAfterimage(VfxDoubleDashSprites.GetGhost(_pose, _neon), _player.position, _playerSr.flipX,
                Color.white, GhostLife, _order - 2, _player.localScale, _player.localEulerAngles.z,
                new Color(0.78f, 0.66f, 1f, 1f));
        }

        // Une silhouette entiere d'ecart dans le sens du vol, pour que les fantomes ne se chevauchent pas
        private float GhostStep()
        {
            if (_pose == null) return 1.5f;
            Vector3 size = _pose.bounds.size;
            return Mathf.Clamp(Mathf.Abs(_dir.x) * size.x * 0.96f + Mathf.Abs(_dir.y) * size.y * 0.85f, 0.8f, _neon ? 2f : 2.6f);
        }

        // ------------------------------------------------------------------ nuee

        private Vector2 PathAt(float t)
        {
            if (t <= 0f || _count < 2) return _samples[0].Pos;
            for (int i = _count - 1; i > 0; i--)
            {
                if (_samples[i - 1].T > t) continue;
                float span = Mathf.Max(0.0001f, _samples[i].T - _samples[i - 1].T);
                return Vector2.Lerp(_samples[i - 1].Pos, _samples[i].Pos, (t - _samples[i - 1].T) / span);
            }
            return _samples[0].Pos;
        }

        private void TickBats(float dt)
        {
            Vector2 side = new Vector2(-_dir.y, _dir.x);
            if (side.y < 0f) side = -side; // ecarts positifs toujours vers le haut de l'ecran
            for (int i = 0; i < _batCount; i++)
            {
                Vector3 f = Formation[i];
                float local = _t - f.y;
                if (local < 0f) continue;

                float after = _t - _duration;
                if (after > ScatterLife)
                {
                    ReleaseBat(i);
                    continue;
                }
                if (_bats[i] == null)
                    _bats[i] = _ctx.AcquireTransientRenderer("DoubleDashBat", VfxDoubleDashSprites.GetMiniBat(i, _neon), _order + 1);

                Vector2 vel;
                if (after < 0f)
                {
                    float open = 1f - Mathf.Pow(1f - Mathf.Clamp01(local / 0.16f), 2f);
                    float sway = Mathf.Sin(local * 17f + i * 1.9f) * 0.07f;
                    Vector2 p = PathAt(local) + side * (f.x * open + sway);
                    vel = _dir;
                    _batPos[i] = p;
                }
                else
                {
                    // Dispersion en eventail : chacune a son propre angle, donc jamais empilees
                    float slow = Mathf.Exp(-3.2f * after);
                    float ang = f.z * Mathf.Deg2Rad * (side.x * _dir.y - side.y * _dir.x > 0f ? -1f : 1f);
                    Vector2 fan = new Vector2(_dir.x * Mathf.Cos(ang) - _dir.y * Mathf.Sin(ang), _dir.x * Mathf.Sin(ang) + _dir.y * Mathf.Cos(ang));
                    vel = fan * (4.6f * slow) + Vector2.up * (0.5f + 1.1f * after);
                    _batPos[i] += vel * dt;
                }

                SpriteRenderer sr = _bats[i];
                sr.sprite = VfxDoubleDashSprites.GetMiniBat(Mathf.FloorToInt(_t * 19f + i * 1.7f), _neon);
                sr.sortingOrder = _order + 1;
                sr.transform.position = _batPos[i];
                sr.color = new Color(1f, 1f, 1f, Fade(after / ScatterLife));
            }
        }

        // Plein longtemps, puis trois paliers francs
        private static float Fade(float k)
        {
            return k < 0.55f ? 1f : (k < 0.72f ? 0.75f : (k < 0.88f ? 0.45f : 0.2f));
        }

        private void TickReady(float dt)
        {
            _readyT += dt;
            float k = _readyT / ReadyLife;
            if (k >= 1f) { StopReady(); return; }
            float rise = 1f - (1f - k) * (1f - k);
            // Part de l'epaule et finit au-dessus de la tete, sans jamais passer devant le visage
            _readyBat.transform.position = (Vector2)_player.position + new Vector2(Mathf.Lerp(0.85f, 0.15f, k * k), 0.85f + rise * 1.15f);
            _readyBat.sprite = VfxDoubleDashSprites.GetMiniBat(Mathf.FloorToInt(_readyT * 17f), _readyNeon);
            _readyBat.sortingOrder = _playerSr.sortingOrder + 1;
            _readyBat.color = new Color(1f, 1f, 1f, k < 0.12f ? 0.6f : Fade(k));
        }

        // --------------------------------------------------------------- canevas

        private void EnsureCanvas()
        {
            if (_tex == null)
            {
                _tex = PixelDraw.CreateBlank(Size, Size);
                _tex.name = "DoubleDashCanvas";
            }
            if (_canvas == null)
            {
                GameObject go = new GameObject("DoubleDashCanvas");
                go.transform.SetParent(transform, false);
                _canvas = go.AddComponent<SpriteRenderer>();
                _canvas.sprite = Sprite.Create(_tex, new Rect(0, 0, Size, Size), Vector2.zero, Ppu, 0, SpriteMeshType.FullRect);
            }
            _canvas.enabled = false;
        }

        private void Paint()
        {
            // Le canevas se recentre sur la partie encore visible, cale sur la grille de pixels
            Vector2 min = _samples[_count - 1].Pos, max = min;
            for (int i = _count - 1; i >= 0; i--)
            {
                if (_t - _samples[i].T > TrailLife) break;
                min = Vector2.Min(min, _samples[i].Pos);
                max = Vector2.Max(max, _samples[i].Pos);
            }
            _ox = Mathf.RoundToInt((min.x + max.x) * 0.5f * Ppu) - Size / 2;
            _oy = Mathf.RoundToInt((min.y + max.y) * 0.5f * Ppu) - Size / 2;

            System.Array.Clear(_px, 0, _px.Length);
            if (!_calm)
            {
                PaintCrescent();
                PaintSparks(_start, _t, -_dir, 0.7f);
                if (_ended) PaintSparks(_end, _t - _duration, _dir, 1.1f);
            }
            PaintRibbon(false);
            if (_full) PaintRibbon(true);

            _tex.SetPixels32(_px);
            _tex.Apply(false);
            _canvas.transform.position = new Vector3(_ox / Ppu, _oy / Ppu, 0f);
            _canvas.sortingOrder = _order - 3;
            _canvas.enabled = true;
        }

        private void PaintRibbon(bool moon)
        {
            for (int i = 1; i < _count; i++)
            {
                Sample a = _samples[i - 1], b = _samples[i];
                if (_t - b.T > TrailLife) continue;
                Vector2 seg = b.Pos - a.Pos;
                float len = seg.magnitude * Ppu;
                if (len < 0.05f) continue;
                Vector2 dir = seg / seg.magnitude;
                Vector2 n = new Vector2(-dir.y, dir.x);
                if (n.y < 0f) n = -n; // le lisere clair reste du cote de la lune
                int steps = Mathf.CeilToInt(len * 2f);
                for (int s = 0; s < steps; s++)
                {
                    float k = s / (float)steps;
                    float u = (_t - Mathf.Lerp(a.T, b.T, k)) / TrailLife;
                    if (u < 0f || u >= 1f) continue;
                    float d = Mathf.Lerp(a.Dist, b.Dist, k) * Ppu;
                    // La pointe de depart s'effile aussi : jamais de bout carre
                    float taper = Mathf.Pow(1f - u, 0.75f) * Mathf.Clamp01(d / 26f);
                    float phase = d * 0.075f;
                    float wave = Mathf.Sin(phase) * (2f + 5f * u);
                    int age = Mathf.Min(3, (int)(u * 4f));
                    Vector2 p = Vector2.Lerp(a.Pos, b.Pos, k) * Ppu + n * (moon ? -wave : wave);
                    if (moon)
                    {
                        bool front = Mathf.Cos(phase) > 0f;
                        if (taper > 0.12f) Plot(p, _moonRamp[age], !front);
                        if (taper > 0.55f) Plot(p + n, _moonRamp[Mathf.Min(3, age + 1)], !front);
                        continue;
                    }
                    float half = (_neon ? 1.9f : 3.1f) * taper;
                    for (float w = -half; w <= half; w += 0.5f)
                    {
                        float r = half > 0.8f ? w / half : 0f;
                        int band = r > 0.45f ? 0 : (r < -0.4f ? 2 : 1);
                        Plot(p + n * w, _mainRamp[age * 3 + band], false);
                    }
                }
            }
        }

        // Croissant ouvert vers l'avant : il pousse le joueur, puis s'affine
        private void PaintCrescent()
        {
            float k = _t / CrescentLife;
            if (k >= 1f) return;
            float ease = 1f - (1f - k) * (1f - k);
            float radius = 11f + 13f * ease;
            float back = Mathf.Atan2(-_dir.y, -_dir.x);
            int age = Mathf.Min(3, (int)(k * 4f));
            int steps = Mathf.CeilToInt(radius * 7f);
            Vector2 c = _start * Ppu;
            for (int s = 0; s <= steps; s++)
            {
                float a = Mathf.Lerp(-1.75f, 1.75f, s / (float)steps);
                float thick = 5.2f * (1f - k * 0.85f) * Mathf.Cos(a * 0.88f);
                if (thick < 0.4f) continue;
                Vector2 r = new Vector2(Mathf.Cos(back + a), Mathf.Sin(back + a));
                for (float w = 0f; w <= thick; w += 0.5f)
                    Plot(c + r * (radius - w), _mainRamp[age * 3 + (w < 1f ? 0 : (w < thick * 0.65f ? 1 : 2))], false);
            }
        }

        private void PaintSparks(Vector2 origin, float t, Vector2 axis, float spread)
        {
            float k = t / SparkLife;
            if (k < 0f || k >= 1f) return;
            float ease = 1f - (1f - k) * (1f - k);
            float baseAng = Mathf.Atan2(axis.y, axis.x);
            int n = _full ? 5 : 3;
            for (int i = 0; i < n; i++)
            {
                float a = baseAng + (i - (n - 1) * 0.5f) * spread * 0.62f;
                float dist = 12f + ease * (20f + (i * 7 % 5) * 5f);
                Vector2 p = origin * Ppu + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * dist;
                int arm = k < 0.35f ? 2 : (k < 0.7f ? 1 : 0);
                Color32 tip = _mainRamp[Mathf.Min(3, (int)(k * 4f)) * 3 + 1];
                for (int j = 1; j <= arm; j++)
                {
                    Plot(p + Vector2.right * j, tip, false);
                    Plot(p + Vector2.left * j, tip, false);
                    Plot(p + Vector2.up * j, tip, false);
                    Plot(p + Vector2.down * j, tip, false);
                }
                Plot(p, _moonRamp[Mathf.Min(3, (int)(k * 4f))], false);
            }
        }

        private void Plot(Vector2 worldPx, Color32 c, bool behind)
        {
            int x = Mathf.FloorToInt(worldPx.x) - _ox, y = Mathf.FloorToInt(worldPx.y) - _oy;
            if (x < 0 || y < 0 || x >= Size || y >= Size) return;
            int i = y * Size + x;
            if (behind && _px[i].a != 0) return;
            _px[i] = c;
        }

        // ------------------------------------------------------------- extinction

        private void ReleaseBat(int i)
        {
            if (_bats[i] == null) return;
            _ctx.ReleaseTransientRenderer(_bats[i]);
            _bats[i] = null;
        }

        private void StopDash()
        {
            for (int i = 0; i < MaxBats; i++) ReleaseBat(i);
            if (_canvas != null) _canvas.enabled = false;
            _active = false;
            _count = 0;
        }

        private void StopReady()
        {
            if (_readyBat == null) return;
            _ctx.ReleaseTransientRenderer(_readyBat);
            _readyBat = null;
        }
    }
}
