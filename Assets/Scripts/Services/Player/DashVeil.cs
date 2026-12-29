using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Trainee du Dash, redessinee en vrais pixels (37,5 par unite) : deux filets accroches aux bouts des ailes, qui ondulent
    /// avec le battement, et un voile bordeaux qui part du corps et s'effiloche en lambeaux. Aucune allocation pendant le jeu.
    /// </summary>
    internal sealed class DashVeil
    {
        private const float Ppu = BatDashSpriteService.Ppu;
        private const int Size = 320;
        private const int MaxSamples = 64;
        private const int Lanes = 48;
        private const float Life = 0.26f;

        private struct Sample { public Vector2 Body, TipA, TipB; public float Age, Dist; }

        // Du plus frais au plus vieux
        private static readonly Color32[] Thread =
        {
            new Color32(255, 92, 120, 255), new Color32(230, 41, 80, 255), new Color32(160, 22, 58, 255), new Color32(97, 18, 52, 230), new Color32(67, 48, 92, 190)
        };
        // Tissu de la cape : fond, pli, lisere
        private static readonly Color32[] Cloth =
        {
            new Color32(33, 3, 17, 255), new Color32(62, 8, 32, 255), new Color32(97, 18, 52, 255), new Color32(136, 19, 55, 255)
        };
        private static readonly byte[] ClothAlpha = { 225, 200, 160, 110 };

        private readonly Sample[] _samples = new Sample[MaxSamples];
        private readonly Color32[] _px = new Color32[Size * Size];
        private readonly float[] _laneLife = new float[Lanes];
        private readonly byte[] _laneTone = new byte[Lanes];
        private int _count;
        private bool _dirty;
        private int _ox, _oy;
        private Texture2D _tex;
        private SpriteRenderer _sr;

        internal DashVeil()
        {
            // Lambeaux de 1 a 4 px, tires une fois pour toutes : le meme tissu a chaque dash
            uint seed = 2463534242u;
            int i = 0;
            while (i < Lanes)
            {
                seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5;
                int width = 2 + (int)(seed % 5);
                float edge = Mathf.Abs((i + width * 0.5f) / Lanes * 2f - 1f);
                float life = Mathf.Lerp(0.30f, 1f, (seed >> 8) % 100 / 99f) * (1f - 0.35f * edge * edge);
                byte tone = (byte)((seed >> 16) % 3);
                for (int k = 0; k < width && i < Lanes; k++, i++)
                {
                    _laneLife[i] = life - (k == 0 || k == width - 1 ? 0.09f : 0f);
                    _laneTone[i] = tone;
                }
            }
        }

        internal void Clear()
        {
            _count = 0;
            _dirty = false;
            if (_sr != null) _sr.enabled = false;
        }

        internal void Tick(float dt)
        {
            if (_count == 0) return;
            for (int i = 0; i < _count; i++) _samples[i].Age += dt;
            while (_count > 0 && _samples[_count - 1].Age > Life) _count--;
            _dirty = true;
        }

        /// <summary>Position du corps et des deux bouts d'ailes, dans le monde.</summary>
        internal void Add(Vector2 body, Vector2 tipA, Vector2 tipB)
        {
            Sample s = new Sample { Body = body * Ppu, TipA = tipA * Ppu, TipB = tipB * Ppu };
            if (_count > 0) s.Dist = _samples[0].Dist + Vector2.Distance(_samples[0].Body, s.Body);
            _count = Mathf.Min(_count + 1, MaxSamples);
            for (int i = _count - 1; i > 0; i--) _samples[i] = _samples[i - 1];
            _samples[0] = s;
            _dirty = true;
        }

        internal void Draw(Transform parent, int order)
        {
            if (_count < 2)
            {
                if (_sr != null) _sr.enabled = false;
                return;
            }
            EnsureCanvas(parent);
            _sr.sortingOrder = order;
            _sr.enabled = true;
            if (!_dirty) return;
            _dirty = false;

            Vector2 min = _samples[0].Body, max = min;
            for (int i = 1; i < _count; i++)
            {
                min = Vector2.Min(min, _samples[i].Body);
                max = Vector2.Max(max, _samples[i].Body);
            }
            _ox = Mathf.RoundToInt((min.x + max.x) * 0.5f) - Size / 2;
            _oy = Mathf.RoundToInt((min.y + max.y) * 0.5f) - Size / 2;
            System.Array.Clear(_px, 0, _px.Length);
            if (CrimsonVfxSettings.VfxLevel >= CrimsonVfxSettings.LevelNormal) PaintCloth();
            PaintThread(false);
            PaintThread(true);
            _tex.SetPixels32(_px);
            _tex.Apply(false);
            _sr.transform.position = new Vector3(_ox / Ppu, _oy / Ppu, 0f);
        }

        private void EnsureCanvas(Transform parent)
        {
            if (_sr != null) return;
            _tex = PixelDraw.CreateBlank(Size, Size);
            _tex.name = "DashVeil";
            GameObject go = new GameObject("DashVeil");
            go.transform.SetParent(parent, false);
            _sr = go.AddComponent<SpriteRenderer>();
            _sr.sprite = Sprite.Create(_tex, new Rect(0, 0, Size, Size), Vector2.zero, Ppu, 0, SpriteMeshType.FullRect);
        }

        private void PaintCloth()
        {
            // Dash fini : le bout du cote du vampire se dechire au lieu de rester coupe net
            float torn = Mathf.Clamp01((_samples[0].Age - 0.02f) / 0.09f) * 95f, head = _samples[0].Dist;
            for (int i = 1; i < _count; i++)
            {
                Sample a = _samples[i - 1], b = _samples[i];
                Vector2 seg = b.Body - a.Body;
                float len = seg.magnitude;
                if (len < 0.05f) continue;
                Vector2 n = new Vector2(-seg.y, seg.x) / len;
                if (n.y < 0f || (n.y < 0.01f && n.x < 0f)) n = -n;
                int steps = Mathf.CeilToInt(len * 1.6f);
                for (int s = 0; s < steps; s++)
                {
                    float k = s / (float)steps;
                    float u = Mathf.Lerp(a.Age, b.Age, k) / Life;
                    if (u >= 1f) break;
                    float d = Mathf.Lerp(a.Dist, b.Dist, k);
                    // Etroit au ras du corps, ample ensuite, puis il se resserre
                    float half = Mathf.Lerp(7f, 17f, Mathf.Clamp01(u * 3.2f)) * (1f - 0.35f * u);
                    float wave = Mathf.Sin(d * 0.055f) * (1.5f + 6f * u);
                    Vector2 p = Vector2.Lerp(a.Body, b.Body, k) + n * (wave - 2f);
                    int age = Mathf.Min(3, (int)(u * 4f));
                    float inc = 0.55f / half;
                    for (float w = -1f; w <= 1f; w += inc)
                    {
                        int lane = Mathf.Min(Lanes - 1, (int)((w + 1f) * 0.5f * Lanes));
                        // Chaque lambeau commence un peu plus loin que son voisin : jamais de bord droit au depart
                        float left = Mathf.Min(_laneLife[lane] - u, (d - 14f - (1f - _laneLife[lane]) * 70f) * 0.02f);
                        left = Mathf.Min(left, (head - d - torn * (1.15f - _laneLife[lane])) * 0.02f + (torn > 0f ? 0f : 1f));
                        if (left <= 0f) continue;
                        // Plis qui glissent sur le tissu, lisere rouge du cote de la lune
                        int tone = _laneTone[lane];
                        if (tone < 2 && Mathf.Sin(w * 9f + d * 0.03f) > 0.55f) tone++;
                        if (w > 0.90f || left < 0.045f) tone = 3;
                        Color32 c = Cloth[tone];
                        c.a = ClothAlpha[age];
                        Plot(p + n * (w * half), c);
                    }
                }
            }
        }

        private void PaintThread(bool second)
        {
            Vector2 prev = ThreadPoint(0, second);
            for (int i = 1; i < _count; i++)
            {
                Vector2 p1 = prev, p2 = ThreadPoint(i, second);
                Vector2 p0 = i > 1 ? ThreadPoint(i - 2, second) : p1;
                Vector2 p3 = i < _count - 1 ? ThreadPoint(i + 1, second) : p2;
                prev = p2;
                int steps = Mathf.CeilToInt((p2 - p1).magnitude * 1.8f) + 1;
                for (int s = 0; s < steps; s++)
                {
                    float k = s / (float)steps;
                    float u = Mathf.Lerp(_samples[i - 1].Age, _samples[i].Age, k) / Life;
                    if (u >= 1f) break;
                    // La queue se casse en petits tirets avant de disparaitre
                    float d = Mathf.Lerp(_samples[i - 1].Dist, _samples[i].Dist, k);
                    u = Mathf.Max(u, 0.95f - d * 0.016f); // la pointe de depart s'eteint aussi
                    if (u > 0.62f && Mathf.Repeat(d * 0.11f, 1f) < (u - 0.62f) * 2.4f) continue;
                    Vector2 p = 0.5f * (2f * p1 + (p2 - p0) * k + (2f * p0 - 5f * p1 + 4f * p2 - p3) * (k * k) + (3f * p1 - p0 - 3f * p2 + p3) * (k * k * k));
                    Color32 c = Thread[Mathf.Min(4, (int)(u * 5f))];
                    Plot(p, c);
                    if (u < 0.45f)
                    {
                        Plot(p + Vector2.down, Thread[Mathf.Min(4, (int)(u * 5f) + 2)]);
                        if (u < 0.30f) Plot(p + Vector2.right, c);
                    }
                }
            }
        }

        // Accroche au bout de l'aile, puis lisse et ramene vers le sillage : l'ondulation garde le rythme du battement
        private Vector2 ThreadPoint(int i, bool second)
        {
            Vector2 off = Offset(i, second);
            if (i > 0) off = off * 0.4f + (Offset(i - 1, second) + Offset(Mathf.Min(_count - 1, i + 1), second)) * 0.3f;
            float u = Mathf.Clamp01(_samples[i].Age / Life);
            return _samples[i].Body + off * Mathf.Lerp(1f, 0.38f, Mathf.Sqrt(u));
        }

        private Vector2 Offset(int i, bool second)
        {
            return (second ? _samples[i].TipB : _samples[i].TipA) - _samples[i].Body;
        }

        private void Plot(Vector2 world, Color32 c)
        {
            int x = Mathf.FloorToInt(world.x) - _ox, y = Mathf.FloorToInt(world.y) - _oy;
            if (x < 0 || y < 0 || x >= Size || y >= Size) return;
            _px[y * Size + x] = c;
        }
    }
}
