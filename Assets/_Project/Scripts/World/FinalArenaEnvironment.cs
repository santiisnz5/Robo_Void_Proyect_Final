using System;
using System.Collections.Generic;
using UnityEngine;

namespace RobotSurvivor.Prototype
{
    public sealed class FinalArenaEnvironment : IDisposable
    {
        private readonly VoxelArtSet art;
        private readonly Transform root;
        private readonly Mesh pillarMesh, rubbleMesh, shieldMesh;
        private readonly Mesh[] rings = new Mesh[4];
        private readonly MeshFilter[] areas = new MeshFilter[4];
        private GameObject bossShield;
        private bool shieldAnnounced;
        public ShieldPillar[] Pillars { get; } = new ShieldPillar[4];
        public int DisabledCount
        {
            get { int count = 0; foreach (var pillar in Pillars) if (pillar.Disabled) count++; return count; }
        }
        public bool ShieldActive => DisabledCount < Pillars.Length;

        internal FinalArenaEnvironment(VoxelArtSet art, Transform parent, VoxelTerrain terrain, List<ArenaBox> obstacles,
            Mesh rewardCrystal, Mesh orbitMesh, Material structureMaterial)
        {
            this.art = art; root = new GameObject("Arena final · ruinas del núcleo").transform; root.SetParent(parent, false);
            pillarMesh = FinalArenaVoxelModels.Pillar(); rubbleMesh = FinalArenaVoxelModels.Rubble(); shieldMesh = FinalArenaVoxelModels.Shield();
            var random = new System.Random(84031);
            for (int side = 0; side < 4; side++)
            for (int n = 0; n < 12; n++)
            {
                float along = -14 + n % 4 * 8 + (float)random.NextDouble() * 4;
                float across = -7 + n / 4 * 6 + (float)random.NextDouble() * 3;
                Vector3 position = FinalArenaRelief.ScrapCenter(side);
                position += side < 2 ? new Vector3(along, 0, across) : new Vector3(across, 0, along);
                position.y = terrain.Surface(position.x, position.z) - .2f;
                float scale = .65f + (float)random.NextDouble() * .65f;
                var piece = art.Place("Restos en la ladera " + side + "/" + n, rubbleMesh, root, position, 8);
                piece.GetComponent<Renderer>().sharedMaterial = structureMaterial;
                piece.transform.localScale = Vector3.one * scale;
                piece.transform.localRotation = Quaternion.Euler(0, side < 2 ? 0 : 90, 0);
                var collider = piece.AddComponent<BoxCollider>(); collider.center = Vector3.up; collider.size = new Vector3(4, 2, 3);
                obstacles.Add(new ArenaBox { position = position + Vector3.up * scale, size = (side < 2 ? new Vector3(4, 2, 3) : new Vector3(3, 2, 4)) * scale });
            }
            for (int i = 0; i < Pillars.Length; i++)
            {
                var go = new GameObject("Pilar de escudo " + (i + 1)) { layer = 8 }; go.transform.SetParent(root, false);
                var body = art.Place("Columna de energía", pillarMesh, go.transform, Vector3.zero, 8); body.transform.localScale = Vector3.one * 1.5f;
                body.GetComponent<Renderer>().sharedMaterial = structureMaterial;
                var collider = go.AddComponent<BoxCollider>(); collider.center = Vector3.up * 6; collider.size = new Vector3(3, 12, 3);
                var zone = art.Place("Radio de pilar " + (i + 1), null, root, Vector3.zero);
                zone.GetComponent<Renderer>().sharedMaterial = art.effects;
                areas[i] = zone.GetComponent<MeshFilter>();
                Pillars[i] = go.AddComponent<ShieldPillar>();
                var reward = RewardPillar.AttachToShield(art, rewardCrystal, Pillars[i]);
                var orbit = new PillarOrbit(art, orbitMesh, go.transform, ShieldPillar.Radius);
                Pillars[i].Configure(body.GetComponent<Renderer>(), zone.GetComponent<Renderer>(), reward, orbit);
            }
        }

        public void ApplyLayout(ArenaLayout layout, VoxelTerrain terrain, List<ArenaBox> obstacles)
        {
            ResetForRun();
            for (int i = 0; i < Pillars.Length; i++)
            {
                Pillars[i].transform.localPosition = layout.ShieldPillars[i];
                Pillars[i].SetTerrain(terrain);
                if (rings[i] != null) UnityEngine.Object.Destroy(rings[i]);
                rings[i] = terrain.Marker("Área del pilar " + (i + 1), layout.ShieldPillars[i], ShieldPillar.Radius, true);
                areas[i].sharedMesh = rings[i];
                obstacles.Add(new ArenaBox { position = layout.ShieldPillars[i] + Vector3.up * 6, size = new Vector3(3, 12, 3) });
            }
        }
        public void ResetForRun()
        {
            foreach (var pillar in Pillars) pillar.ResetForRun();
            shieldAnnounced = false; AttachBoss(null);
        }
        public void AttachBoss(EnemyController boss)
        {
            if (bossShield != null) { bossShield.SetActive(false); UnityEngine.Object.Destroy(bossShield); }
            bossShield = boss != null ? art.Place("Escudo de los cuatro pilares", shieldMesh, boss.transform, Vector3.zero, 0) : null;
            if (boss != null) boss.Health.SetInvulnerable(ShieldActive);
        }
        public void Tick(GameSession session, float dt)
        {
            foreach (var pillar in Pillars)
            {
                if (pillar.Tick(session.Player.transform.position, dt))
                {
                    session.Notify($"PILAR DESACTIVADO · {DisabledCount}/4 · E para elegir recompensa", 3);
                    session.ShowEffect(pillar.transform.position + Vector3.up, VoxelPalette.Uncommon, 4);
                }
                pillar.Reward.Tick(session.Elapsed);
            }
            bool active = ShieldActive;
            if (session.Boss != null) session.Boss.Health.SetInvulnerable(active);
            if (bossShield != null) bossShield.SetActive(active && session.Boss != null);
            if (!active && !shieldAnnounced)
            {
                shieldAnnounced = true;
                session.Notify("ESCUDO DESACTIVADO · El guardián es vulnerable", 6);
            }
        }
        public void Dispose()
        {
            AttachBoss(null);
            foreach (var ring in rings) if (ring != null) UnityEngine.Object.Destroy(ring);
            UnityEngine.Object.Destroy(pillarMesh); UnityEngine.Object.Destroy(rubbleMesh); UnityEngine.Object.Destroy(shieldMesh);
        }
    }
}
