using System;
using System.Collections.Generic;
using UnityEngine;

namespace RobotSurvivor.Prototype
{
    public sealed class ArenaLayout
    {
        public Vector3 Defense { get; }
        public Vector3 Elite { get; }
        public Vector3 Portal { get; }
        public Vector3[] Beacons { get; }
        public Vector3[] Terminals { get; }
        public Vector3[] BossSites { get; } = new Vector3[4];
        public Vector3[] Hazards { get; }
        public Vector3[] ShieldPillars { get; }
        public Vector3[] ScrapSites { get; }
        public Vector3[] RewardPillars { get; }
        internal static int TerminalCapacity(bool finalArena) => finalArena ? 4 : 12;
        internal static int ScrapCapacity(bool finalArena) => finalArena ? 8 : 24;
        internal static int RewardPillarCapacity(int stage) => stage == CampaignProgress.StageCount - 1 ? 3 : 4 + stage;

        public ArenaLayout(VoxelTerrain terrain, ChaseGrid navigation, IReadOnlyList<ArenaBox> obstacles, Vector3 start,
            int hazardCount, System.Random random, bool finalArena = false, int rewardPillars = 0)
        {
            var candidates = new List<(Vector3 point, float clearance)>();
            int inset = terrain.Extent - 8;
            int step = terrain.Width > VoxelTerrain.DiagnosticSpan ? 4 : 2;
            for (int z = -inset; z < inset; z += step)
            for (int x = -inset; x < inset; x += step)
            {
                float px = x + (float)random.NextDouble() * (step - .25f), pz = z + (float)random.NextDouble() * (step - .25f);
                Vector3 point = terrain.Ground(px, pz);
                if (finalArena && FinalArenaRelief.ScrapHeight(px, pz) > .6f) continue;
                if (!navigation.Reachable(point)) continue;
                float clearance = SiteClearance(point, obstacles);
                if (clearance > 2) candidates.Add((point, clearance));
            }

            var selected = new List<Vector3> { start };
            var quadrants = new[] { 0, 1, 2, 3 };
            for (int i = quadrants.Length - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (quadrants[i], quadrants[j]) = (quadrants[j], quadrants[i]);
            }

            float spacingScale = Mathf.Min(2.4f, terrain.Width / 144f);
            ShieldPillars = new Vector3[finalArena ? 4 : 0];
            for (int i = 0; i < ShieldPillars.Length; i++)
            {
                Vector3 summit = FinalArenaRelief.Summit(quadrants[i]);
                float x = summit.x + (float)random.NextDouble() * 3 - 1.5f;
                float z = summit.z + (float)random.NextDouble() * 3 - 1.5f;
                ShieldPillars[i] = terrain.Ground(x, z);
                selected.Add(ShieldPillars[i]);
            }
            Beacons = finalArena ? Array.Empty<Vector3>() : new Vector3[ObjectiveTracker.BeaconCount];
            if (!finalArena)
            {
                Defense = Pick(quadrants[0], 21 * spacingScale, 5, 1.8f);
                for (int i = 0; i < Beacons.Length; i++)
                    Beacons[i] = Pick(quadrants[i + 1], 19 * spacingScale, BeaconTower.InteractionRange, 1);
                Elite = Pick(random.Next(4), 20 * spacingScale, 2, 1);
            }
            Portal = Pick(random.Next(4), 39 * spacingScale, 3, .6f);
            for (int i = 0; i < BossSites.Length; i++) BossSites[i] = Pick(quadrants[i], 14 * spacingScale, EnemyController.BossClearance, 1.3f);
            Hazards = new Vector3[hazardCount];
            for (int i = 0; i < Hazards.Length; i++) Hazards[i] = Pick(quadrants[i % 4], 12 * spacingScale, 3.5f, 1.6f);
            RewardPillars = PlaceLoot(rewardPillars, 14 * spacingScale);
            Terminals = PlaceLoot(TerminalCapacity(finalArena), 11 * spacingScale);
            ScrapSites = PlaceLoot(ScrapCapacity(finalArena), 9 * spacingScale);

            Vector3[] PlaceLoot(int count, float spacing)
            {
                var sites = new List<Vector3>(count);
                float tightSpacing = Mathf.Max(5, spacing * .65f);
                for (int i = 0; i < count; i++)
                {
                    int quadrant = quadrants[i % quadrants.Length];
                    Vector3? site = Find(quadrant, spacing, 2, .65f) ??
                        Find(quadrant, tightSpacing, 2, .9f) ??
                        Find(quadrant, 5, 2, .9f) ??
                        Find(-1, 5, 2, .9f);
                    if (!site.HasValue) continue;
                    selected.Add(site.Value);
                    sites.Add(site.Value);
                }
                return sites.ToArray();
            }

            Vector3 Pick(int quadrant, float spacing, float clearance, float maxRelief)
            {
                Vector3? best = Find(quadrant, spacing, clearance, maxRelief);
                if (!best.HasValue) best = Find(quadrant, spacing * .7f, clearance, maxRelief);
                if (!best.HasValue) best = Find(-1, spacing * .7f, clearance, maxRelief);
                if (!best.HasValue) throw new InvalidOperationException("El terreno no dispone de una ubicación accesible para el objetivo.");
                selected.Add(best.Value);
                return best.Value;
            }

            Vector3? Find(int quadrant, float spacing, float clearance, float maxRelief)
            {
                Vector3? pick = null;
                int matches = 0;
                float squaredSpacing = spacing * spacing;
                foreach (var candidate in candidates)
                {
                    if (candidate.clearance <= clearance) continue;
                    Vector3 point = candidate.point;
                    if (quadrant >= 0 && quadrant != Quadrant(point)) continue;
                    bool separated = true;
                    foreach (Vector3 other in selected)
                    {
                        float dx = point.x - other.x, dz = point.z - other.z;
                        if (dx * dx + dz * dz >= squaredSpacing) continue;
                        separated = false;
                        break;
                    }
                    if (!separated || terrain.Relief(point, clearance) > maxRelief) continue;
                    if (random.Next(++matches) == 0) pick = point;
                }
                return pick;
            }
        }

        public static int Quadrant(Vector3 p) => (p.x >= 0 ? 1 : 0) + (p.z >= 0 ? 2 : 0);

        private static float SiteClearance(Vector3 point, IReadOnlyList<ArenaBox> obstacles)
        {
            // The largest placement clearance is five meters.
            float closest = 5.01f;
            for (int i = 0; i < obstacles.Count; i++)
            {
                var box = obstacles[i];
                float x = Mathf.Abs(point.x - box.position.x) - box.size.x * .5f;
                if (x >= closest) continue;
                float z = Mathf.Abs(point.z - box.position.z) - box.size.z * .5f;
                closest = Mathf.Min(closest, Mathf.Max(x, z));
                if (closest <= 2) break;
            }
            return closest;
        }

        public static bool ClearsObstacles(Vector3 point, float clearance, IReadOnlyList<ArenaBox> obstacles)
        {
            for (int i = 0; i < obstacles.Count; i++)
            {
                var box = obstacles[i];
                if (Mathf.Abs(point.x - box.position.x) <= box.size.x * .5f + clearance &&
                    Mathf.Abs(point.z - box.position.z) <= box.size.z * .5f + clearance)
                    return false;
            }
            return true;
        }
    }
}

