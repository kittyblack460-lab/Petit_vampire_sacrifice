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
    }
}
