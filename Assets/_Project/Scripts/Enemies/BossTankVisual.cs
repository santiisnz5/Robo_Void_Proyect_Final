using UnityEngine;

namespace RobotSurvivor.Prototype
{
    /// <summary>Independent tank presentation; it never modifies the pooled humanoid hierarchy.</summary>
    public sealed class BossTankVisual : MonoBehaviour
    {
        private Transform turret, cannons;
        private float travel, recoil;
        private static readonly Vector3 CannonRest = new Vector3(0, .3125f, .8125f);

        public void Build(VoxelArtSet art)
        {
            Part(art, "Casco y reactor", art.bossHull, transform, Vector3.zero);
            Part(art, "Oruga izquierda", art.bossTrack, transform, Vector3.left * .8125f);
            Part(art, "Oruga derecha", art.bossTrack, transform, Vector3.right * .8125f);
            turret = Part(art, "Torreta", art.bossTurret, transform, Vector3.up * 1.1875f);
            cannons = Part(art, "Cañones gemelos", art.bossCannons, turret, CannonRest);
            ResetPose();
        }

        private static Transform Part(VoxelArtSet art, string label, Mesh mesh, Transform parent, Vector3 position)
        {
            var part = art.Place(label, mesh, parent, position, 10);
            part.GetComponent<MeshRenderer>().sharedMaterial = art.enemySurface;
            return part.transform;
        }

        public void ResetPose()
        {
            travel = recoil = 0;
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            turret.localRotation = Quaternion.identity;
            cannons.localPosition = CannonRest;
        }

        public void Tick(Vector3 displacement, Vector3 target, float dt)
        {
            if (dt <= 0) return;
            travel += new Vector2(displacement.x, displacement.z).magnitude;
            float vibration = Mathf.Clamp01(displacement.magnitude / Mathf.Max(.0001f, dt));
            transform.localPosition = Vector3.up * (Mathf.Sin(travel * 18) * .008f * vibration);
            Vector3 aim = transform.InverseTransformDirection(target - turret.position);
            if (aim.x * aim.x + aim.z * aim.z > .0001f)
            {
                float yaw = Mathf.Atan2(aim.x, aim.z) * Mathf.Rad2Deg;
                turret.localRotation = Quaternion.RotateTowards(turret.localRotation, Quaternion.Euler(0, yaw, 0), 160 * dt);
            }
            recoil = Mathf.MoveTowards(recoil, 0, dt * .7f);
            cannons.localPosition = CannonRest + Vector3.back * recoil;
        }

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private MaterialPropertyBlock tint;

        /// <summary>Tiñe el tanque: blanco para el jefe final y el color de la fase para cada guardián.</summary>
        public void SetTint(Color color)
        {
            tint ??= new MaterialPropertyBlock();
            tint.SetColor(BaseColor, color);
            foreach (var renderer in GetComponentsInChildren<MeshRenderer>(true)) renderer.SetPropertyBlock(tint);
        }

        public Vector3 Muzzle(int side) => cannons.TransformPoint(new Vector3(side == 0 ? -.375f : .375f, 0, 1.4375f));
        public void Fire() => recoil = .14f;
    }
}
