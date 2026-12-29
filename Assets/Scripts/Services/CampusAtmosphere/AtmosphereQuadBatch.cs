using UnityEngine;
using UnityEngine.Rendering;

namespace CrimsonCampus
{
    /// <summary>
    /// Beaucoup de petites images d'une meme planche World/V2 en un seul mesh, donc un seul appel de dessin.
    /// Usage a chaque image : Begin, Add..., End. Tableaux fixes, zero allocation ; quads en trop ignores.
    /// </summary>
    internal sealed class AtmosphereQuadBatch
    {
        private const string ShaderPath = "GothicArt/Shaders/CampusAtmosphereQuad";
        private const float ScreenLinearExponent = 1.6f; // comme les halos : force percue proche du mode Gamma

        // Classe imbriquee : lue a la creation, jamais depuis le constructeur du MonoBehaviour
        private static class Props
        {
            public static readonly int Screen = Shader.PropertyToID("_Screen");
            public static readonly int Gamma = Shader.PropertyToID("_Gamma");
            public static readonly int SrcBlend = Shader.PropertyToID("_SrcBlend");
            public static readonly int DstBlend = Shader.PropertyToID("_DstBlend");
        }

        private static readonly Bounds Endless = new Bounds(Vector3.zero, new Vector3(20000f, 20000f, 20000f));

        private Vector3[] _pos;
        private Vector2[] _uv;
        private Color32[] _color;
        private Vector4[] _frames; // u min, v min, u max, v max
        private GameObject _go;
        private Mesh _mesh;
        private Material _mat;
        private int _capacity;
        private int _count;
        private int _drawn;

        public bool Ready => _go != null && _mat != null;
        public int FrameCount => _frames != null ? _frames.Length : 0;

        /// <summary>
        /// asset = image du catalogue EnvArtV2, ou null pour un aplat. screen = lumiere additive douce.
        /// Renvoie faux si le PNG ou le shader manque : l'effet n'existe pas, rien d'autre ne change.
        /// </summary>
        public bool Create(Transform host, string name, string asset, int capacity, int order, bool screen, bool smooth)
        {
            if (Ready) return true;
            if (host == null || capacity <= 0 || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return false;
            Shader shader = Resources.Load<Shader>(ShaderPath);
            if (shader == null || !shader.isSupported) return false;

            Texture2D tex = Texture2D.whiteTexture;
            if (asset == null)
            {
                _frames = new[] { new Vector4(0.25f, 0.25f, 0.75f, 0.75f) };
            }
            else
            {
                Sprite[] sprites = EnvArtV2.GetFrames(asset);
                if (sprites == null) return false;
                tex = sprites[0].texture;
                if (smooth) tex.filterMode = FilterMode.Bilinear;
                _frames = new Vector4[sprites.Length];
                for (int i = 0; i < sprites.Length; i++)
                {
                    Rect r = sprites[i].rect;
                    _frames[i] = new Vector4(r.xMin / tex.width, r.yMin / tex.height, r.xMax / tex.width, r.yMax / tex.height);
                }
            }

            _capacity = capacity;
            _pos = new Vector3[capacity * 4];
            _uv = new Vector2[capacity * 4];
            _color = new Color32[capacity * 4];

            _mat = new Material(shader) { name = name + "Mat", hideFlags = HideFlags.HideAndDontSave };
            _mat.mainTexture = tex;
            _mat.SetFloat(Props.Screen, screen ? 1f : 0f);
            _mat.SetFloat(Props.Gamma, screen && QualitySettings.activeColorSpace == ColorSpace.Linear ? ScreenLinearExponent : 1f);
            _mat.SetFloat(Props.SrcBlend, (float)(screen ? BlendMode.One : BlendMode.SrcAlpha));
            _mat.SetFloat(Props.DstBlend, (float)(screen ? BlendMode.OneMinusSrcColor : BlendMode.OneMinusSrcAlpha));

            _mesh = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave };
            _mesh.MarkDynamic();
            int[] triangles = new int[capacity * 6];
            for (int q = 0; q < capacity; q++)
            {
                int v = q * 4;
                int t = q * 6;
                triangles[t] = v;
                triangles[t + 1] = v + 1;
                triangles[t + 2] = v + 2;
                triangles[t + 3] = v;
                triangles[t + 4] = v + 2;
                triangles[t + 5] = v + 3;
            }
            _mesh.SetVertices(_pos);
            _mesh.SetUVs(0, _uv);
            _mesh.SetColors(_color);
            _mesh.SetTriangles(triangles, 0, false);
            _mesh.bounds = Endless;

            _go = new GameObject(name);
            _go.transform.SetParent(host, false);
            _go.AddComponent<MeshFilter>().sharedMesh = _mesh;
            MeshRenderer mr = _go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _mat;
            mr.sortingOrder = order;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            mr.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            mr.allowOcclusionWhenDynamic = false;
            _go.SetActive(false);
            return true;
        }

