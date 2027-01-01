using UnityEngine;
using UnityEngine.Rendering;

namespace CrimsonCampus
{
    /// <summary>
    /// Brume rasante de la map v2 : cimetiere et lisiere de la foret, nulle part ailleurs. Un seul mesh
    /// sous les tombes, les troncs, les personnages et les zones de danger. Elle s'ecarte devant le vampire,
    /// garde un sillage qui se referme lentement, et ne l'entoure jamais.
    /// </summary>
    internal sealed class CampusLowMist
    {
        private const string ShaderPath = "GothicArt/Shaders/CampusLowMist";
        private const string NoisePath = "World/V2/brume_sol";
        private const int Order = -9973;          // au-dessus des sols et flaques, sous les ombres (-9971) et les dangers
        private const int MaxClear = 14;          // comme MAX_CLEAR dans le shader
        private const int TrailCount = 9;
        private const float TrailStep = 0.75f;
        private const float TrailLife = 3.4f;
        private const float ClearRadius = 2.9f;   // espace net autour du vampire
        private const float WalkerRadius = 1.1f;
        private const float Strength = 0.56f;
        private const float EdgeDepth = 10f;      // au-dela, la lisiere ne se voit plus
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        // CampusLowMist.shader : portee maximale du bruit du cimetiere = 1,3 + 6 / 2.
        private const float GraveMargin = 4.4f;
#else
        private const float GraveMargin = 3f;
#endif

        internal static readonly Rect Grave = new Rect(1.6f, 21.6f, 15.6f, 12.4f);
        private static readonly Color NightTint = new Color(0.60f, 0.64f, 0.98f, 1f);
        private static readonly Color BloodTint = new Color(0.86f, 0.30f, 0.46f, 1f);

        private static class Props
        {
            public static readonly int World = Shader.PropertyToID("_World");
            public static readonly int Grave = Shader.PropertyToID("_Grave");
            public static readonly int Clear = Shader.PropertyToID("_Clear");
            public static readonly int Count = Shader.PropertyToID("_ClearCount");
        }

        private struct TrailPoint
        {
            public Vector2 Pos;
            public float Age;
        }

        private readonly Vector4[] _clear = new Vector4[MaxClear];
        private readonly TrailPoint[] _trail = new TrailPoint[TrailCount];
        private int _trailHead;
        private GameObject _go;
        private Mesh _mesh;
        private Material _mat;
        private bool _failed;
        private float _time;
        private float _show;

        public void Tick(float dt, Vector2 camera, Vector2 viewHalf, DecorMover[] movers, int moverCount, float bloodMoon, float rain, bool hidden)
        {
            float target = hidden || CrimsonVfxSettings.VfxLevel <= CrimsonVfxSettings.LevelOff ? 0f : 1f;
            _show = Mathf.MoveTowards(_show, target, dt * 0.8f);
            _time += dt * (1f + 0.5f * rain);
            UpdateTrail(dt, movers, moverCount);
            if (_show <= 0.001f || !IsZoneInView(camera, viewHalf) || !EnsureCreated())
            {
                Hide();
                return;
            }

            int count = 0;
            bool low = CrimsonVfxSettings.VfxLevel == CrimsonVfxSettings.LevelLow;
            if (moverCount > 0 && movers[0].IsVampire)
                _clear[count++] = new Vector4(movers[0].Pos.x, movers[0].Pos.y + 0.25f, ClearRadius, 1f);
            for (int i = 0; i < TrailCount && !low; i++)
            {
                TrailPoint p = _trail[i];
                if (p.Age >= TrailLife) continue;
                float left = 1f - p.Age / TrailLife;
                _clear[count++] = new Vector4(p.Pos.x, p.Pos.y + 0.25f, ClearRadius * (0.35f + 0.60f * left), left * left * (3f - 2f * left));
            }
            // Les ennemis marchent devant la brume ; elle s'ouvre un peu sous leurs pieds
            for (int i = 0; i < moverCount && count < MaxClear; i++)
            {
                if (!movers[i].IsEnemy || !InView(movers[i].Pos, camera, viewHalf)) continue;
                _clear[count++] = new Vector4(movers[i].Pos.x, movers[i].Pos.y + 0.1f, WalkerRadius, 0.75f);
            }
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            // Une entree coute une distance et deux courbes par fragment de brume.
            // Meme le souffle le plus lointain doit croiser a la fois la vue et une nappe.
            int kept = 0;
            for (int i = 0; i < count; i++)
            {
                Vector4 p = _clear[i];
                float reach = p.z * 1.9f + 0.3f; // deplacement maximal du shader, bruit et arrondi compris
                if (Mathf.Abs(p.x - camera.x) > viewHalf.x + reach + 1f
                    || Mathf.Abs(p.y - camera.y) > viewHalf.y + reach + 1f) continue;
                if (!IsZoneInView(new Vector2(p.x, p.y), new Vector2(reach, reach))) continue;
                _clear[kept++] = p;
            }
            count = kept;
#endif

            float alpha = Strength * _show * (low ? 0.75f : 1f) * (1f - 0.35f * rain) * (1f - 0.35f * bloodMoon); // l'averse la plaque au sol
            Color tint = Color.Lerp(NightTint, BloodTint, bloodMoon * 0.8f);
            _mat.color = new Color(tint.r, tint.g, tint.b, alpha);
            _mat.SetVector(Props.World, new Vector4(WorldConfig.WorldW, WorldConfig.WorldH, _time, EnvArtV2.Ppu));
            if (count > 0) _mat.SetVectorArray(Props.Clear, _clear);
            _mat.SetFloat(Props.Count, count);
#if UNITY_EDITOR || (!UNITY_ANDROID && !UNITY_IOS)
            _go.transform.position = new Vector3(camera.x, camera.y, 0f);
            _go.transform.localScale = new Vector3(viewHalf.x * 2f + 2f, viewHalf.y * 2f + 2f, 1f);
#endif
            if (!_go.activeSelf) _go.SetActive(true);
        }

