using System;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Gestionnaire du retour lumineux RGB pour manettes PlayStation (DualSense / DualShock 4).
    /// - Combine une couleur d'ambiance fluide (campus, danger/proximite, Lune de Sang, boss, mort)
    ///   et des flashs lumineux synchronises avec les evenements gameplay (nouvelle fille, sacrifice, mort...).
    /// - Throttling intelligent (~18 Hz) pour ne jamais saturer le lien Bluetooth DualSense.
    /// </summary>
    internal static partial class CrimsonGamepadLight
    {
        public static bool IsSupported => _macSupported;
        public static Color CurrentOutputColor { get; private set; } = Color.black;

        private static bool _macSupported;
        private static Color _ambientColor = new Color(0.45f, 0.06f, 0.22f, 1f);
        private static Color _smoothedColor = new Color(0.45f, 0.06f, 0.22f, 1f);

        private static Color _flashColor = Color.white;
        private static Color _flashTailColor = Color.white;
        private static float _flashDuration;
        private static float _flashTimeLeft;
        private static float _flashHoldRatio = 0.45f;
        private static int _flashPriority;
        private static bool _flashJustTriggered;
        private static bool _forceImmediatePush;

        private static Color _lastSentColor = new Color(-1f, -1f, -1f, 1f);
        private static float _nextSendTime;

        private const float SendIntervalSec = 0.055f; // ~18 Hz max sur Bluetooth DualSense
        private const float ColorChangeThresholdSqr = 0.0012f;

        public static void ResetForSession()
        {
#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
            MacDeviceLightBridge.ResetForSession();
#endif
        }

        public static void BindMacController(IntPtr controllerPtr)
        {
#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
            bool wasSupported = _macSupported;
            _macSupported = MacDeviceLightBridge.BindController(controllerPtr);
            if (_macSupported && !wasSupported)
            {
                _lastSentColor = new Color(-1f, -1f, -1f, 1f);
                _forceImmediatePush = true;
            }
            else if (!_macSupported)
            {
                CurrentOutputColor = Color.black;
                _lastSentColor = new Color(-1f, -1f, -1f, 1f);
            }
#else
            _macSupported = false;
#endif
        }

        public static void SetAmbient(Color color)
        {
            _ambientColor = ClampRgb(color);
        }

        public static void TriggerFlash(Color color, float duration, int priority = 1, float holdRatio = 0.45f)
        {
            TriggerDualStageFlash(color, color, duration, priority, holdRatio);
        }

        public static void TriggerDualStageFlash(Color startColor, Color endColor, float duration, int priority = 1, float holdRatio = 0.45f)
        {
            if (!_macSupported || duration <= 0.02f) return;
            if (_flashTimeLeft > 0f && priority < _flashPriority) return;

            _flashColor = ClampRgb(startColor);
            _flashTailColor = ClampRgb(endColor);
            _flashDuration = Mathf.Clamp(duration, 0.05f, 1.6f);
            _flashTimeLeft = _flashDuration;
            _flashHoldRatio = Mathf.Clamp(holdRatio, 0.15f, 0.85f);
            _flashPriority = priority;
            _flashJustTriggered = true;
            _forceImmediatePush = true;
        }

        public static void ClearFlash()
        {
            _flashTimeLeft = 0f;
            _flashPriority = 0;
            _flashJustTriggered = false;
        }

        public static void Shutdown()
        {
            ClearFlash();
#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
            MacDeviceLightBridge.Shutdown();
#endif
            _macSupported = false;
            _lastSentColor = new Color(-1f, -1f, -1f, 1f);
            CurrentOutputColor = Color.black;
        }

        public static void Tick(float unscaledDt)
        {
            float dt = Mathf.Clamp(unscaledDt, 0f, 0.1f);
            if (_flashJustTriggered)
            {
                _flashJustTriggered = false;
            }
            else if (_flashTimeLeft > 0f)
            {
                _flashTimeLeft = Mathf.Max(0f, _flashTimeLeft - dt);
                if (_flashTimeLeft <= 0f)
                    _flashPriority = 0;
            }

            if (!_macSupported)
                return;

            Color target = _ambientColor;
            if (_flashTimeLeft > 0f && _flashDuration > 0.001f)
            {
                float elapsed = Mathf.Clamp(_flashDuration - _flashTimeLeft, 0f, _flashDuration);
                float progress = elapsed / _flashDuration;
                Color flashSample = Color.Lerp(_flashColor, _flashTailColor, progress);
                float weight;
                if (progress <= _flashHoldRatio)
                {
                    weight = 1f;
                }
                else
                {
                    float tail = Mathf.Clamp01((1f - progress) / (1f - _flashHoldRatio));
                    weight = tail * tail;
                }
                target = Color.Lerp(_ambientColor, flashSample, weight);
            }

            if (_forceImmediatePush)
            {
                _smoothedColor = target;
            }
            else
            {
                float rate = Mathf.Min(1f, dt * 11f);
                _smoothedColor = Color.Lerp(_smoothedColor, target, rate);
            }

            CurrentOutputColor = _smoothedColor;
            float now = Time.unscaledTime;

            float dr = _smoothedColor.r - _lastSentColor.r;
            float dg = _smoothedColor.g - _lastSentColor.g;
            float db = _smoothedColor.b - _lastSentColor.b;
            float distSqr = dr * dr + dg * dg + db * db;

            bool firstPush = _lastSentColor.r < 0f;
            if (_forceImmediatePush || firstPush || (now >= _nextSendTime && distSqr >= ColorChangeThresholdSqr))
            {
                _lastSentColor = _smoothedColor;
                _nextSendTime = now + SendIntervalSec;
                _forceImmediatePush = false;
#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
                MacDeviceLightBridge.ApplyColor(_smoothedColor.r, _smoothedColor.g, _smoothedColor.b);
#endif
            }
        }

        private static Color ClampRgb(Color c)
        {
            return new Color(Mathf.Clamp01(c.r), Mathf.Clamp01(c.g), Mathf.Clamp01(c.b), 1f);
        }
    }
}
