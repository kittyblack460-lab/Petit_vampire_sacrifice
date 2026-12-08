#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace CrimsonCampus
{
    internal static partial class CrimsonGamepadHaptics
    {
        /// <summary>
        /// Pont natif macOS vers GameController (GCDeviceHaptics) + CoreHaptics (CHHapticEngine) via libobjc.
        /// Utilise un unique CHHapticPatternPlayer continu module dynamiquement pour compatibilite
        /// optimale sur moteurs ERM (Xbox, DualShock 4) et LRA (DualSense, Switch Pro).
        /// </summary>
        private static class MacCoreHapticsBridge
        {
            private const int RtldNow = 2;
            private const float BaseEventSharpness = 0.25f;

            [DllImport("/usr/lib/libSystem.B.dylib")]
            private static extern IntPtr dlopen(string path, int mode);

            [DllImport("/usr/lib/libSystem.B.dylib")]
            private static extern IntPtr dlsym(IntPtr handle, string symbol);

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
            private static extern IntPtr MsgIntPtrIntPtr(IntPtr receiver, IntPtr selector, IntPtr arg1);

            [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
            private static extern IntPtr MsgIntPtrIntPtrULong(IntPtr receiver, IntPtr selector, IntPtr arg1, ulong arg2);

            [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
            private static extern IntPtr MsgIntPtrIntPtrFloat(IntPtr receiver, IntPtr selector, IntPtr arg1, float arg2);

            [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
            private static extern IntPtr MsgIntPtrIntPtrFloatDouble(IntPtr receiver, IntPtr selector, IntPtr arg1, float arg2, double arg3);

            [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
            private static extern IntPtr MsgIntPtrIntPtrIntPtrDoubleDouble(IntPtr receiver, IntPtr selector, IntPtr arg1, IntPtr arg2, double arg3, double arg4);

            [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
            private static extern IntPtr MsgIntPtrIntPtrIntPtrOutIntPtr(IntPtr receiver, IntPtr selector, IntPtr arg1, IntPtr arg2, out IntPtr arg3);

            [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
            private static extern IntPtr MsgIntPtrIntPtrOutIntPtr(IntPtr receiver, IntPtr selector, IntPtr arg1, out IntPtr arg2);

            [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
            private static extern byte MsgByteIntPtr(IntPtr receiver, IntPtr selector, IntPtr arg1);

            [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
            private static extern byte MsgByteOutIntPtr(IntPtr receiver, IntPtr selector, out IntPtr arg1);

            [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
            private static extern byte MsgByteDoubleOutIntPtr(IntPtr receiver, IntPtr selector, double arg1, out IntPtr arg2);

            [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
            private static extern byte MsgByteIntPtrDoubleOutIntPtr(IntPtr receiver, IntPtr selector, IntPtr arg1, double arg2, out IntPtr arg3);

            [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
            private static extern void MsgVoid(IntPtr receiver, IntPtr selector);

            [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
            private static extern void MsgVoidByte(IntPtr receiver, IntPtr selector, byte arg1);

            [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
            private static extern void MsgVoidIntPtr(IntPtr receiver, IntPtr selector, IntPtr arg1);

            private static bool _symbolsInit;
            private static bool _symbolsOk;
            private static volatile bool _shutdownLocked;

            public static void ResetForSession()
            {
                _shutdownLocked = false;
            }

            private static IntPtr _clsNSArray;
            private static IntPtr _clsCHHapticEvent;
            private static IntPtr _clsCHHapticEventParameter;
            private static IntPtr _clsCHHapticDynamicParameter;
            private static IntPtr _clsCHHapticPattern;

            private static IntPtr _selAlloc;
            private static IntPtr _selRetain;
            private static IntPtr _selRelease;
            private static IntPtr _selRespondsToSelector;
            private static IntPtr _selArray;
            private static IntPtr _selArrayWithObjectsCount;
            private static IntPtr _selHaptics;
            private static IntPtr _selCreateEngineWithLocality;
            private static IntPtr _selSetPlaysHapticsOnly;
            private static IntPtr _selSetAutoShutdownEnabled;
            private static IntPtr _selStartAndReturnError;
            private static IntPtr _selStopWithCompletionHandler;
            private static IntPtr _selCreatePlayerWithPatternError;
            private static IntPtr _selInitWithParameterIdValue;
            private static IntPtr _selInitWithParameterIdValueRelativeTime;
            private static IntPtr _selInitWithEventTypeParametersRelativeTimeDuration;
            private static IntPtr _selInitWithEventsParametersError;
            private static IntPtr _selStartAtTimeError;
            private static IntPtr _selStopAtTimeError;
            private static IntPtr _selSendParametersAtTimeError;
            private static IntPtr _selSetIsMuted;

            private static IntPtr _localityDefault;
            private static IntPtr _localityHandles;
            private static IntPtr _localityAll;
            private static IntPtr _evtTypeContinuous;
            private static IntPtr _evtParamIntensity;
            private static IntPtr _evtParamSharpness;
            private static IntPtr _dynParamIntensity;
            private static IntPtr _dynParamSharpness;
            private static double _infiniteDuration = 3600.0;

            private static IntPtr _scratchObjBuffer;

            private static IntPtr _boundController;
            private static bool _controllerHasHaptics;
            private static IntPtr _engine;
            private static IntPtr _player;
            private static bool _engineStarted;
            private static bool _playerPlaying;
            private static float _nextRetryTime;
            private static int _consecutiveFailures;

            private static void EnsureSymbols()
            {
                if (_symbolsInit) return;
                _symbolsInit = true;

                try
                {
                    IntPtr gcHandle = dlopen("/System/Library/Frameworks/GameController.framework/GameController", RtldNow);
                    IntPtr chHandle = dlopen("/System/Library/Frameworks/CoreHaptics.framework/CoreHaptics", RtldNow);
                    if (gcHandle == IntPtr.Zero || chHandle == IntPtr.Zero) return;

                    _clsNSArray = objc_getClass("NSArray");
                    _clsCHHapticEvent = objc_getClass("CHHapticEvent");
                    _clsCHHapticEventParameter = objc_getClass("CHHapticEventParameter");
                    _clsCHHapticDynamicParameter = objc_getClass("CHHapticDynamicParameter");
                    _clsCHHapticPattern = objc_getClass("CHHapticPattern");
                    if (_clsNSArray == IntPtr.Zero || _clsCHHapticEvent == IntPtr.Zero ||
                        _clsCHHapticEventParameter == IntPtr.Zero || _clsCHHapticDynamicParameter == IntPtr.Zero ||
                        _clsCHHapticPattern == IntPtr.Zero)
                        return;

                    _localityDefault = ReadExportedObjCString(gcHandle, "GCHapticsLocalityDefault");
                    _localityHandles = ReadExportedObjCString(gcHandle, "GCHapticsLocalityHandles");
                    _localityAll = ReadExportedObjCString(gcHandle, "GCHapticsLocalityAll");
                    _evtTypeContinuous = ReadExportedObjCString(chHandle, "CHHapticEventTypeHapticContinuous");
                    _evtParamIntensity = ReadExportedObjCString(chHandle, "CHHapticEventParameterIDHapticIntensity");
                    _evtParamSharpness = ReadExportedObjCString(chHandle, "CHHapticEventParameterIDHapticSharpness");
                    _dynParamIntensity = ReadExportedObjCString(chHandle, "CHHapticDynamicParameterIDHapticIntensityControl");
                    _dynParamSharpness = ReadExportedObjCString(chHandle, "CHHapticDynamicParameterIDHapticSharpnessControl");

                    if (_localityDefault == IntPtr.Zero || _evtTypeContinuous == IntPtr.Zero ||
                        _evtParamIntensity == IntPtr.Zero || _evtParamSharpness == IntPtr.Zero ||
                        _dynParamIntensity == IntPtr.Zero || _dynParamSharpness == IntPtr.Zero)
                        return;

                    IntPtr infSym = dlsym(gcHandle, "GCHapticDurationInfinite");
                    if (infSym != IntPtr.Zero)
                    {
                        float f = BitConverter.ToSingle(BitConverter.GetBytes(Marshal.ReadInt32(infSym)), 0);
                        if (!float.IsNaN(f) && f > 1f)
                            _infiniteDuration = f;
                    }

                    _selAlloc = sel_registerName("alloc");
                    _selRetain = sel_registerName("retain");
                    _selRelease = sel_registerName("release");
                    _selRespondsToSelector = sel_registerName("respondsToSelector:");
                    _selArray = sel_registerName("array");
                    _selArrayWithObjectsCount = sel_registerName("arrayWithObjects:count:");
                    _selHaptics = sel_registerName("haptics");
                    _selCreateEngineWithLocality = sel_registerName("createEngineWithLocality:");
                    _selSetPlaysHapticsOnly = sel_registerName("setPlaysHapticsOnly:");
                    _selSetAutoShutdownEnabled = sel_registerName("setAutoShutdownEnabled:");
                    _selStartAndReturnError = sel_registerName("startAndReturnError:");
                    _selStopWithCompletionHandler = sel_registerName("stopWithCompletionHandler:");
                    _selCreatePlayerWithPatternError = sel_registerName("createPlayerWithPattern:error:");
                    _selInitWithParameterIdValue = sel_registerName("initWithParameterID:value:");
                    _selInitWithParameterIdValueRelativeTime = sel_registerName("initWithParameterID:value:relativeTime:");
                    _selInitWithEventTypeParametersRelativeTimeDuration = sel_registerName("initWithEventType:parameters:relativeTime:duration:");
                    _selInitWithEventsParametersError = sel_registerName("initWithEvents:parameters:error:");
                    _selStartAtTimeError = sel_registerName("startAtTime:error:");
                    _selStopAtTimeError = sel_registerName("stopAtTime:error:");
                    _selSendParametersAtTimeError = sel_registerName("sendParameters:atTime:error:");
                    _selSetIsMuted = sel_registerName("setIsMuted:");

                    _scratchObjBuffer = Marshal.AllocHGlobal(IntPtr.Size * 4);
                    _symbolsOk = true;
                }
                catch
                {
                    _symbolsOk = false;
                }
            }

            private static IntPtr ReadExportedObjCString(IntPtr libHandle, string symbolName)
            {
                IntPtr sym = dlsym(libHandle, symbolName);
                if (sym == IntPtr.Zero) return IntPtr.Zero;
                return Marshal.ReadIntPtr(sym);
            }

            private static IntPtr MakeNSArray1(IntPtr a)
            {
                Marshal.WriteIntPtr(_scratchObjBuffer, 0, a);
                return MsgIntPtrIntPtrULong(_clsNSArray, _selArrayWithObjectsCount, _scratchObjBuffer, 1UL);
            }

            private static IntPtr MakeNSArray2(IntPtr a, IntPtr b)
            {
                Marshal.WriteIntPtr(_scratchObjBuffer, 0, a);
                Marshal.WriteIntPtr(_scratchObjBuffer, IntPtr.Size, b);
                return MsgIntPtrIntPtrULong(_clsNSArray, _selArrayWithObjectsCount, _scratchObjBuffer, 2UL);
            }

            private static void ReleaseBoundController()
            {
                if (_boundController == IntPtr.Zero) return;
                IntPtr prev = _boundController;
                _boundController = IntPtr.Zero;
                if (!_symbolsOk || _selRelease == IntPtr.Zero) return;
                IntPtr pool = objc_autoreleasePoolPush();
                try
                {
                    MsgVoid(prev, _selRelease);
                }
                catch
                {
                }
                finally
                {
                    objc_autoreleasePoolPop(pool);
                }
            }

            public static bool BindController(IntPtr controllerPtr)
            {
                if (_shutdownLocked) return false;
                EnsureSymbols();
                if (!_symbolsOk) return false;

                if (controllerPtr == _boundController)
                    return _controllerHasHaptics;

                TeardownEngine();
                ReleaseBoundController();
                _controllerHasHaptics = false;
                _consecutiveFailures = 0;
                _nextRetryTime = 0f;

                if (controllerPtr == IntPtr.Zero)
                    return false;

                IntPtr pool = objc_autoreleasePoolPush();
                try
                {
                    if (MsgByteIntPtr(controllerPtr, _selRespondsToSelector, _selHaptics) == 0)
                        return false;

                    IntPtr haptics = MsgIntPtr(controllerPtr, _selHaptics);
                    if (haptics == IntPtr.Zero)
                        return false;

                    MsgIntPtr(controllerPtr, _selRetain);
                    _boundController = controllerPtr;
                    _controllerHasHaptics = true;
                    return true;
                }
                catch
                {
                    _boundController = IntPtr.Zero;
                    _controllerHasHaptics = false;
                    return false;
                }
                finally
                {
                    objc_autoreleasePoolPop(pool);
                }
            }

            private static bool EnsureEngineAndPlayer()
            {
                if (_shutdownLocked) return false;
                if (_engine != IntPtr.Zero && _player != IntPtr.Zero)
                    return true;

                if (!_symbolsOk || !_controllerHasHaptics || _boundController == IntPtr.Zero)
                    return false;

                if (Time.unscaledTime < _nextRetryTime)
                    return false;

                IntPtr pool = objc_autoreleasePoolPush();
                IntPtr evtPInt = IntPtr.Zero;
                IntPtr evtPSharp = IntPtr.Zero;
                IntPtr evt = IntPtr.Zero;
                IntPtr pat = IntPtr.Zero;
                try
                {
                    IntPtr haptics = MsgIntPtr(_boundController, _selHaptics);
                    if (haptics == IntPtr.Zero)
                    {
                        _controllerHasHaptics = false;
                        return false;
                    }

                    IntPtr eng = MsgIntPtrIntPtr(haptics, _selCreateEngineWithLocality, _localityDefault);
                    if (eng == IntPtr.Zero && _localityHandles != IntPtr.Zero)
                        eng = MsgIntPtrIntPtr(haptics, _selCreateEngineWithLocality, _localityHandles);
                    if (eng == IntPtr.Zero && _localityAll != IntPtr.Zero)
                        eng = MsgIntPtrIntPtr(haptics, _selCreateEngineWithLocality, _localityAll);
                    if (eng == IntPtr.Zero)
                    {
                        _nextRetryTime = Time.unscaledTime + 1.0f;
                        return false;
                    }

                    MsgIntPtr(eng, _selRetain);
                    _engine = eng;

                    if (MsgByteIntPtr(_engine, _selRespondsToSelector, _selSetPlaysHapticsOnly) != 0)
                        MsgVoidByte(_engine, _selSetPlaysHapticsOnly, 1);
                    if (MsgByteIntPtr(_engine, _selRespondsToSelector, _selSetAutoShutdownEnabled) != 0)
                        MsgVoidByte(_engine, _selSetAutoShutdownEnabled, 0);

                    evtPInt = MsgIntPtrIntPtrFloat(
                        MsgIntPtr(_clsCHHapticEventParameter, _selAlloc),
                        _selInitWithParameterIdValue,
                        _evtParamIntensity,
                        1.0f);
                    evtPSharp = MsgIntPtrIntPtrFloat(
                        MsgIntPtr(_clsCHHapticEventParameter, _selAlloc),
                        _selInitWithParameterIdValue,
                        _evtParamSharpness,
                        BaseEventSharpness);
                    if (evtPInt == IntPtr.Zero || evtPSharp == IntPtr.Zero)
                    {
                        TeardownEngine();
                        _nextRetryTime = Time.unscaledTime + 1.0f;
                        return false;
                    }

                    IntPtr evtParamsArr = MakeNSArray2(evtPInt, evtPSharp);
                    evt = MsgIntPtrIntPtrIntPtrDoubleDouble(
                        MsgIntPtr(_clsCHHapticEvent, _selAlloc),
                        _selInitWithEventTypeParametersRelativeTimeDuration,
                        _evtTypeContinuous,
                        evtParamsArr,
                        0.0,
                        _infiniteDuration);
                    if (evt == IntPtr.Zero)
                    {
                        TeardownEngine();
                        _nextRetryTime = Time.unscaledTime + 1.0f;
                        return false;
                    }

                    IntPtr eventsArr = MakeNSArray1(evt);
                    IntPtr emptyDynArr = MsgIntPtr(_clsNSArray, _selArray);
                    pat = MsgIntPtrIntPtrIntPtrOutIntPtr(
                        MsgIntPtr(_clsCHHapticPattern, _selAlloc),
                        _selInitWithEventsParametersError,
                        eventsArr,
                        emptyDynArr,
                        out _);
                    if (pat == IntPtr.Zero)
                    {
                        TeardownEngine();
                        _nextRetryTime = Time.unscaledTime + 1.0f;
                        return false;
                    }

                    IntPtr player = MsgIntPtrIntPtrOutIntPtr(_engine, _selCreatePlayerWithPatternError, pat, out _);
                    if (player == IntPtr.Zero)
                    {
                        TeardownEngine();
                        _nextRetryTime = Time.unscaledTime + 1.0f;
                        return false;
                    }

                    MsgIntPtr(player, _selRetain);
                    _player = player;
                    _engineStarted = false;
                    _playerPlaying = false;
                    return true;
                }
                catch
                {
                    TeardownEngine();
                    _nextRetryTime = Time.unscaledTime + 1.0f;
                    return false;
                }
                finally
                {
                    if (pat != IntPtr.Zero) MsgVoid(pat, _selRelease);
                    if (evt != IntPtr.Zero) MsgVoid(evt, _selRelease);
                    if (evtPSharp != IntPtr.Zero) MsgVoid(evtPSharp, _selRelease);
                    if (evtPInt != IntPtr.Zero) MsgVoid(evtPInt, _selRelease);
                    objc_autoreleasePoolPop(pool);
                }
            }

            public static void ApplyContinuous(float intensity, float sharpness)
            {
                if (_shutdownLocked) return;
                if (!EnsureEngineAndPlayer()) return;

                IntPtr pool = objc_autoreleasePoolPush();
                IntPtr dynInt = IntPtr.Zero;
                IntPtr dynSharp = IntPtr.Zero;
                try
                {
                    if (!_engineStarted)
                    {
                        if (MsgByteOutIntPtr(_engine, _selStartAndReturnError, out _) == 0)
                        {
                            HandlePlaybackFailure();
                            return;
                        }
                        _engineStarted = true;
                    }

                    bool supportsMute = MsgByteIntPtr(_player, _selRespondsToSelector, _selSetIsMuted) != 0;
                    bool justStarted = false;
                    if (!_playerPlaying)
                    {
                        if (supportsMute) MsgVoidByte(_player, _selSetIsMuted, 1);
                        if (MsgByteDoubleOutIntPtr(_player, _selStartAtTimeError, 0.0, out _) == 0)
                        {
                            if (supportsMute) MsgVoidByte(_player, _selSetIsMuted, 0);
                            HandlePlaybackFailure();
                            return;
                        }
                        _playerPlaying = true;
                        justStarted = true;
                    }

                    float clampedInt = Mathf.Clamp01(intensity);
                    float sharpOffset = Mathf.Clamp(sharpness - BaseEventSharpness, -1f, 1f);

                    dynInt = MsgIntPtrIntPtrFloatDouble(
                        MsgIntPtr(_clsCHHapticDynamicParameter, _selAlloc),
                        _selInitWithParameterIdValueRelativeTime,
                        _dynParamIntensity,
                        clampedInt,
                        0.0);
                    dynSharp = MsgIntPtrIntPtrFloatDouble(
                        MsgIntPtr(_clsCHHapticDynamicParameter, _selAlloc),
                        _selInitWithParameterIdValueRelativeTime,
                        _dynParamSharpness,
                        sharpOffset,
                        0.0);

                    if (dynInt != IntPtr.Zero && dynSharp != IntPtr.Zero)
                    {
                        IntPtr arr = MakeNSArray2(dynInt, dynSharp);
                        if (MsgByteIntPtrDoubleOutIntPtr(_player, _selSendParametersAtTimeError, arr, 0.0, out _) == 0)
                        {
                            if (justStarted && supportsMute) MsgVoidByte(_player, _selSetIsMuted, 0);
                            HandlePlaybackFailure();
                            return;
                        }
                    }

                    if (justStarted && supportsMute)
                        MsgVoidByte(_player, _selSetIsMuted, 0);

                    _consecutiveFailures = 0;
                }
                catch
                {
                    HandlePlaybackFailure();
                }
                finally
                {
                    if (dynSharp != IntPtr.Zero) MsgVoid(dynSharp, _selRelease);
                    if (dynInt != IntPtr.Zero) MsgVoid(dynInt, _selRelease);
                    objc_autoreleasePoolPop(pool);
                }
            }

            private static void HandlePlaybackFailure()
            {
                _engineStarted = false;
                _playerPlaying = false;
                _consecutiveFailures++;
                if (_consecutiveFailures >= 2)
                {
                    TeardownEngine();
                    _consecutiveFailures = 0;
                }
                _nextRetryTime = Time.unscaledTime + 0.5f;
            }

            public static void StopPlayback()
            {
                if (_shutdownLocked || !_symbolsOk || _player == IntPtr.Zero || !_playerPlaying) return;

                IntPtr pool = objc_autoreleasePoolPush();
                try
                {
                    MsgByteDoubleOutIntPtr(_player, _selStopAtTimeError, 0.0, out _);
                }
                catch
                {
                }
                finally
                {
                    _playerPlaying = false;
                    objc_autoreleasePoolPop(pool);
                }
            }

            private static void TeardownEngine()
            {
                if (!_symbolsOk) return;
                if (_player == IntPtr.Zero && _engine == IntPtr.Zero) return;

                IntPtr pool = objc_autoreleasePoolPush();
                try
                {
                    if (_player != IntPtr.Zero)
                    {
                        if (_playerPlaying)
                            MsgByteDoubleOutIntPtr(_player, _selStopAtTimeError, 0.0, out _);
                        MsgVoid(_player, _selRelease);
                        _player = IntPtr.Zero;
                    }
                    if (_engine != IntPtr.Zero)
                    {
                        if (_engineStarted)
                            MsgVoidIntPtr(_engine, _selStopWithCompletionHandler, IntPtr.Zero);
                        MsgVoid(_engine, _selRelease);
                        _engine = IntPtr.Zero;
                    }
                }
                catch
                {
                    _player = IntPtr.Zero;
                    _engine = IntPtr.Zero;
                }
                finally
                {
                    _engineStarted = false;
                    _playerPlaying = false;
                    objc_autoreleasePoolPop(pool);
                }
            }

            public static void Shutdown()
            {
                bool alreadyCleaned = _shutdownLocked
                    && _engine == IntPtr.Zero
                    && _player == IntPtr.Zero
                    && _boundController == IntPtr.Zero
                    && _scratchObjBuffer == IntPtr.Zero;
                if (alreadyCleaned) return;

                _shutdownLocked = true;
                TeardownEngine();
                ReleaseBoundController();
                _controllerHasHaptics = false;
                if (_scratchObjBuffer != IntPtr.Zero)
                {
                    Marshal.FreeHGlobal(_scratchObjBuffer);
                    _scratchObjBuffer = IntPtr.Zero;
                    _symbolsInit = false;
                    _symbolsOk = false;
                }
            }
        }
    }
}
#endif
