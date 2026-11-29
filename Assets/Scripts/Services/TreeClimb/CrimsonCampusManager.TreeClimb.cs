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
            if (_paused || _drawerOpen || _mysteryModalOpen || _showConfirmModal || _showVictoryOverlay || _isDead)
                return false;

            bool pressInteract = Input.GetKeyDown(KeyCode.E) || PadDown(PadButton.A);
            bool pressClimbKey = Input.GetKeyDown(KeyCode.C);
            bool pressSpace = Input.GetKeyDown(KeyCode.Space);

            if (_treeClimbPhase == TreeClimbPhase.Grounded)
            {
                if (_dashTimer > 0f) return false;

                ClimbableTreeNode nearest = FindNearestClimbableTree(_playerPos, TreeClimbInteractRadius, out _);
                if (nearest == null) return false;

                bool canClimb = (HasAnyActiveEnemy() && pressInteract) || pressClimbKey;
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
            _playerMoving = true;
            _playerDir = 1; // Face au tronc

            TelemetryOnTreeClimbed();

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

                _treeDropGraceTimer = 0.35f;
                _treeClimbPhase = TreeClimbPhase.Grounded;
                _activeClimbTree = null;
                _treeAnimTimer = 0f;
                _treePerchTimer = 0f;
                _treeTwoSecWolvesTriggered = false;
            }
        }

        // =====================================================================
        // ANNEAUX DE REFUGE, SECOUSSES & PARTICULES FEUILLES / SUEUR
        // =====================================================================
        private void UpdateClimbableTreeRings()
        {
            bool showRings = !_isDead
                && !_showVictoryOverlay
                && _treeClimbPhase == TreeClimbPhase.Grounded
                && HasAnyActiveEnemy();

            ClimbableTreeNode nearest = showRings ? FindNearestClimbableTree(_playerPos, 18f, out _) : null;

            for (int i = 0; i < _climbableTrees.Count; i++)
            {
                ClimbableTreeNode node = _climbableTrees[i];
                if (node.RingSr == null) continue;

                if (!showRings)
                {
                    if (node.RingSr.enabled) node.RingSr.enabled = false;
                    continue;
                }

                float dist = Vector2.Distance(_playerPos, node.Pos);
                if (dist > 18f)
                {
                    node.RingSr.enabled = false;
                    continue;
                }

                node.RingSr.enabled = true;
                bool isNearest = node == nearest;
                bool inRange = dist <= TreeClimbInteractRadius;

                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * (inRange ? 7.5f : 3.8f) + node.Index * 0.7f);
                float alpha = inRange
                    ? Mathf.Lerp(0.75f, 1.0f, pulse)
                    : (isNearest ? Mathf.Lerp(0.45f, 0.78f, pulse) : Mathf.Lerp(0.18f, 0.36f, pulse));
                float scale = inRange
                    ? (1.22f + 0.12f * pulse)
                    : (isNearest ? (1.14f + 0.08f * pulse) : 1.05f);

                Color c = inRange ? GameCatalog.Hex("#a7f3d0") : GameCatalog.Hex("#34d399");
                c.a = alpha;
                node.RingSr.color = c;
                node.RingSr.transform.localScale = new Vector3(scale, scale, 1f);
            }
        }

        private void UpdateClimbableTreeShakes(float dt)
        {
            for (int i = 0; i < _climbableTrees.Count; i++)
            {
                ClimbableTreeNode node = _climbableTrees[i];
                if (node.ShakeTimer <= 0f || node.TreeTransform == null) continue;

                node.ShakeTimer = Mathf.Max(0f, node.ShakeTimer - dt);
                if (node.ShakeTimer <= 0f)
                {
                    node.TreeTransform.position = new Vector3(node.Pos.x, node.Pos.y, 0f);
                    node.TreeTransform.rotation = Quaternion.identity;
                }
                else
                {
                    float decay = Mathf.Clamp01(node.ShakeTimer / 0.35f);
                    float ox = Mathf.Sin(Time.time * 52f + node.Index) * node.ShakeIntensity * decay;
                    float tilt = Mathf.Cos(Time.time * 46f + node.Index) * (node.ShakeIntensity * 26f) * decay;
                    node.TreeTransform.position = new Vector3(node.Pos.x + ox, node.Pos.y, 0f);
                    node.TreeTransform.rotation = Quaternion.Euler(0f, 0f, tilt);
                }
            }
        }

        private void ShakeClimbableTree(ClimbableTreeNode node, float duration, float intensity)
        {
            if (node == null) return;
            node.ShakeTimer = Mathf.Max(node.ShakeTimer, duration);
            node.ShakeIntensity = Mathf.Max(node.ShakeIntensity, intensity);
        }

        private void EnsureTreeSweatSprite()
        {
            if (_treeSweatSr != null || _playerGo == null) return;
            GameObject sweatGo = new GameObject("PlayerTreeSweat");
            sweatGo.transform.SetParent(_playerGo.transform, false);
            sweatGo.transform.localPosition = new Vector3(-0.35f, 0.88f, 0f);
            _treeSweatSr = sweatGo.AddComponent<SpriteRenderer>();
            _treeSweatSr.sprite = TreeClimbVisuals.GetSweatDropSprite();
            _treeSweatSr.enabled = false;
        }

        private void SpawnTreeLeafBurst(Vector2 origin, int count)
        {
            for (int i = 0; i < count; i++)
            {
                GameObject go = new GameObject("TreeLeafFx");
                go.transform.position = new Vector3(origin.x, origin.y, 0f);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = TreeClimbVisuals.GetLeafParticleSprite(UnityEngine.Random.Range(0, 4));
                sr.sortingOrder = 5200;

                float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float spd = UnityEngine.Random.Range(1.2f, 3.2f);
                Vector2 vel = new Vector2(Mathf.Cos(ang) * spd, Mathf.Abs(Mathf.Sin(ang)) * spd * 0.75f + 0.6f);

                _treeFxParticles.Add(new TreeFxParticle
                {
                    Go = go,
                    Sr = sr,
                    Pos = origin + UnityEngine.Random.insideUnitCircle * 0.35f,
                    Vel = vel,
                    Gravity = -2.4f,
                    SpinSpeed = UnityEngine.Random.Range(-280f, 280f),
                    Elapsed = 0f,
                    Duration = UnityEngine.Random.Range(0.55f, 0.95f),
                    BaseScale = UnityEngine.Random.Range(0.75f, 1.2f),
                    SwayPhase = UnityEngine.Random.Range(0f, 6.28f),
                    IsLeaf = true
                });
            }
        }

        private void SpawnSweatDropParticle(Vector2 origin)
        {
            GameObject go = new GameObject("TreeSweatFx");
            go.transform.position = new Vector3(origin.x, origin.y, 0f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = TreeClimbVisuals.GetSweatDropSprite();
            sr.sortingOrder = 5250;

            float dirX = UnityEngine.Random.value < 0.5f ? -1f : 1f;
            _treeFxParticles.Add(new TreeFxParticle
            {
                Go = go,
                Sr = sr,
                Pos = origin,
                Vel = new Vector2(dirX * UnityEngine.Random.Range(1.1f, 2.0f), UnityEngine.Random.Range(1.5f, 2.3f)),
                Gravity = -7.5f,
                SpinSpeed = -dirX * 160f,
                Elapsed = 0f,
                Duration = 0.42f,
                BaseScale = 0.85f,
                SwayPhase = 0f,
                IsLeaf = false
            });
        }

        private void UpdateTreeFxParticles(float dt)
        {
            for (int i = _treeFxParticles.Count - 1; i >= 0; i--)
            {
                TreeFxParticle p = _treeFxParticles[i];
                p.Elapsed += dt;
                if (p.Elapsed >= p.Duration || p.Go == null)
                {
                    if (p.Go != null) Destroy(p.Go);
                    _treeFxParticles.RemoveAt(i);
                    continue;
                }

                float t = p.Elapsed / p.Duration;
                p.Vel.y += p.Gravity * dt;
                if (p.IsLeaf)
                {
                    p.Vel.x *= Mathf.Max(0f, 1f - dt * 1.8f);
                    p.Vel.y = Mathf.Max(p.Vel.y, -1.6f);
                }

                p.Pos += p.Vel * dt;
                float sway = p.IsLeaf ? Mathf.Sin(p.Elapsed * 9f + p.SwayPhase) * 0.08f : 0f;
                p.Go.transform.position = new Vector3(p.Pos.x + sway, p.Pos.y, 0f);
                p.Go.transform.Rotate(0f, 0f, p.SpinSpeed * dt);
                float sc = p.BaseScale * (1f - t * 0.35f);
                p.Go.transform.localScale = new Vector3(sc, sc, 1f);
                p.Sr.color = new Color(1f, 1f, 1f, t < 0.65f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.65f) / 0.35f));
            }
        }

        private void ClearTreeFxParticles()
        {
            for (int i = 0; i < _treeFxParticles.Count; i++)
            {
                if (_treeFxParticles[i].Go != null)
                    Destroy(_treeFxParticles[i].Go);
            }
            _treeFxParticles.Clear();
        }

        // =====================================================================
        // UTILITAIRES POSITIONNEMENT ARBRE / DESCENTE
        // =====================================================================
        private ClimbableTreeNode FindNearestClimbableTree(Vector2 origin, float maxDist, out float bestDist)
        {
            bestDist = maxDist;
            ClimbableTreeNode best = null;
            for (int i = 0; i < _climbableTrees.Count; i++)
            {
                ClimbableTreeNode node = _climbableTrees[i];
                float d = Vector2.Distance(origin, node.Pos);
                if (d <= bestDist)
                {
                    bestDist = d;
                    best = node;
                }
            }
            return best;
        }

        private Vector2 ChooseSafeTreeDropPos(Vector2 treePos)
        {
            bool hasActiveEnemy = false;
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e != null && !IsEnemyTreeRetreating(e))
                {
                    hasActiveEnemy = true;
                    break;
                }
            }

            Vector2 moveDir = ReadKeyboardDirection();
            Vector2 bestPos = treePos + new Vector2(0f, -1.35f);
            float bestScore = -9999f;

            const int samples = 12;
            const float dropDist = 1.35f;
            for (int i = 0; i < samples; i++)
            {
                float ang = (i / (float)samples) * Mathf.PI * 2f;
                Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                Vector2 cand = treePos + dir * dropDist;
                if (IsPointBlocked(cand.x, cand.y, 0.55f))
                    continue;

                float score = 0f;
                if (hasActiveEnemy)
                {
                    float minEnemyDist = float.MaxValue;
                    for (int j = 0; j < _enemies.Count; j++)
                    {
                        EnemyEntity e = _enemies[j];
                        if (e == null || IsEnemyTreeRetreating(e)) continue;
                        float d = Vector2.Distance(cand, e.Pos);
                        if (d < minEnemyDist) minEnemyDist = d;
                    }
                    if (minEnemyDist < float.MaxValue)
                        score += Mathf.Min(minEnemyDist, 14f) * 2.2f;
                }
                if (moveDir.sqrMagnitude > 0.04f)
                    score += Vector2.Dot(dir, moveDir.normalized) * 1.6f;
                // Legere preference pour le cote sud (lisible devant le tronc)
                score += dir.y < 0f ? 0.35f : 0f;

                if (score > bestScore)
                {
                    bestScore = score;
                    bestPos = cand;
                }
            }

            return bestPos;
        }

        // =====================================================================
        // HUD MONDE & JAUGE D'AFFAIBLISSEMENT
        // =====================================================================
        private void DrawTreeClimbHud()
        {
            if (_isDead || _showVictoryOverlay || _cam == null) return;

            if (_treeClimbPhase == TreeClimbPhase.Grounded && HasAnyActiveEnemy())
            {
                DrawTreeClimbPrompt();
            }
            else if (_treeClimbPhase == TreeClimbPhase.Perched && _activeClimbTree != null)
            {
                DrawTreePerchedCountdownHud();
            }

            if (IsPlayerTreeWeakened())
            {
                DrawTreeWeaknessWarningPill();
            }
        }

        private void DrawTreeClimbPrompt()
        {
            ClimbableTreeNode nearest = FindNearestClimbableTree(_playerPos, TreeClimbInteractRadius, out _);
            if (nearest == null) return;

            Vector3 worldAnchor = new Vector3(nearest.Pos.x, nearest.Pos.y + 2.65f, 0f);
            Vector3 sp = _cam.WorldToScreenPoint(worldAnchor);
            if (sp.z <= 0f) return;

            Vector2 uiPt = WorldToUiPoint(worldAnchor);
            float pulse = 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 8f);
            string prompt = CrimsonLoc.Pick("[E / A] GRIMPER !", "[E / A] CLIMB!", "[E / A] SUBIR AL ARBOL!");

            float w = 186f;
            float h = 28f;
            Rect r = new Rect(uiPt.x - w * 0.5f, uiPt.y - h * 0.5f, w, h);

            Color prev = GUI.color;
            GUI.color = new Color(0.06f, 0.14f, 0.12f, 0.92f);
            GUI.Box(r, GUIContent.none, _cardStyle);

            Color border = Color.Lerp(GameCatalog.Hex("#34d399"), GameCatalog.Hex("#fde047"), pulse * 0.55f);
            GUI.color = border;
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, 2f), _whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.yMax - 2f, r.width, 2f), _whiteTex);

            Sprite gripSpr = TreeClimbVisuals.GetClimbGripIconSprite();
            if (gripSpr != null && gripSpr.texture != null)
            {
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(r.x + 8f, r.y + 5f, 18f, 18f), gripSpr.texture);
            }

            GUI.color = Color.Lerp(GameCatalog.Hex("#a7f3d0"), Color.white, 0.45f * pulse);
            GUI.Label(new Rect(r.x + 28f, r.y + 3f, r.width - 34f, r.height - 6f), prompt, _centerBoldStyle);
            GUI.color = prev;
        }

        private void DrawTreePerchedCountdownHud()
        {
            Vector3 worldAnchor = new Vector3(_activeClimbTree.Pos.x, _activeClimbTree.Pos.y + TreeCanopyOffsetY + 1.45f, 0f);
            Vector3 sp = _cam.WorldToScreenPoint(worldAnchor);
            if (sp.z <= 0f) return;

            Vector2 uiPt = WorldToUiPoint(worldAnchor);
            float frac = Mathf.Clamp01(_treePerchTimer / TreePerchLimitSeconds);
            bool hasFollowers = _followers != null && _followers.Count > 0;

            float w = 226f;
            float h = hasFollowers ? 52f : 38f;
            Rect r = new Rect(uiPt.x - w * 0.5f, uiPt.y - h, w, h);

            Color prev = GUI.color;
            GUI.color = new Color(0.07f, 0.03f, 0.10f, 0.92f);
            GUI.Box(r, GUIContent.none, _cardStyle);

            // Barre de decompte 0.0s -> 2.0s
            Rect barBg = new Rect(r.x + 10f, r.y + 8f, r.width - 20f, 11f);
            GUI.color = new Color(0.14f, 0.08f, 0.18f, 0.95f);
            GUI.DrawTexture(barBg, _whiteTex);

            Color fillCol = _treeTwoSecWolvesTriggered
                ? GameCatalog.Hex("#34d399")
                : (frac < 0.55f
                    ? Color.Lerp(GameCatalog.Hex("#34d399"), GameCatalog.Hex("#fde047"), frac / 0.55f)
                    : Color.Lerp(GameCatalog.Hex("#fde047"), GameCatalog.Hex("#ef1d42"), (frac - 0.55f) / 0.45f));
            GUI.color = fillCol;
            GUI.DrawTexture(new Rect(barBg.x + 1f, barBg.y + 1f, (barBg.width - 2f) * frac, barBg.height - 2f), _whiteTex);

            string timerTxt = _treeTwoSecWolvesTriggered
                ? CrimsonLoc.Pick("Ennemis & filles partis !", "Enemies & girls left!", "Enemigos y chicas se fueron!")
                : $"{Mathf.Min(_treePerchTimer, TreePerchLimitSeconds):0.0}s / {TreePerchLimitSeconds:0.0}s";
            GUI.color = Color.white;
            GUI.Label(new Rect(barBg.x, barBg.y - 2f, barBg.width, barBg.height + 4f), timerTxt, _keyStyle);

            float nextY = barBg.yMax + 3f;
            if (hasFollowers && !_treeTwoSecWolvesTriggered)
            {
                float warnPulse = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 11f);
                GUI.color = Color.Lerp(GameCatalog.Hex("#ff4563"), GameCatalog.Hex("#fde047"), warnPulse * 0.4f);
                string warnTxt = CrimsonLoc.Pick(
                    "2s: ennemis & filles partent !",
                    "2s: enemies & girls leave!",
                    "2s: enemigos y chicas se van!");
                GUI.Label(new Rect(r.x + 6f, nextY, r.width - 12f, 15f), warnTxt, _keyStyle);
                nextY += 15f;
            }

            GUI.color = GameCatalog.Hex("#d4b4be");
            string dropTxt = CrimsonLoc.Pick("[E / A] DESCENDRE", "[E / A] DROP", "[E / A] BAJAR");
            GUI.Label(new Rect(r.x + 6f, nextY, r.width - 12f, 16f), dropTxt, _keyStyle);
            GUI.color = prev;
        }

        private void DrawTreeWeaknessWarningPill()
        {
            int remaining = GetTreeWeaknessGirlsRemaining();
            int total = Mathf.Max(1, GetTreeWeaknessGirlsTotal());
            int pct = Mathf.RoundToInt(Mathf.Clamp01(GetTreeWeaknessLevel()) * 100f);

            float shopW = GetDrawerWidth();
            float cx = Mathf.Lerp(UiW * 0.5f, (UiW - shopW) * 0.5f, EaseOutCubic(_drawerAnimT));
            float y = GetTopCenterBelowTimerY() + 68f;

            float pulse = 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 6.5f);
            float w = 276f;
            float h = 28f;
            Rect r = new Rect(cx - w * 0.5f, y, w, h);

            Color prev = GUI.color;
            GUI.color = new Color(0.18f, 0.04f, 0.10f, 0.94f);
            GUI.Box(r, GUIContent.none, _alertBannerStyle);

            Color accent = Color.Lerp(GameCatalog.Hex("#fb923c"), GameCatalog.Hex("#ff4563"), pulse);
            GUI.color = accent;
            GUI.DrawTexture(new Rect(r.x + 2f, r.y + 2f, 3f, r.height - 4f), _whiteTex);
            GUI.DrawTexture(new Rect(r.x + 2f, r.yMax - 2f, r.width - 4f, 2f), _whiteTex);

            Sprite bangSpr = TreeClimbVisuals.GetPanicExclamationSprite();
            if (bangSpr != null && bangSpr.texture != null)
            {
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(r.x + 9f, r.y + 5f, 13f, 17f), bangSpr.texture);
            }

            string label = CrimsonLoc.Pick(
                $"AFFAIBLI (-{pct}%) : retrouve {remaining}/{total} filles",
                $"WEAKENED (-{pct}%): find {remaining}/{total} girls",
                $"DEBILITADO (-{pct}%): busca {remaining}/{total} chicas");

            GUI.color = Color.Lerp(GameCatalog.Hex("#fde047"), Color.white, 0.35f * pulse);
            GUI.Label(new Rect(r.x + 26f, r.y + 4f, r.width - 32f, r.height - 8f), label, _keyStyle);
            GUI.color = prev;
        }
    }
}
