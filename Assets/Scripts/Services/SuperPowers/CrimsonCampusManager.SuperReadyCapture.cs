using System.Collections;
using System.IO;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // Sequence PNG (HUD compris) de l'avis "Super Pouvoir pret" : -captureSuperReady <dossier>
        private bool TryStartSuperReadyCapture()
        {
            string dir = GetCliArgValue("-captureSuperReady");
            if (string.IsNullOrEmpty(dir)) return false;
            _menuCaptureActive = true;
            Application.runInBackground = true;
            StartCoroutine(RunSuperReadyCapture(dir));
            return true;
        }

        private IEnumerator RunSuperReadyCapture(string outDir)
        {
            Directory.CreateDirectory(outDir);
            CrimsonLoc.SetLanguage(2);
            _language = CrimsonLoc.Language;
            _onSplashScreen = false;
            _onStoryScreen = false;
            _onLandingScreen = false;
            _hasSavedThisSession = true;
            ResetRunKeepMeta();
            _state = new SaveState { soundOn = false, tutorialCompleted = true, tutorialStep = TutorialTotalSteps, semesters = 1, totalRuns = 2, blood = 420.0, runBlood = 1400.0 };
            string[] ids = { "charm_pulse", "bat_dash", "super_invis", "super_slowmo", "super_freeze" };
            foreach (string id in ids) _state.upgrades.Add(id);
            _state.equippedSuperPowerId = "super_freeze";
            _state.EnsureValid();
            if (_audio != null) _audio.SoundEnabled = false;
            _hudIntroT = 1f;
            _playerPos = WorldConfig.AltarPos + new Vector2(0f, -6.5f);
            yield return WaitUnscaledFrames(40);

            // Recharge raccourcie pour la demo (90 s en jeu)
            _superPowerCooldownLeft = 3f;
            const int totalFrames = 126;
            const float interval = 1f / 12f;
            float start = Time.realtimeSinceStartup;
            int step = 0;
            for (int f = 0; f < totalFrames; f++)
            {
                ClearEnemies();
                _hunterHeat = 0f;
                _toasts.Clear();
                DismissActiveContextTip();
                float elapsed = Time.realtimeSinceStartup - start;
                // Pret a 3 s, deux changements de pouvoir, activation, puis fin anticipee pour montrer la recharge
                if (step == 0 && elapsed >= 4.6f) { step++; CycleEquippedSuperPower(-1); }
                else if (step == 1 && elapsed >= 5.8f) { step++; CycleEquippedSuperPower(-1); }
                else if (step == 2 && elapsed >= 7.0f) { step++; TriggerEquippedSuperPower(); }
                else if (step == 3 && elapsed >= 8.4f) { step++; _invisTimeLeft = 0.05f; }
                yield return CaptureScreenshotToFile(Path.Combine(outDir, $"frame_{f:D3}.png"));
                Debug.Log($"[SuperReady] f={f} t={elapsed:0.00} cd={_superPowerCooldownLeft:0.00} flash={_superReadyFlash:0.00} actif={_invisTimeLeft:0.00} equipe={GetEquippedSuperPowerId()} taille={GetSuperTileSize(GetEquippedSuperPowerId()):0}");
                while (Time.realtimeSinceStartup < start + (f + 1) * interval) yield return null;
            }
            Application.Quit();
        }
    }
}
