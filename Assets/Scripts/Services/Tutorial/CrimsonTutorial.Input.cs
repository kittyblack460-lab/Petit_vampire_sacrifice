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
        private const float GrimoireHoldRepeatInterval = 0.125f;
        private float _grimoirePadRepeatH;
        private float _grimoirePadRepeatV;
        private int _grimoireFocusIdx;
        private int _grimoireActionCount;
        private bool _grimoireSubmitRequested;
        private bool _grimoireSubmitIsRepeat;
        private bool _grimoireSubmitHolding;
        private float _grimoireSubmitHoldTimer;
        private int _grimoireSubmitHoldFocusIdx = -1;
        private int _grimoireSubmitHoldTab = -1;
        private int _grimoireSubmitHoldSubTab = -1;
        private bool _grimoireKeyboardFocus;

        private int GetActiveGrimoireSubTab()
        {
            if (_activeTab == GrimoireTabShop) return _shopSubTab;
            if (_activeTab == GrimoireTabEternal) return _prestigeSubTab;
            return 0;
        }

        private void ResetGrimoireSubmitHold()
        {
            _grimoireSubmitHolding = false;
            _grimoireSubmitHoldTimer = 0f;
            _grimoireSubmitHoldFocusIdx = -1;
            _grimoireSubmitHoldTab = -1;
            _grimoireSubmitHoldSubTab = -1;
            _grimoireSubmitIsRepeat = false;
        }

        private void ResetGrimoireHoldState()
        {
            ResetGrimoireSubmitHold();
            _grimoireSubmitRequested = false;
            _mouseHoldBtnId = null;
            _mouseHoldConsumedClick = false;
        }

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
            if (_touchMode && !_usingGamepad) return TouchHint(actionKey);
            return CrimsonGamepadLabels.GetActionHint(actionKey, _usingGamepad);
        }

        private bool HandleDrawerMenuInput()
        {
            if (_modalClosedThisFrame) return true;

            bool selectHeld = PadHeld(PadButton.Select);
            bool startHeld = PadHeld(PadButton.Start);

            // Evite d'ouvrir le Grimoire si le joueur fait Select+Start pour passer le tutoriel
            bool isSkipChord = _state != null && !_state.tutorialCompleted && selectHeld && startHeld;
            bool toggleKb = TouchDown(TouchAction.Book) || Input.GetKeyDown(KeyCode.B) || Input.GetKeyDown(KeyCode.Tab);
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
                        ShowBlockedAction(CrimsonLoc.Pick(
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
                ResetGrimoireHoldState();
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
                if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Alpha3))
                    SwitchMainTab(GrimoireTabEternal);
                else
                    StepGrimoireMainTab(1);
                return true;
            }

            // LT / RT : changer de sous-onglet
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
            // Stick/D-Pad/Clavier Horizontal : deplacer la selection sur la ligne 25%/50%/100% de la Lune, sinon changer de sous-onglet
            float h = padMove.x;
            bool kbLeft = Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.Q);
            bool kbRight = Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D);
            int navH = 0;
            if (PadDown(PadButton.DpadLeft) || kbLeft)
            {
                if (PadDown(PadButton.DpadLeft)) _usingGamepad = true;
                else _grimoireKeyboardFocus = true;
                navH = -1;
                _grimoirePadRepeatH = 0.20f;
            }
            else if (PadDown(PadButton.DpadRight) || kbRight)
            {
                if (PadDown(PadButton.DpadRight)) _usingGamepad = true;
                else _grimoireKeyboardFocus = true;
                navH = 1;
                _grimoirePadRepeatH = 0.20f;
            }
            else if (Mathf.Abs(h) > 0.55f)
            {
                _usingGamepad = true;
                if (_grimoirePadRepeatH <= 0f)
                {
                    navH = h > 0f ? 1 : -1;
                    _grimoirePadRepeatH = 0.20f;
                }
            }
            else
            {
                _grimoirePadRepeatH = 0f;
            }

            if (navH != 0)
            {
                StepGrimoireSubTab(navH);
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
                ResetGrimoireSubmitHold();
            }
            else if ((PadDown(PadButton.DpadDown) || kbDown) && _grimoireActionCount > 0)
            {
                if (PadDown(PadButton.DpadDown)) _usingGamepad = true;
                else _grimoireKeyboardFocus = true;
                _grimoireFocusIdx = (_grimoireFocusIdx + 1) % _grimoireActionCount;
                _grimoireAutoScrollPending = true;
                _grimoirePadRepeatV = 0.22f;
                ResetGrimoireSubmitHold();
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
                    ResetGrimoireSubmitHold();
                }
            }
            else
            {
                _grimoirePadRepeatV = 0f;
            }

            // A / Entree / Espace : activer le bouton/carte selectionne (+ achat repete toutes les 0.125s en maintenant appuye)
            bool padConfirmDown = PadDown(PadButton.A);
            bool padConfirmHeld = PadHeld(PadButton.A);
            bool kbConfirmDown = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || (_grimoireKeyboardFocus && Input.GetKeyDown(KeyCode.Space));
            bool kbConfirmHeld = Input.GetKey(KeyCode.Return) || Input.GetKey(KeyCode.KeypadEnter) || (_grimoireKeyboardFocus && Input.GetKey(KeyCode.Space));

            if (padConfirmDown || kbConfirmDown)
            {
                if (padConfirmDown) _usingGamepad = true;
                else _grimoireKeyboardFocus = true;
                _grimoireSubmitRequested = true;
                _grimoireSubmitIsRepeat = false;
                _grimoireSubmitHolding = true;
                _grimoireSubmitHoldTimer = GrimoireHoldRepeatInterval;
                _grimoireSubmitHoldFocusIdx = _grimoireFocusIdx;
                _grimoireSubmitHoldTab = _activeTab;
                _grimoireSubmitHoldSubTab = GetActiveGrimoireSubTab();
                return true;
            }

            if (_grimoireSubmitHolding)
            {
                bool stillHeld = padConfirmHeld || kbConfirmHeld;
                bool sameTarget = _grimoireFocusIdx == _grimoireSubmitHoldFocusIdx
                    && _activeTab == _grimoireSubmitHoldTab
                    && GetActiveGrimoireSubTab() == _grimoireSubmitHoldSubTab;
                if (stillHeld && sameTarget)
                {
                    _grimoireSubmitHoldTimer -= udt;
                    if (_grimoireSubmitHoldTimer <= 0f)
                    {
                        _grimoireSubmitHoldTimer = GrimoireHoldRepeatInterval;
                        _grimoireSubmitRequested = true;
                        _grimoireSubmitIsRepeat = true;
                    }
                }
                else
                {
                    ResetGrimoireSubmitHold();
                }
            }

            return true;
        }
    }
}
