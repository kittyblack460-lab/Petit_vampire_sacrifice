using UnityEngine;
using UnityEngine.Rendering;

namespace CrimsonCampus
{
    /// <summary>
    /// Couche de lumiere 2D de la map v2 (Built-in, Gamma ou Linear, zero allocation par image).
    /// 1. Juste avant chaque rendu de la camera (Camera.onPreCull), les lampes visibles sont additionnees
    ///    dans une petite RenderTexture. Aucune seconde camera.
    /// 2. Un quad plein cadre la multiplie sur l'image (melange 2x), au-dessus du monde et des personnages.
    /// 3. Un seul mesh dessine ensuite un halo visible dans l'air autour de chaque flamme (additif doux).
    /// La vue est lue au moment du rendu : zoom, secousse, cam.rect et captures cam.Render() sont exacts.
    /// Shader indisponible : la couche ne s'affiche pas et rien n'est assombri.
    /// </summary>
    internal sealed partial class CampusLightLayer
    {
        // ---- Reglages d'image -------------------------------------------------------------------------
        /// <summary>Au-dessus du monde (max ~ +200) et des petales (4200), sous lucioles (4300), brume et FX.</summary>
        private const int LayerSortingOrder = 4250;
        /// <summary>Halos : juste au-dessus de la couche, sous lucioles et brume.</summary>
        private const int HaloSortingOrder = 4260;
        /// <summary>Luminance minimale de la nuit : garde ennemis, projectiles et zones de danger lisibles.</summary>
        private const float MinLuminance = 0.82f;
        /// <summary>Plancher quand le sol porte l'ombre (AtmosphereNightStage) : decor et personnages baissent a peine.</summary>
        private const float MinLuminanceDeep = 0.70f;
        /// <summary>Garde-fou par canal : le rouge et le vert descendent bien plus bas que le bleu, pas jusqu'au noir.</summary>
        private const float MinChannel = 0.64f;
        /// <summary>Eclaircissement maximal pres des lampes.</summary>
        private const float MaxClarity = 1.45f;
        /// <summary>Force de la lumiere portee sur le decor pour une intensite de 1.</summary>
        private const float LightGain = 1.20f;
        /// <summary>Taille des ilots de lumiere par rapport au rayon enregistre.</summary>
        private const float LightRadiusScale = 1.30f;
        /// <summary>Vitesse a laquelle une lampe efface le bleu de la nuit autour d'elle.</summary>
        private const float CoverageGain = 1.6f;
        private const float DitherAmplitude = 0.006f;
        private const float AmbientResponse = 1.6f;
        private const float FadeSeconds = 0.6f;

        // ---- Halos dans l'air -------------------------------------------------------------------------
        /// <summary>Force du grand voile doux, puis du coeur clair serre.</summary>
        private const float HaloVeilStrength = 0.85f;
        private const float HaloCoreStrength = 0.72f;
        /// <summary>Rayon du voile par rapport au rayon de la lampe, borne en unites du monde.</summary>
        private const float HaloRadiusScale = 0.95f;
        private const float HaloMinRadius = 0.9f;
        private const float HaloMaxRadius = 5.0f;
        /// <summary>Taille du coeur par rapport au voile, et part de blanc dans sa couleur.</summary>
        private const float HaloCoreSize = 0.24f;
        private const float HaloCoreWhiteness = 0.45f;
        /// <summary>Part de cramoisi prise par les halos en Lune de Sang.</summary>
        private const float HaloBloodTint = 0.35f;
        /// <summary>Quand le joueur a coupe secousses et flashs : halos plus faibles, vacillement calme.</summary>
        private const float ComfortHaloScale = 0.70f;
        private const float ComfortFlickerScale = 0.40f;
        /// <summary>Exposant des halos en Linear, pour une force percue proche du mode Gamma.</summary>
        private const float HaloLinearExponent = 1.6f;
        private const float HaloDitherAmplitude = 0.004f;

        // ---- Reglages techniques ----------------------------------------------------------------------
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        // Halos doux lus en bilineaire. Seule la carte de lumiere est reduite.
        private const float ScreenFraction = 1f / 6f;
#else
        private const float ScreenFraction = 0.25f;
#endif
        private const int MaxTargetWidth = 640;
        private const int MaxTargetHeight = 400;
        private const int MaxVisibleLights = 64;
        private const int MaxRegisteredLights = 512;
        private const int MaxFreeLights = AtmosphereLimits.MaxMoonRays + 8; // rayons de lune, plus une marge
        private const int QuadCapacity = MaxVisibleLights + 1 + MaxFreeLights + MaxPowerLights; // + l'aura du joueur
        private const float ViewOverscan = 1.02f;
        // Toutes les frequences de vacillement sont des multiples de 0,1 : la boucle est invisible
        private const float FlickerLoop = Mathf.PI * 20f;

