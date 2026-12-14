using UnityEngine;

namespace RobotSurvivor.Prototype
{
    public static class FinalArenaVoxelModels
    {
        public static Mesh Pillar()
        {
            var m = new VoxelMeshBuilder(32, 128, 32);
            m.Box(0, 0, 0, 32, 5, 32, VoxelPalette.Joints);
            m.Box(2, 5, 2, 28, 4, 28, VoxelPalette.WallTrim);
            m.Box(5, 9, 5, 22, 108, 22, VoxelPalette.Wall);
            m.Box(7, 117, 7, 18, 4, 18, VoxelPalette.Enemy);
            m.Box(3, 121, 3, 26, 5, 26, VoxelPalette.Joints);
            m.Box(6, 126, 6, 20, 2, 20, VoxelPalette.PortalVortex, true);
            for (int side = 0; side < 2; side++)
            {
                int outer = side == 0 ? 4 : 26;
                m.Box(outer, 14, 13, 2, 98, 6, VoxelPalette.PortalVortex, true);
                m.Box(13, 14, outer, 6, 98, 2, VoxelPalette.PortalVortex, true);
                foreach (int rail in new[] { 7, 23 })
                {
                    m.Box(outer, 17, rail, 2, 94, 2, VoxelPalette.Metal);
                    m.Box(rail, 17, outer, 2, 94, 2, VoxelPalette.Metal);
                }
            }
            for (int y = 12; y < 115; y += 17)
            {
                m.Box(4, y, 4, 24, 2, 24, VoxelPalette.Joints);
                m.Box(6, y + 2, 6, 20, 1, 20, VoxelPalette.WallTrim);
            }
            for (int x = 4; x < 28; x += 4)
            {
                m.Box(x, 6, 2, 2, 2, 1, VoxelPalette.Nut);
                m.Box(x, 6, 29, 2, 2, 1, VoxelPalette.Nut);
            }
            return m.Build("Pilar de escudo · 12 metros", new Vector3(16, 0, 16) * VoxelMeshBuilder.Unit);
        }

        public static Mesh Rubble()
        {
            var m = new VoxelMeshBuilder(64, 32, 48);
            m.Box(1, 0, 2, 62, 3, 44, VoxelPalette.Joints);
            m.Box(3, 3, 6, 26, 9, 31, VoxelPalette.Wall);
            m.Box(29, 3, 12, 29, 6, 24, VoxelPalette.WallTrim);
            m.Box(8, 12, 9, 17, 8, 23, VoxelPalette.Wall);
            m.Box(11, 20, 11, 10, 7, 18, VoxelPalette.Joints);
            m.Box(30, 9, 16, 23, 4, 15, VoxelPalette.Wall);
            m.Box(37, 13, 18, 12, 6, 11, VoxelPalette.WallTrim);
            m.Box(6, 27, 15, 18, 3, 4, VoxelPalette.WallTrim);
            m.Box(45, 3, 4, 4, 22, 3, VoxelPalette.Joints);
            m.Box(54, 3, 7, 3, 16, 3, VoxelPalette.Joints);
            m.Box(4, 3, 38, 15, 5, 7, VoxelPalette.WallTrim);
            m.Box(38, 3, 38, 22, 4, 7, VoxelPalette.Wall);
            m.Box(4, 12, 7, 20, 1, 1, VoxelPalette.Metal);
            m.Box(4, 5, 5, 19, 5, 1, VoxelPalette.Enemy);
            for (int x = 5; x < 23; x += 4)
            {
                m.Box(x, 7, 5, 2, 2, 1, VoxelPalette.Nut);
                m.Box(x, 12, 36, 2, 1, 1, VoxelPalette.WallTrim);
            }
            m.Box(32, 12, 16, 18, 1, 1, VoxelPalette.Metal);
            m.Box(45, 10, 14, 5, 3, 3, VoxelPalette.Joints);
            m.Box(45, 11, 14, 4, 1, 1, VoxelPalette.Nut, true);
            m.Box(10, 16, 32, 13, 3, 1, VoxelPalette.Joints);
            for (int x = 11; x < 22; x += 3) m.Box(x, 17, 32, 1, 1, 1, VoxelPalette.Metal);
            m.Box(7, 29, 15, 16, 1, 1, VoxelPalette.Metal);
            return m.Build("Escombros industriales", new Vector3(32, 0, 24) * VoxelMeshBuilder.Unit);
        }

        public static Mesh Shield()
        {
            var m = new VoxelMeshBuilder(56, 40, 56);
            for (int y = 6; y <= 38; y += 16)
            for (int i = 0; i < 72; i++)
            {
                float a = i * Mathf.PI * 2 / 72;
                int x = 28 + Mathf.RoundToInt(Mathf.Cos(a) * 25);
                int z = 28 + Mathf.RoundToInt(Mathf.Sin(a) * 25);
                m.Box(x, y, z, 1, 1, 1, VoxelPalette.PortalVortex, true);
            }
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4;
                int x = 28 + Mathf.RoundToInt(Mathf.Cos(a) * 25);
                int z = 28 + Mathf.RoundToInt(Mathf.Sin(a) * 25);
                for (int y = 8; y < 38; y += 4) m.Box(x, y, z, 1, 2, 1, VoxelPalette.Coil, true);
            }
            return m.Build("Escudo enlazado del guardián", new Vector3(28, 0, 28) * VoxelMeshBuilder.Unit);
        }
    }
}
