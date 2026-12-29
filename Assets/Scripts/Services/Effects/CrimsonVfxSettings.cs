using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Gestion centralisee des effets visuels (VFX) : niveau de densite (Desactive / Reduit / Normal / Eleve)
    /// et secousses/flashs ecran. Persiste automatiquement via PlayerPrefs.
    /// </summary>
    public static class CrimsonVfxSettings
    {
        public const string PrefVfxLevel = "cc_vfx_level";
        public const string PrefScreenShake = "cc_screen_shake";

        public const int LevelOff = 0;
        public const int LevelLow = 1;
        public const int LevelNormal = 2;
        public const int LevelHigh = 3;
        public const int LevelCount = 4;

        private static bool _initialized;
        private static int _vfxLevel = LevelNormal;
        private static bool _screenShakeEnabled = true;

        public static int VfxLevel
        {
            get
            {
                EnsureInitialized();
                return _vfxLevel;
            }
        }

        public static bool ScreenShakeEnabled
        {
            get
            {
                EnsureInitialized();
                return _screenShakeEnabled;
            }
        }

        public static bool AmbientEnabled => VfxLevel > LevelOff;
        public static bool DecorativeFxEnabled => VfxLevel > LevelOff;

        public static float ParticleScale
        {
            get
            {
                switch (VfxLevel)
                {
                    case LevelOff: return 0f;
                    case LevelLow: return 0.45f;
                    case LevelHigh: return 1.35f;
                    default: return 1.0f;
                }
            }
        }

        public static float OverlayIntensity
        {
            get
            {
                switch (VfxLevel)
                {
                    case LevelOff: return 0.22f;
                    case LevelLow: return 0.58f;
                    case LevelHigh: return 1.18f;
                    default: return 1.0f;
                }
            }
        }

        public static float FlashIntensity
        {
            get
            {
                float baseScale = OverlayIntensity;
                if (!ScreenShakeEnabled) baseScale *= 0.35f;
                return baseScale;
            }
        }

        public static void Initialize()
        {
            _initialized = true;
            _vfxLevel = Mathf.Clamp(PlayerPrefs.GetInt(PrefVfxLevel, LevelNormal), LevelOff, LevelHigh);
            _screenShakeEnabled = PlayerPrefs.GetInt(PrefScreenShake, 1) == 1;
        }

        private static void EnsureInitialized()
        {
            if (!_initialized) Initialize();
        }

        public static void SetVfxLevel(int level, bool persist = true)
        {
            EnsureInitialized();
            _vfxLevel = Mathf.Clamp(level, LevelOff, LevelHigh);
            if (persist) PlayerPrefs.SetInt(PrefVfxLevel, _vfxLevel);
        }

        public static void SetScreenShakeEnabled(bool enabled)
        {
            EnsureInitialized();
            _screenShakeEnabled = enabled;
            PlayerPrefs.SetInt(PrefScreenShake, _screenShakeEnabled ? 1 : 0);
        }

        public static int ScaleCount(int baseCount, int minWhenEnabled = 1)
        {
            if (baseCount <= 0) return 0;
            int lvl = VfxLevel;
            if (lvl <= LevelOff) return 0;
            if (lvl == LevelNormal) return baseCount;
            int scaled = Mathf.RoundToInt(baseCount * ParticleScale);
            return Mathf.Max(minWhenEnabled, scaled);
        }

        public static bool AllowAmbientEmitterTick(int index)
        {
            int lvl = VfxLevel;
            if (lvl <= LevelOff) return false;
            if (lvl == LevelLow) return (index & 1) == 0;
            return true;
        }

        public static string GetLevelLabel()
        {
            switch (VfxLevel)
            {
                case LevelOff:
                    return CrimsonLoc.T("Desactive");
                case LevelLow:
                    return CrimsonLoc.T("Reduit");
                case LevelHigh:
                    return CrimsonLoc.T("Eleve");
                default:
                    return CrimsonLoc.T("Normal");
            }
        }
    }
}
