using UnityEngine;
using static RobotSurvivor.Prototype.VoxelPalette;

namespace RobotSurvivor.Prototype
{
    internal static class TeslaVVoxelModels
    {
        public static readonly Color32 Energy = new Color32(21, 246, 255, 255);
        private static readonly Color32 Graphite = new Color32(37, 44, 62, 255);
        private static readonly Color32 Steel = new Color32(78, 88, 110, 255);
        private static readonly Color32 Silver = new Color32(224, 231, 233, 255);
        private static readonly Color32 Amber = new Color32(244, 165, 43, 255);
        private static readonly Color32 Copper = new Color32(170, 83, 45, 255);

        public static Mesh Waist()
        {
            var m = new VoxelMeshBuilder(20, 8, 16);
            m.Box(2, 1, 2, 16, 6, 11, Graphite);
            m.Box(1, 5, 3, 18, 2, 9, Amber);
            m.Box(4, 0, 9, 11, 5, 5, Steel);
            m.Box(5, 2, 14, 10, 1, 1, Copper);
            m.Box(8, 4, 14, 4, 1, 2, Energy, true);
            return Build(m, "Cintura", 10, 4, 7);
        }

        public static Mesh Torso()
        {
            var m = new VoxelMeshBuilder(34, 23, 35);
            m.Box(9, 1, 13, 16, 13, 12, Graphite);
            m.Box(8, 6, 14, 18, 7, 12, Steel);
            m.Box(10, 12, 15, 14, 2, 9, Steel);
            m.Box(9, 6, 24, 6, 5, 4, Amber);
            m.Box(17, 5, 24, 10, 7, 4, Copper);
            m.Box(17, 7, 26, 10, 5, 3, Amber);
            m.Box(18, 7, 29, 8, 3, 1, Graphite);
            for (int x = 19; x <= 23; x += 2) m.Box(x, 7, 30, 1, 2, 1, Amber, true);
            m.Box(11, 0, 23, 5, 8, 4, Steel);
            for (int y = 1; y <= 7; y += 2) Ring(m, 13, y, 26, 4, true);
            m.Box(23, 1, 21, 2, 4, 4, Copper);
            m.Box(22, 1, 25, 2, 1, 3, Energy, true);
            m.Box(23, 2, 27, 1, 3, 1, Energy, true);

            m.Box(12, 4, 9, 12, 10, 5, Graphite);
            m.Box(13, 6, 8, 10, 4, 2, Steel);
            m.Box(16, 7, 7, 6, 2, 2, Energy, true);
            m.Box(19, 14, 9, 10, 4, 5, Copper);
            for (int x = 22; x <= 31; x += 3) Ring(m, x, 16, 11, 4, false, true);
            return Build(m, "Reactor asimétrico", 17, 0, 19);
        }

        public static Mesh Helmet()
        {
            var m = new VoxelMeshBuilder(19, 13, 17);
            m.Box(3, 1, 2, 13, 9, 11, Graphite);
            m.Box(2, 4, 4, 2, 6, 7, Amber);
            m.Box(15, 5, 5, 3, 5, 7, Copper);
            m.Box(16, 6, 6, 3, 3, 4, Amber);
            m.Box(18, 7, 7, 1, 1, 2, Amber, true);
            m.Box(4, 9, 2, 11, 2, 11, Steel);
            m.Box(6, 11, 3, 8, 1, 9, Graphite);
            m.Box(4, 4, 12, 2, 5, 3, Silver);
            m.Box(12, 3, 12, 3, 7, 3, Silver);
            m.Box(6, 4, 13, 6, 4, 2, Graphite);
            m.Box(7, 6, 15, 5, 1, 1, Energy, true);
            m.Box(8, 3, 14, 4, 2, 1, Copper);
            return Build(m, "Casco de técnico", 9, 0, 8);
        }

        public static Mesh Shoulder(bool left)
        {
            var m = new VoxelMeshBuilder(36, 30, 22);
            int p = left ? 24 : 10;
            m.Box(p-5, 1, 4, 10, 8, 11, Graphite);
            m.Box(p-4, 8, 5, 8, 2, 9, Amber);
            m.Box(p-5, 3, 14, 10, 5, 2, Steel);
            m.Box(p-3, 4, 16, 6, 3, 1, Graphite);
            m.Box(p-2, 4, 17, 2, 2, 1, left ? Amber : Energy, !left);
            if (left)
            {
                m.Box(19, 6, 7, 2, 4, 4, Silver);
            }
            else m.Box(p+4, 2, 6, 2, 5, 6, Steel);
            return Build(m, left ? "Hombrera de inducción" : "Hombrera blindada", p, 7, 10);
        }

