using System;
using Unity.Mathematics;
using Unity.Collections;
using Unity.Burst;

namespace PlanetBee.ECS.WorldMap
{
    /// <summary>
    /// Axial coordinate system for hex grid (q, r, s where q + r + s = 0)
    /// </summary>
    public struct HexCoord : IEquatable<HexCoord>
    {
        public int Q;
        public int R;
        public int S;

        public HexCoord(int q, int r, int s)
        {
            Q = q;
            R = r;
            S = s;
        }

        public HexCoord(int q, int r)
        {
            Q = q;
            R = r;
            S = -q - r;
        }

        public static HexCoord Zero => new HexCoord(0, 0, 0);

        public static HexCoord operator +(HexCoord a, HexCoord b)
            => new HexCoord(a.Q + b.Q, a.R + b.R, a.S + b.S);

        public static HexCoord operator -(HexCoord a, HexCoord b)
            => new HexCoord(a.Q - b.Q, a.R - b.R, a.S - b.S);

        public static HexCoord operator *(HexCoord a, int k)
            => new HexCoord(a.Q * k, a.R * k, a.S * k);

        public bool Equals(HexCoord other)
            => Q == other.Q && R == other.R && S == other.S;

        public override bool Equals(object obj)
            => obj is HexCoord other && Equals(other);

        public override int GetHashCode()
            => HashCode.Combine(Q, R, S);

        public static bool operator ==(HexCoord a, HexCoord b) => a.Equals(b);
        public static bool operator !=(HexCoord a, HexCoord b) => !a.Equals(b);

        public override string ToString() => $"({Q}, {R}, {S})";
    }

    /// <summary>
    /// Hex grid utility class with neighbor lookup, distance, line-of-sight, and A* pathfinding
    /// </summary>
    public class HexGrid
    {
        // Cube direction vectors for axial coordinates
        private static readonly HexCoord[] Directions = new HexCoord[6]
        {
            new HexCoord(1, 0, -1),   // East
            new HexCoord(1, -1, 0),   // Northeast
            new HexCoord(0, -1, 1),   // Northwest
            new HexCoord(-1, 0, 1),   // West
            new HexCoord(-1, 1, 0),   // Southwest
            new HexCoord(0, 1, -1)    // Southeast
        };

        // Diagonal directions for line-of-sight
        private static readonly HexCoord[] Diagonals = new HexCoord[6]
        {
            new HexCoord(2, -1, -1),
            new HexCoord(1, -2, 1),
            new HexCoord(-1, -1, 2),
            new HexCoord(-2, 1, 1),
            new HexCoord(-1, 2, -1),
            new HexCoord(1, 1, -2)
        };

        /// <summary>
        /// Get the 6 neighbors of a hex coordinate
        /// </summary>
        public NativeList<HexCoord> GetNeighbors(HexCoord center, Allocator allocator = Allocator.Temp)
        {
            var neighbors = new NativeList<HexCoord>(6, allocator);
            for (int i = 0; i < 6; i++)
            {
                neighbors.Add(center + Directions[i]);
            }
            return neighbors;
        }

        /// <summary>
        /// Get a specific neighbor by direction (0-5)
        /// </summary>
        public HexCoord GetNeighbor(HexCoord center, int direction)
        {
            if (direction < 0 || direction >= 6)
                throw new ArgumentOutOfRangeException(nameof(direction), "Direction must be 0-5");
            return center + Directions[direction];
        }

        /// <summary>
        /// Get all hexes within radius (including center)
        /// </summary>
        public NativeList<HexCoord> GetRange(HexCoord center, int radius, Allocator allocator = Allocator.Temp)
        {
            var results = new NativeList<HexCoord>((radius + 1) * (radius + 1) * 3, allocator);

            for (int q = -radius; q <= radius; q++)
            {
                int r1 = math.max(-radius, -q - radius);
                int r2 = math.min(radius, -q + radius);
                for (int r = r1; r <= r2; r++)
                {
                    results.Add(new HexCoord(center.Q + q, center.R + r));
                }
            }
            return results;
        }

        /// <summary>
        /// Get hexes at exact distance (ring)
        /// </summary>
        public NativeList<HexCoord> GetRing(HexCoord center, int radius, Allocator allocator = Allocator.Temp)
        {
            var results = new NativeList<HexCoord>(radius * 6, allocator);
            if (radius == 0)
            {
                results.Add(center);
                return results;
            }

            var hex = center + Directions[4] * radius; // Start at southwest corner
            for (int i = 0; i < 6; i++)
            {
                for (int j = 0; j < radius; j++)
                {
                    results.Add(hex);
                    hex = hex + Directions[i];
                }
            }
            return results;
        }

        /// <summary>
        /// Calculate distance between two hex coordinates
        /// </summary>
        [BurstCompile]
        public int Distance(HexCoord a, HexCoord b)
        {
            int dq = math.abs(a.Q - b.Q);
            int dr = math.abs(a.R - b.R);
            int ds = math.abs(a.S - b.S);
            return math.max(dq, math.max(dr, ds));
        }

        /// <summary>
        /// Get line of sight (all hexes between start and end, inclusive)
        /// Uses Bresenham-like algorithm for hex grids
        /// </summary>
        public NativeList<HexCoord> GetLineOfSight(HexCoord start, HexCoord end, Allocator allocator = Allocator.Temp)
        {
            int distance = Distance(start, end);
            var results = new NativeList<HexCoord>(distance + 1, allocator);

            if (distance == 0)
            {
                results.Add(start);
                return results;
            }

            for (int i = 0; i <= distance; i++)
            {
                float t = (float)i / distance;
                var lerped = HexLerp(start, end, t);
                results.Add(HexRound(lerped));
            }

            return results;
        }

