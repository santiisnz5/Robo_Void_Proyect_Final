using UnityEngine;

namespace RobotSurvivor.Prototype
{
    public sealed class BeaconTower : MonoBehaviour
    {
        public const float InteractionRange = 4.5f;
        private const float FoundationWidth = 2.75f;
        private const float ColumnHeight = 6f;
        private static readonly Vector3 ColumnSize = new Vector3(FoundationWidth, ColumnHeight, FoundationWidth);
        private MeshRenderer signal;
        private ProximityOrbit orbit;
        private MaterialPropertyBlock colorBlock;
        internal Vector3 Position => transform.position;

        internal static BeaconTower Create(VoxelArtSet art, Mesh structure, Mesh lights, Mesh orbitMesh,
            Transform parent, int index, Material steel)
        {
            var root = art.Place($"Baliza {index + 1} · Torre de enlace", structure, parent, Vector3.zero, 8);
            root.GetComponent<MeshRenderer>().sharedMaterial = steel;
            var collider = root.AddComponent<BoxCollider>();
            collider.size = ColumnSize;
            collider.center = Vector3.up * (ColumnHeight * .5f);

            var tower = root.AddComponent<BeaconTower>();
            tower.colorBlock = new MaterialPropertyBlock();
            tower.signal = art.Place("Luces de enlace", lights, root.transform, Vector3.zero).GetComponent<MeshRenderer>();
            tower.signal.sharedMaterial = art.effects;
            tower.orbit = new ProximityOrbit(art, orbitMesh, root.transform, 2.55f, 2.15f);
            return tower;
        }

        internal ArenaBox PlaceAt(Vector3 site)
        {
            transform.localPosition = site;
            return new ArenaBox { position = site + Vector3.up * (ColumnHeight * .5f), size = ColumnSize };
        }

        internal bool CanReach(Vector3 player) =>
            Mathf.Abs(player.y - Position.y) <= 1.8f && StageWorld.InZone(player, Position, InteractionRange);

        internal void TickOrbit(Vector3 player) => orbit.Tick(CanReach(player));

        internal void ResetForRun()
        {
            orbit.Hide();
            SetSignal(false);
        }

        internal static Color StatusColor(bool ready, bool active) =>
            active ? (Color)VoxelPalette.Uncommon : ready ? VoxelPalette.Visor : VoxelPalette.Robot;

        internal void SetSignal(bool ready, bool active = false)
        {
            Color color = StatusColor(ready, active);
            colorBlock.SetColor("_BaseColor", color * (ready || active ? 1.65f : 1.2f));
            signal.SetPropertyBlock(colorBlock);
            orbit.SetColor(color);
        }

        internal static (Mesh structure, Mesh lights) BuildModels()
        {
            const int width = 60, height = 116;
            var frame = new VoxelMeshBuilder(width, height, width);
            var glow = new VoxelMeshBuilder(width, height, width);
            Color32 steel = VoxelPalette.Wall, trim = VoxelPalette.WallTrim;
            Color32 dark = VoxelPalette.Joints, metal = VoxelPalette.Metal;
            frame.Box(0, 0, 4, 60, 6, 52, dark);
            frame.Box(4, 0, 0, 52, 6, 60, dark);
            frame.Box(4, 6, 4, 52, 3, 52, trim);
            frame.Box(8, 9, 8, 44, 8, 44, steel);
            frame.Box(14, 17, 14, 32, 42, 32, steel);
            frame.Box(18, 59, 18, 24, 13, 24, dark);
            frame.Box(12, 72, 12, 36, 4, 36, trim);
            frame.Box(18, 76, 18, 24, 14, 24, dark);
            frame.Box(12, 90, 12, 36, 4, 36, steel);
            frame.Box(15, 94, 15, 30, 3, 30, trim);
            frame.Box(27, 97, 27, 6, 16, 6, steel);
            glow.Box(27, 113, 27, 6, 3, 6, metal);

            foreach (int side in new[] { 9, 43 })
            {
                foreach (int corner in new[] { 9, 43 })
                {
                    frame.Box(side, 9, corner, 8, 55, 8, trim);
                    frame.Box(side + 1, 64, corner + 1, 6, 8, 6, steel);
                }
                frame.Box(20, 24, side, 20, 18, 8, dark);
                frame.Box(side, 24, 20, 8, 18, 20, dark);
                for (int i = 0; i < 4; i++)
                {
                    int y = 26 + i * 4;
                    frame.Box(22, y, side, 16, 1, 8, trim);
                    frame.Box(side, y, 22, 8, 1, 16, trim);
                }
            }
            foreach (int side in new[] { 7, 52 })
            {
                for (int stripe = 12; stripe < 48; stripe += 7)
                {
                    frame.Box(stripe, 11, side, 4, 5, 1, VoxelPalette.Nut);
                    frame.Box(side, 11, stripe, 1, 5, 4, VoxelPalette.Nut);
                }
                glow.Box(25, 45, side, 10, 11, 2, metal);
                glow.Box(side, 45, 25, 2, 11, 10, metal);
                frame.Box(24, 44, side + (side == 7 ? 2 : -5), 12, 13, 5, dark);
                frame.Box(side + (side == 7 ? 2 : -5), 44, 24, 5, 13, 12, dark);
            }
            foreach (int side in new[] { 15, 42 })
            {
                glow.Box(21, 78, side, 18, 10, 3, metal);
                glow.Box(side, 78, 21, 3, 10, 18, metal);
            }
            for (int band = 76; band < 91; band += 6)
            {
                frame.Box(16, band, 16, 28, 1, 28, steel);
            }

            Vector3 pivot = new Vector3(width * .5f, 4, width * .5f) * VoxelMeshBuilder.Unit;
            return (frame.Build("Torre de enlace industrial", pivot), glow.Build("Señal de la torre de enlace", pivot));
        }
    }
}
