using System;

namespace RobotSurvivor.Prototype
{
    // No scene or time-scale dependency: the session advances this only during play.
    public sealed class CampaignProgress
    {
        public const int StageCount = 4;
        public int StageIndex { get; private set; }
        public double StageSeconds { get; private set; }
        public double TotalSeconds { get; private set; }
        public double Duration { get; }
        public bool BossSpawned { get; private set; }
        public bool BossDefeated { get; private set; }
        public bool Finished { get; private set; }
        public bool Overloaded => StageSeconds >= Duration;
        public bool IsFinalStage => StageIndex == StageCount - 1;
        /// <summary>The final guardian appears on arrival; the other sectors summon theirs at the portal.</summary>
        public bool NeedsBoss => IsFinalStage && !BossSpawned && !Finished;
        public bool CanSummonGuardian => !IsFinalStage && !BossSpawned && !Finished;
        public bool BossActive => BossSpawned && !BossDefeated && !Finished;
        /// <summary>Every sector opens its exit only after its guardian falls. The timer only triggers the overload.</summary>
        public bool PortalReady => !Finished && BossDefeated;
        public CampaignProgress(double duration)
        {
            if (double.IsNaN(duration) || double.IsInfinity(duration) || duration <= 0) throw new ArgumentOutOfRangeException(nameof(duration));
            Duration = duration;
        }
        public void Tick(double seconds)
        {
            if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds < 0) throw new ArgumentOutOfRangeException(nameof(seconds));
            if (Finished) return;
            StageSeconds += seconds; TotalSeconds += seconds;
        }
        public bool MarkBossSpawned()
        {
            if (!NeedsBoss && !CanSummonGuardian) return false;
            BossSpawned = true; return true;
        }
        public bool MarkBossDefeated()
        {
            if (!BossSpawned || BossDefeated || Finished) return false;
            BossDefeated = true; return true;
        }
        public bool EnterPortal()
        {
            if (!PortalReady) return false;
            if (IsFinalStage) { Finished = true; return true; }
            StageIndex++; StageSeconds = 0; BossSpawned = BossDefeated = false; return true;
        }
    }
}
