#if UNITY_EDITOR
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        public const int CrowdDemoSteps = 660; // 11 s a 60 images par seconde
        private bool _crowdDemoInit;
        private Vector2 _crowdDemoCenter;
        private float _crowdDemoMinDist;
        private int _crowdDemoCloseSteps;

        private static void TestFollowerAnimation()
        {
            foreach (int fps in new[] { 30, 60, 120 })
            {
                var pose = new FollowerPose();
                float dt = 1f / fps;
                Vector2 pos = Vector2.zero;
                for (int i = 0; i < fps; i++)
                {
                    // Avance par a-coups, avec une seule correction a contresens.
                    Vector2 step = i == fps / 2 ? Vector2.left * 0.02f
                        : i % 3 == 0 ? Vector2.right * 6f * dt : Vector2.zero;
                    pos += step;
                    pose.Advance(pos, step, dt);
                    if (!pose.Walking || pose.View != 0 || (pose.Position - pos).magnitude > 0.161f)
                        throw new System.InvalidOperationException("Follower animation flicker at " + fps);
                }
                for (int i = 0; i < fps / 10; i++)
                {
                    Vector2 step = Vector2.left * 4f * dt;
                    pos += step;
                    pose.Advance(pos, step, dt);
                }
                if (!pose.Walking || pose.View != 4)
                    throw new System.InvalidOperationException("Follower turn at " + fps);
                for (int i = 0; i < fps / 4; i++) pose.Advance(pos, Vector2.zero, dt);
                if (pose.Walking || (pose.Position - pos).sqrMagnitude > 0.00001f)
                    throw new System.InvalidOperationException("Follower idle at " + fps);
            }
            Debug.Log("[FollowerPose] start-stop, correction, turn and idle passed at 30/60/120 Hz");
        }

        private void TestMobileCrowd()
        {
            TestFollowerAnimation();
            SetupCrowdDemo();
            RebuildNavGrid();
            var reference = new CampusNavGrid();
            reference.Rebuild(NavigationCollision);
            for (int i = 0; i < 4; i++)
            {
                Vector2 target = _playerPos + new Vector2(i * 3f, -i * 2f);
                reference.UpdatePlayerFlowField(target, Time.time, true);
                _navGrid.UpdatePlayerFlowField(target, Time.time, true);
                if (!_navGrid.SameFlowAs(reference))
                    throw new System.InvalidOperationException("Mobile crowd navigation mismatch");
            }
            UpdateEnemyNavFlowField(true);

            // Verifie les franchissements de case et de groupe de 32, puis les captures en ordre inverse.
            var sample = new System.Collections.Generic.List<GirlEntity>();
            for (int i = 0; i < 100; i++)
                sample.Add(new GirlEntity { Pos = _playerPos + new Vector2(i % 11, i / 11) * 0.48f });
            CrowdGrid grid = BeginCrowdGrid(sample);
            if (grid == null) throw new System.InvalidOperationException("Mobile crowd index inactive");
            for (int i = sample.Count - 1; i >= 0; i--)
            {
                for (int mode = 0; mode < 2; mode++)
                    if (!grid.Separation(i, mode == 0).Equals(CrowdSeparation(sample, i, mode == 0, null)))
                        throw new System.InvalidOperationException("Mobile separation mismatch at " + i);
                if (i % 7 == 0) { grid.Remove(i); sample.RemoveAt(i); }
                else grid.Move(i, sample[i].Pos += Vector2.left * 1.5f);
            }

            for (int i = 0; i < 12; i++)
            {
                float angle = i * Mathf.PI / 6f;
                Vector2 spawn = _playerPos + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 11f;
                SpawnEnemyAt(i % 3 == 0 ? EnemyKind.Hunter : EnemyKind.Werewolf,
                    FindSafeWalkablePos(spawn, 0.55f), 60f, true, true);
            }
            Vector2 start = _enemies[1].Pos;
            grid.Candidates = 0;
            const int steps = 90;
            for (int i = 0; i < steps; i++)
                AdvanceCrowdDemo(1f / 60f, i + 105); // demi-tour au milieu de la poursuite
            if (_followers.Count != MaxVisibleFollowers || GetTotalGirls() != 100 || _enemies.Count != 12 ||
                (_enemies[1].Pos - start).sqrMagnitude < 0.01f || grid.Candidates <= 0)
                throw new System.InvalidOperationException("Mobile pursuit did not run at full population");
            int allPairs = steps * _followers.Count * (_followers.Count - 1);
            Debug.Log($"[MobileCrowd] steps={steps} followers={_followers.Count}/{GetTotalGirls()} enemies={_enemies.Count} separationChecks={grid.Candidates}/{allPairs} flowMatches=4");
        }

        /// <summary>100 etudiantes, vampire qui fait des demi-tours dans sa meute, loups qui la traversent.</summary>
        public void SetupCrowdDemo()
        {
            if (_crowdDemoInit) return;
            _crowdDemoInit = true;
            _menuCaptureActive = true; // ne jamais ecrire la sauvegarde depuis une capture
            Random.InitState(2026);
            Time.captureFramerate = 60;
            Time.timeScale = 1f;
            _onSplashScreen = false;
            _onLandingScreen = false;
            _onStoryScreen = false;
            _paused = false;
            _drawerOpen = false;
            _isDead = false;
            _showVictoryOverlay = false;
            _showConfirmModal = false;
            ResetRunKeepMeta();
            enabled = false;
            _state.tutorialCompleted = true;
            _state.tutorialStep = TutorialTotalSteps;
            for (int i = 0; i < _state.girlCounts.Length; i++) _state.girlCounts[i] = 0;
            for (int i = 0; i < 100; i++) _state.girlCounts[GameCatalog.GirlTypes[i % GameCatalog.GirlTypes.Length].Index]++;

            ClearList(_roamingGirls);
            ClearEnemies();
            ClearProjectiles();
            _fx?.ClearTransientFx();
            _crowdDemoCenter = FindSafeWalkablePos(WorldConfig.AltarPos + new Vector2(0f, -8.5f), 0.72f);
            _playerPos = _crowdDemoCenter;
            _prevPlayerPosForVel = _playerPos;
            _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
            RebuildFollowersFromSave();
            _crowdDemoMinDist = float.MaxValue;
            _cam.orthographicSize = 9.8f;
            _baseCamOrthoSize = 9.8f;
        }

        public void AdvanceCrowdDemo(float dt, int step)
        {
            _isDead = false;
            _dashInvulnTimer = 1f; // la demo ne doit pas mourir
            // Aller-retour : chaque demi-tour envoie le vampire droit dans sa meute
            bool right = (step / 150) % 2 == 0;
            _pointerTarget = step >= 600 ? (Vector2?)null : _crowdDemoCenter + new Vector2(right ? 9f : -9f, 0f);
            if (step == 240)
            {
                SpawnEnemyAt(EnemyKind.Werewolf, _playerPos + new Vector2(-6f, 2.5f), 60f, true, true);
                SpawnEnemyAt(EnemyKind.WerewolfAlpha, _playerPos + new Vector2(-6f, -3f), 60f, true, true);
                SpawnEnemyAt(EnemyKind.Hunter, _playerPos + new Vector2(6f, 3f), 60f, true, true);
            }

            UpdatePlayerMovement(dt);
            _playerVelocity = (_playerPos - _prevPlayerPosForVel) / dt;
            _prevPlayerPosForVel = _playerPos;
            UpdateFollowersFormation(dt);
            if (_enemies.Count > 0) UpdateActiveEnemies(dt, 0, 0, dt);
            UpdateParticlesAndLabels(dt);
            LateUpdateCharacterContour();
            _cam.transform.position = new Vector3(_playerPos.x, _playerPos.y, -10f);
            _fx?.Tick(dt, _playerPos, BuildAtmosphereFrameState(false));

            if (step < 60) return;
            float min = float.MaxValue;
            for (int i = 0; i < _followers.Count; i++) min = Mathf.Min(min, Vector2.Distance(_followers[i].Pos, _playerPos));
            _crowdDemoMinDist = Mathf.Min(_crowdDemoMinDist, min);
            if (min < 1f) _crowdDemoCloseSteps++;
            if (step % 60 == 0 || step == CrowdDemoSteps - 1)
                Debug.Log($"[CrowdDemo] image={step} vampire={_playerPos} suiveuses={_followers.Count}/{GetTotalGirls()} plusProche={min:0.00} minimum={_crowdDemoMinDist:0.00} imagesSous1m={_crowdDemoCloseSteps} ennemis={_enemies.Count}");
        }
    }
}
#endif