        public void Begin()
        {
            _count = 0;
        }

        /// <summary>Quad droit, pivot au centre.</summary>
        public void Add(int frame, float x, float y, float w, float h, Color32 color)
        {
            Add(frame, x, y, w, h, 1f, 0f, 0.5f, 0.5f, color, false);
        }

        /// <summary>w, h = taille de la case en unites ; cos, sin = rotation ; px, py = pivot de 0 a 1 depuis le bas gauche.</summary>
        public void Add(int frame, float x, float y, float w, float h, float cos, float sin, float px, float py, Color32 color, bool flip)
        {
            if (_count >= _capacity || color.a == 0 || _frames == null) return;
            Vector4 uv = _frames[Mathf.Clamp(frame, 0, _frames.Length - 1)];
            float u0 = flip ? uv.z : uv.x;
            float u1 = flip ? uv.x : uv.z;
            float x0 = -px * w;
            float x1 = x0 + w;
            float y0 = -py * h;
            float y1 = y0 + h;

            int v = _count++ * 4;
            _pos[v] = new Vector3(x + x0 * cos - y0 * sin, y + x0 * sin + y0 * cos, 0f);
            _pos[v + 1] = new Vector3(x + x1 * cos - y0 * sin, y + x1 * sin + y0 * cos, 0f);
            _pos[v + 2] = new Vector3(x + x1 * cos - y1 * sin, y + x1 * sin + y1 * cos, 0f);
            _pos[v + 3] = new Vector3(x + x0 * cos - y1 * sin, y + x0 * sin + y1 * cos, 0f);
            _uv[v] = new Vector2(u0, uv.y);
            _uv[v + 1] = new Vector2(u1, uv.y);
            _uv[v + 2] = new Vector2(u1, uv.w);
            _uv[v + 3] = new Vector2(u0, uv.w);
            _color[v] = color;
            _color[v + 1] = color;
            _color[v + 2] = color;
            _color[v + 3] = color;
        }

        public void End()
        {
            if (!Ready) return;
            if (_count == 0)
            {
                Hide();
                return;
            }
            // Quads de l'image precedente devenus inutiles : surface nulle, aucun pixel dessine
            for (int v = _count * 4; v < _drawn * 4; v++) _pos[v] = Vector3.zero;
            _drawn = _count;
            _mesh.SetVertices(_pos);
            _mesh.SetUVs(0, _uv);
            _mesh.SetColors(_color);
            _mesh.bounds = Endless;
            if (!_go.activeSelf) _go.SetActive(true);
        }

        public void Hide()
        {
            if (_go != null && _go.activeSelf) _go.SetActive(false);
        }

        public void Dispose()
        {
            DestroyObject(_go);
            DestroyObject(_mesh);
            DestroyObject(_mat);
            _go = null;
            _mesh = null;
            _mat = null;
            _drawn = 0;
        }

        /// <summary>Couleur prete pour Add : teinte partagee, transparence propre au quad.</summary>
        public static Color32 Tint(Color c, float alpha)
        {
            return new Color32(ToByte(c.r), ToByte(c.g), ToByte(c.b), ToByte(alpha));
        }

        private static byte ToByte(float v)
        {
            return (byte)(Mathf.Clamp01(v) * 255f + 0.5f);
        }

        private static void DestroyObject(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Object.Destroy(obj);
            else Object.DestroyImmediate(obj);
        }
    }
}
