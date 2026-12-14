using UnityEngine;
using static RobotSurvivor.Prototype.VoxelPalette;

namespace RobotSurvivor.Prototype
{
    internal static class BioCoreVoxelModels
    {
        public static readonly Color32 ReactorGreen = new Color32(146, 255, 52, 255);
        private static readonly Color32 InnerGlow = new Color32(204, 255, 103, 255);
        private static readonly Color32 GreenPlate = new Color32(81, 151, 25, 255);
        private static readonly Color32 Steel = new Color32(53, 61, 67, 255);
        private static readonly Color32 Graphite = new Color32(32, 38, 44, 255);
        private static readonly Color32 Rim = new Color32(91, 106, 112, 255);

        public static Mesh Torso()
        {
            var b = new VoxelMeshBuilder(24, 17, 26);
            b.Box(2, 0, 5, 20, 15, 15, Graphite);
            b.Box(1, 4, 6, 22, 10, 14, Steel);
            b.Box(3, 14, 7, 18, 2, 12, Steel);
            b.Box(5, 16, 8, 14, 1, 9, Rim);
            b.Box(5, 1, 19, 14, 14, 3, Graphite);
            b.Box(5, 4, 21, 14, 8, 2, Rim);
            b.Box(8, 2, 21, 8, 12, 2, Rim);
            b.Box(7, 4, 23, 10, 8, 1, GreenPlate);
            b.Box(8, 5, 24, 8, 6, 1, ReactorGreen, true);
            b.Box(10, 4, 24, 4, 8, 1, ReactorGreen, true);
            b.Box(10, 6, 25, 4, 4, 1, InnerGlow, true);
            for (int side = 0; side < 2; side++)
            {
                int x = side == 0 ? 2 : 20;
                b.Box(x, 2, 9, 2, 2, 12, GreenPlate);
                b.Box(x, 2, 20, 2, 10, 2, GreenPlate);
                b.Box(x, 4, 22, 2, 6, 1, ReactorGreen, true);
                b.Box(x, 3, 20, 2, 1, 3, Rim);
                b.Box(x, 10, 20, 2, 1, 3, Rim);
                b.Box(x + 1, 5, 2, 3, 9, 4, Steel);
                b.Box(x + 1, 7, 1, 2, 5, 1, ReactorGreen, true);
            }
            b.Box(7, 5, 2, 10, 8, 4, Graphite);
            b.Box(9, 6, 1, 6, 2, 1, GreenPlate);
            b.Box(9, 10, 1, 6, 1, 1, ReactorGreen, true);
            return Build(b, "Reactor y conductos", 12, 0, 12);
        }

        public static Mesh Helmet()
        {
            var b = new VoxelMeshBuilder(16, 12, 16);
            b.Box(2, 0, 2, 12, 9, 11, Graphite);
            b.Box(1, 3, 3, 14, 6, 9, Steel);
            b.Box(3, 9, 3, 10, 2, 10, Steel);
            b.Box(4, 11, 4, 8, 1, 8, Rim);
            b.Box(2, 3, 12, 12, 6, 2, Graphite);
            b.Box(3, 6, 14, 3, 2, 1, ReactorGreen, true);
            b.Box(10, 6, 14, 3, 2, 1, ReactorGreen, true);
            b.Box(6, 2, 13, 4, 3, 2, GreenPlate);
            b.Box(7, 3, 15, 2, 1, 1, InnerGlow, true);
            for (int x = 1; x <= 14; x += 13)
            {
                b.Box(x, 4, 7, 1, 4, 4, GreenPlate);
                b.Box(x, 6, 8, 1, 1, 2, ReactorGreen, true);
            }
            return Build(b, "Máscara del reactor", 8, 0, 8);
        }

        public static Mesh Waist()
        {
            var b = new VoxelMeshBuilder(18, 7, 14);
            b.Box(1, 1, 1, 16, 5, 12, Graphite);
            b.Box(0, 4, 2, 18, 2, 10, Steel);
            b.Box(4, 0, 8, 10, 4, 5, Steel);
            b.Box(7, 2, 13, 4, 1, 1, GreenPlate);
            return Build(b, "Cintura reforzada", 9, 3, 7);
        }

        public static Mesh Shoulder()
        {
            var b = new VoxelMeshBuilder(12, 10, 13);
            b.Box(0, 1, 1, 12, 7, 11, Graphite);
            b.Box(1, 4, 1, 10, 4, 11, GreenPlate);
            b.Box(2, 8, 2, 8, 1, 9, GreenPlate);
            b.Box(3, 9, 3, 6, 1, 7, ReactorGreen);
            b.Box(3, 4, 12, 6, 3, 1, Steel);
            b.Box(5, 5, 12, 2, 1, 1, ReactorGreen, true);
            return Build(b, "Hombrera pesada", 6, 7, 6.5f);
        }

        public static Mesh UpperArm()
        {
            var b = new VoxelMeshBuilder(8, 9, 8);
            b.Box(1, 0, 1, 6, 9, 6, Graphite);
            b.Box(0, 2, 2, 8, 5, 4, Steel);
            return Build(b, "Brazo tubular", 4, 8, 4);
        }

        public static Mesh Forearm()
        {
            var b = new VoxelMeshBuilder(9, 9, 9);
            b.Box(1, 1, 1, 7, 8, 7, Graphite);
            b.Box(0, 2, 2, 9, 5, 5, Steel);
            b.Box(0, 1, 1, 9, 2, 7, GreenPlate);
            b.Box(2, 2, 8, 5, 1, 1, ReactorGreen, true);
            return Build(b, "Guante aislante", 4.5f, 8, 4.5f);
        }

        public static Mesh Thigh()
        {
            var b = new VoxelMeshBuilder(8, 9, 10);
            b.Box(0, 0, 1, 8, 9, 8, Graphite);
            b.Box(1, 1, 7, 6, 6, 2, GreenPlate);
            b.Box(2, 2, 9, 4, 5, 1, GreenPlate);
            return Build(b, "Muslo blindado", 4, 8, 4.5f);
        }

        public static Mesh Shin()
        {
            var b = new VoxelMeshBuilder(9, 10, 14);
            b.Box(1, 1, 2, 7, 8, 8, Graphite);
            b.Box(0, 0, 1, 9, 2, 13, Graphite);
            b.Box(0, 5, 6, 9, 4, 4, Steel);
            b.Box(1, 6, 10, 7, 2, 1, Rim);
            b.Box(1, 2, 9, 7, 2, 4, GreenPlate);
            return Build(b, "Bota reforzada", 4.5f, 7, 5);
        }

        private static Mesh Build(VoxelMeshBuilder b, string part, float x, float y, float z) =>
            b.Build("Bio-Core · " + part, new Vector3(x, y, z) * VoxelMeshBuilder.Unit);
    }
}
