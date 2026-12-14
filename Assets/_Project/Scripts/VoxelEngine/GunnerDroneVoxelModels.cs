using UnityEngine;

namespace RobotSurvivor.Prototype
{
    /// <summary>Voxel artillery drone with a forward-facing optical emitter, ducted fans and ion exhaust.</summary>
    public static class GunnerDroneVoxelModels
    {
        public static Mesh Body()
        {
            var m = new VoxelMeshBuilder(18, 30, 19);
            m.Box(1, 1, 2, 16, 14, 14, VoxelPalette.Joints);
            m.Box(2, 0, 3, 14, 1, 12, VoxelPalette.Enemy);
            m.Box(0, 3, 3, 18, 10, 12, VoxelPalette.Joints);
            m.Box(1, 13, 2, 16, 1, 14, VoxelPalette.Wall);
            m.Box(2, 15, 3, 14, 1, 12, VoxelPalette.Wall);
            m.Box(3, 16, 4, 12, 1, 10, VoxelPalette.Joints);
            // Layered armor seams and side ventilation.
            for (int side = 0; side < 2; side++)
            {
                int x = side == 0 ? 0 : 17;
                for (int y = 5; y <= 11; y += 3) m.Box(x, y, 5, 1, 1, 9, VoxelPalette.Enemy);
                m.Box(side == 0 ? 0 : 16, 7, 7, 2, 3, 4, VoxelPalette.Wall);
                int antennaX = side == 0 ? 3 : 13;
                for (int step = 0; step < 3; step++)
                    m.Box(antennaX, 16 + step * 4, 3 + step, 2, 6, 2, VoxelPalette.Joints);
            }
            m.Box(4, 3, 1, 10, 9, 1, VoxelPalette.Enemy);
            for (int y = -6; y <= 6; y++)
            for (int x = -6; x <= 6; x++)
            {
                int radius = x * x + y * y;
                if (radius > 37) continue;
                bool core = radius <= 12;
                m.Box(9 + x, 8 + y, 16, 1, 1, core ? 3 : 2,
                    core ? VoxelPalette.EnemyCore : radius < 25 ? VoxelPalette.Enemy : VoxelPalette.Wall, core);
            }
            m.Box(9, 8, 18, 1, 1, 1, VoxelPalette.Panels, true);
            m.Box(5, 0, 5, 8, 2, 8, VoxelPalette.Enemy);
            return m.Build("Artillero · dron óptico con antenas", new Vector3(9, 8, 9) * VoxelMeshBuilder.Unit);
        }

        public static Mesh FanHousing()
        {
            var m = new VoxelMeshBuilder(12, 6, 12);
            for (int z = 0; z < 12; z++)
            for (int x = 0; x < 12; x++)
            {
                float dx = x - 5.5f, dz = z - 5.5f;
                float radius = dx * dx + dz * dz;
                if (radius < 15 || radius > 36) continue;
                m.Box(x, 0, z, 1, 5, 1, VoxelPalette.Joints);
                m.Box(x, 5, z, 1, 1, 1, VoxelPalette.Wall);
            }
            m.Box(4, 1, 4, 4, 2, 4, VoxelPalette.Enemy);
            return m.Build("Artillero · carenado del ventilador", new Vector3(6, 3, 6) * VoxelMeshBuilder.Unit);
        }

        public static Mesh Propeller()
        {
            var m = new VoxelMeshBuilder(10, 3, 10);
            m.Box(0, 1, 4, 10, 1, 2, VoxelPalette.Wall);
            m.Box(4, 1, 0, 2, 1, 10, VoxelPalette.Wall);
            m.Box(4, 0, 4, 2, 3, 2, VoxelPalette.Joints);
            return m.Build("Artillero · hélice de cuatro palas", new Vector3(5, 1, 5) * VoxelMeshBuilder.Unit);
        }

        public static Mesh Exhaust()
        {
            var m = new VoxelMeshBuilder(8, 9, 8);
            m.Box(2, 5, 2, 4, 4, 4, VoxelPalette.Coil, true);
            m.Box(3, 3, 3, 2, 6, 2, VoxelPalette.Metal, true);
            m.Box(3, 1, 3, 1, 2, 1, VoxelPalette.Visor, true);
            m.Box(1, 3, 5, 1, 2, 1, VoxelPalette.Visor, true);
            m.Box(6, 2, 3, 1, 1, 1, VoxelPalette.Coil, true);
            m.Box(4, 0, 5, 1, 1, 1, VoxelPalette.Coil, true);
            return m.Build("Artillero · escape iónico voxel", new Vector3(4, 9, 4) * VoxelMeshBuilder.Unit);
        }
    }
}
