using UnityEngine;
using UnityEngine.Rendering;

namespace RobotSurvivor.Prototype
{
    public sealed class FeedbackEffects
    {
        private const int Capacity = 20;
        private readonly Transform[] nodes = new Transform[Capacity];
        private readonly Renderer[] renderers = new Renderer[Capacity];
        private readonly float[] life = new float[Capacity], sizes = new float[Capacity];
        private readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        private readonly Mesh mesh;
        public FeedbackEffects(Transform parent, Material material)
        {
            mesh = RingMesh();
            for (int i = 0; i < Capacity; i++)
            {
                var go = new GameObject("Efecto reutilizable", typeof(MeshFilter), typeof(MeshRenderer)); go.transform.SetParent(parent);
                go.GetComponent<MeshFilter>().sharedMesh = mesh; var renderer = go.GetComponent<MeshRenderer>(); renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
                nodes[i] = go.transform; renderers[i] = renderer; go.SetActive(false);
            }
        }
        public void Show(Vector3 at, Color color, float radius = 1)
        {
            for (int i = 0; i < Capacity; i++)
            {
                if (life[i] > 0) continue;
                life[i] = .32f; sizes[i] = radius; nodes[i].position = at; nodes[i].localScale = Vector3.one * .1f;
                block.SetColor("_BaseColor", color * 1.35f); renderers[i].SetPropertyBlock(block); nodes[i].gameObject.SetActive(true); return;
            }
        }
        public void Tick(float dt)
        {
            for (int i = 0; i < Capacity; i++)
            {
                if (life[i] <= 0) continue;
                life[i] -= dt; nodes[i].localScale = Vector3.one * (sizes[i] * (1 - life[i] / .4f));
                if (life[i] <= 0) nodes[i].gameObject.SetActive(false);
            }
        }
        public void Reset() { for (int i = 0; i < Capacity; i++) { life[i] = 0; nodes[i].gameObject.SetActive(false); } }
        public void Dispose() { Object.Destroy(mesh); }
        private static Mesh RingMesh()
        {
            const int segments = 16; var vertices = new Vector3[segments * 2]; var triangles = new int[segments * 6];
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2 / segments; Vector3 v = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                vertices[i * 2] = v; vertices[i * 2 + 1] = v * .8f; int next = ((i + 1) % segments) * 2, t = i * 6;
                triangles[t] = i * 2; triangles[t + 1] = i * 2 + 1; triangles[t + 2] = next;
                triangles[t + 3] = next; triangles[t + 4] = i * 2 + 1; triangles[t + 5] = next + 1;
            }
            var mesh = new Mesh { name = "Anillo de aviso" }; mesh.vertices = vertices; mesh.triangles = triangles; mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;
        }
    }
}
