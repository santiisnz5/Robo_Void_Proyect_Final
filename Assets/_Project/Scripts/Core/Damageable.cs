using System;
using UnityEngine;

namespace RobotSurvivor.Prototype
{
    public sealed class Damageable : MonoBehaviour
    {
        public float Maximum { get; private set; }
        public float Current { get; private set; }
        public bool IsDead => Current <= 0;
        public bool Invulnerable { get; private set; }
        public event Action Died;

        public void Initialize(float maximum)
        {
            Maximum = Mathf.Max(1, maximum);
            Current = Maximum;
            Invulnerable = false;
        }
        public void SetInvulnerable(bool value) => Invulnerable = value;

        // Return actual damage, so lifesteal never benefits from overkill.
        public float ApplyDamage(float amount)
        {
            if (IsDead || Invulnerable || amount <= 0) return 0;
            float applied = Mathf.Min(Current, amount);
            Current -= applied;
            if (IsDead) Died?.Invoke();
            return applied;
        }

        public void Heal(float amount)
        {
            if (!IsDead) Current = Mathf.Min(Maximum, Current + Mathf.Max(0, amount));
        }


        public void IncreaseMaximum(float amount)
        {
            amount = Mathf.Max(0, amount);
            Maximum += amount;
            Heal(amount);
        }

        internal void ClampMaximum(float maximum)
        {
            Maximum = Mathf.Max(1, maximum);
            Current = Mathf.Min(Current, Maximum);
        }

        internal void SetMaximumPreservingFraction(float maximum)
        {
            float fraction = Current / Maximum;
            Maximum = Mathf.Max(1, maximum);
            Current = Maximum * fraction;
        }
    }
}
