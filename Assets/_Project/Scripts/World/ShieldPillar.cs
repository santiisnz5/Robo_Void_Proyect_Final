using UnityEngine;

namespace RobotSurvivor.Prototype
{
    public sealed class ShieldPillar : MonoBehaviour
    {
        public const float ChannelSeconds = 20;
        public const float Radius = 11;
        public float Progress { get; private set; }
        public bool Disabled => Progress >= ChannelSeconds;
        public RewardPillar Reward { get; private set; }
        private Renderer tower, zone;
        private MaterialPropertyBlock block;
        private PillarOrbit orbit;
        internal void Configure(Renderer body, Renderer area, RewardPillar reward, PillarOrbit proximityOrbit)
        {
            block = new MaterialPropertyBlock();
            tower = body;
            zone = area;
            Reward = reward;
            orbit = proximityOrbit;
            ResetForRun();
        }
        internal void SetTerrain(VoxelTerrain terrain) => orbit.SetTerrain(terrain);

        public void ResetForRun()
        {
            Progress = 0;
            orbit.Hide();
            ApplyAppearance();
            Reward.ResetForRun();
        }
        public bool Contains(Vector3 point) => Mathf.Abs(point.y - transform.position.y) < 1 && StageWorld.InZone(point, transform.position, Radius);
        public bool Tick(Vector3 player, float dt)
        {
            bool inside = Contains(player);
            orbit.Tick(inside && !Reward.Used);
            if (Disabled || dt <= 0) return false;
            if (!inside) { Progress = 0; return false; }
            Progress = Mathf.Min(ChannelSeconds, Progress + dt);
            if (!Disabled) return false;
            ApplyAppearance(); return true;
        }
        private void ApplyAppearance()
        {
            block.Clear();
            block.SetFloat("_EmissionStrength", Disabled ? 0 : 2.5f);
            block.SetColor("_BaseColor", Disabled ? new Color(.28f, .31f, .36f) : Color.white);
            tower.SetPropertyBlock(block);
            Color color = Disabled ? (Color)VoxelPalette.Uncommon : VoxelPalette.PortalVortex;
            block.Clear(); block.SetColor("_BaseColor", color);
            zone.SetPropertyBlock(block);
            orbit.SetColor(color);
        }
    }
}
