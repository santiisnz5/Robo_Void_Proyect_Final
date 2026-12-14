using UnityEngine;

namespace RobotSurvivor.Prototype
{
    public sealed class OrbitFollowCamera : MonoBehaviour
    {
        public const float DefaultPitch = 19f;
        [SerializeField] private float distance = 8;
        [SerializeField] private float sensitivity = 0.12f;
        private Transform target;
        private PrototypeInput input;
        private GameSession session;
        private LayerMask collisionMask;
        private float yaw, pitch = DefaultPitch, actualDistance;
        private float shakeTime, shakeDuration, shakeStrength;
        private Vector3 smoothFocus;
        private Vector3? deploymentFocus;
        private Vector3 deploymentOffset;
        public float Yaw => yaw;

        public void Initialize(Transform follow, PrototypeInput controls, GameSession owner, LayerMask world)
        {
            target = follow;
            input = controls;
            session = owner;
            collisionMask = world;
            var camera = GetComponent<Camera>();
            if (camera != null) camera.farClipPlane = Mathf.Max(camera.farClipPlane, VoxelTerrain.Half + 35);
            Snap();
        }

        public void Snap(float heading = 0)
        {
            deploymentFocus = null;
            yaw = heading; pitch = DefaultPitch; actualDistance = distance;
            shakeTime = 0;
            if (target != null) smoothFocus = target.position + Vector3.up * 1.4f;
        }

        public void Shake(float duration, float strength)
        {
            shakeTime = shakeDuration = duration;
            shakeStrength = strength;
        }

        internal void FrameDeployment(Vector3 focus, float heading, float tilt, float zoom)
        {
            deploymentFocus = focus;
            deploymentOffset = Quaternion.Euler(tilt, heading, 0) * Vector3.back * (distance * zoom);
        }

        private void LateUpdate()
        {
            if (target == null) return;
            if (deploymentFocus is Vector3 framedFocus)
            {
                PositionCamera(framedFocus, deploymentOffset, Vector3.up, Time.unscaledDeltaTime);
                return;
            }
            if (session.IsPlaying)
            {
                Vector2 delta = input.Look;
                // Mouse delta is already a per-frame displacement; do not multiply by dt.
                float multiplier = session.Preferences != null ? session.Preferences.Sensitivity : 1;
                yaw += delta.x * sensitivity * multiplier;
                pitch = Mathf.Clamp(pitch - delta.y * sensitivity * multiplier, 8f, 90f);
            }
            Vector3 focus = target.position + Vector3.up * 1.4f;
            smoothFocus = Vector3.Lerp(smoothFocus, focus, 1 - Mathf.Exp(-16 * Time.unscaledDeltaTime));
            Quaternion orbit = Quaternion.Euler(pitch, yaw, 0);
            Vector3 offset = smoothFocus + orbit * Vector3.back * distance - focus;
            // The orbit's up axis stays defined when the camera points straight down.
            PositionCamera(focus, offset, orbit * Vector3.up,
                session.State == RunState.DeathSequence ? Time.unscaledDeltaTime : Time.deltaTime);
            session.RelocateStragglersAfterCamera();
        }

        private void PositionCamera(Vector3 focus, Vector3 offset, Vector3 viewUp, float shakeDelta)
        {
            Vector3 backwards = offset.normalized;
            float wanted = offset.magnitude;
            if (Physics.SphereCast(focus, 0.22f, backwards, out RaycastHit hit, wanted, collisionMask, QueryTriggerInteraction.Ignore))
                wanted = Mathf.Max(0.2f, hit.distance - 0.12f);
            // Snap inward to prevent clipping, recover outward smoothly.
            actualDistance = wanted < actualDistance ? wanted : Mathf.MoveTowards(actualDistance, wanted, 8 * Time.unscaledDeltaTime);
            transform.SetPositionAndRotation(focus + backwards * actualDistance, Quaternion.LookRotation(-backwards, viewUp));
            if (shakeTime > 0)
            {
                float amount = shakeStrength * shakeTime / shakeDuration;
                float oscillation = Mathf.Sin((shakeDuration - shakeTime) * 115);
                transform.localRotation *= Quaternion.Euler(oscillation * amount * 10, 0, oscillation * amount * 6);
                shakeTime = Mathf.Max(0, shakeTime - shakeDelta);
            }
        }
    }
}
