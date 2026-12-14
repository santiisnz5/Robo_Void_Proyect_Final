using System.Collections.Generic;
using UnityEngine;

namespace RobotSurvivor.Prototype
{
    public enum ProjectileKind { Kinetic, Missile, Ricochet, Piercing, DroneBolt, Explosive }
    public sealed class Projectile : MonoBehaviour
    {
        public const float Radius = .08f;
        private GameSession session;
        private Vector3 direction;
        private float damage, remaining;
        private EnemyController target;
        private int targetVersion;
        private bool flying;
        private MeshFilter model;
        private ProjectileKind kind;
        private WeaponId weapon;
        private float speed;
        private float blastRadius;
        private int bounces;
        // Projectile sweeps run sequentially on the main thread.
        private static readonly RaycastHit[] Impacts = new RaycastHit[256];
        private static int syncedFrame = -1;
        private Dictionary<EnemyController, int> hitVersions;
        private EnemyController[] candidates;
        public int BouncesRemaining => bounces;
        public Vector3 Direction => direction;

        private void Awake() => model = GetComponent<MeshFilter>();

        public void Launch(GameSession owner, Vector3 position, Vector3 aim, float amount, EnemyController homingTarget)
        {
            LaunchWeapon(owner, homingTarget != null ? WeaponId.HomingMissiles : WeaponId.NutGun,position,aim,amount,homingTarget,
                homingTarget != null ? ProjectileKind.Missile : ProjectileKind.Kinetic);
        }

        public void LaunchWeapon(GameSession owner, WeaponId id, Vector3 position, Vector3 aim, float amount, EnemyController homingTarget, ProjectileKind mode)
        {
            session = owner;
            weapon = id;
            kind = mode;
            hitVersions?.Clear();
            if (mode == ProjectileKind.Piercing || mode == ProjectileKind.Ricochet)
                hitVersions ??= new Dictionary<EnemyController, int>();
            if (mode == ProjectileKind.Ricochet && candidates == null)
                candidates = new EnemyController[owner.Settings.enemyPoolSize];
            if (aim.sqrMagnitude < .00001f) aim = Vector3.forward;
            aim.Normalize();
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(aim));
            direction = aim;
            damage = amount;
            var definition = owner.Catalog.Weapon(id);
            blastRadius = owner.Stats.WeaponAreaRadius(id);
            remaining = definition.lifetime;
            speed = definition.projectileSpeed * owner.Stats.ProjectileSpeedMultiplier * (mode == ProjectileKind.Missile ? .72f : 1);
            if (mode == ProjectileKind.Ricochet) speed *= 1 + .08f * (owner.Stats.WeaponLevel(id)-1);
            bounces = definition.bounces + Mathf.Max(0,owner.Stats.WeaponLevel(id)-1)/2;
            target = mode == ProjectileKind.Missile ? homingTarget : null;
            targetVersion = target != null ? target.Version : 0;
            if (model != null) model.sharedMesh = owner.Art.weaponProjectiles[(int)id];
            flying = true;
        }

