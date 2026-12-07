#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace CrimsonCampus
{
    internal static partial class CrimsonGamepadHaptics
    {
        /// <summary>
        /// Pont natif Windows XInput (xinput1_4 / xinput1_3 / xinput9_1_0) pour manettes Xbox
        /// et manettes PlayStation via Steam Input / DS4Windows / Proton.
        /// </summary>
        private static class WindowsXInputHapticsBridge
        {
            private const uint ErrorSuccess = 0;

            [StructLayout(LayoutKind.Sequential)]
            private struct XInputGamepad
            {
                public ushort wButtons;
                public byte bLeftTrigger;
                public byte bRightTrigger;
                public short sThumbLX;
                public short sThumbLY;
                public short sThumbRX;
                public short sThumbRY;
            }

            [StructLayout(LayoutKind.Sequential)]
            private struct XInputState
            {
                public uint dwPacketNumber;
                public XInputGamepad Gamepad;
            }

            [StructLayout(LayoutKind.Sequential)]
            private struct XInputVibration
            {
                public ushort wLeftMotorSpeed;
                public ushort wRightMotorSpeed;
            }

            [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
            private static extern IntPtr LoadLibraryW(string lpLibFileName);

            [DllImport("kernel32.dll", CharSet = CharSet.Ansi, ExactSpelling = true, SetLastError = true)]
            private static extern IntPtr GetProcAddress(IntPtr hModule, string procName);

            [DllImport("kernel32.dll", SetLastError = true)]
            private static extern bool FreeLibrary(IntPtr hModule);

            [UnmanagedFunctionPointer(CallingConvention.Winapi)]
            private delegate uint XInputGetStateDelegate(uint dwUserIndex, out XInputState pState);

            [UnmanagedFunctionPointer(CallingConvention.Winapi)]
            private delegate uint XInputSetStateDelegate(uint dwUserIndex, ref XInputVibration pVibration);

            private static readonly string[] CandidateDlls = { "xinput1_4.dll", "xinput1_3.dll", "xinput9_1_0.dll" };

            private static bool _initTried;
            private static bool _available;
            private static IntPtr _dllHandle;
            private static XInputGetStateDelegate _getState;
            private static XInputSetStateDelegate _setState;

            private static int _activeSlot = -1;
            private static float _nextScanTime = -1f;
            private static bool _lastWasNonZero;

            private static void EnsureInit()
            {
                if (_initTried) return;
                _initTried = true;

                try
                {
                    for (int i = 0; i < CandidateDlls.Length; i++)
                    {
                        IntPtr handle = LoadLibraryW(CandidateDlls[i]);
                        if (handle == IntPtr.Zero) continue;

                        IntPtr pGet = GetProcAddress(handle, "XInputGetState");
                        IntPtr pSet = GetProcAddress(handle, "XInputSetState");
                        if (pGet != IntPtr.Zero && pSet != IntPtr.Zero)
                        {
                            _dllHandle = handle;
                            _getState = (XInputGetStateDelegate)Marshal.GetDelegateForFunctionPointer(pGet, typeof(XInputGetStateDelegate));
                            _setState = (XInputSetStateDelegate)Marshal.GetDelegateForFunctionPointer(pSet, typeof(XInputSetStateDelegate));
                            _available = true;
                            return;
                        }
                        FreeLibrary(handle);
                    }
                }
                catch
                {
                    _available = false;
                }
            }

            public static bool RefreshConnected(bool legacyConnected)
            {
                EnsureInit();
                if (!_available) return false;

                float now = Time.unscaledTime;
                if (_activeSlot >= 0 && now < _nextScanTime)
                    return true;
                if (_activeSlot < 0 && !legacyConnected && now < _nextScanTime)
                    return false;

                _nextScanTime = now + 0.75f;

                try
                {
                    if (_activeSlot >= 0)
                    {
                        if (_getState((uint)_activeSlot, out _) == ErrorSuccess)
                            return true;
                        _activeSlot = -1;
                    }

                    for (uint slot = 0; slot < 4; slot++)
                    {
                        if (_getState(slot, out _) == ErrorSuccess)
                        {
                            _activeSlot = (int)slot;
                            return true;
                        }
                    }
                }
                catch
                {
                    _activeSlot = -1;
                }

                return false;
            }

            public static void ApplyContinuous(float intensity, float sharpness)
            {
                if (!_available || _activeSlot < 0) return;

                float clampedInt = Mathf.Clamp01(intensity);
                float clampedSharp = Mathf.Clamp01(sharpness);

                // Repartition naturelle sur double moteur ERM :
                // - Moteur gauche (basses / lourd) : dominant sur mort et sacrifice
                // - Moteur droit (aigus / leger) : precis sur mini vibration de nouvelle fille
                float leftGain = clampedInt <= 0.001f ? 0f : Mathf.Clamp01(clampedInt * Mathf.Clamp01(1.12f - clampedSharp * 0.72f));
                float rightGain = clampedInt <= 0.001f ? 0f : Mathf.Clamp01(clampedInt * Mathf.Clamp01(0.45f + clampedSharp * 0.70f));

                XInputVibration vib = new XInputVibration
                {
                    wLeftMotorSpeed = (ushort)Mathf.RoundToInt(leftGain * 65535f),
                    wRightMotorSpeed = (ushort)Mathf.RoundToInt(rightGain * 65535f)
                };

                try
                {
                    uint res = _setState((uint)_activeSlot, ref vib);
                    if (res != ErrorSuccess)
                    {
                        _activeSlot = -1;
                        _lastWasNonZero = false;
                        return;
                    }
                    _lastWasNonZero = vib.wLeftMotorSpeed > 0 || vib.wRightMotorSpeed > 0;
                }
                catch
                {
                    _activeSlot = -1;
                    _lastWasNonZero = false;
                }
            }

            public static void StopPlayback()
            {
                if (!_available || _activeSlot < 0 || !_lastWasNonZero) return;

                try
                {
                    XInputVibration zero = default;
                    _setState((uint)_activeSlot, ref zero);
                }
                catch
                {
                }
                finally
                {
                    _lastWasNonZero = false;
                }
            }

            public static void Shutdown()
            {
                StopPlayback();
                _activeSlot = -1;
                _getState = null;
                _setState = null;
                if (_dllHandle != IntPtr.Zero)
                {
                    try { FreeLibrary(_dllHandle); } catch { }
                    _dllHandle = IntPtr.Zero;
                }
                _available = false;
                _initTried = false;
            }
        }
    }
}
#endif
