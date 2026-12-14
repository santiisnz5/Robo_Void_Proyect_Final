using UnityEngine;
namespace RobotSurvivor.Prototype
{
    public sealed class AcidMortarWeapon : WeaponBase
    {
        public AcidMortarWeapon(GameSession s,AutoWeapon c) : base(s,c,WeaponId.AcidMortar) { }
        protected override bool TryActivate()
        {
            int found = Select(Count); if (found == 0) return false;
            for (int i = 0; i < Count; i++) Session.Deploy(Id,FirePoint,Targets[i%found].transform.position,Damage,WeaponActorMode.AcidCanister,i);
            return true;
        }
    }
    public sealed class MicroDroneBayWeapon : WeaponBase
    {
        public MicroDroneBayWeapon(GameSession s,AutoWeapon c) : base(s,c,WeaponId.MicroDroneBay) { }
        protected override bool TryActivate()
        {
            if (Session.ActiveActors(Id) > 0 || Select(Count) == 0) return false;
            for (int i = 0; i < Count; i++) Session.Deploy(Id,FirePoint,Vector3.zero,Damage,WeaponActorMode.Drone,i);
            return true;
        }
    }
    public sealed class MagneticMineLayerWeapon : WeaponBase
    {
        public MagneticMineLayerWeapon(GameSession s,AutoWeapon c) : base(s,c,WeaponId.MagneticMineLayer) { }
        protected override bool TryActivate()
        {
            int found = Select(Count); if (found == 0) return false;
            for (int i = 0; i < Count; i++)
            {
                Vector3 delta = Vector3.ProjectOnPlane(Targets[i%found].transform.position-Controller.transform.position,Vector3.up);
                Vector3 direction = Quaternion.Euler(0,(i/found-(Count/found-1)*.5f)*14,0)*delta.normalized;
                Vector3 at = Controller.transform.position+direction*Mathf.Clamp(delta.magnitude*.55f,2,6);
                at = Session.World.Current.Terrain.Ground(at.x,at.z)+Vector3.up*.12f;
                Session.Deploy(Id,FirePoint,at,Damage,WeaponActorMode.Mine,i);
            }
            return true;
        }
    }
}
