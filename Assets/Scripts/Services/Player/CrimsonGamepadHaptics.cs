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
        public static bool IsSupported => _macSupported || _winSupported || _webglSupported;
        public static float CurrentOutputIntensity { get; private set; }

        private static bool _macSupported;
        private static bool _winSupported;
        private static bool _webglSupported;
        private static float _continuousIntensity;
        private static float _continuousSharpness = 0.2f;

        private static float _pulsePeakIntensity;
        private static float _pulseSharpness = 0.5f;
        private static float _pulseDuration;
        private static float _pulseTimeLeft;
        private static bool _pulseJustTriggered;
        private static bool _forceImmediatePush;

        private static float _smoothedIntensity;
        private static float _smoothedSharpness = 0.25f;
        private static float _lastSentIntensity = -1f;
        private static float _lastSentSharpness = -1f;
        private static float _nextSendTime;
        private static float _silentSince = -1f;

        private const float SendIntervalSec = 0.040f; // ~25 Hz max sur Bluetooth / USB
        private const float IdleStopDelaySec = 0.28f;
        private const float PulsePlateauRatio = 0.62f;

        public static void ResetForSession()
        {
#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
            MacCoreHapticsBridge.ResetForSession();
#endif
        }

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

        public static void RefreshPlatformSupport(bool controllerConnected)
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            _winSupported = WindowsXInputHapticsBridge.RefreshConnected(controllerConnected);
            if (!_winSupported && _lastSentIntensity > 0f)
            {
                CurrentOutputIntensity = 0f;
                _smoothedIntensity = 0f;
                _lastSentIntensity = 0f;
            }
#else
            _winSupported = false;
#endif

#if UNITY_WEBGL && !UNITY_EDITOR
            _webglSupported = WebGLGamepadHapticsBridge.RefreshSupported(controllerConnected);
            if (!_webglSupported && _lastSentIntensity > 0f)
            {
                CurrentOutputIntensity = 0f;
                _smoothedIntensity = 0f;
                _lastSentIntensity = 0f;
            }
#else
            _webglSupported = false;
#endif
        }

        public static void SetContinuous(float intensity, float sharpness)
        {
            _continuousIntensity = Mathf.Clamp01(intensity);
            _continuousSharpness = Mathf.Clamp01(sharpness);
        }

        public static void TriggerPulse(float intensity, float sharpness, float duration, bool forceOverride = false)
        {
            if (!Enabled || duration <= 0.005f || intensity <= 0.01f) return;

            float clampedInt = Mathf.Clamp01(intensity);
            float currentPulse = GetCurrentPulseIntensity();
            if (forceOverride || clampedInt >= currentPulse * 0.80f)
            {
                _pulsePeakIntensity = clampedInt;
                _pulseSharpness = Mathf.Clamp01(sharpness);
                _pulseDuration = Mathf.Clamp(duration, 0.035f, 0.90f);
                _pulseTimeLeft = _pulseDuration;
                _pulseJustTriggered = true;
                _forceImmediatePush = true;
            }
        }

        public static void StopAll()
        {
            _continuousIntensity = 0f;
            _pulsePeakIntensity = 0f;
            _pulseTimeLeft = 0f;
            _pulseJustTriggered = false;
            _smoothedIntensity = 0f;
            CurrentOutputIntensity = 0f;
            _lastSentIntensity = 0f;
            _silentSince = -1f;
            _forceImmediatePush = false;
#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
            MacCoreHapticsBridge.StopPlayback();
#endif
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            WindowsXInputHapticsBridge.StopPlayback();
#endif
#if UNITY_WEBGL && !UNITY_EDITOR
            WebGLGamepadHapticsBridge.StopPlayback();
#endif
        }

        public static void Shutdown()
        {
            StopAll();
#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
            MacCoreHapticsBridge.Shutdown();
#endif
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            WindowsXInputHapticsBridge.Shutdown();
#endif
#if UNITY_WEBGL && !UNITY_EDITOR
            WebGLGamepadHapticsBridge.Shutdown();
#endif
            _macSupported = false;
            _winSupported = false;
            _webglSupported = false;
        }

        public static void Tick(float unscaledDt)
        {
            float dt = Mathf.Clamp(unscaledDt, 0f, 0.1f);
            if (_pulseJustTriggered)
            {
                // Conserve 100% du pic sur la frame de declenchement (essentiel pour les mini impulsions sur moteurs ERM Xbox)
                _pulseJustTriggered = false;
            }
            else if (_pulseTimeLeft > 0f)
            {
                _pulseTimeLeft = Mathf.Max(0f, _pulseTimeLeft - dt);
            }

            if (!Enabled || !IsSupported)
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

            // Lissage reactif a la montee (instantane sur impulsion) et doux a la descente
            if (_forceImmediatePush || targetInt > _smoothedIntensity)
            {
                float rate = _forceImmediatePush ? 1f : Mathf.Min(1f, dt * 18f);
                _smoothedIntensity = Mathf.Lerp(_smoothedIntensity, targetInt, rate);
            }
            else
            {
                _smoothedIntensity = Mathf.Lerp(_smoothedIntensity, targetInt, Mathf.Min(1f, dt * 12f));
            }
            _smoothedSharpness = Mathf.Lerp(_smoothedSharpness, targetSharp, _forceImmediatePush ? 1f : Mathf.Min(1f, dt * 16f));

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
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
                    WindowsXInputHapticsBridge.StopPlayback();
#endif
#if UNITY_WEBGL && !UNITY_EDITOR
                    WebGLGamepadHapticsBridge.StopPlayback();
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
            float elapsed = Mathf.Clamp(_pulseDuration - _pulseTimeLeft, 0f, _pulseDuration);
            float progress = elapsed / _pulseDuration;
            // Maintien plein plateau pendant 62% de la duree (permet aux moteurs ERM Xbox/PS4 de monter en regime
            // et donne un ressenti franc sur DualSense) puis decroissance douce sur les 38% restants.
            if (progress <= PulsePlateauRatio)
                return _pulsePeakIntensity;

            float tail = Mathf.Clamp01((1f - progress) / (1f - PulsePlateauRatio));
            return _pulsePeakIntensity * tail * tail;
        }

        private static void PushOutput(float intensity, float sharpness, float now)
        {
            _lastSentIntensity = intensity;
            _lastSentSharpness = sharpness;
            _nextSendTime = now + SendIntervalSec;
#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
            if (_macSupported)
                MacCoreHapticsBridge.ApplyContinuous(intensity, sharpness);
#endif
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if (_winSupported)
                WindowsXInputHapticsBridge.ApplyContinuous(intensity, sharpness);
#endif
#if UNITY_WEBGL && !UNITY_EDITOR
            if (_webglSupported)
                WebGLGamepadHapticsBridge.ApplyContinuous(intensity, sharpness);
#endif
        }
    }
}
