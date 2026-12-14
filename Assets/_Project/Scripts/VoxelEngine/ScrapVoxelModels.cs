using System;
using UnityEngine;
using static RobotSurvivor.Prototype.VoxelPalette;

namespace RobotSurvivor.Prototype
{
    internal sealed class ScrapVoxelModels : IDisposable
    {
        internal Mesh Pile { get; } = BuildPile();
        internal Mesh Locator { get; } = VoxelMeshBuilder.Crystal(ScrapPile.MarkerColor, "Señal de chatarra");
        internal Mesh Attributes { get; } = BuildAttributes();
        private Mesh Magnet { get; } = BuildMagnet();
        private Mesh Experience { get; } = BuildExperience();

        internal Mesh Pickup(ScrapReward reward) => reward switch
        {
            ScrapReward.Attributes => Attributes,
            ScrapReward.Magnet => Magnet,
            ScrapReward.DoubleExperience => Experience,
            _ => null
        };

        internal static Color Color(ScrapReward reward) => reward switch
        {
            ScrapReward.Attributes => Legendary,
            ScrapReward.Magnet => Coil,
            ScrapReward.DoubleExperience => PortalVortex,
            _ => ScrapPile.MarkerColor
        };

        private static Mesh BuildPile()
        {
            var m = new VoxelMeshBuilder(27, 13, 23);
            m.Box(3, 0, 4, 21, 2, 16, Floor);
            m.Box(4, 1, 3, 9, 5, 7, Joints);
            m.Box(5, 5, 4, 7, 2, 5, WallTrim);
            m.Box(1, 0, 13, 10, 3, 3, Wall);
            m.Box(14, 1, 14, 10, 3, 7, Joints);
            m.Box(15, 4, 16, 8, 1, 4, WallTrim);
            m.Box(11, 3, 8, 9, 5, 8, Wall);
            m.Box(12, 8, 9, 7, 1, 6, WallTrim);
            m.Box(10, 9, 11, 9, 2, 3, Joints);
            m.Box(12, 11, 12, 6, 1, 2, Nut);
            m.Box(17, 2, 4, 8, 2, 2, WallTrim);
            m.Box(22, 3, 4, 2, 3, 2, Joints);
            m.Box(6, 2, 15, 5, 4, 4, Enemy);
            m.Box(6, 3, 19, 5, 1, 1, Nut);
            m.Box(23, 0, 18, 3, 2, 4, Wall);
            m.Box(2, 0, 2, 3, 1, 2, Metal);
            m.Box(2, 1, 3, 10, 1, 1, WallTrim);
            m.Box(4, 6, 3, 8, 1, 1, Metal);
            m.Box(5, 2, 2, 7, 3, 1, Floor);
            for (int x = 5; x < 12; x += 2) m.Box(x, 3, 2, 1, 2, 1, WallTrim);
            m.Box(11, 5, 7, 8, 2, 1, Joints);
            for (int x = 12; x <= 18; x += 3) m.Box(x, 5, 7, 1, 2, 1, Nut);
            m.Box(13, 8, 9, 5, 1, 1, Metal);
            m.Box(13, 8, 14, 5, 1, 1, Metal);
            m.Box(14, 2, 20, 8, 1, 1, WallTrim);
            m.Box(15, 4, 16, 1, 1, 4, Metal);
            m.Box(22, 4, 16, 1, 1, 4, Metal);
            return m.Build("Pila de chatarra industrial", new Vector3(13.5f, 0, 11.5f) * VoxelMeshBuilder.Unit);
        }

        private static Mesh BuildAttributes()
        {
            var m = new VoxelMeshBuilder(10, 12, 6);
            m.Box(1, 0, 0, 8, 12, 6, Joints);
            m.Box(0, 2, 1, 10, 8, 4, WallTrim);
            m.Box(1, 1, 5, 8, 10, 1, Enemy);
            for (int step = 0; step < 3; step++)
            {
                int y = 3 + step * 2;
                m.Box(2, y, 5, 6, 1, 1, Legendary, true);
                m.Box(4, y + 1, 5, 2, 1, 1, Legendary, true);
            }
            return m.Build("Cartucho de atributos", new Vector3(5, 6, 3) * VoxelMeshBuilder.Unit);
        }

        private static Mesh BuildMagnet()
        {
            var m = new VoxelMeshBuilder(12, 11, 5);
            m.Box(0, 3, 0, 3, 8, 5, WallTrim);
            m.Box(9, 3, 0, 3, 8, 5, WallTrim);
            m.Box(1, 0, 0, 10, 3, 5, Joints);
            m.Box(0, 8, 0, 3, 3, 5, Coil, true);
            m.Box(9, 8, 0, 3, 3, 5, Coil, true);
            m.Box(3, 1, 4, 6, 1, 1, Visor, true);
            return m.Build("Imán de experiencia", new Vector3(6, 5.5f, 2.5f) * VoxelMeshBuilder.Unit);
        }

        private static Mesh BuildExperience()
        {
            var m = new VoxelMeshBuilder(12, 12, 6);
            m.Box(1, 1, 0, 10, 10, 6, PortalFrame);
            for (int i = 0; i < 4; i++)
            {
                m.Box(0, 2 + i * 2, 2, 2, 1, 2, Metal);
                m.Box(10, 2 + i * 2, 2, 2, 1, 2, Metal);
            }
            m.Box(2, 2, 5, 8, 8, 1, PortalVortex, true);
            m.Box(5, 4, 5, 2, 4, 1, Panels, true);
            m.Box(4, 5, 5, 4, 2, 1, Panels, true);
            return m.Build("Duplicador de experiencia", new Vector3(6, 6, 3) * VoxelMeshBuilder.Unit);
        }

        public void Dispose()
        {
            foreach (var mesh in new[] { Pile, Locator, Attributes, Magnet, Experience }) UnityEngine.Object.Destroy(mesh);
        }
    }
}
