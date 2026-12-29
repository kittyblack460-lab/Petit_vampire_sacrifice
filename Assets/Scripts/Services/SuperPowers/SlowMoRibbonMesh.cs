using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Ruban de lumiere du Temps Ralenti : une bande qui suit exactement le chemin parcouru, virages compris.
    /// Points et sommets sont reutilises : aucune allocation pendant la course.
    /// </summary>
    internal sealed class SlowMoRibbonMesh
    {
        private const int MaxPoints = 160;
        private const float HalfWidth = 20f / SlowMoArt.Ppu;
        private const float StepDist = 0.11f;
        private const float FanStep = 24f * Mathf.Deg2Rad;

        private struct Point
        {
            public Vector2 Pos;
            public float Age;
            public float Dist;
            public float Power;
        }

        private readonly Point[] _points = new Point[MaxPoints];
        private int _first;
        private int _count;
        private readonly GameObject _go;
        private readonly MeshRenderer _renderer;
        private readonly Mesh _mesh;
        private readonly Material _material;
        private readonly List<Vector3> _verts = new List<Vector3>(1024);
        private readonly List<Vector2> _uvs = new List<Vector2>(1024);
        private readonly List<Color> _data = new List<Color>(1024);
        private readonly List<int> _tris = new List<int>(3072);
        private static readonly int PropFlow = Shader.PropertyToID("_Flow");

        internal bool Alive => _count > 0;

        internal SlowMoRibbonMesh(Transform parent, Material material)
        {
            _go = new GameObject("SlowMoRibbon");
            _go.transform.SetParent(parent, false);
            _mesh = new Mesh { name = "SlowMoRibbon", hideFlags = HideFlags.HideAndDontSave };
            _mesh.MarkDynamic();
            _go.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = _go.AddComponent<MeshRenderer>();
            _renderer.sharedMaterial = _material = material;
            _renderer.enabled = false;
        }

        internal void Clear()
        {
            _count = 0;
            _renderer.enabled = false;
        }

        /// <summary>La tete du ruban colle au vampire ; un point reste sur place tous les 4 pixels.</summary>
        internal void Follow(Vector2 pos, float power)
        {
            if (_count == 0)
            {
                Add(pos, 0f, 0f);
                Add(pos, 0f, power);
                return;
            }
            int head = Index(_count - 1);
            if (_count == 1) { Add(pos, _points[head].Dist, power); return; }
            Point prev = _points[Index(_count - 2)];
            float d = (pos - prev.Pos).magnitude;
            _points[head].Pos = pos;
            _points[head].Age = 0f;
            _points[head].Power = power;
            _points[head].Dist = prev.Dist + d;
            if (d >= StepDist) Add(pos, prev.Dist + d, power);
        }

        internal void Age(float dt, float life)
        {
            for (int i = 0; i < _count; i++) _points[Index(i)].Age += dt / life;
            while (_count > 0 && _points[_first].Age >= 1f && (_count == 1 || _points[Index(1)].Age >= 1f))
            {
                _first = (_first + 1) % MaxPoints;
                _count--;
            }
        }

        internal Rect GetArea()
        {
            if (_count == 0) return Rect.zero;
            Vector2 lo = _points[_first].Pos, hi = lo;
            for (int i = 1; i < _count; i++)
            {
                lo = Vector2.Min(lo, _points[Index(i)].Pos);
                hi = Vector2.Max(hi, _points[Index(i)].Pos);
            }
            return Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y);
        }

        internal void Draw(int sortingOrder, float flow)
        {
            if (_count < 2) { _renderer.enabled = false; return; }
            _verts.Clear();
            _uvs.Clear();
            _data.Clear();
            _tris.Clear();
            float lastAngle = 0f;
            bool started = false;
            for (int i = 0; i < _count - 1; i++)
            {
                Point a = _points[Index(i)], b = _points[Index(i + 1)];
                Vector2 dir = b.Pos - a.Pos;
                if (dir.sqrMagnitude < 0.00002f) continue;
                float angle = Mathf.Atan2(dir.y, dir.x);
                if (!started)
                {
                    Section(a, angle, false);
                    started = true;
                }
                else
                {
                    // Virage : la bande pivote autour du point, sans cassure
                    float turn = Mathf.Repeat(angle - lastAngle + Mathf.PI, Mathf.PI * 2f) - Mathf.PI;
                    int steps = Mathf.FloorToInt(Mathf.Abs(turn) / FanStep) + 1;
                    for (int k = 1; k <= steps; k++) Section(a, lastAngle + turn * k / steps, true);
                }
                Section(b, angle, true);
                lastAngle = angle;
            }
            _renderer.enabled = _tris.Count > 0;
            if (!_renderer.enabled) return;
            _mesh.Clear();
            _mesh.SetVertices(_verts);
            _mesh.SetUVs(0, _uvs);
            _mesh.SetColors(_data);
            _mesh.SetTriangles(_tris, 0);
            _renderer.sortingOrder = sortingOrder;
            _material.SetFloat(PropFlow, flow);
        }

        private void Section(Point p, float angle, bool join)
        {
            Vector3 n = new Vector3(-Mathf.Sin(angle), Mathf.Cos(angle), 0f) * HalfWidth;
            Vector3 c = p.Pos;
            int v = _verts.Count;
            _verts.Add(c + n);
            _verts.Add(c - n);
            float x = p.Dist * SlowMoArt.Ppu;
            _uvs.Add(new Vector2(x, 1f));
            _uvs.Add(new Vector2(x, -1f));
            Color data = new Color(Mathf.Clamp01(p.Age), p.Power, 0f, 1f);
            _data.Add(data);
            _data.Add(data);
            if (!join) return;
            _tris.Add(v - 2); _tris.Add(v); _tris.Add(v - 1);
            _tris.Add(v - 1); _tris.Add(v); _tris.Add(v + 1);
        }

        private int Index(int i) => (_first + i) % MaxPoints;

        private void Add(Vector2 pos, float dist, float power)
        {
            if (_count == MaxPoints)
            {
                _first = (_first + 1) % MaxPoints;
                _count--;
            }
            _points[Index(_count)] = new Point { Pos = pos, Age = 0f, Dist = dist, Power = power };
            _count++;
        }
    }
}