        private void UpdateTrail(float dt, DecorMover[] movers, int moverCount)
        {
            for (int i = 0; i < TrailCount; i++) _trail[i].Age += dt;
            if (moverCount == 0 || !movers[0].IsVampire) return;
            Vector2 pos = movers[0].Pos;
            Vector2 last = _trail[_trailHead].Pos;
            if ((pos - last).sqrMagnitude < TrailStep * TrailStep)
            {
                _trail[_trailHead].Age = 0f; // le dernier point reste ouvert tant qu'il est la
                return;
            }
            _trailHead = (_trailHead + 1) % TrailCount;
            _trail[_trailHead].Pos = pos;
            _trail[_trailHead].Age = 0f;
        }

        private static bool IsZoneInView(Vector2 camera, Vector2 half)
        {
            if (camera.x - half.x < EdgeDepth || camera.x + half.x > WorldConfig.WorldW - EdgeDepth) return true;
            if (camera.y - half.y < EdgeDepth || camera.y + half.y > WorldConfig.WorldH - EdgeDepth) return true;
            return camera.x - half.x < Grave.xMax + GraveMargin && Mathf.Abs(camera.y - Grave.center.y) < half.y + Grave.height * 0.5f + GraveMargin;
        }

        private static bool InView(Vector2 p, Vector2 camera, Vector2 half)
        {
            return Mathf.Abs(p.x - camera.x) < half.x + 2f && Mathf.Abs(p.y - camera.y) < half.y + 2f;
        }

        private bool EnsureCreated()
        {
            if (_go != null) return true;
            if (_failed) return false;
            _failed = true;
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return false;
            Shader shader = Resources.Load<Shader>(ShaderPath);
            Texture2D noise = PixelArtCache.LoadArtTex(NoisePath);
            if (shader == null || !shader.isSupported || noise == null)
            {
                Debug.LogWarning("[CampusLowMist] shader ou bruit absent : pas de brume basse");
                return false;
            }
            noise.wrapMode = TextureWrapMode.Repeat;
            noise.filterMode = FilterMode.Bilinear;
            _mat = new Material(shader) { name = "CampusLowMist", hideFlags = HideFlags.HideAndDontSave, mainTexture = noise };
            _mat.SetVector(Props.Grave, new Vector4(Grave.center.x, Grave.center.y, Grave.width * 0.5f, Grave.height * 0.5f));

            _mesh = new Mesh { name = "CampusLowMist", hideFlags = HideFlags.HideAndDontSave };
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            BuildMistBands();
#else
            _mesh.vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) };
            _mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
#endif
            _mesh.RecalculateBounds();

            _go = new GameObject("CampusLowMist");
            _go.AddComponent<MeshFilter>().sharedMesh = _mesh;
            MeshRenderer mr = _go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _mat;
            mr.sortingOrder = Order;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            _failed = false;
            return true;
        }

#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        private void BuildMistBands()
        {
            // Quatre lisieres et le debordement du cimetiere, sans recouvrement.
            // Le centre du campus ne lance jamais le shader, meme en vue large.
            const float edge = EdgeDepth + 0.1f;
            const float right = WorldConfig.WorldW - edge, top = WorldConfig.WorldH - edge;
            const float outside = WorldConfig.WorldW; // marge pour la vue d'ensemble
            var vertices = new Vector3[5 * 4];
            var triangles = new int[5 * 6];
            AddBand(0, -outside, -outside, WorldConfig.WorldW + outside, edge);
            AddBand(1, -outside, top, WorldConfig.WorldW + outside, WorldConfig.WorldH + outside);
            AddBand(2, -outside, edge, edge, top);
            AddBand(3, right, edge, WorldConfig.WorldW + outside, top);
            AddBand(4, edge, Grave.yMin - GraveMargin, Grave.xMax + GraveMargin, Grave.yMax + GraveMargin);
            _mesh.vertices = vertices;
            _mesh.triangles = triangles;

            void AddBand(int index, float x0, float y0, float x1, float y1)
            {
                int v = index * 4, t = index * 6;
                vertices[v] = new Vector3(x0, y0);
                vertices[v + 1] = new Vector3(x1, y0);
                vertices[v + 2] = new Vector3(x1, y1);
                vertices[v + 3] = new Vector3(x0, y1);
                triangles[t] = triangles[t + 3] = v;
                triangles[t + 1] = v + 1;
                triangles[t + 2] = triangles[t + 4] = v + 2;
                triangles[t + 5] = v + 3;
            }
        }
#endif

        public void Hide()
        {
            if (_go != null && _go.activeSelf) _go.SetActive(false);
        }

        /// <summary>Nouvelle run ou nouvelle carte : plus aucun sillage.</summary>
        public void Reset()
        {
            for (int i = 0; i < TrailCount; i++) _trail[i].Age = TrailLife;
            Hide();
        }

        public void Dispose()
        {
            if (_go != null) Object.Destroy(_go);
            if (_mesh != null) Object.Destroy(_mesh);
            if (_mat != null) Object.Destroy(_mat);
            _go = null;
            _mesh = null;
            _mat = null;
        }
    }
}
