using UnityEngine;

namespace RobotSurvivor.Prototype
{
    /// <summary>Colossal tracked guardian, authored in the same 1/16-unit voxel grid as the robots.</summary>
    public static class BossVoxelModels
    {
        private static Color32 Armor => VoxelPalette.Joints;
        private static Color32 Recess => VoxelPalette.Enemy;
        private static Color32 Edge => VoxelPalette.Wall;
        private static Color32 Trim => VoxelPalette.WallTrim;
        private static Color32 Glow => VoxelPalette.EnemyCore;

        public static Mesh Hull()
        {
            var m = new VoxelMeshBuilder(34, 21, 36);
            m.Box(7, 5, 3, 20, 8, 30, Recess);
            m.Box(5, 9, 2, 24, 3, 32, Armor);
            m.Box(6, 12, 5, 22, 7, 26, Armor);
            m.Box(5, 12, 6, 24, 1, 24, Edge);
            m.Box(6, 18, 5, 22, 2, 26, Edge);
            m.Box(7, 20, 6, 20, 1, 24, Armor);
            // Stepped glacis, rear engine deck and raised track guards.
            for (int step = 0; step < 4; step++)
                m.Box(8, 7 + step, 34 - step, 18, 1, 2, step % 2 == 0 ? Edge : Armor);
            for (int side = 0; side < 2; side++)
            {
                int x = side == 0 ? 0 : 26;
                m.Box(x, 11, 3, 8, 2, 29, Recess);
                m.Box(x + 1, 13, 5, 6, 1, 25, Edge);
                m.Box(x + 1, 14, 7, 6, 1, 21, Armor);
                int ventX = side == 0 ? 5 : 28;
                m.Box(ventX, 14, 10, 1, 4, 16, Recess);
                for (int z = 11; z < 26; z += 2) m.Box(ventX, 14, z, 1, 3, 1, Glow, true);
                m.Box(side == 0 ? 8 : 23, 14, 31, 3, 2, 1, Recess);
                m.Box(side == 0 ? 8 : 23, 15, 32, 3, 1, 1, Glow, true);
            }
            for (int x = 10; x <= 22; x += 3) m.Box(x, 13, 4, 1, 4, 1, Recess);
            // Pixelated circular reactor and its armored bezel face forward (+Z).
            for (int y = -5; y <= 5; y++)
            for (int x = -5; x <= 5; x++)
            {
                int r = x * x + y * y;
                if (r > 26) continue;
                m.Box(17 + x, 15 + y, 31, 1, 1, r <= 10 ? 2 : 1,
                    r <= 10 ? Glow : r <= 18 ? Recess : Edge, r <= 10);
            }
            for (int x = 8; x <= 24; x += 16)
            {
                m.Box(x, 12, 32, 2, 2, 1, Recess);
                m.Box(x, 12, 33, 1, 1, 1, Trim);
            }
            return m.Build("Jefe · casco blindado y reactor rojo", new Vector3(17, 0, 18) * VoxelMeshBuilder.Unit);
        }

        public static Mesh Turret()
        {
            var m = new VoxelMeshBuilder(26, 13, 27);
            m.Box(5, 0, 5, 16, 2, 17, Recess);
            m.Box(3, 2, 3, 20, 7, 21, Armor);
            m.Box(2, 3, 5, 22, 5, 17, Armor);
            m.Box(4, 2, 2, 18, 6, 23, Armor);
            m.Box(3, 8, 3, 20, 1, 21, Edge);
            m.Box(4, 9, 4, 18, 1, 19, Armor);
            m.Box(5, 10, 5, 16, 1, 17, Edge);
            m.Box(7, 11, 7, 12, 1, 13, Armor);
            for (int side = 0; side < 2; side++)
            {
                int x = side == 0 ? 5 : 17;
                m.Box(x, 10, 14, 4, 3, 7, Recess);
                m.Box(x, 12, 14, 4, 1, 7, Edge);
                m.Box(x + 1, 10, 21, 2, 2, 1, Glow, true);
                m.Box(side == 0 ? 2 : 23, 4, 9, 1, 3, 8, Recess);
            }
            m.Box(7, 3, 24, 12, 4, 2, Recess);
            m.Box(8, 4, 26, 10, 2, 1, Edge);
            return m.Build("Jefe · torreta escalonada y sensores rojos", new Vector3(13, 0, 13) * VoxelMeshBuilder.Unit);
        }

        public static Mesh Cannons()
        {
            var m = new VoxelMeshBuilder(18, 6, 25);
            for (int side = 0; side < 2; side++)
            {
                int x = side == 0 ? 0 : 12;
                m.Box(x, 0, 0, 6, 6, 6, Recess);
                m.Box(x + 1, 1, 5, 4, 4, 15, Edge);
                m.Box(x + 2, 2, 6, 2, 2, 14, Trim);
                m.Box(x, 0, 19, 6, 6, 3, Armor);
                m.Box(x, 0, 22, 6, 1, 3, Recess);
                m.Box(x, 5, 22, 6, 1, 3, Edge);
                m.Box(x, 1, 22, 1, 4, 3, Armor);
                m.Box(x + 5, 1, 22, 1, 4, 3, Armor);
                m.Box(x + 2, 2, 21, 2, 2, 1, Glow, true);
            }
            return m.Build("Jefe · cañones gemelos", new Vector3(9, 3, 2) * VoxelMeshBuilder.Unit);
        }

        public static Mesh Track()
        {
            var m = new VoxelMeshBuilder(8, 13, 36);
            m.Box(1, 3, 1, 6, 7, 34, Recess);
            m.Box(1, 1, 3, 6, 11, 30, Recess);
            m.Box(0, 4, 4, 8, 5, 28, Armor);
            // The staggered ends and individual grousers create a voxel caterpillar silhouette.
            for (int z = 4; z < 33; z += 4)
            {
                m.Box(0, 0, z, 8, 2, 3, Edge);
                m.Box(0, 11, z, 8, 2, 3, Edge);
            }
            for (int end = 0; end < 2; end++)
            for (int step = 0; step < 4; step++)
            {
                int z = end == 0 ? 3 - step : 32 + step;
                int y = step < 2 ? step * 2 + 1 : 9 - (step - 2) * 2;
                m.Box(0, y, z, 8, 2, 1, Edge);
            }
            for (int z = 6; z < 32; z += 6)
            for (int side = 0; side < 2; side++)
            {
                int x = side == 0 ? 0 : 7;
                m.Box(x, 3, z, 1, 6, 4, Recess);
                m.Box(x, 4, z - 1, 1, 4, 6, Recess);
                m.Box(x, 5, z + 1, 1, 2, 2, Edge);
            }
            return m.Build("Jefe · oruga acorazada", new Vector3(4, 0, 18) * VoxelMeshBuilder.Unit);
        }
    }
}
