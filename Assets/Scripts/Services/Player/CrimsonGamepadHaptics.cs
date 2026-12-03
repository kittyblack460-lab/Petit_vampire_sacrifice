using System;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Gestionnaire haptique manette :
    /// - Combine une vibration continue (proximite des ennemis) et des impulsions tactiles ponctuelles.
    /// - Sur macOS : pilote nativement GCDeviceHaptics + CoreHaptics.framework (Xbox, DualSense, DualShock 4, Switch Pro, MFi).
    /// - Throttling intelligent (~22 Hz) pour eviter toute saturation Bluetooth et arret propre quand inactif.
    /// </summary>
    internal static partial class CrimsonGamepadHaptics
    {
        public static bool Enabled { get; set; } = true;
        public static bool IsSupported => _macSupported;
        public static float CurrentOutputIntensity { get; private set; }

        private static bool _macSupported;
        private static float _continuousIntensity;
        private static float _continuousSharpness = 0.2f;

        private static float _pulsePeakIntensity;
        private static float _pulseSharpness = 0.5f;
        private static float _pulseDuration;
        private static float _pulseTimeLeft;
        private static bool _forceImmediatePush;

        private static float _smoothedIntensity;
        private static float _smoothedSharpness = 0.25f;
        private static float _lastSentIntensity = -1f;
        private static float _lastSentSharpness = -1f;
        private static float _nextSendTime;
        private static float _silentSince = -1f;

        private const float SendIntervalSec = 0.045f; // ~22 Hz max sur Bluetooth
        private const float IdleStopDelaySec = 0.28f;

        public static void BindMacController(IntPtr controllerPtr)
        {
#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
            _macSupported = MacCoreHapticsBridge.BindController(controllerPtr);
            if (!_macSupported)
            {
                CurrentOutputIntensity = 0f;
                _smoothedIntensity = 0f;
                _lastSentIntensity = 0f;
            }
#else
            _macSupported = false;
#endif
        }

        public static void SetContinuous(float intensity, float sharpness)
        {
            _continuousIntensity = Mathf.Clamp01(intensity);
            _continuousSharpness = Mathf.Clamp01(sharpness);
        }

        public static void TriggerPulse(float intensity, float sharpness, float duration)
        {
            if (!Enabled || duration <= 0.005f || intensity <= 0.01f) return;

            float clampedInt = Mathf.Clamp01(intensity);
            float currentPulse = GetCurrentPulseIntensity();
            if (clampedInt >= currentPulse * 0.85f)
            {
                _pulsePeakIntensity = clampedInt;
                _pulseSharpness = Mathf.Clamp01(sharpness);
                _pulseDuration = Mathf.Clamp(duration, 0.03f, 0.65f);
                _pulseTimeLeft = _pulseDuration;
                _forceImmediatePush = true;
            }
        }

        public static void StopAll()
        {
            _continuousIntensity = 0f;
            _pulsePeakIntensity = 0f;
            _pulseTimeLeft = 0f;
            _smoothedIntensity = 0f;
            CurrentOutputIntensity = 0f;
            _lastSentIntensity = 0f;
            _silentSince = -1f;
            _forceImmediatePush = false;
#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
            MacCoreHapticsBridge.StopPlayback();
#endif
        }

        public static void Shutdown()
        {
            StopAll();
#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
            MacCoreHapticsBridge.Shutdown();
#endif
            _macSupported = false;
        }

        public static void Tick(float unscaledDt)
        {
            float dt = Mathf.Clamp(unscaledDt, 0f, 0.1f);
            if (_pulseTimeLeft > 0f)
                _pulseTimeLeft = Mathf.Max(0f, _pulseTimeLeft - dt);

            if (!Enabled || !_macSupported)
            {
                if (_lastSentIntensity > 0f || CurrentOutputIntensity > 0f)
                    StopAll();
                return;
            }

            float pulseInt = GetCurrentPulseIntensity();
            float contInt = _continuousIntensity;

            float targetInt;
            float targetSharp;
            if (pulseInt > 0.005f)
            {
                // Melange naturel : l'impulsion prend le dessus tout en gardant un peu du fond de proximite
                targetInt = Mathf.Clamp01(Mathf.Max(pulseInt, contInt) + Mathf.Min(pulseInt, contInt) * 0.18f);
                float pulseWeight = pulseInt / Mathf.Max(0.001f, pulseInt + contInt);
                targetSharp = Mathf.Lerp(_continuousSharpness, _pulseSharpness, pulseWeight);
            }
            else
            {
                targetInt = contInt;
                targetSharp = _continuousSharpness;
            }

            // Lissage reactif a la montee (surtout sur impulsion) et doux a la descente
            if (_forceImmediatePush || targetInt > _smoothedIntensity)
            {
                float rate = _forceImmediatePush ? 1f : Mathf.Min(1f, dt * 16f);
                _smoothedIntensity = Mathf.Lerp(_smoothedIntensity, targetInt, rate);
            }
            else
            {
                _smoothedIntensity = Mathf.Lerp(_smoothedIntensity, targetInt, Mathf.Min(1f, dt * 10f));
            }
            _smoothedSharpness = Mathf.Lerp(_smoothedSharpness, targetSharp, _forceImmediatePush ? 1f : Mathf.Min(1f, dt * 14f));

            if (_smoothedIntensity < 0.012f && targetInt < 0.012f)
                _smoothedIntensity = 0f;

            CurrentOutputIntensity = _smoothedIntensity;
            float now = Time.unscaledTime;

            if (_smoothedIntensity <= 0f)
            {
                if (_lastSentIntensity > 0f)
                {
                    PushOutput(0f, _smoothedSharpness, now);
                    _silentSince = now;
                }
                else if (_silentSince >= 0f && now - _silentSince >= IdleStopDelaySec)
                {
                    _silentSince = -1f;
#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
                    MacCoreHapticsBridge.StopPlayback();
#endif
                }
                _forceImmediatePush = false;
                return;
            }

            _silentSince = -1f;

            bool wakingUp = _lastSentIntensity <= 0f;
            bool significantChange = Mathf.Abs(_smoothedIntensity - _lastSentIntensity) >= 0.015f
                || Mathf.Abs(_smoothedSharpness - _lastSentSharpness) >= 0.035f;

            if (_forceImmediatePush || wakingUp || (now >= _nextSendTime && significantChange))
            {
                PushOutput(_smoothedIntensity, _smoothedSharpness, now);
                _forceImmediatePush = false;
            }
        }

        private static float GetCurrentPulseIntensity()
        {
            if (_pulseTimeLeft <= 0f || _pulseDuration <= 0.001f) return 0f;
            float norm = Mathf.Clamp01(_pulseTimeLeft / _pulseDuration);
            // Decroissance quadratique douce pour une sensation nette sans coupure brusque
            return _pulsePeakIntensity * norm * norm;
        }

        private static void PushOutput(float intensity, float sharpness, float now)
        {
            _lastSentIntensity = intensity;
            _lastSentSharpness = sharpness;
            _nextSendTime = now + SendIntervalSec;
#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
            MacCoreHapticsBridge.ApplyContinuous(intensity, sharpness);
#endif
        }
    }
}
