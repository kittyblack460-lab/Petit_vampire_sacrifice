using UnityEngine;
using UnityEngine.Rendering;

namespace CrimsonCampus
{
    /// <summary>
    /// Mise en scene de la nuit, sur le sol seulement : ombre qui laisse ressortir lampes, autel, personnages et zones
    /// de danger, puis Lune de Sang (reflet geant dans le sol mouille, reflets dans l'eau, nuees de chauves-souris).
    /// Rien ne passe devant un danger, sauf les nuees, qui s'ecartent du vampire et des monstres. Zero allocation par image.
    /// Eteint pendant le duel de Morgana, a l'ecran titre et dans les scenes scriptees.
    /// </summary>
    internal sealed partial class AtmosphereNightStage
    {
        // ---- Ordres d'affichage : l'autel est a -9979..-9974, les ombres a -9971, les dangers a partir de -9970 -------
        private const int GroundOrder = -9980;
        private const int MoonOrder = -9979;
        private const float LayerDepth = 0.5f; // a ordre egal, passe sous le reste

        // ---- Nuit calme : le sol, multiplie en plus de CampusLightLayer ---------------------------------
        private static readonly Color NightGround = new Color(0.70f, 0.64f, 0.76f, 1f);
        private static readonly Color NightLamp = new Color(1.50f, 1.16f, 0.62f, 1f);
        private static readonly Color NightEdge = new Color(0.36f, 0.33f, 0.46f, 1f);

        // ---- Lune de Sang ---------------------------------------------------------------------------------
        private static readonly Color BloodGround = new Color(0.80f, 0.30f, 0.34f, 1f);
        // Loin de la lune : rouge tres sombre, mais joints, bordures et herbe se devinent encore (il faut pouvoir fuir)
        private static readonly Color BloodFar = new Color(0.62f, 0.78f, 0.72f, 1f);
        private static readonly Color BloodLamp = new Color(1.42f, 1.16f, 0.50f, 1f);
        private static readonly Color BloodEdge = new Color(0.62f, 0.55f, 0.58f, 1f);
        /// <summary>Le monde retient son souffle juste avant que la lune ne perce.</summary>
        private static readonly Color HushGround = new Color(0.24f, 0.20f, 0.32f, 1f);

        private const float RiseSeconds = 1.9f;
        private const float SetSeconds = 1.9f;
        /// <summary>Rayon de la lune, en demi-hauteurs de vue.</summary>
        private const float MoonRadius = 0.80f;
        private const float SteadyCover = 0.72f;
        private const float PeakCover = 1f;

        private static class Props
        {
            public static readonly int View = Shader.PropertyToID("_View");
            public static readonly int LightTex = Shader.PropertyToID("_LightTex");
            public static readonly int Ambient = Shader.PropertyToID("_Ambient");
            public static readonly int Lamp = Shader.PropertyToID("_Lamp");
            public static readonly int Edge = Shader.PropertyToID("_Edge");
            public static readonly int Far = Shader.PropertyToID("_Far");
            public static readonly int Moon = Shader.PropertyToID("_Moon");
            public static readonly int Strength = Shader.PropertyToID("_Strength");
            public static readonly int Gamma = Shader.PropertyToID("_Gamma");
            public static readonly int Force = Shader.PropertyToID("_Force");
            public static readonly int Exponent = Shader.PropertyToID("_Exponent");
            public static readonly int WetTex = Shader.PropertyToID("_WetTex");
        }

        private readonly CampusLightLayer _light;
        private Transform _host;
        private Camera _cam;
        private Mesh _quad;
        private Material _groundMat, _moonMat;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        private bool _readsCoverage;
#endif
        private GameObject _groundGo, _moonGo;
        private Texture2D _wetTex;
        private bool _tried, _ready, _subscribed;

