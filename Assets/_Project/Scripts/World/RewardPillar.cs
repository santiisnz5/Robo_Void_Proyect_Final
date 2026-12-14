using UnityEngine;

namespace RobotSurvivor.Prototype
{
    public enum PillarRewardKind { Upgrade, Item, Repair, Experience }

    public readonly struct PillarReward
    {
        public PillarRewardKind Kind { get; }
        public UpgradeChoice Upgrade { get; }
        public int Amount { get; }

        internal PillarReward(UpgradeChoice upgrade)
        {
            Kind = PillarRewardKind.Upgrade;
            Upgrade = upgrade;
            Amount = 0;
        }

        internal PillarReward(PillarRewardKind kind, int amount = 0)
        {
            Kind = kind;
            Amount = amount;
            Upgrade = default;
        }
    }

    public sealed class RewardPillar : MonoBehaviour
    {
        public static readonly Color32 Accent = new Color32(255, 214, 81, 255);
        public const float Radius = 6f;
        public const float ChannelSeconds = 10;
        internal const float RepairFraction = .4f;
        private ShieldPillar shield;
        private Transform core;
        private Renderer body, zone;
        private MeshFilter zoneMesh;
        private PillarOrbit orbit;
        private MaterialPropertyBlock zoneColor;
        private Vector3 coreRest;
        internal PillarReward[] Offers { get; set; }
        public bool Used { get; private set; }
        public float Progress { get; private set; }
        internal bool Available => isActiveAndEnabled && !Used && (shield == null || shield.Disabled);
        public bool Ready => Available && (shield != null || Progress >= ChannelSeconds);

        internal static RewardPillar Create(VoxelArtSet art, Mesh model, Mesh crystal, Mesh orbitMesh,
            Transform parent, string title, Material steel)
        {
            var shell = art.Place(title, model, parent, Vector3.zero, 14);
            var collider = shell.AddComponent<BoxCollider>();
            collider.center = new Vector3(0, .8f, 0);
            collider.size = new Vector3(1.15f, 1.6f, 1.15f);
            var pillar = shell.AddComponent<RewardPillar>();
            pillar.body = shell.GetComponent<Renderer>();
            pillar.body.sharedMaterial = steel;
            var area = art.Place("Área de recompensa", null, shell.transform, Vector3.zero);
            pillar.zone = area.GetComponent<Renderer>();
            pillar.zone.sharedMaterial = art.effects;
            pillar.zoneMesh = area.GetComponent<MeshFilter>();
            pillar.zoneColor = new MaterialPropertyBlock();
            pillar.orbit = new PillarOrbit(art, orbitMesh, shell.transform, Radius);
            pillar.AddCore(art, crystal, Vector3.up * 2.56f);
            return pillar;
        }

        internal static RewardPillar AttachToShield(VoxelArtSet art, Mesh crystal, ShieldPillar shield)
        {
            var pillar = shield.gameObject.AddComponent<RewardPillar>();
            pillar.shield = shield;
            pillar.AddCore(art, crystal, Vector3.up * 12.35f);
            pillar.core.gameObject.SetActive(false);
            return pillar;
        }

        private void AddCore(VoxelArtSet art, Mesh mesh, Vector3 rest)
        {
            coreRest = rest;
            core = art.Place("Cristal de recompensa", mesh, transform, rest, 14).transform;
        }

        internal void SetSite(VoxelTerrain terrain, Vector3 site)
        {
            transform.localPosition = site;
            if (zoneMesh.sharedMesh != null) Destroy(zoneMesh.sharedMesh);
            zoneMesh.sharedMesh = terrain.Marker("Perímetro de recompensa", site, Radius, true, localToCenter: true);
            orbit.SetTerrain(terrain);
        }

        internal bool Contains(Vector3 player) => shield == null
            ? StageWorld.InZone(player, transform.position, Radius)
            : shield.Contains(player);

        internal bool CanReach(Vector3 player) => Ready && Contains(player);

        internal void TickZone(Vector3 player, float deltaTime)
        {
            bool inside = isActiveAndEnabled && Contains(player);
            if (Available && !Ready)
            {
                Progress = inside ? Mathf.Min(ChannelSeconds, Progress + deltaTime) : 0;
                if (Ready) TintZone(VoxelPalette.Uncommon);
            }
            orbit.Tick(Available && inside);
        }

        private void TintZone(Color color)
        {
            zoneColor.SetColor("_BaseColor", color);
            zone.SetPropertyBlock(zoneColor);
            orbit.SetColor(color);
        }

