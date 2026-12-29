using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Sable dore, paillettes et eclats d'engrenages du Temps Ralenti, dans un seul maillage pose sur la grille de pixels.
    /// Un grain "suspendu" reste fige en l'air tant que le temps est ralenti, puis retombe quand il repart.
    /// </summary>
    internal sealed class SlowMoSandMesh
    {
        private const int Max = 260;
        private const float Px = 1f / SlowMoArt.Ppu;
        private const int Cells = 16;
        private const int CellPx = 14;

        internal const int Grain = 0;      // 1 px
        internal const int BigGrain = 1;   // 2 px
        internal const int Gear = 3;       // 4 poses
        internal const int Shard = 7;      // 4 poses
        internal const int Puff = 11;      // 5 poses

        private struct Bit
        {
            public Vector2 Pos;   // point au sol
            public Vector2 Vel;
            public float H;       // hauteur
            public float VelH;
            public float Gravity;
            public float Drag;
            public float Age;
            public float Life;
            public float Phase;
            public int Cell;
            public bool Hang;
        }

        private readonly Bit[] _bits = new Bit[Max];
        private int _next;
        private int _alive;
        private readonly GameObject _go;
        private readonly MeshRenderer _renderer;
        private readonly Mesh _mesh;
        private readonly List<Vector3> _verts = new List<Vector3>(Max * 4);
        private readonly List<Vector2> _uvs = new List<Vector2>(Max * 4);
        private readonly List<Color> _colors = new List<Color>(Max * 4);
        private readonly List<int> _tris = new List<int>(Max * 6);

        private static readonly Color Light = new Color(1f, 0.965f, 0.80f);
        private static readonly Color Gold = new Color(0.98f, 0.75f, 0.22f);
        private static readonly Color Bronze = new Color(0.62f, 0.36f, 0.10f);

        internal SlowMoSandMesh(Transform parent, Material material, int sortingOrder)
        {
            _go = new GameObject("SlowMoSand");
            _go.transform.SetParent(parent, false);
            _mesh = new Mesh { name = "SlowMoSand", hideFlags = HideFlags.HideAndDontSave };
            _mesh.MarkDynamic();
            _go.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = _go.AddComponent<MeshRenderer>();
            _renderer.sharedMaterial = material;
            _renderer.sortingOrder = sortingOrder;
            _renderer.enabled = false;
        }

        internal void Clear()
        {
            for (int i = 0; i < Max; i++) _bits[i].Life = 0f;
            _alive = 0;
            _renderer.enabled = false;
        }

        internal void Add(int cell, Vector2 ground, float height, Vector2 vel, float velH, float gravity, float drag, float life, bool hang = false)
        {
            // Une place libre d'abord ; sinon le plus ancien cede la sienne
            for (int k = 0; k < Max && _bits[_next].Life > 0f; k++) _next = (_next + 1) % Max;
            if (_bits[_next].Life <= 0f) _alive++;
            _bits[_next] = new Bit
            {
                Pos = ground, H = height, Vel = vel, VelH = velH, Gravity = gravity, Drag = drag,
                Life = life, Phase = Random.value, Cell = cell, Hang = hang
            };
            _next = (_next + 1) % Max;
        }

        /// <summary>Le temps repart : tout ce qui flottait retombe.</summary>
        internal void Release()
        {
            for (int i = 0; i < Max; i++)
            {
                if (_bits[i].Life <= 0f || !_bits[i].Hang) continue;
                _bits[i].Hang = false;
                _bits[i].VelH = 0.4f;
                _bits[i].Gravity = 15f;
                _bits[i].Drag = 0.5f;
                _bits[i].Age = 0f;
                _bits[i].Life = 0.55f + 0.45f * _bits[i].Phase;
            }
        }

        internal void Step(float dt)
        {
            if (_alive == 0)
            {
                _renderer.enabled = false;
                return;
            }
            _verts.Clear();
            _uvs.Clear();
            _colors.Clear();
            _tris.Clear();
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            for (int i = 0; i < Max; i++)
            {
                if (_bits[i].Life <= 0f) continue;
                Bit b = _bits[i];
                b.Age += dt;
                if (b.Age >= b.Life)
                {
                    _bits[i].Life = 0f;
                    _alive--;
                    continue;
                }
                float brake = Mathf.Exp(-b.Drag * dt);
                b.Vel *= brake;
                b.VelH *= b.Hang ? brake : 1f;
                if (!b.Hang) b.VelH -= b.Gravity * dt;
                b.Pos += b.Vel * dt;
                b.H += b.VelH * dt;
                if (b.H < 0f)
                {
                    b.H = 0f;
                    b.VelH = b.VelH < -1.6f ? -b.VelH * 0.32f : 0f;
                    b.Vel *= 0.45f;
                }
                _bits[i] = b;
                Emit(b, linear);
            }
            _renderer.enabled = _tris.Count > 0;
            _mesh.Clear();
            _mesh.SetVertices(_verts);
            _mesh.SetUVs(0, _uvs);
            _mesh.SetColors(_colors);
            _mesh.SetTriangles(_tris, 0);
        }

        private void Emit(Bit b, bool linear)
        {
            float t = b.Age / b.Life;
            int cell = b.Cell;
            Color col = Color.white;
            if (cell == Puff)
            {
                cell += Mathf.Min(4, Mathf.FloorToInt(t * 5f));
                col.a = 0.62f;
            }
            else if (cell >= Gear)
            {
                // En suspension, la piece ne tourne presque plus
                cell += Mathf.FloorToInt((b.Hang ? b.Age * 1.6f : b.Age * 14f) + b.Phase * 4f) & 3;
                col.a = b.Hang ? 0.9f : Mathf.Clamp01((1f - t) * 3f);
            }
            else if (b.Hang)
            {
                float twinkle = 0.5f + 0.5f * Mathf.Sin(b.Age * 2.4f + b.Phase * 6.28f);
                col = Color.Lerp(Gold, Light, twinkle);
                col.a = 0.55f + 0.35f * twinkle;
            }
            else
            {
                col = t < 0.4f ? Color.Lerp(Light, Gold, t / 0.4f) : Color.Lerp(Gold, Bronze, (t - 0.4f) / 0.6f);
                col.a = Mathf.Clamp01((1f - t) * 2.4f);
            }
            if (linear) { float a = col.a; col = col.linear; col.a = a; }

            float x = Mathf.Round(b.Pos.x / Px - CellPx * 0.5f) * Px, y = Mathf.Round((b.Pos.y + b.H) / Px - CellPx * 0.5f) * Px;
            const float size = CellPx * Px;
            int v = _verts.Count;
            _verts.Add(new Vector3(x, y));
            _verts.Add(new Vector3(x, y + size));
            _verts.Add(new Vector3(x + size, y + size));
            _verts.Add(new Vector3(x + size, y));
            float u0 = cell / (float)Cells, u1 = (cell + 1) / (float)Cells;
            _uvs.Add(new Vector2(u0, 0f));
            _uvs.Add(new Vector2(u0, 1f));
            _uvs.Add(new Vector2(u1, 1f));
            _uvs.Add(new Vector2(u1, 0f));
            for (int k = 0; k < 4; k++) _colors.Add(col);
            _tris.Add(v); _tris.Add(v + 1); _tris.Add(v + 2);
            _tris.Add(v); _tris.Add(v + 2); _tris.Add(v + 3);
        }
    }
}
