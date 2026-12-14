using UnityEngine;

namespace RobotSurvivor.Prototype
{
    /// <summary>Articulated gait driven by actual controller displacement, including terrain contact.</summary>
    public sealed class RobotLocomotion : MonoBehaviour
    {
        [SerializeField] private Transform torso;
        [SerializeField] private Transform[] hips, knees, shoulders, elbows;
        [SerializeField, Min(.1f)] private float strideLength = 2.2f;
        private static readonly Vector3 HeelOffset = new Vector3(0, -.41f, -.14f);
        private static readonly Vector3 SkateHeelOffset = new Vector3(0, -.045f, -.14f);
        internal const float MinimumGroundSpeed = .08f;
        private const float HoverKneePitch = 6f;
        private const float SkateGlideEnd = .24f;
        private const float SkatePushEnd = .60f;
        private Vector3 restTorsoPosition;
        private Vector3 leftHipRest, rightHipRest, waistRest;
        private Transform waist;
        private float phase, weight, lean;
        private const float LandingDuration = .24f;
        private float airWeight, tuck, landingRemaining;
        private bool wasJumping;
        private RobotChassisId style;
        private float evasivePose, evasionProgress, bank, intensity, idleClock;
        private float skateWeight, skateSpeed, skateAcceleration;
        private Transform head;
        private Transform[] skateBoots;
        public float MovementWeight => weight;
        internal bool RightSkateSupport { get; private set; }
        internal bool StepLanded { get; private set; }
        internal bool RightStepLanded { get; private set; }
        internal static bool HasCustomAnimations(RobotChassisId chassis) =>
            chassis >= RobotChassisId.AeroX && chassis <= RobotChassisId.BioCore;

        public void Configure(Transform body, Transform[] hipJoints, Transform[] kneeJoints,
            Transform[] shoulderJoints, Transform[] elbowJoints)
        {
            torso = body;
            hips = hipJoints;
            knees = kneeJoints;
            shoulders = shoulderJoints;
            elbows = elbowJoints;
        }

        private void Awake()
        {
            restTorsoPosition = torso.localPosition;
            head = torso.Find("Casco");
            waist = torso.parent.Find("Cintura");
            if (waist != null) waistRest = waist.localPosition;
            leftHipRest = hips[0].localPosition;
            rightHipRest = hips[1].localPosition;
            ResetPose();
        }

        internal void CopyRigTo(RobotLocomotion target, System.Func<Transform, Transform> findCopy)
        {
            target.Configure(findCopy(torso), System.Array.ConvertAll(hips, findCopy.Invoke),
                System.Array.ConvertAll(knees, findCopy.Invoke), System.Array.ConvertAll(shoulders, findCopy.Invoke),
                System.Array.ConvertAll(elbows, findCopy.Invoke));
            target.strideLength = strideLength;
        }

        public void ResetPose()
        {
            if (style == RobotChassisId.AeroX) SetSkatePelvis(Vector3.zero);
            phase = weight = lean = airWeight = tuck = landingRemaining = 0;
            wasJumping = false;
            StepLanded = RightStepLanded = false;
            style = RobotChassisId.Centinela;
            evasivePose = evasionProgress = bank = intensity = idleClock = 0;
            skateWeight = skateSpeed = skateAcceleration = 0;
            RightSkateSupport = false;
            if (head != null) head.localRotation = Quaternion.identity;
            if (skateBoots != null)
                foreach (var boot in skateBoots) boot.localRotation = Quaternion.identity;
            ApplyPose();
        }

