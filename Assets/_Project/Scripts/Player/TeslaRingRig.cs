using System.Collections.Generic;
using UnityEngine;

namespace RobotSurvivor.Prototype
{
    // Decorative motion lives under the chassis root, outside the articulated joints.
    internal sealed class TeslaRingRig
    {
        private const float RingScale = .8f;
        private readonly GameObject display;
        private readonly List<(Transform ring, Vector3 origin, Vector3 angles, float spin, float phase)> rings =
            new List<(Transform, Vector3, Vector3, float, float)>(5);
        private float animationTime;

        public TeslaRingRig(VoxelArtSet art, RobotChassisMeshes meshes, Transform chassis)
        {
            display = new GameObject("Aros flotantes") { layer = chassis.gameObject.layer };
            display.transform.SetParent(chassis, false);
            Add(-21, 34, 3, 8, new Vector3(0, 12, 0), 110, .1f);
            Add(21, 17, 3, 7, new Vector3(52, -20, 0), -138, 1.2f);
            Add(-16, 18, 1, 4, new Vector3(78, 16, 0), 140, 2.1f);
            Add(-17, 12, 2, 4, new Vector3(85, -18, 0), -190, 2.7f);
            Add(16, 8, 1, 7, new Vector3(77, 15, 0), 102, 4.1f);
            Tick(0);

            void Add(int x, int y, int z, int radius, Vector3 angles, float spin, float phase)
            {
                var origin = new Vector3(x, y, z) * VoxelMeshBuilder.Unit;
                var ring = art.Place("Aro de energía", meshes.FloatingRing(radius), display.transform, origin, display.layer);
                ring.transform.localScale = Vector3.one * RingScale;
                rings.Add((ring.transform, origin, angles, spin, phase));
            }
        }

        public void SetVisible(bool visible) => display.SetActive(visible);

        public void Tick(float deltaTime)
        {
            animationTime += deltaTime;
            foreach (var item in rings)
            {
                float t = animationTime * 3.1f + item.phase;
                float sine = Mathf.Sin(t), cosine = Mathf.Cos(t);
                item.ring.localPosition = item.origin + new Vector3(cosine * .07f, sine * .10f, Mathf.Sin(t * .72f) * .05f);
                var tilt = item.angles + new Vector3(sine * 22, cosine * 24, 0);
                item.ring.localRotation = Quaternion.Euler(tilt) *
                    Quaternion.AngleAxis(animationTime * item.spin + item.phase * 40f, Vector3.forward);
            }
        }
    }
}
