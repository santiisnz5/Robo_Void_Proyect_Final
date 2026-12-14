using UnityEngine;
using Unity.Profiling;
namespace RobotSurvivor.Prototype
{
    public sealed class TargetSelector
    {
        private static readonly ProfilerMarker Marker = new ProfilerMarker("RobotSurvivor.TargetSelection");
        private readonly GameSession session;
        private EnemyController[] sorted;
        private float[] distances;
        public TargetSelector(GameSession owner, int capacity) { session = owner; sorted = new EnemyController[capacity]; distances = new float[capacity]; }
        public bool Visible(Vector3 origin, EnemyController enemy)
        {
            if (enemy == null || !enemy.gameObject.activeSelf || enemy.Health.IsDead || enemy.IsEmerging) return false;
            Vector3 delta = enemy.AimPoint - origin;
            return delta.sqrMagnitude < .00001f || !Physics.Raycast(origin, delta.normalized, delta.magnitude, session.Settings.solidWorld, QueryTriggerInteraction.Ignore);
        }
        public int Select(Vector3 origin, float range, EnemyController[] output, int limit)
        {
            using (Marker.Auto())
            {
                int count = 0; float squaredRange = range * range;
                int enemyCount = session.Enemies.Count;
                if (enemyCount > sorted.Length)
                {
                    int size = Mathf.NextPowerOfTwo(enemyCount);
                    System.Array.Resize(ref sorted, size);
                    System.Array.Resize(ref distances, size);
                }
                for (int i = 0; i < enemyCount; i++)
                {
                    var enemy = session.Enemies[i]; if (enemy == null || enemy.Health.IsDead || enemy.IsEmerging) continue;
                    float d = (enemy.AimPoint - origin).sqrMagnitude; if (d > squaredRange) continue;
                    sorted[count] = enemy;
                    distances[count++] = d;
                }
                System.Array.Sort(distances, sorted, 0, count);
                int found = 0; limit = Mathf.Min(limit, output.Length);
                for (int i = 0; i < count && found < limit; i++) if (Visible(origin, sorted[i])) output[found++] = sorted[i];
                return found;
            }
        }
    }
}
