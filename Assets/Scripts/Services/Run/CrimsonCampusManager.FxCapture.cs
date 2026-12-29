using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Films courts du vrai jeu, boucle normale active : -captureFx DOSSIER -fxCase NOM (outil tools/fx_capture.sh).
    /// 30 images par seconde de jeu, quelle que soit la vitesse du Mac. Aucune sauvegarde n'est ecrite.
    /// </summary>
    public partial class CrimsonCampusManager
    {
        private IEnumerator GetFxCase(string name, string outDir)
        {
            switch (name)
            {
                case "lumieres": return FxCaseLumieres(outDir);
                case "pouvoirs_dash": return FxCasePouvoirsDash(outDir);
                case "pouvoirs_charme": return FxCasePouvoirsCharme(outDir);
                case "pouvoirs_sacrifice": return FxCasePouvoirsSacrifice(outDir);
                case "feux_follets": return FxCaseFeuxFollets(outDir);
                case "nuit": return FxCaseNuit(outDir);
                case "sacrifice": return FxCaseSacrifice(outDir);
                case "etudiantes": return FxCaseEtudiantes(outDir);
                case "ennemis": return FxCaseEnnemis(outDir);
                case "cape": return FxCaseCape(outDir);
                case "biais": return FxCaseBiais(outDir);
                case "tenues": return FxCaseTenues(outDir);
                case "tenues_armoire": return FxCaseTenuesArmoire(outDir);
                case "tenues_scenes": return FxCaseTenuesScenes(outDir);
                case "sol": return FxCaseSol(outDir);
                case "decor": return FxCaseDecor(outDir);
                case "trailer": return FxCaseTrailer(outDir);
                case "demo_campus": return FxCaseDemoCampus(outDir);
                case "demo_action": return FxCaseDemoAction(outDir);
                case "demo_sacrifice": return FxCaseDemoSacrifice(outDir);
                case "verif": return FxCaseVerif(outDir);
                case "fin_roi": return FxEnding(outDir, "roi", VictoryEndingKind.MorganaKingCoronation, 85, 160);
                case "fin_soleil": return FxEnding(outDir, "soleil", VictoryEndingKind.BallroomSolarAscension, 15, 205);
                default: return null;
            }
        }

        private IEnumerator RunFxCapture(string outDir)
        {
            Directory.CreateDirectory(outDir);
            CrimsonLoc.SetLanguage(0);
            _language = CrimsonLoc.Language;
            _onSplashScreen = _onStoryScreen = _onLandingScreen = false;
            _paused = _isDead = _showVictoryOverlay = _showConfirmModal = false;
            _saveAccum = -99999f;
            _hasSavedThisSession = true;
            _state = new SaveState { soundOn = false, tutorialCompleted = true, tutorialStep = TutorialTotalSteps, tutorialContextTipsSeen = ~0, morganaIntroVisitSeen = true, semesters = 3, totalRuns = 4, roses = 10, lifetimeRoses = 14 };
            _state.EnsureValid();
            ResetRunKeepMeta();
            foreach (string id in new[] { "charm_pulse", "bat_dash", "hair", "eyes", "fangs", "cape" })
                if (!_state.upgrades.Contains(id)) _state.upgrades.Add(id);
            _state.morganaTauntStage = _state.morganaPendingTauntStage = 2; // pas de visite surprise pendant un film
            if (_audio != null) _audio.SoundEnabled = false;
            _hudIntroT = 1f;
            UnityEngine.Random.InitState(2026);
            Time.captureFramerate = 30;
            yield return null;

            string name = GetCliArgValue("-fxCase");
            IEnumerator scene = GetFxCase(name, outDir);
            if (scene == null) Debug.LogError("[FxCapture] scene inconnue : " + name);
            else yield return scene;
            File.WriteAllText(Path.Combine(outDir, "done.txt"), name ?? "");
            Application.Quit();
        }

        /// <summary>Place le vampire et vide la carte. night : 0 calme, 2 pluie ; moon : secondes de Lune de Sang.</summary>
        private void FxStage(Vector2 player, int night = 0, float moon = 0f)
        {
            ClearEnemies();
            ClearList(_followers);
            ClearList(_roamingGirls);
            ClearProjectiles();
            ClearRitualsAndParticles();
            _toasts.Clear();
            _currentNightPhase = night;
            _state.runSurvivalTimeSec = night * CrimsonNightPactBalance.GetNightPhaseDurationSec(_state) + 1f; // sinon la nuit est recalculee a l'image suivante
            _state.moonTimeLeft = moon;
            _hudHidden = true;
            _playerPos = FindSafeWalkablePos(player, 0.6f);
            _prevPlayerPosForVel = _playerPos;
            _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
            _cam.transform.position = new Vector3(_playerPos.x, _playerPos.y, -10f);
        }

        private IEnumerator FxWait(int frames, Action<int> each = null)
        {
            for (int f = 0; f < frames; f++) { each?.Invoke(f); yield return null; }
        }

        /// <summary>Filme images : each(f) agit avant chaque image, une image sur step est enregistree (NOM_000.png...).</summary>
        private IEnumerator FxFilm(string outDir, string name, int frames, Action<int> each, int step = 2)
        {
            for (int f = 0; f < frames; f++)
            {
                each?.Invoke(f);
                yield return null;
                if (f % step == 0) yield return CaptureScreenshotToFile(Path.Combine(outDir, $"{name}_{f / step:D3}.png"));
            }
        }
    }
}
