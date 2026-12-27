#if UNITY_EDITOR
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        public const int PolishCaptureShots = 10;
        private bool _polishCapInit;

        /// <summary>Scenes fixes, sans simulation : chaque vue existe en version avant (pair) et apres (impair).</summary>
        public void SetupPolishCapture()
        {
            if (_polishCapInit) return;
            _polishCapInit = true;
            _menuCaptureActive = true; // ne jamais ecrire la sauvegarde depuis une capture
            UnityEngine.Random.InitState(2026);
            Time.timeScale = 1f;
            enabled = false;
            _onSplashScreen = false;
            _onLandingScreen = false;
            _paused = false;
            _drawerOpen = false;
            _isDead = false;
            _showVictoryOverlay = false;
            _showConfirmModal = false;
            CrimsonVfxSettings.SetVfxLevel(CrimsonVfxSettings.LevelNormal);
            ResetRunKeepMeta();
            enabled = false;
            if (_state != null)
            {
                _state.tutorialCompleted = true;
                _state.tutorialStep = TutorialTotalSteps;
                _state.upgrades.Clear();
                _state.upgrades.Add("hair");
                _state.upgrades.Add("eyes");
                _state.upgrades.Add("cape");
            }
        }

        public string PreparePolishCaptureShot(int shot)
        {
            int view = shot / 2;
            bool after = (shot & 1) == 1;
            if (!after) BuildPolishCaptureView(view);
            string[] names = { "campus", "combate", "vampiro", "jardin", "claustro" };
            return names[view] + (after ? "_despues.png" : "_antes.png");
        }

        /// <summary>Une image plus tard : les objets detruits par la mise en place ont disparu.</summary>
        public void FinishPolishCaptureShot(int shot)
        {
            ApplyPolishCaptureState((shot & 1) == 1);
        }

        private void BuildPolishCaptureView(int view)
        {
            ClearList(_followers);
            ClearList(_roamingGirls);
            ClearEnemies();
            ClearProjectiles();
            _fx?.ClearTransientFx();
            if (view == 4)
            {
                _state.eternalNightAchieved = true;
                SwitchMapVariant("cloister", false);
                ClearList(_roamingGirls);
                ClearEnemies();
            }

            Vector2 center = WorldConfig.AltarPos + new Vector2(0f, -6.5f);
            if (view == 3) center = new Vector2(33f, 20f);
            if (view == 4) center = _playerPos;
            _playerPos = view == 4 ? _playerPos : FindSafeWalkablePos(center + new Vector2(-1.5f, 0f), 0.72f);
            _playerVelocity = Vector2.zero;
            _playerMoving = false;
            _playerDir = view == 2 ? 0 : 1;
            _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
            _playerSr.sortingOrder = Mathf.RoundToInt(-_playerPos.y * 100f);
            RefreshPlayerSprite();

            if (view != 1)
            {
                for (int i = 0; i < 8; i++)
                {
                    Vector2 p = center + new Vector2(-13f + i * 3.8f, (i % 3 - 1) * 4.2f);
                    if (IsPointBlocked(p.x, p.y, 0.6f) || (p - _playerPos).sqrMagnitude < 5f) continue;
                    GirlEntity g = CreateGirlEntity(GameCatalog.GirlTypes[i % GameCatalog.GirlTypes.Length], p, false, i * 3);
                    g.Sr.sortingOrder = Mathf.RoundToInt(-p.y * 100f);
                    _roamingGirls.Add(g);
                }
            }
            else
            {
                EnemyKind[] kinds = { EnemyKind.Werewolf, EnemyKind.WerewolfAlpha, EnemyKind.Hunter, EnemyKind.HunterElite, EnemyKind.Exorcist };
                Vector2[] at = { new Vector2(4.2f, 2.2f), new Vector2(7.2f, -0.4f), new Vector2(3.6f, -2.6f), new Vector2(-6.6f, 1.8f), new Vector2(-7.4f, -2.4f) };
                for (int i = 0; i < kinds.Length; i++)
                {
                    SpawnEnemyAt(kinds[i], center + at[i], 30f, true, true);
                    EnemyEntity e = _enemies[_enemies.Count - 1];
                    e.Sr.sortingOrder = Mathf.RoundToInt(-e.Pos.y * 100f);
                    bool strong = kinds[i] == EnemyKind.WerewolfAlpha || kinds[i] == EnemyKind.HunterElite;
                    e.AlertRingSr.transform.localScale = Vector3.one * (strong ? 1.40f : 1.25f);
                }
            }

            AtmosphereFrameState frame = BuildAtmosphereFrameState(false);
            for (int i = 0; i < 90; i++) _fx?.Tick(1f / 60f, center, in frame);
            float ortho = view == 2 ? 3.6f : 9.8f;
            _cam.orthographicSize = ortho;
            _baseCamOrthoSize = ortho;
            Vector2 cam = view == 2 ? _playerPos + new Vector2(0f, 0.6f) : center;
            _cam.transform.position = new Vector3(cam.x, cam.y, -10f);
        }

        private void ApplyPolishCaptureState(bool after)
        {
            for (int i = 0; i < 4; i++) LateUpdateVisualPolish(1f);
            foreach (SpriteRim rim in FindObjectsOfType<SpriteRim>())
            {
                rim.Suppressed = !after;
                rim.Sync();
            }
            foreach (SpriteRenderer sr in FindObjectsOfType<SpriteRenderer>(true))
            {
                string n = sr.gameObject.name;
                if (n == "GroundMist" || n == "LightPool" || n == "MoonPool" || n.StartsWith("Garden_", System.StringComparison.Ordinal))
                    sr.enabled = after;
            }
            if (!after)
            {
                _altarBaseVisualSr.color = Color.white;
                _altarRingSr.color = Color.white;
            }
            Color orange = GameCatalog.Hex("#f97316");
            for (int i = 0; i < _enemies.Count; i++)
                _enemies[i].AlertRingSr.sprite = after
                    ? VisualPolishSprites.GetDangerZone("ring_enemy_orange", orange, 0.38f, 2.5f)
                    : PixelSpriteFactory.GetRingSprite("ring_enemy_orange", 48, new Color(orange.r, orange.g, orange.b, 0.14f), orange, 2.5f);
        }
    }
}
#endif
