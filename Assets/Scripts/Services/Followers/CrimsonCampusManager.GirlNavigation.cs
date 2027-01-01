using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // NAVIGATION INTELLIGENTE DES ETUDIANTES (CONTOURNEMENT & ANTI-TRAVERSEE)
        // =====================================================================
        private const float FollowerNavPad = 0.50f;
        private const float RoamingGirlNavPad = 0.54f;
        private const float GirlMoveMaxSubStep = 0.28f;

        private static readonly float[] GirlSlotPullbackFracs = { 0.78f, 0.58f, 0.38f };
        private static readonly float[] GirlSlotSearchAnglesDeg = { 28f, -28f, 56f, -56f, 88f, -88f, 122f, -122f, 156f, -156f, 180f };
        private static readonly float[] GirlAvoidAnglesDeg = { 28f, 56f, 86f, 118f, 150f };

        /// <summary>
        /// Ensures a follower's formation slot never lies inside an obstacle or across a wall
        /// from the player/anchor, keeping the pack cohesive without snagging on props or buildings.
        /// </summary>
        private Vector2 ResolveSafeFollowerSlot(Vector2 rawSlot, Vector2 anchorPos, float pad)
        {
            float losPad = pad * 0.85f;
            if (IsPointBlocked(anchorPos.x, anchorPos.y, losPad))
            {
                return IsPointBlocked(rawSlot.x, rawSlot.y, pad)
                    ? FindSafeWalkablePos(rawSlot, pad)
                    : rawSlot;
            }

            if (!IsPointBlocked(rawSlot.x, rawSlot.y, pad) &&
                HasClearLineOfSight(anchorPos, rawSlot, losPad))
            {
                return rawSlot;
            }

            Vector2 fromAnchor = rawSlot - anchorPos;
            float rawDist = fromAnchor.magnitude;
            if (rawDist > 0.35f)
            {
                Vector2 dir = fromAnchor / rawDist;

                // 1. Pull slot closer to the anchor on the same angle so the pack compresses smoothly near walls
                for (int i = 0; i < GirlSlotPullbackFracs.Length; i++)
                {
                    Vector2 cand = anchorPos + dir * (rawDist * GirlSlotPullbackFracs[i]);
                    if (!IsPointBlocked(cand.x, cand.y, pad) &&
                        HasClearLineOfSight(anchorPos, cand, losPad))
                    {
                        return cand;
                    }
                }

                // 2. Fan around the anchor at a compact radius to find open ground on the player's side
                float compactDist = Mathf.Clamp(rawDist, 1.45f, 2.75f);
                for (int i = 0; i < GirlSlotSearchAnglesDeg.Length; i++)
                {
                    Vector2 rotDir = RotateVec2(dir, GirlSlotSearchAnglesDeg[i]);
                    Vector2 cand = anchorPos + rotDir * compactDist;
                    if (!IsPointBlocked(cand.x, cand.y, pad) &&
                        HasClearLineOfSight(anchorPos, cand, losPad))
                    {
                        return cand;
                    }
                }

                // 3. Tight ring fallback (narrow corridors / alleys)
                for (int i = 0; i < GirlSlotSearchAnglesDeg.Length; i++)
                {
                    Vector2 rotDir = RotateVec2(dir, GirlSlotSearchAnglesDeg[i]);
                    Vector2 cand = anchorPos + rotDir * 1.35f;
                    if (!IsPointBlocked(cand.x, cand.y, pad) &&
                        HasClearLineOfSight(anchorPos, cand, losPad))
                    {
                        return cand;
                    }
                }
            }

            return FindSafeWalkablePos(anchorPos, pad);
        }

        /// <summary>
        /// Computes an obstacle-aware steering vector for a girl (follower or attracted student):
        /// walks directly when the line of sight is clear, and smoothly detours via Flow Field / A*
        /// or local tangent probing whenever a building, hedge, pond, balustrade, tree, or prop is in the way.
        /// </summary>
        private Vector2 ComputeGirlNavigationDirection(
            GirlEntity g,
            Vector2 desiredTarget,
            Vector2 anchorPos,
            bool usePlayerFlowField,
            bool allowAStar,
            float pad,
            out bool isDetouring)
        {
            isDetouring = false;
            Vector2 toTarget = desiredTarget - g.Pos;
            float dist = toTarget.magnitude;
            if (dist < 0.0004f)
                return Vector2.zero;

            Vector2 dirToTarget = toTarget / dist;
            float preferredSide = (((int)g.Seed) & 1) == 0 ? 1f : -1f;
            bool forceNav = g.NavForceTimer > 0f;

            // Fast path: unobstructed straight line to target and no obstacle grazing immediately ahead
            if (!forceNav)
            {
                bool directLos = dist <= 0.45f || HasClearLineOfSight(g.Pos, desiredTarget, pad);
                if (directLos)
                {
                    float probeDist = Mathf.Min(1.25f, dist);
                    Vector2 probePt = g.Pos + dirToTarget * probeDist;
                    if (!IsPointBlocked(probePt.x, probePt.y, pad) &&
                        HasClearLineOfSight(g.Pos, probePt, pad))
                    {
                        return dirToTarget;
                    }
                }
            }

            // Local obstacle between girl and nearby slot, while anchor (player) is directly visible:
            // try a clean local detour around the single prop/tree first before falling back to flow field.
            if (usePlayerFlowField && !forceNav && dist <= 3.6f &&
                HasClearLineOfSight(g.Pos, anchorPos, pad))
            {
                if (TryAvoidImmediateObstacleAdaptive(g.Pos, dirToTarget, pad, Mathf.Min(1.35f, dist), preferredSide, out Vector2 localDir) &&
                    Vector2.Dot(localDir, dirToTarget) > 0.15f)
                {
                    isDetouring = true;
                    return localDir;
                }
            }

            // Full CampusNavGrid routing (Flow Field toward player = O(1) for all 65 followers!)
            if (_navGrid.IsBuilt)
            {
                if (usePlayerFlowField)
                {
                    if (_navGrid.TryGetFlowDirection(g.Pos, anchorPos, NavigationCollision, pad, out Vector2 flowDir))
                    {
                        isDetouring = true;
                        Vector2 ahead = g.Pos + flowDir * 0.85f;
                        if (IsPointBlocked(ahead.x, ahead.y, pad) &&
                            TryAvoidImmediateObstacleAdaptive(g.Pos, flowDir, pad, 1.05f, preferredSide, out Vector2 nudged))
                        {
                            return nudged;
                        }
                        return flowDir;
                    }
                }
                else
                {
                    if (allowAStar && _navGrid.TryFindPathDirection(g.Pos, desiredTarget, NavigationCollision, pad, out Vector2 pathDir))
                    {
                        isDetouring = true;
                        return pathDir;
                    }
                    if (dist > 5.0f && _navGrid.TryGetFlowDirection(g.Pos, _playerPos, NavigationCollision, pad, out Vector2 flowFallback))
                    {
                        isDetouring = true;
                        return flowFallback;
                    }
                }
            }

            if (TryAvoidImmediateObstacleAdaptive(g.Pos, dirToTarget, pad, Mathf.Min(1.35f, Mathf.Max(0.75f, dist)), preferredSide, out Vector2 avoidDir))
            {
                isDetouring = true;
                return avoidDir;
            }

            isDetouring = true;
            return dirToTarget;
        }

        /// <summary>
        /// Probes angled escape directions around an immediate obstacle, checking both midpoint
        /// and endpoint so thin walls/balustrades/props cannot be skipped by the lookahead ray.
        /// </summary>
        private bool TryAvoidImmediateObstacleAdaptive(
            Vector2 from,
            Vector2 desiredDir,
            float pad,
            float probeDist,
            float preferredSide,
            out Vector2 clearDir)
        {
            clearDir = desiredDir;
            if (desiredDir.sqrMagnitude < 0.0004f)
                return false;

            Vector2 norm = desiredDir.normalized;
            float dist = Mathf.Max(0.65f, probeDist);

            if (IsProbeSegmentClear(from, norm, dist, pad))
            {
                clearDir = norm;
                return true;
            }

            for (int i = 0; i < GirlAvoidAnglesDeg.Length; i++)
            {
                float a = GirlAvoidAnglesDeg[i];
                Vector2 first = RotateVec2(norm, a * preferredSide);
                if (IsProbeSegmentClear(from, first, dist, pad))
                {
                    clearDir = first;
                    return true;
                }

                Vector2 second = RotateVec2(norm, -a * preferredSide);
                if (IsProbeSegmentClear(from, second, dist, pad))
                {
                    clearDir = second;
                    return true;
                }
            }

            return false;
        }

        private bool IsProbeSegmentClear(Vector2 from, Vector2 normDir, float dist, float pad)
        {
            Vector2 mid = from + normDir * (dist * 0.5f);
            if (IsPointBlocked(mid.x, mid.y, pad)) return false;
            Vector2 end = from + normDir * dist;
            if (IsPointBlocked(end.x, end.y, pad)) return false;
            return true;
        }

        /// <summary>
        /// Sub-stepped obstacle-respecting movement with full-speed tangent sliding and rescue
        /// if an entity ever starts inside a blocked boundary. Sub-stepping (&lt;= 0.28u per step)
        /// makes tunneling through thin walls, balustrades, trees, or props impossible.
        /// </summary>
        private void MoveGirlSafely(
            ref Vector2 pos,
            Vector2 moveDir,
            float speed,
            float dt,
            float pad,
            bool usePlayerFlowSlide,
            out bool movedAny)
        {
            movedAny = false;
            if (speed <= 0.0001f || dt <= 0f || moveDir.sqrMagnitude < 0.0001f)
                return;

            Vector2 dir = moveDir.normalized;
            float totalDist = speed * dt;

            // Rescue smoothly if somehow currently overlapping a blocked obstacle zone
            if (IsPointBlocked(pos.x, pos.y, pad * 0.90f))
            {
                Vector2 rescueTarget = pos;
                bool hasRescue = _navGrid.IsBuilt && _navGrid.TryGetNearestWalkableWorldPos(pos, 5, out rescueTarget);
                if (!hasRescue)
                    rescueTarget = FindSafeWalkablePos(pos, pad);

                Vector2 outVec = rescueTarget - pos;
                if (outVec.sqrMagnitude > 0.0004f)
                {
                    float rescueStep = Mathf.Min(Mathf.Max(totalDist * 1.25f, 0.35f), outVec.magnitude);
                    pos += outVec.normalized * rescueStep;
                    movedAny = true;
                    return;
                }
            }

            int subSteps = Mathf.Clamp(Mathf.CeilToInt(totalDist / GirlMoveMaxSubStep), 1, 16);
            float step = totalDist / subSteps;

            for (int s = 0; s < subSteps; s++)
            {
                float nx = pos.x + dir.x * step;
                float ny = pos.y + dir.y * step;

                // Fast path: unobstructed full sub-step
                if (!IsPointBlocked(nx, ny, pad))
                {
                    pos.x = nx;
                    pos.y = ny;
                    movedAny = true;
                    continue;
                }

                bool stepMovedX = false;
                bool stepMovedY = false;
                if (!IsPointBlocked(nx, pos.y, pad))
                {
                    pos.x = nx;
                    stepMovedX = true;
                }
                if (!IsPointBlocked(pos.x, ny, pad))
                {
                    pos.y = ny;
                    stepMovedY = true;
                }

                // Full-speed tangent slide along obstacle faces so girls round corners fluidly
                if (!stepMovedX && Mathf.Abs(dir.x) > 0.12f && (!stepMovedY || Mathf.Abs(dir.y) < 0.35f))
                {
                    float signY = Mathf.Abs(dir.y) > 0.08f
                        ? Mathf.Sign(dir.y)
                        : PickGirlSlideSign(pos, false, pad, usePlayerFlowSlide);
                    float remain = step * (1f - (stepMovedY ? Mathf.Abs(dir.y) : 0f));
                    float slideY = pos.y + signY * remain;
                    if (!IsPointBlocked(pos.x, slideY, pad))
                    {
                        pos.y = slideY;
                        stepMovedY = true;
                    }
                }
                else if (!stepMovedY && Mathf.Abs(dir.y) > 0.12f && (!stepMovedX || Mathf.Abs(dir.x) < 0.35f))
                {
                    float signX = Mathf.Abs(dir.x) > 0.08f
                        ? Mathf.Sign(dir.x)
                        : PickGirlSlideSign(pos, true, pad, usePlayerFlowSlide);
                    float remain = step * (1f - (stepMovedX ? Mathf.Abs(dir.x) : 0f));
                    float slideX = pos.x + signX * remain;
                    if (!IsPointBlocked(slideX, pos.y, pad))
                    {
                        pos.x = slideX;
                        stepMovedX = true;
                    }
                }

                if (stepMovedX || stepMovedY)
                {
                    movedAny = true;
                }
                else
                {
                    break;
                }
            }
        }

        private float PickGirlSlideSign(Vector2 pos, bool horizontal, float pad, bool usePlayerFlowSlide)
        {
            if (usePlayerFlowSlide && _navGrid.IsBuilt &&
                _navGrid.TryGetFlowDirection(pos, _playerPos, NavigationCollision, pad, out Vector2 flowDir))
            {
                float comp = horizontal ? flowDir.x : flowDir.y;
                if (Mathf.Abs(comp) > 0.08f)
                    return Mathf.Sign(comp);
            }

            for (float d = 0.8f; d <= 4.8f; d += 0.8f)
            {
                bool posFree = horizontal
                    ? !IsPointBlocked(pos.x + d, pos.y, pad)
                    : !IsPointBlocked(pos.x, pos.y + d, pad);
                bool negFree = horizontal
                    ? !IsPointBlocked(pos.x - d, pos.y, pad)
                    : !IsPointBlocked(pos.x, pos.y - d, pad);
                if (posFree && !negFree) return 1f;
                if (negFree && !posFree) return -1f;
            }

            return 1f;
        }

        private void UpdateGirlStuckTracker(GirlEntity g, Vector2 prevPos, float speed, float dt, bool shouldBeMoving)
        {
            if (g.NavForceTimer > 0f)
                g.NavForceTimer = Mathf.Max(0f, g.NavForceTimer - dt);

            if (!shouldBeMoving || speed < 0.6f || dt <= 0.0001f)
            {
                g.StuckTimer = 0f;
                g.LastProgressPos = g.Pos;
                return;
            }

            if (g.LastProgressPos.sqrMagnitude < 0.01f)
                g.LastProgressPos = prevPos;

            float progressed = Vector2.Distance(g.Pos, g.LastProgressPos);
            float expectedMin = Mathf.Max(0.18f, speed * 0.12f);
            if (progressed >= expectedMin)
            {
                g.LastProgressPos = g.Pos;
                g.StuckTimer = 0f;
            }
            else
            {
                g.StuckTimer += dt;
                if (g.StuckTimer >= 0.22f)
                {
                    g.NavForceTimer = 0.75f;
                    g.StuckTimer = 0f;
                    g.LastProgressPos = g.Pos;
                }
            }
        }
    }
}
