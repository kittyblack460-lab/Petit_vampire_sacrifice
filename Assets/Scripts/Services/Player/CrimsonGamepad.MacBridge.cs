#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace CrimsonCampus
{
    public static partial class CrimsonGamepad
    {
        /// <summary>
        /// Pont direct vers Apple GameController.framework (GCController) via libobjc.A.dylib.
        /// Fonctionne sur macOS ARM64 & x86_64 pour Xbox, DualSense, DualShock 4, Switch Pro, 8BitDo, MFi.
        /// </summary>
        private static class MacGameControllerBridge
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
            private static extern IntPtr MsgIntPtrULong(IntPtr receiver, IntPtr selector, ulong arg);

            [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
            private static extern ulong MsgULong(IntPtr receiver, IntPtr selector);

            [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
            private static extern byte MsgByte(IntPtr receiver, IntPtr selector);

            [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
            private static extern byte MsgByteIntPtr(IntPtr receiver, IntPtr selector, IntPtr arg);

            [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
            private static extern float MsgFloat(IntPtr receiver, IntPtr selector);

            [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
            private static extern void MsgVoidByte(IntPtr receiver, IntPtr selector, byte arg);

            private static bool _initTried;
            private static bool _available;
            private static volatile bool _shutdownLocked;

            public static void ResetForSession()
            {
                _shutdownLocked = false;
            }

            public static void Shutdown()
            {
                if (_shutdownLocked) return;
                _shutdownLocked = true;
                if (!_available || _clsGCController == IntPtr.Zero || _selSetShouldMonitorBackgroundEvents == IntPtr.Zero)
                    return;

                IntPtr pool = objc_autoreleasePoolPush();
                try
                {
                    if (MsgByteIntPtr(_clsGCController, _selRespondsToSelector, _selSetShouldMonitorBackgroundEvents) != 0)
                    {
                        MsgVoidByte(_clsGCController, _selSetShouldMonitorBackgroundEvents, 0);
                    }
                }
                catch
                {
                }
                finally
                {
                    objc_autoreleasePoolPop(pool);
                }
            }

            private static IntPtr _clsGCController;
            private static IntPtr _selControllers;
            private static IntPtr _selCount;
            private static IntPtr _selObjectAtIndex;
            private static IntPtr _selExtendedGamepad;
            private static IntPtr _selMicroGamepad;
            private static IntPtr _selVendorName;
            private static IntPtr _selProductCategory;
            private static IntPtr _selUtf8String;
            private static IntPtr _selLeftThumbstick;
            private static IntPtr _selRightThumbstick;
            private static IntPtr _selDpad;
            private static IntPtr _selXAxis;
            private static IntPtr _selYAxis;
            private static IntPtr _selValue;
            private static IntPtr _selIsPressed;
            private static IntPtr _selButtonA;
            private static IntPtr _selButtonB;
            private static IntPtr _selButtonX;
            private static IntPtr _selButtonY;
            private static IntPtr _selLeftShoulder;
            private static IntPtr _selRightShoulder;
            private static IntPtr _selLeftTrigger;
            private static IntPtr _selRightTrigger;
            private static IntPtr _selButtonMenu;
            private static IntPtr _selButtonOptions;
            private static IntPtr _selTouchpadButton;
            private static IntPtr _selRespondsToSelector;
            private static IntPtr _selSetShouldMonitorBackgroundEvents;
            private static IntPtr _selCurrent;
            private static IntPtr _selHaptics;

            public static void EnsureInit()
            {
                if (_initTried) return;
                _initTried = true;

                try
                {
                    IntPtr handle = dlopen("/System/Library/Frameworks/GameController.framework/GameController", RtldNow);
                    if (handle == IntPtr.Zero) return;

                    _clsGCController = objc_getClass("GCController");
                    if (_clsGCController == IntPtr.Zero) return;

                    _selControllers = sel_registerName("controllers");
                    _selCount = sel_registerName("count");
                    _selObjectAtIndex = sel_registerName("objectAtIndex:");
                    _selExtendedGamepad = sel_registerName("extendedGamepad");
                    _selMicroGamepad = sel_registerName("microGamepad");
                    _selVendorName = sel_registerName("vendorName");
                    _selProductCategory = sel_registerName("productCategory");
                    _selUtf8String = sel_registerName("UTF8String");
                    _selLeftThumbstick = sel_registerName("leftThumbstick");
                    _selRightThumbstick = sel_registerName("rightThumbstick");
                    _selDpad = sel_registerName("dpad");
                    _selXAxis = sel_registerName("xAxis");
                    _selYAxis = sel_registerName("yAxis");
                    _selValue = sel_registerName("value");
                    _selIsPressed = sel_registerName("isPressed");
                    _selButtonA = sel_registerName("buttonA");
                    _selButtonB = sel_registerName("buttonB");
                    _selButtonX = sel_registerName("buttonX");
                    _selButtonY = sel_registerName("buttonY");
                    _selLeftShoulder = sel_registerName("leftShoulder");
                    _selRightShoulder = sel_registerName("rightShoulder");
                    _selLeftTrigger = sel_registerName("leftTrigger");
                    _selRightTrigger = sel_registerName("rightTrigger");
                    _selButtonMenu = sel_registerName("buttonMenu");
                    _selButtonOptions = sel_registerName("buttonOptions");
                    _selTouchpadButton = sel_registerName("touchpadButton");
                    _selRespondsToSelector = sel_registerName("respondsToSelector:");
                    _selSetShouldMonitorBackgroundEvents = sel_registerName("setShouldMonitorBackgroundEvents:");
                    _selCurrent = sel_registerName("current");
                    _selHaptics = sel_registerName("haptics");

                    if (MsgByteIntPtr(_clsGCController, _selRespondsToSelector, _selSetShouldMonitorBackgroundEvents) != 0)
                    {
                        MsgVoidByte(_clsGCController, _selSetShouldMonitorBackgroundEvents, 1);
                    }

                    // Amorcer la decouverte des manettes aupres du RunLoop macOS
                    MsgIntPtr(_clsGCController, _selControllers);
                    _available = true;
                }
                catch
                {
                    _available = false;
                }
            }

            public static bool TryPoll(bool[] buttons, out Vector2 move, out Vector2 leftStick, out Vector2 rightStick, out string name, out bool isPlayStation, out IntPtr activeController)
            {
                move = Vector2.zero;
                leftStick = Vector2.zero;
                rightStick = Vector2.zero;
                name = "";
                isPlayStation = false;
                activeController = IntPtr.Zero;

                if (_shutdownLocked) return false;
                if (!_initTried) EnsureInit();
                if (!_available || _clsGCController == IntPtr.Zero) return false;

                IntPtr pool = objc_autoreleasePoolPush();
                try
                {
                    IntPtr arr = MsgIntPtr(_clsGCController, _selControllers);
                    if (arr == IntPtr.Zero) return false;

                    ulong count = MsgULong(arr, _selCount);
                    if (count == 0) return false;

                    IntPtr currentCtrl = IntPtr.Zero;
                    if (_selCurrent != IntPtr.Zero && MsgByteIntPtr(_clsGCController, _selRespondsToSelector, _selCurrent) != 0)
                        currentCtrl = MsgIntPtr(_clsGCController, _selCurrent);

                    Vector2 bestMove = Vector2.zero;
                    Vector2 bestLeftStick = Vector2.zero;
                    Vector2 bestRight = Vector2.zero;
                    bool foundAnyGamepad = false;
                    IntPtr fallbackCtrl = IntPtr.Zero;
                    IntPtr hapticCtrl = IntPtr.Zero;
                    IntPtr inputCtrl = IntPtr.Zero;
                    IntPtr primaryCtrl = IntPtr.Zero;
                    bool primaryIsPs = false;

                    for (ulong i = 0; i < count; i++)
                    {
                        IntPtr ctrl = MsgIntPtrULong(arr, _selObjectAtIndex, i);
                        if (ctrl == IntPtr.Zero) continue;

                        IntPtr ext = MsgIntPtr(ctrl, _selExtendedGamepad);
                        if (ext != IntPtr.Zero)
                        {
                            foundAnyGamepad = true;
                            if (fallbackCtrl == IntPtr.Zero) fallbackCtrl = ctrl;
                            if (ctrl == currentCtrl && HasHaptics(ctrl))
                                activeController = ctrl;
                            else if (hapticCtrl == IntPtr.Zero && HasHaptics(ctrl))
                                hapticCtrl = ctrl;

                            bool hasTouchpad = _selTouchpadButton != IntPtr.Zero && MsgByteIntPtr(ext, _selRespondsToSelector, _selTouchpadButton) != 0;
                            bool bA = IsButtonPressed(ext, _selButtonA);
                            bool bB = IsButtonPressed(ext, _selButtonB);
                            bool bX = IsButtonPressed(ext, _selButtonX);
                            bool bY = IsButtonPressed(ext, _selButtonY);
                            bool bLB = IsButtonPressed(ext, _selLeftShoulder);
                            bool bRB = IsButtonPressed(ext, _selRightShoulder);
                            bool bLT = IsTriggerPressed(ext, _selLeftTrigger);
                            bool bRT = IsTriggerPressed(ext, _selRightTrigger);
                            bool bStart = MsgByteIntPtr(ext, _selRespondsToSelector, _selButtonMenu) != 0 && IsButtonPressed(ext, _selButtonMenu);
                            bool bSelect = (MsgByteIntPtr(ext, _selRespondsToSelector, _selButtonOptions) != 0 && IsButtonPressed(ext, _selButtonOptions))
                                        || (hasTouchpad && IsButtonPressed(ext, _selTouchpadButton));

                            buttons[(int)PadButton.A] |= bA;
                            buttons[(int)PadButton.B] |= bB;
                            buttons[(int)PadButton.X] |= bX;
                            buttons[(int)PadButton.Y] |= bY;
                            buttons[(int)PadButton.LB] |= bLB;
                            buttons[(int)PadButton.RB] |= bRB;
                            buttons[(int)PadButton.LT] |= bLT;
                            buttons[(int)PadButton.RT] |= bRT;
                            buttons[(int)PadButton.Start] |= bStart;
                            buttons[(int)PadButton.Select] |= bSelect;

                            Vector2 stick = ApplyDeadzone(ReadDirectionPad(ext, _selLeftThumbstick), 0.18f);
                            Vector2 rstick = _selRightThumbstick != IntPtr.Zero
                                ? ApplyDeadzone(ReadDirectionPad(ext, _selRightThumbstick), 0.22f)
                                : Vector2.zero;
                            Vector2 dpadRaw = ReadDirectionPad(ext, _selDpad);
                            Vector2 dpad = ApplyDeadzone(dpadRaw, 0.35f);

                            bool dpUp = dpadRaw.y > 0.45f;
                            bool dpDown = dpadRaw.y < -0.45f;
                            bool dpLeft = dpadRaw.x < -0.45f;
                            bool dpRight = dpadRaw.x > 0.45f;
                            if (dpUp) buttons[(int)PadButton.DpadUp] = true;
                            if (dpDown) buttons[(int)PadButton.DpadDown] = true;
                            if (dpLeft) buttons[(int)PadButton.DpadLeft] = true;
                            if (dpRight) buttons[(int)PadButton.DpadRight] = true;

                            Vector2 combined = dpad.sqrMagnitude > stick.sqrMagnitude ? dpad : stick;
                            if (stick.sqrMagnitude > bestLeftStick.sqrMagnitude)
                                bestLeftStick = stick;
                            if (combined.sqrMagnitude > bestMove.sqrMagnitude)
                                bestMove = combined;
                            if (rstick.sqrMagnitude > bestRight.sqrMagnitude)
                                bestRight = rstick;

                            bool ctrlHadInput = bA || bB || bX || bY || bLB || bRB || bLT || bRT || bStart || bSelect
                                || dpUp || dpDown || dpLeft || dpRight || combined.sqrMagnitude > 0.04f || rstick.sqrMagnitude > 0.04f;
                            if (ctrlHadInput && inputCtrl == IntPtr.Zero)
                            {
                                inputCtrl = ctrl;
                                primaryCtrl = ctrl;
                                primaryIsPs = hasTouchpad;
                            }
                            else if (primaryCtrl == IntPtr.Zero || (inputCtrl == IntPtr.Zero && ctrl == currentCtrl))
                            {
                                primaryCtrl = ctrl;
                                primaryIsPs = hasTouchpad;
                            }
                            continue;
                        }

                        IntPtr micro = MsgIntPtr(ctrl, _selMicroGamepad);
                        if (micro != IntPtr.Zero)
                        {
                            foundAnyGamepad = true;
                            if (fallbackCtrl == IntPtr.Zero) fallbackCtrl = ctrl;
                            if (hapticCtrl == IntPtr.Zero && HasHaptics(ctrl))
                                hapticCtrl = ctrl;
                            if (primaryCtrl == IntPtr.Zero)
                                primaryCtrl = ctrl;

                            buttons[(int)PadButton.A] |= IsButtonPressed(micro, _selButtonA);
                            buttons[(int)PadButton.X] |= IsButtonPressed(micro, _selButtonX);
                            if (MsgByteIntPtr(micro, _selRespondsToSelector, _selButtonMenu) != 0)
                                buttons[(int)PadButton.Start] |= IsButtonPressed(micro, _selButtonMenu);

                            Vector2 dpadRaw = ReadDirectionPad(micro, _selDpad);
                            Vector2 dpad = ApplyDeadzone(dpadRaw, 0.25f);
                            if (dpadRaw.y > 0.45f) buttons[(int)PadButton.DpadUp] = true;
                            if (dpadRaw.y < -0.45f) buttons[(int)PadButton.DpadDown] = true;
                            if (dpadRaw.x < -0.45f) buttons[(int)PadButton.DpadLeft] = true;
                            if (dpadRaw.x > 0.45f) buttons[(int)PadButton.DpadRight] = true;
                            if (dpad.sqrMagnitude > bestMove.sqrMagnitude)
                                bestMove = dpad;
                        }
                    }

                    if (inputCtrl != IntPtr.Zero && HasHaptics(inputCtrl))
                        activeController = inputCtrl;
                    else if (activeController == IntPtr.Zero)
                        activeController = hapticCtrl != IntPtr.Zero ? hapticCtrl : fallbackCtrl;

                    if (primaryCtrl != IntPtr.Zero)
                    {
                        name = ReadControllerDisplayName(primaryCtrl);
                        isPlayStation = primaryIsPs || IsPlayStationName(name.ToLowerInvariant());
                    }

                    move = bestMove;
                    leftStick = bestLeftStick;
                    rightStick = bestRight;
                    return foundAnyGamepad;
                }
                catch
                {
                    _available = false;
                    activeController = IntPtr.Zero;
                    return false;
                }
                finally
                {
                    objc_autoreleasePoolPop(pool);
                }
            }

            private static bool HasHaptics(IntPtr ctrl)
            {
                if (ctrl == IntPtr.Zero || _selHaptics == IntPtr.Zero) return false;
                if (MsgByteIntPtr(ctrl, _selRespondsToSelector, _selHaptics) == 0) return false;
                return MsgIntPtr(ctrl, _selHaptics) != IntPtr.Zero;
            }

            private static string ReadControllerDisplayName(IntPtr ctrl)
            {
                string vendor = ReadNsStringProperty(ctrl, _selVendorName);
                if (!string.IsNullOrWhiteSpace(vendor)) return vendor;
                if (_selProductCategory != IntPtr.Zero && MsgByteIntPtr(ctrl, _selRespondsToSelector, _selProductCategory) != 0)
                {
                    string cat = ReadNsStringProperty(ctrl, _selProductCategory);
                    if (!string.IsNullOrWhiteSpace(cat)) return cat;
                }
                return "";
            }

            private static string ReadNsStringProperty(IntPtr obj, IntPtr propSel)
            {
                IntPtr nsStr = MsgIntPtr(obj, propSel);
                if (nsStr == IntPtr.Zero) return "";
                IntPtr utf8 = MsgIntPtr(nsStr, _selUtf8String);
                if (utf8 == IntPtr.Zero) return "";
                return Marshal.PtrToStringAnsi(utf8) ?? "";
            }

            private static bool IsButtonPressed(IntPtr pad, IntPtr buttonSel)
            {
                IntPtr btn = MsgIntPtr(pad, buttonSel);
                if (btn == IntPtr.Zero) return false;
                return MsgByte(btn, _selIsPressed) != 0;
            }

            private static bool IsTriggerPressed(IntPtr pad, IntPtr triggerSel)
            {
                IntPtr btn = MsgIntPtr(pad, triggerSel);
                if (btn == IntPtr.Zero) return false;
                if (MsgByte(btn, _selIsPressed) != 0) return true;
                return MsgFloat(btn, _selValue) > 0.25f;
            }

            private static Vector2 ReadDirectionPad(IntPtr pad, IntPtr dpadSel)
            {
                IntPtr dpad = MsgIntPtr(pad, dpadSel);
                if (dpad == IntPtr.Zero) return Vector2.zero;
                IntPtr xAxis = MsgIntPtr(dpad, _selXAxis);
                IntPtr yAxis = MsgIntPtr(dpad, _selYAxis);
                float x = xAxis != IntPtr.Zero ? MsgFloat(xAxis, _selValue) : 0f;
                float y = yAxis != IntPtr.Zero ? MsgFloat(yAxis, _selValue) : 0f;
                return new Vector2(x, y);
            }
        }
    }
}
#endif
