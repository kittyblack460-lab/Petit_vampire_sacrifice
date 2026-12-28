using System;
using UnityEngine;

namespace CrimsonCampus
{
    public enum DisplayPanelPreset
    {
        Auto = 0,
        StandardSdr = 1,
        Oled = 2,
        MiniLedXdr = 3,
        HdrDesktop = 4
    }

    public enum HdrOutputMode
    {
        Auto = 0,
        ForceOn = 1,
        ForceOff = 2
    }

    public enum UltrawideHudMode
    {
        Auto = 0,
        Safe16x9 = 1,
        Wide21x9 = 2,
        FullWidth = 3
    }

    public enum UltrawideCameraMode
    {
        Balanced = 0,
        FullExpand = 1,
        Framed16x9 = 2
    }

    /// <summary>
    /// Profil d'affichage unifie : detection HDR / Apple XDR (EDR) / OLED / Mini-LED / Steam Deck OLED
    /// et reglages Ultrawide (zone sure HUD, camera, calibrage Paper White & Peak Nits, bloom).
    /// </summary>
    public static class CrimsonDisplayProfile
    {
        public const string PrefPanelPreset = "cc_disp_panel";
        public const string PrefHdrMode = "cc_disp_hdr_mode";
        public const string PrefPaperWhite = "cc_disp_paper_white";
        public const string PrefPeakNits = "cc_disp_peak_nits";
        public const string PrefBloomIntensity = "cc_disp_bloom";
        public const string PrefHudBrightness = "cc_disp_hud_bright";
        public const string PrefUltrawideHud = "cc_disp_uw_hud";
        public const string PrefUltrawideCam = "cc_disp_uw_cam";

        public const float MinPaperWhiteNits = 120f;
        public const float MaxPaperWhiteNits = 400f;
        public const float MinPeakNits = 400f;
        public const float MaxPeakNits = 1600f;

        private static bool _initialized;
        private static float _nextPollUnscaledTime;
        private static int _lastScreenW;
        private static int _lastScreenH;
        private static bool _hasCustomPeakNits;
        private static bool _hasCustomPaperWhite;
        private static bool _hasCustomHudBrightness;

        public static DisplayPanelPreset PanelPreset { get; private set; }
        public static HdrOutputMode HdrMode { get; private set; }
        public static UltrawideHudMode UltrawideHud { get; private set; }
        public static UltrawideCameraMode UltrawideCamera { get; private set; }

        public static float PaperWhiteNits { get; private set; } = 220f;
        public static float PeakNits { get; private set; } = 1000f;
        public static float BloomIntensity { get; private set; } = 1.0f;
        public static float HudBrightnessScale { get; private set; } = 1.0f;

        // Etat materiel detecte
        public static bool IsUnityHdrAvailable { get; private set; }
        public static bool IsUnityHdrActive { get; private set; }
        public static bool IsMacXdrAvailable { get; private set; }
        public static bool IsMacEdrActive { get; private set; }
        public static float DetectedMaxNits { get; private set; } = 300f;
        public static float DetectedMinNits { get; private set; } = 0.05f;
        public static string ActiveColorGamutLabel { get; private set; } = "sRGB";
        public static string DetectedDisplayName { get; private set; } = "";

        public static bool IsHdrHardwareAvailable =>
            IsUnityHdrAvailable || IsMacXdrAvailable || CrimsonSteamDeck.IsOledModel;

        public static bool IsHdrOutputActive
        {
            get
            {
                if (QualitySettings.activeColorSpace != ColorSpace.Linear) return false;
                if (HdrMode == HdrOutputMode.ForceOff) return false;
                if (IsUnityHdrActive) return true;
                if (IsMacEdrActive) return true;
                if (HdrMode == HdrOutputMode.ForceOn && IsHdrHardwareAvailable) return true;
                return false;
            }
        }

        public static DisplayPanelPreset EffectivePanelPreset
        {
            get
            {
                if (QualitySettings.activeColorSpace != ColorSpace.Linear)
                    return DisplayPanelPreset.StandardSdr;
                if (PanelPreset != DisplayPanelPreset.Auto)
                    return PanelPreset;
                return DetectAutoPanelPreset();
            }
        }

