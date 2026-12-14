using UnityEngine;
using Unity.Profiling;
namespace RobotSurvivor.Prototype
{
    public enum EnemyKind { Basic, Runner, Tank, Gunner, Elite, Boss, Swarm, Sniper, Kamikaze, Miniboss }
    [RequireComponent(typeof(CharacterController), typeof(Damageable))]
    public sealed partial class EnemyController : MonoBehaviour
    {
        private static readonly ProfilerMarker LogicMarker = new ProfilerMarker("RobotSurvivor.EnemyDecision");
        private GameSession session;
        private CharacterController controller;
        private BoxCollider projectileBody, projectileDetail;
        private Damageable health;
        private EnemyVisual visual;
        private SniperTactics sniper;
        private float verticalSpeed, attackCooldown, windup, charge, fuseRemaining;
        private float sectorCadence = 1;
        public float MovementSpeed { get; private set; }
        public float AttackDamage { get; private set; }
        private Vector3 direction;
        private Vector3 knockbackVelocity;
        private float slowUntil, slowAmount, radiationSlowUntil, stunnedUntil;
        public bool IsStunned => Time.time < stunnedUntil;
        internal void Stun(float duration)
        {
            if (Kind == EnemyKind.Boss) duration *= .5f;
            stunnedUntil = Mathf.Max(stunnedUntil, Time.time + duration);
            windup = charge = 0;
            guardianBurstRemaining = 0;
            attackCooldown = Mathf.Max(attackCooldown, duration);
            if (Kind == EnemyKind.Sniper) sniper?.Interrupt();
        }
        public float SlowMultiplier => 1 - Mathf.Max(Time.time < slowUntil ? slowAmount : 0,
            Time.time < radiationSlowUntil ? RadioactivePulse.SlowFraction : 0);
        internal void SlowFromRadiation(float duration) => radiationSlowUntil = Time.time + duration;
        public void Slow(float fraction, float duration)
        { slowAmount = Time.time >= slowUntil ? Mathf.Clamp01(fraction) : Mathf.Max(slowAmount,Mathf.Clamp01(fraction)); slowUntil = Time.time+duration; }
        public void Push(Vector3 velocity)
        {
            if (fuseRemaining > 0) return;
            knockbackVelocity = Vector3.ClampMagnitude(knockbackVelocity+Vector3.ProjectOnPlane(velocity,Vector3.up)*(Kind == EnemyKind.Boss ? .2f : Kind == EnemyKind.Tank ? .65f : 1),12);
        }
        private bool stationary;
        private float emergenceRemaining, emergenceDuration, emergenceDepth;
        public bool IsEmerging => emergenceRemaining > 0;
        internal bool CanRelocate => !stationary && !IsEmerging && !health.IsDead && Kind != EnemyKind.Boss && fuseRemaining <= 0;
        private float defaultRadius, defaultHeight;
        private Vector3 defaultCenter;
        public const float BossScale = 2.8f;
        public const float BossClearance = 3.2f;
        public const float BossHeight = 5.6f;
        public const float MinibossScale = 2.65f, MinibossClearance = 2.4f, MinibossHeight = MinibossScale * 2;
        internal const float KamikazeRadius = .88f, KamikazeHeight = 2.28f, KamikazeBlastRadius = 5.2f;
        private const float KamikazeArmDistance = 3f, KamikazeFuseTime = .5f;
        private int attackNumber;
        public int Version { get; private set; }
        public EnemyKind Kind { get; private set; }
        public SwarmWave Wave { get; private set; }
        public Damageable Health => health;