        internal void PoseDefeat(float buckle, float collapse)
        {
            torso.localPosition = restTorsoPosition - Vector3.up * (.14f * buckle * (1 - collapse));
            torso.localRotation = Quaternion.Euler(Mathf.Lerp(26 * buckle, 11, collapse), 0, -7 * buckle);
            if (head != null)
                head.localRotation = Quaternion.Euler(Mathf.Lerp(12 * buckle, 23, collapse), -8 * collapse, 0);
            for (int side = 0; side < 2; side++)
            {
                float sign = side == 0 ? -1 : 1;
                hips[side].localRotation = Quaternion.Euler(Mathf.Lerp(-26 * buckle, -20 + sign * 12, collapse),
                    0, sign * 7 * buckle);
                knees[side].localRotation = Quaternion.Euler(Mathf.Lerp(53 * buckle, 25 + sign * 10, collapse), 0, 0);
                shoulders[side].localRotation = Quaternion.Euler(Mathf.Lerp(-46 * buckle, -11 + sign * 20, collapse),
                    0, sign * (9 * buckle + 13 * collapse));
                elbows[side].localRotation = Quaternion.Euler(Mathf.Lerp(-24 * buckle, -18 - sign * 8, collapse), 0, 0);
            }
        }

        internal void SetAeroBoots(VoxelArtSet art, Mesh bootMesh)
        {
            if (bootMesh != null && skateBoots == null)
            {
                skateBoots = new Transform[2];
                for (int side = 0; side < 2; side++)
                    skateBoots[side] = art.Place("Patín", bootMesh, knees[side],
                        AeroXVoxelModels.AnkleOffset, knees[side].gameObject.layer).transform;
            }
            if (skateBoots != null)
                foreach (var boot in skateBoots) boot.gameObject.SetActive(bootMesh != null);
        }

        public Vector3 HeelPosition(bool right)
        {
            int side = right ? 1 : 0;
            var boot = skateBoots?[side];
            return boot != null && boot.gameObject.activeSelf
                ? boot.TransformPoint(SkateHeelOffset)
                : knees[side].TransformPoint(HeelOffset);
        }

