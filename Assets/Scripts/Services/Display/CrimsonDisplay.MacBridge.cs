#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
using System;
using System.Runtime.InteropServices;

namespace CrimsonCampus
{
    /// <summary>
    /// Pont natif leger vers Apple AppKit (NSScreen) via libobjc.A.dylib.
    /// Detecte en direct la reserve EDR / XDR (Liquid Retina XDR, Pro Display XDR, ecrans HDR externes)
    /// et le nom d'affichage pour choisir automatiquement le profil Mini-LED / XDR ou OLED sur macOS.
    /// </summary>
    internal static class MacDisplayBridge
    {
        [DllImport("/usr/lib/libobjc.A.dylib")]
        private static extern IntPtr objc_getClass(string name);

        [DllImport("/usr/lib/libobjc.A.dylib")]
        private static extern IntPtr sel_registerName(string name);

        [DllImport("/usr/lib/libobjc.A.dylib")]
        private static extern IntPtr objc_autoreleasePoolPush();

        [DllImport("/usr/lib/libobjc.A.dylib")]
        private static extern void objc_autoreleasePoolPop(IntPtr pool);

        [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
        private static extern IntPtr MsgIntPtr(IntPtr receiver, IntPtr selector);

        [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
        private static extern byte MsgByteIntPtr(IntPtr receiver, IntPtr selector, IntPtr arg);

        // Sur macOS ARM64 & x86_64 moderne, CGFloat == double.
        // Sur x86_64 System V ABI, les retours flottants double passent par objc_msgSend_fpret.
        [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
        private static extern double MsgDoubleArm64(IntPtr receiver, IntPtr selector);

        [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend_fpret")]
        private static extern double MsgDoubleX64(IntPtr receiver, IntPtr selector);

        private static bool _initTried;
        private static bool _available;
        private static bool _isArm64;
        private static volatile bool _shutdownLocked;

        public static void ResetForSession()
        {
            _shutdownLocked = false;
        }

        public static void Shutdown()
        {
            _shutdownLocked = true;
        }

        private static IntPtr _clsNSScreen;
        private static IntPtr _selMainScreen;
        private static IntPtr _selRespondsToSelector;
        private static IntPtr _selMaxEdr;
        private static IntPtr _selMaxPotentialEdr;
        private static IntPtr _selMaxRefEdr;
        private static IntPtr _selLocalizedName;
        private static IntPtr _selUtf8String;

        public static float MaxEdr { get; private set; } = 1f;
        public static float MaxPotentialEdr { get; private set; } = 1f;
        public static float MaxReferenceEdr { get; private set; }
        public static string DisplayName { get; private set; } = "";

        public static bool SupportsEdr => MaxPotentialEdr > 1.05f;
        public static bool IsEdrActive => MaxEdr > 1.05f;

        public static bool IsLikelyOledMonitor
        {
            get
            {
                string n = (DisplayName ?? "").ToLowerInvariant();
                return n.Contains("oled") || n.Contains("qd-oled") || n.Contains("woled")
                    || n.Contains("lg tv") || n.Contains("aw3423") || n.Contains("aw3225")
                    || n.Contains("g8") && n.Contains("odyssey")
                    || n.Contains("g9") && n.Contains("oled");
            }
        }

        public static bool IsAppleXdrOrMiniLed
        {
            get
            {
                if (!SupportsEdr || IsLikelyOledMonitor) return false;
                string n = (DisplayName ?? "").ToLowerInvariant();
                if (n.Contains("xdr") || n.Contains("built-in retina") || n.Contains("ecran retina integre")
                    || n.Contains("liquid retina") || n.Contains("mini-led") || n.Contains("miniled"))
                    return true;
                // Un ecran Apple avec mode Reference EDR ou reserve >= 2.0 sans mention OLED est quasi-toujours XDR/Mini-LED
                return MaxReferenceEdr > 1.05f || MaxPotentialEdr >= 2.0f;
            }
        }

        public static void Refresh()
        {
            if (_shutdownLocked) return;
            EnsureInit();
            if (!_available) return;

            IntPtr pool = IntPtr.Zero;
            try
            {
                pool = objc_autoreleasePoolPush();
                IntPtr screen = MsgIntPtr(_clsNSScreen, _selMainScreen);
                if (screen == IntPtr.Zero) return;

                if (Responds(screen, _selMaxPotentialEdr))
                {
                    double pot = CallDouble(screen, _selMaxPotentialEdr);
                    if (!double.IsNaN(pot) && !double.IsInfinity(pot) && pot >= 1.0 && pot <= 32.0)
                        MaxPotentialEdr = (float)pot;
                }

                if (Responds(screen, _selMaxEdr))
                {
                    double cur = CallDouble(screen, _selMaxEdr);
                    if (!double.IsNaN(cur) && !double.IsInfinity(cur) && cur >= 1.0 && cur <= 32.0)
                        MaxEdr = (float)cur;
                }

                if (Responds(screen, _selMaxRefEdr))
                {
                    double rf = CallDouble(screen, _selMaxRefEdr);
                    if (!double.IsNaN(rf) && !double.IsInfinity(rf) && rf >= 0.0 && rf <= 32.0)
                        MaxReferenceEdr = (float)rf;
                }

                if (Responds(screen, _selLocalizedName))
                {
                    IntPtr nsName = MsgIntPtr(screen, _selLocalizedName);
                    if (nsName != IntPtr.Zero)
                    {
                        IntPtr utf8 = MsgIntPtr(nsName, _selUtf8String);
                        if (utf8 != IntPtr.Zero)
                            DisplayName = Marshal.PtrToStringUTF8(utf8) ?? "";
                    }
                }
            }
            catch
            {
                // Repli silencieux SDR si AppKit non disponible (ex. batchmode headless)
            }
            finally
            {
                if (pool != IntPtr.Zero)
                    objc_autoreleasePoolPop(pool);
            }
        }

        private static void EnsureInit()
        {
            if (_initTried) return;
            _initTried = true;

            try
            {
                _isArm64 = RuntimeInformation.ProcessArchitecture == Architecture.Arm64;
                _clsNSScreen = objc_getClass("NSScreen");
                if (_clsNSScreen == IntPtr.Zero) return;

                _selMainScreen = sel_registerName("mainScreen");
                _selRespondsToSelector = sel_registerName("respondsToSelector:");
                _selMaxEdr = sel_registerName("maximumExtendedDynamicRangeColorComponentValue");
                _selMaxPotentialEdr = sel_registerName("maximumPotentialExtendedDynamicRangeColorComponentValue");
                _selMaxRefEdr = sel_registerName("maximumReferenceExtendedDynamicRangeColorComponentValue");
                _selLocalizedName = sel_registerName("localizedName");
                _selUtf8String = sel_registerName("UTF8String");
                _available = true;
            }
            catch
            {
                _available = false;
            }
        }

        private static bool Responds(IntPtr obj, IntPtr sel)
        {
            return obj != IntPtr.Zero && sel != IntPtr.Zero && MsgByteIntPtr(obj, _selRespondsToSelector, sel) != 0;
        }

        private static double CallDouble(IntPtr obj, IntPtr sel)
        {
            return _isArm64 ? MsgDoubleArm64(obj, sel) : MsgDoubleX64(obj, sel);
        }
    }
}
#endif
