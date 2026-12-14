using System;
using UnityEngine;
using static RobotSurvivor.Prototype.VoxelPalette;

namespace RobotSurvivor.Prototype
{
    internal sealed class KamikazeVoxelModels : IDisposable
    {
        internal static readonly Color32 Crimson = new Color32(255, 12, 48, 255);
        internal const float WheelRadius = 16 * VoxelMeshBuilder.Unit;
        private static readonly Vector3 Axle = new Vector3(16.5f, 17.5f, 18.5f);
        private static readonly Color32 Rubber = new Color32(25, 27, 34, 255);
        private static readonly Color32 Tread = new Color32(43, 48, 61, 255);

        internal Mesh Wheel { get; } = BuildWheel();
        internal Mesh Armor { get; } = BuildArmor();
        internal Mesh Reactor { get; } = BuildReactor();

        private static Mesh BuildWheel()
        {
            var m = new VoxelMeshBuilder(33, 35, 37);
            for (int y = -16; y <= 16; y++)
            for (int z = -16; z <= 16; z++)
            {
                int distance = y * y + z * z;
                if (distance > 16 * 16 || distance < 10 * 10) continue;
                int angle = Mathf.FloorToInt((Mathf.Atan2(z, y) + Mathf.PI) * (28f / (2 * Mathf.PI)));
                bool rib = (angle & 1) == 0;
                if (distance >= 15 * 15 && !rib) continue;
                bool rim = distance < 12 * 12;
                m.Box(rim ? 10 : 11, y + 17, z + 18, rim ? 13 : 11, 1, 1,
                    rim ? Wall : distance >= 14 * 14 && rib ? Tread : Rubber);
            }
            return Finish(m, "Rueda central voxel");
        }

        private static Mesh BuildArmor()
        {
            var m = new VoxelMeshBuilder(33, 35, 37);
            for (int side = 0; side < 2; side++)
            {
                int x = side == 0 ? 3 : 25;
                m.Box(x, 11, 7, 5, 4, 24, Enemy);
                m.Box(x, 12, 7, 5, 2, 24, Wall);
                m.Box(x, 17, 8, 5, 4, 9, Joints);
                m.Box(x, 13, 23, 5, 9, 6, Joints);
                m.Box(x + 1, 14, 24, 3, 6, 6, Wall);
                m.Box(x, 15, 9, 4, 7, 3, WallTrim);
                m.Box(x, 14, 28, 5, 4, 3, WallTrim);
                m.Box(x + 2, 10, 13, 2, 2, 11, Rubber);
                m.Box(x + 2, 13, 15, 2, 4, 3, Enemy);
                for (int step = 0; step < 3; step++)
                {
                    m.Box(x + 1, 21 + step * 3, 9 - step, 3, 4, 4, step == 2 ? WallTrim : Joints);
                    m.Box(side == 0 ? x - 1 : x + 5, 12 + step, 25 + step, 1, 1, 2, Nut);
                }
            }
            // Staggered plates leave a lightning-shaped seam in the broken front armor.
            m.Box(6, 17, 28, 6, 5, 4, Wall);
            m.Box(10, 19, 29, 4, 3, 2, Joints);
            m.Box(22, 17, 29, 5, 5, 3, Joints);
            m.Box(19, 17, 29, 4, 2, 3, Wall);
            m.Box(6, 9, 28, 9, 3, 3, Enemy);
            m.Box(17, 9, 28, 10, 3, 3, Enemy);
            m.Box(12, 13, 29, 3, 4, 3, WallTrim);
            m.Box(19, 13, 30, 3, 4, 2, Wall);
            return Finish(m, "Blindaje agrietado");
        }

        private static Mesh BuildReactor()
        {
            var m = new VoxelMeshBuilder(33, 35, 37);
            for (int y = -8; y <= 8; y++)
            for (int z = -8; z <= 8; z++)
            {
                int radius = y * y + z * z;
                if (radius > 72) continue;
                bool heart = radius <= 31;
                m.Box(heart ? 7 : 8, y + 17, z + 18, heart ? 19 : 17, 1, 1,
                    heart ? Crimson : EnemyCore, true);
            }
            var bright = new Color32(255, 96, 104, 255);
            m.Box(5, 15, 16, 3, 5, 5, bright, true);
            m.Box(25, 15, 16, 3, 5, 5, bright, true);
            m.Box(9, 16, 24, 15, 3, 5, Crimson, true);
            m.Box(14, 18, 28, 5, 3, 3, Crimson, true);
            m.Box(15, 16, 30, 3, 3, 3, bright, true);
            m.Box(16, 13, 31, 3, 4, 2, Crimson, true);
            m.Box(15, 10, 30, 2, 4, 2, EnemyCore, true);
            return Finish(m, "Núcleo carmesí");
        }

        private static Mesh Finish(VoxelMeshBuilder m, string name)
        {
            var mesh = m.Build("Kamikaze · " + name, Axle * VoxelMeshBuilder.Unit);
            mesh.UploadMeshData(true);
            return mesh;
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(Wheel);
            UnityEngine.Object.Destroy(Armor);
            UnityEngine.Object.Destroy(Reactor);
        }
    }
}
