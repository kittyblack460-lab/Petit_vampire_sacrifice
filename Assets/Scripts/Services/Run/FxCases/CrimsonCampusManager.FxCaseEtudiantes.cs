using System;
using System.Collections;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // Scenes filmees par : tools/fx_capture.sh etudiantes
        private IEnumerator FxCaseEtudiantes(string outDir)
        {
            Vector2 plaza = WorldConfig.AltarPos + new Vector2(0f, -6f);

            // 1. Un loup traverse un groupe de cinq etudiantes differentes
            FxStage(plaza);
            int[] five = { 0, 3, 8, 5, 6 };
            Vector2[] spots = { new Vector2(7.4f, 1.2f), new Vector2(8.4f, -1.4f), new Vector2(9.8f, 1.9f), new Vector2(10.6f, -0.7f), new Vector2(12.2f, 0.9f) };
            for (int i = 0; i < five.Length; i++) FxAddGirl(five[i], _playerPos + spots[i], false, i * 7 + 2);
            yield return FxWait(45, f => FxHoldScene());
            SpawnEnemyAt(EnemyKind.Werewolf, _playerPos + new Vector2(17f, 0.2f), 60f, false, true);
            _fxGuest = _enemies[_enemies.Count - 1];
            yield return FxFilm(outDir, "loup", 150, f => { FxHoldScene(); FxHoldEnemies(3.4f); });

            // 2. Quinze fideles, un chasseur arrive, le vampire recule
            FxStage(plaza);
            for (int i = 0; i < 15; i++)
                FxAddGirl(i % GameCatalog.GirlTypes.Length, _playerPos + new Vector2(1.4f + i % 5 * 1.1f, (i / 5 - 1) * 1.2f), true, i * 11 + 3);
            yield return FxWait(45, f => FxHoldScene());
            SpawnEnemyAt(EnemyKind.Hunter, _playerPos + new Vector2(13f, 0.4f), 60f, false, true);
            _fxGuest = _enemies[_enemies.Count - 1];
            yield return FxFilm(outDir, "foule", 130, f => { FxHoldScene(); FxHoldEnemies(4.6f); });

            // 3. Un charme reussi
            FxStage(plaza);
            FxAddGirl(3, _playerPos + new Vector2(2.1f, 0.2f), false, 2);
            FxAddGirl(0, _playerPos + new Vector2(-2.0f, -0.4f), false, 9);
            yield return FxWait(12, f => FxHoldScene());
            yield return FxFilm(outDir, "charme", 110, f =>
            {
                FxHoldScene();
                if (f == 12) for (int i = 0; i < _roamingGirls.Count; i++) _roamingGirls[i].CharmProgress = 0.97f - i * 0.12f;
            });

            // 4. Sacrifice de cinq fideles a l'Autel
            FxStage(WorldConfig.AltarPos + new Vector2(0f, -2.2f));
            for (int i = 0; i < 5; i++)
                FxAddGirl(new[] { 1, 3, 4, 8, 7 }[i], _playerPos + new Vector2((i - 2) * 1.3f, -1.4f), true, i * 9 + 1);
            yield return FxWait(30, f => { FxHoldScene(); _altarTimer = 0f; });
            yield return FxFilm(outDir, "sacrifice", 100, f =>
            {
                FxHoldScene();
                if (f < 8) _altarTimer = 0f;
                if (f == 8) SacrificeCrowd(true);
            });

            // 5. Le meme avec vingt fideles : elles flottent, puis partent l'une apres l'autre
            FxStage(WorldConfig.AltarPos + new Vector2(0f, -2.2f));
            for (int i = 0; i < 20; i++)
                FxAddGirl(i % 10, _playerPos + new Vector2((i % 7 - 3) * 1.3f, -1.4f - i / 7 * 1.1f), true, i * 11 + 1);
            yield return FxWait(60, f => { FxHoldScene(); _altarTimer = 0f; });
            yield return FxFilm(outDir, "sacrifice20", 150, f =>
            {
                FxHoldScene();
                if (f < 8) _altarTimer = 0f;
                if (f == 8) SacrificeCrowd(true);
            });
            Debug.Log("[FxCase etudiantes] " + GirlArtV3.Describe());
            yield return FxStressStudents(outDir);
        }

        // Les 45 dessins a l'ecran, tournes des deux cotes : memoire au pire et cout par image
        private IEnumerator FxStressStudents(string outDir)
        {
            FxStage(WorldConfig.AltarPos + new Vector2(0f, -9f));
            _fxGuest = null;
            for (int i = 0; i < 60; i++)
                FxAddGirl(i % 10, _playerPos + new Vector2((i % 12 - 6) * 1.1f, i / 12 * 1.1f - 3f), true, i * 3 + i / 10 * 7);
            Time.captureFramerate = 0;
            for (int turn = 0; turn < 4; turn++)
            {
                _facingAngle = turn % 2 == 0 ? 0f : Mathf.PI;
                float from = Time.realtimeSinceStartup, worst = 0f;
                int frames = 0;
                while (Time.realtimeSinceStartup - from < 4f)
                {
                    FxHoldScene();
                    _altarTimer = 0f;
                    yield return null;
                    worst = Mathf.Max(worst, Time.unscaledDeltaTime);
                    frames++;
                }
                Debug.Log("[FxCase etudiantes] tour " + turn + " : " + (frames / 4) + " images/s, pire " + (worst * 1000f).ToString("0") + " ms, " + GirlArtV3.Describe());
            }
            Time.captureFramerate = 30;
            yield return FxFilm(outDir, "quarante_cinq", 4, f => { FxHoldScene(); _altarTimer = 0f; });

            // Carte originale, puis fin de run en plein sacrifice : rien ne doit rester
            WorldArtSetting.SetMode(0, false);
            ApplyWorldArtChange();
            yield return FxWait(40, f => { FxHoldScene(); _altarTimer = 0f; });
            yield return FxFilm(outDir, "carte_originale", 4, f => { FxHoldScene(); _altarTimer = 0f; });
            Debug.Log("[FxCase etudiantes] carte originale : " + GirlArtV3.Describe());
            WorldArtSetting.SetMode(1, false);
            ApplyWorldArtChange();
            yield return FxWait(8);
            SacrificeCrowd(true);
            yield return FxWait(8);
            int before = _sacrificeGhosts.Count;
            ResetRunKeepMeta();
            yield return FxWait(3);
            int left = 0;
            foreach (SpriteRenderer sr in FindObjectsOfType<SpriteRenderer>())
                if (sr.name == "SacrificeBeam") left++;
            Debug.Log("[FxCase etudiantes] remise a zero pendant " + before + " envols : reste " + left + " lueurs, " + _sacrificeGhosts.Count + " envols, " + _followers.Count + " fideles");
        }

        private EnemyEntity _fxGuest;

        private void FxAddGirl(int type, Vector2 pos, bool following, int variant)
        {
            type %= GameCatalog.GirlTypes.Length;
            GirlEntity g = CreateGirlEntity(GameCatalog.GirlTypes[type], FindSafeWalkablePos(pos, 0.5f), following, variant);
            g.WanderTimer = 99f;
            g.HeartIndicatorSr.sprite = null; // retire du jeu par une autre session
            g.Dir = pos.x > _playerPos.x ? 2 : 3;
            if (following)
            {
                _state.girlCounts[type]++;
                _followers.Add(g);
            }
            else _roamingGirls.Add(g);
        }

        // Personne d'autre n'entre dans le champ pendant le film
        private void FxHoldScene()
        {
            _spawnTimer = 99f;
            for (int i = _enemies.Count - 1; i >= 0; i--)
            {
                if (_enemies[i] == _fxGuest) continue;
                Destroy(_enemies[i].Go);
                _enemies.RemoveAt(i);
            }
            for (int i = _roamingGirls.Count - 1; i >= 0; i--)
            {
                if (_roamingGirls[i].HeartIndicatorSr.sprite == null) continue;
                Destroy(_roamingGirls[i].Go);
                _roamingGirls.RemoveAt(i);
            }
        }

        // L'ennemi approche mais n'atteint pas le vampire : le film ne finit pas par une mort
        private void FxHoldEnemies(float minDist)
        {
            foreach (EnemyEntity e in _enemies)
            {
                Vector2 d = e.Pos - _playerPos;
                if (d.magnitude >= minDist) continue;
                e.Pos = _playerPos + d.normalized * minDist;
                e.LungeActive = 0f;
                e.LungeTimer = 9f;
            }
            ClearProjectiles();
        }
    }
}
