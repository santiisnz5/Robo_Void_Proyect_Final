using UnityEngine;

namespace RobotSurvivor.Prototype
{
    public sealed class WindNeedlerWeapon : WeaponBase
    {
        public WindNeedlerWeapon(GameSession session, AutoWeapon controller) : base(session, controller, WeaponId.WindNeedler) { }
        protected override bool TryActivate() => Shoot(ProjectileKind.Kinetic);
    }

    public sealed class SlagCannonWeapon : WeaponBase
    {
        public SlagCannonWeapon(GameSession session, AutoWeapon controller) : base(session, controller, WeaponId.SlagCannon) { }
        protected override bool TryActivate() => Shoot(ProjectileKind.Explosive);
    }

    public sealed class InductionNetWeapon : WeaponBase
    {
        public InductionNetWeapon(GameSession session, AutoWeapon controller) : base(session, controller, WeaponId.InductionNet) { }

        protected override bool TryActivate()
        {
            int count = Count;
            int found = Select(count);
            if (found == 0) return false;

            Vector3 muzzle = FirePoint;
            Color color = ArsenalCatalog.Color(Id);
            float radius = Session.Stats.WeaponAreaRadius(Id);
            Controller.AimVisual(Id, Targets[0].AimPoint, Session.Stats.WeaponCooldown(Id));
            for (int i = 0; i < count && Session.IsPlaying; i++)
            {
                var primary = Targets[i % found];
                Vector3 center = primary.AimPoint;
                Session.ShowWeaponBeam(muzzle, center, color, .065f, .16f, true);
                Session.ShowEffect(primary.transform.position + Vector3.up * .15f, color, radius);

                for (int j = Session.Enemies.Count - 1; j >= 0 && Session.IsPlaying; j--)
                {
                    var enemy = Session.Enemies[j];
                    if ((enemy.AimPoint - center).sqrMagnitude > radius * radius ||
                        !Session.Targets.Visible(center, enemy)) continue;
                    enemy.Slow(Definition.slow, Definition.duration);
                    Session.DamageEnemy(enemy, enemy == primary ? Damage : Damage * .55f);
                }
            }
            return true;
        }
    }

    public sealed class CobaltStingerWeapon : WeaponBase
    {
        public CobaltStingerWeapon(GameSession session, AutoWeapon controller) : base(session, controller, WeaponId.CobaltStinger) { }

        protected override bool TryActivate()
        {
            int count = Count;
            int found = Select(count);
            if (found == 0) return false;

            Vector3 muzzle = FirePoint;
            Color color = ArsenalCatalog.Color(Id);
            Controller.AimVisual(Id, Targets[0].AimPoint, Session.Stats.WeaponCooldown(Id));
            for (int i = 0; i < count && Session.IsPlaying; i++)
            {
                var target = Targets[i % found];
                Vector3 at = target.AimPoint;
                Session.ShowWeaponBeam(muzzle, at, color, .046f, .15f, false);
                Session.ShowWeaponImpact(Id, at);
                Session.DamageEnemy(target, Damage, Definition.armorPenetration);
            }
            return true;
        }
    }

    public sealed class IsotopeEmitterWeapon : WeaponBase
    {
        internal const int TargetsPerCharge = 3;
        public IsotopeEmitterWeapon(GameSession session, AutoWeapon controller) : base(session, controller, WeaponId.IsotopeEmitter) { }
        public override float Range => base.Range * (Session.Stats.WeaponAreaRadius(Id) / Definition.range);

        protected override bool TryActivate()
        {
            int found = Select(Count * TargetsPerCharge);
            if (found == 0) return false;

            Vector3 center = Controller.transform.position;
            Color color = ArsenalCatalog.Color(Id);
            Session.ShowEffect(center + Vector3.up * .14f, color, Range);
            for (int i = 0; i < found && Session.IsPlaying; i++)
            {
                var target = Targets[i];
                Vector3 away = Vector3.ProjectOnPlane(target.transform.position - center, Vector3.up).normalized;
                target.Push(away * Definition.knockback);
                Session.ShowWeaponImpact(Id, target.AimPoint);
                Session.DamageEnemy(target, Damage);
            }
            return true;
        }
    }
}
