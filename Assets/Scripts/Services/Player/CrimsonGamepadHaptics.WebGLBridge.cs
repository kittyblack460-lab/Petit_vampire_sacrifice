#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
using UnityEngine;

namespace CrimsonCampus
{
    internal static partial class CrimsonGamepadHaptics
    {
        /// <summary>
        /// Pont WebGL vers l'API W3C Gamepad Haptics (vibrationActuator dual-rumble)
        /// compatible manettes Xbox et PlayStation (DualSense / DualShock 4) sur Chrome/Edge/Firefox.
        /// </summary>
        private static class WebGLGamepadHapticsBridge
        {
            [DllImport("__Internal")]
            private static extern int GamepadHaptics_IsSupported();

            [DllImport("__Internal")]
            private static extern void GamepadHaptics_Apply(float strongMagnitude, float weakMagnitude, int durationMs);

            [DllImport("__Internal")]
            private static extern void GamepadHaptics_Stop();

            private static bool _supported;
            private static float _nextProbeTime = -1f;

            public static bool RefreshSupported(bool controllerConnected)
            {
                float now = Time.unscaledTime;
                if (now < _nextProbeTime && !controllerConnected)
                    return _supported;

                if (now >= _nextProbeTime)
                {
                    _nextProbeTime = now + 0.75f;
                    try { _supported = GamepadHaptics_IsSupported() != 0; }
                    catch { _supported = false; }
                }
                return _supported;
            }

            public static void ApplyContinuous(float intensity, float sharpness)
            {
                if (!_supported) return;
                float clampedInt = Mathf.Clamp01(intensity);
                float clampedSharp = Mathf.Clamp01(sharpness);
                if (clampedInt <= 0.005f)
                {
                    StopPlayback();
                    return;
                }

                float strong = Mathf.Clamp01(clampedInt * Mathf.Clamp01(1.12f - clampedSharp * 0.72f));
                float weak = Mathf.Clamp01(clampedInt * Mathf.Clamp01(0.45f + clampedSharp * 0.70f));
                try { GamepadHaptics_Apply(strong, weak, 120); } catch { }
            }

            public static void StopPlayback()
            {
                if (!_supported) return;
                try { GamepadHaptics_Stop(); } catch { }
            }

            public static void Shutdown()
            {
                StopPlayback();
                _supported = false;
            }
        }
    }
}
#endif