        private float _night;      // 0..1 : ombre de la nuit
        private float _blood;      // 0..1 : couleurs de la Lune de Sang
        private float _hush;       // 0..1 : souffle retenu de l'arrivee
        private float _moonTime = -1f; // secondes depuis l'arrivee, -1 = pas de lune
        private float _timeLeft = -1f;
        private float _time;
        private float _presence, _flare;
        private Vector2 _moonAt = new Vector2(1.6f, 1.5f); // en demi-hauteurs de vue depuis le centre

        public AtmosphereNightStage(CampusLightLayer light)
        {
            _light = light;
        }

        /// <summary>De 0 a 1 : le sol porte l'ombre, le voile sombre de l'ecran peut s'effacer et laisser voir les coins.</summary>
        public float Shade01 => Mathf.Max(_night, _blood);

        public void Tick(float dt, Vector2 camera, Vector2 viewHalf, in AtmosphereFrameState frame, Transform host)
        {
            _host = host;
            dt = Mathf.Clamp(dt, 0f, 0.1f);
            _time = Mathf.Repeat(_time + dt, 3600f);

            bool allowed = CrimsonVfxSettings.VfxLevel > CrimsonVfxSettings.LevelLow && !frame.Scripted && !frame.MorganaDuelActive;
            bool moon = allowed && frame.BloodFrenzyActive;
            if (!_ready && allowed) EnsureResources();

            // Sans la couche de lumiere (autres cartes), aucune lampe ne percerait l'ombre : le sol reste comme avant hors Lune de Sang
            float nightTarget = allowed && _light.Visible ? 1f : 0f;
            _night = Mathf.MoveTowards(_night, nightTarget, dt * 1.6f);
            TickMoon(dt, moon, frame.BloodMoonActive);
            TickWater(camera, viewHalf);
            TickBats(dt, camera, viewHalf, allowed);

            float shade = Mathf.Max(_night, _blood);
            bool show = _ready && shade > 0.002f;
            SetActive(_groundGo, show);
            SetActive(_moonGo, _ready && _presence > 0.004f);
            if (show) Subscribe();
            else Unsubscribe();
            if (!show) return;

            float dry = _light.Visible ? 1f : 0.62f; // autres cartes : ombre plus legere
            Color ground = Color.Lerp(Color.Lerp(NightGround, BloodGround, _blood), HushGround, _hush);
            _groundMat.SetColor(Props.Ambient, ground);
            _groundMat.SetColor(Props.Lamp, Color.Lerp(NightLamp, BloodLamp, _blood));
            _groundMat.SetColor(Props.Edge, Color.Lerp(NightEdge, BloodEdge, _blood));
            _groundMat.SetColor(Props.Far, BloodFar);
            _groundMat.SetFloat(Props.Strength, shade * dry);
        }

        // =====================================================================
        // LUNE : arrivee, derive lente, coucher
        // =====================================================================
        /// <summary>Secondes de Lune de Sang restantes, pour preparer le depart. Appele a chaque image de jeu.</summary>
        public void SetMoonTimeLeft(float seconds)
        {
            _timeLeft = seconds;
        }

