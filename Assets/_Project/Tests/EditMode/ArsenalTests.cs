using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using RobotSurvivor.Prototype;
namespace RobotSurvivor.Tests
{
    public sealed class ArsenalTests
    {
        [Test] public void AllLoadoutsKeepThePrimaryAndExcludeNewWeaponsAtFourSlots()
        {
            var config = AssetDatabase.LoadAssetAtPath<PrototypeSettings>("Assets/_Project/Voxel/Data/PrototypeSettings.asset");
            var catalog = AssetDatabase.LoadAssetAtPath<GameCatalog>("Assets/_Project/Voxel/Data/GameCatalog.asset");
            Assert.IsNull(catalog.ValidateCatalog()); Assert.AreEqual(GameCatalog.WeaponTypeCount,catalog.weapons.Length);
            var choices = new List<UpgradeChoice>();
            for (int a = 1; a < catalog.weapons.Length - 2; a++)
            for (int b = a + 1; b < catalog.weapons.Length - 1; b++)
            for (int c = b + 1; c < catalog.weapons.Length; c++)
            {
                var stats = new RunStats(config,catalog);
                foreach (int id in new[] { a,b,c }) Assert.True(stats.Apply(new UpgradeChoice(UpgradeCategory.Weapon,id)));
                Assert.AreEqual(4,stats.WeaponCount); Assert.AreEqual(WeaponId.NutGun,stats.WeaponInSlot(0));
                stats.Candidates(choices);
                foreach (var choice in choices)
                    if (choice.Category == UpgradeCategory.Weapon) Assert.Greater(stats.WeaponLevel((WeaponId)choice.Index),0);
                foreach (int id in new[] { 0,a,b,c })
                {
                    int slot = stats.SlotFor((WeaponId)id);
                    while (stats.CanUpgradeWeapon((WeaponId)id)) Assert.True(stats.Apply(new UpgradeChoice(UpgradeCategory.Weapon,id)));
                    Assert.AreEqual(8,stats.WeaponLevel((WeaponId)id)); Assert.AreEqual(slot,stats.SlotFor((WeaponId)id));
                }
                Assert.AreEqual(4,stats.WeaponCount); stats.Candidates(choices);
                Assert.False(choices.Exists(x => x.Category == UpgradeCategory.Weapon));
            }
        }
        [Test] public void AllModelsPreserveTheirEmissivePaletteAndSynergyDescriptions()
        {
            var art = AssetDatabase.LoadAssetAtPath<VoxelArtSet>("Assets/_Project/Voxel/Resources/RobotSurvivorVoxelArt.asset");
            var catalog = AssetDatabase.LoadAssetAtPath<GameCatalog>("Assets/_Project/Voxel/Data/GameCatalog.asset");
            for (int i = 0; i < GameCatalog.WeaponTypeCount; i++)
            {
                var expected = ArsenalCatalog.Color((WeaponId)i); bool found = false;
                foreach (var color in art.weaponMounts[i].colors32)
                    found |= color.a == 255 && color.r == expected.r && color.g == expected.g && color.b == expected.b;
                Assert.True(found,"Color emisivo ausente: "+(WeaponId)i);
                Assert.NotNull(art.weaponProjectiles[i]);
                Assert.IsNotEmpty(catalog.weapons[i].projectileSynergy);
                Assert.IsNotEmpty(catalog.weapons[i].attackRateSynergy);
                Assert.AreEqual(8,catalog.weapons[i].maxLevel);
            }
        }

        [Test] public void EachChassisKeepsItsOwnLevelOneWeaponInSlotZero()
        {
            var config = AssetDatabase.LoadAssetAtPath<PrototypeSettings>("Assets/_Project/Voxel/Data/PrototypeSettings.asset");
            var catalog = AssetDatabase.LoadAssetAtPath<GameCatalog>("Assets/_Project/Voxel/Data/GameCatalog.asset");
            var expected = new[]
            {
                WeaponId.NutGun, WeaponId.NutGun, WeaponId.NutGun, WeaponId.WindNeedler, WeaponId.InductionNet,
                WeaponId.SlagCannon, WeaponId.CobaltStinger, WeaponId.IsotopeEmitter
            };
            for (int i = 0; i < expected.Length; i++)
            {
                var stats = new RunStats(config, catalog, (RobotChassisId)i);
                var primary = expected[i];
                Assert.AreEqual(primary, stats.PrimaryWeapon);
                Assert.AreEqual(primary, stats.WeaponInSlot(0));
                Assert.AreEqual(1, stats.WeaponLevel(primary));
                Assert.AreEqual(1, stats.WeaponCount);
                Assert.AreEqual(stats.WeaponDamage(primary), stats.Damage);
                for (int slot = 1; slot < GameCatalog.WeaponSlots; slot++) Assert.IsNull(stats.WeaponInSlot(slot));
                if (primary == WeaponId.NutGun) continue;
                Assert.True(stats.Apply(new UpgradeChoice(UpgradeCategory.Weapon, (int)WeaponId.NutGun)));
                Assert.AreEqual(primary, stats.WeaponInSlot(0));
                Assert.AreEqual(WeaponId.NutGun, stats.WeaponInSlot(1));
            }
        }
    }
}
