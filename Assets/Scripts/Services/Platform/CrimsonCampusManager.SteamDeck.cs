using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // CYCLE DE VIE STEAM DECK (PAUSE AUTO OVERLAY/VEILLE, CURSEUR, SAUVEGARDE)
        // =====================================================================
        private Vector3 _lastCursorMousePos;
        private bool _cursorMousePosInit;
        private bool _mouseMovedSignificantlyThisFrame;

        private void InitSteamDeckPlatform()
        {
            CrimsonSteamDeck.Initialize();
            _cursorMousePosInit = false;
            _mouseMovedSignificantlyThisFrame = false;

            if (CrimsonSteamDeck.ShouldDefaultToGamepad())
            {
                _usingGamepad = true;
                ApplyCursorVisibility(false);
            }
        }

        private void PollMouseMovementForGamepadSwitch()
        {
            Vector3 curPos = Input.mousePosition;
            if (!_cursorMousePosInit)
            {
                _lastCursorMousePos = curPos;
                _cursorMousePosInit = true;
                _mouseMovedSignificantlyThisFrame = false;
                return;
            }

            float sqrDelta = (curPos - _lastCursorMousePos).sqrMagnitude;
            _mouseMovedSignificantlyThisFrame = sqrDelta >= 64f; // >= 8 px reels (evite les micro-tremblements trackpad)
            if (_mouseMovedSignificantlyThisFrame)
            {
                _lastCursorMousePos = curPos;
            }
        }

        private void UpdateCursorVisibilityForGamepad()
        {
            bool shouldShow = !_usingGamepad && !IsTrailerView();
            ApplyCursorVisibility(shouldShow);
        }

        private static void ApplyCursorVisibility(bool visible)
        {
            if (Application.isBatchMode) return;
            if (Cursor.visible != visible)
            {
                Cursor.visible = visible;
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus || _menuCaptureActive) return; // plusieurs captures peuvent tourner cote a cote
            HandleExternalSuspendOrOverlay();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (!pauseStatus) return;
            HandleExternalSuspendOrOverlay();
        }

        private void OnApplicationQuit()
        {
            PerformFinalShutdownCleanup();
        }

        private void HandleExternalSuspendOrOverlay()
        {
            ResetTouch();
            if (_isQuitting || _pendingSafeQuit) return;
            CrimsonGamepad.StopHaptics();
            if (_state != null)
            {
                SaveGame(false);
            }

            // Met automatiquement en pause si le joueur ouvre le menu STEAM / Quick Access ou met la console en veille
            // Jamais pendant les modales/cinematiques (evite un softlock complet si la fenetre perd le focus)
            if (!_onSplashScreen && !_onStoryScreen && !_onLandingScreen && !_paused && !_isDead
                && !_showVictoryOverlay && !_showConfirmModal && !_showMapSelectorModal
                && !_showWardrobeModal && !IsVictorySequenceActive())
            {
                SetPaused(true);
            }
        }
    }
}
