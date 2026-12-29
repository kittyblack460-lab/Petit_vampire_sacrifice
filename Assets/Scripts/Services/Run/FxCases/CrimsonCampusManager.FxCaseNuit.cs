using System;
using System.Collections;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private static readonly Vector2 FxNuitSombre = new Vector2(27.5f, 29.5f);

        // Scenes filmees par : tools/fx_capture.sh nuit
        private IEnumerator FxCaseNuit(string outDir)
        {
            Vector2 altar = WorldConfig.AltarPos + new Vector2(0f, -6f);

            FxStage(altar);
            FxNuitCrowd(false);
            yield return FxWait(45, _ => FxNuitHold());
            yield return FxFilm(outDir, "calme", 30, _ => FxNuitHold());

            // Loin des lampes : un danger dans chaque coin
            FxStage(FxNuitSombre);
            FxNuitCrowd(true);
            yield return FxWait(45, _ => FxNuitHold());
            yield return FxFilm(outDir, "sombre", 24, _ => FxNuitHold());

            FxStage(new Vector2(30.6f, 40.6f));
            FxNuitCrowd(false);
            yield return FxWait(45, _ => FxNuitHold());
            yield return FxFilm(outDir, "fontaine", 16, _ => FxNuitHold());

            // Nuit 2 : la plus sombre, sous la pluie
            FxStage(altar, 2);
            _state.runSurvivalTimeSec = 2 * CrimsonNightPactBalance.GetNightPhaseDurationSec(_state) + 1f;
            FxNuitCrowd(false);
            yield return FxWait(120, _ => FxNuitHold());
            yield return FxFilm(outDir, "pluie", 12, _ => FxNuitHold());
            _state.runSurvivalTimeSec = 0f;

            // Lune de Sang entiere au meme endroit que la nuit calme : arrivee, plein regime, depart
            FxStage(altar);
            FxNuitCrowd(false);
            yield return FxWait(45, _ => FxNuitHold());
            _state.moonTimeLeft = 18f;
            yield return FxFilm(outDir, "lune_debut", 165, _ => FxNuitHold(), 3);
            yield return FxWait(105, _ => FxNuitHold());
            yield return FxFilm(outDir, "lune_milieu", 90, _ => FxNuitHold(), 3);
            while (_state.moonTimeLeft > 2f) { FxNuitHold(); yield return null; }
            yield return FxFilm(outDir, "lune_fin", 165, _ => FxNuitHold(), 3);

            FxStage(FxNuitSombre, 0, 18f);
            FxNuitCrowd(true);
            yield return FxWait(150, _ => FxNuitHold());
            yield return FxFilm(outDir, "lune_sombre", 60, _ => FxNuitHold(), 3);

            FxStage(new Vector2(30.6f, 40.6f), 0, 18f);
            FxNuitCrowd(false);
            yield return FxWait(150, _ => FxNuitHold());
            yield return FxFilm(outDir, "lune_fontaine", 45, _ => FxNuitHold(), 3);

            // Obstacles debout loin des lampes : arbres, facades, tombes, grille
            yield return FxNuitMoonShot(outDir, "lune_murs", new Vector2(31f, 9f));
            yield return FxNuitMoonShot(outDir, "lune_arbres", new Vector2(8f, 24.5f));
            bool shake = CrimsonVfxSettings.ScreenShakeEnabled;
            CrimsonVfxSettings.SetScreenShakeEnabled(false);
            FxStage(altar);
            FxNuitCrowd(false);
            yield return FxWait(45, _ => FxNuitHold());
            _state.moonTimeLeft = 18f;
            yield return FxFilm(outDir, "lune_confort", 120, _ => FxNuitHold(), 3);
            CrimsonVfxSettings.SetScreenShakeEnabled(shake);

            // Autres cartes : le choix de carte n'existe qu'apres une victoire
            string[] maps = { "cloister", "alleys", "ballroom" };
            Vector2[] spots = { new Vector2(18f, 41f), new Vector2(36f, 27f), new Vector2(84f, 40f) };
            for (int m = 0; m < maps.Length; m++)
            {
                _state.gameCompletedOnce = _state.eternalNightAchieved = true;
                SwitchMapVariant(maps[m], false);
                if (GetActiveMap().Id != maps[m]) Debug.LogError("[FxCapture] carte non chargee : " + maps[m]);
                yield return FxNuitMoonShot(outDir, "carte_" + maps[m], spots[m]);
                yield return FxNuitMoonShot(outDir, "carte_" + maps[m] + "_autel", altar);
            }
            SwitchMapVariant("classic", false);
            _state.gameCompletedOnce = _state.eternalNightAchieved = false;
            yield return FxWait(5);

            // Ne doivent pas changer : pause, duel de Morgana, intro et titre
            FxStage(altar, 0, 18f);
            yield return FxWait(120, _ => FxNuitHold());
            ResetRunKeepMeta(); // mort ou Ascension en pleine Lune de Sang
            FxStage(altar);
            yield return FxWait(120, _ => FxNuitHold());
            yield return FxFilm(outDir, "apres_remise_a_zero", 2, _ => FxNuitHold());
            int fxLevel = CrimsonVfxSettings.VfxLevel;
            CrimsonVfxSettings.SetVfxLevel(CrimsonVfxSettings.LevelLow, false);
            FxStage(altar, 0, 18f);
            FxNuitCrowd(false);
            yield return FxWait(180, _ => FxNuitHold());
            yield return FxFilm(outDir, "lune_effets_bas", 4, _ => FxNuitHold());
            CrimsonVfxSettings.SetVfxLevel(fxLevel, false);
            FxStage(altar);
            yield return FxWait(120);
            _hudHidden = false;
            SetPaused(true);
            yield return FxWait(30);
            yield return FxFilm(outDir, "ecran_pause", 2, null);
            SetPaused(false);
            PrepareMorganaCapture("classic");
            _morganaCaptureImmune = true;
            TryStartMorganaFinalDuel();
            yield return FxWait(10);
            SkipMorganaIntroForCapture();
            yield return FxWait(60, _ => HoldMorganaAttacks());
            _state.moonTimeLeft = 18f;
            yield return FxWait(60, _ => HoldMorganaAttacks());
            yield return FxFilm(outDir, "ecran_duel", 4, _ => HoldMorganaAttacks());
            OpenStoryCinematic(false);
            yield return FxWait(90);
            yield return FxFilm(outDir, "ecran_intro", 2, null);
            _onStoryScreen = false;
            InitLandingScreen();
            yield return FxWait(90);
            yield return FxFilm(outDir, "ecran_titre", 2, null);
        }

        private IEnumerator FxNuitMoonShot(string outDir, string name, Vector2 at)
        {
            FxStage(at, 0, 18f);
            FxNuitCrowd(false);
            yield return FxWait(150, _ => FxNuitHold());
            yield return FxFilm(outDir, name, 12, _ => FxNuitHold(), 3);
        }

        private EnemyEntity[] _fxNuitHeld = Array.Empty<EnemyEntity>();
        private Vector2[] _fxNuitAt = Array.Empty<Vector2>();

        /// <summary>corners : loup, chasseur, exorciste et loup alpha dans les quatre coins ; sinon un loup et un chasseur a mi-distance.</summary>
        private void FxNuitCrowd(bool corners)
        {
            float h = _cam.orthographicSize, w = h * _cam.aspect;
            Vector2 c = _playerPos;
            EnemyKind[] kinds = corners
                ? new[] { EnemyKind.Werewolf, EnemyKind.Hunter, EnemyKind.Exorcist, EnemyKind.WerewolfAlpha, EnemyKind.Werewolf, EnemyKind.Hunter }
                : new[] { EnemyKind.Werewolf, EnemyKind.Hunter };
            _fxNuitAt = corners
                ? new[] { c + new Vector2(-w + 1.6f, h - 2.4f), c + new Vector2(w - 1.6f, -h + 0.9f), c + new Vector2(w - 1.8f, h - 2.4f), c + new Vector2(-w + 1.8f, -h + 0.9f), c + new Vector2(5.2f, 3.4f), c + new Vector2(5.6f, -3.6f) }
                : new[] { c + new Vector2(-w + 2.2f, 1.2f), c + new Vector2(w - 2.4f, -h + 2.2f) };
            for (int i = 0; i < kinds.Length; i++) SpawnEnemyAt(kinds[i], _fxNuitAt[i], 90f, false, true);
            _fxNuitHeld = _enemies.GetRange(_enemies.Count - kinds.Length, kinds.Length).ToArray();
            for (int i = 0; i < 3; i++)
            {
                GirlEntity g = CreateGirlEntity(GameCatalog.GirlTypes[i % GameCatalog.GirlTypes.Length], c + new Vector2(-4.2f + i * 4.4f, i == 1 ? -3.4f : 2.0f), false);
                _roamingGirls.Add(g);
            }
        }

        /// <summary>Les monstres restent a leur place : on juge la lumiere, pas le combat.</summary>
        private void FxNuitHold()
        {
            for (int i = _enemies.Count - 1; i >= 0; i--)
            {
                EnemyEntity e = _enemies[i];
                int k = Array.IndexOf(_fxNuitHeld, e);
                if (k < 0) { e.Pos = _playerPos + new Vector2(0f, 60f); continue; }
                e.Pos = _fxNuitAt[k];
                e.StunTimer = 0f;
                e.LifeLeft = 90f;
                if (e.Go != null) e.Go.transform.position = new Vector3(e.Pos.x, e.Pos.y, 0f);
            }
            ClearProjectiles();
        }
    }
}