        public static bool IsOledProfileActive =>
            QualitySettings.activeColorSpace == ColorSpace.Linear && EffectivePanelPreset == DisplayPanelPreset.Oled;
        public static bool IsMiniLedXdrProfileActive =>
            QualitySettings.activeColorSpace == ColorSpace.Linear && EffectivePanelPreset == DisplayPanelPreset.MiniLedXdr;
        public static bool IsHighDynamicVisualActive =>
            IsHdrOutputActive || EffectivePanelPreset == DisplayPanelPreset.Oled
            || EffectivePanelPreset == DisplayPanelPreset.MiniLedXdr
            || EffectivePanelPreset == DisplayPanelPreset.HdrDesktop;

        public static float AspectRatio => Screen.width / Mathf.Max(1f, (float)Screen.height);
        public static bool IsUltrawide => AspectRatio >= 2.05f;
        public static bool IsSuperUltrawide => AspectRatio >= 2.85f;

        public static float EffectivePaperWhiteNits
        {
            get
            {
                if (_hasCustomPaperWhite)
                    return Mathf.Clamp(PaperWhiteNits, MinPaperWhiteNits, MaxPaperWhiteNits);
                if (IsOledProfileActive) return 200f;
                if (IsMiniLedXdrProfileActive) return 250f;
                return 220f;
            }
        }

        public static float EffectivePeakNits
        {
            get
            {
                if (_hasCustomPeakNits)
                    return Mathf.Clamp(PeakNits, MinPeakNits, MaxPeakNits);
                return Mathf.Clamp(DetectedMaxNits, MinPeakNits, MaxPeakNits);
            }
        }

        public static float EffectiveHudBrightnessScale
        {
            get
            {
                if (QualitySettings.activeColorSpace != ColorSpace.Linear)
                    return 1.0f;
                if (_hasCustomHudBrightness)
                    return Mathf.Clamp(HudBrightnessScale, 0.75f, 1.0f);
                return IsOledProfileActive ? 0.92f : 1.0f;
            }
        }

        public static float EffectiveHdrPeakRatio
        {
            get
            {
                if (!IsHdrOutputActive) return 1.0f;
                float ratio = EffectivePeakNits / Mathf.Max(80f, EffectivePaperWhiteNits);
                return Mathf.Clamp(ratio, 1.5f, 9.0f);
            }
        }

        private static bool _shuttingDown;

        public static void Initialize()
        {
            _shuttingDown = false;
#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
            MacDisplayBridge.ResetForSession();
#endif
            if (_initialized) return;
            _initialized = true;

            CrimsonSteamDeck.Initialize();

            PanelPreset = (DisplayPanelPreset)Mathf.Clamp(PlayerPrefs.GetInt(PrefPanelPreset, 0), 0, 4);
            HdrMode = (HdrOutputMode)Mathf.Clamp(PlayerPrefs.GetInt(PrefHdrMode, 0), 0, 2);
            UltrawideHud = (UltrawideHudMode)Mathf.Clamp(PlayerPrefs.GetInt(PrefUltrawideHud, 0), 0, 3);
            UltrawideCamera = (UltrawideCameraMode)Mathf.Clamp(PlayerPrefs.GetInt(PrefUltrawideCam, 0), 0, 2);

            _hasCustomPaperWhite = PlayerPrefs.HasKey(PrefPaperWhite);
            PaperWhiteNits = Mathf.Clamp(PlayerPrefs.GetFloat(PrefPaperWhite, 220f), MinPaperWhiteNits, MaxPaperWhiteNits);

            _hasCustomPeakNits = PlayerPrefs.HasKey(PrefPeakNits);
            PeakNits = Mathf.Clamp(PlayerPrefs.GetFloat(PrefPeakNits, 1000f), MinPeakNits, MaxPeakNits);

            float defaultBloom = CrimsonSteamDeck.IsSteamDeck ? 0.80f : 1.00f;
            BloomIntensity = Mathf.Clamp(PlayerPrefs.GetFloat(PrefBloomIntensity, defaultBloom), 0f, 1.5f);

            _hasCustomHudBrightness = PlayerPrefs.HasKey(PrefHudBrightness);
            HudBrightnessScale = Mathf.Clamp(PlayerPrefs.GetFloat(PrefHudBrightness, 1.0f), 0.75f, 1.0f);

            RefreshHardwareCapabilities(true);
            ApplyHdrOutputToEngine();
        }

