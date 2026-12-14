using System;
using UnityEngine;
using static RobotSurvivor.Prototype.VoxelPalette;

namespace RobotSurvivor.Prototype
{
    /// <summary>Meshes shared by all instances of the sniper and its pooled projectile.</summary>
    internal sealed class SniperVoxelModels : IDisposable
    {
        internal static readonly Color32 Laser = new Color32(255, 31, 46, 255);
        internal const float MuzzleReach = 29 * VoxelMeshBuilder.Unit;
        internal readonly Mesh Waist, Chest, Optic, Thigh, Shin, Shoulder, Arm, Cannon, Shot;
        public SniperVoxelModels()
        {
            Waist = Build("Cintura", 12, 10, 10, new Vector3(6, 4, 5), m =>
            {
                m.Box(2, 0, 2, 8, 5, 6, Enemy);
                m.Box(0, 2, 1, 12, 2, 8, Joints);
                m.Box(4, 4, 3, 4, 6, 4, Wall);
                m.Box(3, 6, 2, 6, 2, 6, Enemy);
            });
            Chest = Build("Tórax", 18, 16, 16, new Vector3(9, 0, 7), m =>
            {
                m.Box(6, 1, 4, 6, 8, 6, Joints);
                m.Box(2, 6, 3, 14, 7, 9, Enemy);
                m.Box(1, 10, 4, 16, 3, 7, Joints);
                m.Box(4, 13, 4, 10, 2, 6, Wall);
                m.Box(5, 7, 12, 8, 5, 2, Joints);
                m.Box(8, 9, 14, 2, 1, 1, Laser, true);
                m.Box(3, 7, 0, 4, 8, 4, Joints);
                m.Box(11, 7, 1, 4, 5, 3, WallTrim);
                m.Box(7, 14, 6, 4, 2, 4, Enemy);
            });
            Optic = Build("Visor óptico", 14, 12, 22, new Vector3(7, 0, 10), m =>
            {
                m.Box(4, 0, 5, 6, 4, 5, Joints);
                m.Box(1, 3, 1, 12, 7, 17, Enemy);
                m.Box(2, 9, 2, 10, 2, 16, Joints);
                m.Box(3, 11, 3, 8, 1, 14, Wall);
                m.Box(0, 5, 5, 1, 3, 3, Wall);
                m.Box(13, 5, 5, 1, 3, 3, Wall);
                for (int y = -4; y <= 4; y++)
                for (int x = -4; x <= 4; x++)
                {
                    int r = x * x + y * y;
                    if (r > 21) continue;
                    bool glass = r <= 10;
                    m.Box(7 + x, 7 + y, 18, 1, 1, glass ? 4 : 2, glass ? Laser : Wall, glass);
                }
                m.Box(6, 7, 21, 2, 2, 1, new Color32(255, 144, 145, 255), true);
            });
            Thigh = Build("Muslo", 8, 13, 9, new Vector3(4, 12, 4), m =>
            {
                m.Box(2, 0, 2, 4, 13, 4, Enemy);
                m.Box(1, 2, 5, 6, 8, 3, Joints);
                m.Box(2, 3, 8, 4, 6, 1, Wall);
                m.Box(1, 10, 1, 6, 3, 6, Joints);
            });
            Shin = Build("Pierna y pie", 8, 14, 14, new Vector3(4, 11, 5), m =>
            {
                m.Box(2, 2, 3, 4, 12, 4, Joints);
                m.Box(1, 8, 5, 6, 4, 4, Enemy);
                m.Box(2, 4, 7, 4, 5, 2, Wall);
                m.Box(1, 0, 1, 6, 2, 12, Enemy);
                m.Box(2, 2, 6, 4, 2, 5, Joints);
            });
            Shoulder = Build("Hombrera", 10, 9, 10, new Vector3(5, 4, 5), m =>
            {
                m.Box(1, 1, 1, 8, 6, 8, Enemy);
                m.Box(0, 3, 2, 10, 4, 6, Joints);
                m.Box(2, 7, 2, 6, 2, 6, Wall);
            });
            Arm = Build("Brazo izquierdo", 7, 22, 9, new Vector3(3.5f, 21, 4), m =>
            {
                m.Box(2, 2, 2, 3, 20, 4, Joints);
                m.Box(1, 10, 3, 5, 8, 4, Enemy);
                m.Box(0, 7, 1, 7, 3, 6, Enemy);
                m.Box(1, 3, 6, 2, 5, 2, WallTrim);
                m.Box(4, 3, 6, 2, 5, 2, WallTrim);
                m.Box(1, 0, 3, 5, 3, 5, Enemy);
            });
            Cannon = Build("Cañón integrado", 10, 14, 31, new Vector3(5, 6, 2), m =>
            {
                m.Box(1, 3, 0, 8, 6, 12, Enemy);
                m.Box(0, 3, 6, 10, 4, 7, Joints);
                m.Box(2, 7, 2, 6, 3, 13, Wall);
                m.Box(4, 5, 10, 2, 2, 18, Joints);
                m.Box(3, 7, 11, 1, 1, 16, WallTrim);
                m.Box(6, 5, 11, 1, 1, 16, Wall);
                m.Box(2, 4, 26, 6, 1, 5, Enemy);
                m.Box(2, 8, 26, 6, 1, 5, Joints);
                m.Box(2, 5, 26, 1, 3, 5, Enemy);
                m.Box(7, 5, 26, 1, 3, 5, Enemy);
                m.Box(3, 10, 7, 4, 3, 7, Enemy);
                m.Box(4, 12, 8, 2, 2, 4, Wall);
                m.Box(4, 11, 14, 2, 2, 1, Laser, true);
                m.Box(9, 5, 8, 1, 1, 3, Laser, true);
            });
            Shot = Build("Carga de precisión", 4, 4, 27, new Vector3(2, 2, 23), m =>
            {
                m.Box(1, 1, 0, 2, 2, 26, Laser, true);
                m.Box(0, 0, 20, 4, 4, 6, Laser, true);
                m.Box(1, 1, 25, 2, 2, 2, Metal, true);
            });
        }

        private static Mesh Build(string title, int x, int y, int z, Vector3 pivot, Action<VoxelMeshBuilder> fill)
        {
            var builder = new VoxelMeshBuilder(x, y, z);
            fill(builder);
            var mesh = builder.Build("Francotirador · " + title, pivot * VoxelMeshBuilder.Unit);
            mesh.UploadMeshData(true);
            return mesh;
        }

        public void Dispose()
        {
            foreach (var mesh in new[] { Waist, Chest, Optic, Thigh, Shin, Shoulder, Arm, Cannon, Shot })
                UnityEngine.Object.Destroy(mesh);
        }
    }
}
