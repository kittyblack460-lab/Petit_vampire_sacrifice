using System;
using System.Collections;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // Scenes filmees par : tools/fx_capture.sh decor
        private IEnumerator FxCaseDecor(string outDir)
        {
            // 1. Traversee du cimetiere, puis approche de la crypte
            FxDecorStage(new Vector2(15.8f, 25.4f));
            yield return FxWait(75, f => FxDecorAlone());
            yield return FxDecorFilm(outDir, "cimetiere", 150, f => FxWalk(f < 62 ? new Vector2(6.2f, 24.6f) : f < 100 ? new Vector2(5.6f, 28.6f) : new Vector2(12.6f, 25.2f)));

            // 2. Lisiere ouest : un loup sort de la brume
            FxDecorStage(new Vector2(4.6f, 44.2f));
            yield return FxWait(75, f => FxDecorAlone());
            SpawnEnemyAt(EnemyKind.Werewolf, new Vector2(2.9f, 52.2f), 30f, false, true);
            EnemyEntity wolf = _fxDecorWolf = _enemies.Count > 0 ? _enemies[_enemies.Count - 1] : null;
            yield return FxDecorFilm(outDir, "foret", 110, f =>
            {
                if (f > 40) FxWalk(new Vector2(12f, 43.4f));
                if (wolf == null) return;
                wolf.LungeTimer = 5f; // il marche, sans bondir ni rattraper le vampire
                Vector2 gap = wolf.Pos - _playerPos;
                if (gap.magnitude < 3f) wolf.Pos = _playerPos + gap.normalized * 3f;
            });

            // 3. Marche dans l'herbe haute, une etudiante derriere lui, puis demi-tour
            FxDecorStage(new Vector2(3.0f, 41.6f));
            _followers.Add(CreateGirlEntity(GameCatalog.GirlTypes[0], _playerPos + new Vector2(0.4f, -1.2f), true));
            yield return FxWait(45, f => FxDecorAlone());
            yield return FxDecorFilm(outDir, "herbe", 130, f => FxWalk(f < 74 ? new Vector2(3.0f, 52f) : new Vector2(3.2f, 46f)));

            // 4. Dash sous un sakura, puis sous un pin
            FxDecorStage(new Vector2(98.2f, 48.4f));
            yield return FxWait(60, f => FxDecorAlone());
            yield return FxDecorFilm(outDir, "dash", 100, f => { if (f == 8) FxDash(new Vector2(-1f, 0.12f)); });
            FxDecorStage(new Vector2(8.4f, 64.6f));
            yield return FxWait(60, f => FxDecorAlone());
            yield return FxDecorFilm(outDir, "dash_pin", 80, f => { if (f == 8) FxDash(new Vector2(-1f, 0f)); });

            // 5. Les corbeaux s'envolent, puis reviennent
            FxDecorStage(new Vector2(16.4f, 26.4f));
            yield return FxWait(75, f => FxDecorAlone());
            yield return FxDecorFilm(outDir, "corbeaux", 130, f => { if (f > 24) FxWalk(new Vector2(10.6f, 27.6f)); });
            // Il s'eloigne (sans FxStage, qui remettrait les corbeaux a leur place) et ils reviennent un par un
            _playerPos = _prevPlayerPosForVel = new Vector2(23f, 26.4f);
            _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
            yield return FxWait(310, f => { FxDecorAlone(); FxWalk(new Vector2(23f, 26.4f)); });
            yield return FxDecorFilm(outDir, "corbeaux_retour", 380, f => FxWalk(new Vector2(23f, 26.4f)), 4);

            yield return FxDecorChecks(outDir);
        }

        // Images de controle : Lune de Sang, pluie, effets reduits, anciennes cartes, nouvelle run
        private IEnumerator FxDecorChecks(string outDir)
        {
            Vector2 grave = new Vector2(12.4f, 25.6f);
            FxDecorStage(grave);
            _state.moonTimeLeft = 60f;
            yield return FxWait(120, f => FxDecorAlone());
            yield return FxDecorFilm(outDir, "ctl_lune", 2, null);

            FxDecorStage(new Vector2(52f, 6.5f));
            yield return FxWait(60, f => FxDecorAlone());
            yield return FxDecorFilm(outDir, "ctl_portail", 2, null);

            FxDecorStage(grave);
            _state.runSurvivalTimeSec = 2 * CrimsonNightPactBalance.GetNightPhaseDurationSec(_state) + 1f;
            yield return FxWait(150, f => FxDecorAlone());
            yield return FxDecorFilm(outDir, "ctl_pluie", 2, null);
            _state.runSurvivalTimeSec = 0f;

            int vfx = CrimsonVfxSettings.VfxLevel;
            FxDecorStage(grave);
            CrimsonVfxSettings.SetVfxLevel(CrimsonVfxSettings.LevelLow, false);
            yield return FxWait(120, f => FxDecorAlone());
            yield return FxDecorFilm(outDir, "ctl_bas", 2, null);
            CrimsonVfxSettings.SetVfxLevel(CrimsonVfxSettings.LevelOff, false);
            yield return FxWait(90, f => FxDecorAlone());
            yield return FxDecorFilm(outDir, "ctl_aucun", 2, null);
            CrimsonVfxSettings.SetVfxLevel(vfx, false);

            // Une nouvelle run pendant qu'un dash souleve des feuilles : tout doit etre propre
            FxDecorStage(new Vector2(98.2f, 48.4f));
            yield return FxWait(30, f => { FxDecorAlone(); if (f == 20) FxDash(new Vector2(-1f, 0.12f)); });
            ResetRunKeepMeta();
            yield return FxDecorFilm(outDir, "ctl_run", 2, null);

            // Les autres cartes, l'originale, puis retour sur la nouvelle
            MapVariantDefinition[] maps = (MapVariantDefinition[])MapVariantCatalog.All.Clone();
            for (int i = 1; i <= maps.Length + 1; i++)
            {
                WorldArtSetting.SetMode(i == maps.Length ? 0 : 1, false);
                _activeMap = MapVariantCatalog.All[i < maps.Length ? i : 0];
                RebuildWorldForActiveMap();
                FxDecorStage(grave);
                yield return FxWait(45, f => { FxDecorAlone(); if (f == 20) FxDash(new Vector2(-1f, 0f)); });
                yield return FxDecorFilm(outDir, "ctl_carte" + i, 2, null);
                Debug.Log($"[FxDecor] carte {i} {_activeMap.Id} : v2={_worldV2Active}, arbres={CampusMeadow.Trees.Count}");
            }
        }

        private void FxDecorStage(Vector2 player)
        {
            FxStage(player);
            _fxDecorWolf = null;
            _spawnTimer = 999f; // personne n'entre par hasard dans le cadre
            _dashTimer = 0f;
            _dashInvulnTimer = 0f;
        }

        private EnemyEntity _fxDecorWolf;

        private void FxWalk(Vector2 to) => _pointerTarget = to;

        // Aucun monstre ne s'invite : un seul contact arreterait le film
        private IEnumerator FxDecorFilm(string outDir, string name, int frames, Action<int> each, int step = 2)
        {
            return FxFilm(outDir, name, frames, f => { FxDecorAlone(); each?.Invoke(f); }, step);
        }

        private void FxDecorAlone()
        {
            _spawnTimer = 999f;
            for (int i = _enemies.Count - 1; i >= 0; i--)
            {
                if (_enemies[i] == _fxDecorWolf) continue;
                if (_enemies[i].Go != null) Destroy(_enemies[i].Go);
                _enemies.RemoveAt(i);
            }
        }

        private void FxDash(Vector2 dir)
        {
            _dashCharges = Math.Max(1, _dashCharges);
            TriggerBatDash();
            _dashDir = dir.normalized;
        }
    }
}
