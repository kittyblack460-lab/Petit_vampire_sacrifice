using System;
using System.Collections;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // Scenes filmees par : tools/fx_capture.sh sol
        private int _fxSolNight;

        private IEnumerator FxCaseSol(string outDir)
        {
            // Chaque scene est filmee deux fois : sans le sol mouille, puis avec
            yield return FxSolFilms(outDir, "avant", false);
            yield return FxSolFilms(outDir, "apres", true);
            yield return FxSolMaps(outDir);
        }

        // Autres cartes, cout, puis remise a zero : tout s'ecrit dans player.log
        private IEnumerator FxSolMaps(string outDir)
        {
            yield return FxSolShot(new Vector2(83.2f, 51.4f), 2, 0f, 1f);
            yield return FxSolCost("sol mouille");
            _fx.WetGround.Enabled = false;
            yield return FxSolShot(new Vector2(83.2f, 51.4f), 2, 0f, 0f);
            yield return FxSolCost("sol sec, meme pluie");
            _fx.WetGround.Enabled = true;

            // Essai de l'accroche "image refletee" (lune), avec une image quelconque
            _baseCamOrthoSize = _cam.orthographicSize = 9.8f;
            yield return FxSolShot(new Vector2(83.2f, 51.4f), 2, 0f, 1f);
            _fx.SetWetReflectedImage(EnvArtV2.Get("medaillon"), new Vector2(83.2f, 51f), new Vector2(12f, 12f), new Color(1f, 0.25f, 0.3f), 0.9f);
            yield return FxFilm(outDir, "9_accroche_image", 6, f => FxSolCalm());
            _fx.SetWetReflectedImage(null, Vector2.zero, Vector2.one, Color.white, 0f);

            // Reglages d'effets : faible, puis coupes
            int level = CrimsonVfxSettings.VfxLevel;
            CrimsonVfxSettings.SetVfxLevel(CrimsonVfxSettings.LevelLow, false);
            yield return FxFilm(outDir, "10_effets_faibles", 4, f => FxSolCalm());
            CrimsonVfxSettings.SetVfxLevel(CrimsonVfxSettings.LevelOff, false);
            yield return FxWait(90, f => FxSolCalm());
            yield return FxFilm(outDir, "11_effets_coupes", 4, f => FxSolCalm());
            CrimsonVfxSettings.SetVfxLevel(level, false);

            WorldArtSetting.SetMode(0, false);
            foreach (string id in new[] { "classic", "cloister", "alleys", "ballroom" })
            {
                _activeMap = MapVariantCatalog.GetById(id);
                RebuildWorldForActiveMap();
                yield return FxSolShot(WorldConfig.AltarPos + new Vector2(0f, -9f), 2, 0f, 1f);
                yield return FxFilm(outDir, "8_carte_" + id, 6, f => FxSolCalm());
            }
            WorldArtSetting.SetMode(1, false);
            _activeMap = MapVariantCatalog.GetById("classic");
            RebuildWorldForActiveMap();
            yield return FxSolShot(WorldConfig.AltarPos + new Vector2(3.4f, -6.6f), 2, 0f, 1f);
            float before = _fx.GroundWetness;
            ResetRunKeepMeta();
            Debug.Log($"[FxSol] nouvelle partie : humidite {before:F2} -> {_fx.GroundWetness:F2}");
        }

        private IEnumerator FxSolCost(string label)
        {
            QualitySettings.vSyncCount = 0;
            float start = Time.realtimeSinceStartup;
            yield return FxWait(240, f => FxSolCalm());
            Debug.Log($"[FxSol] {label} : {(Time.realtimeSinceStartup - start) * 1000f / 240f:F2} ms par image");
        }

        private IEnumerator FxSolFilms(string outDir, string tag, bool enabled)
        {
            float zoom = _baseCamOrthoSize;
            Vector2 altar = WorldConfig.AltarPos + new Vector2(3.4f, -6.6f), path = new Vector2(53.4f, 13.6f);
            _fx.WetGround.Enabled = enabled;
            Action<int> calm = f => FxSolCalm();

            yield return FxSolShot(altar, 0, 0f, 0f);
            yield return FxFilm(outDir, "1_sans_pluie_" + tag, 8, calm);

            yield return FxSolShot(altar, 2, 0f, 1f);
            yield return FxFilm(outDir, "2_autel_" + tag, 60, calm);

            yield return FxSolShot(path, 2, 0f, 1f);
            yield return FxFilm(outDir, "3_allee_" + tag, 60, calm);

            yield return FxSolShot(new Vector2(83.2f, 51.4f), 2, 0f, 1f);
            yield return FxFilm(outDir, "4_facade_" + tag, 60, calm);

            // Le vampire et une etudiante traversent une flaque
            _baseCamOrthoSize = _cam.orthographicSize = 5.4f;
            yield return FxSolShot(new Vector2(49.4f, 14.5f), 2, 0f, 1f);
            _followers.Add(CreateGirlEntity(GameCatalog.GirlTypes[1], _playerPos + new Vector2(-1.2f, 0.3f), true, 2));
            yield return FxFilm(outDir, "5_flaque_" + tag, 90, f =>
            {
                FxSolCalm();
                _pointerTarget = new Vector2(f < 45 ? 51.6f : 49.4f, 14.7f); // il s'arrete au bord de l'eau, puis repart
            });
            _pointerTarget = null;
            _baseCamOrthoSize = _cam.orthographicSize = zoom;

            yield return FxSolShot(path, 2, 60f, 1f);
            yield return FxFilm(outDir, "6_pluie_de_sang_" + tag, 60, calm);

            // La pluie commence, puis le sol seche : une image toutes les 0,8 seconde
            if (!enabled) yield break;
            yield return FxSolShot(path, 0, 0f, 0f);
            yield return FxFilm(outDir, "7_debut_puis_sechage_" + tag, 1680, f =>
            {
                FxSolCalm();
                _fxSolNight = f >= 40 && f < 560 ? 2 : 0;
            }, 24);
        }

        private IEnumerator FxSolShot(Vector2 player, int night, float moon, float wet)
        {
            _fxSolNight = night;
            FxStage(player, night, moon);
            _fx.WetGround.SetWetness(wet);
            yield return FxWait(90, f => FxSolCalm());
        }

        private void FxSolCalm()
        {
            ClearEnemies();
            _toasts.Clear();
            _state.runSurvivalTimeSec = _fxSolNight * CrimsonNightPactBalance.GetNightPhaseDurationSec(_state) + 1f; // sinon la phase retombe a minuit
            _currentNightPhase = _fxSolNight;
            _inquisitionRaidCooldown = 99f;
        }
    }
}
