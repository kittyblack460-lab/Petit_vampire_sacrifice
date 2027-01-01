using System.Collections;
using System.IO;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // Captures de la clarte de progression : barre + record, resume d'Ascension, tutoriel et avis uniques
        private IEnumerator RunProgressClarityCapture(string outDir)
        {
            Directory.CreateDirectory(outDir);
            if (GetCliArgValue("-captureTouch") == "1") _touchMode = true;
            if (!int.TryParse(GetCliArgValue("-captureLang"), out int lang)) lang = 2;
            CrimsonLoc.SetLanguage(lang);
            _language = CrimsonLoc.Language;
            _onSplashScreen = false;
            _onStoryScreen = false;
            _onLandingScreen = false;
            _saveAccum = -99999f;
            _hasSavedThisSession = true;
            _state = new SaveState { soundOn = false, tutorialCompleted = true, roses = 10, lifetimeRoses = 14, semesters = 3, totalRuns = 3, bestRunBlood = 5.2e6 };
            _state.EnsureValid();
            ResetRunKeepMeta();
            if (_audio != null) _audio.SoundEnabled = false;
            _hudIntroT = 1f;

            yield return ClarityShot(outDir, "01_run_restart.png");

            _state.runBlood = 60000.0;
            _state.blood = 900.0;
            _state.moonCharge = 45f;
            DismissActiveContextTip();
            yield return ClarityShot(outDir, "02_ascend_ready.png");

            DismissActiveContextTip();
            SpawnEnemyAt(EnemyKind.Hunter, _playerPos + new Vector2(4.2f, 0f), 60f, true, true);
            yield return ClarityShot(outDir, "03_death_risk.png", true);
            Debug.Log($"[ClarityCapture] avis vus={_state.tutorialContextTipsSeen} (attendu 56) mort={_isDead}");

            ClearEnemies();
            DismissActiveContextTip();
            OpenGrimoireTab(GrimoireTabEternal, 0);
            yield return ClarityShot(outDir, "04_eternel.png");
            OpenAscensionConfirm(false, CrimsonBalance.CalcRunPrestigePoints(_state, false, false), CrimsonBalance.CalcRunPrestigePoints(_state, true, false));
            yield return ClarityShot(outDir, "05_resume_ascension.png");
            _showConfirmModal = false;
            _drawerOpen = false;

            _state.moonTimeLeft = 18f;
            yield return ClarityShot(outDir, "06_lune_de_sang.png");
            _state.moonTimeLeft = 0f;

            // Vraie Ascension : Roses gardees, run a zero, record conserve
            int before = _state.roses;
            PerformAscension(false);
            float limit = Time.realtimeSinceStartup + 20f;
            while (IsAscensionAnimActive() && Time.realtimeSinceStartup < limit) yield return null;
            Debug.Log($"[ClarityCapture] roses {before}->{_state.roses} run={_state.runBlood} record={_state.bestRunBlood} asc={_state.semesters}");
            _drawerOpen = false;
            yield return ClarityShot(outDir, "07_apres_ascension.png");

            _state = new SaveState { soundOn = false, tutorialStep = (int)TutorialStep.AscendAtAltar, runBlood = 700.0, blood = 200.0 };
            _state.EnsureValid();
            yield return ClarityShot(outDir, "08_tuto_ascension.png");
            _state.semesters = 1;
            _state.roses = 2;
            _state.tutorialStep = (int)TutorialStep.BuyRelic;
            yield return ClarityShot(outDir, "09_tuto_relique.png");
            Application.Quit();
        }

        private IEnumerator ClarityShot(string outDir, string name, bool keepEnemies = false)
        {
            for (int f = 0; f < 60; f++)
            {
                // Ennemis retires (ou figes) pour que la capture ne finisse jamais en Game Over
                if (keepEnemies) foreach (EnemyEntity e in _enemies) e.StunTimer = 5f;
                else if (_enemies.Count > 0) ClearEnemies();
                yield return null;
            }
            yield return CaptureScreenshotToFile(Path.Combine(outDir, name));
        }
    }
}
