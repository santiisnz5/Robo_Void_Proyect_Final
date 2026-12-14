using System;
using System.Collections.Generic;
using UnityEngine;

namespace RobotSurvivor.Prototype
{
    public enum SwarmWave { None, Rush, Easy, Normal, Hard }

    public static class SectorEncounters
    {
        public const double RushStart = 270, RushEnd = 330, OverloadStart = 600;
        internal const int FinalBatchSize = 3;

        // Each row gives health, attack damage and movement speed for phases 1, 2 and 3.
        private static readonly Dictionary<EnemyKind, (float Health, float Damage, float Speed)[]> RegularBalance = new()
        {
            [EnemyKind.Basic]    = new[] { (25f, 12f, 2.50f),  (36f, 13.44f, 2.70f),    (47.50f, 14.88f, 2.90f) },
            [EnemyKind.Runner]   = new[] { (17f, 12f, 4.00f),  (31f, 13.44f, 4.32f),    (45f, 14.88f, 4.64f) },
            [EnemyKind.Tank]     = new[] { (105f, 18f, 1.50f), (152.25f, 20.16f, 1.62f), (199.50f, 22.32f, 1.74f) },
            [EnemyKind.Gunner]   = new[] { (35f, 12f, 1.80f),  (63f, 13.44f, 1.94f),    (85f, 14.88f, 2.09f) },
            [EnemyKind.Elite]    = new[] { (140f, 12f, 2.50f), (300f, 13.44f, 2.70f),   (450f, 14.88f, 2.90f) },
            [EnemyKind.Swarm]    = new[] { (25f, 12f, 4.88f),  (50f, 13.44f, 5.27f),    (75f, 14.88f, 5.66f) },
            [EnemyKind.Sniper]   = new[] { (15f, 20f, 2.63f),  (30f, 22.40f, 2.84f),    (45f, 24.80f, 3.05f) },
            [EnemyKind.Kamikaze] = new[] { (25f, 25f, 6.38f),  (45f, 28f, 6.89f),       (60f, 31f, 7.40f) }
        };

        internal static (float Health, float Damage, float Speed)? RegularEnemyStats(int stageIndex, EnemyKind kind) =>
            RegularBalance.TryGetValue(kind, out var phases) ? phases[Math.Min(stageIndex, phases.Length - 1)] : null;

        public static (SwarmWave Wave, int Population) At(double seconds, int stageIndex = 0)
        {
            if (stageIndex < 0 || stageIndex >= CampaignProgress.StageCount - 1) return (SwarmWave.None, 0);
            if (seconds < OverloadStart)
                return seconds >= RushStart && seconds < RushEnd
                    ? (SwarmWave.Rush, 15) : (SwarmWave.None, 0);
            double overload = seconds - OverloadStart;
            if (overload < 60) return (SwarmWave.Easy, Math.Min(10, FinalBatchSize + Growth(overload)));
            if (overload < 180) return (SwarmWave.Normal, 10 + Growth(overload - 60));
            return (SwarmWave.Hard, 20 + Growth(overload - 180));
        }

        private static int Growth(double seconds) => seconds >= 60 ? 10 : (int)(seconds / 18) * FinalBatchSize;

        private static readonly (float Health, float Damage, float Speed)[] Guardians =
        {
            (35900, 27.60f, 1.80f),
            (45000, 30.91f, 1.94f),
            (55000, 34.22f, 2.09f),
            (110000, 37.54f, 2.23f)
        };

        private static readonly (float FirstHealth, float SecondHealth, float Damage, float Speed)[] Minibosses =
        {
            (968, 3240, 20.40f, 1.90f),
            (1500, 4000, 22.85f, 2.05f),
            (4300, 6700, 25.30f, 2.20f),
            (822.5f, 822.5f, 27.74f, 2.36f)
        };

        public static float GuardianHealth(int stageIndex) => GuardianStats(stageIndex).Health;

        internal static (float Health, float Damage, float Speed) GuardianStats(int stageIndex) => Guardians[stageIndex];

        internal static (float Health, float Damage, float Speed) MinibossStats(int stageIndex, bool second)
        {
            var stats = Minibosses[stageIndex];
            return (second ? stats.SecondHealth : stats.FirstHealth, stats.Damage, stats.Speed);
        }

        public static (EnemyKind Regular, EnemyKind Specialist, int SpecialistCount) RushRoster(int stageIndex) => stageIndex switch
        {
            1 => (EnemyKind.Runner, EnemyKind.Gunner, 5),
            2 => (EnemyKind.Basic, EnemyKind.Kamikaze, 3),
            _ => (EnemyKind.Swarm, EnemyKind.Swarm, 0)
        };

        internal static float FinalSwarmHealth(int stageIndex, SwarmWave wave) => (stageIndex, wave) switch
        {
            (2, SwarmWave.Easy) => 240,
            (2, SwarmWave.Normal) => 160,
            (2, SwarmWave.Hard) => 720,
            (1, _) => 120 * StatMultiplier(wave),
            _ => 40 * StatMultiplier(wave)
        };

        public static bool IsFinalSwarm(SwarmWave wave) => wave is SwarmWave.Easy or SwarmWave.Normal or SwarmWave.Hard;

        public static int StatMultiplier(SwarmWave wave) => wave switch { SwarmWave.Normal => 2, SwarmWave.Hard => 3, _ => 1 };

        public static Color32 ColorFor(SwarmWave wave) => wave switch
        {
            SwarmWave.Easy => new Color32(255, 255, 255, 255),
            SwarmWave.Normal => VoxelPalette.Robot,
            SwarmWave.Hard => new Color32(68, 208, 255, 255),
            _ => VoxelPalette.EnemyCore
        };

        public static string Label(SwarmWave wave) => wave switch
        {
            SwarmWave.Rush => "ENJAMBRE DE ASALTO",
            SwarmWave.Easy => "ENJAMBRE FÁCIL",
            SwarmWave.Normal => "ENJAMBRE NORMAL",
            SwarmWave.Hard => "ENJAMBRE DIFÍCIL",
            _ => ""
        };

    }
}