        private void TickMoon(float dt, bool active, bool visible)
        {
            if (active)
            {
                if (_moonTime < 0f)
                {
                    _moonTime = 0f;
                    _waveTimer = 0.55f;
                    _waveIndex = 0;
                    _farewell = false;
                }
                _moonTime += dt;
            }
            if (!visible && active)
            {
                // Frenesie sans decor : ni lune, ni rouge, ni assombrissement ; seules les nuees gardent leur horloge
                _presence = _blood = _hush = _flare = 0f;
                return;
            }
            float rise = active ? Smooth(Mathf.Clamp01((_moonTime - 0.35f) / RiseSeconds)) : 0f;
            float set = active && _timeLeft >= 0f ? Smooth(1f - Mathf.Clamp01(_timeLeft / SetSeconds)) : 0f;
            float target = active ? rise * (1f - set) : 0f;
            _presence = active ? Mathf.MoveTowards(_presence, target, dt * 2.2f) : Mathf.MoveTowards(_presence, 0f, dt * 1.6f);
            if (!active && _presence <= 0.001f) _moonTime = -1f;

            _hush = active ? Bump(_moonTime, 0f, 0.45f, 1.25f) : Mathf.MoveTowards(_hush, 0f, dt * 2f);
            float bloodTarget = active ? Smooth(Mathf.Clamp01((_moonTime - 0.30f) / 1.2f)) * (1f - 0.55f * set) : 0f;
            _blood = Mathf.MoveTowards(_blood, bloodTarget, dt * (active ? 2.2f : 0.75f));
            _flare = active ? Bump(_moonTime, 0.9f, 1.9f, 4.6f) : 0f;
            if (!CrimsonVfxSettings.ScreenShakeEnabled) { _flare *= 0.4f; _hush *= 0.5f; } // confort : pas de bascule brutale

            // Elle entre par le coin d'ou vient la lumiere, traverse lentement le ciel, puis sort du cadre
            float drift = Mathf.Clamp01((_moonTime - 2f) / 15f);
            Vector2 rest = new Vector2(Mathf.Lerp(0.62f, -0.30f, drift), Mathf.Lerp(0.34f, 0.42f, drift));
            Vector2 at = Vector2.Lerp(new Vector2(1.75f, 1.45f), rest, rise);
            at = Vector2.Lerp(at, new Vector2(-1.55f, 1.35f), set);
            if (_moonTime >= 0f && active) _moonAt = at;
        }

        private static float Smooth(float t) => t * t * (3f - 2f * t);

        /// <summary>Monte de a jusqu'a b, redescend jusqu'a c.</summary>
        private static float Bump(float t, float a, float b, float c)
        {
            if (t <= a || t >= c) return 0f;
            return Smooth(t < b ? (t - a) / (b - a) : (c - t) / (c - b));
        }

        // =====================================================================
        // RENDU
        // =====================================================================
        private void OnCameraPreCull(Camera cam)
        {
            if (!_ready) return;
            if (_cam == null) _cam = Camera.main;
            if (cam == null || cam != _cam || !cam.orthographic)
            {
                _groundMat.SetFloat(Props.Strength, 0f);
                _moonMat.SetVector(Props.Force, Vector4.zero);
                return;
            }

            Vector3 c = cam.transform.position;
            float halfH = cam.orthographicSize;
            float over = CampusLightLayer.ViewScale;
            Vector4 view = new Vector4(c.x, c.y, halfH * cam.aspect * over, halfH * over);
            Vector2 moon = new Vector2(c.x, c.y) + _moonAt * halfH;

            Texture map = _light.LightMap;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            bool coverage = _light.HasCoverageMap;
            if (coverage != _readsCoverage)
            {
                if (coverage) _groundMat.EnableKeyword("CAMPUS_LIGHT_READ");
                else _groundMat.DisableKeyword("CAMPUS_LIGHT_READ");
                _readsCoverage = coverage;
            }
#endif
            _groundMat.SetTexture(Props.LightTex, map != null ? map : Texture2D.blackTexture);
            _groundMat.SetVector(Props.View, view);
            _groundMat.SetVector(Props.Moon, new Vector4(moon.x, moon.y, halfH * 1.55f, _blood));

            _moonMat.SetVector(Props.View, view);
            float ripple = 0.040f + 0.16f * (1f - _presence);
            _moonMat.SetVector(Props.Moon, new Vector4(moon.x, moon.y, halfH * MoonRadius * (1f + 0.10f * _flare), ripple));
            float cover = Mathf.Lerp(SteadyCover, PeakCover, _flare) * _presence;
            _moonMat.SetVector(Props.Force, new Vector4(cover, Mathf.Lerp(0.42f, 0.80f, _flare), Mathf.Lerp(0.16f, 0.42f, _flare) * _presence, _time));
        }