        // ---- Ambiances (multiplicateurs de couleur, 1 = image d'origine) ------------------------------
        private static readonly Color DuskAmbient = new Color(0.95f, 0.93f, 1.20f, 1f);
        private static readonly Color NightAmbient = new Color(0.88f, 0.92f, 1.24f, 1f);
        private static readonly Color DeepNightAmbient = new Color(0.80f, 0.87f, 1.23f, 1f);
        private static readonly Color PreDawnAmbient = new Color(1.02f, 0.89f, 1.04f, 1f);
        private static readonly Color EternalNightAmbient = new Color(0.87f, 0.81f, 1.25f, 1f);
        private static readonly Color RaidAmbient = new Color(1.06f, 0.90f, 0.80f, 1f);
        private static readonly Color BloodMoonAmbient = new Color(1.22f, 0.74f, 0.84f, 1f);
        private static readonly Color BloodMoonStageAmbient = new Color(1.00f, 0.66f, 0.72f, 1f);
        private static readonly Color NightDepthTint = new Color(0.90f, 0.86f, 0.90f, 1f);
        private static readonly Color MorganaAmbient = new Color(0.96f, 0.77f, 1.22f, 1f);
        private static readonly Color LightningAmbient = new Color(1.20f, 1.23f, 1.32f, 1f);
        private static readonly Color LampNeutral = new Color(0.95f, 0.85f, 0.79f, 1f);
        private static readonly Color LampWarm = new Color(1.06f, 0.88f, 0.72f, 1f);
        private static readonly Color PlayerLightNight = new Color(0.74f, 0.66f, 0.92f, 1f);
        private static readonly Color PlayerLightBlood = new Color(1.00f, 0.52f, 0.60f, 1f);
        private static readonly Color HaloBloodColor = new Color(1.00f, 0.20f, 0.28f, 1f);

        // Classe imbriquee : lue au premier rendu, jamais depuis le constructeur du MonoBehaviour
        private static class Props
        {
            public static readonly int HaloTex = Shader.PropertyToID("_HaloTex");
            public static readonly int HaloMix = Shader.PropertyToID("_HaloMix");
            public static readonly int HaloUv = Shader.PropertyToID("_HaloUv");
            public static readonly int HaloCoreSize = Shader.PropertyToID("_HaloCoreSize");
            public static readonly int HaloStrength = Shader.PropertyToID("_HaloStrength");
            public static readonly int HaloGamma = Shader.PropertyToID("_HaloGamma");
            public static readonly int HaloDither = Shader.PropertyToID("_HaloDither");
            public static readonly int LightTex = Shader.PropertyToID("_LightTex");
            public static readonly int LightView = Shader.PropertyToID("_LightView");
            public static readonly int LightAmbient = Shader.PropertyToID("_LightAmbient");
            public static readonly int LightNeutral = Shader.PropertyToID("_LightNeutral");
            public static readonly int LightCap = Shader.PropertyToID("_LightCap");
            public static readonly int LightCoverage = Shader.PropertyToID("_LightCoverage");
            public static readonly int LightStrength = Shader.PropertyToID("_LightStrength");
            public static readonly int LightGamma = Shader.PropertyToID("_LightGamma");
            public static readonly int LightDither = Shader.PropertyToID("_LightDither");
        }

        private struct WorldLight
        {
            public Vector2 Pos;
            public float RadiusX;
            public float RadiusY;
            public Vector3 Rgb;
            public float Intensity;
            public float Flicker;
            public float Halo;
            public float HaloRadius;
            public float Phase;
        }

        private WorldLight[] _lights = new WorldLight[64];
        private int _lightCount;

        private Vector2 _playerPos;
        private float _playerRadius;
        private float _playerIntensity;

        private readonly int[] _visible = new int[MaxVisibleLights];
        private readonly float[] _visibleScore = new float[MaxVisibleLights];
        private int _visibleCount;

        private readonly Vector3[] _quadPos = new Vector3[QuadCapacity * 4];
        private readonly Vector4[] _quadCorner = new Vector4[QuadCapacity * 4];
        private readonly Vector4[] _quadLight = new Vector4[QuadCapacity * 4];

        private readonly Vector3[] _haloPos = new Vector3[MaxVisibleLights * 4];
        private readonly Vector4[] _haloVeil = new Vector4[MaxVisibleLights * 4];
        private readonly Vector4[] _haloCore = new Vector4[MaxVisibleLights * 4];

        private Camera _cam;
        private GameObject _layerGo;
        private GameObject _haloGo;
        private Mesh _screenMesh;
        private Mesh _lightMesh;
        private Mesh _haloMesh;
        private Material _accumMat;
        private Material _compositeMat;
        private Material _haloMat;
        private CommandBuffer _cmd;
        private RenderTexture _target;
        private RenderTextureFormat _targetFormat;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        private Material _resolveMat;
        private RenderTexture _resolved;
        private bool _resolveFailed;
#endif

        private bool _enabled;
        private bool _snapNextTick;
        private bool _resourcesTried;
        private bool _resourcesReady;
        private bool _subscribed;
        private float _blend;
        private float _time;
        private float _bloodBlend;
        private float _depth; // 1 en jeu ; 0 en duel, a l'ecran titre et dans les scenes scriptees : ambiance d'origine
        private Color _ambientBase = NightAmbient;
        private Color _ambient = NightAmbient;
        private Color _neutral = LampNeutral;

