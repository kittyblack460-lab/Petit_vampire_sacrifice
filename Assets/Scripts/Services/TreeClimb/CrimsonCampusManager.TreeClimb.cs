using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // ARBRES GRIMPABLES : REGISTRE, ANIMATION COMIQUE & HUD
        // =====================================================================
        private class ClimbableTreeNode
        {
            public int Index;
            public Vector2 Pos;
            public Transform TreeTransform;
            public SpriteRenderer TreeSr;
            public SpriteRenderer RingSr;
            public float ShakeTimer;
            public float ShakeIntensity;
        }

        private class TreeFxParticle
        {
            public GameObject Go;
            public SpriteRenderer Sr;
            public Vector2 Pos;
            public Vector2 Vel;
            public float Gravity;
            public float SpinSpeed;
            public float Elapsed;
            public float Duration;
            public float BaseScale;
            public float SwayPhase;
            public bool IsLeaf;
        }

        private enum TreeClimbPhase
        {
            Grounded,
            ClimbingUp,
            Perched,
            ClimbingDown
        }

        private const float TreeClimbInteractRadius = 2.45f;
        private const float TreeClimbUpDuration = 0.32f;
        private const float TreeClimbDownDuration = 0.24f;
        private const float TreeWerewolfWaitLimitSeconds = 2.0f;
        private const float TreePerchLimitSeconds = 2.0f;
        private const float TreeCanopyOffsetY = 2.35f;

        private readonly List<ClimbableTreeNode> _climbableTrees = new List<ClimbableTreeNode>();
        private readonly List<TreeFxParticle> _treeFxParticles = new List<TreeFxParticle>();

        private TreeClimbPhase _treeClimbPhase = TreeClimbPhase.Grounded;
        private ClimbableTreeNode _activeClimbTree;
        private float _treeAnimTimer;
        private float _treePerchTimer;
        private bool _treeTwoSecWolvesTriggered;
        private float _treeDropGraceTimer;
        private Vector2 _treeStartPos;
        private Vector2 _treeDropTargetPos;
        private float _treeLeafBurstAccum;
        private float _treeSweatTimer;
        private SpriteRenderer _treeSweatSr;

        // =====================================================================
        // REGISTRE DES ARBRES
        // =====================================================================
        private void RegisterClimbableTree(int index, Vector2 pos, Transform treeTransform, SpriteRenderer treeSr)
        {
            if (treeTransform == null) return;

            GameObject ringGo = new GameObject("TreeRefugeRing_" + index);
            ringGo.transform.SetParent(treeTransform, false);
            ringGo.transform.localPosition = new Vector3(0f, 0.12f, 0f);
            ringGo.transform.localScale = Vector3.one * 1.15f;

            SpriteRenderer ringSr = ringGo.AddComponent<SpriteRenderer>();
            ringSr.sprite = TreeClimbVisuals.GetTreeRefugeRingSprite();
            ringSr.sortingOrder = -9980;
            ringSr.enabled = false;

            _climbableTrees.Add(new ClimbableTreeNode
            {
                Index = index,
                Pos = pos,
                TreeTransform = treeTransform,
                TreeSr = treeSr,
                RingSr = ringSr,
                ShakeTimer = 0f,
                ShakeIntensity = 0f
            });
        }

        private void ClearClimbableTrees()
        {
            _climbableTrees.Clear();
            _activeClimbTree = null;
        }

        // =====================================================================
        // CONTRAT PUBLIC / INTERNE (COORDINATOR & AGENT 2)
        // =====================================================================
        private bool IsPlayerInTree() => _treeClimbPhase == TreeClimbPhase.ClimbingUp || _treeClimbPhase == TreeClimbPhase.Perched;

        private bool IsPlayerPerchedInTree() => _treeClimbPhase == TreeClimbPhase.Perched;

        private bool IsPlayerClimbingOrDropping() => _treeClimbPhase != TreeClimbPhase.Grounded;

        private bool HasPostTreeDropInvuln() => _treeDropGraceTimer > 0f;

        private Vector2 GetActiveClimbTreePos() => _activeClimbTree != null ? _activeClimbTree.Pos : _playerPos;

        private float GetTreePerchTimer() => _treePerchTimer;

        private void ResetTreeClimbState()
        {
            _treeClimbPhase = TreeClimbPhase.Grounded;
            _activeClimbTree = null;
            _treeAnimTimer = 0f;
            _treePerchTimer = 0f;
            _treeTwoSecWolvesTriggered = false;
            _treeDropGraceTimer = 0f;
            _treeLeafBurstAccum = 0f;
            _treeSweatTimer = 0f;

            if (_treeSweatSr != null)
                _treeSweatSr.enabled = false;

            if (_playerGo != null)
            {
                _playerGo.transform.rotation = Quaternion.identity;
                _playerGo.transform.localScale = Vector3.one;
            }

            for (int i = 0; i < _climbableTrees.Count; i++)
            {
                ClimbableTreeNode node = _climbableTrees[i];
                node.ShakeTimer = 0f;
                node.ShakeIntensity = 0f;
                if (node.TreeTransform != null)
                {
                    node.TreeTransform.position = new Vector3(node.Pos.x, node.Pos.y, 0f);
                    node.TreeTransform.rotation = Quaternion.identity;
                }
                if (node.RingSr != null)
                    node.RingSr.enabled = false;
            }

            ClearTreeFxParticles();
        }

        // =====================================================================
        // GESTION DES ENTREES (GRIMPER / DESCENDRE)
        // =====================================================================
        private bool TryHandleTreeClimbInput()
        {
            if (_paused || _drawerOpen || _showConfirmModal || _showVictoryOverlay || _isDead)
                return false;

            bool pressInteract = TouchDown(TouchAction.Tree) || Input.GetKeyDown(KeyCode.E) || PadDown(PadButton.A);
            bool pressClimbKey = Input.GetKeyDown(KeyCode.C);
            bool pressSpace = Input.GetKeyDown(KeyCode.Space);

            if (_treeClimbPhase == TreeClimbPhase.Grounded)
            {
                if (_dashTimer > 0f) return false;

                ClimbableTreeNode nearest = FindNearestClimbableTree(_playerPos, TreeClimbInteractRadius, out _);
                if (nearest == null) return false;

                bool canClimb = ((HasAnyActiveEnemy() || IsTutorialClimbTreeStep()) && pressInteract) || pressClimbKey;
                if (!canClimb) return false;

                StartClimbingTree(nearest);
                return true;
            }

            if (_treeClimbPhase == TreeClimbPhase.Perched)
            {
                if (_treePerchTimer < 0.25f)
                    return pressInteract || pressClimbKey || pressSpace;

                bool wantsDrop = pressInteract
                    || pressClimbKey
                    || pressSpace
                    || (!_touchMode && Input.GetMouseButtonDown(0) && !IsPointerOverUi())
                    || ReadKeyboardDirection().sqrMagnitude > 0.25f;

                if (wantsDrop)
                {
                    StartDroppingFromTree();
                    return true;
                }
                return false;
            }

            // En pleine ascension / descente : consomme les boutons d'action pour eviter les fuites
            return pressInteract || pressClimbKey || pressSpace;
        }

        private void StartClimbingTree(ClimbableTreeNode tree)
        {
            _activeClimbTree = tree;
            _treeClimbPhase = TreeClimbPhase.ClimbingUp;
            _treeAnimTimer = 0f;
            _treePerchTimer = 0f;
            _treeTwoSecWolvesTriggered = false;
            _treeLeafBurstAccum = 0f;
            _treeSweatTimer = 0.22f;
            _treeStartPos = _playerPos;
            _pointerTarget = null;
            _dashTimer = 0f;
            _dashInvulnTimer = 0f;
            _playerMoving = true;
            _playerDir = 1; // Face au tronc

            TelemetryOnTreeClimbed();
            NotifyTutorialTreeClimbed();

            ShakeClimbableTree(tree, 0.42f, 0.18f);
            _fx?.SpawnFootstepDust(_playerPos + Vector2.up * 0.1f, new Color(0.75f, 0.70f, 0.85f, 0.65f));
            _audio?.Play("bat_dash");

            string shout = CrimsonLoc.Pick("HOP! HOP!", "AAAH! UP!", "ARRIBA!");
            SpawnFloatLabel(tree.Pos + new Vector2(0f, 1.55f), shout, GameCatalog.Hex("#a7f3d0"));
        }

        private void StartDroppingFromTree()
        {
            if (_activeClimbTree == null)
            {
                ResetTreeClimbState();
                return;
            }

            _treeClimbPhase = TreeClimbPhase.ClimbingDown;
            _treeAnimTimer = 0f;
            _treeStartPos = new Vector2(_playerGo.transform.position.x, _playerGo.transform.position.y);
            _treeDropTargetPos = ChooseSafeTreeDropPos(_activeClimbTree.Pos);
            _pointerTarget = null;

            if (_treeSweatSr != null)
                _treeSweatSr.enabled = false;

            ShakeClimbableTree(_activeClimbTree, 0.28f, 0.12f);
            _audio?.Play("perfect_dodge");
        }

        // =====================================================================
        // MISE A JOUR ANIMATION & EFFETS
        // =====================================================================
        private void UpdateTreeClimb(float dt)
        {
            if (_treeDropGraceTimer > 0f)
                _treeDropGraceTimer = Mathf.Max(0f, _treeDropGraceTimer - dt);

            UpdateTreeFxParticles(dt);
            UpdateClimbableTreeShakes(dt);
            UpdateClimbableTreeRings();

            if (_treeClimbPhase == TreeClimbPhase.Grounded)
            {
                if (_treeSweatSr != null && _treeSweatSr.enabled)
                    _treeSweatSr.enabled = false;
                return;
            }

            if (_activeClimbTree == null || _playerGo == null || _playerSr == null)
            {
                ResetTreeClimbState();
                return;
            }

            if (_treeClimbPhase == TreeClimbPhase.ClimbingUp)
            {
                UpdateClimbingUpPhase(dt);
            }
            else if (_treeClimbPhase == TreeClimbPhase.Perched)
            {
                UpdatePerchedPhase(dt);
            }
            else if (_treeClimbPhase == TreeClimbPhase.ClimbingDown)
            {
                UpdateClimbingDownPhase(dt);
            }
        }

        private void UpdateClimbingUpPhase(float dt)
        {
            _treeAnimTimer += dt;
            float t = Mathf.Clamp01(_treeAnimTimer / TreeClimbUpDuration);
            float ease = 1f - Mathf.Pow(1f - t, 3f);

            Vector2 canopyPos = _activeClimbTree.Pos + new Vector2(0f, TreeCanopyOffsetY);
            Vector2 basePos = Vector2.Lerp(_treeStartPos, canopyPos, ease);

            // Comical fast left-right shimmy up the trunk
            float shimmy = Mathf.Sin(t * Mathf.PI * 7f) * 0.28f * (1f - t * 0.35f);
            float tiltDeg = Mathf.Sin(t * Mathf.PI * 7f) * 22f;
            float squashWave = Mathf.Sin(t * Mathf.PI * 10f);
            float scaleX = 1f + squashWave * 0.22f;
            float scaleY = 1f - squashWave * 0.20f;

            _playerPos = Vector2.Lerp(_treeStartPos, _activeClimbTree.Pos, ease);
            _playerGo.transform.position = new Vector3(basePos.x + shimmy, basePos.y, 0f);
            _playerGo.transform.rotation = Quaternion.Euler(0f, 0f, tiltDeg);
            _playerGo.transform.localScale = new Vector3(scaleX, scaleY, 1f);

            // Rapid frantic walk cycle facing the trunk
            _playerMoving = true;
            _playerDir = 1;
            _playerWalkTimer += dt * 34f;
            int treeOrder = _activeClimbTree.TreeSr != null ? _activeClimbTree.TreeSr.sortingOrder : Mathf.RoundToInt(-_activeClimbTree.Pos.y * 100f);
            _playerSr.sortingOrder = treeOrder + 12;
            RefreshPlayerSprite();
            UpdateAuraVisual(dt);

            if (t >= 1f)
            {
                _treeClimbPhase = TreeClimbPhase.Perched;
                _treeAnimTimer = 0f;
                _treePerchTimer = 0f;
                _treeSweatTimer = 0.32f;
                _playerPos = _activeClimbTree.Pos;
                _playerMoving = false;
                ShakeClimbableTree(_activeClimbTree, 0.30f, 0.14f);
            }
        }

        private void UpdatePerchedPhase(float dt)
        {
            _treePerchTimer += dt;
            _treeAnimTimer += dt;

            // Keep logical position anchored to the tree base for camera/enemy logic
            _playerPos = _activeClimbTree.Pos;

            Vector2 canopyPos = _activeClimbTree.Pos + new Vector2(0f, TreeCanopyOffsetY);
            float panicBoost = Mathf.Clamp01(_treePerchTimer / TreePerchLimitSeconds);
            float shiverX = Mathf.Sin(Time.time * (16f + panicBoost * 8f)) * (0.045f + panicBoost * 0.035f);
            float bounceY = Mathf.Abs(Mathf.Sin(Time.time * 9.5f)) * 0.09f;
            float tiltDeg = Mathf.Sin(Time.time * 13f) * (5.5f + panicBoost * 5.5f);

            float sq = Mathf.Sin(Time.time * 14f) * 0.06f;
            _playerGo.transform.position = new Vector3(canopyPos.x + shiverX, canopyPos.y + bounceY, 0f);
            _playerGo.transform.rotation = Quaternion.Euler(0f, 0f, tiltDeg);
            _playerGo.transform.localScale = new Vector3(1.04f + sq, 0.92f - sq, 1f);

            // Comically peek left and right looking down at the wolves
            int peekStep = Mathf.FloorToInt(_treeAnimTimer / 0.55f) % 4;
            _playerDir = peekStep == 0 ? 2 : (peekStep == 1 ? 0 : (peekStep == 2 ? 3 : 0));
            _playerMoving = false;

            int treeOrder = _activeClimbTree.TreeSr != null ? _activeClimbTree.TreeSr.sortingOrder : Mathf.RoundToInt(-_activeClimbTree.Pos.y * 100f);
            _playerSr.sortingOrder = treeOrder + 12;
            RefreshPlayerSprite();
            UpdateAuraVisual(dt);

            if (_treeSweatSr != null && _treeSweatSr.enabled)
                _treeSweatSr.enabled = false;

            // Periodic subtle canopy shiver
            _treeSweatTimer -= dt;
            if (_treeSweatTimer <= 0f)
            {
                _treeSweatTimer = Mathf.Lerp(0.45f, 0.24f, panicBoost);
                if (UnityEngine.Random.value < 0.65f)
                {
                    ShakeClimbableTree(_activeClimbTree, 0.16f, 0.06f);
                }
            }

            // At 2 seconds: all active enemies give up and leave, and all following girls flee in panic
            if (_treePerchTimer >= TreePerchLimitSeconds)
            {
                if (!_treeTwoSecWolvesTriggered)
                {
                    _treeTwoSecWolvesTriggered = true;
                    ShakeClimbableTree(_activeClimbTree, 0.35f, 0.14f);
                    OnTreePerchTwoSecondsReached(_activeClimbTree.Pos);
                }
                else
                {
                    // Filet de securite : aucun ennemi ne peut rester sous l'arbre apres 2s
                    ForceAllRemainingEnemiesToRetreat(_activeClimbTree.Pos);
                }
            }
        }

        private void UpdateClimbingDownPhase(float dt)
        {
            _treeAnimTimer += dt;
            float t = Mathf.Clamp01(_treeAnimTimer / TreeClimbDownDuration);

            // Parabolic comical hop/slide down from canopy
            Vector2 pos = Vector2.Lerp(_treeStartPos, _treeDropTargetPos, t);
            float arc = Mathf.Sin(t * Mathf.PI) * 0.68f;
            float spin = (_treeDropTargetPos.x >= _activeClimbTree.Pos.x ? -1f : 1f) * t * 360f;

            // Stretch in mid-air, funny squash on landing
            float sx = t > 0.82f ? Mathf.Lerp(0.88f, 1.24f, (t - 0.82f) / 0.18f) : 0.88f;
            float sy = t > 0.82f ? Mathf.Lerp(1.16f, 0.78f, (t - 0.82f) / 0.18f) : 1.16f;

            _playerPos = Vector2.Lerp(_activeClimbTree.Pos, _treeDropTargetPos, t);
            _playerGo.transform.position = new Vector3(pos.x, pos.y + arc, 0f);
            _playerGo.transform.rotation = Quaternion.Euler(0f, 0f, spin);
            _playerGo.transform.localScale = new Vector3(sx, sy, 1f);

            _playerDir = 0;
            _playerMoving = false;
            _playerSr.sortingOrder = Mathf.RoundToInt(-_playerPos.y * 100f) + 6;
            RefreshPlayerSprite();
            UpdateAuraVisual(dt);

            if (t >= 1f)
            {
                _playerPos = _treeDropTargetPos;
                _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
                _playerGo.transform.rotation = Quaternion.identity;
                _playerGo.transform.localScale = Vector3.one;
                _playerSr.sortingOrder = Mathf.RoundToInt(-_playerPos.y * 100f);

                _fx?.SpawnFootstepDust(_playerPos + Vector2.up * 0.08f, new Color(0.82f, 0.78f, 0.90f, 0.75f));

                // Aucune invulnerabilite silencieuse a l'atterrissage
                _treeDropGraceTimer = 0f;
                _treeClimbPhase = TreeClimbPhase.Grounded;
                _activeClimbTree = null;
                _treeAnimTimer = 0f;
                _treePerchTimer = 0f;
                _treeTwoSecWolvesTriggered = false;
            }
        }
    }
}