        public static void BeginShutdown()
        {
            _shuttingDown = true;
#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
            MacDisplayBridge.Shutdown();
#endif
        }

        public static void Tick()
        {
            if (_shuttingDown) return;
            if (!_initialized) Initialize();

            bool sizeChanged = Screen.width != _lastScreenW || Screen.height != _lastScreenH;
            if (!sizeChanged && Time.unscaledTime < _nextPollUnscaledTime) return;

            _lastScreenW = Screen.width;
            _lastScreenH = Screen.height;
            _nextPollUnscaledTime = Time.unscaledTime + 1.0f;

            RefreshHardwareCapabilities(false);
            SyncRuntimeHdrPaperWhite();
        }

        public static void RefreshHardwareCapabilities(bool force)
        {
            IsUnityHdrAvailable = false;
            IsUnityHdrActive = false;
            IsMacXdrAvailable = false;
            IsMacEdrActive = false;
            ActiveColorGamutLabel = "sRGB";
            DetectedDisplayName = "";

            float maxNits = 300f;
            float minNits = 0.05f;

#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
            if (!Application.isBatchMode)
            {
                MacDisplayBridge.Refresh();
                IsMacXdrAvailable = MacDisplayBridge.SupportsEdr;
                IsMacEdrActive = MacDisplayBridge.IsEdrActive;
                DetectedDisplayName = MacDisplayBridge.DisplayName ?? "";
                if (MacDisplayBridge.SupportsEdr)
                {
                    // Sur Apple Liquid Retina XDR, headroom 2.0-16.0 correspond a ~1000-1600 nits pic
                    float estNits = MacDisplayBridge.MaxPotentialEdr >= 2.0f
                        ? Mathf.Clamp(MacDisplayBridge.MaxPotentialEdr * 400f, 1000f, 1600f)
                        : Mathf.Clamp(MacDisplayBridge.MaxPotentialEdr * 500f, 500f, 1000f);
                    maxNits = Mathf.Max(maxNits, estNits);
                    ActiveColorGamutLabel = "Display P3 (EDR)";
                }
            }
#endif

#if UNITY_2022_2_OR_NEWER
            try
            {
                HDROutputSettings hdr = HDROutputSettings.main;
                if (hdr != null)
                {
                    IsUnityHdrAvailable = hdr.available;
                    IsUnityHdrActive = hdr.available && hdr.active;
                    if (hdr.available)
                    {
                        if (hdr.maxToneMapLuminance > 100f)
                            maxNits = Mathf.Clamp(hdr.maxToneMapLuminance, 400f, 1600f);
                        if (hdr.minToneMapLuminance >= 0f && hdr.minToneMapLuminance < 10f)
                            minNits = hdr.minToneMapLuminance;

                        ActiveColorGamutLabel = FormatColorGamut(hdr.displayColorGamut);
                    }
                }
            }
            catch
            {
                // Ignore en batchmode / plateformes sans support HDROutputSettings
            }
#endif

            if (CrimsonSteamDeck.IsOledModel)
            {
                maxNits = Mathf.Max(maxNits, 1000f);
                minNits = 0.0005f;
                if (string.IsNullOrEmpty(DetectedDisplayName))
                    DetectedDisplayName = "Steam Deck OLED";
                if (CrimsonSteamDeck.IsGamescopeHdrEnvEnabled || IsUnityHdrActive)
                    ActiveColorGamutLabel = "HDR10 / P3";
            }
            else if (CrimsonSteamDeck.IsLcdModel && string.IsNullOrEmpty(DetectedDisplayName))
            {
                DetectedDisplayName = "Steam Deck LCD";
            }

            if (EffectivePanelPreset == DisplayPanelPreset.Oled)
                minNits = 0.0005f;

            DetectedMaxNits = maxNits;
            DetectedMinNits = minNits;
        }

