using UnityEngine;
using static RobotSurvivor.Prototype.VoxelPalette;

namespace RobotSurvivor.Prototype
{
    // These meshes share the stock robot's joint origins, so every plate moves with its joint.
    internal static class AeroXVoxelModels
    {
        public static readonly Color32 Amber = new Color32(255, 176, 41, 255);
        private static readonly Color32 Edge = new Color32(255, 204, 91, 255);
        private static readonly Color32 Bronze = new Color32(180, 90, 25, 255);
        private static readonly Color32 White = new Color32(244, 241, 230, 255);
        private static readonly Color32 Ceramic = new Color32(205, 211, 220, 255);
        internal static readonly Vector3 AnkleOffset = Vector3.down * (6 * VoxelMeshBuilder.Unit);

        public static Mesh Waist()
        {
            var m = new VoxelMeshBuilder(17, 7, 13);
            m.Box(1, 1, 2, 15, 5, 9, Joints);
            m.Box(0, 3, 3, 17, 2, 7, Bronze);
            m.Box(2, 4, 2, 13, 2, 9, Amber);
            m.Box(4, 0, 8, 9, 4, 4, Amber);
            m.Box(6, 1, 12, 5, 2, 1, Edge);
            return Build(m, "Cintura", 8.5f, 3, 6);
        }

        public static Mesh Torso()
        {
            var m = new VoxelMeshBuilder(48, 28, 33);
            m.Box(18, 0, 16, 12, 12, 10, Joints);
            m.Box(17, 2, 15, 14, 9, 11, Bronze);
            m.Box(16, 5, 16, 16, 8, 11, Amber);
            m.Box(17, 6, 27, 14, 6, 2, Amber);
            m.Box(19, 7, 29, 10, 2, 1, Edge);
            m.Box(17, 10, 27, 14, 2, 2, Ceramic);
            m.Box(18, 12, 23, 12, 2, 5, White);
            m.Box(20, 14, 18, 8, 1, 7, Joints);
            m.Box(18, 6, 12, 12, 9, 6, Joints);
            m.Box(20, 7, 11, 8, 8, 2, Bronze);
            m.Box(21, 9, 10, 6, 3, 1, Visor, true);
            m.Box(20, 13, 11, 8, 2, 2, Amber);

            // Swept wings mounted to the back, rising and narrowing at the tips.
            for (int side = 0; side < 2; side++)
            {
                for (int step = 0; step < 7; step++)
                {
                    int x = side == 0 ? 14 - step * 2 : 32 + step * 2;
                    int y = 12 + step;
                    int leading = 18 - step;
                    int trailing = 5 - step / 2;
                    int length = leading - trailing;
                    m.Box(x, y - 1, trailing, 2, 2, length, Ceramic);
                    m.Box(x, y + 1, trailing + 1, 2, 1, length - 2, White);
                    m.Box(x, y + 1, leading - 3, 2, 2, 3, Amber);
                    m.Box(x, y + 3, leading - 2, 2, 1, 2, Edge);
                    m.Box(x, y, trailing, 2, 1, 2, Bronze);
                }
                int rootX = side == 0 ? 14 : 30;
                m.Box(rootX, 11, 12, 4, 5, 5, Amber);
            }
            return Build(m, "Torso y aletas traseras", 24, 0, 20);
        }

        public static Mesh Helmet()
        {
            var m = new VoxelMeshBuilder(19, 22, 18);
            m.Box(4, 0, 4, 11, 9, 10, Bronze);
            m.Box(3, 2, 3, 13, 6, 10, Amber);
            m.Box(2, 7, 3, 15, 2, 11, Amber);
            m.Box(3, 9, 4, 13, 1, 10, Edge);
            m.Box(4, 10, 4, 11, 1, 9, Amber);

            // Staggered visor bars wrap into the side vents.
            m.Box(2, 3, 12, 15, 4, 3, Joints);
            m.Box(3, 4, 15, 13, 2, 1, Visor, true);
            m.Box(5, 3, 15, 9, 1, 1, Visor, true);
            m.Box(7, 2, 14, 5, 1, 1, Visor, true);
            m.Box(2, 5, 13, 1, 2, 2, Visor, true);
            m.Box(16, 5, 13, 1, 2, 2, Visor, true);
            m.Box(2, 2, 6, 2, 4, 5, White);
            m.Box(15, 2, 6, 2, 4, 5, White);

            for (int side = 0; side < 2; side++)
            for (int i = 0; i < 5; i++)
            {
                int x = side == 0 ? 3 - i / 2 : 14 + i / 2;
                m.Box(x, 8 + i * 2, 6 - i, 2, 3, 4, Amber);
                m.Box(x, 10 + i * 2, 7 - i, 2, 1, 3, Edge);
                if (i < 3) m.Box(x, 8 + i * 2, 6 - i, 2, 2, 1, Ceramic);
            }
            return Build(m, "Casco, visor y aletas", 9.5f, 0, 8);
        }

