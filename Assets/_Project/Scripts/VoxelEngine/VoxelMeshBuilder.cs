using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RobotSurvivor.Prototype
{
    /// <summary>Builds an opaque mesh in voxel coordinates. Alpha stores per-face emission.</summary>
    public sealed class VoxelMeshBuilder
    {
        public const float Unit = 1f / 16;
        private readonly Vector3Int size;
        private readonly uint[] cells;

        public VoxelMeshBuilder(int width, int height, int depth)
        {
            if (width < 1 || height < 1 || depth < 1) throw new ArgumentOutOfRangeException(nameof(width));
            size = new Vector3Int(width, height, depth);
            cells = new uint[checked(width * height * depth)];
        }

        public static Mesh Crystal(Color32 color, string title)
        {
            var builder = new VoxelMeshBuilder(9, 11, 9);
            for (int y = 0; y < 11; y++)
            {
                int radius = Mathf.Min(4, y, 10 - y);
                for (int z = -radius; z <= radius; z++)
                {
                    int halfWidth = radius - Mathf.Abs(z);
                    builder.Box(4 - halfWidth, y, 4 + z, 2 * halfWidth + 1, 1, 1, color, true);
                }
            }
            return builder.Build(title, new Vector3(4.5f, 5.5f, 4.5f) * Unit);
        }

        private int Index(Vector3Int p) => p.x + size.x * (p.y + size.y * p.z);
        private uint Sample(Vector3Int p) => p.x < 0 || p.y < 0 || p.z < 0 ||
            p.x >= size.x || p.y >= size.y || p.z >= size.z ? 0 : cells[Index(p)];

        public void Box(int x, int y, int z, int width, int height, int depth, Color32 color, bool emissive = false)
        {
            if (x < 0 || y < 0 || z < 0 || width < 1 || height < 1 || depth < 1 ||
                width > size.x - x || height > size.y - y || depth > size.z - z)
                throw new ArgumentOutOfRangeException(nameof(width), "La caja sale del volumen voxel.");
            // Zero represents air, so reserve one bit apart from RGB and emission.
            uint cell = (uint)(color.r | color.g << 8 | color.b << 16 | (emissive ? 2 : 1) << 24);
            for (int iz = z; iz < z + depth; iz++)
                for (int iy = y; iy < y + height; iy++)
                    Array.Fill(cells, cell, Index(new Vector3Int(x, iy, iz)), width);
        }

        public Mesh Build(string name, Vector3 pivot)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var colors = new List<Color32>();
            var indices = new List<int>();
            for (int axis = 0; axis < 3; axis++)
            {
                int u = (axis + 1) % 3, v = (axis + 2) % 3;
                int width = size[u], height = size[v];
                var mask = new int[width * height];
                var p = Vector3Int.zero;
                var offset = Vector3Int.zero;
                offset[axis] = 1;
                for (int slice = 0; slice <= size[axis]; slice++)
                {
                    p[axis] = slice;
                    for (int j = 0; j < height; j++)
                    {
                        p[v] = j;
                        for (int i = 0; i < width; i++)
                        {
                            p[u] = i;
                            uint back = Sample(p - offset), front = Sample(p);
                            mask[j * width + i] = back == 0 ? -(int)front : front == 0 ? (int)back : 0;
                        }
                    }

                    for (int j = 0; j < height; j++)
                    for (int i = 0; i < width;)
                    {
                        int face = mask[j * width + i];
                        if (face == 0) { i++; continue; }
                        int w = 1, h = 1;
                        while (i + w < width && mask[j * width + i + w] == face) w++;
                        while (j + h < height && Matches(mask, (j + h) * width + i, w, face)) h++;
                        for (int row = 0; row < h; row++) Array.Clear(mask, (j + row) * width + i, w);
                        var start = Vector3.zero;
                        start[axis] = slice; start[u] = i; start[v] = j;
                        var horizontal = Vector3.zero; horizontal[u] = w * Unit;
                        var vertical = Vector3.zero; vertical[v] = h * Unit;
                        start = start * Unit - pivot;
                        var normal = Vector3.zero; normal[axis] = Math.Sign(face);
                        int data = Math.Abs(face);
                        var color = new Color32((byte)data, (byte)(data >> 8), (byte)(data >> 16), (byte)(data >> 24 == 2 ? 255 : 0));
                        int first = vertices.Count;
                        vertices.Add(start); vertices.Add(start + horizontal);
                        vertices.Add(start + horizontal + vertical); vertices.Add(start + vertical);
                        for (int k = 0; k < 4; k++) { normals.Add(normal); colors.Add(color); }
                        indices.Add(first); indices.Add(first + (face > 0 ? 1 : 3)); indices.Add(first + 2);
                        indices.Add(first); indices.Add(first + 2); indices.Add(first + (face > 0 ? 3 : 1));
                        i += w;
                    }
                }
            }
            var mesh = new Mesh { name = name, indexFormat = vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
            return mesh;
        }

        private static bool Matches(int[] mask, int start, int count, int face)
        {
            for (int i = 0; i < count; i++) if (mask[start + i] != face) return false;
            return true;
        }
    }
}