        public bool Enabled => _enabled;
        internal const float ViewScale = ViewOverscan;
        // Le relief lit toujours _target, y compris les contributions negatives des pouvoirs.
        // Le sol de nuit utilise la couverture deja calculee si la carte mobile est disponible.
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        internal bool HasCoverageMap => _resolved != null;
        internal Texture LightMap => HasCoverageMap ? _resolved : _target;
#else
        internal Texture LightMap => _target;
#endif

        /// <summary>Vrai si lumieres et halos s'affichent vraiment : couche active, shaders prets, effets Normal ou Eleve.</summary>
        public bool Visible => _enabled && _resourcesReady && CrimsonVfxSettings.VfxLevel > CrimsonVfxSettings.LevelLow;

        // =====================================================================
        // API
        // =====================================================================

        public void SetEnabled(bool enabled)
        {
            if (enabled)
            {
                _snapNextTick = !_enabled || _snapNextTick;
                _enabled = true;
                RefreshHaloTexture();
                return;
            }

            _enabled = false;
            _blend = 0f;
            HideBloodGround();
            ClearFreeLights();
            ClearPowerLights();
            HideWindows();
            Hide();
            Unsubscribe();
            ReleaseTarget();
        }

        /// <summary>Renvoie l'indice de la lampe, valable jusqu'a PrepareWorldRebuild, ou -1 si elle est refusee.</summary>
        public int RegisterLight(Vector2 pos, float radius, Color color, float intensity, float flicker, float aspectY, float halo)
        {
            if (radius <= 0.01f || _lightCount >= MaxRegisteredLights) return -1;
            if (_lightCount >= _lights.Length)
                System.Array.Resize(ref _lights, Mathf.Min(MaxRegisteredLights, _lights.Length * 2));

            int id = _lightCount++;
            float seed = id * 0.618034f;
            _lights[id] = new WorldLight
            {
                Pos = pos,
                RadiusX = radius * LightRadiusScale,
                RadiusY = radius * LightRadiusScale * Mathf.Clamp(aspectY, 0.1f, 4f),
                Flicker = Mathf.Clamp(flicker, 0f, 0.6f),
                Halo = Mathf.Clamp(halo, 0f, 3f),
                HaloRadius = Mathf.Clamp(radius * HaloRadiusScale, HaloMinRadius, HaloMaxRadius),
                Phase = (seed - Mathf.Floor(seed)) * Mathf.PI * 2f
            };
            SetLight(id, color, intensity);
            return id;
        }

        /// <summary>Change une lampe deja posee. Intensite 0 = eteinte, halo compris, mais gardee.</summary>
        public void SetLight(int id, Color color, float intensity)
        {
            if (id < 0 || id >= _lightCount) return;
            ref WorldLight l = ref _lights[id];
            l.Rgb = new Vector3(Mathf.Max(0f, color.r), Mathf.Max(0f, color.g), Mathf.Max(0f, color.b));
            l.Intensity = Mathf.Clamp(intensity, 0f, 4f);
        }

        public void SetPlayerLight(Vector2 pos, float radius, float intensity)
        {
            _playerPos = pos;
            _playerRadius = Mathf.Max(0f, radius);
            _playerIntensity = Mathf.Clamp(intensity, 0f, 4f);
        }

        /// <summary>Vide les lampes de l'ancienne map. Le quad appartient au controleur : il est reutilise.</summary>
        public void PrepareWorldRebuild()
        {
            _lightCount = 0;
            _visibleCount = 0;
            _playerRadius = 0f;
            _playerIntensity = 0f;
            ClearPowerLights();
            ClearWindows();
        }

        public void Tick(float dt, in AtmosphereFrameState frame, float lightningFlash01, Transform host)
        {
            if (!_enabled) return;

            bool allowed = CrimsonVfxSettings.VfxLevel > CrimsonVfxSettings.LevelLow;
            if (allowed && !EnsureResources(host)) allowed = false;

            float safeDt = Mathf.Clamp(dt, 0f, 0.1f);
            _time = Mathf.Repeat(_time + safeDt, FlickerLoop);

            UpdateAmbient(safeDt, in frame, lightningFlash01, _snapNextTick);

            // Le fondu suit le temps reel : changer le niveau d'effets dans la pause repond tout de suite
            float fadeDt = Mathf.Max(safeDt, Mathf.Min(Time.unscaledDeltaTime, 0.05f));
            float target = allowed ? 1f : 0f;
            _blend = _snapNextTick ? target : Mathf.MoveTowards(_blend, target, fadeDt / FadeSeconds);
            _snapNextTick = false;
            UpdateBloodGround(host);
            UpdateWindows(safeDt, in frame);

            if (_blend > 0.001f && _resourcesReady)
            {
                Subscribe();
                if (_layerGo != null && !_layerGo.activeSelf) _layerGo.SetActive(true);
                if (_haloGo != null && !_haloGo.activeSelf) _haloGo.SetActive(true);
            }
            else
            {
                Hide();
                Unsubscribe();
                ReleaseTarget();
            }
        }

