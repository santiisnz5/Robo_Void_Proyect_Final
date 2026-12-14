using UnityEngine;

namespace RobotSurvivor.Prototype
{
    /// <summary>Ground-following hover presentation, with rotors and exhaust frozen by the gameplay clock.</summary>
    public sealed class GunnerDroneVisual : MonoBehaviour
    {
        private readonly Transform[] propellers = new Transform[2];
        private Transform exhaust;
        private float clock, recoil;
        private static readonly Vector3 Rest = Vector3.up * 1.125f;
        public Vector3 AimPoint => transform.position;
        public Vector3 FirePoint => transform.TransformPoint(new Vector3(0, 0, .625f));

        public void Build(VoxelArtSet art)
        {
            Part(art, "Blindaje y ojo rojo", art.enemies[(int)EnemyKind.Gunner], Vector3.zero, art.enemySurface);
            for (int side = 0; side < 2; side++)
            {
                Vector3 point = new Vector3(side == 0 ? -.875f : .875f, .0625f, 0);
                string label = side == 0 ? "izquierdo" : "derecho";
                Part(art, "Ventilador " + label, art.droneFanHousing, point, art.enemySurface);
                propellers[side] = Part(art, "Hélice " + label, art.dronePropeller, point + Vector3.up * .0625f, art.enemySurface);
            }
            exhaust = Part(art, "Propulsor iónico", art.droneExhaust, Vector3.down * .4375f, art.surface);
            ResetPose();
        }

        private Transform Part(VoxelArtSet art, string label, Mesh mesh, Vector3 position, Material material)
        {
            var part = art.Place(label, mesh, transform, position, 10);
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
            return part.transform;
        }

        public void ResetPose()
        {
            clock = recoil = 0;
            transform.localPosition = Rest; transform.localRotation = Quaternion.identity;
            for (int side = 0; side < 2; side++) propellers[side].localRotation = Quaternion.identity;
            exhaust.localScale = Vector3.one;
        }

        public void Tick(Vector3 displacement, float dt)
        {
            if (dt <= 0) return;
            clock = Mathf.Repeat(clock + dt, 1024);
            float speed = new Vector2(displacement.x, displacement.z).magnitude / dt;
            recoil = Mathf.MoveTowards(recoil, 0, dt * .5f);
            transform.localPosition = Rest + new Vector3(0, Mathf.Sin(clock * 3.5f) * .045f, -recoil);
            transform.localRotation = Quaternion.Euler(Mathf.Clamp(speed * 2, 0, 7), 0, Mathf.Sin(clock * 2.1f) * 2);
            for (int side = 0; side < 2; side++)
                propellers[side].Rotate(Vector3.up, (side == 0 ? 1 : -1) * (980 + speed * 80) * dt, Space.Self);
            exhaust.localScale = new Vector3(1, .85f + .15f * Mathf.Sin(clock * 23), 1);
        }

        public void Fire() => recoil = .075f;
    }
}
