using UnityEngine;

namespace RobotSurvivor.Prototype
{
    /// <summary>Solid voxel factory modules in the shared 1/16-metre palette.</summary>
    public static class FactoryVoxelModels
    {
        private static readonly Color32 Steel = new Color32(102, 113, 129, 255);
        private static readonly Color32 Rail = new Color32(165, 174, 187, 255);
        private static readonly Color32 Recess = new Color32(22, 26, 36, 255);
        private static readonly Color32 Safety = new Color32(217, 162, 41, 255);

        public static Mesh Conveyor(Color32 signal)
        {
            var b = new VoxelMeshBuilder(48, 66, 128);
            foreach (int x in new[] { 4, 39 })
            foreach (int z in new[] { 5, 57, 113 })
            {
                b.Box(x, 0, z, 5, 18, 9, VoxelPalette.Joints);
                b.Box(x - 2, 0, z - 2, 9, 3, 13, VoxelPalette.WallTrim);
            }
            b.Box(5, 15, 0, 38, 7, 128, VoxelPalette.Wall);
            b.Box(9, 22, 1, 30, 2, 126, VoxelPalette.Joints);
            for (int z = 2; z < 126; z += 8) b.Box(10, 24, z, 28, 1, 5, VoxelPalette.WallTrim);
            foreach (int x in new[] { 3, 41 })
            {
                b.Box(x, 22, 0, 4, 5, 128, VoxelPalette.WallTrim);
                b.Box(x + 1, 26, 0, 1, 1, 128, VoxelPalette.Metal);
                b.Box(x, 18, 0, 4, 3, 128, VoxelPalette.Joints);
                for (int z = 9; z < 119; z += 24)
                {
                    b.Box(x, 22, z, 4, 2, 15, Rail);
                    b.Box(x == 3 ? x : x + 3, 24, z + 2, 1, 1, 11, signal, true);
                }
            }
            // Press gantry, open beneath its upper beam.
            foreach (int x in new[] { 0, 42 })
            {
                b.Box(x, 0, 89, 6, 62, 20, VoxelPalette.Wall);
                b.Box(x + 1, 7, 88, 4, 48, 2, VoxelPalette.WallTrim);
            }
            b.Box(0, 59, 87, 48, 7, 24, VoxelPalette.WallTrim);
            b.Box(7, 59, 86, 34, 3, 1, signal, true);
            b.Box(6, 63, 87, 36, 2, 1, Steel);
            for (int x = 9; x <= 37; x += 7)
                b.Box(x, 61, 110, 4, 3, 1, Safety);
            b.Box(19, 45, 94, 10, 14, 10, VoxelPalette.Joints);
            b.Box(15, 42, 90, 18, 4, 18, VoxelPalette.Metal);
            foreach (int z in new[] { 15, 51 })
            {
                b.Box(15, 25, z, 18, 4, 20, VoxelPalette.Joints);
                b.Box(17, 29, z + 3, 14, 6, 14, VoxelPalette.WallTrim);
                b.Box(21, 35, z + 5, 6, 3, 10, VoxelPalette.Metal);
                b.Box(15, 29, z + 5, 2, 3, 7, signal, true);
            }
            b.Box(0, 12, 36, 5, 14, 14, VoxelPalette.Terminal);
            b.Box(0, 20, 39, 1, 3, 4, signal, true);
            b.Box(0, 14, 45, 1, 2, 3, VoxelPalette.EnemyCore, true);
            return b.Build("Cinta de ensamblaje con prensa", new Vector3(1.5f, 0, 4));
        }

        public static Mesh Crate()
        {
            var b = new VoxelMeshBuilder(24, 24, 24);
            b.Box(1, 1, 1, 22, 22, 22, VoxelPalette.Wall);
            foreach (int y in new[] { 0, 21 })
            {
                b.Box(0, y, 0, 24, 3, 24, VoxelPalette.WallTrim);
                b.Box(2, y + 1, 2, 20, 1, 20, VoxelPalette.Wall);
            }
            foreach (int x in new[] { 0, 21 })
            foreach (int z in new[] { 0, 21 }) b.Box(x, 0, z, 3, 24, 3, VoxelPalette.WallTrim);
            foreach (int z in new[] { 0, 23 })
            {
                b.Box(4, 4, z, 16, 16, 1, Recess);
                b.Box(6, 6, z, 12, 12, 1, Steel);
                b.Box(6, 17, z, 12, 1, 1, Rail);
                b.Box(6, 6, z, 12, 1, 1, VoxelPalette.WallTrim);
                for (int x = 7; x < 17; x += 3) b.Box(x, 4, z, 2, 2, 1, Safety);
                foreach (int x in new[] { 4, 19 })
                foreach (int y in new[] { 5, 18 }) b.Box(x, y, z, 1, 1, 1, Rail);
            }
            b.Box(8, 9, 23, 8, 4, 1, Recess);
            b.Box(10, 12, 23, 4, 1, 1, Rail);
            b.Box(5, 23, 5, 14, 1, 14, Recess);
            b.Box(6, 23, 6, 12, 1, 12, Steel);
            b.Box(6, 23, 17, 12, 1, 1, Rail);
            return b.Build("Contenedor industrial reforzado", new Vector3(.75f, 0, .75f));
        }