        public static Mesh Shoulder()
        {
            var m = new VoxelMeshBuilder(9, 9, 11);
            m.Box(1, 1, 2, 7, 6, 7, Joints);
            m.Box(1, 2, 1, 7, 4, 9, Ceramic);
            m.Box(0, 3, 2, 9, 3, 7, White);
            m.Box(2, 5, 0, 5, 2, 11, White);
            m.Box(1, 6, 2, 7, 2, 7, Amber);
            m.Box(2, 8, 3, 5, 1, 5, Edge);
            return Build(m, "Hombrera", 4.5f, 7, 5.5f);
        }

        public static Mesh UpperArm()
        {
            var m = new VoxelMeshBuilder(7, 9, 7);
            m.Box(2, 0, 1, 3, 9, 5, Joints);
            m.Box(1, 1, 2, 5, 6, 3, Amber);
            m.Box(2, 3, 5, 3, 4, 1, Bronze);
            return Build(m, "Brazo", 3.5f, 8, 3.5f);
        }

        public static Mesh Forearm()
        {
            var m = new VoxelMeshBuilder(7, 8, 8);
            m.Box(2, 0, 2, 3, 8, 4, Joints);
            m.Box(1, 1, 1, 5, 6, 6, Bronze);
            m.Box(0, 3, 2, 7, 3, 4, Amber);
            m.Box(1, 2, 6, 5, 4, 1, Amber);
            m.Box(2, 3, 7, 3, 3, 1, Edge);
            m.Box(1, 0, 1, 5, 1, 6, White);
            return Build(m, "Antebrazo", 3.5f, 8, 4);
        }

        public static Mesh Thigh()
        {
            var m = new VoxelMeshBuilder(8, 8, 10);
            m.Box(1, 0, 2, 6, 8, 6, Joints);
            m.Box(1, 1, 6, 6, 6, 3, Ceramic);
            m.Box(2, 2, 9, 4, 5, 1, White);
            m.Box(0, 2, 5, 1, 4, 3, White);
            m.Box(7, 2, 5, 1, 4, 3, White);
            m.Box(2, 0, 8, 4, 2, 1, Amber);
            return Build(m, "Muslo", 4, 8, 4.5f);
        }

        public static Mesh Shin()
        {
            var m = new VoxelMeshBuilder(8, 10, 14);
            m.Box(2, 1, 3, 4, 8, 5, Joints);
            m.Box(1, 4, 5, 6, 5, 5, Bronze);
            m.Box(2, 5, 10, 4, 4, 2, Amber);
            m.Box(3, 7, 12, 2, 2, 1, Edge);
            m.Box(2, 3, 7, 4, 2, 2, White);
            return Build(m, "Espinilla", 4, 7, 5);
        }

        public static Mesh Boot()
        {
            var m = new VoxelMeshBuilder(8, 5, 14);
            m.Box(1, 0, 2, 6, 2, 11, Joints);
            m.Box(1, 2, 6, 6, 2, 6, Amber);
            m.Box(2, 2, 12, 4, 1, 1, Edge);
            m.Box(2, 2, 3, 4, 1, 3, Joints);
            m.Box(2, 0, 1, 4, 1, 1, Visor, true);
            return Build(m, "Patín", 4, 1, 5);
        }

        private static Mesh Build(VoxelMeshBuilder builder, string part, float x, float y, float z) =>
            builder.Build("Aero-X · " + part, new Vector3(x, y, z) * VoxelMeshBuilder.Unit);
    }
}
