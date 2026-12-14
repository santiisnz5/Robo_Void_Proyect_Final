using UnityEngine;

namespace RobotSurvivor.Prototype
{
    internal sealed class SniperTactics
    {
        internal const float Radius = .42f, Height = 3.1f;
        private const float LockTime = 2f;
        private const float NearDistance = 16f, PreferredDistance = 27f, MaxDistance = 48f;
        private const float SearchInterval = .32f, SearchStep = 4.5f;
        private static readonly float[] SearchAngles = { 0, 45, -45, 90, -90, 135, -135, 180 };
        private readonly EnemyController enemy;
        private GameSession session;
        private SniperVisual visual;
        private float lockRemaining, cooldown, nextSearch;
        private Vector3 vantage;

        internal SniperTactics(EnemyController enemy) => this.enemy = enemy;
        internal bool IsLocking => lockRemaining > 0;

        internal void Initialize(GameSession owner, SniperVisual model)
        {
            session = owner;
            visual = model;
            Reset();
        }

        internal void Reset()
        {
            lockRemaining = cooldown = nextSearch = 0;
            vantage = enemy.transform.position;
            visual?.ClearLaser();
        }

        internal void Interrupt()
        {
            lockRemaining = 0;
            cooldown = .75f;
            visual.ClearLaser();
        }

        internal Vector3 Tick(Vector3 flat, float dt)
        {
            Vector3 position = enemy.transform.position;
            Vector3 target = session.Player.transform.position + Vector3.up;
            float distance = flat.magnitude;
            Vector3 toward = distance > .001f ? flat / distance : enemy.transform.forward;
            enemy.transform.rotation = Quaternion.LookRotation(toward);
            visual.Aim(target);
            // When the player rushes inside the length of the cannon, fire from its base.
            Vector3 pivot = visual.Pivot;
            Vector3 origin = (target - pivot).sqrMagnitude > SniperVoxelModels.MuzzleReach * SniperVoxelModels.MuzzleReach
                ? visual.Muzzle : pivot;
            int solid = session.Settings.solidWorld;
            bool visible = (IsLocking || distance <= MaxDistance) &&
                !Physics.Linecast(position + Vector3.up * SniperVisual.CannonOffset.y, origin, solid, QueryTriggerInteraction.Ignore) &&
                ShotLaneClear(origin, target, solid);
            var terrain = session.World.Current.Terrain;

            if (IsLocking)
            {
                if (!visible) Interrupt();
                else
                {
                    lockRemaining = Mathf.Max(0, lockRemaining - dt);
                    if (IsLocking) visual.ShowLaser(terrain, origin, target, 1 - lockRemaining / LockTime);
                    else
                    {
                        visual.ClearLaser();
                        if (session.FireSniper(origin, target - origin, enemy.AttackDamage))
                        {
                            visual.Fire();
                            session.PlaySound(SoundCue.Shot);
                            session.ShowEffect(origin, SniperVoxelModels.Laser, .65f);
                        }
                        cooldown = 3.4f;
                    }
                    return Vector3.zero;
                }
            }

            cooldown = Mathf.Max(0, cooldown - dt);
            if (visible && distance >= NearDistance)
            {
                if (cooldown <= 0)
                {
                    lockRemaining = LockTime;
                    visual.ShowLaser(terrain, origin, target, 0);
                }
                nextSearch = 0;
                return Vector3.zero;
            }

            nextSearch -= dt;
            if (nextSearch <= 0)
            {
                nextSearch = SearchInterval;
                vantage = FindVantage(terrain, position, target, toward, distance);
            }
            Vector3 step = vantage - position;
            step.y = 0;
            return step.sqrMagnitude > .09f ? step.normalized : Vector3.zero;
        }

        private Vector3 FindVantage(VoxelTerrain terrain, Vector3 position, Vector3 target, Vector3 toward, float distance)
        {
            bool retreating = distance < NearDistance;
            Vector3 heading = retreating ? -toward : toward;
            float edge = terrain.Extent - 5;
            float bestScore = float.NegativeInfinity;
            Vector3 best = position;
            LayerMask obstacles = session.Settings.obstacles;
            foreach (float angle in SearchAngles)
            {
                Vector3 direction = Quaternion.Euler(0, angle, 0) * heading;
                Vector3 candidate = position + direction * SearchStep;
                if (Mathf.Abs(candidate.x) > edge || Mathf.Abs(candidate.z) > edge) continue;
                candidate = terrain.Ground(candidate.x, candidate.z);
                if (Mathf.Abs(candidate.y - position.y) > 1.05f || !session.Navigation.Reachable(candidate)) continue;
                Vector3 offset = target - candidate;
                offset.y = 0;
                float range = offset.magnitude;
                if (retreating && range <= distance) continue;
                if (Physics.CapsuleCast(position + Vector3.up * .52f, position + Vector3.up * (Height - Radius),
                    Radius, direction, SearchStep, obstacles, QueryTriggerInteraction.Ignore)) continue;
                Vector3 pivot = candidate + Quaternion.LookRotation(range > .01f ? offset : toward) * SniperVisual.CannonOffset;
                bool hasLane = ShotLaneClear(pivot, target, session.Settings.solidWorld);
                float score = -Mathf.Abs(range - PreferredDistance) + (hasLane ? 16 : 0);
                if (score <= bestScore) continue;
                bestScore = score;
                best = candidate;
            }
            return best;
        }

        private static bool ShotLaneClear(Vector3 from, Vector3 to, int layers)
        {
            Vector3 delta = to - from;
            float distance = delta.magnitude;
            // Match the swept projectile so a laser never locks through a gap the shot cannot fit.
            float radius = EnemyProjectile.SniperRadius;
            return distance > .001f &&
                !Physics.CheckSphere(from, radius, layers, QueryTriggerInteraction.Ignore) &&
                !Physics.SphereCast(from, radius, delta / distance, out _, distance, layers, QueryTriggerInteraction.Ignore);
        }
    }
}