        public void Dispose()
        {
            _enabled = false;
            _blend = 0f;
            Unsubscribe();
            ReleaseTarget();
            if (_cmd != null)
            {
                _cmd.Release();
                _cmd = null;
            }
            _bloodGround.Dispose();
            _powerGround.Dispose();
            ClearWindows();
            DestroyObject(_layerGo);
            DestroyObject(_haloGo);
            DestroyObject(_screenMesh);
            DestroyObject(_lightMesh);
            DestroyObject(_powerMesh);
            _powerMesh = null;
            DestroyObject(_haloMesh);
            DestroyObject(_accumMat);
            DestroyObject(_compositeMat);
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            DestroyObject(_resolveMat);
            _resolveMat = null;
            _resolveFailed = false;
#endif
            DestroyObject(_haloMat);
            _layerGo = null;
            _haloGo = null;
            _screenMesh = null;
            _lightMesh = null;
            _haloMesh = null;
            _accumMat = null;
            _compositeMat = null;
            _haloMat = null;
            _cam = null;
            _resourcesReady = false;
            _resourcesTried = false;
        }

        // =====================================================================
        // AMBIANCE
        // =====================================================================

        private void UpdateAmbient(float dt, in AtmosphereFrameState frame, float lightningFlash01, bool snap)
        {
            Color target;
            switch (frame.NightPhase)
            {
                case 0: target = DuskAmbient; break;
                case 1: target = NightAmbient; break;
                case 2: target = DeepNightAmbient; break;
                default: target = PreDawnAmbient; break;
            }

            if (frame.EternalNightActive)
                target = Color.Lerp(target, EternalNightAmbient, 0.80f);
            if (frame.InquisitionRaidActive)
                target = Color.Lerp(target, RaidAmbient, 0.55f);

            float morgana = frame.MorganaDuelActive
                ? Mathf.Max(0.80f, frame.MorganaProximity01)
                : frame.MorganaProximity01 * 0.45f;
            float depthTarget = frame.Scripted || frame.MorganaDuelActive ? 0f : 1f;
            target = Color.Lerp(target, target * NightDepthTint, depthTarget);
            target = Color.Lerp(target, MorganaAmbient, morgana);

            if (frame.BloodMoonActive)
                target = Color.Lerp(target, frame.Scripted ? BloodMoonAmbient : BloodMoonStageAmbient, frame.MorganaDuelActive ? 0.55f : 0.88f);

            float bloodTarget = frame.BloodMoonActive ? 1f : 0f;
            float step = snap ? 1f : 1f - Mathf.Exp(-dt * AmbientResponse);
            _ambientBase = Color.Lerp(_ambientBase, target, step);
            _bloodBlend = Mathf.Lerp(_bloodBlend, bloodTarget, step);
            _depth = Mathf.Lerp(_depth, depthTarget, step);
            float floor = Mathf.Lerp(MinLuminance, MinLuminanceDeep, _depth);

            // Eclair : instantane, attenue quand les secousses et flashs sont coupes
            float comfort = CrimsonVfxSettings.ScreenShakeEnabled ? 0.90f : 0.35f;
            float flash = Mathf.Clamp01(lightningFlash01) * comfort;
            _ambient = ApplyFloor(Color.Lerp(_ambientBase, LightningAmbient, flash), floor);

            // Sous la Lune de Sang, les lampes restent dorees
            Color neutral = Color.Lerp(Color.Lerp(LampNeutral, LampWarm, _depth), _ambientBase, _bloodBlend * Mathf.Lerp(0.40f, 0.10f, _depth));
            _neutral = ApplyFloor(Color.Lerp(neutral, LightningAmbient, flash), floor);
        }

        private static Color ApplyFloor(Color c, float minLuminance)
        {
            float r = Mathf.Max(MinChannel, c.r);
            float g = Mathf.Max(MinChannel, c.g);
            float b = Mathf.Max(MinChannel, c.b);
            // Trop sombre : on remonte les trois canaux ensemble, la teinte de la nuit reste la meme
            float lum = r * 0.2126f + g * 0.7152f + b * 0.0722f;
            float lift = lum < minLuminance ? minLuminance / lum : 1f;
            return new Color(r * lift, g * lift, b * lift, 1f);
        }

        // =====================================================================
        // RENDU (appele par Unity juste avant chaque rendu de camera)
        // =====================================================================

