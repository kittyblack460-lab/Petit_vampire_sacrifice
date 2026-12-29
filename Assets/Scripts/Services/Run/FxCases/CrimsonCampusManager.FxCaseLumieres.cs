using System;
using System.Collections;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // Scenes filmees par : tools/fx_capture.sh lumieres
        private IEnumerator FxCaseLumieres(string outDir)
        {
            foreach (string id in new[] { "super_freeze" })
                if (!_state.upgrades.Contains(id)) _state.upgrades.Add(id);
            Action<int> calm = f => { ClearEnemies(); ClearList(_roamingGirls); };

            // 1. Dash au ras du mur de la bibliotheque
            FxStage(new Vector2(13.4f, 55.6f));
            yield return FxWait(50, calm);
            yield return FxFilm(outDir, "dash", 44, f => { calm(f); if (f == 6) FxLumieresDash(0f); }, 1);

            // 2. Sacrifice a l'autel : le vrai chemin du jeu, l'autel se charge tout seul
            FxStage(WorldConfig.AltarPos + new Vector2(0f, -6f));
            yield return FxWait(40, calm);
            for (int i = 0; i < GameCatalog.GirlTypes.Length; i++) _state.girlCounts[i] = 0;
            for (int i = 0; i < 9; i++)
            {
                int type = i % GameCatalog.GirlTypes.Length;
                float a = i * 0.7f;
                _followers.Add(CreateGirlEntity(GameCatalog.GirlTypes[type], _playerPos + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.6f) * 2.2f, true));
                _state.girlCounts[type]++;
            }
            yield return FxWait(20, calm);
            _playerPos = WorldConfig.AltarPos + new Vector2(0f, -2.2f);
            _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
            for (int f = 0; f < 90 && _ritualFx.Count == 0; f++) { calm(f); yield return null; }
            yield return FxFilm(outDir, "sacrifice", 150, calm, 3);

            // 3. Facades : la bibliotheque avec quelqu'un qui passe, puis les trois autres
            FxStage(new Vector2(19.64f, 53.2f));
            yield return FxWait(40, calm);
            yield return FxFilm(outDir, "fenetres", 200, f => { calm(f); if (f == 6) _fx.SendWindowPasser(_playerPos); }, 4);
            // Sol mouille : les carreaux s'effacent en deux secondes
            yield return FxFilm(outDir, "mouille", 120, f => { calm(f); _fx.SetWindowPaneWetness(f / 100f); }, 10);
            _fx.SetWindowPaneWetness(0f);
            Vector2[] spots = { new Vector2(83.16f, 53.2f), new Vector2(20.21f, 4.6f), new Vector2(83.48f, 4.6f) };
            string[] names = { "f_cafe", "f_sororite", "f_observatoire" };
            for (int i = 0; i < spots.Length; i++)
            {
                FxStage(spots[i]);
                yield return FxWait(40, calm);
                yield return FxFilm(outDir, names[i], 90, f => { calm(f); if (f == 0) _fx.SendWindowPasser(_playerPos); }, 10);
            }

            // 4. Gel du temps, trois monstres dans l'herbe et sur l'allee ; ils disparaissent a la fin, avant de mordre
            FxStage(new Vector2(36.5f, 40.6f));
            yield return FxWait(40, calm);
            SpawnEnemyAt(EnemyKind.Werewolf, _playerPos + new Vector2(5.4f, 2.6f), 60f, false, true);
            SpawnEnemyAt(EnemyKind.Hunter, _playerPos + new Vector2(-6.2f, 3.2f), 60f, false, true);
            SpawnEnemyAt(EnemyKind.Werewolf, _playerPos + new Vector2(-5.6f, -3.6f), 60f, false, true);
            _superPowerCooldownLeft = 0f;
            yield return FxFilm(outDir, "gel", 186, f => { ClearList(_roamingGirls); if (f > 149) ClearEnemies(); if (f == 3) TriggerSuperPower("super_freeze"); }, 3);

            // 5. Orbes de sang seules, comme celles que lache un sacrifice, sur l'herbe
            FxStage(new Vector2(36.5f, 40.6f));
            yield return FxWait(120, calm); // la lumiere du gel s'eteint d'abord
            yield return FxFilm(outDir, "orbes", 60, f =>
            {
                calm(f);
                if (f < 40 && f % 5 == 0)
                    SpawnParticle(_playerPos + new Vector2(-4f + f * 0.2f, 2f - f % 3 * 2f), new Vector2(0.6f, 0.4f), 0.75f, GameCatalog.Hex("#e11d48"), ParticleKind.BloodOrb, 1f);
            }, 3);

            // 6. Remise a zero en plein pouvoir (mort et Ascension y convergent), anciens decors, autres cartes, puis retour
            _superPowerCooldownLeft = 0f;
            yield return FxFilm(outDir, "remise", 24, f => { calm(f); if (f == 2) TriggerSuperPower("super_freeze"); if (f == 12) ResetRunKeepMeta(); }, 4);
            _state.eternalNightAchieved = true;
            foreach (MapVariantDefinition map in MapVariantCatalog.All)
            {
                SwitchMapVariant(map.Id, false);
                yield return FxWait(30, calm);
                yield return FxFilm(outDir, "carte_" + map.Id, 24, f => { calm(f); if (f == 2) FxLumieresDash(0f); }, 6);
            }
            SwitchMapVariant("classic", false);
            foreach (int art in new[] { 0, 1 })
            {
                WorldArtSetting.SetMode(art, false); // le reglage du joueur n'est pas touche
                ApplyWorldArtChange();
                FxStage(new Vector2(19.64f, 53.2f));
                yield return FxWait(40, calm);
                yield return FxFilm(outDir, "decor_" + art, 24, f => { calm(f); if (f == 2) FxLumieresDash(0f); }, 6);
                int facades = 0;
                foreach (Transform t in UnityEngine.Object.FindObjectsOfType<Transform>(true)) if (t.name == "WindowPanes" || t.name == "WindowPassers") facades++;
                Debug.Log($"[FxLumieres] decor {art} : {facades} objets de fenetre");
            }
        }

        private void FxLumieresDash(float angle)
        {
            _facingAngle = angle;
            _usingGamepad = true; // sinon le dash vise la souris du Mac
            _dashCharges = 1;
            _dashCooldown = 0f;
            TriggerBatDash();
        }
    }
}
