using UnityEngine;

namespace RobotSurvivor.Prototype
{
    [RequireComponent(typeof(CharacterController))]
    [DefaultExecutionOrder(-10)]
    public sealed class ThirdPersonMotor : MonoBehaviour
    {
        private CharacterController controller;
        private RobotMounts mounts;
        private RobotLocomotion locomotion;
        private GameSession session;
        private PrototypeSettings settings;
        private PrototypeInput input;
        private float verticalSpeed, dodgeRemaining, dodgeCooldown;
        private float dodgeStarted, evasionDuration, blinkHidden, straightTime, skateTrailDistance, trailTime;
        private Vector3 dodgeDirection, glide, straightDirection;
        private bool voltaic, perfectDodge, movedOnGround;
        private ChassisMotionEffects motionEffects;
        private Vector3 visualScale;
        public bool IsDodging => dodgeRemaining > 0 || voltaic;
        public bool IsJumping { get; private set; }
        public float DodgeCooldown => Mathf.Max(0, dodgeCooldown) / (session?.Stats?.DodgeRecoveryRate ?? 1);

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            mounts = GetComponent<RobotMounts>();
            locomotion = GetComponent<RobotLocomotion>();
            if (mounts != null) visualScale = mounts.VisualRoot.localScale;
        }
        public void Initialize(GameSession owner, PrototypeSettings configuration, PrototypeInput controls)
        {
            session = owner;
            settings = configuration;
            input = controls;
            motionEffects = new ChassisMotionEffects(owner);
        }

        public void Teleport(Vector3 feetPosition)
        {
            SetPosition(feetPosition);
            mounts?.ResetHeading();
            locomotion?.ResetPose();
            if (mounts != null)
            {
                mounts.VisualRoot.localPosition = Vector3.zero;
                mounts.VisualRoot.localScale = visualScale;
                mounts.VisualRoot.gameObject.SetActive(true);
            }
            verticalSpeed = dodgeCooldown = dodgeRemaining = blinkHidden = straightTime = skateTrailDistance = trailTime = 0;
            glide = straightDirection = Vector3.zero;
            IsJumping = voltaic = perfectDodge = movedOnGround = false;
            motionEffects?.Reset();
            motionEffects?.Prepare(session.SelectedChassis);
        }

        private void SetPosition(Vector3 position)
        {
            controller.enabled = false;
            transform.position = position;
            controller.enabled = true;
        }

        internal bool CanWalkPortalPath(Vector3 from, Vector3 to)
        {
            float radius = controller.radius;
            Vector3 lower = controller.center - Vector3.up * (controller.height * .5f - radius);
            Vector3 upper = controller.center + Vector3.up * (controller.height * .5f - radius);
            int blockers = (int)settings.obstacles | (1 << 14);
            Vector3 path = to - from;
            return !Physics.CheckCapsule(from + lower, from + upper, radius, blockers, QueryTriggerInteraction.Ignore) &&
                !Physics.CapsuleCast(from + lower, from + upper, radius, path.normalized, out _, path.magnitude,
                    blockers, QueryTriggerInteraction.Ignore);
        }

        internal void MoveThroughPortal(Vector3 feet, Vector3 heading, float dt, float scale)
        {
            Vector3 oldPosition = transform.position;
            controller.Move(feet - oldPosition);
            var chassis = session.SelectedChassis;
            if (mounts != null)
            {
                mounts.VisualRoot.gameObject.SetActive(true);
                mounts.VisualRoot.localScale = visualScale * scale;
                mounts.FaceMovement(heading, dt, 15);
                float hover = chassis == RobotChassisId.TeslaV ? .125f : chassis == RobotChassisId.AeroX ? .07f : 0;
                mounts.VisualRoot.localPosition = Vector3.up * hover;
            }
            locomotion?.Tick(transform.position - oldPosition, dt, false, true, chassis: chassis);
        }

        internal void PrepareDeployment() => motionEffects.PrepareParticles();

