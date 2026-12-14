using UnityEngine;
namespace RobotSurvivor.Prototype
{
    public abstract class WeaponBase
    {
        protected readonly GameSession Session;
        protected readonly AutoWeapon Controller;
        protected EnemyController[] Targets;
        protected float Remaining;
        public WeaponId Id { get; }
        public WeaponDefinition Definition => Session.Catalog.Weapon(Id);
        public Vector3 FirePoint => Controller.FirePoint(Id);
        public float Damage => Session.Stats.WeaponDamage(Id);
        public virtual float Range => Session.Stats.WeaponRange(Id);
        public int Count => Session.Stats.WeaponProjectiles(Id);
        public int Level => Session.Stats.WeaponLevel(Id);
        public int SelectedTargets { get; protected set; }
        protected WeaponBase(GameSession session, AutoWeapon controller, WeaponId id)
        { Session = session; Controller = controller; Id = id; Targets = new EnemyController[session.Settings.enemyPoolSize]; }
        public virtual void Reset() { Remaining = 0; SelectedTargets = 0; }
        internal virtual void RefreshCooldown() => Remaining = 0;
        public virtual void Tick(float dt)
        {
            if (!Session.IsPlaying || Level == 0) return;
            Remaining -= dt; if (Remaining > 0) return;
            bool activated = TryActivate();
            Remaining = activated ? Session.Stats.WeaponCooldown(Id) : .08f;
            if (activated) Session.PlayWeaponSound(Id);
        }
        protected abstract bool TryActivate();
        protected int Select(int limit) => SelectedTargets = Session.Targets.Select(FirePoint, Range, Targets, limit);
        protected int SelectAll()
        {
            int count = Session.Enemies.Count;
            if (count > Targets.Length) System.Array.Resize(ref Targets, Mathf.NextPowerOfTwo(count));
            return Select(count);
        }
        protected bool Shoot(ProjectileKind kind)
        {
            int found = Select(Count); if (found == 0) return false;
            Controller.AimVisual(Id,Targets[0].AimPoint,Session.Stats.WeaponCooldown(Id));
            for (int i = 0; i < Count; i++)
            {
                var target = Targets[i % found];
                Session.FireWeapon(Id, FirePoint, (target.AimPoint - FirePoint).normalized, Damage, target, kind);
            }
            return true;
        }
    }
    public sealed class NutLauncherWeapon : WeaponBase
    {
        public NutLauncherWeapon(GameSession s, AutoWeapon c) : base(s, c, WeaponId.NutGun) { }
        protected override bool TryActivate() => Shoot(ProjectileKind.Kinetic);
    }
    public sealed class MissileLauncherWeapon : WeaponBase
    {
        public MissileLauncherWeapon(GameSession s, AutoWeapon c) : base(s, c, WeaponId.HomingMissiles) { }
        protected override bool TryActivate() => Shoot(ProjectileKind.Missile);
    }
    public sealed class RicochetDiscWeapon : WeaponBase
    {
        public RicochetDiscWeapon(GameSession s, AutoWeapon c) : base(s, c, WeaponId.RicochetDisc) { }
        protected override bool TryActivate() => Shoot(ProjectileKind.Ricochet);
    }
    public sealed class PneumaticNailerWeapon : WeaponBase
    {
        public PneumaticNailerWeapon(GameSession s, AutoWeapon c) : base(s, c, WeaponId.PneumaticNailer) { }
        protected override bool TryActivate() => Shoot(ProjectileKind.Piercing);
    }
}
