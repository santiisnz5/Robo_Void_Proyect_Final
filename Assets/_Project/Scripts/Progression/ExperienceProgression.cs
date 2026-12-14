using System;

namespace RobotSurvivor.Prototype
{
    /// <summary>Pure progression rules. Overflow XP carries to later levels.</summary>
    public sealed class ExperienceProgression
    {
        public int Level { get; private set; } = 1;
        // Store thousandths of XP so fractional drops accumulate without floating-point drift.
        internal const int UnitsPerPoint = 1000;
        private long experienceUnits;
        public long Experience => experienceUnits / UnitsPerPoint;
        public long Required => Level switch { 1 => 10, 2 => 17, _ => 24L + (Level - 3L) * 8L };
        public float LevelProgress => experienceUnits / (float)(Required * UnitsPerPoint);
        public int PendingChoices { get; private set; }

        public void Reset()
        {
            Level = 1;
            experienceUnits = 0;
            PendingChoices = 0;
        }

        public void Add(int amount) => AddUnits((long)amount * UnitsPerPoint);

        internal void AddUnits(long units)
        {
            if (units < 0) throw new ArgumentOutOfRangeException(nameof(units));
            experienceUnits += units;
            while (experienceUnits >= Required * UnitsPerPoint)
            {
                experienceUnits -= Required * UnitsPerPoint;
                Level++;
                PendingChoices++;
            }
        }

        public bool ConsumeChoice()
        {
            if (PendingChoices == 0) return false;
            PendingChoices--;
            return true;
        }
    }
}
