using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Post-traitement camera zero-allocation pour le Built-in Render Pipeline :
    /// - Framebuffer FP16 (ARGBHalf / DefaultHDR) preservant les valeurs lineaires > 1.0
    /// - Bloom Dual-Kawase adaptatif (4 niveaux Desktop/XDR, 2 niveaux Steam Deck batterie)
    /// - Tonemapping BT.2390/AgX-lite preservant la saturation cramoisie en HDR / Apple XDR
    /// - Profil OLED (noir absolu + micro-dithering anti-banding) et Mini-LED (protection anti-halo)
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CrimsonHdrPostProcess : MonoBehaviour
    {
        private static readonly int PropBloomTex = Shader.PropertyToID("_BloomTex");
        private static readonly int PropBloomThreshold = Shader.PropertyToID("_BloomThreshold");
        private static readonly int PropBloomSoftKnee = Shader.PropertyToID("_BloomSoftKnee");
        private static readonly int PropBloomIntensity = Shader.PropertyToID("_BloomIntensity");
        private static readonly int PropKawaseOffset = Shader.PropertyToID("_KawaseOffset");
        private static readonly int PropHdrActive = Shader.PropertyToID("_HdrActive");
        private static readonly int PropHdrPeakRatio = Shader.PropertyToID("_HdrPeakRatio");
        private static readonly int PropOledMode = Shader.PropertyToID("_OledMode");
        private static readonly int PropMiniLedAntiHalo = Shader.PropertyToID("_MiniLedAntiHalo");
        private static readonly int PropDitherStrength = Shader.PropertyToID("_DitherStrength");

        private const int MaxPyramidLevels = 4;

        private Camera _cam;
        private Material _mat;
        private readonly RenderTexture[] _pyramid = new RenderTexture[MaxPyramidLevels];

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            ConfigureCameraHdr();
            EnsureMaterial();
        }

        private void OnEnable()
        {
            if (_cam == null) _cam = GetComponent<Camera>();
            ConfigureCameraHdr();
            EnsureMaterial();
        }

        private void OnDestroy()
        {
            if (_mat != null)
            {
                Destroy(_mat);
                _mat = null;
            }
        }

        public void ConfigureCameraHdr()
        {
            if (_cam == null) return;
            bool isLinear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            bool useHdr = isLinear && CrimsonDisplayProfile.IsHdrOutputActive;
            _cam.allowHDR = useHdr;
            _cam.allowMSAA = false;
            if (!isLinear && enabled)
                enabled = false;
        }

        private void EnsureMaterial()
        {
            if (_mat != null) return;
            Shader sh = Resources.Load<Shader>("GothicArt/Shaders/CrimsonHdrPostProcess");
            if (sh == null)
                sh = Shader.Find("Hidden/CrimsonCampus/HdrPostProcess");
            if (sh != null && sh.isSupported)
            {
                _mat = new Material(sh) { name = "CrimsonHdrPostProcessMat", hideFlags = HideFlags.HideAndDontSave };
            }
        }

        private void OnRenderImage(RenderTexture src, RenderTexture dest)
        {
            if (src == null)
            {
                Graphics.Blit(src, dest);
                return;
            }

            // En mode Gamma classique (couleurs sRGB d'origine), bypass direct pour preserver fidelement la palette
            if (QualitySettings.activeColorSpace != ColorSpace.Linear)
            {
                Graphics.Blit(src, dest);
                return;
            }

            // En batchmode sur render texture de demo SDR, preserve le rendu brut deterministe
            if (Application.isBatchMode && _cam != null && _cam.targetTexture != null)
            {
                Graphics.Blit(src, dest);
                return;
            }

            EnsureMaterial();
            if (_mat == null)
            {
                Graphics.Blit(src, dest);
                return;
            }

            bool hdrActive = CrimsonDisplayProfile.IsHdrOutputActive;
            bool oled = CrimsonDisplayProfile.IsOledProfileActive;
            bool miniLed = CrimsonDisplayProfile.IsMiniLedXdrProfileActive;
            float userBloom = CrimsonDisplayProfile.BloomIntensity;

            // Bypass zero-cout si SDR standard sans bloom
            if (!hdrActive && !oled && !miniLed && userBloom <= 0.005f)
            {
                Graphics.Blit(src, dest);
                return;
            }

            // Determine le format HDR FP16 pour ne jamais clamper > 1.0 sur Metal / Vulkan / DX12
            bool supportsHdrRt = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.DefaultHDR);
            RenderTextureFormat rtFormat = (src.format == RenderTextureFormat.ARGBHalf || src.format == RenderTextureFormat.ARGBFloat)
                ? src.format
                : (supportsHdrRt ? RenderTextureFormat.DefaultHDR : RenderTextureFormat.Default);

            // Seuil et intensite de bloom calibre par type de dalle
            float threshold = hdrActive ? 0.92f : 0.84f;
            float baseBloomScale = hdrActive ? 0.42f : (oled ? 0.34f : 0.28f);
            if (miniLed) baseBloomScale *= 0.86f;
            float effectiveBloom = Mathf.Clamp(userBloom * baseBloomScale, 0f, 0.85f);

            _mat.SetFloat(PropBloomThreshold, threshold);
            _mat.SetFloat(PropBloomSoftKnee, 0.50f);
            _mat.SetFloat(PropBloomIntensity, effectiveBloom);
            _mat.SetFloat(PropHdrActive, hdrActive ? 1f : 0f);
            _mat.SetFloat(PropHdrPeakRatio, CrimsonDisplayProfile.EffectiveHdrPeakRatio);
            _mat.SetFloat(PropOledMode, oled ? 1f : 0f);
            _mat.SetFloat(PropMiniLedAntiHalo, miniLed ? 1f : 0f);
            _mat.SetFloat(PropDitherStrength, hdrActive ? (0.65f / 1023f) : (oled ? (0.75f / 255f) : (0.35f / 255f)));

            if (effectiveBloom <= 0.002f)
            {
                _mat.SetTexture(PropBloomTex, Texture2D.blackTexture);
                Graphics.Blit(src, dest, _mat, 3);
                return;
            }

            // Budget GPU adaptatif : 2 niveaux rapides sur Steam Deck / basse def, 4 niveaux sur Desktop / XDR
            int desiredLevels = (CrimsonSteamDeck.IsHandheldBatteryProfile || src.height <= 820) ? 2 : MaxPyramidLevels;
            int w = Mathf.Max(2, src.width / 2);
            int h = Mathf.Max(2, src.height / 2);

            int usedLevels = 0;
            RenderTexture prefilter = null;
            try
            {
                prefilter = RenderTexture.GetTemporary(w, h, 0, rtFormat);
                prefilter.filterMode = FilterMode.Bilinear;
                prefilter.wrapMode = TextureWrapMode.Clamp;

                // Pass 0 : Extraction des hautes lumieres (soft-knee + anti-halo Mini-LED)
                Graphics.Blit(src, prefilter, _mat, 0);

                // Pass 1 : Descente Dual-Kawase
                RenderTexture prev = prefilter;
                for (int i = 0; i < desiredLevels; i++)
                {
                    w = Mathf.Max(2, w / 2);
                    h = Mathf.Max(2, h / 2);
                    RenderTexture down = RenderTexture.GetTemporary(w, h, 0, rtFormat);
                    down.filterMode = FilterMode.Bilinear;
                    down.wrapMode = TextureWrapMode.Clamp;
                    _mat.SetFloat(PropKawaseOffset, 1.0f + i * 0.35f);
                    Graphics.Blit(prev, down, _mat, 1);
                    _pyramid[i] = down;
                    usedLevels = i + 1;
                    prev = down;
                    if (w <= 4 || h <= 4) break;
                }

                // Pass 2 : Remontee Dual-Kawase (filtre tente 8 taps)
                for (int i = usedLevels - 1; i > 0; i--)
                {
                    _mat.SetFloat(PropKawaseOffset, 1.15f + i * 0.25f);
                    Graphics.Blit(_pyramid[i], _pyramid[i - 1], _mat, 2);
                }

                RenderTexture finalBloom = usedLevels > 0 ? _pyramid[0] : prefilter;
                if (usedLevels > 0)
                {
                    _mat.SetFloat(PropKawaseOffset, 1.1f);
                    Graphics.Blit(_pyramid[0], prefilter, _mat, 2);
                    finalBloom = prefilter;
                }

                // Pass 3 : Composite final + Tonemapping HDR/XDR + OLED/Mini-LED + Dithering
                _mat.SetTexture(PropBloomTex, finalBloom);
                Graphics.Blit(src, dest, _mat, 3);
            }
            finally
            {
                if (prefilter != null) RenderTexture.ReleaseTemporary(prefilter);
                for (int i = 0; i < usedLevels; i++)
                {
                    if (_pyramid[i] != null)
                    {
                        RenderTexture.ReleaseTemporary(_pyramid[i]);
                        _pyramid[i] = null;
                    }
                }
            }
        }
    }
}
