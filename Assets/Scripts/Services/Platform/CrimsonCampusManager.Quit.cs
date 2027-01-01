using System;
using System.Runtime.InteropServices;
using System.Threading;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // CYCLE DE FERMETURE UNIFIE & GARDE-FOU ANTI-BLOCAGE MACOS
        // =====================================================================
        private bool _isQuitting;
        private bool _pendingSafeQuit;
        private bool _shutdownCleanedUp;
        private bool _quitHooksRegistered;

#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        private static int _macQuitWatchdogArmed;

        [DllImport("/usr/lib/libSystem.B.dylib", EntryPoint = "_exit")]
        private static extern void PosixExitImmediate(int status);
#endif

        private void InitQuitLifecycleHooks()
        {
            _isQuitting = false;
            _pendingSafeQuit = false;
            _shutdownCleanedUp = false;
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            Interlocked.Exchange(ref _macQuitWatchdogArmed, 0);
#endif
            if (!_quitHooksRegistered)
            {
                Application.wantsToQuit += HandleApplicationWantsToQuit;
                Application.quitting += HandleApplicationQuitting;
                _quitHooksRegistered = true;
            }
        }

        private void DisposeQuitLifecycleHooks()
        {
            if (!_quitHooksRegistered) return;
            Application.wantsToQuit -= HandleApplicationWantsToQuit;
            Application.quitting -= HandleApplicationQuitting;
            _quitHooksRegistered = false;
        }

        /// <summary>
        /// Differe la fermeture d'une frame hors OnGUI afin de terminer proprement
        /// le rendu IMGUI avant de lancer la sequence de sauvegarde et d'arret.
        /// </summary>
        private void RequestSafeQuitFromUi()
        {
            if (_isQuitting || _pendingSafeQuit) return;
            _pendingSafeQuit = true;
        }

        private bool ProcessPendingQuitIfRequested()
        {
            if (_isQuitting) return true;
            if (!_pendingSafeQuit) return false;

            _pendingSafeQuit = false;
            ExecuteSafeApplicationQuit();
            return true;
        }

        private void ExecuteSafeApplicationQuit()
        {
            PerformFinalShutdownCleanup();
#if !(UNITY_WEBGL && !UNITY_EDITOR)
            Application.Quit();
#endif
        }

        private void QuitGameImmediatelyWithSave()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (CanSaveCurrentAliveRun())
                CaptureAliveRunSnapshotToState();
            if (_state != null)
                SaveGame(false);
            PlayerPrefs.Save();
            if (!_onLandingScreen && !_isDead)
                SaveAliveRunAndReturnToLanding();
#else
            ExecuteSafeApplicationQuit();
#endif
        }

        private bool HandleSystemQuitAndWindowShortcuts()
        {
#if !(UNITY_WEBGL && !UNITY_EDITOR)
            bool cmdHeld = Input.GetKey(KeyCode.LeftCommand) || Input.GetKey(KeyCode.RightCommand);
            bool altHeld = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);

            // Cmd+Q (macOS) ou Alt+F4 (Windows/Linux) : sauvegarde et ferme immediatement depuis n'importe quel ecran
            if ((cmdHeld && Input.GetKeyDown(KeyCode.Q)) || (altHeld && Input.GetKeyDown(KeyCode.F4)))
            {
                QuitGameImmediatelyWithSave();
                return true;
            }

            // Cmd+F (macOS), F11 ou Alt+Entree : bascule instantanement entre Fenetre et Plein ecran
            if ((cmdHeld && Input.GetKeyDown(KeyCode.F))
                || Input.GetKeyDown(KeyCode.F11)
                || (altHeld && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))))
            {
                _displayMode = _displayMode == 2 ? 0 : 2;
                ApplyResolution();
                _audio?.Play("click");
                return true;
            }