        public static void ApplyHdrOutputToEngine()
        {
#if UNITY_2022_2_OR_NEWER
            if (Application.isBatchMode) return;
            try
            {
                HDROutputSettings hdr = HDROutputSettings.main;
                if (hdr == null || !hdr.available) return;

                bool wantHdr = QualitySettings.activeColorSpace == ColorSpace.Linear && HdrMode != HdrOutputMode.ForceOff;
                if (hdr.active != wantHdr)
                    hdr.RequestHDRModeChange(wantHdr);

                if (wantHdr)
                {
                    hdr.automaticHDRTonemapping = true;
                    hdr.paperWhiteNits = EffectivePaperWhiteNits;
                }
                IsUnityHdrActive = hdr.active;
            }
            catch
            {
                // Ignore si le peripherique ne supporte pas le changement dynamique
            }
#endif
            CrimsonHdrMaterials.RefreshAll();
        }

        private static void SyncRuntimeHdrPaperWhite()
        {
#if UNITY_2022_2_OR_NEWER
            if (Application.isBatchMode) return;
            try
            {
                HDROutputSettings hdr = HDROutputSettings.main;
                if (hdr != null && hdr.available && hdr.active)
                {
                    float target = EffectivePaperWhiteNits;
                    if (Mathf.Abs(hdr.paperWhiteNits - target) > 1f)
                        hdr.paperWhiteNits = target;
                    if (!hdr.automaticHDRTonemapping)
                        hdr.automaticHDRTonemapping = true;
                }
            }
            catch { }
#endif
        }

        private static DisplayPanelPreset DetectAutoPanelPreset()
        {
            if (CrimsonSteamDeck.IsOledModel)
                return DisplayPanelPreset.Oled;
            if (CrimsonSteamDeck.IsLcdModel)
                return DisplayPanelPreset.StandardSdr;

#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
            if (MacDisplayBridge.IsLikelyOledMonitor)
                return DisplayPanelPreset.Oled;
            if (MacDisplayBridge.IsAppleXdrOrMiniLed)
                return DisplayPanelPreset.MiniLedXdr;
#endif

            if (IsUnityHdrAvailable)
            {
                if (DetectedMinNits <= 0.005f)
                    return DisplayPanelPreset.Oled;
                if (DetectedMaxNits >= 950f)
                    return DisplayPanelPreset.MiniLedXdr;
                return DisplayPanelPreset.HdrDesktop;
            }

            return DisplayPanelPreset.StandardSdr;
        }

        public static Color GetBackdropColor(Color fallbackSdr)
        {
            return IsOledProfileActive ? Color.black : fallbackSdr;
        }

        public static Color GetOledHudTint(float alpha = 1f)
        {
            float b = EffectiveHudBrightnessScale;
            return new Color(b, b, b, alpha);
        }

        // --- Mutateurs persistants ---

        public static void SetPanelPreset(DisplayPanelPreset preset)
        {
            Initialize();
            PanelPreset = preset;
            PlayerPrefs.SetInt(PrefPanelPreset, (int)preset);
            ApplyHdrOutputToEngine();
        }

        public static void SetHdrMode(HdrOutputMode mode)
        {
            Initialize();
            HdrMode = mode;
            PlayerPrefs.SetInt(PrefHdrMode, (int)mode);
            ApplyHdrOutputToEngine();
        }

        public static void SetPaperWhiteNits(float nits)
        {
            Initialize();
            _hasCustomPaperWhite = true;
            PaperWhiteNits = Mathf.Clamp(Mathf.Round(nits / 10f) * 10f, MinPaperWhiteNits, MaxPaperWhiteNits);
            PlayerPrefs.SetFloat(PrefPaperWhite, PaperWhiteNits);
            SyncRuntimeHdrPaperWhite();
            CrimsonHdrMaterials.RefreshAll();
        }