        public static Mesh Column(Color32 signal)
        {
            var b = new VoxelMeshBuilder(24, 96, 24);
            b.Box(0, 0, 0, 24, 5, 24, VoxelPalette.WallTrim);
            b.Box(2, 5, 2, 20, 86, 20, VoxelPalette.Wall);
            foreach (int z in new[] { 1, 22 })
            {
                foreach (int x in new[] { 2, 19 }) b.Box(x, 5, z, 3, 86, 1, Rail);
                b.Box(7, 17, z, 10, 55, 1, Recess);
                for (int y = 22; y < 68; y += 5) b.Box(8, y, z, 8, 2, 1, Steel);
                b.Box(8, 74, z, 8, 3, 1, signal, true);
                for (int x = 5; x < 20; x += 4) b.Box(x, 9, z, 2, 3, 1, Safety);
            }
            b.Box(0, 91, 0, 24, 5, 24, VoxelPalette.WallTrim);
            return b.Build("Pilar de nave industrial", new Vector3(.75f, 0, .75f));
        }

        public static Mesh Cabinet(Color32 signal)
        {
            var b = new VoxelMeshBuilder(32, 40, 18);
            b.Box(0, 0, 0, 32, 3, 18, VoxelPalette.Joints);
            b.Box(1, 3, 1, 30, 34, 16, VoxelPalette.Wall);
            b.Box(0, 37, 0, 32, 3, 18, VoxelPalette.WallTrim);
            for (int x = 3; x < 30; x += 7)
            {
                b.Box(x, 7, 17, 5, 26, 1, VoxelPalette.Joints);
                b.Box(x + 1, 12, 17, 1, 17, 1, Rail);
                b.Box(x + 3, 29, 17, 1, 3, 1, signal, true);
                for (int y = 10; y < 23; y += 3) b.Box(x + 2, y, 17, 3, 1, 1, Steel);
            }
            b.Box(3, 35, 17, 26, 1, 1, Rail);
            for (int z = 3; z < 15; z++)
            {
                b.Box(0, 8, z, 1, 3, 1, z % 3 == 0 ? Safety : Recess);
                b.Box(31, 8, z, 1, 3, 1, z % 3 == 0 ? Safety : Recess);
            }
            b.Box(4, 4, 17, 4, 2, 1, VoxelPalette.EnemyCore, true);
            return b.Build("Armario de alimentación", new Vector3(1, 0, .5625f));
        }

        public static Mesh WallDetails(Color32 signal)
        {
            var b = new VoxelMeshBuilder(64, 48, 5);
            b.Box(0, 0, 0, 64, 48, 1, VoxelPalette.Wall);
            foreach (int x in new[] { 0, 60 }) b.Box(x, 0, 0, 4, 48, 3, VoxelPalette.WallTrim);
            b.Box(0, 45, 0, 64, 3, 3, VoxelPalette.WallTrim);
            b.Box(3, 46, 3, 58, 1, 1, Rail);
            b.Box(17, 23, 1, 30, 16, 3, VoxelPalette.WallTrim);
            b.Box(19, 25, 3, 26, 12, 1, VoxelPalette.Joints);
            for (int y = 25; y < 37; y += 3) b.Box(20, y, 4, 24, 1, 1, VoxelPalette.Wall);
            b.Box(7, 3, 1, 3, 32, 3, VoxelPalette.Joints);
            b.Box(7, 3, 1, 47, 3, 3, VoxelPalette.Joints);
            b.Box(48, 2, 3, 8, 10, 2, VoxelPalette.Terminal);
            b.Box(50, 7, 4, 2, 2, 1, signal, true);
            b.Box(22, 41, 2, 20, 2, 1, Recess);
            b.Box(25, 41, 3, 14, 1, 1, signal, true);
            return b.Build("Panel de pared con ventilación y cableado", new Vector3(2, 0, 0));
        }

        public static Mesh Beam(Color32 signal)
        {
            var b = new VoxelMeshBuilder(128, 8, 8);
            b.Box(0, 0, 0, 128, 2, 8, VoxelPalette.WallTrim);
            b.Box(0, 6, 0, 128, 2, 8, VoxelPalette.WallTrim);
            b.Box(0, 2, 3, 128, 4, 2, VoxelPalette.Joints);
            b.Box(8, 0, 2, 20, 1, 4, signal, true);
            for (int x = 9; x + 17 <= 128; x += 28)
            {
                b.Box(x, 6, 0, 17, 1, 1, Rail);
                b.Box(x, 2, 5, 3, 4, 2, Steel);
            }
            return b.Build("Viga de servicio y luminaria", new Vector3(4, 0, .25f));
        }
    }
}
