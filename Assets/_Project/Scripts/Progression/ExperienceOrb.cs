using UnityEngine;

namespace RobotSurvivor.Prototype
{
    public enum ExperienceRarity { Green, Blue, Red }

    internal static class ExperienceOrb
    {
        public static ExperienceRarity Roll()
        {
            int roll = Random.Range(0, 100);
            if (roll < 80) return ExperienceRarity.Green;
            return roll < 95 ? ExperienceRarity.Blue : ExperienceRarity.Red;
        }

        public static long RewardUnits(ExperienceRarity rarity, float greenExperience)
        {
            double multiplier = rarity switch
            {
                ExperienceRarity.Blue => 1.6,
                ExperienceRarity.Red => 2.2,
                _ => 1
            };
            return (long)System.Math.Round(greenExperience * multiplier * ExperienceProgression.UnitsPerPoint);
        }

        public static Color32 Color(ExperienceRarity rarity) => rarity switch
        {
            ExperienceRarity.Blue => new Color32(53, 141, 255, 255),
            ExperienceRarity.Red => new Color32(255, 57, 66, 255),
            _ => new Color32(66, 243, 96, 255)
        };
    }
}
