using System.Collections.Generic;
using NUnit.Framework;
using RobotSurvivor.Prototype;
using UnityEditor;
using UnityEngine;

namespace RobotSurvivor.Tests
{
    public sealed class VoxelRoguelikeTests
    {
        [Test]
        public void GreedyMeshingMergesFacesAndPreservesPaletteAndEmission()
        {
            var block = new VoxelMeshBuilder(2, 1, 1);
            block.Box(0, 0, 0, 2, 1, 1, VoxelPalette.Wall);
            var merged = block.Build("Solid", Vector3.zero);
            try
            {
                Assert.AreEqual(24, merged.vertexCount, "A solid rectangle should have six quads.");
                Assert.AreEqual(36, merged.triangles.Length);
                Assert.AreEqual(new Vector3(2, 1, 1) / 16, merged.bounds.size);
            }
            finally { Object.DestroyImmediate(merged); }

            block.Box(1, 0, 0, 1, 1, 1, VoxelPalette.Visor, true);
            var split = block.Build("Color boundary", Vector3.zero);
            try
            {
                Assert.AreEqual(40, split.vertexCount, "Two colors keep their outside faces and omit the shared interface.");
                var colors = split.colors32;
                Assert.AreEqual(20, System.Array.FindAll(colors, c => c.a == 255 && c.r == 0 && c.g == 245 && c.b == 212).Length);
                Assert.AreEqual(20, System.Array.FindAll(colors, c => c.a == 0).Length);
                var points = split.vertices;
                var normals = split.normals;
                var triangles = split.triangles;
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                    Assert.Greater(Vector3.Dot(Vector3.Cross(points[b] - points[a], points[c] - points[a]), normals[a]), 0);
                }
            }
            finally { Object.DestroyImmediate(split); }
        }

        [Test]
        public void ItemsFavorUncommonRarityAndCalculateLinearOrDiminishingStacks()
        {
            var settings = AssetDatabase.LoadAssetAtPath<PrototypeSettings>("Assets/_Project/Voxel/Data/PrototypeSettings.asset");
            var catalog = AssetDatabase.LoadAssetAtPath<GameCatalog>("Assets/_Project/Voxel/Data/GameCatalog.asset");
            Assert.NotNull(settings);
            Assert.NotNull(catalog);
            Assert.IsNull(catalog.ValidateCatalog());
            var counts = new int[4];
            foreach (var item in catalog.items) counts[(int)item.rarity]++;
            CollectionAssert.AreEqual(new[] { 5, 11, 3, 3 }, counts);
            CollectionAssert.AreEqual(new[] { 38f, 54f, 7f, 1f }, catalog.rarityWeights);

            var stats = new RunStats(settings, catalog);
            var armor = System.Array.FindIndex(catalog.items, item => item.effect == ItemEffect.Armor);
            var shield = System.Array.FindIndex(catalog.items, item => item.effect == ItemEffect.Shield);
            stats.AddItem(armor); stats.AddItem(armor);
            stats.AddItem(shield);
            Assert.That(stats.Armor, Is.EqualTo(16).Within(.001));
            Assert.That(stats.ShieldAbsorption, Is.EqualTo(.375f).Within(.001));
            stats.AddItem(shield);
            Assert.That(stats.ShieldAbsorption, Is.EqualTo(1.2f / 2.2f).Within(.001));
            int secondArmor = System.Array.FindLastIndex(catalog.items, item => item.effect == ItemEffect.Armor);
            stats.AddItem(secondArmor);
            Assert.That(stats.Armor, Is.EqualTo(21).Within(.001));
            Assert.AreEqual(0, stats.StrengthCount);

            var choices = new List<UpgradeChoice>();
            stats.Candidates(choices);
            Assert.IsFalse(choices.Exists(choice => choice.Category == UpgradeCategory.Repair));
        }