        internal void ChangeSwarmTier(SwarmWave wave)
        {
            float ratio = SectorEncounters.StatMultiplier(wave) / (float)SectorEncounters.StatMultiplier(Wave);
            Wave = wave;
            health.SetMaximumPreservingFraction(SectorEncounters.FinalSwarmHealth(session.Campaign.StageIndex, wave));
            MovementSpeed *= ratio;
            AttackDamage *= ratio;
            sectorCadence *= ratio;
            attackCooldown /= ratio;
            visual?.SetSwarmAppearance(Wave, MovementSpeed);
        }
        internal Vector3? MinibossHealthAnchor => visual?.MinibossHealthAnchor;
        public float Armor => Kind switch
        {
            EnemyKind.Tank => 30, EnemyKind.Miniboss => 25,
            EnemyKind.Boss when guardianRecovery <= 0 => 20, _ => 0
        };
        public Vector3 AimPoint => Kind == EnemyKind.Gunner && visual != null ? visual.DroneAimPoint :
            transform.position + Vector3.up * transform.localScale.y * (Kind == EnemyKind.Sniper ? 1.65f : Kind == EnemyKind.Boss ? .95f : 1);
        public Vector3 FirePoint => Kind switch
        {
            EnemyKind.Sniper when visual?.Sniper != null => visual.Sniper.Muzzle,
            EnemyKind.Gunner when visual != null => visual.ProjectileOrigin,
            _ => AimPoint
        };
        public float ExperienceValue => session.Settings.enemyExperience * (Kind switch
        {
            EnemyKind.Boss => 25, EnemyKind.Miniboss => 10, EnemyKind.Elite => 4,
            EnemyKind.Tank or EnemyKind.Sniper => 2, _ => 1
        });
        public string AttackLabel => HasSectorGuardianPatterns ? SectorGuardianAttackLabel :
            fuseRemaining > 0 ? "Detonación inestable" :
            Kind == EnemyKind.Sniper && sniper?.IsLocking == true ? "Fijación láser" :
            windup > 0 ? ((attackNumber % 2 == 0 && Kind == EnemyKind.Boss) ? "Preparando descarga circular" : Kind == EnemyKind.Gunner ? "Disparo marcado" : "Preparando embestida") : "";
        private void Awake()
        {
            controller = GetComponent<CharacterController>(); health = GetComponent<Damageable>(); health.Died += OnDied;
            defaultRadius = controller.radius; defaultHeight = controller.height; defaultCenter = controller.center;
            visual = GetComponent<EnemyVisual>();
            projectileBody = CreateProjectileHitbox();
            projectileDetail = CreateProjectileHitbox();
        }

        private BoxCollider CreateProjectileHitbox()
        {
            var hitbox = gameObject.AddComponent<BoxCollider>();
            hitbox.isTrigger = true;
            hitbox.excludeLayers = ~0;
            return hitbox;
        }

        private void FitProjectileHitboxes(EnemyKind kind)
        {
            // Local bounds, before the per-archetype scale is applied.
            var (body, detail) = kind switch
            {
                EnemyKind.Gunner => (
                    new Bounds(new Vector3(0, 1.2f, 0), new Vector3(1.17f, 1.15f, 1.25f)),
                    new Bounds(new Vector3(0, 1.2f, 0), new Vector3(2.5f, .5f, .85f))),
                EnemyKind.Boss => (
                    new Bounds(new Vector3(0, .62f, 0), new Vector3(2.13f, 1.24f, 2.25f)),
                    new Bounds(new Vector3(0, 1.52f, 0), new Vector3(1.55f, .86f, 1.55f))),
                EnemyKind.Sniper => (
                    new Bounds(new Vector3(0, .81f, 0), new Vector3(.98f, 1.62f, .72f)),
                    new Bounds(new Vector3(0, 2.27f, .04f), new Vector3(1.28f, 1.64f, .94f))),
                EnemyKind.Kamikaze => (
                    new Bounds(new Vector3(0, .99f, 0), new Vector3(.83f, 1.98f, 1.87f)),
                    new Bounds(new Vector3(0, 1.02f, 0), new Vector3(1.75f, .96f, 1.58f))),
                _ => (
                    new Bounds(new Vector3(0, .5f, 0), new Vector3(.82f, 1f, .75f)),
                    new Bounds(new Vector3(0, 1.34f, 0), new Vector3(kind is EnemyKind.Tank or EnemyKind.Miniboss ? 1.85f : 1.55f, 1.18f, .95f)))
            };
            projectileBody.center = body.center;
            projectileBody.size = body.size;
            projectileDetail.center = detail.center;
            projectileDetail.size = detail.size;
        }

        internal bool IsProjectileHitbox(Collider shape) => !IsEmerging && (shape == projectileBody || shape == projectileDetail);