        /// <summary>
        /// A* pathfinding on hex grid
        /// </summary>
        public NativeList<HexCoord> FindPath(HexCoord start, HexCoord goal, Allocator allocator,
            NativeParallelHashSet<HexCoord> blocked = default, int maxSteps = 1000)
        {
            var path = new NativeList<HexCoord>(allocator);

            // Simple A* implementation
            var openSet = new NativeList<PathNode>(allocator);
            var cameFrom = new NativeParallelHashMap<HexCoord, HexCoord>(64, allocator);
            var gScore = new NativeParallelHashMap<HexCoord, int>(64, allocator);
            var fScore = new NativeParallelHashMap<HexCoord, int>(64, allocator);

            openSet.Add(new PathNode { Coord = start, Priority = 0 });
            gScore.TryAdd(start, 0);
            fScore.TryAdd(start, Distance(start, goal));

            int steps = 0;
            while (openSet.Length > 0 && steps < maxSteps)
            {
                steps++;

                // Find node with lowest fScore
                int bestIndex = 0;
                int bestPriority = int.MaxValue;
                for (int i = 0; i < openSet.Length; i++)
                {
                    if (openSet[i].Priority < bestPriority)
                    {
                        bestPriority = openSet[i].Priority;
                        bestIndex = i;
                    }
                }

                var current = openSet[bestIndex];
                openSet.RemoveAtSwapBack(bestIndex);

                if (current.Coord.Equals(goal))
                {
                    // Reconstruct path
                    ReconstructPath(cameFrom, current.Coord, path);
                    break;
                }

                // Check neighbors
                var neighbors = GetNeighbors(current.Coord, Allocator.Temp);
                for (int i = 0; i < neighbors.Length; i++)
                {
                    var neighbor = neighbors[i];

                    // Skip blocked hexes
                    if (blocked.IsCreated && blocked.Contains(neighbor))
                        continue;

                    int tentativeGScore = gScore[current.Coord] + 1;

                    if (!gScore.ContainsKey(neighbor) || tentativeGScore < gScore[neighbor])
                    {
                        cameFrom[neighbor] = current.Coord;
                        gScore[neighbor] = tentativeGScore;
                        fScore[neighbor] = tentativeGScore + Distance(neighbor, goal);

                        // Add to open set if not already there
                        bool inOpenSet = false;
                        for (int j = 0; j < openSet.Length; j++)
                        {
                            if (openSet[j].Coord.Equals(neighbor))
                            {
                                inOpenSet = true;
                                openSet[j] = new PathNode { Coord = neighbor, Priority = fScore[neighbor] };
                                break;
                            }
                        }
                        if (!inOpenSet)
                        {
                            openSet.Add(new PathNode { Coord = neighbor, Priority = fScore[neighbor] });
                        }
                    }
                }
                neighbors.Dispose();
            }

            // Cleanup
            openSet.Dispose();
            cameFrom.Dispose();
            gScore.Dispose();
            fScore.Dispose();

            return path;
        }

        /// <summary>
        /// Get all chunks in a spiral pattern from center (for chunk generation)
        /// </summary>
        public NativeList<HexCoord> GetSpiralRange(HexCoord center, int maxRadius, Allocator allocator)
        {
            var results = new NativeList<HexCoord>(allocator);
            results.Add(center);

            for (int radius = 1; radius <= maxRadius; radius++)
            {
                var ring = GetRing(center, radius, Allocator.Temp);
                for (int i = 0; i < ring.Length; i++)
                {
                    results.Add(ring[i]);
                }
                ring.Dispose();
            }
            return results;
        }

        // Private helper methods

        private struct PathNode
        {
            public HexCoord Coord;
            public int Priority;
        }

        private struct FractionalHex
        {
            public float Q;
            public float R;
            public float S;
        }

        [BurstCompile]
        private FractionalHex HexLerp(HexCoord a, HexCoord b, float t)
        {
            return new FractionalHex
            {
                Q = a.Q + (b.Q - a.Q) * t,
                R = a.R + (b.R - a.R) * t,
                S = a.S + (b.S - a.S) * t
            };
        }

        [BurstCompile]
        private HexCoord HexRound(FractionalHex h)
        {
            int q = (int)math.round(h.Q);
            int r = (int)math.round(h.R);
            int s = (int)math.round(h.S);

            float qDiff = math.abs(q - h.Q);
            float rDiff = math.abs(r - h.R);
            float sDiff = math.abs(s - h.S);

            if (qDiff > rDiff && qDiff > sDiff)
                q = -r - s;
            else if (rDiff > sDiff)
                r = -q - s;
            else
                s = -q - r;

            return new HexCoord(q, r, s);
        }

        private void ReconstructPath(NativeParallelHashMap<HexCoord, HexCoord> cameFrom, HexCoord current, NativeList<HexCoord> path)
        {
            var tempPath = new NativeList<HexCoord>(Allocator.Temp);
            tempPath.Add(current);

            while (cameFrom.ContainsKey(current))
            {
                current = cameFrom[current];
                tempPath.Add(current);
            }

            // Reverse to get start -> goal
            for (int i = tempPath.Length - 1; i >= 0; i--)
            {
                path.Add(tempPath[i]);
            }
            tempPath.Dispose();
        }
    }
}