        [Test]
        public void NewStrengthsCombineWithItemsAndUseTheExistingFourSlots()
        {
            var settings = AssetDatabase.LoadAssetAtPath<PrototypeSettings>("Assets/_Project/Voxel/Data/PrototypeSettings.asset");
            var catalog = AssetDatabase.LoadAssetAtPath<GameCatalog>("Assets/_Project/Voxel/Data/GameCatalog.asset");
            Assert.AreEqual(13, catalog.strengths.Length);
            var stats = new RunStats(settings, catalog, RobotChassisId.Azel);
            var candidates = new List<UpgradeChoice>();
            stats.Candidates(candidates);
            foreach (var id in new[] { StrengthId.Precision, StrengthId.Range, StrengthId.Area, StrengthId.DodgeRecovery,
                         StrengthId.Regeneration, StrengthId.Magnetism })
                Assert.True(candidates.Exists(choice => choice.Category == UpgradeCategory.Strength && choice.Index == (int)id));

            foreach (var id in new[] { StrengthId.Precision, StrengthId.Range, StrengthId.Area, StrengthId.DodgeRecovery, StrengthId.Precision })
                Assert.True(stats.Apply(new UpgradeChoice(UpgradeCategory.Strength, (int)id)));
            Assert.AreEqual(4, stats.StrengthCount);
            Assert.False(stats.Apply(new UpgradeChoice(UpgradeCategory.Strength, (int)StrengthId.Magnetism)));
            AddCopies(stats, ItemEffect.Precision, 2);
            AddCopies(stats, ItemEffect.Range, 2);
            AddCopies(stats, ItemEffect.Area, 2);
            AddCopies(stats, ItemEffect.DodgeRecovery, 2);
            AddCopies(stats, ItemEffect.JumpHeight, 2);
            AddCopies(stats, ItemEffect.ProjectileSpeed, 2);
            Assert.That(stats.CriticalChance, Is.EqualTo(.34f).Within(.001f));
            Assert.That(stats.WeaponRange(WeaponId.NutGun), Is.EqualTo(catalog.Weapon(WeaponId.NutGun).range * 1.16f).Within(.001f));
            Assert.That(stats.CoilChainRange, Is.EqualTo(catalog.Weapon(WeaponId.ElectricCoil).chainRange * 1.16f).Within(.001f));
            Assert.That(stats.WeaponAreaRadius(WeaponId.HomingMissiles), Is.EqualTo(catalog.Weapon(WeaponId.HomingMissiles).areaRadius * 1.22f).Within(.001f));
            Assert.That(stats.DodgeRecoveryRate, Is.EqualTo(1.29f).Within(.001f));
            Assert.That(stats.JumpHeight, Is.EqualTo(settings.jumpHeight * 1.16f).Within(.001f));
            Assert.That(stats.ProjectileSpeedMultiplier, Is.EqualTo(1.3f).Within(.001f));

            stats = new RunStats(settings, catalog);
            Assert.True(stats.Apply(new UpgradeChoice(UpgradeCategory.Strength, (int)StrengthId.Regeneration)));
            Assert.True(stats.Apply(new UpgradeChoice(UpgradeCategory.Strength, (int)StrengthId.Magnetism)));
            AddCopies(stats, ItemEffect.Regeneration, 1);
            AddCopies(stats, ItemEffect.PickupRange, 1);
            Assert.That(stats.Regeneration, Is.EqualTo(1.2f).Within(.001f));
            Assert.That(stats.PickupRange, Is.EqualTo(7f).Within(.001f));
            AddCopies(stats, ItemEffect.Precision, 40);
            Assert.That(stats.CriticalChance, Is.EqualTo(.75f).Within(.001f));
            AddCopies(stats, ItemEffect.ArmorPenetration, 40);
            Assert.That(stats.WeaponArmorPenetration, Is.EqualTo(.8f).Within(.001f));

            void AddCopies(RunStats run, ItemEffect effect, int copies)
            {
                int index = System.Array.FindIndex(catalog.items, item => item.effect == effect);
                Assert.GreaterOrEqual(index, 0);
                for (int i = 0; i < copies; i++) run.AddItem(index);
            }
        }

        [Test]
        public void GeneratedArtUsesSharedInstancingAndTheShaderHasNoErrors()
        {
            var art = AssetDatabase.LoadAssetAtPath<VoxelArtSet>("Assets/_Project/Voxel/Resources/RobotSurvivorVoxelArt.asset");
            Assert.NotNull(art);
            Assert.True(art.surface.enableInstancing);
            Assert.True(art.effects.enableInstancing);
            Assert.True(art.enemySurface.enableInstancing);
            Assert.True(art.terminalSurface.enableInstancing);
            Assert.NotNull(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Voxel/Prefabs/Terminal.prefab"));
            Assert.AreEqual(Color.white, art.surface.GetColor("_EmissionTint"));
            Assert.False(ShaderUtil.ShaderHasError(art.surface.shader));
            Assert.AreEqual(GameCatalog.WeaponTypeCount, art.weaponMounts.Length);
            Assert.AreEqual(GameCatalog.WeaponTypeCount, art.weaponProjectiles.Length);
            foreach (var model in art.weaponProjectiles) { Assert.NotNull(model); Assert.Greater(model.vertexCount,0); }
            Assert.AreEqual(7, art.enemies.Length);
            Assert.AreEqual(64, art.floor.bounds.size.x);
        }
    }
}

