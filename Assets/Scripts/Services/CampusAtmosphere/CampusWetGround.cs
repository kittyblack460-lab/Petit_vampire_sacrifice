using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CrimsonCampus
{
    /// <summary>
    /// Sol mouille : pendant la pluie, les images du sol prennent un materiau qui les fonce, fait briller les aretes
    /// et etire sous chaque lumiere une trainee cassee par les joints ; quelques flaques se remplissent, puis tout seche.
    /// A sec, chaque image a son materiau d'origine : le jeu est exactement comme sans ce service.
    /// Le monde (sols, lumieres, flaques) est declare par CrimsonCampusManager.WetGround.cs. Zero allocation par image.
    /// </summary>
    internal sealed class CampusWetGround
    {
        // ---- Reglages d'image -------------------------------------------------------------------------
        /// <summary>Secondes pour tremper un sol sec, puis pour le secher ; les flaques partent en dernier.</summary>
        private const float SoakSeconds = 12f, DrySeconds = 34f, FillSeconds = 15f, DrainSeconds = 46f;
        /// <summary>Densite de pluie (AtmosphereWeatherService) a partir de laquelle le sol est tout a fait trempe.</summary>
        private const float FullRain = 0.52f;
        private const float DuelFadeSeconds = 1f;
        private const float RipplesPerPuddle = 2.6f;

        private const int MaxSources = 16;       // comme WET_SOURCES dans CampusWet.cginc
        private const int MaxActors = 8;
        private const int PuddleOrder = -9985;   // sur les paves (-9986), sous les decors plats (-9983) et toutes les zones de danger
        private const int ActorOrder = -9984;
        private const float ActorAlpha = 0.62f;
        private const float ActorHeight = 1.9f;
        private const string ShaderFolder = "GothicArt/Shaders/";

        // Classe imbriquee : lue au premier usage, jamais depuis le constructeur du MonoBehaviour
        private static class Props
        {
            public static readonly int State = Shader.PropertyToID("_WetState");
            public static readonly int Rain = Shader.PropertyToID("_WetRain");
            public static readonly int SrcA = Shader.PropertyToID("_WetSrcA");
            public static readonly int SrcB = Shader.PropertyToID("_WetSrcB");
            public static readonly int Image = Shader.PropertyToID("_WetImage");
            public static readonly int ImageRect = Shader.PropertyToID("_WetImageRect");
            public static readonly int ImageUv = Shader.PropertyToID("_WetImageUv");
            public static readonly int ImageColor = Shader.PropertyToID("_WetImageColor");
            public static readonly int Stone = Shader.PropertyToID("_Stone");
            public static readonly int Mossy = Shader.PropertyToID("_Mossy");
            public static readonly int Levels = Shader.PropertyToID("_Levels");
        }

        private struct Source
        {
            public Vector2 Top;
            public float HalfWidth, Length, Heart, Strength;
            public Color Color;
        }

        private struct Surface
        {
            public SpriteRenderer Sr;
            public Material Dry, Wet;
        }

        private readonly List<Surface> _surfaces = new List<Surface>(512);
        private readonly List<Source> _sources = new List<Source>(64);
        private readonly List<PuddleAnchor> _puddles = new List<PuddleAnchor>(24);
        private readonly List<int> _visiblePuddles = new List<int>(24);
        private readonly Dictionary<(Vector4, Texture2D), Material> _stoneMats = new Dictionary<(Vector4, Texture2D), Material>();
        private readonly Dictionary<Texture2D, Material> _soilReliefMats = new Dictionary<Texture2D, Material>();
        private readonly Vector4[] _srcA = new Vector4[MaxSources];
        private readonly Vector4[] _srcB = new Vector4[MaxSources];
        private readonly float[] _srcScore = new float[MaxSources];
        private readonly SpriteRenderer[] _actors = new SpriteRenderer[MaxActors];

        private Shader _groundShader, _puddleShader, _actorShader;
        private Material _soilMat, _puddleMat, _actorMat;
        private GameObject _puddleGo;
        private Mesh _puddleMesh;
        private Transform _host;
        private bool _shadersTried, _ready, _applied;
        private float _wet, _fill, _blood, _time, _rippleAccum;
        private int _actorCount, _actorsShown;

        private Sprite _image;
        private Vector2 _imagePos, _imageSize;
        private Color _imageColor;
        private float _imageStrength;

        /// <summary>Films de comparaison : a faux, le sol reste sec quelle que soit la pluie.</summary>
        public bool Enabled { get; set; } = true;

        /// <summary>0 = sec, 1 = trempe.</summary>
        public float Wetness => _wet;

        // =====================================================================
        // DECLARATION DU MONDE
        // =====================================================================
        public bool Prepare(Transform host)
        {
            _host = host;
            if (_shadersTried) return _ready;
            _shadersTried = true;
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return false;
            _groundShader = Resources.Load<Shader>(ShaderFolder + "CampusWetGround");
            _puddleShader = Resources.Load<Shader>(ShaderFolder + "CampusWetPuddle");
            _actorShader = Resources.Load<Shader>(ShaderFolder + "CampusWetActor");
            _ready = IsUsable(_groundShader) && IsUsable(_puddleShader) && IsUsable(_actorShader);
            if (!_ready)
            {
                Debug.LogWarning("[CampusWetGround] shader absent ou refuse : le sol reste sec");
                return false;
            }
            _soilMat = CampusGroundRelief.MakeGroundMaterial(_groundShader, "WetSoil");
            _soilMat.SetFloat(Props.Stone, 0f);
            _puddleMat = NewMaterial(_puddleShader, "WetPuddles");
            _actorMat = NewMaterial(_actorShader, "WetActors");
            return true;
        }

        private static bool IsUsable(Shader s) => s != null && s.isSupported;

        private static Material NewMaterial(Shader shader, string name)
        {
            return new Material(shader) { name = name, hideFlags = HideFlags.HideAndDontSave };
        }

        /// <summary>Herbe et terre : seulement un peu plus sombres sous la pluie.</summary>
        public void AddSoil(SpriteRenderer sr)
        {
            if (!_ready) return;
            Texture2D relief = EnvArtV2.GetReliefMap(sr.sprite);
            Material mat = _soilMat;
            if (relief != null && !_soilReliefMats.TryGetValue(relief, out mat))
            {
                mat = CampusGroundRelief.MakeGroundMaterial(_groundShader, "WetSoil_" + relief.name);
                mat.SetFloat(Props.Stone, 0f);
                mat.SetTexture(CampusGroundRelief.ReliefMap, relief);
                _soilReliefMats[relief] = mat;
            }
            AddSurface(sr, mat);
        }

        /// <summary>
        /// Pierre. levels = luminance (0 a 1) des joints, des faces, puis du debut et de la fin des aretes claires ;
        /// mossy : les pixels verts de l'image sont de l'herbe.
        /// </summary>
        public void AddStone(SpriteRenderer sr, Vector4 levels, bool mossy)
        {
            if (!_ready) return;
            Texture2D relief = EnvArtV2.GetReliefMap(sr.sprite);
            (Vector4, Texture2D) key = (mossy ? levels : levels + new Vector4(10f, 0f, 0f, 0f), relief);
            if (!_stoneMats.TryGetValue(key, out Material mat))
            {
                mat = CampusGroundRelief.MakeGroundMaterial(_groundShader, "WetStone");
                mat.SetVector(Props.Levels, levels);
                mat.SetFloat(Props.Mossy, mossy ? 1f : 0f);
                if (relief != null) mat.SetTexture(CampusGroundRelief.ReliefMap, relief);
                _stoneMats[key] = mat;
            }
            AddSurface(sr, mat);
        }

        private void AddSurface(SpriteRenderer sr, Material wet)
        {
            if (!_ready || sr == null) return;
            _surfaces.Add(new Surface { Sr = sr, Dry = sr.sharedMaterial, Wet = wet });
            if (_applied) sr.sharedMaterial = wet;
        }

        /// <summary>
        /// Trainee de lumiere vers le bas de l'ecran. top = pied de la lampe ou du mur ; heart = endroit le plus vif, de 0 a 1.
        /// Renvoie son indice pour SetStrength, valable jusqu'a PrepareWorldRebuild.
        /// </summary>
        public int AddReflection(Vector2 top, float halfWidth, float length, Color color, float strength, float heart = 0.35f)
        {
            _sources.Add(new Source
            {
                Top = top, HalfWidth = Mathf.Max(0.03f, halfWidth), Length = Mathf.Max(0.2f, length),
                Heart = Mathf.Clamp(heart, 0.05f, 0.9f), Color = color, Strength = strength
            });
            return _sources.Count - 1;
        }

        public void SetReflection(int id, Color color, float strength)
        {
            if (id < 0 || id >= _sources.Count) return;
            Source s = _sources[id];
            s.Color = color;
            s.Strength = strength;
            _sources[id] = s;
        }

        /// <summary>
        /// Une grande image (la lune) refletee dans toute la pierre et les flaques. center et size en unites du monde ;
        /// l'image est retournee toute seule. strength 0 ou image null = plus de reflet. A rappeler si elle bouge.
        /// </summary>
        public void SetReflectedImage(Sprite image, Vector2 center, Vector2 size, Color color, float strength)
        {
            _image = image;
            _imagePos = center;
            _imageSize = size;
            _imageColor = color;
            _imageStrength = image != null ? Mathf.Clamp(strength, 0f, 2f) : 0f;
        }

        /// <summary>Flaques de la carte, toutes dans un seul mesh fixe.</summary>
        public void SetPuddles(List<PuddleAnchor> puddles)
        {
            _puddles.Clear();
            if (!_ready || puddles.Count == 0) return;
            _puddles.AddRange(puddles);
            Vector3[] pos = new Vector3[puddles.Count * 4];
            Vector4[] shape = new Vector4[pos.Length];
            int[] tris = new int[puddles.Count * 6];
            for (int i = 0; i < puddles.Count; i++)
            {
                PuddleAnchor p = puddles[i];
                float w = p.RadiusX * 1.45f, h = p.RadiusY * 1.45f;
                int v = i * 4, t = i * 6;
                pos[v] = new Vector3(p.Pos.x - w, p.Pos.y - h, 0f);
                pos[v + 1] = new Vector3(p.Pos.x + w, p.Pos.y - h, 0f);
                pos[v + 2] = new Vector3(p.Pos.x + w, p.Pos.y + h, 0f);
                pos[v + 3] = new Vector3(p.Pos.x - w, p.Pos.y + h, 0f);
                for (int k = 0; k < 4; k++) shape[v + k] = new Vector4(p.Pos.x, p.Pos.y, p.RadiusX, p.RadiusY);
                tris[t] = v; tris[t + 1] = v + 1; tris[t + 2] = v + 2;
                tris[t + 3] = v; tris[t + 4] = v + 2; tris[t + 5] = v + 3;
            }
            if (_puddleGo == null)
            {
                _puddleMesh = new Mesh { name = "WetPuddles", hideFlags = HideFlags.HideAndDontSave };
                _puddleGo = new GameObject("WetPuddles");
                _puddleGo.transform.SetParent(_host, false);
                _puddleGo.AddComponent<MeshFilter>().sharedMesh = _puddleMesh;
                MeshRenderer mr = _puddleGo.AddComponent<MeshRenderer>();
                mr.sharedMaterial = _puddleMat;
                mr.sortingOrder = PuddleOrder;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.lightProbeUsage = LightProbeUsage.Off;
                mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                _puddleGo.SetActive(false);
            }
            _puddleMesh.Clear();
            _puddleMesh.vertices = pos;
            _puddleMesh.SetUVs(0, shape);
            _puddleMesh.triangles = tris;
            _puddleMesh.RecalculateBounds();
        }

        /// <summary>La carte va etre reconstruite : ses images, ses lumieres et ses flaques disparaissent. L'humidite reste.</summary>
        public void PrepareWorldRebuild()
        {
            Apply(false); // les images qui survivraient gardent leur materiau d'origine
            _surfaces.Clear();
            _sources.Clear();
            _puddles.Clear();
            if (_puddleGo != null) _puddleGo.SetActive(false);
            HideActors();
        }

        // =====================================================================
        // CHAQUE IMAGE
        // =====================================================================
        /// <summary>Force l'humidite : 0 = sec tout de suite (nouvelle partie), 1 = trempe (films).</summary>
        public void SetWetness(float wet)
        {
            _wet = _fill = Enabled ? Mathf.Clamp01(wet) : 0f;
            if (_wet <= 0f) HideAll();
        }

        public void Tick(float dt, Vector2 camera, Vector2 viewHalf, in AtmosphereFrameState frame, AtmosphereWeatherService weather)
        {
            if (!_ready || _surfaces.Count == 0) return;
            bool off = !Enabled || CrimsonVfxSettings.VfxLevel <= CrimsonVfxSettings.LevelOff;
            dt = Mathf.Min(dt, 0.1f);
            float rain = weather.CurrentRainDensity;
            if (frame.MorganaDuelActive || off)
            {
                // Le duel garde son image : le sol seche avant qu'il ne commence vraiment
                _wet = Mathf.MoveTowards(_wet, 0f, dt / DuelFadeSeconds);
                _fill = Mathf.MoveTowards(_fill, 0f, dt / DuelFadeSeconds);
            }
            else
            {
                float target = Mathf.Clamp01(rain / FullRain);
                _wet = Mathf.MoveTowards(_wet, target, dt / (target > _wet ? SoakSeconds : DrySeconds));
                float fillTarget = Mathf.Clamp01((target - 0.25f) / 0.6f);
                _fill = Mathf.MoveTowards(_fill, fillTarget, dt / (fillTarget > _fill ? FillSeconds : DrainSeconds));
            }
            weather.RainPuddleFill = _fill;
            if (_wet <= 0f && _fill <= 0f)
            {
                HideAll();
                return;
            }

            _time = Mathf.Repeat(_time + dt, 600f);
            _blood = Mathf.MoveTowards(_blood, weather.BloodRainBlend, dt * 0.8f);
            Apply(true);
            if (_puddleGo != null) _puddleGo.SetActive(_puddles.Count > 0 && _fill > 0.01f);

            bool lights = CrimsonVfxSettings.VfxLevel > CrimsonVfxSettings.LevelLow;
            int count = lights ? CollectSources(camera, viewHalf) : 0;
            // Les flaques renvoient encore la lumiere quand la pierre est deja seche
            float shine = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Mathf.Max(_wet, _fill * 0.8f) - 0.22f) / 0.6f));
            bool image = lights && _image != null && _imageStrength > 0.001f;
            Shader.SetGlobalVector(Props.State, new Vector4(Mathf.SmoothStep(0f, 1f, _wet), shine, _time, _blood));
            Shader.SetGlobalVector(Props.Rain, new Vector4(Mathf.Clamp01(rain / FullRain), count, Mathf.SmoothStep(0f, 1f, _fill), image ? 1f : 0f));
            Shader.SetGlobalVectorArray(Props.SrcA, _srcA);
            Shader.SetGlobalVectorArray(Props.SrcB, _srcB);
            if (image) PushImage();
            SpawnRipples(dt, camera, viewHalf, rain, weather);
        }

        private void PushImage()
        {
            Texture tex = _image.texture;
            Rect r = _image.rect;
            Shader.SetGlobalTexture(Props.Image, tex);
            Shader.SetGlobalVector(Props.ImageRect, new Vector4(_imagePos.x, _imagePos.y, Mathf.Max(0.01f, _imageSize.x * 0.5f), Mathf.Max(0.01f, _imageSize.y * 0.5f)));
            Shader.SetGlobalVector(Props.ImageUv, new Vector4(r.xMin / tex.width, r.yMin / tex.height, r.width / tex.width, r.height / tex.height));
            Shader.SetGlobalVector(Props.ImageColor, new Vector4(_imageColor.r, _imageColor.g, _imageColor.b, 1f) * _imageStrength);
        }

        /// <summary>Garde les trainees qui touchent la vue ; au-dela de MaxSources, les plus faibles sortent.</summary>
        private int CollectSources(Vector2 camera, Vector2 half)
        {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            // Chaque reflet est evalue pour chaque pixel de pierre et de flaque.
            int limit = CrimsonVfxSettings.VfxLevel == CrimsonVfxSettings.LevelHigh ? 10 : 6;
#else
            const int limit = MaxSources;
#endif
            int count = 0;
            for (int i = 0; i < _sources.Count; i++)
            {
                Source s = _sources[i];
                if (s.Strength <= 0.01f || Mathf.Abs(s.Top.x - camera.x) > half.x + s.HalfWidth * 3f) continue;
                if (s.Top.y < camera.y - half.y || s.Top.y - s.Length > camera.y + half.y) continue;
                int slot = count;
                if (count == limit)
                {
                    slot = 0;
                    for (int k = 1; k < limit; k++) if (_srcScore[k] < _srcScore[slot]) slot = k;
                    if (_srcScore[slot] >= s.Strength) continue;
                }
                else count++;
                _srcScore[slot] = s.Strength;
                _srcA[slot] = new Vector4(s.Top.x, s.Top.y, s.HalfWidth, s.Length);
                _srcB[slot] = new Vector4(s.Color.r * s.Strength, s.Color.g * s.Strength, s.Color.b * s.Strength, s.Heart);
            }
            return count;
        }

        // Ronds de gouttes reguliers, en plus de ceux des gouttes qui tombent vraiment dans l'eau
        private void SpawnRipples(float dt, Vector2 camera, Vector2 half, float rain, AtmosphereWeatherService weather)
        {
            if (rain < 0.05f || _fill < 0.35f) return;
            _visiblePuddles.Clear();
            for (int i = 0; i < _puddles.Count; i++)
            {
                Vector2 d = _puddles[i].Pos - camera;
                if (Mathf.Abs(d.x) < half.x + 1.5f && Mathf.Abs(d.y) < half.y + 1f) _visiblePuddles.Add(i);
            }
            if (_visiblePuddles.Count == 0) return;
            _rippleAccum = Mathf.Min(3f, _rippleAccum + dt * RipplesPerPuddle * _visiblePuddles.Count * Mathf.Clamp01(rain / FullRain) * CrimsonVfxSettings.ParticleScale);
            while (_rippleAccum >= 1f)
            {
                _rippleAccum -= 1f;
                PuddleAnchor p = _puddles[_visiblePuddles[Random.Range(0, _visiblePuddles.Count)]];
                float a = Random.Range(0f, Mathf.PI * 2f), r = Mathf.Sqrt(Random.value) * 0.50f * _fill;
                weather.SpawnRainRipple(p.Pos + new Vector2(Mathf.Cos(a) * p.RadiusX, Mathf.Sin(a) * p.RadiusY) * r);
            }
        }

        // =====================================================================
        // REFLETS DES PERSONNAGES, dans les flaques seulement
        // =====================================================================
        public bool WantsActors => _applied && _fill > 0.3f && _puddles.Count > 0;

        public void BeginActors() => _actorCount = 0;

        /// <summary>Ajoute le reflet d'un personnage s'il se tient au bord ou dans une flaque.</summary>
        public void AddActor(SpriteRenderer sr, Vector2 feet)
        {
            if (_actorCount >= MaxActors || sr == null || !sr.enabled || sr.sprite == null || !sr.gameObject.activeInHierarchy) return;
            float alpha = sr.color.a * ActorAlpha * Mathf.Clamp01((_fill - 0.3f) * 3f);
            if (alpha < 0.02f || !IsNearPuddle(feet)) return;

            int slot = _actorCount++;
            SpriteRenderer r = _actors[slot];
            if (r == null)
            {
                GameObject go = new GameObject("WetActor_" + slot);
                go.transform.SetParent(_host, false);
                r = go.AddComponent<SpriteRenderer>();
                r.sharedMaterial = _actorMat;
                r.sortingOrder = ActorOrder;
                _actors[slot] = r;
            }
            Vector3 from = sr.transform.position;
            r.sprite = sr.sprite;
            r.flipX = sr.flipX;
            r.flipY = true; // autour du pivot, donc autour des pieds
            r.color = new Color(1f, 1f, 1f, alpha);
            r.transform.position = new Vector3(from.x, feet.y * 2f - from.y, 0f);
            r.transform.localScale = sr.transform.lossyScale;
            if (!r.gameObject.activeSelf) r.gameObject.SetActive(true);
        }

        public void EndActors()
        {
            for (int i = _actorCount; i < _actorsShown; i++) if (_actors[i] != null) _actors[i].gameObject.SetActive(false);
            _actorsShown = _actorCount;
        }

        private bool IsNearPuddle(Vector2 feet)
        {
            for (int i = 0; i < _puddles.Count; i++)
            {
                PuddleAnchor p = _puddles[i];
                if (Mathf.Abs(feet.x - p.Pos.x) > p.RadiusX * 1.4f + 0.7f) continue;
                if (feet.y > p.Pos.y - p.RadiusY * 1.4f && feet.y - ActorHeight < p.Pos.y + p.RadiusY * 1.4f) return true;
            }
            return false;
        }

        private void HideActors()
        {
            _actorCount = 0;
            EndActors();
        }

        // =====================================================================
        // MATERIAUX
        // =====================================================================
        private void Apply(bool wet)
        {
            if (_applied == wet) return;
            _applied = wet;
            for (int i = 0; i < _surfaces.Count; i++)
            {
                Surface s = _surfaces[i];
                if (s.Sr != null) s.Sr.sharedMaterial = wet ? s.Wet : s.Dry;
            }
        }

        private void HideAll()
        {
            Apply(false);
            if (_puddleGo != null && _puddleGo.activeSelf) _puddleGo.SetActive(false);
            HideActors();
        }

        public void Dispose()
        {
            Apply(false);
            _surfaces.Clear();
            for (int i = 0; i < _actors.Length; i++) if (_actors[i] != null) Object.Destroy(_actors[i].gameObject);
            if (_puddleGo != null) Object.Destroy(_puddleGo);
            if (_puddleMesh != null) Object.Destroy(_puddleMesh);
            foreach (Material m in _stoneMats.Values) Object.Destroy(m);
            _stoneMats.Clear();
            foreach (Material m in _soilReliefMats.Values) Object.Destroy(m);
            _soilReliefMats.Clear();
            if (_soilMat != null) Object.Destroy(_soilMat);
            if (_puddleMat != null) Object.Destroy(_puddleMat);
            if (_actorMat != null) Object.Destroy(_actorMat);
            _ready = false;
        }
    }
}