        public void Initialize(GameSession owner, Vector3 position, bool standStill, float strength, EnemyKind kind = EnemyKind.Basic,
            SwarmWave wave = SwarmWave.None, float? maximumHealth = null)
        {
            session = owner; stationary = standStill; Kind = kind; Version++; attackNumber = 0;
            Wave = kind == EnemyKind.Swarm || wave == SwarmWave.Rush ? wave : SwarmWave.None;
            ResetGuardianPattern();
            emergenceRemaining = 0;
            slowUntil = slowAmount = radiationSlowUntil = stunnedUntil = 0; knockbackVelocity = Vector3.zero;
            float scale = kind switch
            {
                EnemyKind.Boss => BossScale, EnemyKind.Miniboss => MinibossScale, EnemyKind.Tank => 1.25f,
                EnemyKind.Swarm => .58f, EnemyKind.Runner => .82f, _ => 1
            };
            controller.enabled = false;
            var (radius, height, center) = kind switch
            {
                EnemyKind.Sniper => (SniperTactics.Radius, SniperTactics.Height, Vector3.up * (SniperTactics.Height * .5f)),
                EnemyKind.Kamikaze => (KamikazeRadius, KamikazeHeight, Vector3.up * (KamikazeHeight * .5f)),
                EnemyKind.Boss => (.95f, BossHeight / BossScale, Vector3.up),
                EnemyKind.Miniboss => (.72f, MinibossHeight / MinibossScale, Vector3.up),
                EnemyKind.Gunner => (.55f, 2.5f, Vector3.up * 1.25f),
                _ => (defaultRadius, defaultHeight, defaultCenter)
            };
            controller.radius = radius;
            controller.height = height;
            controller.center = center;
            transform.SetPositionAndRotation(position, Quaternion.identity); transform.localScale = Vector3.one * scale; controller.enabled = true;
            FitProjectileHitboxes(kind);
            int sector = owner.Campaign.StageIndex;
            bool finalSwarm = SectorEncounters.IsFinalSwarm(Wave);
            float waveMultiplier = SectorEncounters.StatMultiplier(Wave);
            sectorCadence = finalSwarm ? waveMultiplier : 1 + sector * .08f;
            float scaledHealth;
            if (finalSwarm)
            {
                scaledHealth = SectorEncounters.FinalSwarmHealth(sector, Wave);
                MovementSpeed = owner.Settings.enemySpeed * 1.95f * waveMultiplier;
                AttackDamage = owner.Settings.enemyDamage * waveMultiplier;
            }
            else if (SectorEncounters.RegularEnemyStats(sector, kind) is { } regular)
            {
                scaledHealth = regular.Health * strength;
                MovementSpeed = regular.Speed;
                AttackDamage = regular.Damage;
            }
            else
            {
                var stats = kind == EnemyKind.Boss ? SectorEncounters.GuardianStats(sector) :
                    SectorEncounters.MinibossStats(sector, false);
                scaledHealth = stats.Health * strength;
                MovementSpeed = stats.Speed;
                AttackDamage = stats.Damage;
            }
            health.Initialize(maximumHealth ?? scaledHealth);
            attackCooldown = 1.1f / waveMultiplier; verticalSpeed = windup = charge = fuseRemaining = 0; direction = Vector3.zero;
            visual?.Initialize(owner, kind, MovementSpeed);
            visual?.SetSwarmAppearance(Wave, MovementSpeed);
            if (kind == EnemyKind.Sniper && visual != null)
            {
                sniper ??= new SniperTactics(this);
                sniper.Initialize(owner, visual.Sniper);
            }
            session.RegisterEnemy(this);
        }
        public void Recover(Vector3 feet)
        {
            emergenceRemaining = 0;
            controller.enabled = false;
            transform.position = feet;
            verticalSpeed = windup = charge = fuseRemaining = 0;
            ResetGuardianPattern();
            knockbackVelocity = Vector3.zero;
            controller.enabled = true;
            visual?.ResetPose();
            sniper?.Reset();
        }

