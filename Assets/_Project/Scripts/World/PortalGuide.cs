using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RobotSurvivor.Prototype
{
    internal sealed class PortalGuide
    {
        internal static readonly Color Accent = new Color32(255, 202, 91, 255);
        private const int GroundSamples = 34;
        private readonly List<Vector3> route = new List<Vector3>();
        private readonly LineRenderer line;
        private Vector3 lastStart;
        private float nextRefresh;

        internal IReadOnlyList<Vector3> Route => route;

        internal PortalGuide(Transform parent, Material material)
        {
            var host = new GameObject("Guía hacia el portal");
            host.transform.SetParent(parent, false);
            line = host.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.widthMultiplier = .24f;
            line.numCornerVertices = 2;
            line.useWorldSpace = true;
            var tint = new MaterialPropertyBlock();
            tint.SetColor("_BaseColor", Accent * 1.75f);
            line.SetPropertyBlock(tint);
            line.enabled = false;
        }

        internal void Tick(StageWorld.Arena arena, Vector3 start)
        {
            Vector3 portal = arena.Layout.Portal;
            if (StageWorld.InZone(start, portal, 3))
            {
                Hide();
                return;
            }
            if (route.Count > 0 && Time.time < nextRefresh && (start - lastStart).sqrMagnitude < 2.25f) return;
            lastStart = start;
            nextRefresh = Time.time + .22f;
            if (!arena.Navigation.TraceRoute(start, portal, route))
            {
                route.Add(start);
                route.Add(portal);
                line.enabled = false;
                return;
            }

            line.positionCount = GroundSamples;
            int count = 0;
            for (int i = 1; i < route.Count && count < GroundSamples; i++)
            {
                Vector3 from = route[i - 1], to = route[i];
                float distance = Vector2.Distance(new Vector2(from.x, from.z), new Vector2(to.x, to.z));
                int steps = Mathf.CeilToInt(distance);
                for (int step = 1; step <= steps && count < GroundSamples; step++)
                {
                    if (count == 0) line.SetPosition(count++, OnFloor(arena.Terrain, from));
                    line.SetPosition(count++, OnFloor(arena.Terrain, Vector3.Lerp(from, to, (float)step / steps)));
                }
            }
            line.positionCount = count;
            line.enabled = count > 1;
        }

        private static Vector3 OnFloor(VoxelTerrain terrain, Vector3 point)
        {
            point.y = Mathf.Max(terrain.Height(point.x, point.z), terrain.Surface(point.x, point.z)) + .3f;
            return point;
        }

        internal void Hide()
        {
            route.Clear();
            line.enabled = false;
        }
    }
}
