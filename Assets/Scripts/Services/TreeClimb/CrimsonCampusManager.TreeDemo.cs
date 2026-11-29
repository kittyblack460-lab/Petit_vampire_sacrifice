#if UNITY_EDITOR
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private bool _demoInitialized;
        private bool _demoClimbed;
        private bool _demoDropped;
        private ClimbableTreeNode _demoTree;

        public Camera GetDemoCamera() => _cam;

        public void SetupTreeClimbDemo()
        {
            if (_demoInitialized) return;
            _demoInitialized = true;

            _paused = false;
            _drawerOpen = false;
            _isDead = false;
            _showVictoryOverlay = false;
            _showConfirmModal = false;
            _mysteryModalOpen = false;
            Time.timeScale = 1f;

            if (_state != null)
            {
                _state.blood = 500.0;
                _state.tutorialCompleted = true;
                _state.tutorialStep = 5;
            }

            // Pick a central, scenic climbable tree (Tree 12 near plaza/library)
            _demoTree = null;
            for (int i = 0; i < _climbableTrees.Count; i++)
            {
                if (_climbableTrees[i].Index == 12)
                {
                    _demoTree = _climbableTrees[i];
                    break;
                }
            }
            if (_demoTree == null && _climbableTrees.Count > 0)
                _demoTree = _climbableTrees[0];
            if (_demoTree == null) return;

            // Place player right beside the tree trunk
            _playerPos = _demoTree.Pos + new Vector2(-1.45f, -0.35f);
            _facingAngle = 0f;
            _playerDir = 3;
            if (_playerGo != null)
                _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);

            // Zoom camera in for crisp pixel art detail in the GIF
            if (_cam != null)
            {
                _cam.orthographicSize = 5.8f;
                _cam.transform.position = new Vector3(_demoTree.Pos.x + 0.4f, _demoTree.Pos.y + 0.6f, -10f);
            }

            // Give the player 5 diverse follower girls right behind them
            ClearList(_followers);
            for (int i = 0; i < 5; i++)
            {
                GirlArchetype type = GameCatalog.GirlTypes[i % GameCatalog.GirlTypes.Length];
                Vector2 offset = new Vector2(-2.4f - (i % 3) * 0.9f, -1.0f + (i / 2) * 0.95f);
                GirlEntity g = CreateGirlEntity(type, _demoTree.Pos + offset, true, i * 2);
                _followers.Add(g);
                if (_state != null && type.Index < _state.girlCounts.Length)
                    _state.girlCounts[type.Index]++;
            }

            // Spawn 2 Werewolves charging on clear grass from the right side
            ClearEnemies();
            SpawnEnemyAt(EnemyKind.Werewolf, _demoTree.Pos + new Vector2(5.4f, 0.7f), 25f, true, true);
            SpawnEnemyAt(EnemyKind.WerewolfAlpha, _demoTree.Pos + new Vector2(6.2f, 2.1f), 25f, true, true);
        }

        public void AdvanceDemoSimulation(float dt, float simElapsed)
        {
            if (!_demoInitialized || _demoTree == null) return;

            // t = 0.65s: scramble comically up the tree as werewolves close in!
            if (!_demoClimbed && simElapsed >= 0.65f && _treeClimbPhase == TreeClimbPhase.Grounded)
            {
                _demoClimbed = true;
                StartClimbingTree(_demoTree);
            }

            // t = 5.05s (after the 3.0s perch trigger fires around t ~ 3.97s): hop down from tree
            if (!_demoDropped && simElapsed >= 5.05f && _treeClimbPhase == TreeClimbPhase.Perched)
            {
                _demoDropped = true;
                StartDroppingFromTree();
            }

            // t = 5.45s+: walk weakened toward one of the fleeing panicked girls
            if (_demoDropped && simElapsed >= 5.45f && _treeClimbPhase == TreeClimbPhase.Grounded)
            {
                GirlEntity targetGirl = null;
                float bestDist = float.MaxValue;
                for (int i = 0; i < _roamingGirls.Count; i++)
                {
                    float d = Vector2.Distance(_playerPos, _roamingGirls[i].Pos);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        targetGirl = _roamingGirls[i];
                    }
                }
                if (targetGirl != null)
                    _pointerTarget = targetGirl.Pos;
            }

            // Step the real game simulation cleanly
            UpdateTimers(dt);
            UpdateTreeClimb(dt);
            UpdateTreeWeakness(dt);
            UpdatePlayerMovement(dt);
            UpdateRoamingGirls(dt);
            UpdateFollowersFormation(dt);
            UpdateThreatsAndEnemies(dt);
            UpdateParticlesAndLabels(dt);
            UpdateCamera(dt);
            if (_cam != null)
            {
                _cam.orthographicSize = 5.8f;
                _fx?.Tick(dt, new Vector2(_cam.transform.position.x, _cam.transform.position.y), false);
            }
        }
    }
}
#endif
