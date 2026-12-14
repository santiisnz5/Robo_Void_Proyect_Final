using UnityEngine;

namespace RobotSurvivor.Prototype
{
    public sealed partial class EnemyController
    {
        private enum GuardianAttack { MarkedShot, Fan, Charge, Burst }

        private const float GuardianChargeSpeed = 11f;
        private const float GuardianChargeDuration = .85f;
        private const float GuardianRecoveryDuration = 2.2f;
        private GuardianAttack guardianAttack;
        private float guardianRecovery, guardianBurstTimer;
        private int guardianBurstRemaining;
        private Vector3 guardianAim, guardianHeading;
        private bool guardianChargeHit;

        private bool HasSectorGuardianPatterns => Kind == EnemyKind.Boss && session != null &&
            session.Campaign.StageIndex is 1 or 2;

        private string SectorGuardianAttackLabel => guardianRecovery > 0 ? "Blindaje expuesto" :
            charge > 0 ? "Embestida" : guardianBurstRemaining > 0 ? "Ráfaga corta" :
            windup > 0 ? guardianAttack switch
            {
                GuardianAttack.MarkedShot => "Disparo marcado",
                GuardianAttack.Fan => "Preparando abanico",
                GuardianAttack.Charge => "Preparando embestida",
                _ => "Preparando ráfaga"
            } : "";

        private void ResetGuardianPattern()
        {
            guardianRecovery = guardianBurstTimer = 0;
            guardianBurstRemaining = 0;
            guardianChargeHit = false;
        }

        private void TickSectorGuardian(Vector3 flat, float dt)
        {
            Vector3 movement = Vector3.zero;
            bool charging = charge > 0;
            if (guardianRecovery > 0)
                guardianRecovery = Mathf.Max(0, guardianRecovery - dt);
            else if (charging)
            {
                movement = guardianHeading * GuardianChargeSpeed * SlowMultiplier;
                charge = Mathf.Max(0, charge - dt);
            }
            else if (guardianBurstRemaining > 0)
            {
                guardianBurstTimer -= dt;
                if (guardianBurstTimer <= 0)
                {
                    FireGuardianCannons(session.Player.transform.position + Vector3.up);
                    guardianBurstRemaining--;
                    guardianBurstTimer = .18f;
                }
            }
            else if (windup > 0)
            {
                windup -= dt;
                if (windup <= 0) LaunchSectorAttack();
            }
            else
            {
                var next = NextSectorAttack();
                float range = next == GuardianAttack.Charge ? 10 : 20;
                if (attackCooldown <= 0 && flat.sqrMagnitude < range * range && ClearSight())
                    TelegraphSectorAttack(next, flat);
                else
                    movement = direction * MovementSpeed * SlowMultiplier;
            }

            Vector3 facing = charging || windup > 0 ? guardianHeading : direction;
            if (facing.sqrMagnitude > .01f) transform.rotation = Quaternion.LookRotation(facing);
            Vector3? aim = charging || windup > 0 ? guardianAim : null;
            var collisions = MoveAndAnimate(movement, dt, charging, aim);
            if (!charging) return;

            Vector3 gap = session.Player.transform.position - transform.position;
            float reach = controller.radius * transform.localScale.x + .95f;
            if (!guardianChargeHit && gap.x * gap.x + gap.z * gap.z < reach * reach &&
                Mathf.Abs(gap.y) < 2.5f && ClearSight())
            {
                guardianChargeHit = true;
                session.ReceiveDamage(AttackDamage);
            }
            if (charge > 0 && (collisions & CollisionFlags.Sides) == 0) return;
            charge = 0;
            guardianRecovery = GuardianRecoveryDuration;
            session.ShowEffect(transform.position + Vector3.up * .1f, VoxelPalette.Nut, 3);
        }

        private GuardianAttack NextSectorAttack()
        {
            bool first = (attackNumber & 1) == 0;
            if (session.Campaign.StageIndex == 1) return first ? GuardianAttack.MarkedShot : GuardianAttack.Fan;
            return first ? GuardianAttack.Charge : GuardianAttack.Burst;
        }

        private void TelegraphSectorAttack(GuardianAttack attack, Vector3 flat)
        {
            guardianAttack = attack;
            attackNumber++;
            guardianHeading = flat.sqrMagnitude > .001f ? flat.normalized : transform.forward;
            guardianAim = session.Player.transform.position + Vector3.up;
            windup = attack is GuardianAttack.MarkedShot or GuardianAttack.Charge ? 1.05f : .75f;
            Color color = session.World.Current.Gate.Accent;
            session.ShowEffect(transform.position + Vector3.up * .1f, color, 2.5f);

            Vector3 lineStart = attack == GuardianAttack.Charge ? transform.position + Vector3.up * .3f : AimPoint;
            Vector3 lineEnd = attack == GuardianAttack.Charge
                ? lineStart + guardianHeading * (GuardianChargeSpeed * GuardianChargeDuration) : guardianAim;
            if (Physics.Linecast(lineStart, lineEnd, out var hit, session.Settings.solidWorld, QueryTriggerInteraction.Ignore))
                lineEnd = hit.point;
            session.ShowWeaponBeam(lineStart, lineEnd, color, .085f, windup, false);
        }

        private void LaunchSectorAttack()
        {
            attackCooldown = 4 / sectorCadence;
            switch (guardianAttack)
            {
                case GuardianAttack.MarkedShot:
                    FireGuardianCannons(guardianAim);
                    break;
                case GuardianAttack.Fan:
                    Vector3 origin = AimPoint;
                    Vector3 ray = (guardianAim - origin).normalized;
                    for (int i = -3; i <= 3; i++)
                        session.FireEnemy(origin, Quaternion.AngleAxis(i * 12f, Vector3.up) * ray, AttackDamage);
                    visual?.FireCannons();
                    break;
                case GuardianAttack.Charge:
                    charge = GuardianChargeDuration;
                    guardianChargeHit = false;
                    break;
                case GuardianAttack.Burst:
                    FireGuardianCannons(session.Player.transform.position + Vector3.up);
                    guardianBurstRemaining = 2;
                    guardianBurstTimer = .18f;
                    break;
            }
        }

        private void FireGuardianCannons(Vector3 target)
        {
            if (visual == null) return;
            for (int side = 0; side < 2; side++)
            {
                Vector3 muzzle = visual.CannonMuzzle(side);
                if (!Physics.Linecast(AimPoint, muzzle, session.Settings.solidWorld, QueryTriggerInteraction.Ignore))
                    session.FireEnemy(muzzle, (target - muzzle).normalized, AttackDamage);
            }
            visual.FireCannons();
        }
    }
}
