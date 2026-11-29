using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace CrimsonCampus
{
    public enum PadButton
    {
        A = 0,          // South (Xbox A / PS Cross / Switch B)
        B = 1,          // East  (Xbox B / PS Circle / Switch A)
        X = 2,          // West  (Xbox X / PS Square / Switch Y)
        Y = 3,          // North (Xbox Y / PS Triangle / Switch X)
        LB = 4,         // L1 / L
        RB = 5,         // R1 / R
        LT = 6,         // L2 / ZL
        RT = 7,         // R2 / ZR
        Select = 8,     // View / Back / Share / Minus
        Start = 9,      // Menu / Options / Plus
        DpadUp = 10,
        DpadDown = 11,
        DpadLeft = 12,
        DpadRight = 13,
        Count = 14
    }

    /// <summary>
    /// Couche manette unifiee :
    /// 1) Sur macOS : interroge nativement Apple GameController.framework (GCController)
    ///    pour Xbox (USB/BT), DualSense, DualShock 4, Switch Pro, 8BitDo, MFi.
    /// 2) Repli automatique sur l'Input Manager Unity avec profils macOS/Windows (Xbox, PS, Switch, generique)
    ///    et axes dedies manette + D-pad.
    /// </summary>
    public static class CrimsonGamepad
    {
        private enum LegacyProfile
        {
            Standard = 0,
            XboxMac = 1,
            PlayStationMac = 2,
            NintendoMac = 3
        }

        private static readonly bool[] CurButtons = new bool[(int)PadButton.Count];
        private static readonly bool[] PrevButtons = new bool[(int)PadButton.Count];

        public static Vector2 MoveVector { get; private set; }
        public static bool IsConnected { get; private set; }
        public static bool UsingNativeMacGC { get; private set; }
        public static string ConnectedName { get; private set; } = "";
        public static bool AnyButtonDownThisFrame { get; private set; }
        public static bool AnyInputThisFrame { get; private set; }

        private static int _lastPolledFrame = -1;
        private static LegacyProfile _legacyProfile = LegacyProfile.Standard;
        private static float _nextJoystickScanTime = -1f;
        private static string _legacyJoyName = "";
        private static bool _legacyJoyConnected;

        // Cache des axes InputManager optionnels (evite les exceptions repetees si absents)
        private static bool _axesChecked;
        private static bool _hasPadMoveX;
        private static bool _hasPadMoveY;
        private static bool _hasPadDpadX;
        private static bool _hasPadDpadY;
        private static bool _hasPadDpadX2;
        private static bool _hasPadDpadY2;
        private static bool _hasPadLT;
        private static bool _hasPadRT;

        public static void Initialize()
        {
#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
            MacGameControllerBridge.EnsureInit();
#endif
            RefreshLegacyProfile(true);
            EnsureOptionalAxesChecked();
        }

        public static void Poll()
        {
            if (_lastPolledFrame == Time.frameCount) return;
            _lastPolledFrame = Time.frameCount;

            for (int i = 0; i < (int)PadButton.Count; i++)
            {
                PrevButtons[i] = CurButtons[i];
                CurButtons[i] = false;
            }

            MoveVector = Vector2.zero;
            AnyButtonDownThisFrame = false;
            AnyInputThisFrame = false;
            UsingNativeMacGC = false;
            IsConnected = false;
            ConnectedName = "";

            EnsureOptionalAxesChecked();

            bool polledNative = false;
#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
            if (MacGameControllerBridge.TryPoll(CurButtons, out Vector2 gcMove, out string gcName))
            {
                polledNative = true;
                UsingNativeMacGC = true;
                IsConnected = true;
                ConnectedName = string.IsNullOrEmpty(gcName) ? "Manette macOS" : gcName;
                MoveVector = gcMove;
            }
#endif

            if (!polledNative)
            {
                PollLegacyInput();
            }

            for (int i = 0; i < (int)PadButton.Count; i++)
            {
                if (CurButtons[i] && !PrevButtons[i])
                {
                    AnyButtonDownThisFrame = true;
                    AnyInputThisFrame = true;
                }
            }

            if (MoveVector.sqrMagnitude > 0.04f)
            {
                AnyInputThisFrame = true;
            }

            // Detecte aussi les boutons joystick bruts (0..19) pour ne jamais confondre manette et clavier
            if (!AnyButtonDownThisFrame && AnyRawLegacyJoystickButtonDown())
            {
                AnyButtonDownThisFrame = true;
                AnyInputThisFrame = true;
            }
        }

        public static bool GetButton(PadButton btn)
        {
            int idx = (int)btn;
            if (idx < 0 || idx >= (int)PadButton.Count) return false;
            return CurButtons[idx];
        }

        public static bool GetButtonDown(PadButton btn)
        {
            int idx = (int)btn;
            if (idx < 0 || idx >= (int)PadButton.Count) return false;
            return CurButtons[idx] && !PrevButtons[idx];
        }

        public static bool AnyRawLegacyJoystickButtonDown()
        {
            for (int i = 0; i < 20; i++)
            {
                if (Input.GetKeyDown((KeyCode)((int)KeyCode.JoystickButton0 + i)))
                    return true;
            }
            return false;
        }

        private static void EnsureOptionalAxesChecked()
        {
            if (_axesChecked) return;
            _axesChecked = true;
            _hasPadMoveX = AxisExists("PadMoveX");
            _hasPadMoveY = AxisExists("PadMoveY");
            _hasPadDpadX = AxisExists("PadDpadX");
            _hasPadDpadY = AxisExists("PadDpadY");
            _hasPadDpadX2 = AxisExists("PadDpadX2");
            _hasPadDpadY2 = AxisExists("PadDpadY2");
            _hasPadLT = AxisExists("PadLT");
            _hasPadRT = AxisExists("PadRT");
        }

        private static bool AxisExists(string axisName)
        {
            try
            {
                Input.GetAxisRaw(axisName);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static void RefreshLegacyProfile(bool force)
        {
            if (!force && Time.unscaledTime < _nextJoystickScanTime) return;
            _nextJoystickScanTime = Time.unscaledTime + 1.0f;

            _legacyJoyConnected = false;
            _legacyJoyName = "";
            _legacyProfile = IsMacPlatform() ? LegacyProfile.XboxMac : LegacyProfile.Standard;

            string[] names = Input.GetJoystickNames();
            if (names == null) return;

            for (int i = 0; i < names.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(names[i])) continue;
                _legacyJoyConnected = true;
                _legacyJoyName = names[i].Trim();
                break;
            }

            if (!_legacyJoyConnected) return;

            string lower = _legacyJoyName.ToLowerInvariant();
            if (IsMacPlatform())
            {
                if (lower.Contains("dualshock") || lower.Contains("dualsense") || lower.Contains("sony") ||
                    lower.Contains("playstation") || lower.Contains("wireless controller") || lower.Contains("ps4") || lower.Contains("ps5"))
                {
                    _legacyProfile = LegacyProfile.PlayStationMac;
                }
                else if (lower.Contains("pro controller") || lower.Contains("nintendo") || lower.Contains("joy-con") || lower.Contains("switch"))
                {
                    _legacyProfile = LegacyProfile.NintendoMac;
                }
                else
                {
                    _legacyProfile = LegacyProfile.XboxMac;
                }
            }
            else
            {
                _legacyProfile = LegacyProfile.Standard;
            }
        }

        private static bool IsMacPlatform()
        {
            return Application.platform == RuntimePlatform.OSXPlayer || Application.platform == RuntimePlatform.OSXEditor;
        }

        private static bool JoyBtn(int index)
        {
            if (index < 0 || index >= 20) return false;
            return Input.GetKey((KeyCode)((int)KeyCode.JoystickButton0 + index));
        }

        private static void PollLegacyInput()
        {
            RefreshLegacyProfile(false);
            IsConnected = _legacyJoyConnected;
            ConnectedName = _legacyJoyName;

            // 1. Boutons selon le profil detecte
            switch (_legacyProfile)
            {
                case LegacyProfile.PlayStationMac:
                    CurButtons[(int)PadButton.A] = JoyBtn(1);
                    CurButtons[(int)PadButton.B] = JoyBtn(2);
                    CurButtons[(int)PadButton.X] = JoyBtn(0);
                    CurButtons[(int)PadButton.Y] = JoyBtn(3);
                    CurButtons[(int)PadButton.LB] = JoyBtn(4);
                    CurButtons[(int)PadButton.RB] = JoyBtn(5);
                    CurButtons[(int)PadButton.LT] = JoyBtn(6);
                    CurButtons[(int)PadButton.RT] = JoyBtn(7);
                    CurButtons[(int)PadButton.Select] = JoyBtn(8) || JoyBtn(13);
                    CurButtons[(int)PadButton.Start] = JoyBtn(9);
                    break;

                case LegacyProfile.NintendoMac:
                    CurButtons[(int)PadButton.A] = JoyBtn(0);
                    CurButtons[(int)PadButton.B] = JoyBtn(1);
                    CurButtons[(int)PadButton.X] = JoyBtn(2);
                    CurButtons[(int)PadButton.Y] = JoyBtn(3);
                    CurButtons[(int)PadButton.LB] = JoyBtn(4);
                    CurButtons[(int)PadButton.RB] = JoyBtn(5);
                    CurButtons[(int)PadButton.LT] = JoyBtn(6);
                    CurButtons[(int)PadButton.RT] = JoyBtn(7);
                    CurButtons[(int)PadButton.Select] = JoyBtn(8);
                    CurButtons[(int)PadButton.Start] = JoyBtn(9);
                    break;

                case LegacyProfile.XboxMac:
                    // Couvre a la fois le mapping HID Xbox macOS (A=16..Y=19, LB=13, RB=14, Start=9, Back=10)
                    // et le mapping standard/MFi macOS (A=0, B=1, X=2/3, Y=3/4, LB=4/6, RB=5/7, Select=6/8/10, Start=7/9/11)
                    CurButtons[(int)PadButton.A] = JoyBtn(16) || JoyBtn(0);
                    CurButtons[(int)PadButton.B] = JoyBtn(17) || JoyBtn(1);
                    CurButtons[(int)PadButton.X] = JoyBtn(18) || JoyBtn(2);
                    CurButtons[(int)PadButton.Y] = JoyBtn(19) || JoyBtn(3);
                    CurButtons[(int)PadButton.LB] = JoyBtn(13) || JoyBtn(4);
                    CurButtons[(int)PadButton.RB] = JoyBtn(14) || JoyBtn(5);
                    CurButtons[(int)PadButton.Select] = JoyBtn(10) || JoyBtn(6) || JoyBtn(8);
                    CurButtons[(int)PadButton.Start] = JoyBtn(9) || JoyBtn(7) || JoyBtn(11);
                    break;

                default:
                    CurButtons[(int)PadButton.A] = JoyBtn(0);
                    CurButtons[(int)PadButton.B] = JoyBtn(1);
                    CurButtons[(int)PadButton.X] = JoyBtn(2);
                    CurButtons[(int)PadButton.Y] = JoyBtn(3);
                    CurButtons[(int)PadButton.LB] = JoyBtn(4);
                    CurButtons[(int)PadButton.RB] = JoyBtn(5);
                    CurButtons[(int)PadButton.Select] = JoyBtn(6) || JoyBtn(8);
                    CurButtons[(int)PadButton.Start] = JoyBtn(7) || JoyBtn(9);
                    break;
            }

            // Triggers analogiques si configures dans InputManager
            if (_hasPadLT && Input.GetAxisRaw("PadLT") > 0.45f) CurButtons[(int)PadButton.LT] = true;
            if (_hasPadRT && Input.GetAxisRaw("PadRT") > 0.45f) CurButtons[(int)PadButton.RT] = true;

            // 2. Axes stick gauche + D-pad
            float sx = 0f;
            float sy = 0f;
            if (_hasPadMoveX && _hasPadMoveY)
            {
                sx = Input.GetAxisRaw("PadMoveX");
                sy = Input.GetAxisRaw("PadMoveY");
            }
            else if (!IsAnyKeyboardMoveHeld())
            {
                sx = Input.GetAxisRaw("Horizontal");
                sy = Input.GetAxisRaw("Vertical");
            }

            float dx = 0f;
            float dy = 0f;
            if (_hasPadDpadX) dx = PickStrongerAxis(dx, Input.GetAxisRaw("PadDpadX"));
            if (_hasPadDpadY) dy = PickStrongerAxis(dy, Input.GetAxisRaw("PadDpadY"));
            if (_hasPadDpadX2) dx = PickStrongerAxis(dx, Input.GetAxisRaw("PadDpadX2"));
            if (_hasPadDpadY2) dy = PickStrongerAxis(dy, Input.GetAxisRaw("PadDpadY2"));

            if (dx > 0.45f) CurButtons[(int)PadButton.DpadRight] = true;
            else if (dx < -0.45f) CurButtons[(int)PadButton.DpadLeft] = true;
            if (dy > 0.45f) CurButtons[(int)PadButton.DpadUp] = true;
            else if (dy < -0.45f) CurButtons[(int)PadButton.DpadDown] = true;

            Vector2 stick = ApplyDeadzone(new Vector2(sx, sy), 0.22f);
            Vector2 dpad = ApplyDeadzone(new Vector2(dx, dy), 0.35f);
            MoveVector = dpad.sqrMagnitude > stick.sqrMagnitude ? dpad : stick;
        }

        private static float PickStrongerAxis(float a, float b)
        {
            return Mathf.Abs(b) > Mathf.Abs(a) ? b : a;
        }

        private static Vector2 ApplyDeadzone(Vector2 v, float dz)
        {
            float m = v.magnitude;
            if (m < dz) return Vector2.zero;
            float scaled = Mathf.Clamp01((m - dz) / (1f - dz));
            return (v / m) * scaled;
        }

        public static bool IsAnyKeyboardMoveHeld()
        {
            return Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.Z) ||
                   Input.GetKey(KeyCode.S) ||
                   Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.Q) ||
                   Input.GetKey(KeyCode.D) ||
                   Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.DownArrow) ||
                   Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.RightArrow);
        }

