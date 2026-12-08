#if UNITY_EDITOR
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        public void SetupAuraShowcase()
        {
            _onSplashScreen = false;
            _onLandingScreen = false;
            _paused = false;
            _drawerOpen = false;
            _isDead = false;
            _showVictoryOverlay = false;
            _showConfirmModal = false;
            Time.timeScale = 1f;

            _playerPos = WorldConfig.PlayerStartPos;
            _prevPlayerPosForVel = _playerPos;
            _playerVelocity = Vector2.zero;
            _facingAngle = -Mathf.PI * 0.5f;
            _playerDir = 0;

            ClearList(_followers);
            ClearList(_roamingGirls);
            ClearEnemies();
            ClearProjectiles();
            ClearRitualsAndParticles();
            CancelAscensionAnim();

            if (_playerGo != null)
            {
                _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
                _playerGo.transform.localScale = Vector3.one;
            }
        }

        public void ApplyAuraShowcaseStage(int stageIndex)
        {
            if (_state == null) return;
            _state.upgrades.Clear();
            _state.moonTimeLeft = 0f;
            _state.repBoots = 0;
            _state.tutorialCompleted = true;
            _state.tutorialStep = TutorialTotalSteps;
            CrimsonBalance.SetMetaLevel(_state, "meta_magnet", 0);

            switch (stageIndex)
            {
                case 0:
                    // Palier 1 (0%) : Puissance minimale — Bleu, forme simple et epuree
                    break;
                case 1:
                    // Palier 2 (~22%) : Debut — Coiffure + Regard Rubis (Indigo/Violet)
                    _state.upgrades.Add("hair");
                    _state.upgrades.Add("eyes");
                    break;
                case 2:
                    // Palier 3 (~52%) : Mi-parcours — Tous les Looks de charme (Pourpre/Magenta)
                    _state.upgrades.Add("hair");
                    _state.upgrades.Add("eyes");
                    _state.upgrades.Add("cologne");
                    _state.upgrades.Add("fangs");
                    break;
                case 3:
                    // Palier 4 (~81%) : Haute puissance — Looks + Magnetisme Niv.3 (Cramoisi + reflets Or)
                    _state.upgrades.Add("hair");
                    _state.upgrades.Add("eyes");
                    _state.upgrades.Add("cologne");
                    _state.upgrades.Add("cape");
                    _state.upgrades.Add("fangs");
                    CrimsonBalance.SetMetaLevel(_state, "meta_magnet", 3);
                    break;
                default:
                    // Palier 5 (100%) : Max absolu — Tous les Looks + Magnetisme Niv.5 (Rouge & Or Royal)
                    _state.upgrades.Add("hair");
                    _state.upgrades.Add("eyes");
                    _state.upgrades.Add("cologne");
                    _state.upgrades.Add("cape");
                    _state.upgrades.Add("fangs");
                    _state.upgrades.Add("rose");
                    _state.upgrades.Add("wings");
                    CrimsonBalance.SetMetaLevel(_state, "meta_magnet", 5);
                    break;
            }

            if (_auraSr != null)
                _auraSr.transform.localRotation = Quaternion.identity;

            RefreshPlayerSprite();
            UpdateAuraVisual(0f);

            // Recadre la camera pour montrer l'aura complete avec une marge elegante
            float auraR = GetCharmAuraRadius();
            if (_cam != null)
            {
                float targetOrtho = Mathf.Max(4.8f, auraR * 1.32f);
                _baseCamOrthoSize = targetOrtho;
                _cam.orthographicSize = targetOrtho;
                _cam.transform.position = new Vector3(_playerPos.x, _playerPos.y + 0.15f, -10f);
            }
        }
    }
}
#endif