        public static Mesh UpperArm(bool left)
        {
            var m = new VoxelMeshBuilder(9, 9, 9);
            m.Box(2, 0, 2, 5, 9, 5, Graphite);
            m.Box(1, 2, 2, 2, 5, 2, Steel);
            m.Box(6, 1, 4, 2, 6, 1, Copper);
            m.Box(3, 3, 7, 1, 4, 1, left ? Copper : Energy, !left);
            return Build(m, "Conductos de brazo", 4.5f, 8, 4);
        }

        public static Mesh Forearm(bool left)
        {
            var m = new VoxelMeshBuilder(33, 19, 21);
            int p = left ? 21 : 10;
            m.Box(p-3, 2, 6, 6, 8, 7, Graphite);
            m.Box(p-4, 3, 10, 8, 4, 3, left ? Amber : Silver);
            m.Box(p-3, 2, 13, 6, 2, 1, Copper);
            m.Box(p-2, 5, 13, 4, 1, 1, Energy, true);
            return Build(m, left ? "Guante de cobre" : "Guante con aro", p, 10, 9);
        }

        public static Mesh Thigh(bool left)
        {
            var m = new VoxelMeshBuilder(31, 18, 28);
            int p = left ? 20 : 8;
            m.Box(p-3, 3, 10, 6, 8, 7, Graphite);
            m.Box(p-4, 5, 15, 8, 4, 2, Steel);
            if (left)
            {
                m.Box(p-3, 4, 17, 2, 6, 1, Copper);
                m.Box(p, 5, 17, 2, 4, 1, Steel);
            }
            else
            {
                m.Box(p-4, 4, 16, 8, 6, 3, Silver);
                m.Box(p-3, 5, 19, 6, 4, 1, Silver);
                m.Box(p+3, 6, 16, 1, 2, 3, Energy, true);
            }
            return Build(m, left ? "Muslo con bobinas" : "Placa cerámica", p, 11, 13);
        }

        public static Mesh Shin()
        {
            var m = new VoxelMeshBuilder(9, 10, 15);
            m.Box(2, 1, 4, 5, 9, 6, Graphite);
            m.Box(1, 5, 9, 7, 4, 2, Amber);
            m.Box(3, 5, 11, 3, 4, 1, Copper);
            m.Box(1, 2, 7, 2, 4, 1, Steel);
            m.Box(0, 0, 2, 9, 2, 12, Graphite);
            m.Box(2, 2, 8, 5, 3, 5, Copper);
            m.Box(2, 2, 10, 5, 2, 4, Amber);
            return Build(m, "Bota técnica", 4.5f, 7, 5);
        }

        public static Mesh FloatingRing(int radius)
        {
            int size = radius * 2 + 1;
            var m = new VoxelMeshBuilder(size, size, 1);
            int outer = radius * radius, inner = (radius - 2) * (radius - 2);
            var highlight = new Color32(133, 254, 255, 255);
            for (int x = -radius; x <= radius; x++)
            for (int y = -radius; y <= radius; y++)
            {
                int squared = x*x + y*y;
                if (squared < inner || squared > outer) continue;
                // A brighter arc makes the spin visible even when looking straight at the ring.
                m.Box(x + radius, y + radius, 0, 1, 1, 1, x >= 0 && y > x ? highlight : Energy, true);
            }
            return Build(m, "Aro flotante", radius + .5f, radius + .5f, .5f);
        }

        private static void Ring(VoxelMeshBuilder m, int x, int y, int z, int radius, bool horizontal,
            bool alongX = false)
        {
            int outer = radius * radius, inner = (radius - 2) * (radius - 2);
            for (int a = -radius; a <= radius; a++)
            for (int b = -radius; b <= radius; b++)
            {
                int distance = a*a + b*b;
                if (distance > outer || distance < inner) continue;
                if (alongX) m.Box(x, y+a, z+b, 1, 1, 1, Energy, true);
                else if (horizontal) m.Box(x+a, y, z+b, 1, 1, 1, Energy, true);
                else m.Box(x+a, y+b, z, 1, 1, 1, Energy, true);
            }
        }

        private static Mesh Build(VoxelMeshBuilder m, string name, float x, float y, float z) =>
            m.Build("Tesla-V · " + name, new Vector3(x, y, z) * VoxelMeshBuilder.Unit);
    }
}