        internal void BeginEmergence(Color color)
        {
            if (visual == null) return;
            emergenceRemaining = emergenceDuration = Kind is EnemyKind.Miniboss or EnemyKind.Boss ? 1.05f : .68f;
            emergenceDepth = Kind is EnemyKind.Elite or EnemyKind.Miniboss ? 3.25f : controller.height + .45f;
            visual.BeginEmergence(emergenceDepth);
            Vector3 ground = transform.position;
            ground.y = session.World.Current.Terrain.Surface(ground.x, ground.z) + .08f;
            session.ShowEffect(ground, color, Mathf.Max(.9f, controller.radius * transform.localScale.x + .35f));
        }

        private void Update()
        {
            if (session == null || health.IsDead) return;
            if (IsEmerging)
            {
                if (!session.IsPlaying && !(Kind == EnemyKind.Boss && session.State == RunState.Transitioning)) return;
                float step = session.IsPlaying ? Time.deltaTime : Time.unscaledDeltaTime;
                emergenceRemaining = Mathf.Max(0, emergenceRemaining - step);
                float progress = 1 - emergenceRemaining / emergenceDuration;
                visual.SetEmergenceDepth(Mathf.SmoothStep(emergenceDepth, 0, Mathf.InverseLerp(.12f, 1, progress)));
                return;
            }
            if (!session.IsPlaying) return;
            if (fuseRemaining > 0)
            {
                fuseRemaining = Mathf.Max(0, fuseRemaining - Time.deltaTime);
                if (fuseRemaining > 0) ShowKamikazeFuse();
                else session.DetonateKamikaze(this);
                return;
            }
            if (knockbackVelocity.sqrMagnitude > .001f)
            { controller.Move(knockbackVelocity*Time.deltaTime); knockbackVelocity *= Mathf.Exp(-8*Time.deltaTime); }
            if (stationary) return;
            if (IsStunned)
            {
                float stoppedDt = Time.deltaTime;
                if (controller.isGrounded && verticalSpeed < 0) verticalSpeed = -2;
                verticalSpeed += session.Settings.gravity * stoppedDt;
                controller.Move(Vector3.up * (verticalSpeed * stoppedDt));
                visual?.Tick(Vector3.zero, stoppedDt, false, controller.isGrounded, session.Player.transform.position + Vector3.up);
                if (transform.position.y < -10) session.RemoveLostEnemy(this);
                return;
            }
            Vector3 difference = session.Player.transform.position - transform.position;
            Vector3 flat = new Vector3(difference.x, 0, difference.z);
            float dt = Time.deltaTime;
            attackCooldown -= dt;
            using (LogicMarker.Auto())
            {
                direction = flat.sqrMagnitude > .0001f ? flat.normalized : Vector3.zero;
            }
            if (controller.isGrounded && verticalSpeed < 0) verticalSpeed = -2;
            verticalSpeed += session.Settings.gravity * dt;
            if (Kind == EnemyKind.Sniper && sniper != null)
            {
                Vector3 tactic = sniper.Tick(flat, dt) * MovementSpeed * SlowMultiplier;
                MoveAndAnimate(tactic, dt, false);
                if (transform.position.y < -10) session.RemoveLostEnemy(this);
                return;
            }
            if (Kind == EnemyKind.Kamikaze)
            {
                TickKamikaze(difference, dt);
                return;
            }
            if (HasSectorGuardianPatterns)
            {
                TickSectorGuardian(flat, dt);
                if (transform.position.y < -10) session.RemoveLostEnemy(this);
                return;
            }
            if (windup > 0)
            {
                windup -= dt;
                if (windup <= 0)
                {
                    if (Kind == EnemyKind.Boss && visual != null)
                        FireGuardianCannons(session.Player.transform.position + Vector3.up);
                    if (Kind == EnemyKind.Gunner)
                    {
                        if (ClearSight())
                        {
                            Vector3 origin = FirePoint;
                            session.FireEnemy(origin, (session.Player.transform.position + Vector3.up - origin).normalized, AttackDamage);
                            visual?.FireProjectile();
                        }
                    }
                    else if (Kind == EnemyKind.Boss && attackNumber % 2 == 0)
                    {
                        for (int i = 0; i < 10; i++) { float a = i * Mathf.PI * .2f; session.FireEnemy(AimPoint, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), AttackDamage); }
                    }
                    else charge = .75f;
                    attackCooldown = (Kind == EnemyKind.Gunner ? 2.5f : Kind == EnemyKind.Boss ? 4 : 4.5f) / sectorCadence;
                }
            }
            else if (charge <= 0 && attackCooldown <= 0 &&
                (Kind is EnemyKind.Gunner or EnemyKind.Elite or EnemyKind.Boss or EnemyKind.Miniboss) && flat.sqrMagnitude < 400 && ClearSight())
            {
                attackNumber++; windup = Kind is EnemyKind.Boss or EnemyKind.Miniboss ? 1 : .7f;
                session.ShowEffect(transform.position + Vector3.up * .08f, VoxelPalette.Elite, 2);
            }
            Vector3 horizontal = direction * MovementSpeed * SlowMultiplier;
            if (charge > 0) { charge = Mathf.Max(0, charge - dt); horizontal = direction * 11 * SlowMultiplier; }
            MoveAndAnimate(horizontal, dt, charge > 0);
            if (horizontal.sqrMagnitude > .01f) transform.rotation = Quaternion.LookRotation(horizontal);
            float reach = Kind is EnemyKind.Boss or EnemyKind.Miniboss
                ? Mathf.Pow(controller.radius * transform.localScale.x + .95f, 2)
                : Kind == EnemyKind.Tank ? 3 : 2.1f;
            if (flat.sqrMagnitude < reach && Mathf.Abs(difference.y) < 2.5f && (attackCooldown <= 0 || charge > 0) && ClearSight())
            {
                session.ReceiveDamage(AttackDamage); if (Kind == EnemyKind.Basic || Kind == EnemyKind.Runner || Kind == EnemyKind.Tank || Kind == EnemyKind.Swarm) attackCooldown = session.Settings.enemyAttackInterval / sectorCadence;
            }
            if (transform.position.y < -10) session.RemoveLostEnemy(this);
        }

