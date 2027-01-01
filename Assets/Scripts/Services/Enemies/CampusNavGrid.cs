using System;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Fast, zero-allocation-per-frame 2D grid navigation (Dial bucket Dijkstra Flow Field
    /// toward the player + bounded A* for secondary targets + line-of-sight string pulling).
    /// </summary>
    internal sealed class CampusNavGrid
    {
        public const float CellSize = 0.75f;
        public const float DefaultAgentPad = 0.50f;

        private const int Unreachable = int.MaxValue / 4;
        private const int BucketCount = 32; // Max edge cost = 14 (diag) + 12 (wall penalty) = 26 < 32
        private const int BucketMask = BucketCount - 1;
        private const int MaxAStarExpansions = 650;

        private static readonly int[] NeighborDx = { 1, -1, 0, 0, 1, 1, -1, -1 };
        private static readonly int[] NeighborDy = { 0, 0, 1, -1, 1, -1, 1, -1 };
        private static readonly int[] NeighborCost = { 10, 10, 10, 10, 14, 14, 14, 14 };

        private readonly int _width;
        private readonly int _height;
        private readonly int _cellCount;

        private readonly byte[] _walkable;
        private readonly byte[] _wallPenalty;
        // Un bit par direction sur mobile. Les voisins ne changent pas pendant la poursuite.
        private byte[] _exits;
        private readonly int[] _neighborOffsets = new int[8];

        // Flow field toward player (exact Dial's Algorithm with O(1) doubly-linked buckets)
        private readonly int[] _dist;
        private readonly int[] _nextCell;
        private readonly int[] _bucketHead;
        private readonly int[] _bucketPrev;
        private readonly int[] _bucketNext;
        private readonly int[] _cellBucket;

        // Bounded A* buffers for non-player targets (e.g. PackHound chasing a distant follower)
        private readonly int[] _astarSeenGen;
        private readonly int[] _astarClosedGen;
        private readonly int[] _astarG;
        private readonly int[] _astarParent;
        private readonly int[] _astarHeapCell;
        private readonly int[] _astarHeapF;
        private int _astarGen = 1;

        private bool _built;
        private bool _flowValid;
        private int _lastGoalCell = -1;
        private float _lastFlowTime = -999f;

        public bool IsBuilt => _built;

#if UNITY_EDITOR
        internal bool SameFlowAs(CampusNavGrid reference)
        {
            if (!_flowValid || !reference._flowValid) return false;
            for (int i = 0; i < _cellCount; i++)
                if (_dist[i] != reference._dist[i] || _nextCell[i] != reference._nextCell[i]) return false;
            return true;
        }
#endif

        public CampusNavGrid()
        {
            _width = Mathf.CeilToInt(WorldConfig.WorldW / CellSize);
            _height = Mathf.CeilToInt(WorldConfig.WorldH / CellSize);
            _cellCount = _width * _height;
            for (int d = 0; d < 8; d++)
                _neighborOffsets[d] = NeighborDy[d] * _width + NeighborDx[d];

            _walkable = new byte[_cellCount];
            _wallPenalty = new byte[_cellCount];

            _dist = new int[_cellCount];
            _nextCell = new int[_cellCount];
            _bucketHead = new int[BucketCount];
            _bucketPrev = new int[_cellCount];
            _bucketNext = new int[_cellCount];
            _cellBucket = new int[_cellCount];

            _astarSeenGen = new int[_cellCount];
            _astarClosedGen = new int[_cellCount];
            _astarG = new int[_cellCount];
            _astarParent = new int[_cellCount];
            _astarHeapCell = new int[MaxAStarExpansions * 8 + 16];
            _astarHeapF = new int[MaxAStarExpansions * 8 + 16];
        }

        public void Rebuild(Func<float, float, float, bool> isPointBlocked, float agentPad = DefaultAgentPad, bool cacheExits = false)
        {
            if (isPointBlocked == null) return;
            _exits = cacheExits ? (_exits ?? new byte[_cellCount]) : null;

            for (int y = 0; y < _height; y++)
            {
                float wy = (y + 0.5f) * CellSize;
                int row = y * _width;
                for (int x = 0; x < _width; x++)
                {
                    float wx = (x + 0.5f) * CellSize;
                    _walkable[row + x] = isPointBlocked(wx, wy, agentPad) ? (byte)0 : (byte)1;
                }
            }

            // Compute subtle wall-clearance penalty so paths round corners cleanly
            // instead of hugging walls or snagging wider agents (e.g. bosses).
            for (int y = 0; y < _height; y++)
            {
                int row = y * _width;
                for (int x = 0; x < _width; x++)
                {
                    int idx = row + x;
                    if (cacheExits) _exits[idx] = 0;
                    if (_walkable[idx] == 0)
                    {
                        _wallPenalty[idx] = 0;
                        continue;
                    }

                    int cardBlocked = 0;
                    int diagBlocked = 0;
                    for (int d = 0; d < 8; d++)
                    {
                        int nx = x + NeighborDx[d];
                        int ny = y + NeighborDy[d];
                        bool blocked = nx < 0 || nx >= _width || ny < 0 || ny >= _height || _walkable[ny * _width + nx] == 0;
                        if (!blocked)
                        {
                            // Meme interdiction de couper un angle que lors du parcours classique.
                            if (cacheExits && (d < 4 || (_walkable[row + nx] != 0 && _walkable[ny * _width + x] != 0)))
                                _exits[idx] |= (byte)(1 << d);
                            continue;
                        }
                        if (d < 4) cardBlocked++;
                        else diagBlocked++;
                    }

                    int pen = 0;
                    if (cardBlocked >= 2) pen = 10;
                    else if (cardBlocked == 1) pen = 5;
                    else if (diagBlocked > 0) pen = 2;
                    _wallPenalty[idx] = (byte)pen;
                }
            }

            _built = true;
            _flowValid = false;
            _lastGoalCell = -1;
            _lastFlowTime = -999f;
        }

        public void UpdatePlayerFlowField(Vector2 playerPos, float nowTime, bool force = false)
        {
            if (!_built) return;

            int goalCell = FindNearestWalkableCell(playerPos, 6);
            if (goalCell < 0)
            {
                _flowValid = false;
                return;
            }

            if (!force && _flowValid && goalCell == _lastGoalCell)
                return;
            if (!force && _flowValid && (nowTime - _lastFlowTime) < 0.08f)
                return;

            _lastGoalCell = goalCell;
            _lastFlowTime = nowTime;

            for (int i = 0; i < _cellCount; i++)
            {
                _dist[i] = Unreachable;
                _nextCell[i] = -1;
                _bucketPrev[i] = -1;
                _bucketNext[i] = -1;
                _cellBucket[i] = -1;
            }
            for (int b = 0; b < BucketCount; b++)
                _bucketHead[b] = -1;

            int totalQueued = 0;
            int gx = goalCell % _width;
            int gy = goalCell / _width;

            // Seed primary goal cell (and any immediately adjacent walkable cells within 0.95u of player)
            // so enemies never hesitate when the player hugs a corner or wall.
            EnqueueGoalSeed(goalCell, 0, ref totalQueued);
            for (int dy = -1; dy <= 1; dy++)
            {
                int ny = gy + dy;
                if (ny < 0 || ny >= _height) continue;
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    int nx = gx + dx;
                    if (nx < 0 || nx >= _width) continue;
                    int nIdx = ny * _width + nx;
                    if (_walkable[nIdx] == 0) continue;
                    Vector2 cPos = CellToWorld(nx, ny);
                    if ((cPos - playerPos).sqrMagnitude <= 0.95f * 0.95f)
                    {
                        EnqueueGoalSeed(nIdx, 1, ref totalQueued);
                    }
                }
            }

            int curDist = 0;
            while (totalQueued > 0)
            {
                int bucketIdx = curDist & BucketMask;
                int emptyProbes = 0;
                while (_bucketHead[bucketIdx] < 0)
                {
                    curDist++;
                    bucketIdx = curDist & BucketMask;
                    if (++emptyProbes > BucketCount)
                    {
                        totalQueued = 0;
                        break;
                    }
                }
                if (totalQueued <= 0) break;

                int curr = _bucketHead[bucketIdx];
                BucketRemove(curr, ref totalQueued);

                int dCurr = _dist[curr];
                int exits = _exits == null ? -1 : _exits[curr];
                int cx = exits < 0 ? curr % _width : 0;
                int cy = exits < 0 ? curr / _width : 0;
                for (int k = 0; k < 8; k++)
                {
                    if ((exits & (1 << k)) == 0) continue;
                    int nIdx = curr + _neighborOffsets[k];
                    if (exits < 0)
                    {
                        int nx = cx + NeighborDx[k];
                        int ny = cy + NeighborDy[k];
                        if (nx < 0 || nx >= _width || ny < 0 || ny >= _height || _walkable[nIdx] == 0) continue;
                        if (k >= 4 && (_walkable[cy * _width + nx] == 0 || _walkable[ny * _width + cx] == 0)) continue;
                    }

                    int newDist = dCurr + NeighborCost[k] + _wallPenalty[nIdx];
                    if (newDist < _dist[nIdx])
                    {
                        if (_cellBucket[nIdx] >= 0)
                            BucketRemove(nIdx, ref totalQueued);

                        _dist[nIdx] = newDist;
                        _nextCell[nIdx] = curr;
                        BucketInsert(nIdx, newDist & BucketMask, ref totalQueued);
                    }
                }
            }

            _flowValid = true;
        }

        private void EnqueueGoalSeed(int cellIdx, int seedDist, ref int totalQueued)
        {
            if (seedDist >= _dist[cellIdx]) return;
            if (_cellBucket[cellIdx] >= 0)
                BucketRemove(cellIdx, ref totalQueued);
            _dist[cellIdx] = seedDist;
            _nextCell[cellIdx] = cellIdx;
            BucketInsert(cellIdx, seedDist & BucketMask, ref totalQueued);
        }

        private void BucketInsert(int cellIdx, int bucketIdx, ref int totalQueued)
        {
            int head = _bucketHead[bucketIdx];
            _bucketPrev[cellIdx] = -1;
            _bucketNext[cellIdx] = head;
            if (head >= 0)
                _bucketPrev[head] = cellIdx;
            _bucketHead[bucketIdx] = cellIdx;
            _cellBucket[cellIdx] = bucketIdx;
            totalQueued++;
        }

        private void BucketRemove(int cellIdx, ref int totalQueued)
        {
            int bucketIdx = _cellBucket[cellIdx];
            if (bucketIdx < 0) return;

            int prev = _bucketPrev[cellIdx];
            int next = _bucketNext[cellIdx];
            if (prev >= 0) _bucketNext[prev] = next;
            else _bucketHead[bucketIdx] = next;
            if (next >= 0) _bucketPrev[next] = prev;

            _bucketPrev[cellIdx] = -1;
            _bucketNext[cellIdx] = -1;
            _cellBucket[cellIdx] = -1;
            totalQueued--;
        }

        public bool IsReachableFromPlayer(Vector2 pos)
        {
            if (!_built || !_flowValid) return true;
            int cell = FindNearestWalkableCell(pos, 2);
            return cell >= 0 && _dist[cell] < Unreachable;
        }

        public bool TryGetFlowDirection(
            Vector2 from,
            Vector2 goalPos,
            Func<float, float, float, bool> isPointBlocked,
            float agentPad,
            out Vector2 moveDir)
        {
            moveDir = Vector2.zero;
            if (!_built || !_flowValid) return false;

            int startCell = WorldToCellIndex(from);
            bool startBlocked = startCell < 0 || _walkable[startCell] == 0 || _dist[startCell] >= Unreachable;
            if (startBlocked)
            {
                int nearest = FindBestNearbyReachableCell(from, 5);
                if (nearest < 0) return false;
                Vector2 rescuePos = CellToWorld(nearest % _width, nearest / _width);
                Vector2 toRescue = rescuePos - from;
                if (toRescue.sqrMagnitude > 0.0004f)
                {
                    moveDir = toRescue.normalized;
                    return true;
                }
                startCell = nearest;
            }

            // Lookahead string-pulling along the flow-field chain:
            // pick the farthest waypoint along the next ~14 steps with a clear straight line of sight.
            int curr = startCell;
            int bestCell = _nextCell[startCell];
            if (bestCell < 0) bestCell = startCell;

            Vector2 bestTarget = CellToWorld(bestCell % _width, bestCell / _width);
            bool reachedGoal = bestCell == curr;

            int stepCell = bestCell;
            for (int step = 0; step < 14 && !reachedGoal; step++)
            {
                int next = _nextCell[stepCell];
                if (next < 0 || next == stepCell)
                {
                    reachedGoal = true;
                    break;
                }

                Vector2 candPos = CellToWorld(next % _width, next / _width);
                if (HasGridLineOfSight(from, candPos) && HasExactLineOfSight(from, candPos, isPointBlocked, agentPad))
                {
                    bestTarget = candPos;
                }
                else
                {
                    break;
                }

                stepCell = next;
            }

            if (reachedGoal && HasExactLineOfSight(from, goalPos, isPointBlocked, agentPad))
                bestTarget = goalPos;

            Vector2 delta = bestTarget - from;
            if (delta.sqrMagnitude < 0.04f && bestCell >= 0)
            {
                int nextAfterBest = _nextCell[bestCell];
                if (nextAfterBest >= 0 && nextAfterBest != bestCell)
                {
                    bestTarget = CellToWorld(nextAfterBest % _width, nextAfterBest / _width);
                    delta = bestTarget - from;
                }
            }
            if (delta.sqrMagnitude < 0.0004f)
            {
                Vector2 toGoal = goalPos - from;
                if (toGoal.sqrMagnitude < 0.0004f) return false;
                moveDir = toGoal.normalized;
                return true;
            }

            moveDir = delta.normalized;
            return true;
        }

        /// <summary>
        /// Bounded A* for occasional non-player targets (e.g. PackHound chasing a distant follower).
        /// </summary>
        public bool TryFindPathDirection(
            Vector2 from,
            Vector2 target,
            Func<float, float, float, bool> isPointBlocked,
            float agentPad,
            out Vector2 moveDir)
        {
            moveDir = Vector2.zero;
            if (!_built) return false;

            int startCell = FindNearestWalkableCell(from, 4);
            int goalCell = FindNearestWalkableCell(target, 4);
            if (startCell < 0 || goalCell < 0) return false;
            if (startCell == goalCell)
            {
                Vector2 d = target - from;
                if (d.sqrMagnitude < 0.0004f) return false;
                moveDir = d.normalized;
                return true;
            }

            _astarGen++;
            if (_astarGen >= int.MaxValue - 4)
            {
                Array.Clear(_astarSeenGen, 0, _cellCount);
                Array.Clear(_astarClosedGen, 0, _cellCount);
                _astarGen = 1;
            }

            int gen = _astarGen;
            int gx = goalCell % _width;
            int gy = goalCell / _width;

            int heapSize = 0;
            _astarSeenGen[startCell] = gen;
            _astarG[startCell] = 0;
            _astarParent[startCell] = -1;
            HeapPush(ref heapSize, startCell, OctileHeuristic(startCell % _width, startCell / _width, gx, gy));

            int bestReached = startCell;
            int bestH = OctileHeuristic(startCell % _width, startCell / _width, gx, gy);
            int expansions = 0;

            while (heapSize > 0 && expansions < MaxAStarExpansions)
            {
                int curr = HeapPop(ref heapSize);
                if (_astarClosedGen[curr] == gen) continue;
                _astarClosedGen[curr] = gen;
                expansions++;

                if (curr == goalCell)
                {
                    bestReached = curr;
                    break;
                }

                int cx = curr % _width;
                int cy = curr / _width;
                int hCurr = OctileHeuristic(cx, cy, gx, gy);
                if (hCurr < bestH)
                {
                    bestH = hCurr;
                    bestReached = curr;
                }

                int gCurr = _astarG[curr];
                for (int k = 0; k < 8; k++)
                {
                    int nx = cx + NeighborDx[k];
                    int ny = cy + NeighborDy[k];
                    if (nx < 0 || nx >= _width || ny < 0 || ny >= _height) continue;

                    int nIdx = ny * _width + nx;
                    if (_walkable[nIdx] == 0 || _astarClosedGen[nIdx] == gen) continue;

                    if (k >= 4)
                    {
                        if (_walkable[cy * _width + nx] == 0 || _walkable[ny * _width + cx] == 0)
                            continue;
                    }

                    int newG = gCurr + NeighborCost[k] + _wallPenalty[nIdx];
                    if (_astarSeenGen[nIdx] != gen || newG < _astarG[nIdx])
                    {
                        _astarSeenGen[nIdx] = gen;
                        _astarG[nIdx] = newG;
                        _astarParent[nIdx] = curr;
                        int f = newG + OctileHeuristic(nx, ny, gx, gy);
                        if (heapSize < _astarHeapCell.Length - 1)
                            HeapPush(ref heapSize, nIdx, f);
                    }
                }
            }

            if (bestReached == startCell) return false;

            // Walk back from bestReached to startCell, picking the farthest node with clear LOS from `from`
            int node = bestReached;
            int chosen = bestReached;
            int guard = 0;
            while (node >= 0 && node != startCell && guard++ < 512)
            {
                Vector2 wp = CellToWorld(node % _width, node / _width);
                if (HasGridLineOfSight(from, wp) && HasExactLineOfSight(from, wp, isPointBlocked, agentPad))
                {
                    chosen = node;
                    break;
                }
                int parent = _astarParent[node];
                if (parent == startCell || parent < 0)
                {
                    chosen = node;
                    break;
                }
                node = parent;
            }

            Vector2 chosenPos = CellToWorld(chosen % _width, chosen / _width);
            Vector2 dir = chosenPos - from;
            if (dir.sqrMagnitude < 0.0004f) return false;
            moveDir = dir.normalized;
            return true;
        }

        /// <summary>
        /// Fast grid supercover raycast (checks both side cells on diagonal steps to forbid corner clipping).
        /// </summary>
        public bool HasGridLineOfSight(Vector2 from, Vector2 to)
        {
            if (!_built) return true;

            int x0 = Mathf.Clamp(Mathf.FloorToInt(from.x / CellSize), 0, _width - 1);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(from.y / CellSize), 0, _height - 1);
            int x1 = Mathf.Clamp(Mathf.FloorToInt(to.x / CellSize), 0, _width - 1);
            int y1 = Mathf.Clamp(Mathf.FloorToInt(to.y / CellSize), 0, _height - 1);

            int dx = Mathf.Abs(x1 - x0);
            int dy = Mathf.Abs(y1 - y0);
            int sx = x0 < x1 ? 1 : -1;
            int sy = y0 < y1 ? 1 : -1;
            int err = dx - dy;

            int x = x0;
            int y = y0;
            int steps = 0;
            int maxSteps = dx + dy + 4;

            while (steps++ <= maxSteps)
            {
                if (_walkable[y * _width + x] == 0)
                    return false;
                if (x == x1 && y == y1)
                    return true;

                int e2 = err * 2;
                int prevX = x;
                int prevY = y;
                bool steppedX = false;
                bool steppedY = false;

                if (e2 > -dy)
                {
                    err -= dy;
                    x += sx;
                    steppedX = true;
                }
                if (e2 < dx)
                {
                    err += dx;
                    y += sy;
                    steppedY = true;
                }

                if (steppedX && steppedY)
                {
                    if (_walkable[prevY * _width + x] == 0 || _walkable[y * _width + prevX] == 0)
                        return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Exact collision-consistent line-of-sight check sampled against IsPointBlocked.
        /// </summary>
        public static bool HasExactLineOfSight(
            Vector2 from,
            Vector2 to,
            Func<float, float, float, bool> isPointBlocked,
            float pad)
        {
            if (isPointBlocked == null) return true;
            Vector2 delta = to - from;
            float dist = delta.magnitude;
            if (dist <= 0.35f) return true;

            float stepSize = 0.42f;
            int steps = Mathf.CeilToInt(dist / stepSize);
            float invSteps = 1f / steps;

            // Start at step 1 and stop at steps - 1 so an entity slightly grazing an obstacle at endpoint
            // doesn't spuriously invalidate a valid clearance check.
            for (int i = 1; i < steps; i++)
            {
                float t = i * invSteps;
                float px = from.x + delta.x * t;
                float py = from.y + delta.y * t;
                if (isPointBlocked(px, py, pad))
                    return false;
            }
            return true;
        }

        public bool TryGetNearestWalkableWorldPos(Vector2 pos, int maxRadiusCells, out Vector2 worldPos)
        {
            worldPos = pos;
            if (!_built) return false;
            int cell = FindNearestWalkableCell(pos, maxRadiusCells);
            if (cell < 0) return false;
            worldPos = CellToWorld(cell % _width, cell / _width);
            return true;
        }

        private int WorldToCellIndex(Vector2 pos)
        {
            int x = Mathf.FloorToInt(pos.x / CellSize);
            int y = Mathf.FloorToInt(pos.y / CellSize);
            if (x < 0 || x >= _width || y < 0 || y >= _height) return -1;
            return y * _width + x;
        }

        private static Vector2 CellToWorld(int x, int y)
        {
            return new Vector2((x + 0.5f) * CellSize, (y + 0.5f) * CellSize);
        }

        private int FindNearestWalkableCell(Vector2 pos, int maxRadius)
        {
            int cx = Mathf.Clamp(Mathf.FloorToInt(pos.x / CellSize), 0, _width - 1);
            int cy = Mathf.Clamp(Mathf.FloorToInt(pos.y / CellSize), 0, _height - 1);
            int centerIdx = cy * _width + cx;
            if (_walkable[centerIdx] != 0) return centerIdx;

            int bestIdx = -1;
            float bestSq = float.MaxValue;
            for (int r = 1; r <= maxRadius; r++)
            {
                for (int dy = -r; dy <= r; dy++)
                {
                    int ny = cy + dy;
                    if (ny < 0 || ny >= _height) continue;
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (Mathf.Abs(dx) != r && Mathf.Abs(dy) != r) continue;
                        int nx = cx + dx;
                        if (nx < 0 || nx >= _width) continue;
                        int idx = ny * _width + nx;
                        if (_walkable[idx] == 0) continue;
                        float sq = (CellToWorld(nx, ny) - pos).sqrMagnitude;
                        if (sq < bestSq)
                        {
                            bestSq = sq;
                            bestIdx = idx;
                        }
                    }
                }
                if (bestIdx >= 0) return bestIdx;
            }
            return -1;
        }

        private int FindBestNearbyReachableCell(Vector2 pos, int maxRadius)
        {
            int cx = Mathf.Clamp(Mathf.FloorToInt(pos.x / CellSize), 0, _width - 1);
            int cy = Mathf.Clamp(Mathf.FloorToInt(pos.y / CellSize), 0, _height - 1);

            int bestIdx = -1;
            float bestScore = float.MaxValue;
            for (int r = 1; r <= maxRadius; r++)
            {
                for (int dy = -r; dy <= r; dy++)
                {
                    int ny = cy + dy;
                    if (ny < 0 || ny >= _height) continue;
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (Mathf.Abs(dx) != r && Mathf.Abs(dy) != r) continue;
                        int nx = cx + dx;
                        if (nx < 0 || nx >= _width) continue;
                        int idx = ny * _width + nx;
                        if (_walkable[idx] == 0 || _dist[idx] >= Unreachable) continue;
                        float distFromPos = (CellToWorld(nx, ny) - pos).magnitude;
                        float score = distFromPos * 12f + _dist[idx] * 0.2f;
                        if (score < bestScore)
                        {
                            bestScore = score;
                            bestIdx = idx;
                        }
                    }
                }
                if (bestIdx >= 0) return bestIdx;
            }
            return -1;
        }

        private static int OctileHeuristic(int x0, int y0, int x1, int y1)
        {
            int dx = Mathf.Abs(x1 - x0);
            int dy = Mathf.Abs(y1 - y0);
            int min = dx < dy ? dx : dy;
            int max = dx > dy ? dx : dy;
            return 14 * min + 10 * (max - min);
        }

        private void HeapPush(ref int size, int cell, int f)
        {
            int i = size++;
            _astarHeapCell[i] = cell;
            _astarHeapF[i] = f;
            while (i > 0)
            {
                int p = (i - 1) >> 1;
                if (_astarHeapF[p] <= _astarHeapF[i]) break;
                int tc = _astarHeapCell[p]; _astarHeapCell[p] = _astarHeapCell[i]; _astarHeapCell[i] = tc;
                int tf = _astarHeapF[p]; _astarHeapF[p] = _astarHeapF[i]; _astarHeapF[i] = tf;
                i = p;
            }
        }

        private int HeapPop(ref int size)
        {
            int top = _astarHeapCell[0];
            size--;
            if (size > 0)
            {
                _astarHeapCell[0] = _astarHeapCell[size];
                _astarHeapF[0] = _astarHeapF[size];
                int i = 0;
                while (true)
                {
                    int l = (i << 1) + 1;
                    if (l >= size) break;
                    int r = l + 1;
                    int smallest = (r < size && _astarHeapF[r] < _astarHeapF[l]) ? r : l;
                    if (_astarHeapF[i] <= _astarHeapF[smallest]) break;
                    int tc = _astarHeapCell[i]; _astarHeapCell[i] = _astarHeapCell[smallest]; _astarHeapCell[smallest] = tc;
                    int tf = _astarHeapF[i]; _astarHeapF[i] = _astarHeapF[smallest]; _astarHeapF[smallest] = tf;
                    i = smallest;
                }
            }
            return top;
        }
    }
}
