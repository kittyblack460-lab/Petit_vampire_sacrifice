using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Anneau de ronces de l'Aura de Charme, pose sur le renderer d'origine de l'aura (le voile).
    /// Il recopie chaque image sa couleur, son alpha et sa visibilite : toute attenuation appliquee
    /// au voile (invisibilite, temps ralenti, gel, dash...) agit donc aussi sur les ronces.
    /// </summary>
    internal sealed class CharmAuraRing : MonoBehaviour
    {
        private const float GrowTime = 1.1f;      // les roses s'ouvrent l'une apres l'autre
        private const float BloomPeriod = 12f;    // tour complet de la vague de floraison
        private const float GlintSpeed = 1.5f;    // unites par seconde
        private const int MaxGlints = 4;
        private const int MaxBlooms = 4;          // eclosions simultanees
        private const float BloomTime = 0.9f;

        private SpriteRenderer _anchor;
        private Transform _root;
        private MeshRenderer _ringMr;
        private MeshRenderer _roseMr;
        private Mesh _ringMesh;
        private Mesh _roseMesh;
        private Material _ringMat;
        private Material _roseMat;
        private Texture2D _ringTex;
        private Texture2D _roseTex;

        private readonly CharmAuraPainter _painter = new CharmAuraPainter();
        private readonly Color32[] _rosePixels = new Color32[CharmAuraRoseSprites.Width * CharmAuraRoseSprites.Height];
        private readonly List<Vector3> _verts = new List<Vector3>(1024);
        private readonly List<Vector2> _uvs = new List<Vector2>(1024);
        private readonly List<int> _tris = new List<int>(1536);

        private float _paintedRadius = -1f;
        private int _paintedStep = -1;
        private bool _paintedSilver;
        private float _time;
        private float _grow;
        private float _fade = 1f;
        private readonly float[] _bloom = new float[MaxBlooms];      // temps restant, par rose
        private readonly int[] _bloomRose = new int[MaxBlooms];
        private int _nextBloom;

        internal void Bind(SpriteRenderer anchor)
        {
            _anchor = anchor;
            _root = new GameObject("CharmAuraRing").transform;
            _ringMat = new Material(anchor.sharedMaterial) { name = "CharmAuraRing", hideFlags = HideFlags.HideAndDontSave };
            _roseMat = new Material(anchor.sharedMaterial) { name = "CharmAuraRoses", hideFlags = HideFlags.HideAndDontSave };
            _ringMesh = new Mesh { name = "CharmAuraRing", hideFlags = HideFlags.HideAndDontSave };
            _roseMesh = new Mesh { name = "CharmAuraRoses", hideFlags = HideFlags.HideAndDontSave };
            _roseMesh.MarkDynamic();
            _roseTex = NewTexture(CharmAuraRoseSprites.Width, CharmAuraRoseSprites.Height);
            _roseMat.mainTexture = _roseTex;
            _ringMr = NewLayer("Brambles", _ringMesh, _ringMat, anchor.sortingOrder + 1);
            _roseMr = NewLayer("Roses", _roseMesh, _roseMat, anchor.sortingOrder + 2);
        }

        private MeshRenderer NewLayer(string layerName, Mesh mesh, Material mat, int order)
        {
            GameObject go = new GameObject(layerName);
            go.transform.SetParent(_root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.sortingLayerID = _anchor.sortingLayerID;
            mr.sortingOrder = order;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return mr;
        }

        private static Texture2D NewTexture(int w, int h)
        {
            return new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
        }

        /// <summary>Mode trailer : anneau cache sans arreter son animation.</summary>
        internal void SetTrailerHidden(bool hidden)
        {
            if (_ringMr != null) _ringMr.forceRenderingOff = hidden;
            if (_roseMr != null) _roseMr.forceRenderingOff = hidden;
        }

        /// <summary>Avance l'animation, et redessine l'anneau seulement si le rayon ou le palier a change.</summary>
        internal void Step(float dt, float radius, float power01, bool silver)
        {
            int step = Mathf.RoundToInt(Mathf.Clamp01(power01) * 20f);
            if (step != _paintedStep || silver != _paintedSilver || Mathf.Abs(radius - _paintedRadius) > 0.001f)
            {
                bool first = _paintedStep < 0;
                _paintedStep = step;
                _paintedSilver = silver;
                _paintedRadius = radius;
                Repaint(radius, step / 20f, silver);
                _grow = first || dt <= 0f ? 1f : 0f;
                _fade = _grow;
            }
            _time += dt;
            for (int k = 0; k < MaxBlooms; k++) _bloom[k] = Mathf.Max(0f, _bloom[k] - dt);
            _grow = Mathf.Min(1f, _grow + dt / GrowTime);
            // Temps reel : l'anneau reste bien visible quand on achete dans le Grimoire (temps presque arrete)
            _fade = Mathf.Min(1f, _fade + Mathf.Max(dt, Mathf.Min(0.05f, Time.unscaledDeltaTime)) / 0.35f);
            BuildRoses();
            Sync();
        }

        /// <summary>Une fille vient d'etre charmee : la rose la plus proche d'elle s'ouvre en grand.</summary>
        internal void BloomToward(Vector2 worldPos)
        {
            int count = _painter.Roses.Count;
            if (_anchor == null || count == 0) return;
            Vector2 d = worldPos - (Vector2)_anchor.transform.position;
            float a = Mathf.Atan2(d.y, d.x);
            int best = 0;
            float bestGap = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                float gap = Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, _painter.Roses[i].Angle * Mathf.Rad2Deg));
                if (gap < bestGap) { bestGap = gap; best = i; }
            }
            int slot = _nextBloom;
            for (int k = 0; k < MaxBlooms; k++)
                if (_bloom[k] > 0f && _bloomRose[k] == best) slot = k;
            if (slot == _nextBloom) _nextBloom = (_nextBloom + 1) % MaxBlooms;
            _bloomRose[slot] = best;
            _bloom[slot] = BloomTime;
        }

        private void Repaint(float radius, float power01, bool silver)
        {
            CharmAuraPalette pal = CharmAuraPalette.Sample(power01, silver);
            _painter.Paint(radius, power01, pal);

            if (_ringTex == null || _ringTex.height != _painter.AtlasHeight)
            {
                if (_ringTex != null) Destroy(_ringTex);
                _ringTex = NewTexture(CharmAuraPainter.AtlasSize, _painter.AtlasHeight);
                _ringMat.mainTexture = _ringTex;
            }
            _ringTex.SetPixels32(_painter.Pixels);
            _ringTex.Apply(false, false);

            CharmAuraRoseSprites.Paint(_rosePixels, pal);
            _roseTex.SetPixels32(_rosePixels);
            _roseTex.Apply(false, false);

            BeginQuads();
            const int tile = CharmAuraPainter.Tile;
            const int stride = CharmAuraPainter.Stride;
            for (int i = 0; i < _painter.Tiles.Count; i++)
            {
                Vector2Int t = _painter.Tiles[i];
                Quad(t.x * tile, t.y * tile, tile,
                    (i % CharmAuraPainter.AtlasCols) * stride + 1, (i / CharmAuraPainter.AtlasCols) * stride + 1,
                    _ringTex.width, _ringTex.height);
            }
            EndQuads(_ringMesh);
        }

        private void BuildRoses()
        {
            BeginQuads();
            const int cell = CharmAuraRoseSprites.Cell;
            const float turn = Mathf.PI * 2f;
            bool animate = CrimsonVfxSettings.DecorativeFxEnabled;
            int count = _painter.Roses.Count;

            for (int i = 0; i < count; i++)
            {
                CharmAuraPainter.RoseSlot r = _painter.Roses[i];
                int frame = r.OpenFrame;
                if (animate)
                {
                    // Une vague lente fait le tour : chaque rose se referme un peu puis s'ouvre a nouveau
                    float w = Mathf.Repeat(_time / BloomPeriod + r.Angle / turn, 1f);
                    float dip = w < 0.22f ? Mathf.Sin(w / 0.22f * Mathf.PI) : 0f;
                    frame += Mathf.RoundToInt(dip * (r.OpenFrame <= 1 ? 1f : -2f));
                }
                if (_grow < 1f)
                {
                    // Vague de floraison : chaque rose s'ouvre, eclate un instant, puis se pose
                    float open = Mathf.Clamp01((_grow - (i / (float)count) * 0.6f) / 0.4f);
                    frame = animate && open > 0.62f && open < 0.95f
                        ? CharmAuraRoseSprites.Burst
                        : Mathf.Min(frame, Mathf.FloorToInt(open * (r.OpenFrame + 0.99f)));
                }
                for (int k = 0; k < MaxBlooms; k++)
                    if (_bloom[k] > 0f && _bloomRose[k] == i)
                        frame = _bloom[k] > BloomTime * 0.88f ? Mathf.Max(frame, 4) : _bloom[k] > BloomTime * 0.25f ? CharmAuraRoseSprites.Burst : Mathf.Max(frame, 5);
                Quad(r.X - cell / 2, r.Y - cell / 2, cell, frame * cell, (r.Large ? 1 : 0) * cell, _roseTex.width, _roseTex.height);
            }

            int glints = animate ? Mathf.Min(MaxGlints, CrimsonVfxSettings.ScaleCount(_paintedStep < 8 ? 1 : 3)) : 0;
            float radiusPx = _painter.RadiusPx;
            for (int i = 0; i < glints; i++)
            {
                float a = i * turn / glints - _time * GlintSpeed * CharmAuraPainter.Ppu / radiusPx;
                float twinkle = 0.5f + 0.5f * Mathf.Sin(_time * 2.4f + i * 2.1f);
                int frame = Mathf.RoundToInt(twinkle * 3f);
                int gx = Mathf.FloorToInt(Mathf.Cos(a) * radiusPx);
                int gy = Mathf.FloorToInt(Mathf.Sin(a) * radiusPx);
                Quad(gx - cell / 2, gy - cell / 2, cell, frame * cell, 2 * cell, _roseTex.width, _roseTex.height);
            }
            for (int k = 0; animate && k < MaxBlooms; k++)
            {
                if (_bloom[k] <= 0f || _bloomRose[k] >= count) continue;
                CharmAuraPainter.RoseSlot r = _painter.Roses[_bloomRose[k]];
                float t = 1f - _bloom[k] / BloomTime;
                float reach = Mathf.Lerp(8f, 24f, 1f - (1f - t) * (1f - t));
                int sparkFrame = t < 0.25f ? 3 : t < 0.5f ? 2 : t < 0.8f ? 1 : 0;
                for (int j = 0; j < 5; j++)
                {
                    float a = (j + 0.25f) * turn / 5f;
                    Quad(r.X + Mathf.RoundToInt(Mathf.Cos(a) * reach) - cell / 2, r.Y + Mathf.RoundToInt(Mathf.Sin(a) * reach) - cell / 2,
                        cell, sparkFrame * cell, 2 * cell, _roseTex.width, _roseTex.height);
                }
            }
            EndQuads(_roseMesh);
        }

        /// <summary>Suit le vampire et recopie la couleur du voile, quel que soit le systeme qui l'a modifiee.</summary>
        private void Sync()
        {
            if (_root == null || _anchor == null) return;
            bool visible = _anchor.enabled && _anchor.gameObject.activeInHierarchy && _paintedStep >= 0;
            if (_ringMr.enabled != visible) { _ringMr.enabled = visible; _roseMr.enabled = visible; }
            if (!visible) return;

            _root.position = _anchor.transform.position;
            Color c = _anchor.color;
            Color roses = c;
            // Leger battement, et fondu court quand l'anneau vient de changer de taille
            c.a *= (0.93f + 0.07f * Mathf.Sin(_time * 2.2f)) * Mathf.Lerp(0.35f, 1f, _fade);
            _ringMat.color = c;
            _roseMat.color = roses;
        }

        private void LateUpdate()
        {
            Sync();
        }

        // Vrais pixels nets ; lisse seulement si l'ecran a moins de pixels que le dessin (vue tres large).
        private void OnWillRenderObject()
        {
            Camera cam = Camera.current;
            if (cam == null || _ringTex == null) return;
            float density = cam.pixelHeight / Mathf.Max(0.1f, cam.orthographicSize * 2f);
            FilterMode mode = density < CharmAuraPainter.Ppu ? FilterMode.Bilinear : FilterMode.Point;
            if (_ringTex.filterMode != mode) _ringTex.filterMode = mode;
            if (_roseTex.filterMode != mode) _roseTex.filterMode = mode;
        }

        private void OnDisable()
        {
            if (_ringMr != null) _ringMr.enabled = false;
            if (_roseMr != null) _roseMr.enabled = false;
        }

        private void OnDestroy()
        {
            if (_root != null) Destroy(_root.gameObject);
            if (_ringMesh != null) Destroy(_ringMesh);
            if (_roseMesh != null) Destroy(_roseMesh);
            if (_ringMat != null) Destroy(_ringMat);
            if (_roseMat != null) Destroy(_roseMat);
            if (_ringTex != null) Destroy(_ringTex);
            if (_roseTex != null) Destroy(_roseTex);
        }

        // ---------------------------------------------------------------- mesh

        private void BeginQuads()
        {
            _verts.Clear();
            _uvs.Clear();
            _tris.Clear();
        }

        private void Quad(int px, int py, int size, int tx, int ty, float texW, float texH)
        {
            const float unit = 1f / CharmAuraPainter.Ppu;
            const float inset = 0.02f; // evite de mordre sur la case voisine de la planche
            int v = _verts.Count;
            float x0 = px * unit, y0 = py * unit, x1 = (px + size) * unit, y1 = (py + size) * unit;
            float u0 = (tx + inset) / texW, v0 = (ty + inset) / texH;
            float u1 = (tx + size - inset) / texW, v1 = (ty + size - inset) / texH;
            _verts.Add(new Vector3(x0, y0)); _uvs.Add(new Vector2(u0, v0));
            _verts.Add(new Vector3(x0, y1)); _uvs.Add(new Vector2(u0, v1));
            _verts.Add(new Vector3(x1, y1)); _uvs.Add(new Vector2(u1, v1));
            _verts.Add(new Vector3(x1, y0)); _uvs.Add(new Vector2(u1, v0));
            _tris.Add(v); _tris.Add(v + 1); _tris.Add(v + 2);
            _tris.Add(v); _tris.Add(v + 2); _tris.Add(v + 3);
        }

        private void EndQuads(Mesh mesh)
        {
            mesh.Clear();
            mesh.SetVertices(_verts);
            mesh.SetUVs(0, _uvs);
            mesh.SetTriangles(_tris, 0);
            mesh.RecalculateBounds();
        }
    }
}
