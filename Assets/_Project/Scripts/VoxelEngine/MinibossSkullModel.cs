using UnityEngine;

namespace RobotSurvivor.Prototype
{
    internal static class MinibossSkullModel
    {
        private static readonly string[] Face =
        {
            ".....######.....",
            "...##########...",
            "..############..",
            ".##############.",
            ".##############.",
            ".##oooo##oooo##.",
            ".#ooooo##ooooo#.",
            ".#ooooo##ooooo#.",
            ".##ooo####ooo##.",
            ".######oo######.",
            "..####oooo####..",
            "...####oo####...",
            "...##########...",
            "....#i#i#i#i....",
            "....#i#i#i#i....",
            ".....######....."
        };

        internal static Mesh Build()
        {
            const int size = 16, depth = 9;
            var builder = new VoxelMeshBuilder(size, size, depth);
            Color32 edge = new Color32(192, 7, 36, 255);
            Color32 recess = new Color32(55, 5, 18, 255);
            Color32 tooth = new Color32(255, 103, 113, 255);
            for (int row = 0; row < size; row++)
            for (int x = 0; x < size; x++)
            {
                char cell = Face[row][x];
                if (cell == '.') continue;
                int y = size - 1 - row;
                if (cell == 'o' || cell == 'i')
                {
                    builder.Box(x, y, 3, 1, 1, 3, recess);
                    continue;
                }

                bool rim = x == 0 || x == size - 1 || row == 0 || row == size - 1 ||
                    Face[row][x - 1] == '.' || Face[row][x + 1] == '.' || Face[row - 1][x] == '.' || Face[row + 1][x] == '.';
                int inset = rim ? 1 : 0;
                builder.Box(x, y, inset, 1, 1, depth - inset * 2, edge);
                Color32 face = row is 13 or 14 ? tooth : VoxelPalette.EnemyCore;
                builder.Box(x, y, inset, 1, 1, 1, face, true);
                builder.Box(x, y, depth - 1 - inset, 1, 1, 1, face, true);
            }
            var mesh = builder.Build("Calavera roja flotante", new Vector3(8, 8, 4.5f) * VoxelMeshBuilder.Unit);
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
