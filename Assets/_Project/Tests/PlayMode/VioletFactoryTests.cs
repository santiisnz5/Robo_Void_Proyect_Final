using System.Collections;
using NUnit.Framework;
using RobotSurvivor.Prototype;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace RobotSurvivor.Tests
{
    public sealed class VioletFactoryTests
    {
        [UnityTest] public IEnumerator SecondSectorMatchesFactoryGeometryAndHasAnIsolatedVioletPalette()
        {
            yield return SceneManager.LoadSceneAsync("02_VoxelRoguelike");
            var session = Object.FindAnyObjectByType<GameSession>(); float deadline = Time.realtimeSinceStartup+60;
            while (!session.Ready && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.True(session.Ready,session.LoadingError);
            var first = session.World.Current; Color originalSun = RenderSettings.sun.color;
            session.World.Activate(1,false); var second = session.World.Current;
            Assert.NotNull(second.Factory); Assert.True(second.Factory.IsViolet);
            Assert.AreEqual(first.Factory.AssemblyLines,second.Factory.AssemblyLines);
            Assert.AreEqual(first.Spawn,second.Spawn);
            Assert.AreEqual(first.Obstacles.Length,second.Obstacles.Length);
            for (int i = 0; i < first.Obstacles.Length - first.Beacons.Length; i++)
            {
                Assert.AreEqual(first.Obstacles[i].position,second.Obstacles[i].position);
                Assert.AreEqual(first.Obstacles[i].size,second.Obstacles[i].size);
            }
            for (int z = -110; z <= 110; z += 10) for (int x = -110; x <= 110; x += 10)
                Assert.AreEqual(first.Terrain.Height(x,z),second.Terrain.Height(x,z));
            foreach (var renderer in second.Root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer.sharedMaterial != session.Art.effects)
                    Assert.AreEqual(1,renderer.sharedMaterial.GetFloat("_EnvironmentTheme"),renderer.name);
                Assert.True(renderer.sharedMaterial.enableInstancing);
            }
            foreach (var light in second.Factory.Root.GetComponentsInChildren<Light>()) Assert.AreEqual((Color)VoxelPalette.PortalVortex,light.color);
            Assert.AreNotEqual(originalSun,RenderSettings.sun.color);
            Assert.AreEqual(0,session.Art.surface.GetFloat("_EnvironmentTheme"));
            Assert.AreEqual(0,first.Factory.FloorMaterial.GetFloat("_EnvironmentTheme"));
            Assert.AreEqual(1,second.Factory.FloorMaterial.GetFloat("_FactoryGrid"));
            Assert.True(second.Navigation.Reachable(second.Layout.Defense));
            foreach (Vector3 beacon in second.Layout.Beacons) Assert.True(second.Navigation.Reachable(beacon + Vector3.forward * 4));
            var terminal = second.Computers[0]; terminal.MarkUsed();
            session.World.Activate(1,false);
            Assert.False(terminal.Used);
            Assert.AreEqual(1,terminal.GetComponent<MeshRenderer>().sharedMaterial.GetFloat("_EnvironmentTheme"));
            session.World.Activate(0,false); Assert.AreEqual(originalSun,RenderSettings.sun.color);
            session.World.Activate(2,false); Assert.True(session.World.Current.Factory.IsRed);
            session.World.Activate(3,false); Assert.Null(session.World.Current.Factory);
            session.World.Activate(0,false); Time.timeScale = 1;
        }
    }
}