        private void EnsureResources()
        {
            if (_tried || _host == null) return;
            _tried = true;
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            Shader ground = Resources.Load<Shader>("GothicArt/Shaders/CampusNightGround");
            Shader reflection = Resources.Load<Shader>("GothicArt/Shaders/CampusMoonReflection");
            Sprite moon = EnvArtV2.Get("lune_sang");
            if (ground == null || reflection == null || moon == null || !ground.isSupported || !reflection.isSupported) return;

            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            _groundMat = new Material(ground) { name = "CampusNightGroundMat", hideFlags = HideFlags.HideAndDontSave };
            _groundMat.SetFloat(Props.Gamma, linear ? 2.2f : 1f);
            _moonMat = new Material(reflection) { name = "CampusMoonReflectionMat", hideFlags = HideFlags.HideAndDontSave };
            _moonMat.SetFloat(Props.Exponent, linear ? 2.2f : 1f);
            _moonMat.mainTexture = moon.texture;
            _wetTex = CreateWetTexture();
            _moonMat.SetTexture(Props.WetTex, _wetTex);

            _quad = new Mesh { name = "CampusNightStageQuad", hideFlags = HideFlags.HideAndDontSave };
            _quad.SetVertices(new[] { new Vector3(-1f, -1f), new Vector3(1f, -1f), new Vector3(1f, 1f), new Vector3(-1f, 1f) });
            _quad.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0, false);
            _quad.bounds = new Bounds(Vector3.zero, Vector3.one * 20000f);
            _groundGo = CreateLayer("CampusNightGround", _groundMat, GroundOrder);
            _moonGo = CreateLayer("CampusMoonReflection", _moonMat, MoonOrder);
            _ready = true;
        }

        private GameObject CreateLayer(string name, Material mat, int order)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(_host, false);
            go.transform.position = new Vector3(0f, 0f, LayerDepth);
            go.AddComponent<MeshFilter>().sharedMesh = _quad;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.sortingOrder = order;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            mr.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            mr.allowOcclusionWhenDynamic = false;
            go.SetActive(false);
            return go;
        }

        /// <summary>Bruit doux qui se raccorde : la place des nappes d'eau.</summary>
        private static Texture2D CreateWetTexture()
        {
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
            {
                name = "CampusWetFilm", hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Repeat
            };
            Color32[] px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float v = 0.62f * LoopNoise(x, y, size, 8) + 0.38f * LoopNoise(x + 17, y + 5, size, 16);
                    byte b = (byte)(Mathf.Clamp01(v) * 255f);
                    px[y * size + x] = new Color32(b, b, b, 255);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        private static float LoopNoise(int x, int y, int size, int cells)
        {
            float fx = (x % size) * cells / (float)size;
            float fy = (y % size) * cells / (float)size;
            int ix = (int)fx, iy = (int)fy;
            float tx = Smooth(fx - ix), ty = Smooth(fy - iy);
            int jx = (ix + 1) % cells, jy = (iy + 1) % cells;
            float a = Mathf.Lerp(PixelDraw.Hash01(ix, iy, cells), PixelDraw.Hash01(jx, iy, cells), tx);
            float b = Mathf.Lerp(PixelDraw.Hash01(ix, jy, cells), PixelDraw.Hash01(jx, jy, cells), tx);
            return Mathf.Lerp(a, b, ty);
        }

        private void Subscribe()
        {
            if (_subscribed) return;
            _subscribed = true;
            Camera.onPreCull += OnCameraPreCull;
        }

        private void Unsubscribe()
        {
            if (!_subscribed) return;
            _subscribed = false;
            Camera.onPreCull -= OnCameraPreCull;
        }

        private static void SetActive(GameObject go, bool active)
        {
            if (go != null && go.activeSelf != active) go.SetActive(active);
        }

        public void Dispose()
        {
            Unsubscribe();
            _ready = false;
            _bats.Dispose();
            _batShadows.Dispose();
            Destroy(_groundGo);
            Destroy(_moonGo);
            Destroy(_groundMat);
            Destroy(_moonMat);
            Destroy(_quad);
            Destroy(_wetTex);
        }

        private static void Destroy(Object obj)
        {
            if (obj != null) Object.Destroy(obj);
        }
    }
}
