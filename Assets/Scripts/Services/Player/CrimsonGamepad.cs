using System;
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

    public enum GamepadFamily
    {
        Generic = 0,
        Xbox = 1,
        PlayStation = 2,
        Nintendo = 3,
        SteamDeck = 4
    }

    /// <summary>
    /// Couche manette unifiee :
    /// 1) Sur macOS : interroge nativement Apple GameController.framework (GCController)
    ///    pour Xbox (USB/BT), DualSense, DualShock 4, Switch Pro, 8BitDo, MFi.
    /// 2) Repli automatique sur l'Input Manager Unity avec profils macOS/Windows/Linux (Xbox, PS/DualSense, Switch, generique)
    ///    et axes dedies manette + D-pad.
    /// </summary>
    public static partial class CrimsonGamepad
    {
        private enum LegacyProfile
        {
            Standard = 0,
            XboxMac = 1,
            PlayStationMac = 2,
            NintendoMac = 3,
            XboxLinux = 4,
            PlayStationLinux = 5,
            XboxWindows = 6,
            PlayStationWindows = 7,
            WebGLStandard = 8
        }

        private static readonly bool[] CurButtons = new bool[(int)PadButton.Count];
        private static readonly bool[] PrevButtons = new bool[(int)PadButton.Count];

        public static Vector2 MoveVector { get; private set; }
        public static Vector2 LeftStick { get; private set; }
        public static Vector2 RightStick { get; private set; }
        public static bool IsConnected { get; private set; }
        public static bool UsingNativeMacGC { get; private set; }
        public static string ConnectedName { get; private set; } = "";
        public static GamepadFamily Family { get; private set; } = GamepadFamily.Generic;
        public static bool IsPlayStation => Family == GamepadFamily.PlayStation;
        public static bool IsSteamDeck => Family == GamepadFamily.SteamDeck;
        public static bool AnyButtonDownThisFrame { get; private set; }
        public static bool AnyInputThisFrame { get; private set; }
        public static bool HapticsSupported => CrimsonGamepadHaptics.IsSupported;
        public static float CurrentHapticIntensity => CrimsonGamepadHaptics.CurrentOutputIntensity;
        public static bool LightSupported => CrimsonGamepadLight.IsSupported;
        public static Color CurrentLightColor => CrimsonGamepadLight.CurrentOutputColor;

        public static bool HapticsEnabled
        {
            get => CrimsonGamepadHaptics.Enabled;
            set
            {
                CrimsonGamepadHaptics.Enabled = value;
                if (!value) CrimsonGamepadHaptics.StopAll();
            }
        }

        public static void SetContinuousHaptics(float intensity, float sharpness)
        {
            CrimsonGamepadHaptics.SetContinuous(intensity, sharpness);
        }

        public static void TriggerHapticPulse(float intensity, float sharpness, float duration, bool forceOverride = false)
        {
            CrimsonGamepadHaptics.TriggerPulse(intensity, sharpness, duration, forceOverride);
        }

        public static void StopHaptics()
        {
            CrimsonGamepadHaptics.StopAll();
        }

        public static void UpdateHaptics(float unscaledDt)
        {
            if (_shuttingDown) return;
            CrimsonGamepadHaptics.Tick(unscaledDt);
        }

        public static void ShutdownHaptics()
        {
            CrimsonGamepadHaptics.Shutdown();
        }

        public static void SetLightAmbient(Color color)
        {
            CrimsonGamepadLight.SetAmbient(color);
        }

        public static void TriggerLightFlash(Color color, float duration, int priority = 1, float holdRatio = 0.45f)
        {
            CrimsonGamepadLight.TriggerFlash(color, duration, priority, holdRatio);
        }

        public static void TriggerLightDualFlash(Color startColor, Color endColor, float duration, int priority = 1, float holdRatio = 0.45f)
        {
            CrimsonGamepadLight.TriggerDualStageFlash(startColor, endColor, duration, priority, holdRatio);
        }

        public static void ClearLightFlash()
        {
            CrimsonGamepadLight.ClearFlash();
        }

        public static void UpdateLight(float unscaledDt)
        {
            if (_shuttingDown) return;
            CrimsonGamepadLight.Tick(unscaledDt);
        }

        public static void ShutdownLight()
        {
            CrimsonGamepadLight.Shutdown();
        }

        private static int _lastPolledFrame = -1;
        private static LegacyProfile _legacyProfile = LegacyProfile.Standard;
        private static float _nextJoystickScanTime = -1f;
        private static string _legacyJoyName = "";
        private static bool _legacyJoyConnected;

        // Cache des axes InputManager optionnels (evite les exceptions repetees si absents)
        private static bool _axesChecked;
        private static bool _hasPadMoveX;
        private static bool _hasPadMoveY;
        private static bool _hasPadAxis2;
        private static bool _hasPadAxis3;
        private static bool _hasPadAxis4;
        private static bool _hasPadAxis5;
        private static bool _hasPadAxis6;
        private static bool _hasPadAxis7;
        private static bool _hasPadDpadX;
        private static bool _hasPadDpadY;
        private static bool _hasPadDpadX2;
        private static bool _hasPadDpadY2;
        private static bool _hasPadLT;
        private static bool _hasPadRT;

        private static bool _shuttingDown;

        public static void Initialize()
        {
            _shuttingDown = false;
#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
            MacGameControllerBridge.ResetForSession();
            MacGameControllerBridge.EnsureInit();
#endif
            CrimsonGamepadHaptics.ResetForSession();
            CrimsonGamepadLight.ResetForSession();
            RefreshLegacyProfile(true);
            EnsureOptionalAxesChecked();
        }

        public static void BeginShutdown()
        {
            if (_shuttingDown) return;
            _shuttingDown = true;
            CrimsonGamepadHaptics.Shutdown();
            CrimsonGamepadLight.Shutdown();
#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
            MacGameControllerBridge.Shutdown();
#endif
            IsConnected = false;
            UsingNativeMacGC = false;
            MoveVector = Vector2.zero;
            LeftStick = Vector2.zero;
            RightStick = Vector2.zero;
            AnyButtonDownThisFrame = false;
            AnyInputThisFrame = false;
        }

        public static void Poll()
        {
            if (_shuttingDown) return;
            if (_lastPolledFrame == Time.frameCount) return;
            _lastPolledFrame = Time.frameCount;

            for (int i = 0; i < (int)PadButton.Count; i++)
            {
                PrevButtons[i] = CurButtons[i];
                CurButtons[i] = false;
            }

            MoveVector = Vector2.zero;
            LeftStick = Vector2.zero;
            RightStick = Vector2.zero;
            AnyButtonDownThisFrame = false;
            AnyInputThisFrame = false;
            UsingNativeMacGC = false;
            IsConnected = false;
            ConnectedName = "";
            Family = GamepadFamily.Generic;

            EnsureOptionalAxesChecked();

            bool polledNative = false;
            IntPtr activeMacController = IntPtr.Zero;
#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
            if (MacGameControllerBridge.TryPoll(CurButtons, out Vector2 gcMove, out Vector2 gcStick, out Vector2 gcRight, out string gcName, out bool gcIsPlayStation, out activeMacController))
            {
                polledNative = true;
                UsingNativeMacGC = true;
                IsConnected = true;
                ConnectedName = string.IsNullOrEmpty(gcName) ? CrimsonLoc.Pick6("Manette macOS", "macOS Controller", "Mando macOS", "macOS-Controller", "Controller macOS", "Controle macOS") : gcName;
                Family = gcIsPlayStation ? GamepadFamily.PlayStation : DetectFamily(ConnectedName);
                MoveVector = gcMove;
                LeftStick = gcStick;
                RightStick = gcRight;
            }
#endif
            CrimsonGamepadHaptics.BindMacController(polledNative ? activeMacController : IntPtr.Zero);
            CrimsonGamepadLight.BindMacController(polledNative ? activeMacController : IntPtr.Zero);

            if (!polledNative)
            {
                PollLegacyInput();
            }
            CrimsonGamepadHaptics.RefreshPlatformSupport(IsConnected);

            for (int i = 0; i < (int)PadButton.Count; i++)
            {
                if (CurButtons[i] && !PrevButtons[i])
                {
                    AnyButtonDownThisFrame = true;
                    AnyInputThisFrame = true;
                }
            }

            if (MoveVector.sqrMagnitude > 0.04f || RightStick.sqrMagnitude > 0.04f)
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
            _hasPadAxis2 = AxisExists("PadAxis2");
            _hasPadAxis3 = AxisExists("PadAxis3");
            _hasPadAxis4 = AxisExists("PadAxis4");
            _hasPadAxis5 = AxisExists("PadAxis5");
            _hasPadAxis6 = AxisExists("PadAxis6");
            _hasPadAxis7 = AxisExists("PadAxis7");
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

        private static bool IsPlayStationName(string lower)
        {
            if (lower.Contains("dualshock") || lower.Contains("dualsense") || lower.Contains("sony") ||
                lower.Contains("playstation") || lower.Contains("ps4") || lower.Contains("ps5"))
                return true;

            // DualShock 4 / DualSense Bluetooth s'annonce souvent "Wireless Controller",
            // sans jamais confondre avec "Xbox Wireless Controller" ni un pad Nintendo sans fil.
            if (lower.Contains("wireless controller") &&
                !lower.Contains("xbox") && !lower.Contains("x-box") && !lower.Contains("microsoft") &&
                !lower.Contains("nintendo") && !lower.Contains("switch"))
                return true;

            return false;
        }

        private static bool IsExplicitSteamDeckName(string lower)
        {
            return lower.Contains("steam deck") || lower.Contains("steam virtual") ||
                   lower.Contains("valve") || lower.Contains("neptune") || lower.Contains("galileo");
        }

        private static bool IsSteamDeckVirtualXboxPad(string lower)
        {
            // Sur SteamOS (evdev) et Proton (XInput), le pad integre du Steam Deck apparait souvent
            // comme un pad virtuel Xbox 360 ("Microsoft X-Box 360 pad", "Controller (XBOX 360 For Windows)"),
            // tandis qu'une vraie manette Xbox One / Series / Wireless / Elite dockee porte ces mentions.
            bool explicitExternalXbox = lower.Contains("xbox one") || lower.Contains("x-box one") ||
                                        lower.Contains("series") || lower.Contains("wireless") ||
                                        lower.Contains("elite");
            if (explicitExternalXbox)
                return false;

            return lower.Contains("360") || lower == "xinput" || lower.Contains("xinput controller");
        }

        private static GamepadFamily DetectFamily(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return CrimsonSteamDeck.IsSteamDeck ? GamepadFamily.SteamDeck : GamepadFamily.Generic;

            string lower = name.ToLowerInvariant();

            // Priorite 1 : PlayStation explicite (garantit PS4/PS5 meme sur un Steam Deck docke)
            if (IsPlayStationName(lower))
                return GamepadFamily.PlayStation;

            // Priorite 2 : Steam Deck explicite
            if (IsExplicitSteamDeckName(lower))
                return GamepadFamily.SteamDeck;

            // Priorite 3 : Xbox explicite (hors pad virtuel Xbox 360/XInput integre du Steam Deck)
            if (lower.Contains("xbox") || lower.Contains("x-box") || lower.Contains("xinput") || lower.Contains("microsoft"))
            {
                if (CrimsonSteamDeck.IsSteamDeck && IsSteamDeckVirtualXboxPad(lower))
                    return GamepadFamily.SteamDeck;
                return GamepadFamily.Xbox;
            }

            // Priorite 4 : Nintendo
            if (lower.Contains("nintendo") || lower.Contains("switch") || lower.Contains("pro controller") || lower.Contains("joy-con"))
                return GamepadFamily.Nintendo;

            // Repli : Steam Deck si l'hote est un Steam Deck, sinon generique
            return CrimsonSteamDeck.IsSteamDeck ? GamepadFamily.SteamDeck : GamepadFamily.Generic;
        }

        private static void RefreshLegacyProfile(bool force)
        {
            if (!force && Time.unscaledTime < _nextJoystickScanTime) return;
            _nextJoystickScanTime = Time.unscaledTime + 1.0f;

            _legacyJoyConnected = false;
            _legacyJoyName = "";
            if (IsMacPlatform()) _legacyProfile = LegacyProfile.XboxMac;
            else if (IsLinuxPlatform()) _legacyProfile = LegacyProfile.XboxLinux;
            else if (IsWindowsPlatform()) _legacyProfile = LegacyProfile.XboxWindows;
            else if (IsWebGLPlatform()) _legacyProfile = LegacyProfile.WebGLStandard;
            else _legacyProfile = LegacyProfile.Standard;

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
                if (IsPlayStationName(lower))
                    _legacyProfile = LegacyProfile.PlayStationMac;
                else if (lower.Contains("pro controller") || lower.Contains("nintendo") || lower.Contains("joy-con") || lower.Contains("switch"))
                    _legacyProfile = LegacyProfile.NintendoMac;
                else
                    _legacyProfile = LegacyProfile.XboxMac;
            }
            else if (IsLinuxPlatform())
            {
                // Steam Deck (SteamOS) expose un pad virtuel Xbox 360 / Steam Input
                if (IsPlayStationName(lower) && !lower.Contains("steam") && !lower.Contains("xbox") && !lower.Contains("x-box"))
                    _legacyProfile = LegacyProfile.PlayStationLinux;
                else
                    _legacyProfile = LegacyProfile.XboxLinux;
            }
            else if (IsWindowsPlatform())
            {
                // Proton sur Steam Deck expose XInput (Xbox 360 Controller)
                if (IsPlayStationName(lower) && !lower.Contains("steam") && !lower.Contains("xbox") && !lower.Contains("xinput"))
                    _legacyProfile = LegacyProfile.PlayStationWindows;
                else
                    _legacyProfile = LegacyProfile.XboxWindows;
            }
            else if (IsWebGLPlatform())
            {
                _legacyProfile = LegacyProfile.WebGLStandard;
            }
            else
            {
                _legacyProfile = LegacyProfile.Standard;
            }
        }

        private static bool IsWebGLPlatform()
        {
            return Application.platform == RuntimePlatform.WebGLPlayer;
        }

        private static bool IsMacPlatform()
        {
            return Application.platform == RuntimePlatform.OSXPlayer || Application.platform == RuntimePlatform.OSXEditor;
        }

        private static bool IsLinuxPlatform()
        {
            return Application.platform == RuntimePlatform.LinuxPlayer || Application.platform == RuntimePlatform.LinuxEditor;
        }

        private static bool IsWindowsPlatform()
        {
            return Application.platform == RuntimePlatform.WindowsPlayer || Application.platform == RuntimePlatform.WindowsEditor;
        }

        private static bool JoyBtn(int index)
        {
            if (index < 0 || index >= 20) return false;
            return Input.GetKey((KeyCode)((int)KeyCode.JoystickButton0 + index));
        }

        private static string FormatConnectedName(string rawName, GamepadFamily detectedFamily)
        {
            if (detectedFamily == GamepadFamily.SteamDeck && CrimsonSteamDeck.IsSteamDeck)
            {
                if (string.IsNullOrWhiteSpace(rawName)) return "Steam Deck";
                string lower = rawName.ToLowerInvariant();
                if (IsExplicitSteamDeckName(lower) || IsSteamDeckVirtualXboxPad(lower) || lower.Contains("steam"))
                    return "Steam Deck";
            }
            return rawName ?? "";
        }

        private static void PollLegacyInput()
        {
            RefreshLegacyProfile(false);
            IsConnected = _legacyJoyConnected;
            Family = DetectFamily(_legacyJoyName);
            ConnectedName = FormatConnectedName(_legacyJoyName, Family);

            // 1. Boutons selon le profil detecte
            switch (_legacyProfile)
            {
                case LegacyProfile.PlayStationMac:
                case LegacyProfile.PlayStationWindows:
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

                case LegacyProfile.PlayStationLinux:
                    CurButtons[(int)PadButton.A] = JoyBtn(0);
                    CurButtons[(int)PadButton.B] = JoyBtn(1);
                    CurButtons[(int)PadButton.X] = JoyBtn(3);
                    CurButtons[(int)PadButton.Y] = JoyBtn(2);
                    CurButtons[(int)PadButton.LB] = JoyBtn(4);
                    CurButtons[(int)PadButton.RB] = JoyBtn(5);
                    CurButtons[(int)PadButton.LT] = JoyBtn(6);
                    CurButtons[(int)PadButton.RT] = JoyBtn(7);
                    CurButtons[(int)PadButton.Select] = JoyBtn(8);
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

                case LegacyProfile.XboxLinux:
                case LegacyProfile.XboxWindows:
                    // Mapping strict XInput / Steam Deck (6=View/Back, 7=Menu/Start ; ne jamais mapper 8/9 qui sont Guide/L3/R3)
                    CurButtons[(int)PadButton.A] = JoyBtn(0);
                    CurButtons[(int)PadButton.B] = JoyBtn(1);
                    CurButtons[(int)PadButton.X] = JoyBtn(2);
                    CurButtons[(int)PadButton.Y] = JoyBtn(3);
                    CurButtons[(int)PadButton.LB] = JoyBtn(4);
                    CurButtons[(int)PadButton.RB] = JoyBtn(5);
                    CurButtons[(int)PadButton.Select] = JoyBtn(6);
                    CurButtons[(int)PadButton.Start] = JoyBtn(7);
                    break;

                case LegacyProfile.WebGLStandard:
                    // Mapping W3C Standard Gamepad API (navigateurs Windows 8 / Chrome / Firefox)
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
                    CurButtons[(int)PadButton.DpadUp] = JoyBtn(12);
                    CurButtons[(int)PadButton.DpadDown] = JoyBtn(13);
                    CurButtons[(int)PadButton.DpadLeft] = JoyBtn(14);
                    CurButtons[(int)PadButton.DpadRight] = JoyBtn(15);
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

            // 2. Triggers analogiques selon la plateforme et le profil (Xbox vs DualSense/PS)
            if (IsLinuxPlatform())
            {
                // Sur Linux evdev / SteamOS (Xbox & DualSense hid-playstation) : LT/L2 = axe 2 (-1..+1), RT/R2 = axe 5 (-1..+1)
                if ((_hasPadAxis2 && Input.GetAxisRaw("PadAxis2") > 0.25f) || (_hasPadLT && Input.GetAxisRaw("PadLT") > 0.45f))
                    CurButtons[(int)PadButton.LT] = true;
                if ((_hasPadAxis5 && Input.GetAxisRaw("PadAxis5") > 0.25f) || (_hasPadRT && Input.GetAxisRaw("PadRT") > 0.45f))
                    CurButtons[(int)PadButton.RT] = true;
            }
            else if (IsWindowsPlatform())
            {
                if (_legacyProfile == LegacyProfile.PlayStationWindows)
                {
                    // DualSense / DualShock 4 Windows DirectInput : L2 = btn 6 ou axe 3 (-1..+1), R2 = btn 7 ou axe 4 (-1..+1)
                    // Ne JAMAIS lire PadAxis2 ici (c'est le stick droit X sur DualSense Windows)
                    if (_hasPadAxis3 && Input.GetAxisRaw("PadAxis3") > 0.25f) CurButtons[(int)PadButton.LT] = true;
                    if (_hasPadAxis4 && Input.GetAxisRaw("PadAxis4") > 0.25f) CurButtons[(int)PadButton.RT] = true;
                }
                else
                {
                    // Windows / Proton XInput (Xbox) : LT = axe 8 (0..1) ou axe 2 > 0, RT = axe 9 (0..1) ou axe 2 < 0
                    if ((_hasPadLT && Input.GetAxisRaw("PadLT") > 0.45f) || (_hasPadAxis2 && Input.GetAxisRaw("PadAxis2") > 0.45f))
                        CurButtons[(int)PadButton.LT] = true;
                    if ((_hasPadRT && Input.GetAxisRaw("PadRT") > 0.45f) || (_hasPadAxis2 && Input.GetAxisRaw("PadAxis2") < -0.45f))
                        CurButtons[(int)PadButton.RT] = true;
                }
            }
            else if (!IsWebGLPlatform())
            {
                // Repli macOS Legacy (hors GCController) : LT/L2 = axe 4 (-1..+1) ou PadLT, RT/R2 = axe 5 (-1..+1) ou PadRT
                if ((_hasPadLT && Input.GetAxisRaw("PadLT") > 0.45f) || (_hasPadAxis4 && Input.GetAxisRaw("PadAxis4") > 0.25f))
                    CurButtons[(int)PadButton.LT] = true;
                if ((_hasPadRT && Input.GetAxisRaw("PadRT") > 0.45f) || (_hasPadAxis5 && Input.GetAxisRaw("PadAxis5") > 0.25f))
                    CurButtons[(int)PadButton.RT] = true;
            }

            // 3. Axes stick gauche + D-pad (separation stricte par OS & profil pour ne jamais lire RT/Stick Droit comme D-pad)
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
            if (IsLinuxPlatform())
            {
                // Linux evdev / Steam Deck / DualSense : D-pad X = axe 6, D-pad Y = axe 7 (inverse dans InputManager)
                if (_hasPadAxis6) dx = Input.GetAxisRaw("PadAxis6");
                else if (_hasPadDpadX2) dx = Input.GetAxisRaw("PadDpadX2");

                if (_hasPadAxis7) dy = Input.GetAxisRaw("PadAxis7");
                else if (_hasPadDpadY2) dy = Input.GetAxisRaw("PadDpadY2");
            }
            else if (IsWindowsPlatform())
            {
                if (_legacyProfile == LegacyProfile.PlayStationWindows)
                {
                    // DualSense / DualShock 4 Windows DirectInput : D-pad X = axe 6, D-pad Y = axe 7 (non inverse, donc -PadAxis7)
                    // Ne JAMAIS lire PadAxis5 ici (c'est le stick droit Y sur DualSense Windows)
                    if (_hasPadAxis6) dx = Input.GetAxisRaw("PadAxis6");
                    if (_hasPadAxis7) dy = -Input.GetAxisRaw("PadAxis7");
                }
                else
                {
                    // Windows / Proton XInput (Xbox) : D-pad X = axe 5, D-pad Y = axe 6 (haut = +1, non inverse)
                    if (_hasPadAxis5) dx = Input.GetAxisRaw("PadAxis5");
                    if (_hasPadAxis6) dy = Input.GetAxisRaw("PadAxis6");
                }
            }
            else if (IsWebGLPlatform())
            {
                // En WebGL, les boutons D-pad W3C (12..15) sont deja lus dans CurButtons
                if (CurButtons[(int)PadButton.DpadRight]) dx = 1f;
                else if (CurButtons[(int)PadButton.DpadLeft]) dx = -1f;
                if (CurButtons[(int)PadButton.DpadUp]) dy = 1f;
                else if (CurButtons[(int)PadButton.DpadDown]) dy = -1f;
            }
            else
            {
                // Repli macOS Legacy : D-pad X = axe 6 (PadDpadX2), D-pad Y = axe 7 (PadDpadY2).
                // Ne JAMAIS lire axes 4/5 (PadDpadX/PadDpadY) qui sont LT/RT sur Xbox & DualSense macOS !
                if (_hasPadDpadX2) dx = Input.GetAxisRaw("PadDpadX2");
                if (_hasPadDpadY2) dy = Input.GetAxisRaw("PadDpadY2");
            }

            if (dx > 0.45f) CurButtons[(int)PadButton.DpadRight] = true;
            else if (dx < -0.45f) CurButtons[(int)PadButton.DpadLeft] = true;
            if (dy > 0.45f) CurButtons[(int)PadButton.DpadUp] = true;
            else if (dy < -0.45f) CurButtons[(int)PadButton.DpadDown] = true;

            Vector2 stick = ApplyDeadzone(new Vector2(sx, sy), 0.22f);
            Vector2 dpad = ApplyDeadzone(new Vector2(dx, dy), 0.35f);
            LeftStick = stick;
            MoveVector = dpad.sqrMagnitude > stick.sqrMagnitude ? dpad : stick;

            // Stick droit (rotation apercu Armoire) selon la plateforme et le profil
            float rx = 0f;
            float ry = 0f;
            if (IsLinuxPlatform())
            {
                if (_hasPadAxis3) rx = Input.GetAxisRaw("PadAxis3");
                if (_hasPadAxis4) ry = -Input.GetAxisRaw("PadAxis4");
            }
            else if (IsWindowsPlatform())
            {
                if (_legacyProfile == LegacyProfile.PlayStationWindows)
                {
                    if (_hasPadAxis2) rx = Input.GetAxisRaw("PadAxis2");
                    if (_hasPadAxis5) ry = -Input.GetAxisRaw("PadAxis5");
                }
                else
                {
                    if (_hasPadAxis3) rx = Input.GetAxisRaw("PadAxis3");
                    if (_hasPadAxis4) ry = -Input.GetAxisRaw("PadAxis4");
                }
            }
            else if (!IsWebGLPlatform())
            {
                if (_hasPadAxis2) rx = Input.GetAxisRaw("PadAxis2");
                if (_hasPadAxis3) ry = -Input.GetAxisRaw("PadAxis3");
            }
            RightStick = ApplyDeadzone(new Vector2(rx, ry), 0.24f);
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
    }
}
