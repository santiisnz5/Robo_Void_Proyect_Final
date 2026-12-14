using UnityEngine;
using Unity.Profiling;
namespace RobotSurvivor.Prototype
{
    public sealed class AutoWeapon : MonoBehaviour
    {
        private static readonly ProfilerMarker Marker = new ProfilerMarker("RobotSurvivor.Weapons");
        private GameSession session;
        private RobotMounts mounts;
        private WeaponBase[] weapons;
        private WeaponId Primary => session?.Stats?.PrimaryWeapon ?? WeaponId.NutGun;
        public int VisibleTargets => weapons == null ? 0 : Runtime(Primary).SelectedTargets;
        public Vector3 Muzzle => FirePoint(Primary);
        public Vector3 FirePoint(WeaponId id) => mounts != null ? mounts.FirePoint(id) : transform.position + Vector3.up * 1.15f;
        public WeaponBase Runtime(WeaponId id) => weapons[(int)id];
        public void SyncMounts() => mounts?.Sync(session.Stats, session.Art);
        public void AimVisual(WeaponId id,Vector3 target,float dt) => mounts?.AimVisual(id,target,dt);
        public void Initialize(GameSession owner, Transform bladePrefab)
        {
            session = owner; mounts = GetComponent<RobotMounts>();
            mounts?.InitializeVisuals(owner.Art);
            weapons = new WeaponBase[]
            {
                new NutLauncherWeapon(owner,this), new OrbitalSawWeapon(owner,this,bladePrefab), new ElectricCoilWeapon(owner,this),
                new MissileLauncherWeapon(owner,this), new RicochetDiscWeapon(owner,this), new PneumaticNailerWeapon(owner,this),
                new AcidMortarWeapon(owner,this), new GravityPulseWeapon(owner,this), new IndustrialLaserWeapon(owner,this),
                new PlasmaRadiatorWeapon(owner,this), new MicroDroneBayWeapon(owner,this), new MagneticMineLayerWeapon(owner,this),
                new WindNeedlerWeapon(owner,this), new InductionNetWeapon(owner,this), new SlagCannonWeapon(owner,this),
                new CobaltStingerWeapon(owner,this), new IsotopeEmitterWeapon(owner,this)
            };
        }
        public void ResetForRun() { foreach (var weapon in weapons) weapon.Reset(); mounts?.ResetAim(); SyncMounts(); }
        internal void RefreshCooldowns()
        {
            foreach (var weapon in weapons) weapon.RefreshCooldown();
        }
        public bool CanTarget(EnemyController enemy)
        {
            Vector3 muzzle = Muzzle;
            float range = Runtime(Primary).Range;
            return session.Targets.Visible(muzzle, enemy) && (enemy.AimPoint - muzzle).sqrMagnitude <= range * range;
        }
        private void Update()
        {
            if (session == null || !session.IsPlaying) return;
            using (Marker.Auto()) foreach (var weapon in weapons) weapon.Tick(Time.deltaTime);
        }
    }
}
