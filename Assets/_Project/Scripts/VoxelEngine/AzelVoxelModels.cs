using UnityEngine;
using static RobotSurvivor.Prototype.VoxelPalette;

namespace RobotSurvivor.Prototype
{
    internal static class AzelVoxelModels
    {
        public static readonly Color32 Cobalt = new Color32(27, 80, 209, 255);
        public static readonly Color32 Cyan = new Color32(21, 233, 255, 255);
        private static readonly Color32 Deep = new Color32(20, 43, 100, 255);
        private static readonly Color32 Edge = new Color32(70, 138, 246, 255);
        private static readonly Color32 White = new Color32(255, 255, 255, 255);
        private static readonly Color32 Ceramic = new Color32(207, 219, 235, 255);

        public static Mesh Waist()
        {
            var b = new VoxelMeshBuilder(16, 7, 12);
            b.Box(2, 1, 2, 12, 5, 8, Joints);
            b.Box(1, 3, 3, 14, 2, 7, Deep);
            b.Box(3, 4, 4, 10, 2, 7, White);
            b.Box(5, 1, 9, 6, 3, 2, Ceramic);
            b.Box(7, 2, 11, 2, 2, 1, Cobalt);
            return Build(b, "Cintura", 8, 3, 6);
        }

        public static Mesh Torso()
        {
            var b = new VoxelMeshBuilder(28, 24, 29);
            b.Box(9, 0, 13, 10, 11, 10, Joints);
            b.Box(7, 4, 12, 14, 7, 10, Deep);
            b.Box(5, 8, 11, 18, 5, 12, Cobalt);
            b.Box(7, 12, 12, 14, 2, 10, Edge);
            b.Box(9, 13, 12, 10, 2, 8, Deep);
            b.Box(7, 9, 23, 14, 3, 2, White);
            b.Box(9, 7, 23, 10, 2, 3, Ceramic);
            b.Box(11, 6, 24, 6, 2, 3, White);
            b.Box(12, 8, 26, 4, 1, 1, Cyan, true);
            b.Box(9, 5, 8, 10, 8, 4, Deep);
            b.Box(12, 7, 7, 4, 4, 1, Cyan, true);
            for (int side = 0; side < 2; side++)
            for (int i = 0; i < 7; i++)
            {
                int x = side == 0 ? 8 - i : 17 + i;
                b.Box(x, 10 + i, 7 - i, 3, 2, 4, Cobalt);
                b.Box(x, 12 + i, 7 - i, 2, 1, 3, Edge);
            }
            return Build(b, "Peto y estabilizadores", 14, 0, 17);
        }

        public static Mesh Helmet()
        {
            var b = new VoxelMeshBuilder(19, 20, 18);
            b.Box(4, 1, 3, 11, 8, 11, Deep);
            b.Box(3, 4, 3, 13, 6, 10, Cobalt);
            b.Box(4, 10, 4, 11, 1, 8, Edge);
            b.Box(2, 4, 7, 3, 4, 6, White);
            b.Box(14, 4, 7, 3, 4, 6, White);
            b.Box(4, 5, 13, 11, 3, 2, Deep);
            b.Box(3, 6, 14, 13, 1, 1, Cyan, true);
            b.Box(6, 5, 15, 7, 2, 1, Cyan, true);
            b.Box(7, 2, 13, 5, 3, 2, Ceramic);
            for (int side = 0; side < 2; side++)
            for (int i = 0; i < 5; i++)
            {
                int x = side == 0 ? 3 - i / 2 : 14 + i / 2;
                b.Box(x, 8 + i * 2, 7 - i, 2, 3, 3, White);
            }
            return Build(b, "Casco de precisión", 9.5f, 0, 8);
        }

        public static Mesh Shoulder()
        {
            var b = new VoxelMeshBuilder(9, 10, 12);
            b.Box(1, 2, 2, 7, 6, 8, Deep);
            b.Box(0, 5, 2, 9, 3, 8, Cobalt);
            b.Box(1, 8, 3, 7, 1, 6, Edge);
            b.Box(2, 3, 10, 5, 3, 2, Ceramic);
            b.Box(3, 4, 11, 3, 2, 1, White);
            return Build(b, "Hombrera angular", 4.5f, 7, 6);
        }

        public static Mesh UpperArm()
        {
            var b = new VoxelMeshBuilder(7, 9, 8);
            b.Box(2, 0, 1, 3, 9, 6, Joints);
            b.Box(1, 2, 2, 5, 5, 4, Ceramic);
            b.Box(2, 4, 6, 3, 3, 1, White);
            return Build(b, "Brazo", 3.5f, 8, 4);
        }

        public static Mesh Forearm()
        {
            var b = new VoxelMeshBuilder(8, 18, 11);
            b.Box(2, 8, 2, 4, 8, 6, Joints);
            b.Box(1, 8, 3, 6, 7, 5, Cobalt);
            b.Box(2, 9, 8, 4, 5, 1, Edge);
            // The long guides are part of the armor, with no hitbox or weapon slot.
            b.Box(3, 1, 9, 2, 14, 1, Ceramic);
            b.Box(3, 3, 10, 2, 12, 1, White);
            b.Box(3, 0, 8, 2, 3, 1, Edge);
            return Build(b, "Guías del antebrazo", 4, 16, 5);
        }

        public static Mesh Thigh()
        {
            var b = new VoxelMeshBuilder(8, 8, 10);
            b.Box(1, 0, 2, 6, 8, 6, Joints);
            b.Box(0, 2, 4, 8, 4, 4, Ceramic);
            b.Box(1, 1, 7, 6, 6, 2, White);
            b.Box(2, 2, 9, 4, 3, 1, White);
            b.Box(2, 0, 6, 4, 1, 3, Deep);
            return Build(b, "Muslo cerámico", 4, 8, 5);
        }

        public static Mesh Shin()
        {
            var b = new VoxelMeshBuilder(8, 10, 14);
            b.Box(2, 1, 4, 4, 8, 6, Deep);
            b.Box(1, 4, 6, 6, 4, 5, Cobalt);
            b.Box(2, 6, 10, 4, 3, 1, Edge);
            b.Box(2, 2, 9, 4, 2, 2, White);
            b.Box(1, 0, 2, 6, 2, 10, Deep);
            b.Box(1, 1, 10, 6, 2, 3, Cobalt);
            b.Box(2, 3, 11, 4, 1, 1, Ceramic);
            return Build(b, "Bota y espinilla", 4, 7, 5);
        }

        private static Mesh Build(VoxelMeshBuilder b, string part, float x, float y, float z) =>
            b.Build("Azel · " + part, new Vector3(x, y, z) * VoxelMeshBuilder.Unit);
    }
}
