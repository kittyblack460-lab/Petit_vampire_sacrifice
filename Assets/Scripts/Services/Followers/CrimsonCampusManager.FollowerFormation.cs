using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // Une suiveuse est plus rapide que le joueur. Arrivee a moins de 0,16 de sa place,
        // elle s'arrete souvent une image sur quatre. Garder la marche entre ces petits pas
        // sans changer sa position de jeu, les collisions ou le placement de la meute.
        private struct FollowerPose
        {
            public Vector2 Position;
            public int View;
            public bool Walking => _hold > 0f;
            public int Direction => View == 2 ? 0 : View == 6 ? 1 : (View >= 3 && View <= 5 ? 2 : 3);
            private bool _ready;
            private float _hold, _turn;
            private int _pending;

            public void Advance(Vector2 position, Vector2 step, float dt)
            {
                if (!_ready || step.sqrMagnitude > 9f)
                {
                    Position = position;
                    _ready = true;
                    _turn = _hold = 0f;
                    if (step.sqrMagnitude > 9f) return;
                }
                // Lissage borne a la tolerance de la formation, sans retard apres un replacement.
                Vector2 lag = (Position - position) * Mathf.Exp(-dt * 28f);
                Position = lag.sqrMagnitude < 0.000001f ? position : position + Vector2.ClampMagnitude(lag, 0.16f);
                if (step.sqrMagnitude <= 0.000001f)
                {
                    _hold = Mathf.Max(0f, _hold - dt);
                    return;
                }

                int next = DirectionalArt.Facing(step, View, Walking);
                if (!Walking || next == View)
                {
                    View = next;
                    _turn = 0f;
                }
                else
                {
                    // Une correction d'evitement isolee ne doit pas retourner le personnage.
                    if (_pending != next) { _pending = next; _turn = 0f; }
                    _turn += Mathf.Min(dt, 0.033f);
                    if (_turn >= 0.045f) { View = next; _turn = 0f; }
                }
                _hold = 0.13f;
            }
        }

        private void CollectGirl(GirlEntity g, int roamingIndex, float heartDelay = 0f)
        {
            _roamingGirls.RemoveAt(roamingIndex);
            _state.girlCounts[g.Type.Index]++;
            _state.lifetimeGirls++;
            _audio.Play("woo");
            TriggerHapticGirlObtained();
            NotifyTutorialCharmed();
            NotifyMissionEvent(MissionEventType.GirlCharmed, 1.0);
            NotifyGirlCharmedForTreeWeakness(g);
            BloomCharmAura(g.Pos);
            AddCharmLight(g, heartDelay, 1f);

            if (!IsMorganaDuelActive())
            {
                _fx?.SpawnCharmBurst(g.Go.transform, g.Pos, 3, heartDelay);
            }
            SpawnFloatLabel(g.Pos + Vector2.up * 1.3f, GirlDiversity.GetCharmLabel(g.Type, g.Variant), GameCatalog.Hex("#fda4af"));

            if (_followers.Count < MaxVisibleFollowers)
            {
                g.Following = true;
                g.Mood.Follow = default;
                g.CharmProgress = 0f;
                g.LockedFeedbackCooldown = 0f;
                g.StuckTimer = 0f;
                g.NavForceTimer = 0f;
                g.LastProgressPos = g.Pos;
                g.SmoothMoveDir = Vector2.zero;
                g.BarBgSr.enabled = false;
                g.BarFillSr.enabled = false;
                g.HeartIndicatorSr.enabled = false;
                if (g.Sr != null) g.Sr.color = Color.white;
                RefreshGirlSprite(g, true, false);
                _followers.Add(g);
                if (g.IsTeddyBearGirl)
                    OnTeddyFollowerCollected(g);
            }
            else
            {
                if (g.IsTeddyBearGirl)
                    OnTeddyFollowerCollected(g);
                Destroy(g.Go);
            }
        }

        private Vector2 GetBlockSlotTarget(int index, int totalCount)
        {
            int remaining = index;
            int row = 0;
            float radius = PackFirstRowRadius;
            int rowCap = Mathf.FloorToInt(PackArcSpan * radius / PackSlotSpacing) + 1;
            while (remaining >= rowCap)
            {
                remaining -= rowCap;
                row++;
                radius = PackFirstRowRadius + row * PackRowSpacing;
                rowCap = Mathf.FloorToInt(PackArcSpan * radius / PackSlotSpacing) + 1;
            }

            int girlsBeforeRow = index - remaining;
            int countInRow = Mathf.Min(rowCap, Mathf.Max(1, totalCount - girlsBeforeRow));

            float backAngle = _facingAngle + Mathf.PI;
            float frac = countInRow == 1 ? 0f : (remaining / (float)(countInRow - 1)) - 0.5f;
            float angle = backAngle + frac * PackArcSpan;

            return _playerPos + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }

        private Vector2 GetVictoryHonorSlotTarget(int index, int totalCount)
        {
            // Royal Honor Semicircle: amphitheater arc south & flanking the player (-20 deg to -160 deg)
            // so the north castle/altar coronation stage remains completely unobstructed.
            const int innerCap = 14;
            const int outerCap = 20;

            int row;
            int slotInRow;
            int countInRow;
            float radius;

            if (index < innerCap)
            {
                row = 0;
                slotInRow = index;
                countInRow = Mathf.Min(innerCap, totalCount);
                radius = 4.5f;
            }
            else if (index < innerCap + outerCap)
            {
                row = 1;
                slotInRow = index - innerCap;
                countInRow = Mathf.Min(outerCap, Mathf.Max(1, totalCount - innerCap));
                radius = 6.2f;
            }
            else
            {
                int overflow = index - (innerCap + outerCap);
                row = 2 + (overflow / 24);
                slotInRow = overflow % 24;
                int rowStart = innerCap + outerCap + (row - 2) * 24;
                countInRow = Mathf.Min(24, Mathf.Max(1, totalCount - rowStart));
                radius = 6.2f + (row - 1) * 1.55f;
            }

            float angleDeg = countInRow <= 1
                ? -90f
                : Mathf.Lerp(-20f, -160f, slotInRow / (float)(countInRow - 1));
            float angleRad = angleDeg * Mathf.Deg2Rad;
            Vector2 pos = _playerPos + new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad)) * radius;
            pos.x = Mathf.Clamp(pos.x, WorldConfig.BorderPad + 0.8f, WorldConfig.WorldW - WorldConfig.BorderPad - 0.8f);
            pos.y = Mathf.Clamp(pos.y, WorldConfig.BorderPad + 0.8f, WorldConfig.WorldH - WorldConfig.BorderPad - 0.8f);
            return pos;
        }

        private void UpdateFollowersFormation(float dt)
        {
            if (IsAscensionAnimActive()) return;
            RefillVisiblePack(dt);
            int count = _followers.Count;
            if (count <= 0) return;

            UpdateEnemyNavFlowField();

            float followSpeed = GetPlayerSpeed() * 1.25f;
            bool playerInTree = IsPlayerInTree();
            bool victoryCeremony = IsVictorySequenceActive() || _morganaMode == MorganaMode.DuelDefeat;
            bool slowMoActive = IsSlowMoSuperActive();
            Vector2 treeCenter = playerInTree ? GetActiveClimbTreePos() : _playerPos;
            Vector2 anchorPos = playerInTree ? treeCenter : _playerPos;
            bool usePlayerFlow = !playerInTree && !victoryCeremony;
            int aStarBudget = 4;
            CrowdGrid grid = BeginCrowdGrid(_followers);

            for (int i = 0; i < count; i++)
            {
                GirlEntity f = _followers[i];
                Vector2 beforeMove = f.Pos;
                Vector2 rawSlot;
                if (playerInTree)
                {
                    // Courent dans tous les sens, desesperees autour de l'arbre en cherchant le vampire
                    float baseAng = (i / (float)Mathf.Max(1, count)) * Mathf.PI * 2f;
                    float franticSwing = Mathf.Sin(Time.time * (3.8f + (i % 3) * 0.7f) + f.Seed) * 1.45f;
                    float orbitAng = baseAng + franticSwing + Time.time * ((i % 2 == 0) ? 1.55f : -1.55f);
                    float rad = 1.65f + Mathf.Abs(Mathf.Sin(Time.time * 4.2f + f.Seed)) * 1.25f;
                    rawSlot = treeCenter + new Vector2(Mathf.Cos(orbitAng), Mathf.Sin(orbitAng)) * rad;
                }
                else if (victoryCeremony)
                {
                    rawSlot = GetVictoryHonorSlotTarget(i, count);
                }
                else
                {
                    rawSlot = GetBlockSlotTarget(i, count);
                }

                Vector2 slot = victoryCeremony
                    ? (IsPointBlocked(rawSlot.x, rawSlot.y, FollowerNavPad) ? FindSafeWalkablePos(rawSlot, FollowerNavPad) : rawSlot)
                    : ResolveSafeFollowerSlot(rawSlot, anchorPos, FollowerNavPad);

                Vector2 sep = CrowdSeparation(_followers, i, true, grid);
                Vector2 target = slot + sep;
                if (IsPointBlocked(target.x, target.y, FollowerNavPad))
                    target = slot;
                bool tooClose = false;
                if (usePlayerFlow)
                {
                    Vector2 clearTarget = KeepClearOfPlayer(f.Pos, target);
                    if (!IsPointBlocked(clearTarget.x, clearTarget.y, FollowerNavPad))
                        target = clearTarget;
                    tooClose = (f.Pos - _playerPos).sqrMagnitude < PackClearRadius * PackClearRadius;
                }

                Vector2 delta = target - f.Pos;
                float dist = delta.magnitude;
                float distToPlayer = Vector2.Distance(f.Pos, _playerPos);
                bool trappedInObstacle = IsPointBlocked(f.Pos.x, f.Pos.y, FollowerNavPad * 0.90f);

                if (dist > 0.16f || trappedInObstacle)
                {
                    bool allowAStar = !usePlayerFlow && aStarBudget > 0 && (f.NavForceTimer > 0f || dist > 2.4f);
                    Vector2 navDir;
                    bool isDetouring = false;
                    if (usePlayerFlow && distToPlayer < PackClearRadius + 1.2f)
                    {
                        // Pres du vampire, l'itineraire vers lui ramenerait la suiveuse sur lui
                        navDir = dist > 0.001f ? delta / dist : Vector2.right;
                        f.NavForceTimer = 0f;
                        float side = (((int)f.Seed) & 1) == 0 ? 1f : -1f;
                        if (TryAvoidImmediateObstacleAdaptive(f.Pos, navDir, FollowerNavPad, 0.8f, side, out Vector2 freeDir))
                            navDir = freeDir;
                    }
                    else
                    {
                        navDir = ComputeGirlNavigationDirection(
                            f,
                            target,
                            anchorPos,
                            usePlayerFlow,
                            allowAStar,
                            FollowerNavPad,
                            out isDetouring);
                    }
                    if (allowAStar && isDetouring)
                        aStarBudget--;

                    if (navDir.sqrMagnitude < 0.0004f)
                        navDir = dist > 0.001f ? (delta / dist) : Vector2.right;

                    // Garde une legere separation pendant les contournements sans jamais repousser dans un mur
                    if (isDetouring && sep.sqrMagnitude > 0.0004f)
                    {
                        Vector2 blended = navDir + sep * 0.25f;
                        if (blended.sqrMagnitude > 0.001f)
                        {
                            Vector2 candDir = blended.normalized;
                            if (IsProbeSegmentClear(f.Pos, candDir, 0.75f, FollowerNavPad))
                                navDir = candDir;
                        }
                    }

                    if (f.SmoothMoveDir.sqrMagnitude < 0.01f || Vector2.Dot(f.SmoothMoveDir, navDir) < 0.15f)
                    {
                        f.SmoothMoveDir = navDir;
                    }
                    else
                    {
                        Vector2 smoothed = Vector2.Lerp(f.SmoothMoveDir, navDir, Mathf.Min(1f, dt * 16f)).normalized;
                        f.SmoothMoveDir = IsProbeSegmentClear(f.Pos, smoothed, 0.70f, FollowerNavPad) ? smoothed : navDir;
                    }

                    float boost;
                    if (playerInTree)
                        boost = 1.42f;
                    else if (victoryCeremony)
                        boost = 1.45f;
                    else if (slowMoActive)
                        boost = 1.05f;
                    else if (tooClose)
                        boost = 1.55f; // libere vite l'espace autour du vampire
                    else if (isDetouring || dist > 3.0f || distToPlayer > 4.2f)
                    {
                        float lagT = Mathf.Clamp01((Mathf.Max(dist, distToPlayer) - 3.0f) / 8.0f);
                        boost = Mathf.Lerp(isDetouring ? 1.38f : 1.15f, 1.85f, lagT);
                    }
                    else
                    {
                        boost = 1.05f;
                    }

                    float moveSpeed = followSpeed * boost;
                    if (!isDetouring && !trappedInObstacle && dt > 0.0001f && dist < moveSpeed * dt)
                        moveSpeed = dist / dt;

                    Vector2 prevPos = f.Pos;
                    MoveGirlSafely(ref f.Pos, f.SmoothMoveDir, moveSpeed, dt, FollowerNavPad, usePlayerFlow, out bool movedAny);
                    UpdateGirlStuckTracker(f, prevPos, moveSpeed, dt, dist > 0.35f);

                    // Filet de securite uniquement si hors-ecran apres plusieurs Dashs : replacement garanti hors obstacle
                    if (usePlayerFlow && !slowMoActive && Vector2.Distance(f.Pos, _playerPos) > 22f)
                    {
                        f.Pos = ResolveSafeFollowerSlot(slot, _playerPos, FollowerNavPad);
                        f.LastProgressPos = f.Pos;
                        f.StuckTimer = 0f;
                        f.NavForceTimer = 0f;
                        f.SmoothMoveDir = Vector2.zero;
                        movedAny = true;
                    }

                    Vector2 actualDelta = f.Pos - prevPos;
                    bool moved = movedAny && actualDelta.sqrMagnitude > 0.000001f;
                    f.Moving = moved;
                    if (moved)
                    {
                        f.Dir = Mathf.Abs(actualDelta.x) > Mathf.Abs(actualDelta.y)
                            ? (actualDelta.x > 0f ? 3 : 2)
                            : (actualDelta.y > 0f ? 1 : 0);
                    }
                    else
                    {
                        f.Dir = Mathf.Abs(navDir.x) > Mathf.Abs(navDir.y)
                            ? (navDir.x > 0f ? 3 : 2)
                            : (navDir.y > 0f ? 1 : 0);
                    }
                }
                else
                {
                    f.Moving = false;
                    f.StuckTimer = 0f;
                    f.LastProgressPos = f.Pos;
                    f.SmoothMoveDir = Vector2.zero;
                    if (victoryCeremony)
                    {
                        Vector2 deltaToPlayer = _playerPos - f.Pos;
                        f.Dir = Mathf.Abs(deltaToPlayer.x) > Mathf.Abs(deltaToPlayer.y)
                            ? (deltaToPlayer.x > 0f ? 3 : 2)
                            : (deltaToPlayer.y > 0f ? 1 : 0);
                    }
                    else
                    {
                        f.Dir = _playerDir;
                    }
                }

                grid?.Move(i, f.Pos);
                bool walking = f.Moving;
                Vector2 drawn = f.Pos;
                if (usePlayerFlow)
                {
                    f.Mood.Follow.Advance(f.Pos, f.Pos - beforeMove, dt);
                    drawn = f.Mood.Follow.Position;
                    walking = f.Mood.Follow.Walking;
                    if (walking) f.Dir = f.Mood.Follow.Direction;
                }
                else f.Mood.Follow = default;
                if (walking)
                {
                    f.WalkTimer += dt * (playerInTree ? 15.5f : (victoryCeremony ? 11.0f : 9.5f));
                    f.Frame = Mathf.FloorToInt(f.WalkTimer) % 4;
                }
                f.Go.transform.position = drawn;
                float bob = playerInTree
                    ? Mathf.Abs(Mathf.Sin(Time.time * 14f + f.Seed)) * 0.11f
                    : (walking
                        ? Mathf.Abs(Mathf.Sin(f.WalkTimer * Mathf.PI * 0.5f)) * 0.055f
                        : (victoryCeremony
                            ? Mathf.Abs(Mathf.Sin(Time.time * 6.5f + f.Seed)) * 0.09f
                            : Mathf.Sin(Time.time * 3.5f + f.Seed) * 0.025f));
                f.Go.transform.localScale = GirlSquash(1f - bob * 0.45f, 1f + bob);
                Color tint = slowMoActive ? Color.Lerp(Color.white, new Color(1.0f, 0.88f, 0.54f, 1f), 0.30f) : Color.white;
                int order = ApplyCrowdClarity(f, Mathf.RoundToInt(-drawn.y * 100f), dt, ref tint);
                f.Sr.sortingOrder = order;
                RefreshGirlSprite(f, true, walking, usePlayerFlow ? dt : -1f);
                f.Sr.color = tint;

                // Pas de coeur au-dessus des tetes : ceux des yeux suffisent et la foule reste lisible
                if (f.IsTeddyBearGirl)
                    UpdateTeddyBearIndicatorVisual(f, order, dt);
            }
        }

        private void RebuildFollowersFromSave()
        {
            ClearList(_followers);
            int maxVis = MaxVisibleFollowers;
            int total = Mathf.Min(maxVis, GetTotalGirls());
            int added = 0;

            List<GirlArchetype> ordered = new List<GirlArchetype>(GameCatalog.GirlTypes);
            ordered.Sort((a, b) => b.ReqAllure != a.ReqAllure ? b.ReqAllure.CompareTo(a.ReqAllure) : b.Index.CompareTo(a.Index));

            for (int t = 0; t < ordered.Count; t++)
            {
                GirlArchetype type = ordered[t];
                int c = type.Index < _state.girlCounts.Length ? _state.girlCounts[type.Index] : 0;
                for (int i = 0; i < c && added < maxVis; i++)
                {
                    Vector2 slot = FindSafeWalkablePos(GetBlockSlotTarget(added, total), FollowerNavPad);
                    int diverseVar = GirlDiversity.PickDiverseVariant(added + type.Index * 3);
                    _followers.Add(CreateGirlEntity(type, slot, true, diverseVar));
                    added++;
                }
            }
        }
    }
}