        private void OnCameraPreCull(Camera cam)
        {
            if (!_resourcesReady || _compositeMat == null || _accumMat == null || _haloMat == null) return;
            if (_cam == null) _cam = Camera.main;

            // Toute autre camera (interface des demos, editeur) recoit un quad neutre
            if (cam == null || cam != _cam || !cam.orthographic || _blend <= 0.001f
                || !EnsureTarget(cam.pixelWidth, cam.pixelHeight))
            {
                SetNeutral();
                return;
            }

            Vector3 camPos = cam.transform.position;
            float halfH = cam.orthographicSize * ViewOverscan;
            float halfW = cam.orthographicSize * cam.aspect * ViewOverscan;
            if (halfH <= 0.001f || halfW <= 0.001f)
            {
                SetNeutral();
                return;
            }

            CollectVisible(camPos.x, camPos.y, halfW, halfH);
            BuildMeshes(camPos.x, camPos.y, 1f / halfW, 1f / halfH);

            RenderTexture previous = RenderTexture.active;
            _cmd.Clear();
            _cmd.SetRenderTarget(new RenderTargetIdentifier(_target), RenderBufferLoadAction.DontCare, RenderBufferStoreAction.Store);
            _cmd.ClearRenderTarget(false, true, Color.clear);
            _cmd.DrawMesh(_lightMesh, Matrix4x4.identity, _accumMat, 0, 0);
            Material lighting = _compositeMat;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            bool resolve = EnsureResolvedMap();
            if (resolve) lighting = _resolveMat;
#endif
            lighting.SetVector(Props.LightAmbient, new Vector4(_ambient.r, _ambient.g, _ambient.b, 1f));
            lighting.SetVector(Props.LightNeutral, new Vector4(_neutral.r, _neutral.g, _neutral.b, 1f));
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            if (resolve)
            {
                _cmd.SetRenderTarget(new RenderTargetIdentifier(_resolved), RenderBufferLoadAction.DontCare, RenderBufferStoreAction.Store);
                _cmd.DrawMesh(_screenMesh, Matrix4x4.identity, lighting, 0, 0);
            }
#endif
            DrawPowerRelief(camPos.x, camPos.y, 1f / halfW, 1f / halfH);
            Graphics.ExecuteCommandBuffer(_cmd);
            RenderTexture.active = previous;

            _compositeMat.SetVector(Props.LightView, new Vector4(camPos.x, camPos.y, halfW, halfH));
            float strength = _blend * _blend * (3f - 2f * _blend);
            _compositeMat.SetFloat(Props.LightStrength, strength);
            PushRelief(camPos.x, camPos.y, halfW, halfH, strength);
            _haloMat.SetFloat(Props.HaloStrength, strength * (CrimsonVfxSettings.ScreenShakeEnabled ? 1f : ComfortHaloScale));
        }

        private void SetNeutral()
        {
            _compositeMat.SetFloat(Props.LightStrength, 0f);
            _haloMat.SetFloat(Props.HaloStrength, 0f);
            PushFlatRelief();
        }

        /// <summary>Garde les lampes qui touchent la vue ; au-dela du plafond, les plus faibles et lointaines sortent.</summary>
        private void CollectVisible(float cx, float cy, float halfW, float halfH)
        {
            _visibleCount = 0;
            for (int i = 0; i < _lightCount; i++)
            {
                ref WorldLight l = ref _lights[i];
                if (l.Intensity <= 0.001f) continue;
                float dx = Mathf.Abs(l.Pos.x - cx);
                float dy = Mathf.Abs(l.Pos.y - cy);
                float reachX = Mathf.Max(l.RadiusX, l.HaloRadius) * 1.1f;
                float reachY = Mathf.Max(l.RadiusY, l.HaloRadius) * 1.1f;
                if (dx > halfW + reachX || dy > halfH + reachY) continue;

                float score = l.RadiusX * l.Intensity / (1f + (dx * dx + dy * dy) * 0.01f);
                if (_visibleCount < MaxVisibleLights)
                {
                    _visible[_visibleCount] = i;
                    _visibleScore[_visibleCount] = score;
                    _visibleCount++;
                    continue;
                }

                int weakest = 0;
                for (int k = 1; k < MaxVisibleLights; k++)
                {
                    if (_visibleScore[k] < _visibleScore[weakest]) weakest = k;
                }
                if (score > _visibleScore[weakest])
                {
                    _visible[weakest] = i;
                    _visibleScore[weakest] = score;
                }
            }
        }

