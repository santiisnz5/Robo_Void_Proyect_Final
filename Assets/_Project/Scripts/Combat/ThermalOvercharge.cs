using System.Collections.Generic;
using UnityEngine;

namespace RobotSurvivor.Prototype
{
    internal sealed class ThermalOvercharge
    {
        public const float Radius = 3.5f, CadenceBonus = .25f, Duration = 3f, BurnDps = 12f;
        private const float Interval = .25f, PulseCooldown = 1f, HeatThreshold = 3f;
        private readonly GameSession session;
        private readonly Dictionary<EnemyController, Status> targets;
        private float nextTick, nextPulse;
        private bool pulsePending;

        private struct Status
        {
            public float Heat, NextWeaponHeat, BurnRemaining;
        }

        public ThermalOvercharge(GameSession session)
        {
            this.session = session;
            targets = new Dictionary<EnemyController, Status>(session.Settings.enemyPoolSize);
        }

        public void Reset()
        {
            targets.Clear();
            nextTick = nextPulse = 0;
            pulsePending = false;
            session.Stats?.ClearThermalCadence();
        }

        public void Forget(EnemyController enemy) => targets.Remove(enemy);

        public void OnHit(EnemyController enemy)
        {
            if (!enemy.Health.IsDead && enemy.gameObject.activeSelf)
            {
                targets.TryGetValue(enemy, out var status);
                if (Time.time >= status.NextWeaponHeat)
                {
                    status.NextWeaponHeat = Time.time + Interval;
                    AddHeat(ref status, 1);
                    targets[enemy] = status;
                }
            }
            Activate();
        }

        public void Activate()
        {
            session.Stats.RefreshThermalCadence();
            if (Time.time < nextPulse) return;
            nextPulse = Time.time + PulseCooldown;
            pulsePending = true;
        }

        public void Tick(float dt)
        {
            session.Stats.TickThermalCadence(dt);
            bool step = Time.time >= nextTick;
            if (!step && !pulsePending) return;
            if (step) nextTick = Time.time + Interval;
            bool pulse = pulsePending;
            pulsePending = false;
            Vector3 origin = session.Player.transform.position + Vector3.up;
            if (pulse) session.ShowEffect(origin - Vector3.up * .8f, PyrosVoxelModels.Flame, Radius);

            // Scan the live roster so a recycled enemy never inherits another enemy's heat.
            for (int i = session.Enemies.Count - 1; i >= 0 && session.IsPlaying; i--)
            {
                var enemy = session.Enemies[i];
                if (enemy == session.Boss && session.BossShielded) continue;
                targets.TryGetValue(enemy, out var status);
                bool near = (enemy.AimPoint - origin).sqrMagnitude <= Radius * Radius && session.Targets.Visible(origin, enemy);
                float damage = step ? Mathf.Min(Interval, status.BurnRemaining) * BurnDps : 0;
                if (step)
                {
                    status.BurnRemaining = Mathf.Max(0, status.BurnRemaining - Interval);
                    if (near) AddHeat(ref status, Interval);
                    else status.Heat = Mathf.Max(0, status.Heat - Interval * .5f);
                }
                if (pulse && near) Ignite(ref status);
                if (status.Heat > 0 || status.BurnRemaining > 0 || status.NextWeaponHeat > Time.time)
                    targets[enemy] = status;
                else targets.Remove(enemy);
                // Persist the status first; lethal ticks synchronously return the target to the pool.
                if (damage > 0) session.ApplyAbilityDamage(enemy, damage);
            }
        }

        private static void AddHeat(ref Status status, float amount)
        {
            status.Heat += amount;
            if (status.Heat >= HeatThreshold) Ignite(ref status);
        }

        private static void Ignite(ref Status status)
        {
            status.Heat = 0;
            status.BurnRemaining = Duration;
        }
    }
}