        public void Tick(Vector3 displacement, float dt, bool dodging, bool grounded, bool jumping = false, float rise = 0,
            RobotChassisId chassis = RobotChassisId.Centinela, float dodgeProgress = 0, float steering = 0)
        {
            StepLanded = false;
            if (dt <= 0) return;
            if (style == RobotChassisId.AeroX && chassis != style)
            {
                SetSkatePelvis(Vector3.zero);
                skateWeight = skateSpeed = skateAcceleration = 0;
            }
            style = chassis;
            float distance = new Vector2(displacement.x, displacement.z).magnitude;
            float speed = distance / dt;
            float blend = 1 - Mathf.Exp(-12 * dt);
            bool hover = style == RobotChassisId.AeroX || style == RobotChassisId.TeslaV;
            bool movingOnGround = grounded && !jumping && !dodging && speed > MinimumGroundSpeed;
            float targetWeight = movingOnGround && !hover
                ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(MinimumGroundSpeed, 4.5f, speed))
                : 0;
            weight = Mathf.Lerp(weight, targetWeight, blend);
            lean = Mathf.Lerp(lean, dodging ? 13 : Mathf.Clamp(speed, 0, 8) * .75f, blend);
            idleClock += dt;
            intensity = Mathf.Lerp(intensity, Mathf.Clamp01(speed / 7.5f), blend);
            if (style == RobotChassisId.AeroX)
            {
                float previousSpeed = skateSpeed;
                skateSpeed = Mathf.Lerp(skateSpeed, movingOnGround ? speed : 0, blend);
                float acceleration = Mathf.Clamp((skateSpeed - previousSpeed) / (18 * dt), -1, 1);
                skateAcceleration = Mathf.Lerp(skateAcceleration, acceleration, 1 - Mathf.Exp(-7 * dt));
                skateWeight = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.18f, 5.2f, skateSpeed));
            }
            bank = Mathf.Lerp(bank, steering, 1 - Mathf.Exp(-8 * dt));
            evasionProgress = Mathf.Clamp01(dodgeProgress);
            evasivePose = Mathf.MoveTowards(evasivePose, dodging ? 1 : 0, dt * (dodging ? 28 : 11));
            if (movingOnGround && style == RobotChassisId.AeroX)
            {
                // Longer pushes carry the faster robot farther without making the animation frantic.
                float cycleDistance = Mathf.Lerp(3.8f, 7f, Mathf.InverseLerp(1, 7.5f, skateSpeed)) +
                    .22f * Mathf.Max(0, skateSpeed - 7.5f);
                phase = Mathf.Repeat(phase + distance / cycleDistance * (2 * Mathf.PI), 2 * Mathf.PI);
            }
            else if (movingOnGround && style != RobotChassisId.TeslaV)
                AdvanceStride(distance, speed);
            if (weight < .001f) weight = 0;
            if (skateWeight < .001f) skateWeight = 0;
            if (!movingOnGround && grounded && weight == 0 && skateWeight == 0) phase = 0;
            if (jumping)
            {
                airWeight = Mathf.MoveTowards(airWeight, 1, dt * 15);
                tuck = 1 - Mathf.Clamp01(Mathf.Abs(rise));
                landingRemaining = 0;
            }
            else
            {
                airWeight = Mathf.MoveTowards(airWeight, 0, dt * 12);
                landingRemaining = wasJumping && grounded ? LandingDuration - Mathf.Min(dt, LandingDuration) :
                    Mathf.Max(0, landingRemaining - dt);
            }
            wasJumping = jumping;
            ApplyPose();
        }

        internal static float WalkWeight(float speed, float referenceSpeed)
        {
            if (referenceSpeed <= 0) return 0;
            float deadZone = Mathf.Clamp(MinimumGroundSpeed, referenceSpeed * .12f, referenceSpeed * .5f);
            return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(deadZone, referenceSpeed, speed));
        }

        internal void TickEnemy(Vector3 displacement, float dt, EnemyKind kind, float referenceSpeed, bool charging, bool grounded)
        {
            if (dt <= 0) return;
            float distance = new Vector2(displacement.x, displacement.z).magnitude;
            float speed = distance / dt;
            float targetWeight = grounded ? WalkWeight(speed, referenceSpeed) : 0;
            if (weight == 0 && targetWeight == 0) return;

            float response = 1 - Mathf.Exp(-14f * dt);
            weight = Mathf.Lerp(weight, targetWeight, response);
            if (weight < .002f && targetWeight == 0)
            {
                ResetPose();
                return;
            }

            bool heavy = kind is EnemyKind.Tank or EnemyKind.Miniboss;
            bool quick = kind is EnemyKind.Runner or EnemyKind.Swarm;
            if (targetWeight > 0)
            {
                float cycleDistance = heavy ? 1.9f : quick ? 1.64f : 1.82f;
                cycleDistance *= Mathf.Lerp(.72f, 1, targetWeight) + .3f * Mathf.Max(0, speed / referenceSpeed - 1);
                phase = Mathf.Repeat(phase + distance / cycleDistance * (2 * Mathf.PI), 2 * Mathf.PI);
            }

            float stride = Mathf.Sin(phase), transfer = Mathf.Cos(phase);
            float bob = heavy ? .048f : quick ? .04f : .033f;
            lean = Mathf.Lerp(lean, (charging ? 19 : quick ? 12 : 6) * weight, response);
            torso.localPosition = restTorsoPosition + new Vector3(transfer * .018f, (.6f - Mathf.Abs(stride)) * bob, 0) * weight;
            torso.localRotation = Quaternion.Euler(lean, -stride * 6 * weight, transfer * (heavy ? 5 : 3) * weight);
            for (int side = 0; side < 2; side++)
            {
                float swing = (side == 0 ? stride : -stride) * weight;
                float lift = Mathf.Max(0, -swing);
                hips[side].localRotation = Quaternion.Euler(swing * (quick ? 40 : heavy ? 30 : 34), 0, 0);
                knees[side].localRotation = Quaternion.Euler(lift * (quick ? 57 : 46), 0, 0);
                shoulders[side].localRotation = Quaternion.Euler(-swing * (quick ? 34 : heavy ? 22 : 29), 0, 0);
                elbows[side].localRotation = Quaternion.Euler(-8 - 9 * weight - Mathf.Max(0, swing) * 12, 0, 0);
            }
        }

        private void AdvanceStride(float distance, float speed)
        {
            float cycleDistance = style switch
            {
                RobotChassisId.Pyros => 2.88f,
                RobotChassisId.Azel => 1.9f,
                RobotChassisId.BioCore => 6f,
                _ => strideLength
            };
            // Faster movement lengthens the stride as well as increasing cadence.
            cycleDistance *= Mathf.Lerp(.72f, 1f, Mathf.InverseLerp(0, 6f, speed)) +
                .055f * Mathf.Max(0, speed - 6f);
            float nextPhase = phase + distance / cycleDistance * (2 * Mathf.PI);
            int contact = Mathf.FloorToInt(nextPhase / Mathf.PI);
            if (contact != (phase < Mathf.PI ? 0 : 1))
            {
                StepLanded = true;
                RightStepLanded = (contact & 1) != 0;
            }
            phase = Mathf.Repeat(nextPhase, 2 * Mathf.PI);
        }

        private void ApplyPose()
        {
            float stride = Mathf.Sin(phase);
            float compression = landingRemaining > 0 ? Mathf.Sin(Mathf.PI * landingRemaining / LandingDuration) : 0;
            bool hover = style == RobotChassisId.AeroX || style == RobotChassisId.TeslaV;
            float brace = HasCustomAnimations(style) ? 0 : evasivePose * (1 - airWeight);
            torso.localPosition = restTorsoPosition + Vector3.up * (Mathf.Abs(Mathf.Cos(phase * 2)) * .02f * weight -
                .095f * compression - .06f * brace);
            float groundLean = style == RobotChassisId.AeroX ? 0 : lean * (hover ? 1 : weight);
            torso.localRotation = Quaternion.Euler(Mathf.Lerp(groundLean, 9, airWeight) +
                12 * compression + 17 * brace, stride * 3 * weight, 0);
            for (int side = 0; side < 2; side++)
            {
                float swing = side == 0 ? stride : -stride;
                float lead = side == 0 ? 1 : -1;
                hips[side].localRotation = Quaternion.Euler(Mathf.Lerp(swing * 32 * weight, -14 - 37 * tuck - 7 * lead, airWeight) -
                    23 * compression - 20 * brace, 0, 0);
                knees[side].localRotation = Quaternion.Euler(Mathf.Lerp(Mathf.Max(0, -swing) * 44 * weight + (hover ? HoverKneePitch : 0),
                    17 + 59 * tuck, airWeight) + 46 * compression + 34 * brace, 0, 0);
                shoulders[side].localRotation = Quaternion.Euler(Mathf.Lerp(-swing * 24 * weight, -32 - 20 * tuck + 8 * lead, airWeight) + 16 * compression + 12 * brace,
                    0, lead * (3 * weight + 8 * airWeight));
                elbows[side].localRotation = Quaternion.Euler(Mathf.Lerp(-8 - (6 + Mathf.Max(0, swing) * 16) * weight, -36 - 18 * tuck, airWeight), 0, 0);
            }
            ApplyChassisPose(stride);
        }

        private void ApplyChassisPose(float stride)
        {
            if (!HasCustomAnimations(style)) return;
            float breath = Mathf.Sin(idleClock * 3.5f);
            float recovery = 1 - Mathf.SmoothStep(0, 1, evasionProgress);
            float action = evasivePose * recovery;
            float landing = landingRemaining / LandingDuration;

            switch (style)
            {
                case RobotChassisId.AeroX:
                    ApplyAeroPose(breath, action);
                    break;
                case RobotChassisId.TeslaV:
                    float tuck = Mathf.Sin(evasionProgress * Mathf.PI) * evasivePose;
                    Body(breath * .022f - .035f * landing, 11 * intensity + 9 * tuck + 9 * landing, breath * 3, -breath * 4);
                    Limb(0, -9 - 23 * tuck, 8 + 25 * tuck, -12 + 16 * intensity - 40 * action + 18 * landing, -10 - 15 * tuck, -22 - breath * 3);
                    Limb(1, -4 - 17 * tuck, 14 + 22 * tuck, -8 + 20 * intensity - 45 * action + 18 * landing, -14 - 15 * tuck, 22 + breath * 3);
                    AimHead(-5 - 8 * action, breath * 6);
                    break;
                case RobotChassisId.Pyros:
                    Body(-.016f * Mathf.Abs(stride) * weight - .06f * action, intensity * 10 + 30 * action, stride * weight * 3, -stride * weight * 3);
                    Limb(0, stride * 8 * weight - 14 * action, 15 * action, -stride * 9 * weight + 29 * action, -18 * action, -9);
                    Limb(1, -stride * 8 * weight + 8 * action, 28 * action, stride * 9 * weight + 35 * action, -18 * action, 9);
                    AimHead(-8 * intensity - 16 * action, 0);
                    break;
                case RobotChassisId.Azel:
                    float slide = evasivePose * (.7f + .3f * Mathf.Sin(evasionProgress * Mathf.PI));
                    Body(-.13f * slide, 13 * intensity + 26 * slide, 14 * slide, 18 * slide);
                    Limb(0, 7 * stride * weight - 28 * slide, 40 * slide, -8 * stride * weight - 21 * slide, -35 * weight, -9 - 17 * slide);
                    Limb(1, -7 * stride * weight + 30 * slide, 16 * slide, 8 * stride * weight + 24 * slide, -35 * weight, 9 + 12 * slide);
                    AimHead(-9 * intensity - 14 * slide, -10 * slide);
                    break;
                case RobotChassisId.BioCore:
                    float brace = evasivePose * (1 - Mathf.SmoothStep(.05f, 1, evasionProgress));
                    float stamp = Mathf.Sin(Mathf.Clamp01(evasionProgress / .34f) * Mathf.PI) * evasivePose;
                    Body(-.04f * Mathf.Abs(stride) * weight - .17f * brace, 7 * weight + 22 * brace, stride * weight * 7, stride * weight * 6);
                    Limb(0, -24 * brace - 24 * stamp, 35 * brace + 22 * stamp, -35 * stamp + 16 * brace, -17 * brace, -12);
                    Limb(1, -20 * brace, 30 * brace, -37 * stamp + 16 * brace, -17 * brace, 12);
                    AimHead(-14 * brace, breath * 2);
                    break;
            }
        }

        private void ApplyAeroPose(float breath, float action)
        {
            float cycle = phase / (2 * Mathf.PI);
            var right = SampleSkate(cycle);
            var left = SampleSkate(Mathf.Repeat(cycle + .5f, 1));
            float groundedPose = 1 - Mathf.Max(airWeight, evasivePose);
            float glide = skateWeight * groundedPose;
            float pace = Mathf.InverseLerp(2, 11, skateSpeed);
            float support = (right.load - left.load) * glide;
            float load = Mathf.Max(right.load, left.load) * glide;
            float edge = bank * 14 * glide;
            RightSkateSupport = right.load > left.load;

            // Keep the hips in their own lanes; the torso carries the lateral weight shift.
            var pelvis = new Vector3(0, -(.058f + .016f * pace) * glide - .043f * load,
                (.045f + .05f * skateAcceleration) * glide);
            SetSkatePelvis(pelvis);
            torso.localPosition += pelvis + Vector3.right * (.047f * support);
            float pitch = (10 + 5 * pace + 8 * skateAcceleration) * glide;
            Body(breath * .007f * (1 - glide) - .08f * action, pitch + 24 * action,
                edge * .24f - 5 * support, -edge - 7 * support);

            // The arms follow each stroke a fraction later and counterbalance the advancing skate.
            float leftArm = SkateTravel(Mathf.Repeat(cycle + .5f - .035f, 1));
            float rightArm = SkateTravel(Mathf.Repeat(cycle - .035f, 1));
            float reach = Mathf.Lerp(.17f, .29f, pace);
            ApplySkateStroke(0, left.travel * reach, left.lift, leftArm, glide, action, pelvis, groundedPose);
            ApplySkateStroke(1, right.travel * reach, right.lift, rightArm, glide, action, pelvis, groundedPose);
            AimHead(-.7f * pitch - 5 * action, -edge * .4f + 3 * support);
        }

        private static (float travel, float lift, float load) SampleSkate(float cycle)
        {
            float lift = Mathf.Sin(Mathf.PI * Mathf.InverseLerp(SkatePushEnd, 1, cycle));
            float load = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, .11f, cycle)) *
                Mathf.SmoothStep(1, 0, Mathf.InverseLerp(.34f, SkatePushEnd, cycle));
            return (SkateTravel(cycle), lift * lift, load);
        }

        private static float SkateTravel(float cycle)
        {
            // Let the leading skate carry weight before extending it backward.
            if (cycle < SkateGlideEnd)
                return Mathf.SmoothStep(.85f, 1, cycle / SkateGlideEnd);
            if (cycle < SkatePushEnd)
                return Mathf.SmoothStep(1, -1, Mathf.InverseLerp(SkateGlideEnd, SkatePushEnd, cycle));
            return Mathf.SmoothStep(-1, .85f, Mathf.InverseLerp(SkatePushEnd, 1, cycle));
        }

        private void SetSkatePelvis(Vector3 offset)
        {
            hips[0].localPosition = leftHipRest + offset;
            hips[1].localPosition = rightHipRest + offset;
            if (waist != null) waist.localPosition = waistRest + offset;
        }

        private void ApplySkateStroke(int side, float travel, float lift, float armSwing, float glide, float action,
            Vector3 pelvis, float groundedPose)
        {
            float outward = side == 0 ? -1 : 1;
            Limb(side, -14 * action, 22 * action, (25 * armSwing - 5) * glide + 18 * action,
                -6 - (8 + 12 * Mathf.Max(0, -armSwing)) * glide, outward * (6 + 4 * glide));

            // Solve the hip and knee against the ankle, then pitch the boot independently of the shin.
            Vector3 kneeOffset = knees[side].localPosition;
            Vector3 ankleOffset = AeroXVoxelModels.AnkleOffset;
            Vector3 restAnkle = kneeOffset + Quaternion.Euler(HoverKneePitch, 0, 0) * ankleOffset;
            Vector3 ankle = restAnkle + new Vector3(0, .053f * lift, travel) * skateWeight - pelvis;
            float upper = kneeOffset.magnitude;
            float lower = -ankleOffset.y;
            float bend = Mathf.Acos(Mathf.Clamp((ankle.sqrMagnitude - upper * upper - lower * lower) / (2 * upper * lower), -1, 1));
            float hip = Mathf.Atan2(-ankle.z, -ankle.y) - Mathf.Atan2(lower * Mathf.Sin(bend), upper + lower * Mathf.Cos(bend));
            hips[side].localRotation = Quaternion.Slerp(hips[side].localRotation, Quaternion.Euler(hip * Mathf.Rad2Deg, 0, 0), groundedPose);
            knees[side].localRotation = Quaternion.Slerp(knees[side].localRotation, Quaternion.Euler(bend * Mathf.Rad2Deg, 0, 0), groundedPose);
            if (skateBoots != null)
            {
                Quaternion shin = hips[side].localRotation * knees[side].localRotation;
                Quaternion levelBoot = Quaternion.Inverse(shin) * Quaternion.Euler(-5 * lift * glide, 0, 0);
                skateBoots[side].localRotation = Quaternion.Slerp(Quaternion.Euler(-HoverKneePitch, 0, 0), levelBoot, groundedPose);
            }
        }

        private void Body(float height, float pitch, float yaw, float roll)
        {
            torso.localPosition += Vector3.up * height;
            torso.localRotation *= Quaternion.Euler(pitch, yaw, roll);
        }

        private void Limb(int side, float hip, float knee, float arm, float elbow, float spread)
        {
            hips[side].localRotation *= Quaternion.Euler(hip, 0, 0);
            knees[side].localRotation *= Quaternion.Euler(knee, 0, 0);
            shoulders[side].localRotation *= Quaternion.Euler(arm, 0, spread);
            elbows[side].localRotation *= Quaternion.Euler(elbow, 0, 0);
        }

        private void AimHead(float pitch, float yaw)
        {
            if (head != null) head.localRotation = Quaternion.Euler(pitch, yaw, 0);
        }
    }
}

