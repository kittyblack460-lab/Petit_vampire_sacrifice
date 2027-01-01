using System;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Detection et reglages dedies au Steam Deck (SteamOS natif, Proton, Gamescope, Big Picture).
    /// Fournit : detection automatique de la console, echelle UI portable, limite FPS economique,
    /// et masquage automatique du curseur souris en mode manette.
    /// </summary>
    public static class CrimsonSteamDeck
    {
        public const string PrefUiScaleMode = "cc_ui_scale_mode"; // 0=Auto, 1=100%, 2=110%, 3=120%
        public const string PrefFpsCapMode = "cc_fps_cap_mode";   // 0=Auto, 1=90, 2=60, 3=45, 4=40, 5=30

        public static readonly int[] FpsCapValues = { 0, 90, 60, 45, 40, 30 };
        public static readonly float[] UiScaleMultipliers = { 0f, 1.00f, 1.10f, 1.20f };

        private static bool _initialized;

        public static bool IsSteamDeck { get; private set; }
        public static bool IsOledModel { get; private set; }
        public static bool IsLcdModel => IsSteamDeck && !IsOledModel;
        public static bool IsBigPictureOrGamepadUi { get; private set; }
        public static bool IsGamescope { get; private set; }
        public static bool IsGamescopeHdrEnvEnabled { get; private set; }
        public static bool IsSteamDeckOrConsoleUi => IsSteamDeck || IsBigPictureOrGamepadUi || IsGamescope;
        public static bool IsHandheldBatteryProfile => IsSteamDeck;

        public static int UiScaleMode { get; private set; }
        public static int FpsCapMode { get; private set; }

        public static void Initialize()
        {
            if (_initialized) return;
            _initialized = true;

            DetectEnvironment();

            UiScaleMode = Mathf.Clamp(PlayerPrefs.GetInt(PrefUiScaleMode, 0), 0, UiScaleMultipliers.Length - 1);
            FpsCapMode = Mathf.Clamp(PlayerPrefs.GetInt(PrefFpsCapMode, 0), 0, FpsCapValues.Length - 1);

            ApplyFrameRateCap();
        }

        private static void DetectEnvironment()
        {
            bool envDeck = IsEnvTruthy("SteamDeck") || IsEnvTruthy("STEAM_DECK") || IsEnvTruthy("STEAM_COMPAT_CLIENT_INSTALL_PATH") && IsEnvContains("STEAM_COMPAT_DATA_PATH", "/home/deck");
            bool envGamescope = !string.IsNullOrEmpty(SafeGetEnv("GAMESCOPE_WAYLAND_DISPLAY"))
                || IsEnvContains("XDG_CURRENT_DESKTOP", "gamescope")
                || IsEnvContains("DESKTOP_SESSION", "gamescope");
            bool envBigPic = IsEnvTruthy("SteamTenfoot") || IsEnvTruthy("SteamGamepadUI") || IsEnvTruthy("STEAM_GAMEPADUI");

            string gpu = (SystemInfo.graphicsDeviceName ?? "").ToLowerInvariant();
            string cpu = (SystemInfo.processorType ?? "").ToLowerInvariant();
            string model = (SystemInfo.deviceModel ?? "").ToLowerInvariant();

            bool hwOled = gpu.Contains("sephiroth")
                || gpu.Contains("galileo")
                || cpu.Contains("amd custom apu 0932")
                || model.Contains("galileo")
                || model.Contains("steam deck oled");

            bool hwDeck = hwOled
                || gpu.Contains("amd custom gpu 0405")
                || gpu.Contains("vangogh")
                || cpu.Contains("amd custom apu 0405")
                || model.Contains("jupiter")
                || model.Contains("steam deck");

            bool hdrEnv = IsEnvTruthy("ENABLE_HDR_WSI")
                || IsEnvTruthy("DXVK_HDR")
                || IsEnvTruthy("GAMESCOPE_HDR");

            IsGamescope = envGamescope;
            IsSteamDeck = envDeck || hwDeck;
            IsOledModel = hwOled || (IsSteamDeck && GetDisplayRefreshRate() >= 85);
            IsGamescopeHdrEnvEnabled = hdrEnv;
            IsBigPictureOrGamepadUi = envBigPic;
        }

        public static bool ShouldDefaultToGamepad()
        {
            Initialize();
            return IsSteamDeckOrConsoleUi;
        }

        public static float GetUiScaleMultiplier()
        {
            Initialize();
            if (UiScaleMode > 0 && UiScaleMode < UiScaleMultipliers.Length)
                return UiScaleMultipliers[UiScaleMode];

            // Mode Auto : leger agrandissement (+8%) sur l'ecran 7 pouces du Steam Deck pour une lisibilite optimale
            return IsSteamDeck ? 1.08f : 1.00f;
        }

        public static void SetUiScaleMode(int mode)
        {
            Initialize();
            UiScaleMode = Mathf.Clamp(mode, 0, UiScaleMultipliers.Length - 1);
            PlayerPrefs.SetInt(PrefUiScaleMode, UiScaleMode);
        }

        public static string GetUiScaleLabel()
        {
            Initialize();
            switch (UiScaleMode)
            {
                case 0: return IsSteamDeck ? "Auto (Deck)" : "Auto";
                case 1: return "100%";
                case 2: return "110%";
                case 3: return "120%";
                default: return "Auto";
            }
        }

        public static void SetFpsCapMode(int mode)
        {
            Initialize();
            FpsCapMode = Mathf.Clamp(mode, 0, FpsCapValues.Length - 1);
            PlayerPrefs.SetInt(PrefFpsCapMode, FpsCapMode);
            ApplyFrameRateCap();
        }

        public static string GetFpsCapLabel()
        {
            Initialize();
            if (FpsCapMode == 0)
            {
                int refresh = GetDisplayRefreshRate();
                return refresh > 0 ? $"Auto ({refresh} Hz)" : "Auto";
            }
            return FpsCapValues[FpsCapMode] + " FPS";
        }

        public static void ApplyFrameRateCap()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            // En WebGL, requestAnimationFrame pilote la synchronisation verticale nativement
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            return;
#else
            int cap = (FpsCapMode >= 0 && FpsCapMode < FpsCapValues.Length) ? FpsCapValues[FpsCapMode] : 0;
            if (Application.isMobilePlatform && cap <= 0) cap = 60;
            if (cap <= 0)
            {
                // Auto : VSync natif (respecte Gamescope / 40Hz / 60Hz / 90Hz sur Steam Deck sans surchauffe)
                QualitySettings.vSyncCount = 1;
                Application.targetFrameRate = -1;
            }
            else
            {
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = cap;
            }
#endif
        }

        public static string GetPlatformBadge()
        {
            Initialize();
            if (IsSteamDeck)
            {
                string tier = IsOledModel ? "Steam Deck OLED" : "Steam Deck LCD";
                if (Application.platform == RuntimePlatform.LinuxPlayer) return tier + " (SteamOS)";
                if (Application.platform == RuntimePlatform.WindowsPlayer) return tier + " (Proton)";
                return tier;
            }
            if (Application.platform == RuntimePlatform.WebGLPlayer) return "WebGL (Portable)";
            if (Application.platform == RuntimePlatform.LinuxPlayer) return "Linux";
            if (Application.platform == RuntimePlatform.WindowsPlayer) return "Windows";
            if (Application.platform == RuntimePlatform.OSXPlayer || Application.platform == RuntimePlatform.OSXEditor) return "macOS";
            return "";
        }

        private static int GetDisplayRefreshRate()
        {
            try
            {
#if UNITY_2022_2_OR_NEWER
                double hz = Screen.currentResolution.refreshRateRatio.value;
#else
                double hz = Screen.currentResolution.refreshRate;
#endif
                if (hz >= 24.0 && hz <= 360.0)
                    return Mathf.RoundToInt((float)hz);
            }
            catch { }
            return 60;
        }

        private static string SafeGetEnv(string key)
        {
            try { return Environment.GetEnvironmentVariable(key) ?? ""; }
            catch { return ""; }
        }

        private static bool IsEnvTruthy(string key)
        {
            string val = SafeGetEnv(key).Trim();
            return val == "1" || val.Equals("true", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsEnvContains(string key, string needle)
        {
            string val = SafeGetEnv(key);
            return !string.IsNullOrEmpty(val) && val.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
