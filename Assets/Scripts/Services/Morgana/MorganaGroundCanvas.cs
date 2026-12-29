using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Formes geometriques exactes posees au sol ou dans les airs (disques, cones, couloirs, anneaux).
    /// Un seul maillage colore, reconstruit a chaque image : la zone dessinee est la zone qui touche.
    /// </summary>
    internal sealed class MorganaGroundCanvas
    {
        private readonly List<Vector3> _v = new List<Vector3>(1024);
        private readonly List<Color> _c = new List<Color>(1024);
        private readonly List<int> _t = new List<int>(2048);
        private readonly string _name;
        private readonly int _order;
        private GameObject _go;
        private Mesh _mesh;
        private Material _material;
        internal MeshRenderer Renderer { get; private set; }

        internal MorganaGroundCanvas(string name, int sortingOrder)
        {
            _name = name;
            _order = sortingOrder;
        }

        internal void Begin()
        {
            _v.Clear();
            _c.Clear();
            _t.Clear();
        }

        /// <param name="spriteMaterial">Materiau d'un SpriteRenderer existant, donc toujours present dans le jeu construit.</param>
        internal void End(Material spriteMaterial)
        {
            if (_go == null)
            {
                if (_v.Count == 0 || spriteMaterial == null) return;
                _go = new GameObject(_name);
                _mesh = new Mesh { name = _name };
                _mesh.MarkDynamic();
                _material = new Material(spriteMaterial) { mainTexture = Texture2D.whiteTexture };
                _go.AddComponent<MeshFilter>().sharedMesh = _mesh;
                MeshRenderer mr = _go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = _material;
                mr.sortingOrder = _order;
                Renderer = mr;
            }
            _mesh.Clear();
            if (_v.Count == 0) return;
            _mesh.SetVertices(_v);
            _mesh.SetColors(_c);
            _mesh.SetTriangles(_t, 0);
            _mesh.RecalculateBounds();
        }

        internal void Clear()
        {
            Begin();
            if (_mesh != null) _mesh.Clear();
        }

        internal void Destroy()
        {
            Begin();
            if (_go != null) Object.Destroy(_go);
            if (_mesh != null) Object.Destroy(_mesh);
            if (_material != null) Object.Destroy(_material);
            _go = null;
            _mesh = null;
            _material = null;
        }

        internal void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color ca, Color cb, Color cc, Color cd)
        {
            int i = _v.Count;
            _v.Add(a); _v.Add(b); _v.Add(c); _v.Add(d);
            _c.Add(ca); _c.Add(cb); _c.Add(cc); _c.Add(cd);
            _t.Add(i); _t.Add(i + 1); _t.Add(i + 2);
            _t.Add(i); _t.Add(i + 2); _t.Add(i + 3);
        }

        /// <summary>Secteur d'anneau entre deux rayons et deux angles (radians), avec degrade du centre vers le bord.</summary>
        internal void Arc(Vector2 center, float r0, float r1, float a0, float a1, Color inner, Color outer)
        {
            if (r1 <= r0 || a1 <= a0) return;
            int steps = Mathf.Clamp(Mathf.CeilToInt((a1 - a0) * Mathf.Rad2Deg / 6f), 1, 72);
            Vector2 prev = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0));
            for (int s = 1; s <= steps; s++)
            {
                float a = Mathf.Lerp(a0, a1, s / (float)steps);
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Quad(center + prev * r0, center + prev * r1, center + dir * r1, center + dir * r0, inner, outer, outer, inner);
                prev = dir;
            }
        }

        internal void Disc(Vector2 center, float radius, Color inner, Color outer)
        {
            Arc(center, 0f, radius, 0f, Mathf.PI * 2f, inner, outer);
        }

        internal void Ring(Vector2 center, float radius, float thickness, Color c)
        {
            Arc(center, Mathf.Max(0f, radius - thickness * 0.5f), radius + thickness * 0.5f, 0f, Mathf.PI * 2f, c, c);
        }

        /// <summary>Trait effile : large au depart, pointu a l'arrivee.</summary>
        internal void Taper(Vector2 from, Vector2 to, float width, Color near, Color far)
        {
            Vector2 axis = to - from;
            if (axis.sqrMagnitude < 0.0001f || width <= 0f) return;
            axis.Normalize();
            Vector2 h = new Vector2(-axis.y, axis.x) * (width * 0.5f);
            Quad(from - h, to, to, from + h, near, far, far, near);
        }

        /// <summary>Couloir droit : de start a end le long de l'axe, decale sur le cote si besoin.</summary>
        internal void Lane(Vector2 origin, Vector2 dir, float start, float end, float width, Color near, Color far, float sideOffset = 0f)
        {
            if (end <= start || width <= 0f) return;
            Vector2 side = new Vector2(-dir.y, dir.x);
            Vector2 o = origin + side * sideOffset;
            Vector2 h = side * (width * 0.5f);
            Quad(o + dir * start - h, o + dir * end - h, o + dir * end + h, o + dir * start + h, near, far, far, near);
        }
    }
}
