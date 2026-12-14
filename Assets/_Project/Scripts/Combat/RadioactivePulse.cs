using UnityEngine;

namespace RobotSurvivor.Prototype
{
    internal sealed class RadioactivePulse
    {
        public const float Interval = 6f, Radius = 6f, SlowFraction = .65f, SlowDuration = 2.5f;
        public const float BaseArmor = 35f, AbsorptionExperience = .30f;
        public float Remaining { get; private set; } = Interval;

        public void Reset() => Remaining = Interval;

        public void Tick(GameSession session, float deltaTime)
        {
            Remaining -= deltaTime;
            if (Remaining > 0) return;
            Remaining = Mathf.Max(0, Remaining + Interval);
            Vector3 feet = session.Player.transform.position;
            Vector3 origin = feet + Vector3.up;
            session.ShowEffect(feet + Vector3.up * .18f, BioCoreVoxelModels.ReactorGreen, Radius);
            foreach (var enemy in session.Enemies)
            {
                if ((enemy.AimPoint - origin).sqrMagnitude <= Radius * Radius && session.Targets.Visible(origin, enemy))
                    enemy.SlowFromRadiation(SlowDuration);
            }
        }
    }
}
