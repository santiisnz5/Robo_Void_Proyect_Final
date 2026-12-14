using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RobotSurvivor.Prototype
{
    /// <summary>Voxel terraces over a continuous collision surface. Each column is 16 voxels wide.</summary>
    public sealed class VoxelTerrain
    {
        public const int Span = 400;
        public const int Half = Span / 2;
        internal const int DiagnosticSpan = 240;
        private const int ChunkSize = 24;
        private const float Terrace = 4 * VoxelMeshBuilder.Unit;
        private readonly float[,] heights;
        private readonly float[,] terraces;
        private readonly bool finalArena;
        private readonly List<Mesh> ownedMeshes = new List<Mesh>();
        public Texture2D Radar { get; }
        public int Width { get; }
        public int Extent => Width / 2;

        public VoxelTerrain(int seed, Vector3 start, Color32? radarHue = null, bool finalArena = false, bool expanded = true,
            int normalWidth = Span)
        {
            this.finalArena = finalArena;
            Width = finalArena ? FinalArenaRelief.Width : expanded ? normalWidth : DiagnosticSpan;
            heights = new float[Width + 1, Width + 1];
            terraces = new float[Width, Width];
            GenerateHeights(seed, start, expanded);
            LimitGrades();
            Radar = new Texture2D(Width, Width, TextureFormat.RGBA32, false) { name = "Relieve del radar", filterMode = FilterMode.Point };
            var pixels = new Color32[Width * Width];
            for (int z = 0; z < Width; z++)
            for (int x = 0; x < Width; x++)
            {
                float average = (heights[x, z] + heights[x + 1, z] + heights[x, z + 1] + heights[x + 1, z + 1]) * .25f;
                terraces[x, z] = Mathf.Round(average / Terrace) * Terrace;
                Color32 radar = Color32.Lerp(VoxelPalette.Grid, VoxelPalette.WallTrim, Mathf.Clamp01(terraces[x, z] / 12));
                if (radarHue.HasValue)
                {
                    float value = Mathf.Max(radar.r,Mathf.Max(radar.g,radar.b))/255f;
                    Color hue = radarHue.Value;
                    float maximum = Mathf.Max(.001f,Mathf.Max(hue.r,Mathf.Max(hue.g,hue.b)));
                    radar = new Color(value*hue.r/maximum,value*hue.g/maximum,value*hue.b/maximum,1);
                }
                pixels[x + z * Width] = radar;
            }
            Radar.SetPixels32(pixels);
            Radar.Apply(false, true);
        }

        private void GenerateHeights(int seed, Vector3 start, bool expanded)
        {
            if (finalArena)
            {
                for (int z = 0; z <= Width; z++)
                for (int x = 0; x <= Width; x++) heights[x, z] = FinalArenaRelief.Height(x - Extent, z - Extent);
                return;
            }

            var random = new System.Random(seed);
            if (expanded)
            {
                int cells = Mathf.Clamp(Mathf.RoundToInt(Width / 60f), 1, 8);
                float step = (Width - 28f) / cells;
                for (int z = 0; z < cells; z++)
                for (int x = 0; x < cells; x++)
                {
                    float wx = -Extent + 14 + (x + .15f + (float)random.NextDouble() * .7f) * step;
                    float wz = -Extent + 14 + (z + .15f + (float)random.NextDouble() * .7f) * step;
                    AddHill(wx, wz, 17 + (float)random.NextDouble() * 21, .31f + .16f * (float)random.NextDouble());
                }
            }
            else
            {
                // The diagnostic arena keeps its authored terrain and target coordinates.
                for (int i = 0; i < 21; i++)
                {
                    float radius = (i < 9 ? 16 : 20) + (float)random.NextDouble() * 13;
                    float angle = ((i < 9 ? i : i - 9) + (float)random.NextDouble() * .66f) * Mathf.PI * 2 / (i < 9 ? 9 : 12);
                    float distance = i < 9 ? 31 + (float)random.NextDouble() * 29 : Extent * (.6f + (float)random.NextDouble() * .25f);
                    AddHill(Mathf.Cos(angle) * distance, Mathf.Sin(angle) * distance, radius,
                        .32f + .15f * (float)random.NextDouble());
                }
            }

            float phase = (float)random.NextDouble() * 200;
            for (int z = 0; z <= Width; z++)
            for (int x = 0; x <= Width; x++)
            {
                float wx = x - Extent, wz = z - Extent;
                float elevation = Mathf.Max(0, Mathf.PerlinNoise(wx * .029f + phase, wz * .029f + phase) - .49f) * 4;
                float edge = Smooth(Mathf.Clamp01((Extent - Mathf.Max(Mathf.Abs(wx), Mathf.Abs(wz))) / 10));
                float dx = wx - start.x, dz = wz - start.z;
                float spawnSquared = dx * dx + dz * dz;
                float spawnFade = spawnSquared >= 24 * 24 ? 1 : Smooth(Mathf.InverseLerp(14, 24, Mathf.Sqrt(spawnSquared)));
                heights[x, z] = Mathf.Max(heights[x, z], elevation) * edge * spawnFade;
            }
        }

        private void AddHill(float x, float z, float radius, float grade)
        {
            int minX = Mathf.Max(0, Mathf.CeilToInt(x - radius) + Extent);
            int maxX = Mathf.Min(Width, Mathf.FloorToInt(x + radius) + Extent);
            int minZ = Mathf.Max(0, Mathf.CeilToInt(z - radius) + Extent);
            int maxZ = Mathf.Min(Width, Mathf.FloorToInt(z + radius) + Extent);
            for (int iz = minZ; iz <= maxZ; iz++)
            for (int ix = minX; ix <= maxX; ix++)
            {
                float dx = ix - Extent - x, dz = iz - Extent - z;
                float distance = dx * dx + dz * dz;
                if (distance >= radius * radius) continue;
                float rise = radius * grade * (1 - Smooth(Mathf.Sqrt(distance) / radius));
                heights[ix, iz] = Mathf.Max(heights[ix, iz], rise);
            }
        }

        private void LimitGrades()
        {
            // Both triangle axes remain below the character controller's 45-degree slope limit.
            const float rise = .52f;
            for (int z = 0; z <= Width; z++)
            for (int x = 0; x <= Width; x++)
            {
                if (x > 0) heights[x, z] = Mathf.Min(heights[x, z], heights[x - 1, z] + rise);
                if (z > 0) heights[x, z] = Mathf.Min(heights[x, z], heights[x, z - 1] + rise);
            }
            for (int z = Width; z >= 0; z--)
            for (int x = Width; x >= 0; x--)
            {
                if (x < Width) heights[x, z] = Mathf.Min(heights[x, z], heights[x + 1, z] + rise);
                if (z < Width) heights[x, z] = Mathf.Min(heights[x, z], heights[x, z + 1] + rise);
            }
        }

        private static float Smooth(float t) => t * t * (3 - 2 * t);

        private int Cell(float position) => Mathf.Clamp(Mathf.FloorToInt(position + Extent), 0, Width - 1);

        public float Height(float x, float z)
        {
            int ix = Cell(x), iz = Cell(z);
            float u = Mathf.Clamp01(x + Extent - ix), v = Mathf.Clamp01(z + Extent - iz);
            float a = heights[ix, iz], b = heights[ix + 1, iz];
            float c = heights[ix, iz + 1], d = heights[ix + 1, iz + 1];
            return u + v <= 1 ? a + u * (b - a) + v * (c - a)
                : d + (1 - u) * (c - d) + (1 - v) * (b - d);
        }

        public float Surface(float x, float z) => terraces[Cell(x), Cell(z)];

        public Vector3 Ground(float x, float z) => new Vector3(x, Height(x, z), z);

        public float Relief(Vector3 point, float radius)
        {
            float low = float.MaxValue, high = float.MinValue;
            for (int z = -1; z <= 1; z++)
            for (int x = -1; x <= 1; x++)
            {
                float y = Height(point.x + x * radius, point.z + z * radius);
                low = Mathf.Min(low, y);
                high = Mathf.Max(high, y);
            }
            return high - low;
        }

        public void Build(VoxelArtSet art, Transform parent, Material groundMaterial = null)
        {
            var covered = new bool[ChunkSize, ChunkSize];
            var colors = new Color32[ChunkSize, ChunkSize];
            for (int z = 0; z < Width; z += ChunkSize)
            for (int x = 0; x < Width; x += ChunkSize)
            {
                int columns = Mathf.Min(ChunkSize, Width - x);
                int rows = Mathf.Min(ChunkSize, Width - z);
                var render = new Quads();
                System.Array.Clear(covered, 0, covered.Length);
                for (int row = 0; row < rows; row++)
                for (int col = 0; col < columns; col++)
                    colors[col, row] = TopColor(x + col, z + row);

                for (int row = 0; row < rows; row++)
                for (int col = 0; col < columns; col++)
                {
                    if (covered[col, row]) continue;
                    float height = terraces[x + col, z + row];
                    Color32 color = colors[col, row];
                    int right = col + 1, bottom = row + 1;
                    while (right < columns && Matches(right, row)) right++;
                    while (bottom < rows)
                    {
                        int next = col;
                        while (next < right && Matches(next, bottom)) next++;
                        if (next < right) break;
                        bottom++;
                    }
                    for (int j = row; j < bottom; j++)
                    for (int i = col; i < right; i++)
                        covered[i, j] = true;
                    render.Top(x + col - Extent, z + row - Extent, x + right - Extent, z + bottom - Extent, height, color);

                    bool Matches(int i, int j) =>
                        !covered[i, j] && terraces[x + i, z + j] == height && colors[i, j].Equals(color);
                }

                for (int iz = z; iz < z + rows; iz++)
                for (int ix = x; ix < x + columns; ix++)
                    AddCliffFaces(render, ix, iz);

                var mesh = render.Mesh($"Terrazas {x}/{z}");
                mesh.UploadMeshData(true);
                ownedMeshes.Add(mesh);
                var tile = art.Place(mesh.name, mesh, parent, Vector3.zero, 9);
                if (groundMaterial != null)
                {
                    var renderer = tile.GetComponent<MeshRenderer>();
                    renderer.sharedMaterial = groundMaterial;
                    renderer.receiveShadows = true;
                }
            }

            // Keep physics continuous across rendering chunks so controllers never cross collider seams.
            var surface = new GameObject("Colisión del terreno") { layer = 9 };
            surface.transform.SetParent(parent, false);
            var collision = CollisionMesh();
            ownedMeshes.Add(collision);
            surface.AddComponent<MeshCollider>().sharedMesh = collision;
        }

        private Color32 TopColor(int x, int z)
        {
            float height = terraces[x, z];
            if (finalArena && height > .25f)
            {
                if (FinalArenaRelief.ScrapHeight(x - Extent + .5f, z - Extent + .5f) > .25f)
                {
                    int patchIndex = (x * 13 ^ z * 29) & 15;
                    if (patchIndex < 3) return Color32.Lerp(VoxelPalette.Enemy, VoxelPalette.Elite, .38f);
                    return patchIndex < 8 ? VoxelPalette.WallTrim : VoxelPalette.Joints;
                }
                return height >= 6.25f ? VoxelPalette.WallTrim : VoxelPalette.Wall;
            }
            bool ridge = (x > 0 && terraces[x - 1, z] < height) || (z > 0 && terraces[x, z - 1] < height);
            bool patch = (x / 3 + z / 3) % 7 == 0;
            return ridge || patch ? VoxelPalette.Grid : VoxelPalette.Floor;
        }

        private void AddCliffFaces(Quads mesh, int x, int z)
        {
            float wx = x - Extent, wz = z - Extent, top = terraces[x, z];
            float west = x == 0 ? -.5f : terraces[x - 1, z];
            float east = x == Width - 1 ? -.5f : terraces[x + 1, z];
            float south = z == 0 ? -.5f : terraces[x, z - 1];
            float north = z == Width - 1 ? -.5f : terraces[x, z + 1];
            var color = VoxelPalette.Wall;
            if (west < top)
                mesh.Add(new Vector3(wx, west, wz), new Vector3(wx, west, wz + 1), new Vector3(wx, top, wz + 1), new Vector3(wx, top, wz), Vector3.left, color);
            if (east < top)
                mesh.Add(new Vector3(wx + 1, east, wz + 1), new Vector3(wx + 1, east, wz), new Vector3(wx + 1, top, wz), new Vector3(wx + 1, top, wz + 1), Vector3.right, color);
            if (south < top)
                mesh.Add(new Vector3(wx + 1, south, wz), new Vector3(wx, south, wz), new Vector3(wx, top, wz), new Vector3(wx + 1, top, wz), Vector3.back, color);
            if (north < top)
                mesh.Add(new Vector3(wx, north, wz + 1), new Vector3(wx + 1, north, wz + 1), new Vector3(wx + 1, top, wz + 1), new Vector3(wx, top, wz + 1), Vector3.forward, color);
        }

        private Mesh CollisionMesh()
        {
            int stride = Width + 1;
            var vertices = new Vector3[stride * stride];
            var triangles = new int[Width * Width * 6];
            for (int iz = 0; iz < stride; iz++)
            for (int ix = 0; ix < stride; ix++)
                vertices[ix + iz * stride] = new Vector3(ix - Extent, heights[ix, iz], iz - Extent);
            for (int iz = 0; iz < Width; iz++)
            for (int ix = 0; ix < Width; ix++)
            {
                int v = ix + iz * stride, t = (ix + iz * Width) * 6;
                triangles[t] = v; triangles[t + 1] = v + stride; triangles[t + 2] = v + 1;
                triangles[t + 3] = v + 1; triangles[t + 4] = v + stride; triangles[t + 5] = v + stride + 1;
            }
            return new Mesh
            {
                name = "Colisión continua del sector",
                indexFormat = vertices.Length > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16,
                vertices = vertices, triangles = triangles
            };
        }

        public Mesh Marker(string name, Vector3 center, float radius, bool outline, bool localToCenter = false)
        {
            var mesh = new Quads();
            Vector3 origin = localToCenter ? center : Vector3.zero;
            int minX = Mathf.FloorToInt(center.x - radius), maxX = Mathf.CeilToInt(center.x + radius);
            int minZ = Mathf.FloorToInt(center.z - radius), maxZ = Mathf.CeilToInt(center.z + radius);
            for (int z = minZ; z < maxZ; z++)
            for (int x = minX; x < maxX; x++)
            {
                float dx = x + .5f - center.x, dz = z + .5f - center.z;
                float distance = dx * dx + dz * dz;
                if (distance > radius * radius || (outline && distance < (radius - 1.25f) * (radius - 1.25f))) continue;
                if (!outline && (x + z) % 3 == 0) continue;
                float y = Surface(x + .5f, z + .5f) + .025f;
                mesh.Top(x - origin.x, z - origin.z, x + 1 - origin.x, z + 1 - origin.z,
                    y - origin.y, VoxelPalette.WallTrim);
            }
            return mesh.Mesh(name);
        }

        public void Dispose()
        {
            foreach (var mesh in ownedMeshes) Object.Destroy(mesh);
            Object.Destroy(Radar);
        }

        private sealed class Quads
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<Vector3> normals = new List<Vector3>();
            private readonly List<Color32> colors = new List<Color32>();
            private readonly List<int> indices = new List<int>();

            public void Top(float x0, float z0, float x1, float z1, float y, Color32 color) =>
                Add(new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0), Vector3.up, color);

            public void Add(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Color32 color)
            {
                int start = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
                color.a = 0;
                for (int i = 0; i < 4; i++) { normals.Add(normal); colors.Add(color); }
                indices.Add(start); indices.Add(start + 1); indices.Add(start + 2);
                indices.Add(start); indices.Add(start + 2); indices.Add(start + 3);
            }

            public Mesh Mesh(string name)
            {
                var mesh = new Mesh { name = name, indexFormat = vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetColors(colors); mesh.SetTriangles(indices, 0);
                return mesh;
            }
        }
    }
}

