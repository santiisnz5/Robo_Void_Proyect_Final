using UnityEngine;

namespace RobotSurvivor.Prototype
{
    internal sealed class ProximityOrbit
    {
        private const int MeshRadius = 30;
        private static readonly int ColorProperty = Shader.PropertyToID("_BaseColor");
        private readonly Transform ring;
        private readonly MeshRenderer renderer;
        private readonly Vector3 rest;
        private readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();

        internal ProximityOrbit(VoxelArtSet art, Mesh mesh, Transform parent, float radius, float height)
        {
            rest = Vector3.up * height;
            var visual = art.Place("Órbita de proximidad", mesh, parent, rest);
            ring = visual.transform;
            float scale = radius / (MeshRadius * VoxelMeshBuilder.Unit);
            ring.localScale = new Vector3(scale, 1, scale);
            renderer = visual.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = art.effects;
            visual.SetActive(false);
        }

        internal void SetColor(Color color)
        {
            properties.SetColor(ColorProperty, color * 1.65f);
            renderer.SetPropertyBlock(properties);
        }

        internal void Tick(bool inside)
        {
            if (!inside)
            {
                Hide();
                return;
            }

            float time = Time.time;
            Vector3 position = rest + Vector3.up * (.15f * Mathf.Sin(time * 2.5f));
            ring.SetLocalPositionAndRotation(position, Quaternion.Euler(0, time * 64, 0));
            if (!ring.gameObject.activeSelf) ring.gameObject.SetActive(true);
        }

        internal void Hide()
        {
            if (ring.gameObject.activeSelf) ring.gameObject.SetActive(false);
        }

        internal static Mesh BuildMesh()
        {
            const int size = MeshRadius * 2;
            const int innerRadius = MeshRadius - 2;
            var mesh = new VoxelMeshBuilder(size, 3, size);
            for (int z = 0; z < size; z++)
            for (int x = 0; x < size; x++)
            {
                float dx = x + .5f - MeshRadius;
                float dz = z + .5f - MeshRadius;
                float distance = dx * dx + dz * dz;
                if (distance > MeshRadius * MeshRadius || distance < innerRadius * innerRadius) continue;
                float angle = Mathf.Repeat(Mathf.Atan2(dz, dx) * Mathf.Rad2Deg, 90);
                if (angle >= 52 && (angle < 67 || angle >= 77)) continue;
                int height = angle >= 67 ? 3 : 1;
                mesh.Box(x, 0, z, 1, height, 1, Color.white, true);
            }
            return mesh.Build("Aro voxel segmentado", new Vector3(MeshRadius, .5f, MeshRadius) * VoxelMeshBuilder.Unit);
        }
    }

    internal sealed class PillarOrbit
    {
        private const int SegmentCount = 8;
        private static readonly int ColorProperty = Shader.PropertyToID("_BaseColor");
        private readonly Transform root;
        private readonly MeshRenderer[] segments = new MeshRenderer[SegmentCount];
        private readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();
        private readonly float radius;
        private VoxelTerrain terrain;

        internal PillarOrbit(VoxelArtSet art, Mesh mesh, Transform parent, float radius)
        {
            this.radius = radius;
            root = new GameObject("Órbita de proximidad").transform;
            root.SetParent(parent, false);
            for (int i = 0; i < segments.Length; i++)
            {
                var segment = art.Place($"Segmento {i + 1}", mesh, root, Vector3.zero);
                segments[i] = segment.GetComponent<MeshRenderer>();
                segments[i].sharedMaterial = art.effects;
            }
            Hide();
        }

        internal void SetTerrain(VoxelTerrain surface) => terrain = surface;

        internal void SetColor(Color color)
        {
            properties.SetColor(ColorProperty, color * 1.65f);
            foreach (var segment in segments) segment.SetPropertyBlock(properties);
        }

        internal void Tick(bool inside)
        {
            if (!inside || terrain == null)
            {
                Hide();
                return;
            }

            float time = Time.time;
            Vector3 center = root.position;
            for (int i = 0; i < segments.Length; i++)
            {
                var rotation = Quaternion.Euler(0, time * 36 + i * (360f / SegmentCount), 0);
                Vector3 point = center + rotation * Vector3.right * radius;
                point.y = terrain.Surface(point.x, point.z) + .65f + .12f * Mathf.Sin(time * 3 + i);
                segments[i].transform.SetPositionAndRotation(point, rotation);
            }
            if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
        }

        internal void Hide()
        {
            if (root.gameObject.activeSelf) root.gameObject.SetActive(false);
        }

        internal static Mesh BuildMesh()
        {
            var mesh = new VoxelMeshBuilder(4, 4, 20);
            mesh.Box(0, 1, 0, 4, 2, 20, Color.white, true);
            mesh.Box(0, 0, 3, 4, 4, 14, Color.white, true);
            return mesh.Build("Segmento emisivo del perímetro", new Vector3(2, 2, 10) * VoxelMeshBuilder.Unit);
        }
    }
}
