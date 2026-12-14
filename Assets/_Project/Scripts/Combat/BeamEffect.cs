using UnityEngine;

namespace RobotSurvivor.Prototype
{
    [RequireComponent(typeof(LineRenderer))]
    public sealed class BeamEffect : MonoBehaviour
    {
        private const int PointCount = 7;
        private LineRenderer line;
        private GameSession session;
        private float remaining;
        private MaterialPropertyBlock tint;

        private void Awake()
        {
            line = GetComponent<LineRenderer>();
            tint = new MaterialPropertyBlock();
            line.positionCount = PointCount;
        }

        public void Show(GameSession owner, Vector3 from, Vector3 to)
        { Show(owner,from,to,VoxelPalette.Coil,.08f,.14f,true); }
        public void Show(GameSession owner, Vector3 from, Vector3 to, Color color, float width, float duration, bool jagged)
        {
            session = owner;
            line.startWidth = line.endWidth = width;
            tint.SetColor("_BaseColor",color*2.4f); line.SetPropertyBlock(tint);
            Vector3 axis = (to - from).normalized;
            Vector3 side = Vector3.Cross(axis, Vector3.up).normalized;
            if (side.sqrMagnitude < .01f) side = Vector3.right;
            float amplitude = jagged ? Mathf.Min(.38f, Vector3.Distance(from, to) * .1f) : 0;
            line.SetPosition(0, from);
            for (int i = 1; i < PointCount - 1; i++)
            {
                Vector3 point = Vector3.Lerp(from, to, i / (float)(PointCount - 1));
                point += side * ((i % 2 == 0 ? 1 : -1) * amplitude);
                point += Vector3.up * (i % 3 - 1) * amplitude * .4f;
                line.SetPosition(i, point);
            }
            line.SetPosition(PointCount - 1, to);
            remaining = duration;
        }

        private void Update()
        {
            if (session == null || !session.IsPlaying) return;
            remaining -= Time.deltaTime;
            if (remaining <= 0) session.ReturnBeam(this);
        }
    }
}

