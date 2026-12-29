using System.Collections;
using System.IO;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // Scenes filmees par : tools/fx_capture.sh trailer
        private IEnumerator FxCaseTrailer(string outDir)
        {
            Vector2 altar = GetActiveMap().AltarPos;
            _trailerOutDir = outDir;

            // 1. Interface normale, puis le mode : l'aide s'affiche 3 secondes et tout disparait
            TrailerStage(altar + new Vector2(-2f, -6.5f), 6, 2);
            _hudHidden = false;
            SpawnEnemyAt(EnemyKind.Hunter, altar + new Vector2(8f, -3f), 60f, false, true);
            yield return FxWait(50, TrailerFreezeEnemies);
            yield return FxFilm(outDir, "a_activation", 150, f => { TrailerFreezeEnemies(f); if (f == 24) StartTrailerMode(); }, 2);
            TrailerCheck("mode actif, interface cachee", IsTrailerView());
            TrailerCheck("anneau de ronces cache", _auraSr.forceRenderingOff);
            TrailerCheck("zone de danger gardee", _enemies.Count > 0 && !_enemies[0].AlertRingSr.forceRenderingOff);

            // 2. Retour a la normale, sur la meme scene
            TrailerOrbit(altar);
            yield return FxWait(150, TrailerFreezeEnemies);
            yield return FxFilm(outDir, "b_retour", 60, f => { TrailerFreezeEnemies(f); if (f == 14) StopTrailerMode(true); }, 2);
            TrailerCheck("anneau de ronces revenu", !_auraSr.forceRenderingOff && !_trailerOn);

            // 3. Suivi doux, terrasse du cafe et verger
            TrailerStage(new Vector2(78f, 47f), 8, 4);
            yield return TrailerOpen(20);
            TrailerFollow();
            _pointerTarget = new Vector2(93f, 46.5f);
            yield return FxFilm(outDir, "c_suivi", 114, f => { TrailerNoEnemy(f); if (f == 62) _pointerTarget = new Vector2(88f, 41f); }, 2);

            // 4. Travelling devant la bibliotheque
            TrailerStage(new Vector2(20f, 52.5f), 9, 0);
            yield return TrailerOpen(10);
            TrailerCut(new Vector2(17.5f, 55f));
            TrailerDolly(Vector2.right, 14f);
            yield return FxFilm(outDir, "d_travelling", 120, TrailerNoEnemy, 2);

            // 5. Zoom avant, vieux cimetiere
            TrailerStage(new Vector2(12.5f, 26.5f), 3, 2);
            yield return TrailerOpen(10);
            TrailerCut(_playerPos);
            TrailerPushIn(TrailerCloseSize, 4.4f);
            yield return FxFilm(outDir, "e_zoom", 144, TrailerNoEnemy, 2);

            // 6. Recul, au milieu du campus
            TrailerStage(altar + new Vector2(1f, -5.5f), 12, 5);
            yield return TrailerOpen(10);
            TrailerCut(_playerPos, TrailerCloseSize + 1f);
            TrailerPullBack(TrailerWideSize, 5f);
            yield return FxFilm(outDir, "f_recul", 165, TrailerNoEnemy, 2);

            // 7. Derive autour de l'autel
            TrailerStage(altar + new Vector2(-2f, -6.5f), 5, 5);
            yield return TrailerOpen(10);
            TrailerCut(altar + new Vector2(4.4f, 0f), 8.4f);
            TrailerOrbit(altar, 4.4f, 14f);
            yield return FxFilm(outDir, "g_autel", 135, TrailerNoEnemy, 2);

            // 8. Coin de la carte : la camera s'arrete au bord
            TrailerStage(new Vector2(83.5f, 21f), 3, 0);
            yield return TrailerOpen(60);
            _pointerTarget = new Vector2(100f, 4f);
            yield return FxFilm(outDir, "h_coin", 120, TrailerNoEnemy, 2);

            // 9. Vampire dans un coin. Puis zones de danger cachees, et carte d'origine
            TrailerStage(new Vector2(96f, 5.5f), 0, 0);
            yield return TrailerOpen(30);
            yield return CaptureScreenshotToFile(Path.Combine(outDir, "image_coin.png"));
            TrailerStage(altar + new Vector2(-2f, -8f), 3, 2);
            SpawnEnemyAt(EnemyKind.Hunter, altar + new Vector2(4f, -8f), 60f, false, true);
            StartTrailerMode();
            _trailerHelpLeft = 0f;
            _trailerHideDangers = true;
            yield return FxWait(60, TrailerFreezeEnemies);
            yield return CaptureScreenshotToFile(Path.Combine(outDir, "image_sans_danger.png"));

            yield return TrailerChecks();
            yield return TrailerPauseShots(outDir);
        }

        private string _trailerOutDir;

        private void TrailerStage(Vector2 player, int girls, int followers)
        {
            StopTrailerMode(false);
            FxStage(player);
            _pointerTarget = null;
            for (int i = 0; i < girls; i++)
            {
                float a = i * 2.4f;
                Vector2 p = FindSafeWalkablePos(player + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.7f) * (5f + i * 0.9f), 0.6f);
                _roamingGirls.Add(CreateGirlEntity(GameCatalog.GirlTypes[i % 4], p, false));
            }
            for (int i = 0; i < followers; i++)
                _followers.Add(CreateGirlEntity(GameCatalog.GirlTypes[i % 4], player + new Vector2(-1.5f + i, -1.4f), true));
        }

        // Le mode deja en place, aide terminee : ce que l'utilisateur filmera
        private IEnumerator TrailerOpen(int frames)
        {
            StartTrailerMode();
            _trailerHelpLeft = 0f;
            yield return FxWait(frames + 34, TrailerNoEnemy);
        }

        private void TrailerNoEnemy(int f) { if (_enemies.Count > 0) ClearEnemies(); }

        private void TrailerFreezeEnemies(int f)
        {
            for (int i = _enemies.Count - 1; i >= 0; i--) _enemies[i].StunTimer = 5f;
        }

        private static void TrailerCheck(string what, bool ok) => Debug.Log("[TrailerCheck] " + (ok ? "OK " : "ECHEC ") + what);

        private IEnumerator TrailerChecks()
        {
            // Ralenti : tout le jeu a la moitie de sa vitesse, camera a vitesse normale
            TrailerStage(new Vector2(40f, 37.5f), 0, 0);
            yield return TrailerOpen(1);
            _pointerTarget = new Vector2(62f, 37.5f);
            yield return FxWait(10, TrailerNoEnemy);
            float x0 = _playerPos.x;
            yield return FxWait(20, TrailerNoEnemy);
            float normal = _playerPos.x - x0;
            _trailerSlow = true;
            for (int f = 0; f < 200 && _trailerTimeScale > 0.501f; f++) yield return null;
            x0 = _playerPos.x;
            yield return FxWait(20, TrailerNoEnemy);
            float ratio = (_playerPos.x - x0) / Mathf.Max(0.01f, normal);
            TrailerCheck($"ralenti : vampire a {ratio:0.00} de sa vitesse, echelle {Time.timeScale:0.00}", ratio > 0.4f && ratio < 0.6f);

            SetPaused(true);
            yield return FxWait(3);
            TrailerCheck("pause : interface revenue, temps du menu", !IsTrailerView() && !_auraSr.forceRenderingOff && Time.timeScale < 0.03f);
            SetPaused(false);
            yield return FxWait(3, TrailerNoEnemy);
            TrailerCheck("fin de pause : mode repris", IsTrailerView() && _auraSr.forceRenderingOff);
            OpenGrimoireTab(GrimoireTabShop, 0);
            yield return FxWait(3);
            TrailerCheck("Grimoire : interface revenue", !IsTrailerView());
            CloseDrawerAndMerchant();
            float worst = 0f;
            for (int shot = 0; shot < 10; shot++)
            {
                if (_drawerAnimT <= 0.005f) TrailerNextShot();
                Vector3 prev = _cam.transform.position;
                float prevSize = _cam.orthographicSize;
                for (int f = 0; f < 50; f++)
                {
                    TrailerNoEnemy(f);
                    yield return null;
                    float step = (_cam.transform.position - prev).magnitude;
                    if (step > 0.4f) Debug.Log($"[TrailerCheck] pas {step:0.00} plan {_trailerShot} image {f} vue {IsTrailerView()} choc {_shakeTimer:0.00} vitesse {_trailerVel.magnitude:0.0} vampire {_playerPos}");
                    if (f > 1 && IsTrailerView()) worst = Mathf.Max(worst, (_cam.transform.position - prev).magnitude);
                    prev = _cam.transform.position;
                    float h = _cam.orthographicSize, w = h * _cam.aspect;
                    if (prev.x < w - 0.05f || prev.y < h - 0.05f || prev.x > WorldConfig.WorldW - w + 0.05f || prev.y > WorldConfig.WorldH - h + 0.05f)
                        TrailerCheck($"camera hors de la carte {prev} taille {h}", false);
                }
                TrailerCheck($"plan {_trailerShot} taille {prevSize:0.0} -> {_cam.orthographicSize:0.0}", true);
            }
            TrailerCheck($"aucun saut : {worst:0.00} unite par image au plus", worst < 0.4f);

            ResetRunKeepMeta();
            yield return FxWait(2);
            TrailerCheck("nouvelle partie : mode coupe", !_trailerOn && Time.timeScale > 0.99f && !_auraSr.forceRenderingOff && _trailerHidden.Count == 0);
            StartTrailerMode();
            yield return FxWait(5, TrailerNoEnemy);
            _state.gameCompletedOnce = true;
            foreach (string map in new[] { "ballroom", "cloister" })
            {
                SwitchMapVariant(map, false);
                TrailerPullBack(TrailerWideSize, 2f);
                yield return FxWait(110, TrailerNoEnemy);
                TrailerCheck($"carte {GetActiveMap().Id} : mode garde", _trailerOn && GetActiveMap().Id == map);
                yield return CaptureScreenshotToFile(Path.Combine(_trailerOutDir, $"image_carte_{map}.png"));
            }
            SwitchMapVariant("classic", false);
            yield return FxWait(5, TrailerNoEnemy);
            TriggerDeath(EnemyKind.Hunter);
            yield return FxWait(5);
            TrailerCheck("mort : mode coupe, ecran de mort visible", _isDead && !_trailerOn && !IsTrailerView());
            ResetRunKeepMeta();
            _state.tutorialCompleted = false;
            StartTrailerMode();
            TrailerCheck("tutoriel : mode refuse", !_trailerOn);
            _state.tutorialCompleted = true;
        }

        private IEnumerator TrailerPauseShots(string outDir)
        {
            TrailerStage(GetActiveMap().AltarPos + new Vector2(0f, -7f), 4, 2);
            _hudHidden = false;
            foreach (int lang in new[] { 0, 3 })
            {
                CrimsonLoc.SetLanguage(lang);
                _language = lang;
                string tag = lang == 0 ? "fr" : "de";
                SetPaused(true);
                _pauseFocusIdx = PauseItemTrailer;
                yield return FxWait(6);
                yield return CaptureScreenshotToFile(Path.Combine(outDir, $"image_pause_{tag}.png"));
                OpenPauseOptionsPage();
                SelectPauseOptionsTab(PauseTabControls);
                yield return FxWait(6);
                yield return CaptureScreenshotToFile(Path.Combine(outDir, $"image_commandes_{tag}.png"));
                ClosePauseOptionsPage();
                ActivatePauseMainItem(PauseItemTrailer);
                yield return FxWait(24, TrailerNoEnemy);
                yield return CaptureScreenshotToFile(Path.Combine(outDir, $"image_aide_{tag}.png"));
                _usingGamepad = true;
                yield return null;
                yield return CaptureScreenshotToFile(Path.Combine(outDir, $"image_aide_manette_{tag}.png"));
                _usingGamepad = false;
                StopTrailerMode(false);
            }
            CrimsonLoc.SetLanguage(0);
            _language = 0;
        }
    }
}
