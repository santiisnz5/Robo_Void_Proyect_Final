using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using RobotSurvivor.Prototype;
using RobotSurvivor.EditorTools;
namespace RobotSurvivor.Tests
{
    public sealed class CampaignTests
    {
        [TestCase(60)] [TestCase(600)]
        public void FirstThreeStagesRequireTheirGuardianAndFinalStageStartsBossImmediately(double duration)
        {
            var c = new CampaignProgress(duration);
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual(i, c.StageIndex); Assert.False(c.EnterPortal());
                Assert.False(c.NeedsBoss); Assert.True(c.CanSummonGuardian);
                c.Tick(duration - .01); Assert.False(c.PortalReady); c.Tick(.02); Assert.True(c.Overloaded);
                // The overload alone no longer opens the exit.
                Assert.False(c.PortalReady); Assert.False(c.EnterPortal());
                Assert.True(c.MarkBossSpawned()); Assert.True(c.BossActive); Assert.False(c.CanSummonGuardian);
                Assert.False(c.MarkBossSpawned()); Assert.False(c.PortalReady);
                Assert.True(c.MarkBossDefeated()); Assert.False(c.BossActive);
                Assert.True(c.PortalReady); Assert.True(c.EnterPortal());
                Assert.False(c.BossSpawned); Assert.False(c.BossDefeated);
            }
            Assert.AreEqual(3,c.StageIndex); Assert.AreEqual(0,c.StageSeconds);
            Assert.True(c.NeedsBoss); Assert.False(c.PortalReady);
            Assert.True(c.MarkBossSpawned()); Assert.False(c.MarkBossSpawned());
            Assert.True(c.MarkBossDefeated()); Assert.False(c.MarkBossDefeated());
            Assert.True(c.PortalReady); Assert.True(c.EnterPortal());
            Assert.True(c.Finished); Assert.False(c.EnterPortal()); double total = c.TotalSeconds; c.Tick(500); Assert.AreEqual(total, c.TotalSeconds);
        }
        [TestCase(0, 0, 9)]
        [TestCase(0, 119.99, 9)]
        [TestCase(0, 120, 14)]
        [TestCase(0, 240, 22)]
        [TestCase(0, 360, 26)]
        [TestCase(0, 480, 30)]
        [TestCase(0, 600, 35)]
        [TestCase(0, 1800, 35)]
        [TestCase(1, 0, 14)]
        [TestCase(1, 120, 19)]
        [TestCase(1, 240, 25)]
        [TestCase(1, 360, 29)]
        [TestCase(1, 480, 33)]
        [TestCase(1, 600, 38)]
        [TestCase(2, 0, 18)]
        [TestCase(2, 120, 23)]
        [TestCase(2, 240, 28)]
        [TestCase(2, 360, 33)]
        [TestCase(2, 480, 37)]
        [TestCase(2, 600, 42)]
        [TestCase(3, 0, 0)]
        [TestCase(3, 600, 0)]
        public void RegularEnemyLimitFollowsEachSectorClock(int stage, double seconds, int expected)
        {
            Assert.AreEqual(expected, EnemySpawner.RegularEnemyLimit(stage, seconds));
        }
        [TestCase("Assets/_Project/Data/PrototypeSettings.asset")]
        [TestCase("Assets/_Project/Voxel/Data/PrototypeSettings.asset")]
        public void BothConfigurationsUseTheRegularSpawnInterval(string path)
        {
            var settings = AssetDatabase.LoadAssetAtPath<PrototypeSettings>(path);
            Assert.NotNull(settings);
            Assert.AreEqual(.45f, settings.spawnInterval, .001f);
        }
        [TestCase(269.99, SwarmWave.None, 0)]
        [TestCase(270, SwarmWave.Rush, 15)]
        [TestCase(329.99, SwarmWave.Rush, 15)]
        [TestCase(330, SwarmWave.None, 0)]
        [TestCase(600, SwarmWave.Easy, 3)]
        [TestCase(617.99, SwarmWave.Easy, 3)]
        [TestCase(618, SwarmWave.Easy, 6)]
        [TestCase(659.99, SwarmWave.Easy, 10)]
        [TestCase(660, SwarmWave.Normal, 10)]
        [TestCase(678, SwarmWave.Normal, 13)]
        [TestCase(720, SwarmWave.Normal, 20)]
        [TestCase(779.99, SwarmWave.Normal, 20)]
        [TestCase(780, SwarmWave.Hard, 20)]
        [TestCase(840, SwarmWave.Hard, 30)]
        public void FirstSectorSwarmFollowsTheAttackWindowAndThreeOverloadTiers(double seconds, SwarmWave wave, int population)
        {
            Assert.AreEqual((wave, population), SectorEncounters.At(seconds));
        }
        [TestCase(1, EnemyKind.Runner, EnemyKind.Gunner, 5)]
        [TestCase(2, EnemyKind.Basic, EnemyKind.Kamikaze, 3)]
        public void LaterSectorsUseSpecializedRushesAndTheFinalSwarm(int stage, EnemyKind regular, EnemyKind specialist, int count)
        {
            Assert.AreEqual((SwarmWave.Rush, 15), SectorEncounters.At(270, stage));
            Assert.AreEqual((SwarmWave.None, 0), SectorEncounters.At(330, stage));
            Assert.AreEqual((regular, specialist, count), SectorEncounters.RushRoster(stage));
            Assert.AreEqual((SwarmWave.Easy, 3), SectorEncounters.At(600, stage));
            Assert.AreEqual((SwarmWave.Normal, 20), SectorEncounters.At(720, stage));
            Assert.AreEqual((SwarmWave.Hard, 30), SectorEncounters.At(840, stage));
        }
        [Test] public void BossCannotBeDefeatedBeforeSpawning() { Assert.False(new CampaignProgress(600).MarkBossDefeated()); }