#endif
            return false;
        }

        private void TriggerQuitConfirm()
        {
#if UNITY_IOS && !UNITY_EDITOR
            if (CanSaveCurrentAliveRun()) SaveAliveRunAndReturnToLanding();
            return;
#else
            bool savingLiveRun = CanSaveCurrentAliveRun();
            Action onCancel = BuildReturnToPauseCancelCallback(_paused, _pausePage, _pauseFocusIdx);
            SetPaused(false);
            if (savingLiveRun)
            {
                OpenConfirm(
                    CrimsonLoc.Pick(
                        "Sauvegarder et quitter le jeu ?",
                        "Save and quit game?",
                        "Guardar y salir del juego?"),
                    CrimsonLoc.Pick(
                        "Ta partie en cours sera sauvegardee. Tu la retrouveras en cliquant sur CONTINUER.",
                        "Your current run will be saved. Click CONTINUE next time to pick up where you left off.",
                        "Tu partida actual se guardara. Podras retomarla al pulsar CONTINUAR."),
                    () =>
                    {
#if UNITY_WEBGL && !UNITY_EDITOR
                        CaptureAliveRunSnapshotToState();
                        SaveGame(false);
                        SaveAliveRunAndReturnToLanding();
#else
                        RequestSafeQuitFromUi();
#endif
                    },
                    onCancel);
                return;
            }

            OpenConfirm(
                T("Quitter le jeu ?"),
                T("Ta progression est sauvegardee automatiquement."),
                () =>
                {
#if UNITY_WEBGL && !UNITY_EDITOR
                    SaveGame(false);
                    ShowToast(CrimsonLoc.Pick(
                        "Sauvegarde OK ! Fermez l'onglet et la fenetre noire pour quitter.",
                        "Saved! Close this tab and the console window to exit.",
                        "Guardado! Cierra la pestana y la ventana consola para salir."));
#else
                    RequestSafeQuitFromUi();
#endif
                },
                onCancel);
#endif
        }

        private bool HandleApplicationWantsToQuit()
        {
            PerformFinalShutdownCleanup();
            return true;
        }

        private void HandleApplicationQuitting()
        {
            PerformFinalShutdownCleanup();
        }

        /// <summary>
        /// Sequence d'arret idempotente executee une seule fois quel que soit le chemin de sortie
        /// (menu Pause, Ecran Titre, Cmd+Q, Alt+F4, croix de fenetre, Dock -> Quitter).
        /// </summary>
        private void PerformFinalShutdownCleanup()
        {
            if (_shutdownCleanedUp) return;
            _shutdownCleanedUp = true;
            _isQuitting = true;
            _pendingSafeQuit = false;

            Time.timeScale = 1f;
            ApplyCursorVisibility(true);

            try
            {
                if (CanSaveCurrentAliveRun())
                    CaptureAliveRunSnapshotToState();
                if (_state != null)
                    SaveGame(false);
                PlayerPrefs.Save();
            }
            catch
            {
                // Une erreur d'ecriture disque ne doit jamais bloquer la fermeture
            }

            try { _audio?.BeginShutdown(); } catch { }
            try { CrimsonGamepad.BeginShutdown(); } catch { }
            try { CrimsonDisplayProfile.BeginShutdown(); } catch { }

            try
            {
                if (_cam != null)
                {
                    CrimsonHdrPostProcess hdr = _cam.GetComponent<CrimsonHdrPostProcess>();
                    if (hdr != null) hdr.enabled = false;
                }
            }
            catch
            {
            }

#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            ArmMacStandaloneQuitWatchdog();
#endif
        }

#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        /// <summary>
        /// Garde-fou macOS : laisse Unity fermer normalement (~100-300 ms), puis force une sortie
        /// POSIX propre (_exit(0), sans boite de crash) si Metal/InputSystem/Mono reste bloque.
        /// </summary>
        private static void ArmMacStandaloneQuitWatchdog()
        {
            if (Application.isBatchMode) return;
            if (Interlocked.CompareExchange(ref _macQuitWatchdogArmed, 1, 0) != 0) return;

            try
            {
                Thread watchdog = new Thread(() =>
                {
                    Thread.Sleep(1500);
                    try
                    {
                        PosixExitImmediate(0);
                    }
                    catch
                    {
                        Environment.Exit(0);
                    }
                })
                {
                    IsBackground = true,
                    Name = "CrimsonMacQuitWatchdog"
                };
                watchdog.Start();
            }
            catch
            {
            }
        }
#endif
    }
}