        internal void ResetForRun()
        {
            Offers = null;
            Used = false;
            Progress = 0;
            if (body != null) body.SetPropertyBlock(null);
            if (zone != null)
            {
                TintZone(Accent);
                zone.enabled = true;
                orbit.Hide();
            }
            core.localPosition = coreRest;
            core.localRotation = Quaternion.identity;
            core.gameObject.SetActive(shield == null || shield.Disabled);
        }

        internal void Claim()
        {
            Used = true;
            core.gameObject.SetActive(false);
            if (zone != null) zone.enabled = false;
            orbit?.Hide();
            if (body == null) return;
            var dim = new MaterialPropertyBlock();
            dim.SetFloat("_EmissionStrength", 0);
            dim.SetColor("_BaseColor", new Color(.56f, .60f, .65f));
            body.SetPropertyBlock(dim);
        }

        internal void Tick(float time)
        {
            bool visible = Available;
            if (core.gameObject.activeSelf != visible) core.gameObject.SetActive(visible);
            if (!visible) return;
            core.localPosition = coreRest + Vector3.up * (.16f * Mathf.Sin(time * 2.7f));
            core.localRotation = Quaternion.Euler(0, time * 48, 0);
        }

        private void OnDestroy()
        {
            if (zoneMesh != null && zoneMesh.sharedMesh != null) Destroy(zoneMesh.sharedMesh);
        }

        internal static (Mesh body, Mesh core) BuildModels()
        {
            var body = new VoxelMeshBuilder(28, 38, 28);
            body.Box(0, 0, 0, 28, 3, 28, VoxelPalette.Wall);
            body.Box(2, 3, 2, 24, 3, 24, VoxelPalette.WallTrim);
            body.Box(6, 6, 6, 16, 23, 16, VoxelPalette.Joints);
            body.Box(4, 26, 4, 20, 5, 20, VoxelPalette.Metal);
            foreach (int face in new[] { 3, 24 })
            {
                body.Box(3, 4, face, 22, 2, 1, VoxelPalette.Joints);
                body.Box(face, 4, 3, 1, 2, 22, VoxelPalette.Joints);
                for (int notch = 6; notch < 23; notch += 4)
                {
                    body.Box(notch, 4, face, 2, 2, 1, VoxelPalette.Nut);
                    body.Box(face, 4, notch, 1, 2, 2, VoxelPalette.Nut);
                }
            }
            foreach (int face in new[] { 5, 22 })
            {
                body.Box(8, 9, face, 12, 15, 1, VoxelPalette.Wall);
                body.Box(face, 9, 8, 1, 15, 12, VoxelPalette.Wall);
                body.Box(8, 23, face, 12, 1, 1, VoxelPalette.WallTrim);
                body.Box(face, 23, 8, 1, 1, 12, VoxelPalette.WallTrim);
                for (int y = 10; y <= 21; y += 3)
                {
                    body.Box(9, y, face, 10, 1, 1, VoxelPalette.Joints);
                    body.Box(face, y, 9, 1, 1, 10, VoxelPalette.Joints);
                }
            }
            for (int x = 5; x <= 19; x += 14)
            for (int z = 5; z <= 19; z += 14)
            {
                body.Box(x, 6, z, 4, 21, 4, VoxelPalette.Metal);
                body.Box(x, 31, z, 4, 7, 4, VoxelPalette.WallTrim);
                body.Box(x + 1, 37, z + 1, 2, 1, 2, Accent, true);
            }
            body.Box(11, 10, 5, 6, 13, 1, Accent, true);
            body.Box(11, 10, 22, 6, 13, 1, Accent, true);
            body.Box(5, 10, 11, 1, 13, 6, Accent, true);
            body.Box(22, 10, 11, 1, 13, 6, Accent, true);

            var core = new VoxelMeshBuilder(14, 14, 14);
            for (int y = 0; y < 14; y++)
            {
                int margin = Mathf.Abs(y - 7) / 2;
                core.Box(margin, y, margin, 14 - 2 * margin, 1, 14 - 2 * margin,
                    y >= 9 ? VoxelPalette.Panels : Accent, true);
            }
            return (body.Build("Pilar de recompensa", new Vector3(14, 0, 14) * VoxelMeshBuilder.Unit),
                core.Build("Cristal de recompensa", Vector3.one * (7 * VoxelMeshBuilder.Unit)));
        }
    }
}