        private void BuildMeshes(float cx, float cy, float invW, float invH)
        {
            int quad = 0;
            int haloQuad = 0;
            float flickerScale = CrimsonVfxSettings.ScreenShakeEnabled ? 1f : ComfortFlickerScale;
            if (_playerRadius > 0.01f && _playerIntensity > 0.001f)
            {
                Color c = Color.Lerp(PlayerLightNight, PlayerLightBlood, _bloodBlend);
                WriteQuad(quad++, (_playerPos.x - cx) * invW, (_playerPos.y - cy) * invH,
                    _playerRadius * invW, _playerRadius * 0.80f * invH,
                    new Vector3(c.r, c.g, c.b), _playerIntensity, _playerIntensity);
            }

            for (int i = 0; i < _visibleCount; i++)
            {
                ref WorldLight l = ref _lights[_visible[i]];
                // 2,7 x la phase : les lampes voisines ne battent jamais ensemble
                float wave = 0.60f * Mathf.Sin(_time * 7.3f + l.Phase) + 0.40f * Mathf.Sin(_time * 13.1f + l.Phase * 2.7f);
                wave *= l.Flicker * flickerScale;
                float power = l.Intensity * Mathf.Max(0f, 1f + wave);
                float size = 1f + wave * 0.15f;
                WriteQuad(quad++, (l.Pos.x - cx) * invW, (l.Pos.y - cy) * invH,
                    l.RadiusX * size * invW, l.RadiusY * size * invH,
                    l.Rgb, power, power);
                if (l.Halo > 0.001f)
                    WriteHalo(haloQuad++, l.Pos, l.HaloRadius * size, l.Rgb, power * l.Halo);
            }

            quad = WriteFreeLights(quad, cx, cy, invW, invH);
            quad = WritePowerLights(quad, cx, cy, invW, invH);

            // Quads inutilises : surface nulle, donc aucun pixel dessine
            for (int v = quad * 4; v < _quadPos.Length; v++)
                _quadPos[v] = Vector3.zero;

            for (int v = haloQuad * 4; v < _haloPos.Length; v++)
                _haloPos[v] = Vector3.zero;

            _lightMesh.SetVertices(_quadPos);
            _lightMesh.SetUVs(1, _quadLight);

            _haloMesh.SetVertices(_haloPos);
            _haloMesh.SetUVs(1, _haloVeil);
            _haloMesh.SetUVs(2, _haloCore);
            _haloMesh.bounds = EndlessBounds;
        }

        private void WriteHalo(int quad, Vector2 pos, float radius, Vector3 rgb, float power)
        {
            float blood = _bloodBlend * HaloBloodTint;
            float r = Mathf.Min(1f, Mathf.Lerp(rgb.x, HaloBloodColor.r, blood));
            float g = Mathf.Min(1f, Mathf.Lerp(rgb.y, HaloBloodColor.g, blood));
            float b = Mathf.Min(1f, Mathf.Lerp(rgb.z, HaloBloodColor.b, blood));

            float veilPower = power * HaloVeilStrength;
            float corePower = power * HaloCoreStrength;
            Vector4 veil = new Vector4(r * veilPower, g * veilPower, b * veilPower, 0f);
            Vector4 core = new Vector4(
                Mathf.Lerp(r, 1f, HaloCoreWhiteness) * corePower,
                Mathf.Lerp(g, 1f, HaloCoreWhiteness) * corePower,
                Mathf.Lerp(b, 1f, HaloCoreWhiteness) * corePower, 0f);

            int v = quad * 4;
            _haloPos[v] = new Vector3(pos.x - radius, pos.y - radius, 0f);
            _haloPos[v + 1] = new Vector3(pos.x + radius, pos.y - radius, 0f);
            _haloPos[v + 2] = new Vector3(pos.x + radius, pos.y + radius, 0f);
            _haloPos[v + 3] = new Vector3(pos.x - radius, pos.y + radius, 0f);
            for (int k = v; k < v + 4; k++)
            {
                _haloVeil[k] = veil;
                _haloCore[k] = core;
            }
        }

        private void WriteQuad(int quad, float x, float y, float rx, float ry, Vector3 rgb, float intensity, float coverage)
        {
            int v = quad * 4;
            _quadPos[v] = new Vector3(x - rx, y - ry, 0f);
            _quadPos[v + 1] = new Vector3(x + rx, y - ry, 0f);
            _quadPos[v + 2] = new Vector3(x + rx, y + ry, 0f);
            _quadPos[v + 3] = new Vector3(x - rx, y + ry, 0f);

            float gain = intensity * LightGain;
            Vector4 light = new Vector4(rgb.x * gain, rgb.y * gain, rgb.z * gain, coverage);
            _quadLight[v] = light;
            _quadLight[v + 1] = light;
            _quadLight[v + 2] = light;
            _quadLight[v + 3] = light;
        }

        // =====================================================================
        // RESSOURCES
        // =====================================================================

