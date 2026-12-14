using UnityEngine;
using UnityEngine.Rendering;

namespace RobotSurvivor.Prototype
{
    internal sealed class KamikazeVisual
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly Vector3 AxlePosition = Vector3.up * KamikazeVoxelModels.WheelRadius;
        private readonly Transform root, wheel, chassis;
        internal Transform Root => root;
        private readonly Renderer reactor;
        private readonly LineRenderer warning;
        private readonly Vector3[] warningPoints = new Vector3[40];
        private readonly MaterialPropertyBlock tint = new MaterialPropertyBlock();
        private float rotation, pulseTime;

        internal KamikazeVisual(Transform parent, VoxelArtSet art, KamikazeVoxelModels models)
        {
            int layer = parent.gameObject.layer;
            root = new GameObject("Kamikaze monorrueda") { layer = layer }.transform;
            root.SetParent(parent, false);
            wheel = Place("Rueda central", models.Wheel, root, AxlePosition).transform;
            chassis = new GameObject("Chasis fijo") { layer = layer }.transform;
            chassis.SetParent(root, false);
            chassis.localPosition = AxlePosition;
            Place("Blindaje agrietado", models.Armor, chassis, Vector3.zero);
            reactor = Place("Núcleo carmesí", models.Reactor, chassis, Vector3.zero);

            var ring = new GameObject("Radio de detonación") { layer = layer };
            ring.transform.SetParent(root, false);
            warning = ring.AddComponent<LineRenderer>();
            warning.sharedMaterial = art.effects;
            warning.useWorldSpace = true;
            warning.loop = true;
            warning.positionCount = warningPoints.Length;
            warning.shadowCastingMode = ShadowCastingMode.Off;
            warning.receiveShadows = false;
            Reset();

            Renderer Place(string title, Mesh mesh, Transform holder, Vector3 point)
            {
                var renderer = art.Place(title, mesh, holder, point, layer).GetComponent<MeshRenderer>();
                renderer.sharedMaterial = art.enemySurface;
                return renderer;
            }
        }

        internal void SetVisible(bool visible)
        {
            root.gameObject.SetActive(visible);
            Reset();
        }

        internal void Reset()
        {
            rotation = pulseTime = 0;
            wheel.localRotation = chassis.localRotation = Quaternion.identity;
            warning.enabled = false;
            Tint(reactor, Color.white * 1.8f);
        }

        internal void Roll(Vector3 displacement, float dt)
        {
            pulseTime = Mathf.Repeat(pulseTime + dt, 4);
            float distance = new Vector2(displacement.x, displacement.z).magnitude;
            rotation = Mathf.Repeat(rotation + distance * Mathf.Rad2Deg / KamikazeVoxelModels.WheelRadius, 360f);
            wheel.localRotation = Quaternion.Euler(rotation, 0, 0);
            chassis.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(rotation * Mathf.Deg2Rad * 2f) * 4f);
            float pulse = .5f + .5f * Mathf.Sin(pulseTime * Mathf.PI * 4f);
            Tint(reactor, Color.white * (1.4f + 2.2f * pulse));
        }

        internal void ShowFuse(VoxelTerrain terrain, Vector3 center, float elapsed, float blastRadius)
        {
            if (!warning.enabled)
            {
                for (int i = 0; i < warningPoints.Length; i++)
                {
                    float angle = i * (2 * Mathf.PI / warningPoints.Length);
                    float x = center.x + blastRadius * Mathf.Cos(angle);
                    float z = center.z + blastRadius * Mathf.Sin(angle);
                    warningPoints[i] = new Vector3(x, terrain.Surface(x, z) + .10f, z);
                }
                warning.SetPositions(warningPoints);
                warning.enabled = true;
            }
            float flash = .5f + .5f * Mathf.Cos(elapsed * Mathf.PI * 22f);
            chassis.localRotation = Quaternion.Euler(0, 0, (flash - .5f) * 9f);
            Tint(reactor, Color.white * (.75f + 6.5f * flash));
            warning.startWidth = warning.endWidth = .12f + .11f * flash;
            Tint(warning, (Color)KamikazeVoxelModels.Crimson * (1.7f + 1.8f * flash));
        }

        private void Tint(Renderer renderer, Color color)
        {
            tint.SetColor(BaseColor, color);
            renderer.SetPropertyBlock(tint);
        }
    }
}
