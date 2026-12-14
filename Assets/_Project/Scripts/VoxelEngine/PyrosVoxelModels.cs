using UnityEngine;
using static RobotSurvivor.Prototype.VoxelPalette;

namespace RobotSurvivor.Prototype
{
    internal static class PyrosVoxelModels
    {
        public static readonly Color32 Crimson = new Color32(173, 26, 44, 255);
        public static readonly Color32 Flame = new Color32(255, 116, 13, 255);
        private static readonly Color32 Shell = new Color32(105, 17, 30, 255);
        private static readonly Color32 RedEdge = new Color32(208, 42, 53, 255);
        private static readonly Color32 HotCore = new Color32(255, 176, 52, 255);

        public static Mesh Torso()
        {
            var m = new VoxelMeshBuilder(24, 16, 24);
            m.Box(2, 1, 5, 20, 12, 15, Shell);
            m.Box(1, 3, 7, 22, 9, 12, Crimson);
            m.Box(3, 11, 5, 18, 3, 14, Crimson);
            m.Box(5, 14, 6, 14, 1, 11, RedEdge);
            m.Box(7, 15, 6, 10, 1, 8, Joints);
            m.Box(4, 0, 6, 16, 3, 12, Joints);
            m.Box(3, 5, 19, 4, 7, 2, RedEdge);
            m.Box(17, 5, 19, 4, 7, 2, RedEdge);
            m.Box(7, 4, 19, 10, 9, 2, Wall);
            m.Box(8, 3, 20, 8, 11, 1, Joints);
            m.Box(8, 5, 21, 8, 7, 2, Shell);
            m.Box(9, 6, 23, 6, 5, 1, Flame, true);
            m.Box(10, 5, 23, 4, 7, 1, HotCore, true);
            // Twin rear radiators keep the red silhouette legible from the combat camera.
            m.Box(4, 4, 2, 6, 8, 4, Joints);
            m.Box(14, 4, 2, 6, 8, 4, Joints);
            for (int y = 5; y <= 10; y += 2)
            {
                m.Box(5, y, 1, 4, 1, 1, Flame, true);
                m.Box(15, y, 1, 4, 1, 1, Flame, true);
            }
            return m.Build("Pyros · Núcleo de fundición", new Vector3(12, 0, 11) * VoxelMeshBuilder.Unit);
        }

        public static Mesh Helmet()
        {
            var m = new VoxelMeshBuilder(16, 12, 17);
            m.Box(2, 1, 2, 12, 9, 11, Shell);
            m.Box(1, 7, 2, 14, 3, 13, Crimson);
            m.Box(2, 10, 3, 12, 1, 11, RedEdge);
            m.Box(3, 11, 4, 10, 1, 9, Crimson);
            m.Box(3, 4, 12, 10, 4, 3, Joints);
            m.Box(2, 5, 14, 2, 2, 1, Flame, true);
            m.Box(12, 5, 14, 2, 2, 1, Flame, true);
            m.Box(4, 5, 15, 8, 2, 1, HotCore, true);
            m.Box(6, 4, 16, 4, 1, 1, Flame, true);
            m.Box(4, 1, 13, 8, 3, 2, Wall);
            m.Box(0, 3, 5, 2, 4, 4, WallTrim);
            m.Box(14, 3, 5, 2, 4, 4, WallTrim);
            return m.Build("Pyros · Visor incandescente", new Vector3(8, 0, 8) * VoxelMeshBuilder.Unit);
        }

        public static Mesh Shoulder()
        {
            var m = new VoxelMeshBuilder(12, 10, 13);
            m.Box(0, 2, 2, 12, 6, 9, Shell);
            m.Box(1, 3, 1, 10, 5, 11, Crimson);
            m.Box(2, 8, 2, 8, 1, 9, RedEdge);
            m.Box(3, 9, 3, 6, 1, 7, WallTrim);
            m.Box(3, 3, 12, 6, 4, 1, Wall);
            m.Box(5, 4, 12, 2, 2, 1, Joints);
            return m.Build("Pyros · Hombrera de fundición", new Vector3(6, 7, 6) * VoxelMeshBuilder.Unit);
        }
    }
}