        private bool EnsureResources(Transform host)
        {
            if (_resourcesTried) return _resourcesReady;
            if (host == null) return false;
            _resourcesTried = true;

            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return false;
            Shader accum = Resources.Load<Shader>("GothicArt/Shaders/CampusLightAccum");
            Shader composite = Resources.Load<Shader>("GothicArt/Shaders/CampusLightComposite");
            Shader halo = Resources.Load<Shader>("GothicArt/Shaders/CampusLightHalo");
            if (accum == null || composite == null || halo == null) return false;
            if (!accum.isSupported || !composite.isSupported || !halo.isSupported) return false;
            if (!PickTargetFormat()) return false;

            _accumMat = new Material(accum) { name = "CampusLightAccumMat", hideFlags = HideFlags.HideAndDontSave };
            _compositeMat = new Material(composite) { name = "CampusLightCompositeMat", hideFlags = HideFlags.HideAndDontSave };
            _haloMat = new Material(halo) { name = "CampusLightHaloMat", hideFlags = HideFlags.HideAndDontSave };
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            if (SystemInfo.graphicsShaderLevel >= 30) _haloMat.EnableKeyword("CAMPUS_MOBILE_HALO");
#endif
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            _haloMat.SetFloat(Props.HaloCoreSize, HaloCoreSize);
            _haloMat.SetFloat(Props.HaloDither, HaloDitherAmplitude);
            _haloMat.SetFloat(Props.HaloGamma, linear ? HaloLinearExponent : 1f);
            _haloMat.SetFloat(Props.HaloStrength, 0f);
            _compositeMat.SetFloat(Props.LightCap, MaxClarity);
            _compositeMat.SetFloat(Props.LightCoverage, CoverageGain);
            _compositeMat.SetFloat(Props.LightDither, DitherAmplitude);
            _compositeMat.SetFloat(Props.LightStrength, 0f);
            // Eleve a la puissance 2,2 en Linear, le multiplicateur donne la meme image qu'en Gamma
            _compositeMat.SetFloat(Props.LightGamma, linear ? 2.2f : 1f);

            _cmd = new CommandBuffer { name = "CampusLightLayer" };
            CreateMeshes();
            _layerGo = CreateRenderObject(host, "CampusLightLayer", _screenMesh, _compositeMat, LayerSortingOrder);
            _haloGo = CreateRenderObject(host, "CampusLightHalos", _haloMesh, _haloMat, HaloSortingOrder);
            _resourcesReady = true;
            RefreshHaloTexture();
            return true;
        }

