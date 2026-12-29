using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Trainee du Dash : trois tubes de lumiere qui partent exactement des bouts d'ailes et de la queue, redessines a chaque image
    /// en vrais pixels (37,5 par unite). Ils s'eteignent en trois tons francs et s'effilochent, sans degrade.
    /// </summary>
    internal sealed class DashNeonTubes
    {
        internal const int Strands = DashNeonAnchors.PerFrame;
        private const float Ppu = BatDashSpriteService.Ppu;
        private const int Size = 320;
        private const int MaxPoints = 32;
        private const float WingLife = 0.20f;
        private const float TailLife = 0.13f;

        private static readonly Color32 Core = new Color32(255, 208, 230, 255);
        private static readonly Color32 Hot = new Color32(255, 63, 146, 255);
        private static readonly Color32 Crimson = new Color32(220, 30, 85, 255);
        private static readonly Color32 Ember = new Color32(142, 18, 68, 255);
        private static readonly Color32 Cyan = new Color32(54, 211, 240, 255);
        private static readonly Color32 CyanDim = new Color32(23, 89, 127, 255);

        private readonly Vector2[,] _pos = new Vector2[Strands, MaxPoints]; // 0 = point le plus recent
        private readonly float[,] _born = new float[Strands, MaxPoints];
        private readonly float[,] _power = new float[Strands, MaxPoints];
        private readonly int[] _count = new int[Strands];
        private readonly Color32[] _px = new Color32[Size * Size];
        private SpriteRenderer _sr;
        private Texture2D _tex;
        private int _ox, _oy;

        internal bool Alive => _count[0] > 0;

        internal void Clear()
        {
            for (int s = 0; s < Strands; s++) _count[s] = 0;
            if (_sr != null) _sr.enabled = false;
        }

        /// <param name="heading">Sens du dash : le tube reste toujours derriere l'aile, il ne fait jamais de boucle devant elle.</param>
        /// <param name="power">Lumiere du tube, 0 a 1 : pleine quand l'aile frappe vers le bas, presque nulle a la remontee.</param>
        /// <param name="newPose">Vrai quand l'aile vient de changer d'image : le point est garde, sinon il suit juste le bout de l'aile.</param>
        internal void Push(int strand, Vector2 world, Vector2 heading, float time, float power, bool newPose)
        {
            int n = _count[strand];
            int ahead = 0;
            while (ahead < n && Vector2.Dot(_pos[strand, ahead] - world, heading) > -1f / Ppu) ahead++;
            if (ahead > 1)
            {
                // L'aile recule plus vite que le corps n'avance : les points restes devant elle disparaissent
                for (int i = ahead; i < n; i++)
                {
                    _pos[strand, i - ahead + 1] = _pos[strand, i];
                    _born[strand, i - ahead + 1] = _born[strand, i];
                    _power[strand, i - ahead + 1] = _power[strand, i];
                }
                n -= ahead - 1;
                _count[strand] = n;
                newPose = false;
            }
            if (newPose || n < 2)
            {
                n = Mathf.Min(n + 1, MaxPoints);
                for (int i = n - 1; i > 0; i--)
                {
                    _pos[strand, i] = _pos[strand, i - 1];
                    _born[strand, i] = _born[strand, i - 1];
                    _power[strand, i] = _power[strand, i - 1];
                }
                _count[strand] = n;
            }
            _pos[strand, 0] = world;
            _born[strand, 0] = time;
            _power[strand, 0] = power;
        }

        internal void Draw(Transform parent, float time, int order)
        {
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = -min;
            for (int s = 0; s < Strands; s++)
            {
                float life = s == Strands - 1 ? TailLife : WingLife;
                while (_count[s] > 0 && time - _born[s, _count[s] - 1] > life * 1.6f) _count[s]--;
                for (int i = 0; i < _count[s]; i++)
                {
                    min = Vector2.Min(min, _pos[s, i]);
                    max = Vector2.Max(max, _pos[s, i]);
                }
            }
            if (min.x > max.x) { Clear(); return; }

            EnsureCanvas(parent);
            _ox = Mathf.RoundToInt((min.x + max.x) * 0.5f * Ppu) - Size / 2;
            _oy = Mathf.RoundToInt((min.y + max.y) * 0.5f * Ppu) - Size / 2;
            System.Array.Clear(_px, 0, _px.Length);
            for (int s = Strands - 1; s >= 0; s--) DrawStrand(s, time);
            _tex.SetPixels32(_px);
            _tex.Apply(false);
            _sr.transform.position = new Vector3(_ox / Ppu, _oy / Ppu, 0f);
            _sr.sortingOrder = order;
            _sr.enabled = true;
        }

        private void DrawStrand(int s, float time)
        {
            bool tail = s == Strands - 1;
            float life = tail ? TailLife : WingLife;
            float dist = 0f;
            for (int i = 0; i < _count[s] - 1; i++)
            {
                Vector2 a = _pos[s, i], b = _pos[s, i + 1];
                Vector2 before = i > 0 ? _pos[s, i - 1] : a;
                Vector2 after = i + 2 < _count[s] ? _pos[s, i + 2] : b;
                int steps = Mathf.Clamp(Mathf.CeilToInt((b - a).magnitude * Ppu * 1.8f), 1, 240);
                float stepLen = (b - a).magnitude * Ppu / steps;
                for (int k = 0; k < steps; k++)
                {
                    float t = k / (float)steps;
                    float u = (time - Mathf.Lerp(_born[s, i], _born[s, i + 1], t)) / life;
                    dist += stepLen;
                    if (u >= 1f) return;
                    if (!tail)
                    {
                        float power = Mathf.Lerp(_power[s, i], _power[s, i + 1], t);
                        u += (1f - power) * 0.75f; // un tube faible demarre deja dans les tons sombres
                        if (u >= 1f) continue;
                    }
                    Vector2 p = CatmullRom(before, a, b, after, t) * Ppu;
                    // En fin de vie le tube se rompt en tirets de plus en plus courts
                    if (u > 0.66f && Mathf.Repeat(dist, 9f) > Mathf.Lerp(9f, 2f, (u - 0.66f) / 0.34f)) continue;
                    if (tail)
                    {
                        Plot(p, u < 0.38f ? Cyan : CyanDim, true);
                        continue;
                    }
                    Color32 c = u < 0.10f ? Core : (u < 0.36f ? Hot : (u < 0.68f ? Crimson : Ember));
                    Plot(p, c, true);
                    // Trois pixels a la sortie de l'aile, puis deux, puis un
                    if (u < 0.44f) Plot(p + Vector2.down, u < 0.16f ? Hot : Crimson, false);
                    if (u < 0.22f) Plot(p + Vector2.up, u < 0.10f ? Hot : Crimson, false);
                    if (u < 0.55f) Haze(p, u);
                }
            }
        }

        // Lueur discrete collee au tube, jamais par-dessus lui
        private void Haze(Vector2 p, float u)
        {
            byte a = (byte)(u < 0.3f ? 70 : 40);
            Color32 c = new Color32(200, 24, 100, a);
            for (int dy = -2; dy <= 2; dy++)
                for (int dx = -2; dx <= 2; dx++)
                    if (dx * dx + dy * dy <= 5) Plot(p + new Vector2(dx, dy), c, false);
        }

        private void Plot(Vector2 worldPx, Color32 c, bool front)
        {
            int x = Mathf.FloorToInt(worldPx.x) - _ox, y = Mathf.FloorToInt(worldPx.y) - _oy;
            if (x < 0 || y < 0 || x >= Size || y >= Size) return;
            int i = y * Size + x;
            if (front || _px[i].a < c.a) _px[i] = c;
        }

        private static Vector2 CatmullRom(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (3f * p1 - p0 - 3f * p2 + p3) * t3);
        }

        private void EnsureCanvas(Transform parent)
        {
            if (_tex == null)
            {
                _tex = PixelDraw.CreateBlank(Size, Size);
                _tex.name = "DashNeonTubes";
            }
            if (_sr != null) return;
            GameObject go = new GameObject("DashNeonTubes");
            go.transform.SetParent(parent, false);
            _sr = go.AddComponent<SpriteRenderer>();
            _sr.sprite = Sprite.Create(_tex, new Rect(0, 0, Size, Size), Vector2.zero, Ppu, 0, SpriteMeshType.FullRect);
        }
    }
}
