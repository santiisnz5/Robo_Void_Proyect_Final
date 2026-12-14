using System;
using System.Collections.Generic;
using UnityEngine;

namespace RobotSurvivor.Prototype
{
    internal sealed class ChallengeAttempt
    {
        private readonly int[,] values = new int[CampaignProgress.StageCount + 1, (int)ChallengeMetric.Count];

        internal void Reset() => Array.Clear(values, 0, values.Length);

        internal void Count(int sector, ChallengeMetric metric)
        {
            values[sector, (int)metric]++;
            values[0, (int)metric]++;
        }

        internal void Observe(int sector, int explored, int level, bool won)
        {
            values[0, (int)ChallengeMetric.SectorReached] = sector;
            values[0, (int)ChallengeMetric.Level] = level;
            values[0, (int)ChallengeMetric.Victory] = won ? 1 : 0;
            values[sector, (int)ChallengeMetric.Exploration] = explored;
        }

        internal int Read(ChallengeDefinition mission)
        {
            return mission.Sector > values[0, (int)ChallengeMetric.SectorReached]
                ? -1 : values[mission.Sector, (int)mission.Metric];
        }
    }

    internal sealed class ChallengeJournal
    {
        private const string CompletedValue = "complete";
        private const string LegacyValue = "legacy";
        private readonly string prefix;
        private readonly HashSet<ChallengeDefinition> unlocked = new HashSet<ChallengeDefinition>();
        private readonly Dictionary<ChallengeDefinition, int> best = new Dictionary<ChallengeDefinition, int>();

        internal ChallengeJournal(string prefix)
        {
            this.prefix = prefix;
            string migrationKey = prefix + "MissionSchema";
            bool migrateLegacyUnlocks = !PlayerPrefs.HasKey(migrationKey);
            bool migrated = migrateLegacyUnlocks;
            foreach (var mission in Challenges.All)
            {
                string state = PlayerPrefs.GetString(StateKey(mission));
                if (state == CompletedValue || state == LegacyValue) unlocked.Add(mission);
                else if (migrateLegacyUnlocks && EarnedPreviously(mission))
                {
                    unlocked.Add(mission);
                    PlayerPrefs.SetString(StateKey(mission), LegacyValue);
                }

                int value = PlayerPrefs.GetInt(ProgressKey(mission), -1);
                if (value < 0 && TryReadPreviousProgress(mission, out value))
                {
                    PlayerPrefs.SetInt(ProgressKey(mission), value);
                    migrated = true;
                }
                if (value >= 0) best.Add(mission, value);
                if (value >= mission.Target && unlocked.Add(mission))
                {
                    PlayerPrefs.SetString(StateKey(mission), CompletedValue);
                    migrated = true;
                }
            }
            if (migrateLegacyUnlocks) PlayerPrefs.SetInt(migrationKey, 1);
            if (migrated) PlayerPrefs.Save();
        }

        internal bool Completed(ChallengeDefinition mission) => unlocked.Contains(mission);
        internal int Progress(ChallengeDefinition mission) => best.TryGetValue(mission, out int value) ? value : -1;

        internal void Record(ChallengeAttempt attempt, List<ChallengeDefinition> newUnlocks)
        {
            foreach (var mission in Challenges.All)
            {
                if (Completed(mission)) continue;
                int value = attempt.Read(mission);
                if (value >= mission.Target)
                {
                    unlocked.Add(mission);
                    newUnlocks.Add(mission);
                    PlayerPrefs.SetString(StateKey(mission), CompletedValue);
                }

                if (value <= Progress(mission)) continue;
                best[mission] = value;
                PlayerPrefs.SetInt(ProgressKey(mission), value);
            }
        }

        private string StateKey(ChallengeDefinition mission) => prefix + "Mission." + mission.SaveId;
        private string ProgressKey(ChallengeDefinition mission) => StateKey(mission) +
            (mission.ProgressVersion == 1 ? ".BestSingle" : ".BestSingle." + mission.ProgressVersion);

        private bool TryReadPreviousProgress(ChallengeDefinition mission, out int value)
        {
            value = -1;
            if (mission.PreviousIndex < 0) return false;
            string[] fields = PlayerPrefs.GetString(StateKey(mission) + ".Best").Split(',');
            if (mission.PreviousIndex >= fields.Length || !int.TryParse(fields[mission.PreviousIndex], out int previous) ||
                previous < 0) return false;
            value = previous;
            return true;
        }

        private bool EarnedPreviously(ChallengeDefinition mission)
        {
            // Thresholds from the release that unlocked rewards through single metrics.
            var legacy = (mission.Category, mission.RewardId) switch
            {
                (UnlockCategory.Chassis, (int)RobotChassisId.Espectro) => ("BestKills", 25),
                (UnlockCategory.Chassis, (int)RobotChassisId.Bastion) => ("BestPhase", 2),
                (UnlockCategory.Chassis, (int)RobotChassisId.AeroX) => ("Challenge.ScrapSearched", 6),
                (UnlockCategory.Chassis, (int)RobotChassisId.TeslaV) => ("Challenge.ComputersUsed", 5),
                (UnlockCategory.Chassis, (int)RobotChassisId.Pyros) => ("Challenge.ElitesDefeated", 5),
                (UnlockCategory.Chassis, (int)RobotChassisId.Azel) => ("BestKills", 175),
                (UnlockCategory.Chassis, (int)RobotChassisId.BioCore) => ("Victories", 1),
                (UnlockCategory.Weapon, (int)WeaponId.HomingMissiles) => ("BestKills", 75),
                (UnlockCategory.Weapon, (int)WeaponId.IndustrialLaser) => ("Challenge.GeneratorsDefended", 2),
                (UnlockCategory.Weapon, (int)WeaponId.MagneticMineLayer) => ("Challenge.BeaconSetsActivated", 2),
                (UnlockCategory.Weapon, (int)WeaponId.MicroDroneBay) => ("Challenge.MinibossesDefeated", 4),
                (UnlockCategory.Strength, (int)StrengthId.Projectiles) => ("BestKills", 50),
                (UnlockCategory.Strength, (int)StrengthId.Lifesteal) => ("BestPhase", 3),
                (UnlockCategory.Item, (int)ItemEffect.Shield) => ("Challenge.MinibossesDefeated", 2),
                (UnlockCategory.Item, (int)ItemEffect.StaticShock) => ("Challenge.ScrapSearched", 12),
                (UnlockCategory.Item, (int)ItemEffect.Reactor) => ("BestPhase", 4),
                _ => (null, 0)
            };
            return legacy.Item1 != null && PlayerPrefs.GetInt(prefix + legacy.Item1, 0) >= legacy.Item2;
        }
    }
}
