using UnityEngine;

namespace RobotSurvivor.Prototype
{
    public sealed class RobotMounts : MonoBehaviour
    {
        [SerializeField] private Transform chassis;
        internal Transform VisualRoot => chassis;
        [SerializeField] private Transform[] anchors;
        internal Transform PrimaryMount => anchors[0];
        [SerializeField] private Transform[] firePoints;
        private RunStats stats;
        private Transform[] turrets;
        public void InitializeVisuals(VoxelArtSet art)
        {
            if (turrets != null) return;
            turrets = new Transform[anchors.Length];
            for (int i = 0; i < anchors.Length; i++)
            {
                var source = anchors[i].GetComponent<MeshFilter>();
                anchors[i].GetComponent<MeshRenderer>().enabled = false;
                turrets[i] = art.Place("Torreta orientable",source.sharedMesh,anchors[i],Vector3.zero,11).transform;
            }
        }
        public void AimVisual(WeaponId id, Vector3 target, float dt)
        {
            int slot = stats != null ? stats.SlotFor(id) : -1;
            if (slot < 0 || turrets == null) return;
            Vector3 direction = target-turrets[slot].position;
            if (direction.sqrMagnitude < .001f) return;
            turrets[slot].rotation = Quaternion.Slerp(turrets[slot].rotation,Quaternion.LookRotation(direction),1-Mathf.Exp(-18*dt));
        }
        public Vector3 ModuleForward(WeaponId id)
        { int slot = stats != null ? stats.SlotFor(id) : -1; return slot >= 0 && turrets != null ? turrets[slot].forward : transform.forward; }
        public void ResetAim() { if (turrets != null) foreach (var turret in turrets) turret.localRotation = Quaternion.identity; }

        public void Configure(Transform driveBase, Transform[] modules, Transform[] muzzleSockets)
        {
            chassis = driveBase;
            anchors = modules;
            firePoints = muzzleSockets;
        }

        public Vector3 FirePoint(WeaponId weapon)
        {
            int slot = stats != null ? stats.SlotFor(weapon) : (int)weapon;
            return firePoints[Mathf.Clamp(slot,0,firePoints.Length-1)].position;
        }

        public void FaceMovement(Vector3 heading, float dt, float response = 14f)
        {
            chassis.rotation = Quaternion.Slerp(chassis.rotation, Quaternion.LookRotation(heading), 1 - Mathf.Exp(-response * dt));
        }

        public void ResetHeading()
        {
            chassis.localRotation = Quaternion.identity;
        }

        public void Sync(RunStats stats, VoxelArtSet art)
        {
            this.stats = stats;
            for (int i = 0; i < anchors.Length; i++)
            {
                var weapon = stats.WeaponInSlot(i);
                anchors[i].gameObject.SetActive(weapon.HasValue);
                if (weapon.HasValue)
                {
                    var mesh = art.weaponMounts[(int)weapon.Value];
                    anchors[i].GetComponent<MeshFilter>().sharedMesh = mesh;
                    if (turrets != null) turrets[i].GetComponent<MeshFilter>().sharedMesh = mesh;
                }
            }
        }
    }
}