#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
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

            private static IntPtr _clsGCController;
            private static IntPtr _selControllers;
            private static IntPtr _selCount;
            private static IntPtr _selObjectAtIndex;
            private static IntPtr _selExtendedGamepad;
            private static IntPtr _selMicroGamepad;
            private static IntPtr _selVendorName;
            private static IntPtr _selUtf8String;
            private static IntPtr _selLeftThumbstick;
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
            private static IntPtr _selRespondsToSelector;
            private static IntPtr _selSetShouldMonitorBackgroundEvents;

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
                    _selUtf8String = sel_registerName("UTF8String");
                    _selLeftThumbstick = sel_registerName("leftThumbstick");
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
                    _selRespondsToSelector = sel_registerName("respondsToSelector:");
                    _selSetShouldMonitorBackgroundEvents = sel_registerName("setShouldMonitorBackgroundEvents:");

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

            public static bool TryPoll(bool[] buttons, out Vector2 move, out string name)
            {
                move = Vector2.zero;
                name = "";

                if (!_initTried) EnsureInit();
                if (!_available || _clsGCController == IntPtr.Zero) return false;

                try
                {
                    IntPtr arr = MsgIntPtr(_clsGCController, _selControllers);
                    if (arr == IntPtr.Zero) return false;

                    ulong count = MsgULong(arr, _selCount);
                    if (count == 0) return false;

                    Vector2 bestMove = Vector2.zero;
                    bool foundAnyGamepad = false;

                    for (ulong i = 0; i < count; i++)
                    {
                        IntPtr ctrl = MsgIntPtrULong(arr, _selObjectAtIndex, i);
                        if (ctrl == IntPtr.Zero) continue;

                        IntPtr ext = MsgIntPtr(ctrl, _selExtendedGamepad);
                        if (ext != IntPtr.Zero)
                        {
                            foundAnyGamepad = true;
                            if (string.IsNullOrEmpty(name))
                                name = ReadVendorName(ctrl);

                            buttons[(int)PadButton.A] |= IsButtonPressed(ext, _selButtonA);
                            buttons[(int)PadButton.B] |= IsButtonPressed(ext, _selButtonB);
                            buttons[(int)PadButton.X] |= IsButtonPressed(ext, _selButtonX);
                            buttons[(int)PadButton.Y] |= IsButtonPressed(ext, _selButtonY);
                            buttons[(int)PadButton.LB] |= IsButtonPressed(ext, _selLeftShoulder);
                            buttons[(int)PadButton.RB] |= IsButtonPressed(ext, _selRightShoulder);
                            buttons[(int)PadButton.LT] |= IsTriggerPressed(ext, _selLeftTrigger);
                            buttons[(int)PadButton.RT] |= IsTriggerPressed(ext, _selRightTrigger);

                            if (MsgByteIntPtr(ext, _selRespondsToSelector, _selButtonMenu) != 0)
                                buttons[(int)PadButton.Start] |= IsButtonPressed(ext, _selButtonMenu);
                            if (MsgByteIntPtr(ext, _selRespondsToSelector, _selButtonOptions) != 0)
                                buttons[(int)PadButton.Select] |= IsButtonPressed(ext, _selButtonOptions);

                            Vector2 stick = ApplyDeadzone(ReadDirectionPad(ext, _selLeftThumbstick), 0.18f);
                            Vector2 dpadRaw = ReadDirectionPad(ext, _selDpad);
                            Vector2 dpad = ApplyDeadzone(dpadRaw, 0.35f);

                            if (dpadRaw.y > 0.45f) buttons[(int)PadButton.DpadUp] = true;
                            if (dpadRaw.y < -0.45f) buttons[(int)PadButton.DpadDown] = true;
                            if (dpadRaw.x < -0.45f) buttons[(int)PadButton.DpadLeft] = true;
                            if (dpadRaw.x > 0.45f) buttons[(int)PadButton.DpadRight] = true;

                            Vector2 combined = dpad.sqrMagnitude > stick.sqrMagnitude ? dpad : stick;
                            if (combined.sqrMagnitude > bestMove.sqrMagnitude)
                                bestMove = combined;
                            continue;
                        }

                        IntPtr micro = MsgIntPtr(ctrl, _selMicroGamepad);
                        if (micro != IntPtr.Zero)
                        {
                            foundAnyGamepad = true;
                            if (string.IsNullOrEmpty(name))
                                name = ReadVendorName(ctrl);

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

                    move = bestMove;
                    return foundAnyGamepad;
                }
                catch
                {
                    _available = false;
                    return false;
                }
            }

            private static string ReadVendorName(IntPtr ctrl)
            {
                IntPtr nsStr = MsgIntPtr(ctrl, _selVendorName);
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
                return MsgFloat(btn, _selValue) > 0.45f;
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
#endif
    }
}