        private bool PickTargetFormat()
        {
            if (SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf)
                && SystemInfo.SupportsBlendingOnRenderTextureFormat(RenderTextureFormat.ARGBHalf))
            {
                _targetFormat = RenderTextureFormat.ARGBHalf;
                return true;
            }
            _targetFormat = RenderTextureFormat.ARGB32;
            return SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGB32);
        }

        private void CreateMeshes()
        {
            _lightMesh = new Mesh { name = "CampusLightQuads", hideFlags = HideFlags.HideAndDontSave };
            _lightMesh.MarkDynamic();
            _lightMesh.SetVertices(_quadPos);
            WriteCorners(new Rect(0f, 0f, 1f, 1f));
            _lightMesh.SetUVs(1, _quadLight);
            _lightMesh.SetTriangles(QuadTriangles(QuadCapacity), 0, false);

            Vector2[] haloCorners = new Vector2[_haloPos.Length];
            for (int v = 0; v < haloCorners.Length; v += 4)
            {
                haloCorners[v] = new Vector2(-1f, -1f);
                haloCorners[v + 1] = new Vector2(1f, -1f);
                haloCorners[v + 2] = new Vector2(1f, 1f);
                haloCorners[v + 3] = new Vector2(-1f, 1f);
            }
            _haloMesh = new Mesh { name = "CampusLightHaloQuads", hideFlags = HideFlags.HideAndDontSave };
            _haloMesh.MarkDynamic();
            _haloMesh.SetVertices(_haloPos);
            _haloMesh.SetUVs(0, haloCorners);
            _haloMesh.SetUVs(1, _haloVeil);
            _haloMesh.SetUVs(2, _haloCore);
            _haloMesh.SetTriangles(QuadTriangles(MaxVisibleLights), 0, false);
            _haloMesh.bounds = EndlessBounds;

            _screenMesh = new Mesh { name = "CampusLightScreenQuad", hideFlags = HideFlags.HideAndDontSave };
            _screenMesh.SetVertices(new[]
            {
                new Vector3(-1f, -1f, 0f), new Vector3(1f, -1f, 0f),
                new Vector3(1f, 1f, 0f), new Vector3(-1f, 1f, 0f)
            });
            _screenMesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0, false);
            _screenMesh.bounds = EndlessBounds;
        }

        // Les shaders placent eux-memes les quads : limites immenses pour ne jamais etre ecarte du rendu
        private static Bounds EndlessBounds => new Bounds(Vector3.zero, new Vector3(20000f, 20000f, 20000f));

        private static int[] QuadTriangles(int quads)
        {
            int[] triangles = new int[quads * 6];
            for (int q = 0; q < quads; q++)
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
            return triangles;
        }

        private void WriteCorners(Rect uv)
        {
            for (int q = 0; q < QuadCapacity; q++)
            {
                int v = q * 4;
                _quadCorner[v] = new Vector4(-1f, -1f, uv.xMin, uv.yMin);
                _quadCorner[v + 1] = new Vector4(1f, -1f, uv.xMax, uv.yMin);
                _quadCorner[v + 2] = new Vector4(1f, 1f, uv.xMax, uv.yMax);
                _quadCorner[v + 3] = new Vector4(-1f, 1f, uv.xMin, uv.yMax);
            }
            _lightMesh.SetUVs(0, _quadCorner);
        }

        /// <summary>Forme des halos : image Blender World/V2/halo_rond, sinon degrade calcule dans le shader.</summary>
        private void RefreshHaloTexture()
        {
            if (!_resourcesReady || _accumMat == null || _haloMat == null || _lightMesh == null) return;
            Sprite halo = EnvArtV2.Get("halo_rond");
            Texture2D tex = halo != null ? halo.texture : null;
            if (tex == null)
            {
                _accumMat.SetFloat(Props.HaloMix, 0f);
                _haloMat.SetFloat(Props.HaloMix, 0f);
                return;
            }

            Rect r = halo.rect;
            Rect uv = new Rect(r.x / tex.width, r.y / tex.height, r.width / tex.width, r.height / tex.height);
            WriteCorners(uv);
            _haloMat.SetVector(Props.HaloUv, new Vector4(uv.x, uv.y, uv.width, uv.height));
            _haloMat.SetTexture(Props.HaloTex, tex);
            _haloMat.SetFloat(Props.HaloMix, 1f);
            _accumMat.SetTexture(Props.HaloTex, tex);
            _accumMat.SetFloat(Props.HaloMix, 1f);
        }

        private static GameObject CreateRenderObject(Transform host, string name, Mesh mesh, Material mat, int order)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(host, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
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

        /// <summary>
        /// Texture au quart de chaque dimension (au sixieme sur mobile). Une taille un peu trop
        /// grande est gardee, ce qui evite de la recreer quand jeu et capture alternent.
        /// </summary>
        private bool EnsureTarget(int pixelWidth, int pixelHeight)
        {
            int w = QuantizeSize(pixelWidth, MaxTargetWidth);
            int h = QuantizeSize(pixelHeight, MaxTargetHeight);

            if (_target != null)
            {
                bool fits = _target.width >= w && _target.height >= h
                    && _target.width <= w * 5 / 2 && _target.height <= h * 5 / 2;
                // Contenu perdu (veille, changement de mode) : recree ici, puis redessine a chaque rendu
                if (fits && (_target.IsCreated() || _target.Create()))
                    return true;
                ReleaseTarget();
            }

            _target = new RenderTexture(w, h, 0, _targetFormat, RenderTextureReadWrite.Linear)
            {
                name = "CampusLightTarget",
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                useMipMap = false,
                anisoLevel = 0
            };
            if (!_target.Create())
            {
                ReleaseTarget();
                return false;
            }
            _compositeMat.SetTexture(Props.LightTex, _target);
            return true;
        }

        private static int QuantizeSize(int pixels, int max)
        {
            int size = Mathf.CeilToInt(pixels * ScreenFraction / 16f) * 16;
            return Mathf.Clamp(size, 64, max);
        }

#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        // Une seule evaluation des exponentielles par texel de lumiere. L'ecran garde le
        // filtrage bilineaire, le fondu et le tramage a la resolution de la camera.
        private bool EnsureResolvedMap()
        {
            if (_targetFormat != RenderTextureFormat.ARGBHalf || _resolveFailed) return false;
            if (_resolved != null && _resolved.IsCreated()) return true;
            if (_resolveMat == null)
            {
                _resolveMat = new Material(_compositeMat) { name = "CampusLightResolve", hideFlags = HideFlags.HideAndDontSave };
                _resolveMat.SetFloat("_SrcBlend", (float)BlendMode.One);
                _resolveMat.SetFloat("_DstBlend", (float)BlendMode.Zero);
                _resolveMat.SetFloat("_WriteMask", (float)ColorWriteMask.All);
                _resolveMat.EnableKeyword("CAMPUS_LIGHT_RESOLVE");
            }
            if (_resolved == null)
            {
                _resolved = new RenderTexture(_target.descriptor)
                {
                    name = "CampusLightResolved", hideFlags = HideFlags.HideAndDontSave,
                    filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, anisoLevel = 0
                };
            }
            if (!_resolved.Create())
            {
                // Ne pas retenter l'allocation a chaque image si la memoire manque.
                _resolveFailed = true;
                DestroyObject(_resolved);
                _resolved = null;
                _compositeMat.DisableKeyword("CAMPUS_LIGHT_READ");
                _compositeMat.SetTexture(Props.LightTex, _target);
                return false;
            }
            _resolveMat.SetTexture(Props.LightTex, _target);
            _compositeMat.SetTexture(Props.LightTex, _resolved);
            _compositeMat.EnableKeyword("CAMPUS_LIGHT_READ");
            return true;
        }
#endif

        private void ReleaseTarget()
        {
            if (_target == null) return;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            if (_resolved != null)
            {
                _resolved.Release();
                DestroyObject(_resolved);
                _resolved = null;
                _compositeMat.DisableKeyword("CAMPUS_LIGHT_READ");
            }
            if (_resolveMat != null) _resolveMat.SetTexture(Props.LightTex, Texture2D.blackTexture);
#endif
            if (_compositeMat != null) _compositeMat.SetTexture(Props.LightTex, Texture2D.blackTexture);
            _target.Release();
            DestroyObject(_target);
            _target = null;
            ReleasePowerRelief();
        }

        private void Hide()
        {
            if (_layerGo != null && _layerGo.activeSelf) _layerGo.SetActive(false);
            if (_haloGo != null && _haloGo.activeSelf) _haloGo.SetActive(false);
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
            PushFlatRelief();
        }

        private static void DestroyObject(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Object.Destroy(obj);
            else Object.DestroyImmediate(obj);
        }
    }
}
