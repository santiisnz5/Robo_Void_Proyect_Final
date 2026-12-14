using UnityEngine;
using UnityEngine.Rendering;

namespace RobotSurvivor.Prototype
{
    internal sealed class SniperVisual
    {
        private const float FloorClearance = .075f;
        internal static readonly Vector3 CannonOffset = new Vector3(.53f, 1.98f, .08f);
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private readonly Transform root, leftArm, cannon, cannonMesh;
        internal Transform Root => root;
        private readonly Transform[] hips = new Transform[2], knees = new Transform[2];
        private readonly LineRenderer laser;
        private readonly MaterialPropertyBlock tint = new MaterialPropertyBlock();
        private float gait, recoil, walkBlend;
        private Vector2 walkHeading;

        internal SniperVisual(Transform parent, VoxelArtSet art, SniperVoxelModels model)
        {
            root = Joint("Francotirador", parent, Vector3.zero);
            Part("Cintura", model.Waist, root, Vector3.up * 1.375f);
            Part("Tórax", model.Chest, root, Vector3.up * 1.42f);
            Part("Ojo óptico", model.Optic, root, Vector3.up * 2.34f);
            for (int side = 0; side < 2; side++)
            {
                float sign = side == 0 ? -1 : 1;
                hips[side] = Joint(side == 0 ? "Cadera izquierda" : "Cadera derecha", root, new Vector3(sign * .25f, 1.375f, 0));
                Part("Muslo", model.Thigh, hips[side], Vector3.zero);
                knees[side] = Joint("Rodilla", hips[side], Vector3.down * .6875f);
                Part("Pierna", model.Shin, knees[side], Vector3.zero);
                Part("Hombrera", model.Shoulder, root, new Vector3(sign * .54f, 2.04f, -.02f));
            }
            leftArm = Part("Brazo izquierdo", model.Arm, root, new Vector3(-.55f, 2.04f, 0));
            cannon = Joint("Brazo derecho y mira", root, CannonOffset);
            cannonMesh = Part("Cañón de precisión", model.Cannon, cannon, Vector3.zero);
            laser = Joint("Aviso láser del francotirador", root, Vector3.zero).gameObject.AddComponent<LineRenderer>();
            laser.sharedMaterial = art.effects;
            laser.useWorldSpace = true;
            laser.shadowCastingMode = ShadowCastingMode.Off;
            laser.receiveShadows = false;
            laser.numCornerVertices = 2;
            laser.enabled = false;

            Transform Part(string name, Mesh mesh, Transform at, Vector3 point)
            {
                var part = art.Place(name, mesh, at, point, root.gameObject.layer);
                part.GetComponent<MeshRenderer>().sharedMaterial = art.enemySurface;
                return part.transform;
            }
        }

        private static Transform Joint(string name, Transform parent, Vector3 position)
        {
            var joint = new GameObject(name) { layer = parent.gameObject.layer }.transform;
            joint.SetParent(parent, false);
            joint.localPosition = position;
            return joint;
        }

        internal Vector3 Muzzle => cannon.TransformPoint(Vector3.forward * SniperVoxelModels.MuzzleReach);
        internal Vector3 Pivot => cannon.position;
        internal void SetVisible(bool visible)
        {
            root.gameObject.SetActive(visible);
            Reset();
        }

        internal void Reset()
        {
            gait = walkBlend = recoil = 0;
            walkHeading = Vector2.zero;
            foreach (var joint in hips) joint.localRotation = Quaternion.identity;
            foreach (var joint in knees) joint.localRotation = Quaternion.identity;
            leftArm.localRotation = cannon.localRotation = Quaternion.identity;
            cannonMesh.localPosition = Vector3.zero;
            laser.enabled = false;
        }

        internal void Aim(Vector3 target)
        {
            Vector3 direction = target - cannon.position;
            if (direction.sqrMagnitude > .0001f) cannon.rotation = Quaternion.LookRotation(direction);
        }

        internal void Animate(Vector3 movement, float dt, float referenceSpeed, bool grounded)
        {
            if (dt <= 0) return;
            movement.y = 0;
            float distance = movement.magnitude;
            float targetBlend = grounded ? RobotLocomotion.WalkWeight(distance / dt, referenceSpeed) : 0;
            float response = 1 - Mathf.Exp(-14f * dt);
            if (targetBlend > 0)
            {
                gait = Mathf.Repeat(gait + distance * 3.8f, 2 * Mathf.PI);
                Vector3 heading = root.InverseTransformDirection(movement / distance);
                walkHeading = Vector2.Lerp(walkHeading, new Vector2(heading.x, heading.z), response);
            }
            walkBlend = Mathf.Lerp(walkBlend, targetBlend, response);
            if (walkBlend < .002f && targetBlend == 0) gait = walkBlend = 0;
            float swing = Mathf.Sin(gait) * walkBlend;
            for (int side = 0; side < 2; side++)
            {
                float stride = side == 0 ? swing : -swing;
                hips[side].localRotation = Quaternion.Euler(stride * 30 * walkHeading.y, 0, stride * 9 * walkHeading.x);
                knees[side].localRotation = Quaternion.Euler(Mathf.Max(0, -stride) * 39, 0, 0);
            }
            leftArm.localRotation = Quaternion.Euler((-swing * 24 * walkHeading.y - 8 * walkBlend), 0,
                8 * walkBlend - swing * 6 * walkHeading.x);
            recoil = Mathf.MoveTowards(recoil, 0, dt * .85f);
            cannonMesh.localPosition = Vector3.back * recoil;
        }

        internal void Fire() => recoil = .17f;
        internal void ClearLaser() => laser.enabled = false;

        internal void ShowLaser(VoxelTerrain terrain, Vector3 origin, Vector3 target, float progress)
        {
            float pulse = Mathf.Sin(progress * 35f) * .5f + .5f;
            laser.startWidth = laser.endWidth = .085f + .07f * progress + .025f * pulse;
            tint.SetColor(BaseColor, (Color)SniperVoxelModels.Laser * (2.1f + progress * 2 + pulse * .45f));
            laser.SetPropertyBlock(tint);
            int segments = Mathf.Max(2, Mathf.CeilToInt(Vector3.Distance(origin, target) * 1.6f));
            laser.positionCount = segments + 1;
            for (int i = 0; i <= segments; i++)
            {
                Vector3 point = Vector3.Lerp(origin, target, i / (float)segments);
                point.y = terrain.Surface(point.x, point.z) + FloorClearance;
                laser.SetPosition(i, point);
            }
            laser.enabled = true;
        }
    }
}
