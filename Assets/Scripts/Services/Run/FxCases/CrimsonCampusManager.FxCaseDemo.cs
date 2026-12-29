using System.Collections;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // Plans de demonstration, en mode trailer : tools/fx_capture.sh demo_campus demo_action demo_sacrifice
        private IEnumerator FxCaseDemoCampus(string outDir)
        {
            // Bibliotheque : fenetres au sol, travelling
            TrailerStage(new Vector2(20f, 52.5f), 7, 3);
            yield return TrailerOpen(20);
            TrailerCut(new Vector2(17.5f, 55f));
            TrailerDolly(Vector2.right, 14f);
            yield return FxFilm(outDir, "1_bibliotheque", 120, TrailerNoEnemy);

            // Allee sous la pluie, il marche vers la camera
            yield return FxSolShot(new Vector2(53.4f, 21f), 2, 0f, 1f);
            for (int i = 0; i < 4; i++) FxAddGirl(i * 2, _playerPos + new Vector2(-1.5f + i, 1.4f), true, i * 11 + 4);
            StartTrailerMode();
            _trailerHelpLeft = 0f;
            yield return FxWait(40, f => FxSolCalm());
            TrailerFollow();
            _pointerTarget = _playerPos + new Vector2(0f, -9f);
            yield return FxFilm(outDir, "2_pluie", 110, f => FxSolCalm());

            // Cimetiere : brume qui s'ecarte, corbeaux
            FxDecorStage(new Vector2(16.4f, 26.4f));
            StartTrailerMode();
            _trailerHelpLeft = 0f;
            yield return FxWait(75, f => FxDecorAlone());
            yield return FxDecorFilm(outDir, "3_cimetiere", 130, f => { if (f > 24) FxWalk(new Vector2(8.6f, 26.6f)); });
            StopTrailerMode(false);
        }

        private IEnumerator FxCaseDemoAction(string outDir)
        {
            Vector2 altar = WorldConfig.AltarPos;
            _state.runSurvivalTimeSec = 200f;
            Vector2 paved = FxOpenSpot(altar + new Vector2(17f, 0f));
            yield return FxRings(outDir, "4_ennemis", paved, 0f);
            yield return FxRings(outDir, "5_ennemis_lune", paved, 30f);
            yield return FxEnemyAttack(outDir, "6_varehim", EnemyKind.Varehim, paved, 5.6f, 0, 46);
            _fxFoes.Clear();
            _fxFoePins.Clear();

            // Dash sous le sakura, cape comprise
            FxDecorStage(new Vector2(98.2f, 48.4f));
            yield return FxWait(60, f => FxDecorAlone());
            yield return FxDecorFilm(outDir, "7_dash", 90, f => { if (f == 8) FxDash(new Vector2(-1f, 0.12f)); if (f == 30) FxWalk(_playerPos + new Vector2(-6f, 2f)); });

            // Un loup surgit au milieu des etudiantes
            FxStage(altar + new Vector2(0f, -6f));
            for (int i = 0; i < 6; i++) FxAddGirl(i, _playerPos + new Vector2(6f + i * 1.3f, (i % 3 - 1) * 1.5f), false, i * 7 + 2);
            yield return FxWait(45, f => FxHoldScene());
            SpawnEnemyAt(EnemyKind.Werewolf, _playerPos + new Vector2(17f, 0.2f), 60f, false, true);
            _fxGuest = _enemies[_enemies.Count - 1];
            yield return FxFilm(outDir, "8_peur", 130, f => { FxHoldScene(); FxHoldEnemies(3.4f); });
            _fxGuest = null;
        }

        private IEnumerator FxCaseDemoSacrifice(string outDir)
        {
            foreach (int count in new[] { 5, 20 })
            {
                FxStage(WorldConfig.AltarPos + new Vector2(0f, -2.2f));
                for (int i = 0; i < GameCatalog.GirlTypes.Length; i++) _state.girlCounts[i] = 0;
                _state.moonCharge = 0f;
                for (int i = 0; i < count; i++)
                    FxAddGirl(i % 10, _playerPos + new Vector2((i % 7 - 3) * 1.3f, -1.4f - i / 7 * 1.1f), true, i * 11 + 1);
                if (count == 20)
                {
                    StartTrailerMode();
                    _trailerHelpLeft = 0f;
                }
                yield return FxWait(45, f => { FxHoldScene(); _altarTimer = 0f; });
                // 5 : le temps fort seul. 20 : tout, jusqu'a la Lune de Sang
                yield return FxFilm(outDir, "9_sacrifice" + count, count == 20 ? 420 : 240, f =>
                {
                    FxHoldScene();
                    if (f < 6) _altarTimer = 0f;
                    if (f == 6) SacrificeCrowd(true);
                });
            }
            StopTrailerMode(false);
        }

        /// <summary>Passages que chaque atelier n'a pas pu verifier : mort et Ascension en pleine Lune, duel, autres cartes, effets coupes.</summary>
        private IEnumerator FxCaseVerif(string outDir)
        {
            Vector2 altar = WorldConfig.AltarPos;
            FxStage(altar + new Vector2(2f, -6f), 0, 60f);
            for (int i = 0; i < 6; i++) FxAddGirl(i, _playerPos + new Vector2(i - 2.5f, -1.5f), true, i * 5);
            _hudHidden = false;
            yield return FxFilm(outDir, "v1_avant_mort", 60, f => FxHoldScene(), 10);
            TriggerDeath(EnemyKind.Hunter);
            yield return FxFilm(outDir, "v2_mort", 150, null, 15);
            ResetRunKeepMeta();
            yield return FxFilm(outDir, "v3_apres_mort", 40, f => ClearEnemies(), 10);

            FxStage(altar + new Vector2(0f, -2.2f), 0, 60f);
            _hudHidden = false;
            _state.runBlood = _state.blood = 5e6;
            yield return FxWait(30, f => ClearEnemies());
            PerformAscension(true);
            yield return FxFilm(outDir, "v4_ascension", 400, f => ClearEnemies(), 20);

            _drawerOpen = false; // l'Ascension ouvre le Grimoire, qui arrete presque le temps
            yield return FxWait(5);
            foreach (string id in new[] { "classic", "cloister", "alleys", "ballroom" })
            {
                _state.gameCompletedOnce = true;
                _state.eternalNightAchieved = true;
                if (GetActiveMap().Id != id) SwitchMapVariant(id, false);
                foreach (float moon in new[] { 0f, 40f })
                {
                    FxStage(GetActiveMap().AltarPos + new Vector2(0f, -5f), 2, moon);
                    yield return FxWait(40, f => ClearEnemies());
                    SpawnEnemyAt(EnemyKind.Hunter, _playerPos + new Vector2(6f, 1f), 60f, false, true);
                    yield return FxFilm(outDir, "v5_" + id + (moon > 0f ? "_lune" : "_pluie"), 30, f => { if (_enemies.Count > 0) _enemies[0].StunTimer = 5f; }, 15);
                }
                Debug.Log("[FxVerif] carte demandee " + id + ", active " + GetActiveMap().Id);
            }
            SwitchMapVariant("classic", false);

            foreach (int level in new[] { CrimsonVfxSettings.LevelOff, CrimsonVfxSettings.LevelLow })
            {
                CrimsonVfxSettings.SetVfxLevel(level, false);
                yield return FxSacrifice(outDir, "v6_effets" + level, 5, 0f);
            }
            CrimsonVfxSettings.SetVfxLevel(CrimsonVfxSettings.LevelNormal, false);

            // Duel de Morgana : meme image qu'avant
            _hudHidden = false;
            PrepareMorganaCapture("classic");
            _morganaCaptureImmune = true;
            TryStartMorganaFinalDuel();
            yield return FxWait(5);
            SkipMorganaIntroForCapture();
            yield return FxFilm(outDir, "v7_duel", 300, null, 20);
        }
    }
}