        [Test] public void GuardianCanBeSummonedAtAnyTimeOfTheSector()
        {
            var c = new CampaignProgress(600);
            c.Tick(5);
            Assert.False(c.Overloaded); Assert.True(c.CanSummonGuardian);
            Assert.True(c.MarkBossSpawned()); Assert.True(c.MarkBossDefeated());
            Assert.True(c.PortalReady); Assert.True(c.EnterPortal());
            Assert.AreEqual(1, c.StageIndex); Assert.AreEqual(0, c.StageSeconds);
            Assert.True(c.CanSummonGuardian);
        }

        [Test] public void GuardiansGrowTougherInLaterSectors()
        {
            Assert.AreEqual(35900, SectorEncounters.GuardianHealth(0));
            Assert.AreEqual(45000, SectorEncounters.GuardianHealth(1));
            Assert.AreEqual(55000, SectorEncounters.GuardianHealth(2));
            Assert.AreEqual(110000, SectorEncounters.GuardianHealth(3));
        }

        [TestCase(0)] [TestCase(-1)] [TestCase(double.NaN)] [TestCase(double.PositiveInfinity)]
        public void RejectInvalidStageDuration(double duration) { Assert.Throws<ArgumentOutOfRangeException>(() => new CampaignProgress(duration)); }
        [Test] public void RejectInvalidDelta()
        {
            var c = new CampaignProgress(600); Assert.Throws<ArgumentOutOfRangeException>(() => c.Tick(-1)); Assert.Throws<ArgumentOutOfRangeException>(() => c.Tick(double.NaN));
        }
        [TestCase(0, 50, 24, 12)]
        [TestCase(1, 150, 16, 0)]
        [TestCase(2, 450, 20, 9)]
        public void ObjectiveRewardsCanBeClaimedOnlyOnce(int stage, int defeatGoal, int scrapCount, int terminalCount)
        {
            var objectives = new ObjectiveTracker(stage, true, scrapCount, terminalCount);
            Assert.AreEqual(0, objectives.CompletedCount);
            objectives.Kills.Add(999); Assert.True(objectives.Kills.Claim()); Assert.False(objectives.Kills.Claim());
            Assert.False(objectives.Activate(-1));
            Assert.False(objectives.RecordBeaconTask((BeaconTask)(-1)));
            int[] goals = { defeatGoal, scrapCount, terminalCount };
            for (int i = 0; i < goals.Length; i++)
            {
                Assert.AreEqual(goals[i], objectives.BeaconGoalAt(i));
                Assert.Zero(objectives.BeaconProgressAt(i));
                for (int progress = 0; progress < goals[i]; progress++)
                {
                    Assert.False(objectives.Activate(i));
                    Assert.True(objectives.RecordBeaconTask((BeaconTask)i));
                }
                Assert.True(objectives.Activate(i));
                Assert.False(objectives.Activate(i));
                Assert.False(objectives.RecordBeaconTask((BeaconTask)i));
            }
            Assert.True(objectives.Devices.Claim()); objectives.Defense.Add(100); Assert.True(objectives.Defense.Claim()); Assert.AreEqual(3, objectives.CompletedCount);
        }
        [Test] public void MultipleLevelsPreserveOverflowAndRequireSeparateChoices()
        {
            var p = new ExperienceProgression();
            Assert.AreEqual(10, p.Required);
            p.Add(9);
            Assert.AreEqual(1, p.Level);
            p.Add(1);
            Assert.AreEqual(2, p.Level);
            Assert.AreEqual(17, p.Required);
            p.Add(90);
            Assert.AreEqual(5, p.Level);
            Assert.AreEqual(17, p.Experience);
            Assert.AreEqual(4, p.PendingChoices);
            for (int i = 0; i < 4; i++) Assert.True(p.ConsumeChoice()); Assert.False(p.ConsumeChoice()); p.Reset(); Assert.AreEqual(1, p.Level); Assert.AreEqual(0, p.Experience);
        }
        [Test] public void ObjectiveBonusesDoNotConsumeStrengthSlotsOrSurviveReset()
        {
            var settings = AssetDatabase.LoadAssetAtPath<PrototypeSettings>("Assets/_Project/Data/PrototypeSettings.asset");
            var catalog = AssetDatabase.LoadAssetAtPath<GameCatalog>("Assets/_Project/Data/GameCatalog.asset");
            var stats = new RunStats(settings, catalog); float health = stats.MaxHealth, damage = stats.Damage;
            stats.AddObjectiveHealth(20); stats.AddObjectiveDamage(.1f); Assert.AreEqual(0, stats.StrengthCount); Assert.AreEqual(health + 20, stats.MaxHealth); Assert.Greater(stats.Damage, damage);
            var clean = new RunStats(settings, catalog); Assert.AreEqual(health, clean.MaxHealth); Assert.AreEqual(damage, clean.Damage);
        }
        [Test] public void EquippedStrengthsCanExceedTheirOldRanksAndStillAppearInOffers()
        {
            var settings = AssetDatabase.LoadAssetAtPath<PrototypeSettings>("Assets/_Project/Data/PrototypeSettings.asset");
            var catalog = AssetDatabase.LoadAssetAtPath<GameCatalog>("Assets/_Project/Data/GameCatalog.asset"); var stats = new RunStats(settings, catalog);
            float baseHealth = stats.MaxHealth;
            for (int i = 0; i < 4; i++)
                for (int rank = 0; rank < 20; rank++)
                    Assert.True(stats.Apply(new UpgradeChoice(UpgradeCategory.Strength, i)));
            Assert.AreEqual(20, stats.StrengthLevel(StrengthId.Health));
            Assert.AreEqual(baseHealth + 20 * catalog.Strength(StrengthId.Health).value, stats.MaxHealth, .01f);
            Assert.AreEqual(GameCatalog.StrengthSlots, stats.StrengthCount);
            Assert.False(stats.CanUpgradeStrength(StrengthId.Projectiles));
            for (int i = 0; i < 4; i++) while (stats.CanUpgradeWeapon((WeaponId)i)) stats.Apply(new UpgradeChoice(UpgradeCategory.Weapon, i));
            var choices = new List<UpgradeChoice>(); stats.Candidates(choices);
            Assert.AreEqual(GameCatalog.StrengthSlots, choices.Count);
            foreach (var choice in choices)
            {
                Assert.AreEqual(UpgradeCategory.Strength, choice.Category);
                Assert.AreEqual(20, stats.StrengthLevel((StrengthId)choice.Index));
                StringAssert.Contains("Nv. 20 → 21\n", stats.Description(choice));
            }
        }
        [Test] public void ItemOffersStayDistinctAcrossManyDraws()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<GameCatalog>("Assets/_Project/Data/GameCatalog.asset"); var saved = UnityEngine.Random.state;
            try { UnityEngine.Random.InitState(77); var result = new int[3]; for (int n = 0; n < 1000; n++) { ItemOfferGenerator.Fill(catalog, result); Assert.AreEqual(3, new HashSet<int>(result).Count); foreach (int index in result) Assert.GreaterOrEqual(index, 0); } }
            finally { UnityEngine.Random.state = saved; }
        }
        [Test] public void ProjectReferencesAndAudioExist() { Assert.IsEmpty(ReleaseTools.InspectProject()); }
    }
}
