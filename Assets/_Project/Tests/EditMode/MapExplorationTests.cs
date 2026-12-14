using NUnit.Framework;
using UnityEngine;
using RobotSurvivor.Prototype;

namespace RobotSurvivor.Tests
{
    public sealed class MapExplorationTests
    {
        [Test] public void ExplorationRetainsVisitedAreasAndResetHidesThem()
        {
            using (var map = new MapExploration())
            {
                Assert.AreEqual(0, map.RevealedCells);
                Assert.False(map.IsRevealed(Vector3.zero));
                Assert.True(map.Reveal(Vector3.zero));
                int first = map.RevealedCells;
                Assert.True(map.IsRevealed(Vector3.zero));
                Assert.True(map.IsRevealed(new Vector3(30, 0, 0)));
                Assert.False(map.IsRevealed(new Vector3(32, 0, 0)));
                Assert.False(map.IsRevealed(new Vector3(24, 0, 24)));
                Assert.False(map.IsRevealed(new Vector3(60, 0, 60)));
                Assert.False(map.Reveal(Vector3.zero));
                Assert.AreEqual(first, map.RevealedCells);
                Assert.True(map.Reveal(new Vector3(60, 0, 60)));
                Assert.True(map.IsRevealed(Vector3.zero));
                Assert.Greater(map.RevealedCells, first);
                Assert.Less(map.Fraction, .1f);
                map.Reset();
                Assert.AreEqual(0, map.RevealedCells);
                Assert.False(map.IsRevealed(Vector3.zero));
                Assert.False(map.IsRevealed(new Vector3(60, 0, 60)));
            }
        }

        [Test] public void DiscoveryClipsToMapEdgesWithoutWrapping()
        {
            using (var map = new MapExploration())
            using (var middle = new MapExploration())
            {
                var corner = new Vector3(VoxelTerrain.Half - 1, 0, VoxelTerrain.Half - 1);
                Assert.True(map.Reveal(corner));
                Assert.True(map.IsRevealed(corner));
                Assert.False(map.IsRevealed(-corner));
                Assert.False(map.Reveal(new Vector3(VoxelTerrain.Half + 1, 0, 0)));
                Assert.False(map.IsRevealed(new Vector3(VoxelTerrain.Half + 1, 0, 0)));
                middle.Reveal(Vector3.zero);
                Assert.Less(map.RevealedCells * 2, middle.RevealedCells);
            }
        }
    }
}
