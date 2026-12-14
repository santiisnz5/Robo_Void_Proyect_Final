using System.Collections;
using NUnit.Framework;
using RobotSurvivor.Prototype;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace RobotSurvivor.Tests
{
    public sealed class RedFactoryTests
    {
        [UnityTest] public IEnumerator ThirdFactoryCopiesTheFirstLayoutAndKeepsItsRedPaletteIndependent()
        {
            yield return SceneManager.LoadSceneAsync("02_VoxelRoguelike");
            var session = Object.FindAnyObjectByType<GameSession>(); float deadline = Time.realtimeSinceStartup+60;
            while (!session.Ready && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.True(session.Ready,session.LoadingError);
            var first = session.World.Current; Color daylight = RenderSettings.sun.color;
            session.World.Activate(2,false); var third = session.World.Current;
            Assert.True(third.Factory.IsRed); Assert.AreEqual(FactoryTheme.Red,third.Factory.Theme);
            Assert.AreEqual(first.Spawn,third.Spawn);
            Assert.AreEqual(first.Factory.AssemblyLines,third.Factory.AssemblyLines);
            Assert.AreEqual(first.Obstacles.Length,third.Obstacles.Length);
            Assert.AreEqual(first.Hazards.Length,third.Hazards.Length);
            for (int i = 0; i < first.Obstacles.Length - first.Beacons.Length; i++)
            {
                Assert.AreEqual(first.Obstacles[i].position,third.Obstacles[i].position);
                Assert.AreEqual(first.Obstacles[i].size,third.Obstacles[i].size);
            }
            for (int z = -110; z <= 110; z += 10) for (int x = -110; x <= 110; x += 10)
                Assert.AreEqual(first.Terrain.Height(x,z),third.Terrain.Height(x,z));
            foreach (var renderer in third.Root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer.sharedMaterial != session.Art.effects)
                {
                    Assert.AreEqual(1,renderer.sharedMaterial.GetFloat("_EnvironmentTheme"),renderer.name);
                    Assert.That(Vector4.Distance((Color)VoxelPalette.FactoryRed,renderer.sharedMaterial.GetColor("_EnvironmentHue")),Is.LessThan(.00001f),renderer.name);
                }
                Assert.True(renderer.sharedMaterial.enableInstancing);
            }
            foreach (var light in third.Factory.Root.GetComponentsInChildren<Light>()) Assert.AreEqual((Color)VoxelPalette.FactoryRed,light.color);
            Assert.True(third.Navigation.Reachable(third.Layout.Defense));
            foreach (Vector3 beacon in third.Layout.Beacons) Assert.True(third.Navigation.Reachable(beacon + Vector3.forward * 4));
            Assert.AreEqual(1,third.Factory.FloorMaterial.GetFloat("_FactoryGrid"));
            Assert.AreNotEqual(daylight,RenderSettings.sun.color);
            var redMaterial = third.Factory.SurfaceMaterial;
            session.World.Activate(1,false);
            Assert.True(session.World.Current.Factory.IsViolet);
            Assert.AreNotSame(redMaterial,session.World.Current.Factory.SurfaceMaterial);
            Assert.That(Vector4.Distance((Color)VoxelPalette.PortalVortex,session.World.Current.Factory.SurfaceMaterial.GetColor("_EnvironmentHue")),Is.LessThan(.00001f));
            session.World.Activate(0,false);
            Assert.False(first.Factory.IsThemed); Assert.AreEqual(daylight,RenderSettings.sun.color);
            Assert.AreEqual(0,session.Art.surface.GetFloat("_EnvironmentTheme"));
            session.World.Activate(3,false); Assert.Null(session.World.Current.Factory);
            session.World.Activate(0,false); Time.timeScale = 1;
        }
    }
}
