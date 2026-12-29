using System.Collections;
using System.IO;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // Capture de controle (-captureMorganaIce <dossier>) : gel, bulle, bouton, sursis de 2 s, puis vraie visite apres Ascension
        private IEnumerator RunMorganaIceCapture(string outDir)
        {
            Directory.CreateDirectory(outDir);
            if (!int.TryParse(GetCliArgValue("-captureLang"), out int lang)) lang = 2;
            CrimsonLoc.SetLanguage(lang);
            _language = CrimsonLoc.Language;
            _onSplashScreen = false;
            _onStoryScreen = false;
            _onLandingScreen = false;
            _saveAccum = -99999f;
            _hasSavedThisSession = true;
            _state = new SaveState { soundOn = false, tutorialCompleted = true, morganaIntroVisitSeen = true, roses = 10, lifetimeRoses = 14, semesters = 3, totalRuns = 3, bestRunBlood = 5.2e6, tutorialContextTipsSeen = 0xFFFF };
            _state.EnsureValid();
            ResetRunKeepMeta();
            if (_audio != null) _audio.SoundEnabled = false;
            _hudIntroT = 1f;
            Time.captureFramerate = 30;

            foreach (string id in new[] { "hair", "eyes", "fangs", "cape" }) _state.upgrades.Add(id);
            for (int i = 0; i < 4; i++) _state.girlCounts[i] = 1;
            _playerPos = WorldConfig.AltarPos + new Vector2(0f, -9.5f);
            for (int f = 0; f < 45; f++) { ClearEnemies(); yield return null; }

            SpawnEnemyAt(EnemyKind.Werewolf, _playerPos + new Vector2(-6.2f, 0.4f), 60f, true, true);
            SpawnEnemyAt(EnemyKind.Hunter, _playerPos + new Vector2(6.4f, 0.8f), 60f, true, true);
            yield return null;

            StartMorganaCampusVisit(1);
            Vector2 playerAt = _playerPos;
            Vector2 wolfAt = _enemies.Count > 0 ? _enemies[0].Pos : Vector2.zero;
            float runTimeAt = _state.runSurvivalTimeSec;
            float thawAt = -1f;
            float enemyMovedAt = -1f;
            bool holdOk = true;
            for (int f = 0; f < 270 && !_isDead; f++)
            {
                if (f == 110) _morganaVisitLeaveElapsed = 0f;
                yield return null;
                bool hold = IsMorganaIceHoldActive();
                if (hold && ((_playerPos - playerAt).sqrMagnitude > 1e-6f || _state.runSurvivalTimeSec != runTimeAt)) holdOk = false;
                if (!hold && thawAt < 0f) thawAt = f / 30f;
                if (enemyMovedAt < 0f && _enemies.Count > 0 && (_enemies[0].Pos - wolfAt).sqrMagnitude > 1e-4f) enemyMovedAt = f / 30f;
                if (f % 2 == 0) yield return CaptureScreenshotToFile(Path.Combine(outDir, $"ice_{f / 2:D3}.png"));
            }
            Debug.Log($"[MorganaIce] figeOk={holdOk} degelJoueuse={thawAt:F2} ennemiBouge={enemyMovedAt:F2} mort={_isDead} glaceRestante={_morganaIce.Count}");

            // Regles des visites, par le vrai declenchement (Sang de la run)
            yield return RunMorganaVisitRulesCheck(outDir);
            Application.Quit();
        }

        private int _capVisitStage;

        // Attend une visite au plus maxFrames ; note le palier vu (-1 = aucune)
        private IEnumerator WaitMorganaVisitForCapture(int maxFrames, bool keepEnemies)
        {
            _capVisitStage = -1;
            for (int f = 0; f < maxFrames; f++)
            {
                _drawerOpen = false;
                if (!keepEnemies) ClearEnemies();
                yield return null;
                if (!IsMorganaIceHoldActive()) continue;
                _capVisitStage = _morganaActiveTauntStage;
                yield break;
            }
        }

        private IEnumerator EndMorganaVisitForCapture()
        {
            _morganaVisitLeaveElapsed = 0f;
            for (int f = 0; f < 90; f++) { if (!IsMorganaIceHoldActive()) ClearEnemies(); yield return null; }
        }

        private void SetupMorganaVisitCase(double runBlood, double record)
        {
            _isDead = false;
            _state.morganaTauntStage = 0;
            _state.morganaPendingTauntStage = 0;
            ResetRunKeepMeta();
            ClearEnemies();
            _state.bestRunBlood = record;
            _state.runBlood = runBlood;
            _playerPos = WorldConfig.AltarPos + new Vector2(0f, -9.5f);
        }

        private void LogMorganaCase(string label, int expected)
        {
            Debug.Log($"[MorganaIce] {(_capVisitStage == expected && !_isDead ? "OK" : "ECHEC")} {label} : attendu={expected} vu={_capVisitStage}");
        }

        private IEnumerator RunMorganaVisitRulesCheck(string outDir)
        {
            SetupMorganaVisitCase(5e7, 0.0); // ~51 %
            yield return WaitMorganaVisitForCapture(150, false);
            LogMorganaCase("50% sans Ascension : rien", -1);
            PerformAscension(false);
            yield return WaitMorganaVisitForCapture(900, false);
            LogMorganaCase("50% puis Ascension : visite calme", 1);
            for (int f = 0; f < 75; f++) yield return null;
            yield return CaptureScreenshotToFile(Path.Combine(outDir, "rule_calm.png"));
            yield return EndMorganaVisitForCapture();
            _state.runBlood = 8e9; // ~66 % : la visite du milieu est deja vue
            yield return WaitMorganaVisitForCapture(150, false);
            LogMorganaCase("65% apres visite calme : rien", -1);

            SetupMorganaVisitCase(8e9, 0.0);
            _slowMoTimeLeft = 3f;
            yield return WaitMorganaVisitForCapture(60, false);
            LogMorganaCase("65% pendant un super-pouvoir : attend", -1);
            _slowMoTimeLeft = 0f;
            yield return WaitMorganaVisitForCapture(150, false);
            LogMorganaCase("65% sans Ascension : elle vient", 1);
            for (int f = 0; f < 75; f++) yield return null;
            int captureLang = CrimsonLoc.Language;
            for (int l = 0; l < 6; l++)
            {
                CrimsonLoc.SetLanguage(l);
                _morganaDialogueText = GetMorganaVisitQuote(1, true);
                yield return null;
                yield return CaptureScreenshotToFile(Path.Combine(outDir, $"rule_65_lang{l}.png"));
            }
            CrimsonLoc.SetLanguage(captureLang);
            yield return EndMorganaVisitForCapture();

            _state.runBlood = 1.5e12; // ~83 %
            yield return WaitMorganaVisitForCapture(150, false);
            LogMorganaCase("80% juste apres une visite : attend", -1);
            _morganaAmbushGapLeft = 0f;
            SpawnEnemyAt(EnemyKind.Werewolf, _playerPos + new Vector2(-9.5f, 0.4f), 60f, true, true);
            SpawnEnemyAt(EnemyKind.Hunter, _playerPos + new Vector2(9.5f, 0.8f), 60f, true, true);
            _hunterHeat = 40f;
            yield return WaitMorganaVisitForCapture(150, true);
            LogMorganaCase("80% : embuscade", 2);
            Debug.Log($"[MorganaIce] embuscade : ennemis={_enemies.Count} suiveuses={_followers.Count} traque={_hunterHeat:F0}");
            for (int f = 0; f < 75; f++) yield return null;
            yield return CaptureScreenshotToFile(Path.Combine(outDir, "rule_80.png"));
            yield return EndMorganaVisitForCapture();
            _morganaAmbushGapLeft = 0f;
            yield return WaitMorganaVisitForCapture(150, false);
            LogMorganaCase("80% : une seule fois", -1);

            SetupMorganaVisitCase(60000.0, 2e12); // nouvelle vie, gros record
            PerformAscension(false);
            yield return WaitMorganaVisitForCapture(600, false);
            LogMorganaCase("record eleve apres une mort : rien", -1);
        }
    }
}
