using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private readonly CampusNavGrid _navGrid = new CampusNavGrid();

        // Un seul delegue pour les sondes de toutes les suiveuses et de tous les ennemis.
        private System.Func<float, float, float, bool> _navigationCollision;
        private System.Func<float, float, float, bool> NavigationCollision =>
            _navigationCollision ?? (_navigationCollision = IsPointBlocked);

        private void RebuildNavGrid()
        {
            _navGrid.Rebuild(NavigationCollision, CampusNavGrid.DefaultAgentPad, _touchMode);
            if (_playerPos.sqrMagnitude > 0.01f)
                _navGrid.UpdatePlayerFlowField(_playerPos, Time.time, true);
        }

        private void UpdateEnemyNavFlowField(bool force = false)
        {
            if (!_navGrid.IsBuilt)
                RebuildNavGrid();
            _navGrid.UpdatePlayerFlowField(_playerPos, Time.time, force);
        }

        private bool IsNavReachableFromPlayer(Vector2 pos)
        {
            if (!_navGrid.IsBuilt) return true;
            return _navGrid.IsReachableFromPlayer(pos);
        }

        private bool HasClearLineOfSight(Vector2 from, Vector2 to, float pad = 0.48f)
        {
            return CampusNavGrid.HasExactLineOfSight(from, to, NavigationCollision, pad);
        }

        /// <summary>
        /// Computes a steering direction that preserves natural tactical movement (flanking, leading, arcing)
        /// whenever the path ahead is unobstructed, and seamlessly switches to Flow Field / A* obstacle
        /// avoidance whenever a building, wall, hedge, pond, or prop blocks the way.
        /// </summary>
        private Vector2 ComputeSmartChaseDirection(
            Vector2 from,
            Vector2 desiredDir,
            Vector2 targetPos,
            bool targetIsPlayer,
            float agentPad,
            bool forceNav,
            out bool isDetouring)
        {
            isDetouring = false;
            Vector2 fallback = desiredDir.sqrMagnitude > 0.0004f
                ? desiredDir.normalized
                : ((targetPos - from).sqrMagnitude > 0.0004f ? (targetPos - from).normalized : Vector2.right);

            if (!_navGrid.IsBuilt)
                return fallback;

            Vector2 toTarget = targetPos - from;
            float dist = toTarget.magnitude;

            // Check if the straight path toward the target is clear AND the desired tactical vector
            // doesn't walk straight into an obstacle just ahead.
            bool directLosToTarget = !forceNav && HasClearLineOfSight(from, targetPos, agentPad);
            if (directLosToTarget)
            {
                if (dist <= 1.05f) return fallback;
                float probeDist = Mathf.Min(1.65f, dist);
                Vector2 probePt = from + fallback * probeDist;
                if (!IsPointBlocked(probePt.x, probePt.y, agentPad) &&
                    HasClearLineOfSight(from, probePt, agentPad))
                {
                    return fallback;
                }

                // Desired flank/lead vector hits an obstacle, but direct line to target is open -> go straight to target
                if (dist > 0.01f)
                    return toTarget / dist;
            }

            // Obstacle in the way (or stuck recovery): use Flow Field (for player) or bounded A* (for secondary target)
            if (targetIsPlayer)
            {
                if (_navGrid.TryGetFlowDirection(from, targetPos, NavigationCollision, agentPad, out Vector2 flowDir))
                {
                    isDetouring = true;
                    return flowDir;
                }
            }
            else
            {
                if (_navGrid.TryFindPathDirection(from, targetPos, NavigationCollision, agentPad, out Vector2 pathDir))
                {
                    isDetouring = true;
                    return pathDir;
                }
                if (_navGrid.TryGetFlowDirection(from, _playerPos, NavigationCollision, agentPad, out Vector2 flowFallback))
                {
                    isDetouring = true;
                    return flowFallback;
                }
            }

            return fallback;
        }

        private static readonly float[] EnemyAvoidAngles = { 35f, -35f, 70f, -70f, 105f, -105f, 145f, -145f };

        /// <summary>
        /// Ensures a non-chasing maneuver (e.g. ranged enemy strafe/backpedal or retreat) does not
        /// stall against a wall by probing angled alternatives around the blocked direction.
        /// </summary>
        private Vector2 AvoidImmediateObstacle(Vector2 from, Vector2 desiredDir, float agentPad)
        {
            if (desiredDir.sqrMagnitude < 0.0004f) return Vector2.right;
            Vector2 norm = desiredDir.normalized;
            Vector2 probe = from + norm * 1.15f;
            if (!IsPointBlocked(probe.x, probe.y, agentPad))
                return norm;

            for (int i = 0; i < EnemyAvoidAngles.Length; i++)
            {
                Vector2 cand = RotateVec2(norm, EnemyAvoidAngles[i]);
                Vector2 p = from + cand * 1.15f;
                if (!IsPointBlocked(p.x, p.y, agentPad))
                    return cand;
            }
            return norm;
        }

        /// <summary>
        /// Smooth obstacle-aware movement with full-speed tangent sliding and gentle rescue
        /// if an entity is ever pushed slightly inside an obstacle boundary.
        /// </summary>
        private void MoveEnemyWithSmartSlide(
            ref Vector2 pos,
            Vector2 moveDir,
            float speed,
            float dt,
            float pad,
            bool allowSlide,
            out bool movedAny)
        {
            movedAny = false;
            if (speed <= 0.0001f || dt <= 0f || moveDir.sqrMagnitude < 0.0001f)
                return;

            Vector2 dir = moveDir.normalized;
            float step = speed * dt;

            // Rescue gently if somehow currently inside a blocked pad zone
            if (IsPointBlocked(pos.x, pos.y, pad * 0.92f))
            {
                if (_navGrid.TryGetNearestWalkableWorldPos(pos, 4, out Vector2 safeCell))
                {
                    Vector2 outVec = safeCell - pos;
                    if (outVec.sqrMagnitude > 0.0004f)
                    {
                        pos += outVec.normalized * Mathf.Min(step * 1.25f, outVec.magnitude);
                        movedAny = true;
                        return;
                    }
                }
            }

            float nx = pos.x + dir.x * step;
            float ny = pos.y + dir.y * step;

            // Fast path: unobstructed diagonal/straight step
            if (!IsPointBlocked(nx, ny, pad))
            {
                pos.x = nx;
                pos.y = ny;
                movedAny = true;
                return;
            }

            bool movedX = false;
            bool movedY = false;
            if (!IsPointBlocked(nx, pos.y, pad))
            {
                pos.x = nx;
                movedX = true;
            }
            if (!IsPointBlocked(pos.x, ny, pad))
            {
                pos.y = ny;
                movedY = true;
            }

            if (allowSlide && (!movedX || !movedY))
            {
                if (!movedX && Mathf.Abs(dir.x) > 0.15f)
                {
                    float signY = Mathf.Abs(dir.y) > 0.05f ? Mathf.Sign(dir.y) : PickClearSlideSign(pos, false, pad);
                    float slideY = pos.y + signY * step;
                    if (!IsPointBlocked(pos.x, slideY, pad))
                    {
                        pos.y = slideY;
                        movedY = true;
                    }
                }
                if (!movedY && Mathf.Abs(dir.y) > 0.15f)
                {
                    float signX = Mathf.Abs(dir.x) > 0.05f ? Mathf.Sign(dir.x) : PickClearSlideSign(pos, true, pad);
                    float slideX = pos.x + signX * step;
                    if (!IsPointBlocked(slideX, pos.y, pad))
                    {
                        pos.x = slideX;
                        movedX = true;
                    }
                }
            }

            movedAny = movedX || movedY;
        }

        private float PickClearSlideSign(Vector2 pos, bool horizontal, float pad)
        {
            if (_navGrid.IsBuilt && _navGrid.TryGetFlowDirection(pos, _playerPos, NavigationCollision, pad, out Vector2 flowDir))
            {
                float comp = horizontal ? flowDir.x : flowDir.y;
                if (Mathf.Abs(comp) > 0.08f)
                    return Mathf.Sign(comp);
            }

            // Probe both directions to see which opens up sooner
            for (float d = 1.0f; d <= 5.0f; d += 1.0f)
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

        private void UpdateEnemyStuckTracker(EnemyEntity e, Vector2 prevPos, float spd, float dt, bool shouldBeMoving)
        {
            if (e.NavForceTimer > 0f)
                e.NavForceTimer = Mathf.Max(0f, e.NavForceTimer - dt);

            if (!shouldBeMoving || spd < 0.8f || dt <= 0.0001f)
            {
                e.StuckTimer = 0f;
                e.LastProgressPos = e.Pos;
                return;
            }

            if (e.LastProgressPos.sqrMagnitude < 0.01f)
                e.LastProgressPos = prevPos;

            float progressed = Vector2.Distance(e.Pos, e.LastProgressPos);
            float expectedMin = Mathf.Max(0.20f, spd * 0.14f);
            if (progressed >= expectedMin)
            {
                e.LastProgressPos = e.Pos;
                e.StuckTimer = 0f;
            }
            else
            {
                e.StuckTimer += dt;
                if (e.StuckTimer >= 0.24f)
                {
                    e.NavForceTimer = 0.70f;
                    e.StuckTimer = 0f;
                    e.LastProgressPos = e.Pos;
                }
            }
        }
    }
}
