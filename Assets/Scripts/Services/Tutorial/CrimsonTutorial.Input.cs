using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // DETECTION PERIPHERIQUE & NAVIGATION MANETTE / CLAVIER DU GRIMOIRE
        // =====================================================================
        private bool _usingGamepad;

        // Etat de navigation manette / clavier dans le Grimoire (onglets, sous-onglets & focus)
        private float _grimoirePadRepeatH;
        private float _grimoirePadRepeatV;
        private int _grimoireFocusIdx;
        private int _grimoireActionCount;
        private bool _grimoireSubmitRequested;
        private bool _grimoireKeyboardFocus;

        private static bool DetectConnectedJoystick()
        {
            if (CrimsonGamepad.IsConnected) return true;
            string[] joysticks = Input.GetJoystickNames();
            if (joysticks == null) return false;
            for (int i = 0; i < joysticks.Length; i++)
            {
                if (!string.IsNullOrWhiteSpace(joysticks[i]))
                    return true;
            }
            return false;
        }

        private void UpdateInputDeviceDetection()
        {
            PollMouseMovementForGamepadSwitch();

            bool padUsed = CrimsonGamepad.AnyInputThisFrame;
            bool rawJoyBtnDown = CrimsonGamepad.AnyRawLegacyJoystickButtonDown();
            bool mouseClicked = Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2);

            if (padUsed || rawJoyBtnDown)
            {
                _usingGamepad = true;
            }
            else if (mouseClicked || _mouseMovedSignificantlyThisFrame || (Input.anyKeyDown && !rawJoyBtnDown && !CrimsonGamepad.AnyButtonDownThisFrame))
            {
                _usingGamepad = false;
                if (mouseClicked || _mouseMovedSignificantlyThisFrame)
                    _grimoireKeyboardFocus = false;
            }

            UpdateCursorVisibilityForGamepad();
        }

        private string GetActionHint(string actionKey)
        {
            return CrimsonGamepadLabels.GetActionHint(actionKey, _usingGamepad);
        }

        private bool HandleDrawerMenuInput()
        {
            if (_modalClosedThisFrame) return true;

            bool selectHeld = PadHeld(PadButton.Select);
            bool startHeld = PadHeld(PadButton.Start);

            // Evite d'ouvrir le Grimoire si le joueur fait Select+Start pour passer le tutoriel
            bool isSkipChord = _state != null && !_state.tutorialCompleted && selectHeld && startHeld;
            bool toggleKb = Input.GetKeyDown(KeyCode.B) || Input.GetKeyDown(KeyCode.Tab);
            bool togglePad = !isSkipChord && PadDown(PadButton.Select);

            if (toggleKb || togglePad)
            {
                if (togglePad) _usingGamepad = true;
                if (_drawerOpen)
                {
                    CloseDrawerAndMerchant();
                }
                else
                {
                    if (IsPlayerClimbingOrDropping())
                    {
                        ShowToast(CrimsonLoc.Pick(
                            "Descends de l'arbre pour ouvrir le Grimoire !",
                            "Climb down from the tree to open the Grimoire!",
                            "Baja del arbol para abrir el Grimorio!"));
                        return true;
                    }
                    OpenGrimoireTab(NormalizeVisibleGrimoireTab(_activeTab));
                }
                return true;
            }

            if (!_drawerOpen)
            {
                _grimoireSubmitRequested = false;
                return false;
            }

            // Fermer le Grimoire ou le panneau Marchand via B (manette) ou Echap (clavier)
            if (PadDown(PadButton.B) || Input.GetKeyDown(KeyCode.Escape))
            {
                if (PadDown(PadButton.B)) _usingGamepad = true;
                CloseDrawerAndMerchant();
                return true;
            }

            float udt = Mathf.Min(0.06f, Time.unscaledDeltaTime);
            if (_grimoirePadRepeatH > 0f) _grimoirePadRepeatH = Mathf.Max(0f, _grimoirePadRepeatH - udt);
            if (_grimoirePadRepeatV > 0f) _grimoirePadRepeatV = Mathf.Max(0f, _grimoirePadRepeatV - udt);

            // LB / RB (ou PageUp / PageDown / 1-3 au clavier) : onglets principaux dans le Grimoire
            bool prevMainTabKb = Input.GetKeyDown(KeyCode.PageUp) || Input.GetKeyDown(KeyCode.Alpha1);
            bool nextMainTabKb = Input.GetKeyDown(KeyCode.PageDown) || Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Alpha3);

            if (PadDown(PadButton.LB) || prevMainTabKb)
            {
                if (PadDown(PadButton.LB)) _usingGamepad = true;
                else _grimoireKeyboardFocus = true;
                if (Input.GetKeyDown(KeyCode.Alpha1))
                    SwitchMainTab(GrimoireTabShop);
                else
                    StepGrimoireMainTab(-1);
                return true;
            }

            if (PadDown(PadButton.RB) || nextMainTabKb)
            {
                if (PadDown(PadButton.RB)) _usingGamepad = true;
                else _grimoireKeyboardFocus = true;
                if (Input.GetKeyDown(KeyCode.Alpha2))
                    SwitchMainTab(IsMoonTabUnlocked() ? GrimoireTabMoon : GrimoireTabEternal);
                else if (Input.GetKeyDown(KeyCode.Alpha3))
                    SwitchMainTab(GrimoireTabEternal);
                else
                    StepGrimoireMainTab(1);
                return true;
            }

            // LT / RT : changer de sous-onglet rapidement
            if (PadDown(PadButton.LT))
            {
                _usingGamepad = true;
                StepGrimoireSubTab(-1);
                return true;
            }
            if (PadDown(PadButton.RT))
            {
                _usingGamepad = true;
                StepGrimoireSubTab(1);
                return true;
            }

            Vector2 padMove = CrimsonGamepad.MoveVector;
            // Stick/D-Pad/Clavier Horizontal : changer de sous-onglet
            float h = padMove.x;
            bool kbLeft = Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.Q);
            bool kbRight = Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D);
            if (PadDown(PadButton.DpadLeft) || kbLeft)
            {
                if (PadDown(PadButton.DpadLeft)) _usingGamepad = true;
                else _grimoireKeyboardFocus = true;
                StepGrimoireSubTab(-1);
                _grimoirePadRepeatH = 0.22f;
            }
            else if (PadDown(PadButton.DpadRight) || kbRight)
            {
                if (PadDown(PadButton.DpadRight)) _usingGamepad = true;
                else _grimoireKeyboardFocus = true;
                StepGrimoireSubTab(1);
                _grimoirePadRepeatH = 0.22f;
            }
            else if (Mathf.Abs(h) > 0.55f)
            {
                _usingGamepad = true;
                if (_grimoirePadRepeatH <= 0f)
                {
                    StepGrimoireSubTab(h > 0f ? 1 : -1);
                    _grimoirePadRepeatH = 0.22f;
                }
            }
            else
            {
                _grimoirePadRepeatH = 0f;
            }

            // Stick/D-Pad/Clavier Vertical : deplacer le focus + scroller
            float v = padMove.y;
            bool kbUp = Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.Z);
            bool kbDown = Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S);
            if ((PadDown(PadButton.DpadUp) || kbUp) && _grimoireActionCount > 0)
            {
                if (PadDown(PadButton.DpadUp)) _usingGamepad = true;
                else _grimoireKeyboardFocus = true;
                _grimoireFocusIdx = (_grimoireFocusIdx - 1 + _grimoireActionCount) % _grimoireActionCount;
                _grimoireAutoScrollPending = true;
                _grimoirePadRepeatV = 0.22f;
            }
            else if ((PadDown(PadButton.DpadDown) || kbDown) && _grimoireActionCount > 0)
            {
                if (PadDown(PadButton.DpadDown)) _usingGamepad = true;
                else _grimoireKeyboardFocus = true;
                _grimoireFocusIdx = (_grimoireFocusIdx + 1) % _grimoireActionCount;
                _grimoireAutoScrollPending = true;
                _grimoirePadRepeatV = 0.22f;
            }
            else if (Mathf.Abs(v) > 0.35f)
            {
                _usingGamepad = true;
                _shopScroll.y = Mathf.Max(0f, _shopScroll.y - v * 420f * udt);
                if (Mathf.Abs(v) > 0.55f && _grimoirePadRepeatV <= 0f && _grimoireActionCount > 0)
                {
                    int dir = v < 0f ? 1 : -1;
                    _grimoireFocusIdx = (_grimoireFocusIdx + dir + _grimoireActionCount) % _grimoireActionCount;
                    _grimoireAutoScrollPending = true;
                    _grimoirePadRepeatV = 0.18f;
                }
            }
            else
            {
                _grimoirePadRepeatV = 0f;
            }

            // A / Entree / Espace : activer le bouton/carte selectionne dans le Grimoire
            bool kbConfirm = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || (_grimoireKeyboardFocus && Input.GetKeyDown(KeyCode.Space));
            if (PadDown(PadButton.A) || kbConfirm)
            {
                if (PadDown(PadButton.A)) _usingGamepad = true;
                else _grimoireKeyboardFocus = true;
                _grimoireSubmitRequested = true;
                return true;
            }

            return true;
        }
    }
}
