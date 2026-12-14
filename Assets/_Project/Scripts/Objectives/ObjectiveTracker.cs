using System;

namespace RobotSurvivor.Prototype
{
    public enum ObjectiveKind { Eliminate, Activate, Defend }
    public enum BeaconTask { DefeatEnemies, SearchScrap, CollectTerminalItem }
    public sealed class ObjectiveProgress
    {
        public ObjectiveKind Kind { get; }
        public double Target { get; }
        public double Progress { get; private set; }
        public bool Claimed { get; private set; }
        public bool Complete => Progress >= Target;
        public ObjectiveProgress(ObjectiveKind kind, double target) { Kind = kind; Target = Math.Max(1, target); }
        public void Add(double value) { if (!Claimed && value > 0 && !double.IsInfinity(value)) Progress = Math.Min(Target, Progress + value); }
        // Claim before applying rewards, including rewards that change the session state.
        public bool Claim() { if (!Complete || Claimed) return false; Claimed = true; return true; }
    }
    public sealed class ObjectiveTracker
    {
        private static readonly int[] BeaconDefeatGoals = { 50, 150, 450 };
        private static readonly (string Instruction, string MapLabel)[] BeaconTasks =
        {
            ("Elimina enemigos", "BAJAS"),
            ("Registra toda la chatarra", "CHATARRAS"),
            ("Recoge un ítem de cada computadora", "COMPUTADORAS")
        };
        internal const int BeaconCount = 3;
        public ObjectiveProgress Kills { get; }
        public ObjectiveProgress Devices { get; }
        public ObjectiveProgress Defense { get; }
        private readonly int[] beaconGoals;
        private readonly int[] beaconProgress = new int[BeaconCount];
        private readonly bool[] activated = new bool[BeaconCount];
        public int CompletedCount => (Kills.Claimed ? 1 : 0) + (Devices.Claimed ? 1 : 0) + (Defense.Claimed ? 1 : 0);
        public ObjectiveTracker(int stage, bool quick, int scrapCount, int terminalCount)
        {
            Kills = new ObjectiveProgress(ObjectiveKind.Eliminate, 1);
            Devices = new ObjectiveProgress(ObjectiveKind.Activate, BeaconCount);
            Defense = new ObjectiveProgress(ObjectiveKind.Defend, quick ? 8 : 25 + stage * 3);
            beaconGoals = new[] { BeaconDefeatGoals[stage], scrapCount, terminalCount };
        }
        public bool Activate(int index)
        {
            if (!CanActivateBeacon(index)) return false;
            activated[index] = true; Devices.Add(1); return true;
        }

        public int BeaconProgressAt(int index) => (uint)index < BeaconCount ? beaconProgress[index] : 0;

        public int BeaconGoalAt(int index) => beaconGoals[index];

        internal static string BeaconInstruction(int index) => BeaconTasks[index].Instruction;
        internal static string BeaconMapLabel(int index) => BeaconTasks[index].MapLabel;

        public bool CanActivateBeacon(int index) =>
            (uint)index < BeaconCount && beaconProgress[index] == BeaconGoalAt(index) && !IsActivated(index);

        public bool RecordBeaconTask(BeaconTask task)
        {
            int index = (int)task;
            if ((uint)index >= BeaconCount || beaconProgress[index] >= BeaconGoalAt(index)) return false;
            beaconProgress[index]++;
            return true;
        }

        public bool IsActivated(int index) => index >= 0 && index < activated.Length && activated[index];
    }
}