        public static void SetPeakNits(float nits)
        {
            Initialize();
            _hasCustomPeakNits = true;
            PeakNits = Mathf.Clamp(Mathf.Round(nits / 50f) * 50f, MinPeakNits, MaxPeakNits);
            PlayerPrefs.SetFloat(PrefPeakNits, PeakNits);
            CrimsonHdrMaterials.RefreshAll();
        }

        public static void SetBloomIntensity(float intensity)
        {
            Initialize();
            BloomIntensity = Mathf.Clamp(Mathf.Round(intensity * 10f) / 10f, 0f, 1.5f);
            PlayerPrefs.SetFloat(PrefBloomIntensity, BloomIntensity);
        }

        public static void SetHudBrightnessScale(float scale)
        {
            Initialize();
            _hasCustomHudBrightness = true;
            HudBrightnessScale = Mathf.Clamp(Mathf.Round(scale * 20f) / 20f, 0.75f, 1.0f);
            PlayerPrefs.SetFloat(PrefHudBrightness, HudBrightnessScale);
        }

        public static void SetUltrawideHudMode(UltrawideHudMode mode)
        {
            Initialize();
            UltrawideHud = mode;
            PlayerPrefs.SetInt(PrefUltrawideHud, (int)mode);
        }

        public static void SetUltrawideCameraMode(UltrawideCameraMode mode)
        {
            Initialize();
            UltrawideCamera = mode;
            PlayerPrefs.SetInt(PrefUltrawideCam, (int)mode);
        }

        public static void ResetDisplayDefaults()
        {
            Initialize();
            PlayerPrefs.DeleteKey(PrefPanelPreset);
            PlayerPrefs.DeleteKey(PrefHdrMode);
            PlayerPrefs.DeleteKey(PrefPaperWhite);
            PlayerPrefs.DeleteKey(PrefPeakNits);
            PlayerPrefs.DeleteKey(PrefBloomIntensity);
            PlayerPrefs.DeleteKey(PrefHudBrightness);
            PlayerPrefs.DeleteKey(PrefUltrawideHud);
            PlayerPrefs.DeleteKey(PrefUltrawideCam);

            PanelPreset = DisplayPanelPreset.Auto;
            HdrMode = HdrOutputMode.Auto;
            UltrawideHud = UltrawideHudMode.Auto;
            UltrawideCamera = UltrawideCameraMode.Balanced;
            _hasCustomPaperWhite = false;
            _hasCustomPeakNits = false;
            _hasCustomHudBrightness = false;
            BloomIntensity = CrimsonSteamDeck.IsSteamDeck ? 0.80f : 1.00f;
            PaperWhiteNits = 220f;
            PeakNits = 1000f;
            HudBrightnessScale = 1.0f;

            RefreshHardwareCapabilities(true);
            ApplyHdrOutputToEngine();
        }

        // --- Libelles localises (FR/EN/ES, zero emoji) ---

        public static string GetAspectLabel()
        {
            float a = AspectRatio;
            if (a >= 3.35f) return "32:9";
            if (a >= 2.85f) return "32:10";
            if (a >= 2.25f) return "21:9";
            if (a >= 2.02f) return "19.5:9";
            if (a >= 1.72f) return "16:9";
            if (a >= 1.54f) return "16:10";
            if (a >= 1.44f) return "3:2";
            return "4:3";
        }

        public static string GetPanelPresetLabel()
        {
            Initialize();
            if (PanelPreset == DisplayPanelPreset.Auto)
            {
                string eff = GetShortPanelName(EffectivePanelPreset);
                return $"Auto ({eff})";
            }
            return GetFullPanelName(PanelPreset);
        }

        private static string GetShortPanelName(DisplayPanelPreset p)
        {
            switch (p)
            {
                case DisplayPanelPreset.Oled: return "OLED";
                case DisplayPanelPreset.MiniLedXdr: return "XDR/Mini-LED";
                case DisplayPanelPreset.HdrDesktop: return "HDR";
                default: return "SDR";
            }
        }

