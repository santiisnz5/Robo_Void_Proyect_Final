using System;
using UnityEngine;

namespace RobotSurvivor.Prototype
{
    /// <summary>Run-local discovery, stored separately for each sector. North is positive Z.</summary>
    public sealed class MapExploration : IDisposable
    {
        public const int CellSize = 2;
        public const float RevealRadius = 30;
        private readonly int extent, resolution;
        private readonly bool[] discovered;
        private readonly Color32[] pixels;
        private int lastCell = -1;
        public int RevealedCells { get; private set; }
        internal int Width => extent * 2;
        public float Fraction => (float)RevealedCells / discovered.Length;
        public Texture2D Fog { get; }

        public MapExploration(int width = VoxelTerrain.Span)
        {
            extent = width / 2;
            resolution = width / CellSize;
            discovered = new bool[resolution * resolution];
            pixels = new Color32[discovered.Length];
            Fog = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false)
            { name = "Zonas sin explorar", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            Reset();
        }

        public void Reset()
        {
            Array.Clear(discovered, 0, discovered.Length);
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(9, 14, 22, 255);
            RevealedCells = 0;
            lastCell = -1;
            Upload();
        }

        public bool IsRevealed(Vector3 position)
        {
            int index = Index(position);
            return index >= 0 && discovered[index];
        }

        public bool Reveal(Vector3 position)
        {
            int index = Index(position);
            if (index < 0 || index == lastCell) return false;
            lastCell = index;
            int cx = index % resolution, cz = index / resolution;
            int radius = Mathf.CeilToInt(RevealRadius / CellSize);
            int previous = RevealedCells;
            for (int z = Mathf.Max(0, cz - radius); z <= Mathf.Min(resolution - 1, cz + radius); z++)
            for (int x = Mathf.Max(0, cx - radius); x <= Mathf.Min(resolution - 1, cx + radius); x++)
            {
                if ((x - cx) * (x - cx) + (z - cz) * (z - cz) > radius * radius) continue;
                int cell = x + z * resolution;
                if (discovered[cell]) continue;
                discovered[cell] = true;
                pixels[cell] = new Color32(0, 0, 0, 0);
                RevealedCells++;
            }
            if (previous == RevealedCells) return false;
            Upload();
            return true;
        }

        private int Index(Vector3 p)
        {
            int x = Mathf.FloorToInt((p.x + extent) / CellSize);
            int z = Mathf.FloorToInt((p.z + extent) / CellSize);
            return x < 0 || z < 0 || x >= resolution || z >= resolution ? -1 : x + z * resolution;
        }

        private void Upload() { Fog.SetPixels32(pixels); Fog.Apply(false, false); }
        public void Dispose()
        {
            if (Application.isPlaying) UnityEngine.Object.Destroy(Fog);
            else UnityEngine.Object.DestroyImmediate(Fog);
        }
    }
}
