#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace CrimsonCampus
{
    internal static partial class CrimsonGamepadLight
    {
        /// <summary>
        /// Pont natif macOS vers Apple GameController.framework (GCDeviceLight + GCColor) via libobjc.
        /// Pilote la barre lumineuse RGB des manettes DualSense, DualSense Edge et DualShock 4,
        /// et restaure automatiquement la couleur d'origine a la fermeture du jeu.
        /// </summary>
        private static class MacDeviceLightBridge
        {
            private const int RtldNow = 2;

            [DllImport("/usr/lib/libSystem.B.dylib")]
            private static extern IntPtr dlopen(string path, int mode);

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
            private static extern IntPtr MsgIntPtrFloatFloatFloat(IntPtr receiver, IntPtr selector, float arg1, float arg2, float arg3);

            [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
            private static extern byte MsgByteIntPtr(IntPtr receiver, IntPtr selector, IntPtr arg1);

            [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
            private static extern float MsgFloat(IntPtr receiver, IntPtr selector);

            [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
            private static extern void MsgVoid(IntPtr receiver, IntPtr selector);

            [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
            private static extern void MsgVoidIntPtr(IntPtr receiver, IntPtr selector, IntPtr arg1);

            private static bool _symbolsInit;
            private static bool _symbolsOk;
            private static volatile bool _shutdownLocked;

            private static IntPtr _clsGCColor;
            private static IntPtr _selAlloc;
            private static IntPtr _selRetain;
            private static IntPtr _selRelease;
            private static IntPtr _selRespondsToSelector;
            private static IntPtr _selLight;
            private static IntPtr _selColor;
            private static IntPtr _selSetColor;
            private static IntPtr _selInitWithRedGreenBlue;
            private static IntPtr _selRed;
            private static IntPtr _selGreen;
            private static IntPtr _selBlue;

            private static IntPtr _boundController;
            private static bool _controllerHasLight;
            private static bool _hasSavedInitialColor;
            private static Color _savedInitialColor = new Color(0.05f, 0.25f, 1.0f, 1f);

            public static void ResetForSession()
            {
                _shutdownLocked = false;
            }

            private static void EnsureSymbols()
            {
                if (_symbolsInit) return;
                _symbolsInit = true;

                try
                {
                    IntPtr gcHandle = dlopen("/System/Library/Frameworks/GameController.framework/GameController", RtldNow);
                    if (gcHandle == IntPtr.Zero) return;

                    _clsGCColor = objc_getClass("GCColor");
                    if (_clsGCColor == IntPtr.Zero) return;

                    _selAlloc = sel_registerName("alloc");
                    _selRetain = sel_registerName("retain");
                    _selRelease = sel_registerName("release");
                    _selRespondsToSelector = sel_registerName("respondsToSelector:");
                    _selLight = sel_registerName("light");
                    _selColor = sel_registerName("color");
                    _selSetColor = sel_registerName("setColor:");
                    _selInitWithRedGreenBlue = sel_registerName("initWithRed:green:blue:");
                    _selRed = sel_registerName("red");
                    _selGreen = sel_registerName("green");
                    _selBlue = sel_registerName("blue");

                    _symbolsOk = true;
                }
                catch
                {
                    _symbolsOk = false;
                }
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
                    return _controllerHasLight;

                RestoreInitialColorIfBound();
                ReleaseBoundController();
                _controllerHasLight = false;
                _hasSavedInitialColor = false;

                if (controllerPtr == IntPtr.Zero)
                    return false;

                IntPtr pool = objc_autoreleasePoolPush();
                try
                {
                    if (MsgByteIntPtr(controllerPtr, _selRespondsToSelector, _selLight) == 0)
                        return false;

                    IntPtr light = MsgIntPtr(controllerPtr, _selLight);
                    if (light == IntPtr.Zero)
                        return false;

                    if (MsgByteIntPtr(light, _selRespondsToSelector, _selSetColor) == 0)
                        return false;

                    if (MsgByteIntPtr(light, _selRespondsToSelector, _selColor) != 0)
                    {
                        IntPtr existingColor = MsgIntPtr(light, _selColor);
                        if (existingColor != IntPtr.Zero)
                        {
                            float r = Mathf.Clamp01(MsgFloat(existingColor, _selRed));
                            float g = Mathf.Clamp01(MsgFloat(existingColor, _selGreen));
                            float b = Mathf.Clamp01(MsgFloat(existingColor, _selBlue));
                            _savedInitialColor = new Color(r, g, b, 1f);
                            _hasSavedInitialColor = true;
                        }
                    }

                    MsgIntPtr(controllerPtr, _selRetain);
                    _boundController = controllerPtr;
                    _controllerHasLight = true;
                    return true;
                }
                catch
                {
                    _boundController = IntPtr.Zero;
                    _controllerHasLight = false;
                    return false;
                }
                finally
                {
                    objc_autoreleasePoolPop(pool);
                }
            }

            public static void ApplyColor(float r, float g, float b)
            {
                if (_shutdownLocked || !_symbolsOk || !_controllerHasLight || _boundController == IntPtr.Zero) return;

                IntPtr pool = objc_autoreleasePoolPush();
                IntPtr gcColor = IntPtr.Zero;
                try
                {
                    IntPtr light = MsgIntPtr(_boundController, _selLight);
                    if (light == IntPtr.Zero)
                    {
                        _controllerHasLight = false;
                        return;
                    }

                    IntPtr allocColor = MsgIntPtr(_clsGCColor, _selAlloc);
                    if (allocColor == IntPtr.Zero) return;

                    gcColor = MsgIntPtrFloatFloatFloat(
                        allocColor,
                        _selInitWithRedGreenBlue,
                        Mathf.Clamp01(r),
                        Mathf.Clamp01(g),
                        Mathf.Clamp01(b));
                    if (gcColor == IntPtr.Zero) return;

                    MsgVoidIntPtr(light, _selSetColor, gcColor);
                }
                catch
                {
                    _controllerHasLight = false;
                }
                finally
                {
                    if (gcColor != IntPtr.Zero) MsgVoid(gcColor, _selRelease);
                    objc_autoreleasePoolPop(pool);
                }
            }

            private static void RestoreInitialColorIfBound()
            {
                if (_controllerHasLight && _boundController != IntPtr.Zero && _hasSavedInitialColor)
                {
                    ApplyColor(_savedInitialColor.r, _savedInitialColor.g, _savedInitialColor.b);
                }
            }

            public static void Shutdown()
            {
                if (_shutdownLocked) return;
                RestoreInitialColorIfBound();
                _shutdownLocked = true;
                ReleaseBoundController();
                _controllerHasLight = false;
                _hasSavedInitialColor = false;
            }
        }
    }
}
#endif