        private static string GetFullPanelName(DisplayPanelPreset p)
        {
            switch (p)
            {
                case DisplayPanelPreset.Oled:
                    return CrimsonLoc.Pick("OLED (Noir Pur)", "OLED (True Black)", "OLED (Negro Puro)");
                case DisplayPanelPreset.MiniLedXdr:
                    return "Mini-LED / XDR";
                case DisplayPanelPreset.HdrDesktop:
                    return CrimsonLoc.Pick("HDR Bureau", "Desktop HDR", "HDR Escritorio");
                default:
                    return "Standard SDR";
            }
        }

        public static string GetHdrModeLabel()
        {
            Initialize();
            string stateTag = IsHdrOutputActive
                ? CrimsonLoc.Pick("ACTIF", "ON", "ACTIVO")
                : (IsHdrHardwareAvailable ? "SDR" : CrimsonLoc.Pick("Indispo.", "N/A", "No disp."));
            switch (HdrMode)
            {
                case HdrOutputMode.Auto: return $"Auto ({stateTag})";
                case HdrOutputMode.ForceOn: return CrimsonLoc.Pick6($"Active ({stateTag})", $"On ({stateTag})", $"Activo ({stateTag})", $"An ({stateTag})", $"Attivo ({stateTag})", $"Ativo ({stateTag})");
                default: return CrimsonLoc.Pick("Desactive (SDR)", "Off (SDR)", "Desactivado (SDR)");
            }
        }

        public static string GetUltrawideHudLabel()
        {
            Initialize();
            switch (UltrawideHud)
            {
                case UltrawideHudMode.Safe16x9:
                    return CrimsonLoc.Pick("Centre 16:9", "Center 16:9", "Centro 16:9");
                case UltrawideHudMode.Wide21x9:
                    return CrimsonLoc.Pick("Large 21:9", "Wide 21:9", "Ancho 21:9");
                case UltrawideHudMode.FullWidth:
                    return CrimsonLoc.Pick("Plein bord", "Full edge", "Borde total");
                default:
                    return CrimsonLoc.Pick("Auto (Confort)", "Auto (Comfort)", "Auto (Confort)");
            }
        }

        public static string GetUltrawideCameraLabel()
        {
            Initialize();
            switch (UltrawideCamera)
            {
                case UltrawideCameraMode.FullExpand:
                    return CrimsonLoc.Pick("Etendue (Totale)", "Expanded (Full)", "Extendida (Total)");
                case UltrawideCameraMode.Framed16x9:
                    return CrimsonLoc.Pick("Cadre 16:9", "Framed 16:9", "Marco 16:9");
                default:
                    return CrimsonLoc.Pick("Etendue (Equilibree)", "Expanded (Balanced)", "Extendida (Equil.)");
            }
        }

        public static string GetDisplaySummaryBadge()
        {
            Initialize();
            string name = !string.IsNullOrEmpty(DetectedDisplayName)
                ? DetectedDisplayName
                : CrimsonSteamDeck.GetPlatformBadge();
            if (string.IsNullOrEmpty(name)) name = "Display";

            string hdrPart = IsHdrOutputActive
                ? $"HDR {Mathf.RoundToInt(EffectivePeakNits)} nits | {ActiveColorGamutLabel}"
                : (IsHdrHardwareAvailable
                    ? "SDR (" + CrimsonLoc.Pick6("HDR dispo.", "HDR available", "HDR disp.", "HDR verfugbar", "HDR disp.", "HDR disp.") + $" {Mathf.RoundToInt(DetectedMaxNits)} nits)"
                    : $"SDR | {ActiveColorGamutLabel}");

            return $"{name}  -  {hdrPart}  -  {Screen.width}x{Screen.height} ({GetAspectLabel()})";
        }

        private static string FormatColorGamut(ColorGamut g)
        {
            switch (g)
            {
                case ColorGamut.DisplayP3: return "Display P3";
                case ColorGamut.Rec2020: return "Rec.2020";
                case ColorGamut.DolbyHDR: return "Dolby HDR";
                case ColorGamut.Rec709: return "Rec.709";
                default: return "sRGB";
            }
        }
    }
}
