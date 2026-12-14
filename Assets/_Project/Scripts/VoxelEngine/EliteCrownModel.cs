using UnityEngine;

namespace RobotSurvivor.Prototype
{
    internal static class EliteCrownModel
    {
        internal static Mesh Build()
        {
            var builder = new VoxelMeshBuilder(18, 9, 18);
            for (int z = 0; z < 18; z++)
            for (int x = 0; x < 18; x++)
            {
                float dx = x - 8.5f, dz = z - 8.5f;
                float radiusSquared = dx * dx + dz * dz;
                if (radiusSquared < 25 || radiusSquared > 78) continue;
                float angle = Mathf.Atan2(dz, dx) * (4 / Mathf.PI);
                float crownPoint = 1 - Mathf.Abs(angle - Mathf.Round(angle)) * 2;
                int height = radiusSquared > 61 ? 2 : 3 + Mathf.RoundToInt(5 * crownPoint * crownPoint);
                builder.Box(x, 0, z, 1, 1, 1, VoxelPalette.Robot);
                builder.Box(x, 1, z, 1, height - 1, 1, VoxelPalette.Legendary);
                if (height > 2 && radiusSquared >= 40)
                    builder.Box(x, height - 1, z, 1, 1, 1, VoxelPalette.Nut, height >= 6);
            }
            builder.Box(8, 1, 16, 2, 2, 1, VoxelPalette.Elite, true);
            builder.Box(8, 1, 1, 2, 2, 1, VoxelPalette.Elite, true);
            builder.Box(1, 1, 8, 1, 2, 2, VoxelPalette.Elite, true);
            builder.Box(16, 1, 8, 1, 2, 2, VoxelPalette.Elite, true);
            var mesh = builder.Build("Corona dorada de élite", new Vector3(9, 0, 9) * VoxelMeshBuilder.Unit);
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