        internal void PoseDeployment(float height, float dt, bool landed)
        {
            if (mounts != null) mounts.VisualRoot.localPosition = Vector3.up * height;
            locomotion?.Tick(Vector3.zero, dt, false, landed, jumping: !landed, rise: -.55f);
            motionEffects.Tick(dt);
        }

        internal void ShowDeploymentExhaust()
        {
            if (locomotion != null)
                motionEffects.DeploymentExhaust(locomotion.HeelPosition(false), locomotion.HeelPosition(true));
        }

        internal void ShowDeploymentImpact(Vector3 feet) => motionEffects.DeploymentImpact(feet);

        internal bool TryPerfectDodge()
        {
            if (session.SelectedChassis != RobotChassisId.Azel || !IsDodging || perfectDodge ||
                Time.time - dodgeStarted > .12f) return false;
            perfectDodge = true;
            session.Weapon.RefreshCooldowns();
            session.ShowEffect(transform.position + Vector3.up * .2f, AzelVoxelModels.Cyan, 1.4f);
            session.Notify("ESQUIVA PERFECTA · ARMAS RECARGADAS", 1.2f);
            return true;
        }

        internal void ClearMotionEffects() => motionEffects?.Reset();

        private void Update()
        {
            if (session == null || !session.IsPlaying) return;
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            dodgeCooldown -= dt * session.Stats.DodgeRecoveryRate;
            dodgeRemaining = Mathf.Max(0, dodgeRemaining - dt);
            if (blinkHidden > 0)
            {
                blinkHidden -= dt;
                if (blinkHidden <= 0 && mounts != null) mounts.VisualRoot.gameObject.SetActive(true);
            }
            var chassis = session.SelectedChassis;
            Quaternion cameraHeading = Quaternion.Euler(0, session.FollowCamera.Yaw, 0);
            Vector2 axes = input.Move;
            Vector3 move = cameraHeading * new Vector3(axes.x, 0, axes.y);
            move = Vector3.ClampMagnitude(move, 1);
            bool grounded = controller.isGrounded;
            if (grounded && verticalSpeed < 0) verticalSpeed = -2;
            float launchSpeed = Mathf.Sqrt(Mathf.Max(0, -2 * settings.gravity * session.Stats.JumpHeight));
            bool takeoff = grounded && !IsJumping && !IsDodging && input.JumpPressed && launchSpeed > 0;
            if (takeoff)
            {
                verticalSpeed = launchSpeed;
                IsJumping = true;
            }
            if (!takeoff && input.DodgePressed && dodgeCooldown <= 0 && !IsDodging)
            {
                Vector3 fallback = cameraHeading * (chassis == RobotChassisId.Azel ? Vector3.right : Vector3.forward);
                StartEvasion(chassis, move.sqrMagnitude > .01f ? move.normalized : fallback, grounded);
            }
            float gravity = voltaic ? -36 : settings.gravity;
            float verticalDelta = (verticalSpeed + gravity * dt * .5f) * dt;
            verticalSpeed += gravity * dt;
            Vector3 horizontal = GroundMotion(chassis, move, grounded, dt);
            bool evading = IsDodging;
            if (evading)
            {
                float speed = chassis switch
                {
                    RobotChassisId.AeroX or RobotChassisId.BioCore => 0,
                    RobotChassisId.TeslaV => 11f,
                    RobotChassisId.Pyros => 22f,
                    RobotChassisId.Azel => 28f,
                    _ => settings.dodgeSpeed
                };
                horizontal = dodgeDirection * speed;
                if (chassis == RobotChassisId.Azel)
                {
                    trailTime -= dt;
                    if (trailTime <= 0) { motionEffects.Trail(transform.position, dodgeDirection); trailTime = .025f; }
                }
            }
            Vector3 before = transform.position;
            CollisionFlags contact = controller.Move(horizontal * dt + Vector3.up * verticalDelta);
            if ((contact & CollisionFlags.Above) != 0 && verticalSpeed > 0) verticalSpeed = 0;
            if ((contact & CollisionFlags.Below) != 0 && verticalSpeed <= 0)
            {
                if (voltaic)
                {
                    voltaic = false;
                    motionEffects.TeslaArc(transform.position);
                }
                IsJumping = false;
                verticalSpeed = -2;
            }
            Vector3 displacement = transform.position - before;
            Vector3 planar = new Vector3(displacement.x, 0, displacement.z);
            float minimumTravel = RobotLocomotion.MinimumGroundSpeed * dt;
            bool moved = planar.sqrMagnitude > minimumTravel * minimumTravel;
            movedOnGround = moved && controller.isGrounded && !IsJumping && !evading;
            // An obstacle can redirect motion along its surface instead of following the input heading.
            float steering = evading ? FaceTravel(chassis, dodgeDirection, dt) :
                moved && horizontal.sqrMagnitude > .01f ? FaceTravel(chassis, planar, dt) : 0;
            locomotion?.Tick(planar, dt, evading, controller.isGrounded,
                IsJumping, launchSpeed > 0 ? verticalSpeed / launchSpeed : 0, chassis,
                evading ? (Time.time - dodgeStarted) / evasionDuration : 1, steering);
            AnimateGroundEffects(chassis, planar);
            motionEffects.Tick(dt);
            if (transform.position.y < -10) session.Defeat();
        }

