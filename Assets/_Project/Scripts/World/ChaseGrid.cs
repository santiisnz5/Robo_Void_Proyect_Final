using System.Collections.Generic;
using UnityEngine;
using Unity.Profiling;

namespace RobotSurvivor.Prototype
{
    /// <summary>Walkable connectivity for mission placement and spawning. Enemy steering follows the player directly.</summary>
    public sealed class ChaseGrid
    {
        private static readonly ProfilerMarker Marker = new ProfilerMarker("RobotSurvivor.Navigation");
        private const int CellSize = 2;
        private readonly int extent, size;
        private static readonly int[] Dx = { 1, -1, 0, 0 };
        private static readonly int[] Dz = { 0, 0, 1, -1 };
        private readonly bool[] open;
        private readonly bool[] occupied;
        private readonly int[] components;
        private readonly Queue<int> queue;
        private int lastCell = -1;
        private int routeGoal = -1;
        private int[] towardGoal;
        private int playerComponent;
        private bool topologyDirty = true;

        public ChaseGrid(IReadOnlyList<ArenaBox> obstacles, int terrainExtent = VoxelTerrain.Half)
        {
            extent = terrainExtent - 4;
            size = extent * 2 / CellSize + 1;
            open = new bool[size * size];
            occupied = new bool[open.Length];
            components = new int[open.Length];
            queue = new Queue<int>(open.Length);
            System.Array.Fill(open, true);
            foreach (var box in obstacles)
                MarkRectangle(open, box.position, box.size.x * .5f + .95f, box.size.z * .5f + .95f, false);
        }

        public void SetTerminals(ComputerTerminal[] terminals)
        {
            System.Array.Clear(occupied, 0, occupied.Length);
            if (terminals != null)
                foreach (var terminal in terminals)
                    if (terminal.gameObject.activeSelf) MarkRectangle(occupied, terminal.transform.position, 1.35f, 1.4f, true);
            lastCell = -1;
            playerComponent = 0;
            topologyDirty = true;
            routeGoal = -1;
        }

        private void MarkRectangle(bool[] cells, Vector3 center, float halfWidth, float halfDepth, bool value)
        {
            int minX = Mathf.Max(0, Mathf.CeilToInt((center.x - halfWidth + extent) / CellSize));
            int maxX = Mathf.Min(size - 1, Mathf.FloorToInt((center.x + halfWidth + extent) / CellSize));
            int minZ = Mathf.Max(0, Mathf.CeilToInt((center.z - halfDepth + extent) / CellSize));
            int maxZ = Mathf.Min(size - 1, Mathf.FloorToInt((center.z + halfDepth + extent) / CellSize));
            for (int z = minZ; z <= maxZ; z++)
            for (int x = minX; x <= maxX; x++) cells[x + z * size] = value;
        }

        private bool Walkable(int cell) => open[cell] && !occupied[cell];

        public void Rebuild(Vector3 target)
        {
            int start = Cell(target);
            if (lastCell == start) return;
            lastCell = start;
            using var profileScope = Marker.Auto();
            if (topologyDirty) LabelComponents();
            if (!Walkable(start))
            {
                float best = float.MaxValue;
                for (int i = 0; i < open.Length; i++)
                {
                    if (!Walkable(i)) continue;
                    float d = Flat(Position(i % size, i / size) - target).sqrMagnitude;
                    if (d < best) { best = d; start = i; }
                }
                if (best == float.MaxValue)
                {
                    playerComponent = 0;
                    return;
                }
            }
            playerComponent = components[start];
        }

        private void LabelComponents()
        {
            System.Array.Clear(components, 0, components.Length);
            int component = 0;
            for (int start = 0; start < open.Length; start++)
            {
                if (!Walkable(start) || components[start] != 0) continue;
                components[start] = ++component;
                queue.Enqueue(start);
                while (queue.Count > 0)
                {
                    int current = queue.Dequeue(), x = current % size, z = current / size;
                    for (int n = 0; n < 4; n++)
                    {
                        int nx = x + Dx[n], nz = z + Dz[n];
                        if (nx < 0 || nx >= size || nz < 0 || nz >= size) continue;
                        int next = nx + nz * size;
                        if (!Walkable(next) || components[next] != 0) continue;
                        components[next] = component;
                        queue.Enqueue(next);
                    }
                }
            }
            topologyDirty = false;
        }

        public bool Reachable(Vector3 point) => playerComponent != 0 && components[Cell(point)] == playerComponent;

        internal bool TraceRoute(Vector3 from, Vector3 destination, List<Vector3> points)
        {
            points.Clear();
            int goal = Cell(destination);
            if (goal != routeGoal)
            {
                if (!Walkable(goal)) return false;
                towardGoal ??= new int[open.Length];
                System.Array.Fill(towardGoal, -1);
                towardGoal[goal] = goal;
                queue.Enqueue(goal);
                while (queue.Count > 0)
                {
                    int current = queue.Dequeue(), x = current % size, z = current / size;
                    for (int i = 0; i < Dx.Length; i++)
                    {
                        int nx = x + Dx[i], nz = z + Dz[i];
                        if ((uint)nx >= size || (uint)nz >= size) continue;
                        int next = nx + nz * size;
                        if (towardGoal[next] >= 0 || !Walkable(next)) continue;
                        towardGoal[next] = current;
                        queue.Enqueue(next);
                    }
                }
                routeGoal = goal;
            }

            int cell = Cell(from);
            if (towardGoal[cell] < 0)
            {
                int x = cell % size, z = cell / size;
                float best = float.MaxValue;
                for (int nz = Mathf.Max(0, z - 2); nz <= Mathf.Min(size - 1, z + 2); nz++)
                for (int nx = Mathf.Max(0, x - 2); nx <= Mathf.Min(size - 1, x + 2); nx++)
                {
                    int candidate = nx + nz * size;
                    if (towardGoal[candidate] < 0) continue;
                    float distance = (Position(nx, nz) - Flat(from)).sqrMagnitude;
                    if (distance >= best) continue;
                    best = distance;
                    cell = candidate;
                }
                if (towardGoal[cell] < 0) return false;
            }

            points.Add(from);
            int previousDirection = 0;
            while (cell != goal)
            {
                int next = towardGoal[cell];
                int direction = next - cell;
                if (direction != previousDirection) points.Add(Position(cell % size, cell / size));
                previousDirection = direction;
                cell = next;
            }
            if (previousDirection != 0) points.Add(Position(goal % size, goal / size));
            points.Add(destination);
            return true;
        }

        private static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
        private int Coordinate(float value) => Mathf.Clamp(Mathf.RoundToInt((value + extent) / CellSize), 0, size - 1);
        private int Cell(Vector3 p) => Coordinate(p.x) + Coordinate(p.z) * size;
        private Vector3 Position(int x, int z) => new Vector3(x * CellSize - extent, 0, z * CellSize - extent);
    }
}

