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