        private float FaceTravel(RobotChassisId chassis, Vector3 direction, float dt)
        {
            if (mounts == null)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), 1 - Mathf.Exp(-14f * dt));
                return 0;
            }
            float steering = Mathf.Clamp(Vector3.SignedAngle(mounts.VisualRoot.forward, direction, Vector3.up) / 60f, -1, 1);
            float response = chassis == RobotChassisId.AeroX ? 4.6f :
                chassis == RobotChassisId.Azel ? float.PositiveInfinity : 14f;
            mounts.FaceMovement(direction, dt, response);
            return steering;
        }

        private Vector3 GroundMotion(RobotChassisId chassis, Vector3 move, bool grounded, float dt)
        {
            Vector3 desired = move * session.Stats.MoveSpeed;
            if (chassis == RobotChassisId.AeroX)
            {
                glide = Vector3.Lerp(glide, desired, 1 - Mathf.Exp(-(move.sqrMagnitude < .01f ? 4f : 6f) * dt));
                if (glide.sqrMagnitude < .0025f) glide = Vector3.zero;
                return glide;
            }
            if (chassis != RobotChassisId.Pyros) return desired;
            if (!grounded || IsDodging || move.sqrMagnitude < .2f)
            {
                straightTime = 0;
                straightDirection = Vector3.zero;
                return desired;
            }
            Vector3 direction = move.normalized;
            if (!movedOnGround || Vector3.Dot(straightDirection, direction) < .99f)
            {
                straightTime = 0;
                straightDirection = direction;
            }
            straightTime += dt;
            return desired * (1 + Mathf.Clamp01((straightTime - 2) / 1.5f) * .3f);
        }

        private void StartEvasion(RobotChassisId chassis, Vector3 direction, bool grounded)
        {
            Vector3 feet = transform.position;
            if ((chassis == RobotChassisId.TeslaV || chassis == RobotChassisId.BioCore) && !grounded) return;
            if (chassis == RobotChassisId.AeroX && !TryBlink(direction)) return;
            dodgeDirection = direction;
            dodgeStarted = Time.time;
            dodgeCooldown = chassis == RobotChassisId.BioCore ? 5f : settings.dodgeCooldown;
            dodgeRemaining = settings.dodgeDuration;
            perfectDodge = false;
            trailTime = 0;
            session.PlaySound(SoundCue.Dodge);
            switch (chassis)
            {
                case RobotChassisId.AeroX:
                    dodgeRemaining = .2f;
                    session.Weapon.Runtime(WeaponId.WindNeedler).RefreshCooldown();
                    glide = Vector3.zero;
                    blinkHidden = .09f;
                    if (mounts != null) mounts.VisualRoot.gameObject.SetActive(false);
                    motionEffects.Burst(feet + Vector3.up, AeroXVoxelModels.Amber, 8, 3f, .28f, .16f);
                    motionEffects.Burst(transform.position + Vector3.up, VoxelPalette.Visor, 8, 3f, .28f, .16f);
                    break;
                case RobotChassisId.TeslaV:
                    voltaic = IsJumping = true;
                    verticalSpeed = 8.8f;
                    motionEffects.TeslaArc(feet);
                    break;
                case RobotChassisId.Pyros:
                    dodgeRemaining = .22f;
                    motionEffects.PyrosBlast(feet);
                    break;
                case RobotChassisId.Azel:
                    dodgeRemaining = .14f;
                    break;
                case RobotChassisId.BioCore:
                    dodgeRemaining = 1f;
                    session.FollowCamera.Shake(.2f, .11f);
                    motionEffects.ToxicStomp(feet);
                    break;
            }
            evasionDuration = voltaic ? 2 * 8.8f / 36 : dodgeRemaining;
        }

        private bool TryBlink(Vector3 direction)
        {
            var terrain = session.World.Current.Terrain;
            Vector3 from = transform.position;
            float radius = controller.radius;
            Vector3 upper = controller.center + Vector3.up * (controller.height * .5f - radius);
            Vector3 lower = controller.center - Vector3.up * (controller.height * .5f - radius);
            radius -= controller.skinWidth;
            int blockers = settings.obstacles;
            int occupied = (int)settings.solidWorld | (1 << 10);
            for (float range = 4.5f; range >= .75f; range -= .25f)
            {
                Vector3 candidate = from + direction * range;
                float edge = terrain.Extent - .65f;
                if (Mathf.Abs(candidate.x) > edge || Mathf.Abs(candidate.z) > edge) continue;
                float y = terrain.Ground(candidate.x, candidate.z).y + .05f;
                if (controller.isGrounded && Mathf.Abs(y - from.y) > .7f) continue;
                candidate.y = Mathf.Max(candidate.y, y);
                if (Physics.CheckCapsule(candidate + lower, candidate + upper, radius, occupied, QueryTriggerInteraction.Ignore)) continue;
                Vector3 path = candidate - from;
                float distance = path.magnitude;
                Vector3 axis = path / distance;
                if (Physics.CapsuleCast(from + lower, from + upper, radius, axis, out var entry, distance, blockers, QueryTriggerInteraction.Ignore))
                {
                    if (!Physics.CapsuleCast(candidate + lower, candidate + upper, radius, -axis, out var exit,
                            distance, blockers, QueryTriggerInteraction.Ignore) ||
                        entry.collider != exit.collider || distance - entry.distance - exit.distance - 2 * radius > .85f)
                        continue;
                }
                SetPosition(candidate);
                return true;
            }
            return false;
        }

        private void AnimateGroundEffects(RobotChassisId chassis, Vector3 travel)
        {
            if (mounts != null)
            {
                float height = chassis == RobotChassisId.TeslaV ? .125f + Mathf.Sin(Time.time * 5) * .035f :
                    chassis == RobotChassisId.AeroX ? .07f : 0f;
                mounts.VisualRoot.localPosition = Vector3.up * height;
            }
            if (!movedOnGround) { skateTrailDistance = 0; return; }
            if (chassis == RobotChassisId.AeroX)
            {
                const float spacing = .42f;
                skateTrailDistance += travel.magnitude;
                if (skateTrailDistance < spacing) return;
                skateTrailDistance %= spacing;
                if (locomotion != null)
                    motionEffects.SkateTrail(locomotion.HeelPosition(locomotion.RightSkateSupport), travel.normalized);
                return;
            }
            if ((chassis != RobotChassisId.Pyros && chassis != RobotChassisId.BioCore) ||
                locomotion == null || !locomotion.StepLanded) return;
            Vector3 heel = locomotion.HeelPosition(locomotion.RightStepLanded);
            if (chassis == RobotChassisId.Pyros)
                motionEffects.Burst(heel, PyrosVoxelModels.Flame, 4, 2.7f, .26f, .13f);
            else
            {
                session.ShowEffect(heel, BioCoreVoxelModels.ReactorGreen, .62f);
                session.FollowCamera.Shake(.13f, .045f);
            }
        }

        private void OnDestroy() => motionEffects?.Dispose();
    }
}