        private CollisionFlags MoveAndAnimate(Vector3 horizontal, float dt, bool charging, Vector3? aim = null)
        {
            Vector3 before = transform.position;
            var collisions = controller.Move((horizontal + Vector3.up * verticalSpeed) * dt);
            visual?.Tick(transform.position - before, dt, charging, controller.isGrounded, aim ?? session.Player.transform.position + Vector3.up);
            return collisions;
        }

        private void TickKamikaze(Vector3 toPlayer, float dt)
        {
            if (controller.isGrounded && toPlayer.sqrMagnitude <= KamikazeArmDistance * KamikazeArmDistance && ClearSight())
            {
                fuseRemaining = KamikazeFuseTime;
                knockbackVelocity = Vector3.zero;
                ShowKamikazeFuse();
                return;
            }
            Vector3 movement = direction * MovementSpeed * SlowMultiplier;
            if (movement.sqrMagnitude > .01f) transform.rotation = Quaternion.LookRotation(movement);
            MoveAndAnimate(movement, dt, false);
            if (transform.position.y < -10) session.RemoveLostEnemy(this);
        }

        private void ShowKamikazeFuse()
        {
            visual?.Kamikaze?.ShowFuse(session.World.Current.Terrain, transform.position,
                KamikazeFuseTime - fuseRemaining, KamikazeBlastRadius);
        }

        private bool ClearSight()
        {
            Vector3 origin = FirePoint;
            if (Kind == EnemyKind.Gunner && Physics.Linecast(AimPoint, origin, session.Settings.solidWorld, QueryTriggerInteraction.Ignore)) return false;
            return !Physics.Linecast(origin, session.Player.transform.position + Vector3.up, session.Settings.solidWorld, QueryTriggerInteraction.Ignore);
        }

        private void OnDied() { if (session != null) session.EnemyDefeated(this); }
        private void OnDisable()
        {
            sniper?.Reset();
            if (Kind != EnemyKind.Kamikaze) return;
            fuseRemaining = 0;
            visual?.Kamikaze?.Reset();
        }
        private void OnDestroy() { if (health != null) health.Died -= OnDied; }
    }
}
