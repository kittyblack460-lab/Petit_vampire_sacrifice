using System.Collections;
using System.IO;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // Captures des 4 designs en jeu, puis de l'onglet Design (option -captureDesigns <dossier>)
        private IEnumerator RunCharacterDesignCapture(string outDir)
        {
            Directory.CreateDirectory(outDir);
            CrimsonLoc.SetLanguage(0);
            _language = CrimsonLoc.Language;
            _onSplashScreen = false;
            _onStoryScreen = false;
            _onLandingScreen = false;
            _saveAccum = -99999f;
            _hasSavedThisSession = true;
            _state = new SaveState { soundOn = false, tutorialCompleted = true, tutorialContextTipsSeen = ~0, blood = 900.0 };
            _state.EnsureValid();
            ResetRunKeepMeta();
            _state.upgrades.AddRange(new[] { "hair", "eyes", "fangs", "cape" });
            if (_audio != null) _audio.SoundEnabled = false;
            _hudIntroT = 1f;
            Vector2 center = WorldConfig.AltarPos + new Vector2(0f, -5.4f);

            VampireLookArt.Set(0, false);
            CharacterContour.Set(0, 0, false);
            int[] modes = { 0, 1, 2, 3, 0 }; // retour a l'original pour verifier que tout se remet en place
            for (int shot = 0; shot < modes.Length; shot++)
            {
                CharacterDesignArt.SetMode(modes[shot], false);
                ClearEnemies();
                ClearList(_roamingGirls);
                ClearList(_followers);
                _playerPos = center;
                _playerDir = shot % 2 == 0 ? 3 : 2;
                for (int i = 0; i < 10; i++)
                    _roamingGirls.Add(CreateGirlEntity(GameCatalog.GirlTypes[i], center + new Vector2(-9f + i * 2f, -3.6f), false));
                for (int i = 0; i < 4; i++)
                    _followers.Add(CreateGirlEntity(GameCatalog.GirlTypes[i * 2], center + new Vector2(-2f - i, -0.6f), true));
                _state.runBlood = shot == 3 ? 60000.0 : 0.0; // dernier design : Ascension prete
                SpawnEnemyAt(EnemyKind.Werewolf, center + new Vector2(6.2f, 0.4f), 60f, true, true);
                SpawnEnemyAt(EnemyKind.WerewolfAlpha, center + new Vector2(8.8f, 0.4f), 60f, true, true);
                SpawnEnemyAt(EnemyKind.Exorcist, center + new Vector2(-7f, 1.2f), 60f, true, true);
                SpawnEnemyAt(EnemyKind.Hunter, center + new Vector2(-9f, 1.2f), 60f, true, true);
                for (int f = 0; f < 45; f++)
                {
                    foreach (EnemyEntity e in _enemies) e.StunTimer = 5f;
                    _altarTimer = 0f; // pas de sacrifice pendant la capture
                    DismissActiveContextTip();
                    yield return null;
                }
                yield return CaptureScreenshotToFile(Path.Combine(outDir, $"0{shot + 1}_jeu_design_{modes[shot]}.png"));

                // Demi-tour des loups et marche des ennemis : quelques images sans etourdissement
                foreach (EnemyEntity e in _enemies) e.StunTimer = 0f;
                _hunterHeat = 0f;
                for (int f = 0; f < 14; f++)
                {
                    foreach (EnemyEntity e in _enemies) e.TelegraphTimer = 0f;
                    yield return null;
                }
                yield return CaptureScreenshotToFile(Path.Combine(outDir, $"0{shot + 1}_marche_design_{modes[shot]}.png"));
            }

            ClearEnemies();
            CharacterDesignArt.SetMode(2, false);
            for (int mode = 1; mode < CharacterDesignArt.ModeCount; mode++)
            {
                CharacterDesignArt.SetMode(mode, false);
                ResetRunKeepMeta();
                _state.blood = _state.runBlood = CrimsonBalance.BloodGoalTarget;
                _state.morganaIntroVisitSeen = true;
                _state.morganaTauntStage = 2;
                _state.morganaPendingTauntStage = 2;
                _state.morganaFinalDuelPending = true;
                _playerPos = WorldConfig.AltarPos + new Vector2(-2.2f, 3.4f);
                TryStartMorganaFinalDuel();
                _morganaMode = MorganaMode.DuelActive;
                _morganaModeElapsed = 0f;
                yield return WaitUnscaledFrames(50);
                yield return CaptureScreenshotToFile(Path.Combine(outDir, $"05_morgana_design_{mode}.png"));
            }
            ResetRunKeepMeta();
            CharacterDesignArt.SetMode(2, false);
            SetPaused(true);
            OpenPauseOptionsPage();
            SelectPauseOptionsTab(PauseTabDesign);
            yield return WaitUnscaledFrames(20);
            yield return CaptureScreenshotToFile(Path.Combine(outDir, "06_menu_design.png"));
            Debug.Log($"[DesignCapture] termine mode={CharacterDesignArt.Mode} mort={_isDead}");
            Application.Quit();
        }

        // Captures des 10 contours, du contour reactif, des 7 papiers et du menu (option -captureContours <dossier>)
        private IEnumerator RunCharacterContourCapture(string outDir)
        {
            Directory.CreateDirectory(outDir);
            CrimsonLoc.SetLanguage(0);
            _language = CrimsonLoc.Language;
            _onSplashScreen = false;
            _onStoryScreen = false;
            _onLandingScreen = false;
            _saveAccum = -99999f;
            _hasSavedThisSession = true;
            _state = new SaveState { soundOn = false, tutorialCompleted = true, tutorialContextTipsSeen = ~0, blood = 900.0 };
            _state.EnsureValid();
            ResetRunKeepMeta();
            _state.upgrades.AddRange(new[] { "hair", "eyes", "fangs", "cape" });
            if (_audio != null) _audio.SoundEnabled = false;
            _hudIntroT = 1f;
            Vector2 center = WorldConfig.AltarPos + new Vector2(0f, -5.4f);

            // design, contour, papier : le dernier cas revient a l'original pour verifier que tout se remet en place
            int[,] shots =
            {
                { 2, 1, 0 }, { 2, 2, 0 }, { 2, 3, 0 }, { 2, 4, 0 }, { 2, 5, 0 }, { 2, 6, 0 }, { 2, 7, 0 }, { 2, 8, 0 }, { 2, 9, 0 }, { 2, 10, 0 },
                { 2, 3, 0 }, { 2, 0, 1 }, { 2, 0, 2 }, { 2, 0, 3 }, { 2, 0, 4 }, { 2, 0, 5 }, { 2, 0, 6 }, { 2, 0, 7 }, { 0, 7, 4 }, { 0, 0, 0 }
            };
            float worst = 0f;
            int raw = 0, rawStart = 0;
            for (int shot = 0; shot < shots.GetLength(0); shot++)
            {
                bool seducing = shot == 10;
                CharacterDesignArt.SetMode(shots[shot, 0], false);
                VampireLookArt.Set(shots[shot, 0] == 2 ? 3 : 0, false);
                CharacterContour.Set(shots[shot, 1], shots[shot, 2], false);
                ClearEnemies();
                ClearList(_roamingGirls);
                ClearList(_followers);
                _playerPos = center;
                _playerDir = 3;
                for (int i = 0; i < 4; i++)
                    _followers.Add(CreateGirlEntity(GameCatalog.GirlTypes[i * 2], center, true));
                SpawnEnemyAt(EnemyKind.Werewolf, center + new Vector2(5.2f, 0.4f), 60f, true, true);
                SpawnEnemyAt(EnemyKind.Exorcist, center + new Vector2(-6f, 1.2f), 60f, true, true);
                SpawnEnemyAt(EnemyKind.Hunter, center + new Vector2(7f, -1.4f), 60f, true, true);
                for (int f = 0; f < 40; f++)
                {
                    foreach (EnemyEntity e in _enemies) e.StunTimer = 5f;
                    if (seducing) _pulseWaveAlpha = 0.6f;
                    for (int i = 0; i < _followers.Count; i++) // rangees a gauche et a droite, vampire bien visible
                    {
                        _followers[i].Pos = center + new Vector2(i < 2 ? -4.4f + i * 2f : -1.6f + i * 2f, -0.4f);
                        _followers[i].Go.transform.position = _followers[i].Pos;
                    }
                    _altarTimer = 0f;
                    DismissActiveContextTip();
                    yield return null;
                    if (f > 1) worst = Mathf.Max(worst, Time.unscaledDeltaTime);
                    if (f == 10) rawStart = _contourRawCount;
                }
                raw += _contourRawCount - rawStart; // apres les 10 premieres images de chaque reglage
                string name = $"{shot + 1:00}_design{shots[shot, 0]}_contour{shots[shot, 1]}_papier{shots[shot, 2]}{(seducing ? "_seduction" : "")}.png";
                yield return CaptureScreenshotToFile(Path.Combine(outDir, name));
            }

            CharacterDesignArt.SetMode(3, false);
            SetPaused(true);
            OpenPauseOptionsPage();
            SelectPauseOptionsTab(PauseTabDesign);
            for (int i = 0; i < 3; i++)
            {
                CharacterContour.Set(i == 0 ? 0 : (i == 1 ? 6 : 5), i == 2 ? 4 : 0, false);
                MovePauseDesignFocus(1);
                yield return WaitUnscaledFrames(45);
                yield return CaptureScreenshotToFile(Path.Combine(outDir, $"20_menu_{i + 1}.png"));
            }
            Debug.Log($"[ContourCapture] termine contour={CharacterContour.Style} papier={CharacterContour.Paper} imageLaPlusLente={worst * 1000f:0}ms sansEffet={raw} gardees={_contourHeldCount} mort={_isDead}");
            Application.Quit();
        }

        // Captures des 7 vampires a l'arret, en course et en seduction, puis du menu (option -captureVampires <dossier>)
        private IEnumerator RunVampireLookCapture(string outDir)
        {
            Directory.CreateDirectory(outDir);
            CrimsonLoc.SetLanguage(0);
            _language = CrimsonLoc.Language;
            _onSplashScreen = false;
            _onStoryScreen = false;
            _onLandingScreen = false;
            _saveAccum = -99999f;
            _hasSavedThisSession = true;
            _state = new SaveState { soundOn = false, tutorialCompleted = true, tutorialContextTipsSeen = ~0, blood = 900.0 };
            _state.EnsureValid();
            ResetRunKeepMeta();
            if (_audio != null) _audio.SoundEnabled = false;
            _hudIntroT = 1f;
            Vector2 center = WorldConfig.AltarPos + new Vector2(0f, -5.4f);
            // Reglages d'une toute premiere partie, avant tout changement
            Debug.Log($"[VampireCapture] parDefaut design={CharacterDesignArt.Mode} vampire={VampireLookArt.Look} contour={CharacterContour.Style} papier={CharacterContour.Paper}");
            _playerPos = center;
            for (int i = 0; i < 4; i++) _followers.Add(CreateGirlEntity(GameCatalog.GirlTypes[i * 2], center + new Vector2(-2f - i, -0.6f), true));
            for (int f = 0; f < 45; f++) { _altarTimer = 0f; DismissActiveContextTip(); yield return null; }
            yield return CaptureScreenshotToFile(Path.Combine(outDir, "00_par_defaut.png"));

            CharacterDesignArt.SetMode(2, false);
            CharacterContour.Set(0, 0, false);

            for (int shot = 0; shot <= VampireLookArt.LookCount + 1; shot++)
            {
                int look = shot % VampireLookArt.LookCount; // 8 = retour au design, 9 = variation 1 avec contour et papier
                VampireLookArt.Set(look, false);
                CharacterContour.Set(shot == 9 ? 9 : 0, shot == 9 ? 1 : 0, false);
                for (int pose = 0; pose < 3; pose++)
                {
                    ClearEnemies();
                    ClearList(_roamingGirls);
                    ClearList(_followers);
                    _playerPos = center;
                    _playerDir = 3;
                    _followers.Add(CreateGirlEntity(GameCatalog.GirlTypes[0], center, true));
                    for (int f = 0; f < 30; f++)
                    {
                        _followers[0].Pos = center + new Vector2(-2.2f, 0f);
                        _followers[0].Go.transform.position = _followers[0].Pos;
                        _pulseWaveAlpha = pose == 2 ? 0.6f : 0f;
                        _altarTimer = 0f;
                        DismissActiveContextTip();
                        yield return null;
                    }
                    if (pose == 1)
                    {
                        _playerWalkTimer = 0f;
                        _playerMoving = true;
                        _playerDir = 2; // course vers la gauche
                        TryApplyPlayerDesign(false);
                    }
                    yield return CaptureScreenshotToFile(Path.Combine(outDir, $"{shot:00}_vampire{look}_pose{pose}.png"));
                }
            }

            CharacterContour.Set(0, 0, false);
            SetPaused(true);
            OpenPauseOptionsPage();
            SelectPauseOptionsTab(PauseTabDesign);
            int focusStart = _pauseFocusIdx;
            for (int i = 0; i < DesignTabRowCount; i++) MovePauseDesignFocus(1);
            bool loops = _pauseFocusIdx == focusStart;
            MovePauseDesignFocus(1);
            for (int i = 0; i < 3; i++)
            {
                VampireLookArt.Set(i == 0 ? 0 : (i == 1 ? 3 : 7), false);
                yield return WaitUnscaledFrames(30);
                yield return CaptureScreenshotToFile(Path.Combine(outDir, $"20_menu_{i + 1}.png"));
            }
            VampireLookArt.Set(7, false);
            VampireLookArt.Set(VampireLookArt.Look + 1, false);
            Debug.Log($"[VampireCapture] termine boucleMenu={loops} apresDernier={VampireLookArt.Look} mort={_isDead}");
            Application.Quit();
        }
    }
}