        private void LateUpdate()
        {
            if (!flying || session == null || !session.IsPlaying) return;
            float dt = Mathf.Min(Time.deltaTime, remaining);
            if (dt <= 0) return;
            if (syncedFrame != Time.frameCount)
            {
                // Update moves the enemies and can teleport pooled enemies before these sweeps.
                Physics.SyncTransforms();
                syncedFrame = Time.frameCount;
            }
            if (target != null && target.gameObject.activeSelf && target.Version == targetVersion && !target.Health.IsDead)
            {
                direction = Vector3.RotateTowards(direction, (target.AimPoint - transform.position).normalized, 8 * dt, 0);
                transform.rotation = Quaternion.LookRotation(direction);
            }
            Vector3 origin = transform.position;
            float travel = speed * dt;
            LayerMask mask = session.Settings.projectileCollision;
            var impacts = Impacts;
            int count = Physics.SphereCastNonAlloc(origin, Radius, direction, impacts, travel, mask, QueryTriggerInteraction.Collide);
            if (count == impacts.Length)
            {
                impacts = Physics.SphereCastAll(origin, Radius, direction, travel, mask, QueryTriggerInteraction.Collide);
                count = impacts.Length;
            }

            RaycastHit wall = default, closest = default;
            float wallDistance = float.PositiveInfinity, enemyDistance = float.PositiveInfinity;
            EnemyController closestEnemy = null;
            for (int i = 0; i < count; i++)
            {
                var hit = impacts[i];
                var shape = hit.collider;
                if (shape is CharacterController) continue;
                if (!shape.isTrigger)
                {
                    if (hit.distance < wallDistance) { wall = hit; wallDistance = hit.distance; }
                    continue;
                }
                if (kind == ProjectileKind.Piercing || hit.distance >= enemyDistance || !TryEnemyHit(shape, out var enemy))
                    continue;
                closest = hit;
                closestEnemy = enemy;
                enemyDistance = hit.distance;
            }

            remaining -= dt;
            if (kind == ProjectileKind.Piercing)
            {
                for (int i = 0; i < count && session.IsPlaying; i++)
                {
                    var hit = impacts[i];
                    if (hit.distance >= wallDistance || !TryEnemyHit(hit.collider, out var enemy)) continue;
                    hitVersions[enemy] = enemy.Version;
                    session.DamageEnemy(enemy, damage);
                    session.ShowWeaponImpact(weapon, hit.distance == 0 ? origin : hit.point);
                }
                if (wallDistance <= travel)
                {
                    session.ShowWeaponImpact(weapon, wallDistance == 0 ? origin : wall.point);
                    Return();
                    return;
                }
            }
            else if (enemyDistance <= travel || wallDistance <= travel)
            {
                bool hitsEnemy = enemyDistance < wallDistance;
                ResolveImpact(hitsEnemy ? closest : wall, hitsEnemy ? closestEnemy : null, origin);
                return;
            }

            transform.position = origin + direction * travel;
            if (kind == ProjectileKind.Ricochet && model != null) model.transform.Rotate(0, dt * 900, 0, Space.Self);
            if (remaining <= 0) Return();
        }

        private bool TryEnemyHit(Collider shape, out EnemyController enemy)
        {
            enemy = null;
            return shape != null && shape.isTrigger && shape.TryGetComponent(out enemy) &&
                enemy.IsProjectileHitbox(shape) && enemy.isActiveAndEnabled && !enemy.Health.IsDead && !AlreadyHit(enemy);
        }

        private bool AlreadyHit(EnemyController enemy) =>
            hitVersions != null && hitVersions.TryGetValue(enemy, out int version) && version == enemy.Version;

        private void ResolveImpact(RaycastHit hit, EnemyController enemy, Vector3 origin)
        {
            Vector3 point = hit.distance == 0 ? origin : hit.point;
            Vector3 at = point + hit.normal * .05f;
            if (kind == ProjectileKind.DroneBolt) session.ShowWeaponImpact(weapon, at, WeaponImpact.Spark);
            else session.ShowWeaponImpact(weapon, at);
            if (kind is ProjectileKind.Missile or ProjectileKind.Explosive)
                session.Explode(origin + direction * Mathf.Max(0, hit.distance - .04f), damage, enemy,
                    blastRadius, ArsenalCatalog.Color(weapon));
            else if (enemy != null)
            {
                if (kind == ProjectileKind.Ricochet) hitVersions[enemy] = enemy.Version;
                session.DamageEnemy(enemy, damage);
            }

            if (kind != ProjectileKind.Ricochet || bounces-- <= 0 || remaining <= 0)
            {
                Return();
                return;
            }

            Vector3 bounce = origin + direction * hit.distance + hit.normal * .025f;
            direction = Vector3.Reflect(direction, hit.normal).normalized;
            if (enemy != null)
            {
                int found = session.Targets.Select(bounce, session.Stats.WeaponRange(weapon), candidates, candidates.Length);
                for (int i = 0; i < found; i++)
                {
                    var candidate = candidates[i];
                    if (AlreadyHit(candidate)) continue;
                    direction = (candidate.AimPoint - bounce).normalized;
                    break;
                }
            }
            transform.SetPositionAndRotation(bounce, Quaternion.LookRotation(direction));
        }

        private void Return()
        {
            if (!flying) return;
            flying = false;
            target = null;
            session.ReturnProjectile(this);
        }
    }
}

