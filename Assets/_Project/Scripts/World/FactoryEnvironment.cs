using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RobotSurvivor.Prototype
{
    public enum FactoryTheme { Steel, Violet, Red }
    /// <summary>Shared factory geometry with independent green, violet and red palettes.</summary>
    public sealed class FactoryEnvironment : IDisposable
    {
        private readonly VoxelArtSet art;
        private readonly VoxelTerrain terrain;
        private readonly List<Mesh> meshes = new List<Mesh>();
        private readonly List<Vector3> structureSites = new List<Vector3>();
        private int lampCount;
        private readonly Mesh conveyor, crate, column, cabinet, wallDetails, beam;
        private readonly Material structureMaterial, panelMaterial;
        public Transform Root { get; }
        public Material FloorMaterial { get; }
        public Material SurfaceMaterial { get; }
        public FactoryTheme Theme { get; }
        public bool IsViolet => Theme == FactoryTheme.Violet;
        public bool IsRed => Theme == FactoryTheme.Red;
        public bool IsThemed => Theme != FactoryTheme.Steel;
        public Color32 Accent => IsRed ? VoxelPalette.FactoryRed : IsViolet ? VoxelPalette.PortalVortex : VoxelPalette.TerminalScreen;
        public int AssemblyLines { get; private set; }
        public IReadOnlyList<Vector3> StructureSites => structureSites;

        internal FactoryEnvironment(VoxelArtSet art, VoxelTerrain terrain, Transform parent, IndustrialFloor surfaces, int stage,
            FactoryTheme theme = FactoryTheme.Steel)
        {
            this.art = art;
            this.terrain = terrain;
            Theme = theme;
            string label = IsRed ? "roja · Fase 3" : IsViolet ? "violeta · Fase 2" : "de robots · Fase 1";
            Root = new GameObject("Fábrica " + label).transform;
            Root.SetParent(parent, false);
            SurfaceMaterial = IsThemed ? new Material(art.surface) { name = "Metal " + label, enableInstancing = true } : art.surface;
            FloorMaterial = surfaces.ForStage(stage);
            structureMaterial = surfaces.StructureForStage(stage);
            panelMaterial = surfaces.PanelsForStage(stage);
            if (IsThemed)
            {
                foreach (var material in new[] { SurfaceMaterial,FloorMaterial })
                { material.SetFloat("_EnvironmentTheme",1); material.SetColor("_EnvironmentHue",Accent); }
            }
            Color32 signal = IndustrialFloor.AccentForStage(stage);
            conveyor = Own(FactoryVoxelModels.Conveyor(signal));
            crate = Own(FactoryVoxelModels.Crate());
            column = Own(FactoryVoxelModels.Column(signal));
            cabinet = Own(FactoryVoxelModels.Cabinet(signal));
            wallDetails = Own(FactoryVoxelModels.WallDetails(signal));
            beam = Own(FactoryVoxelModels.Beam(signal));
        }

        private Mesh Own(Mesh mesh) { meshes.Add(mesh); return mesh; }

        public void Build(List<ArenaBox> obstacles, System.Random random, Vector3 spawn, bool expanded)
        {
            int partitions = obstacles.Count;
            float openingYaw = expanded ? random.Next(4) * 90 : 0;
            var opening = Quaternion.Euler(0, openingYaw, 0);
            Solid(conveyor, spawn + opening * new Vector3(-10, 0, -5), openingYaw, obstacles);
            Solid(conveyor, spawn + opening * new Vector3(10, 0, -5), openingYaw + 180, obstacles);
            AssemblyLines = 2;
            Lamp(spawn + opening * new Vector3(-10, 3.5f, -3));
            Lamp(spawn + opening * new Vector3(10, 3.5f, -3));
            if (expanded)
            {
                Substation(spawn + opening * new Vector3(14, 0, 8), openingYaw, obstacles);
                Depot(spawn + opening * new Vector3(-11, 0, 17), openingYaw + 90, obstacles);
                BuildDistricts(obstacles, random, spawn);
            }
            else BuildDiagnosticWorkshops(obstacles);

            DetailPartitions(obstacles, partitions);
            PlacePerimeter(obstacles);
        }

        private void BuildDiagnosticWorkshops(List<ArenaBox> obstacles)
        {
            var fixedRandom = new System.Random(17389);
            for (int z = -90; z <= 90; z += 36)
            for (int x = -90; x <= 90; x += 36)
            {
                if (fixedRandom.NextDouble() < .20) continue;
                Vector3 center = terrain.Ground(x, z);
                if (!ArenaLayout.ClearsObstacles(center, 14, obstacles) || terrain.Relief(center, 12) > 2.2f) continue;
                Workshop(center, 0, obstacles);
                structureSites.Add(center);
            }
        }

        private void BuildDistricts(List<ArenaBox> obstacles, System.Random random, Vector3 spawn)
        {
            const int spacing = 36;
            int limit = terrain.Extent - 26;
            int intervals = Mathf.Max(1, limit * 2 / spacing);
            float step = limit * 2f / intervals;
            for (int row = 0; row <= intervals; row++)
            for (int column = 0; column <= intervals; column++)
            {
                bool edge = row == 0 || row == intervals || column == 0 || column == intervals;
                if (!edge && random.NextDouble() < .12) continue;
                float x = -limit + column * step, z = -limit + row * step;
                int kind = random.Next(3);
                float footprint = kind == 0 ? 13 : 9;
                for (int tryIndex = 0; tryIndex < 8; tryIndex++)
                {
                    // Compact substations fit relief where a full workshop or depot cannot stand.
                    if (tryIndex == 4) { kind = 3; footprint = 5; }
                    float px = x + (float)random.NextDouble() * 16 - 8;
                    float pz = z + (float)random.NextDouble() * 16 - 8;
                    Vector3 center = terrain.Ground(px, pz);
                    if ((center - spawn).sqrMagnitude < 27 * 27 || terrain.Relief(center, footprint) > 2.7f ||
                        !ArenaLayout.ClearsObstacles(center, footprint + 2, obstacles)) continue;
                    float yaw = random.Next(4) * 90;
                    if (kind == 0) Workshop(center, yaw, obstacles);
                    else if (kind == 1) Depot(center, yaw, obstacles);
                    else if (kind == 2) Gantry(center, yaw, obstacles);
                    else Substation(center, yaw, obstacles);
                    structureSites.Add(center);
                    break;
                }
            }
            FillEmptyOutskirts(obstacles, random, spawn);
        }

        private void FillEmptyOutskirts(List<ArenaBox> obstacles, System.Random random, Vector3 spawn)
        {
            float outer = terrain.Extent * .6f;
            int occupied = 0;
            foreach (var site in structureSites)
                if (Mathf.Max(Mathf.Abs(site.x), Mathf.Abs(site.z)) > outer)
                    occupied |= 1 << ArenaLayout.Quadrant(site);

            int edge = terrain.Extent - 11;
            for (int quadrant = 0; quadrant < 4; quadrant++)
            {
                int flag = 1 << quadrant;
                if ((occupied & flag) != 0) continue;
                int signX = (quadrant & 1) == 0 ? -1 : 1;
                int signZ = (quadrant & 2) == 0 ? -1 : 1;
                int start = 10 + random.Next(5);
                for (int x = edge; x >= start && (occupied & flag) == 0; x -= 5)
                for (int z = edge; z >= start; z -= 5)
                {
                    if (Mathf.Max(x, z) <= outer) break;
                    Vector3 center = terrain.Ground(signX * x, signZ * z);
                    if ((center - spawn).sqrMagnitude < 27 * 27 ||
                        !ArenaLayout.ClearsObstacles(center, 7, obstacles) || terrain.Relief(center, 5) > 2.7f) continue;
                    Substation(center, random.Next(4) * 90, obstacles);
                    structureSites.Add(center);
                    occupied |= flag;
                    break;
                }
            }
        }

        private void DetailPartitions(List<ArenaBox> obstacles, int partitions)
        {
            // Reinforce the existing authored partitions without changing their collision footprints.
            for (int i = 0; i < partitions; i++)
            {
                var box = obstacles[i];
                if (box.size.y < 2.6f || Mathf.Min(box.size.x, box.size.z) > 4.1f) continue;
                bool alongX = box.size.x >= box.size.z;
                float length = alongX ? box.size.x : box.size.z;
                if (length < 4) continue;
                int panels = Mathf.Max(1, Mathf.FloorToInt(length / 4));
                for (int n = 0; n < panels; n++)
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 p = box.position;
                    p.y -= box.size.y * .5f;
                    float offset = (n - (panels - 1) * .5f) * 4;
                    if (alongX) { p.x += offset; p.z += side * (box.size.z * .5f + .01f); }
                    else { p.z += offset; p.x += side * (box.size.x * .5f + .01f); }
                    Place(wallDetails, p, alongX ? (side > 0 ? 0 : 180) : (side > 0 ? 90 : -90));
                }
            }
        }

        private void PlacePerimeter(List<ArenaBox> obstacles)
        {
            // Continuous workshop facades give the wide sector a readable industrial perimeter.
            float edge = terrain.Extent - 1.51f;
            for (int t = 12 - terrain.Extent; t <= terrain.Extent - 12; t += 12)
            {
                Place(wallDetails, terrain.Ground(t, edge) + Vector3.back * .02f, 180);
                Place(wallDetails, terrain.Ground(t, -edge) + Vector3.forward * .02f, 0);
                Place(wallDetails, terrain.Ground(edge, t) + Vector3.left * .02f, -90);
                Place(wallDetails, terrain.Ground(-edge, t) + Vector3.right * .02f, 90);
                if (t % 24 != 12 && t % 24 != -12) continue;
                Solid(column, new Vector3(t, 0, edge), 180, obstacles);
                Solid(column, new Vector3(t, 0, -edge), 0, obstacles);
                Solid(column, new Vector3(edge, 0, t), -90, obstacles);
                Solid(column, new Vector3(-edge, 0, t), 90, obstacles);
            }
        }

        private void Workshop(Vector3 center, float yaw, List<ArenaBox> obstacles)
        {
            var rotation = Quaternion.Euler(0, yaw, 0);
            Vector3 At(float x, float z) => center + rotation * new Vector3(x, 0, z);
            foreach (int side in new[] { -1, 1 })
            {
                float beltYaw = yaw + (side > 0 ? 180 : 0);
                Solid(conveyor, At(side * 4.5f, -6), beltYaw, obstacles);
                Solid(conveyor, At(side * 4.5f, 3), beltYaw, obstacles);
                var pillar = Solid(column, At(side * 8, 9), yaw, obstacles);
                pillar.transform.localScale = new Vector3(1, 1.25f, 1);
                obstacles[obstacles.Count - 1].position.y += .75f;
                obstacles[obstacles.Count - 1].size.y = 7.5f;
                Solid(cabinet, At(side * 6, 9), yaw + 180, obstacles);
                StackCrates(At(side * 8, -7), yaw, obstacles);
            }
            AssemblyLines += 4;
            Vector3 rear = Partition(At(0, 11), yaw, new Vector3(16, 7.5f, 1), obstacles);
            for (int x = -6; x <= 6; x += 4)
            {
                Place(wallDetails, rear + rotation * new Vector3(x, -2, -.51f), yaw + 180);
                Place(wallDetails, rear + rotation * new Vector3(x, -2, .51f), yaw);
                Place(wallDetails, rear + rotation * new Vector3(x, 1, -.51f), yaw + 180);
                Place(wallDetails, rear + rotation * new Vector3(x, 1, .51f), yaw);
            }

            Vector3 top = AddOverhead(At(0, 9), yaw, 7, 2);
            if ((AssemblyLines / 2) % 3 == 0) Lamp(top - Vector3.up);
        }

        private void Depot(Vector3 center, float yaw, List<ArenaBox> obstacles)
        {
            var rotation = Quaternion.Euler(0, yaw, 0);
            for (int side = -1; side <= 1; side += 2)
            {
                StackCrates(center + rotation * new Vector3(side * 4, 0, -3), yaw, obstacles);
                StackCrates(center + rotation * new Vector3(side * 4, 0, 1), yaw + 90, obstacles);
                Solid(cabinet, center + rotation * new Vector3(side * 5, 0, 4), yaw, obstacles);
            }
            Partition(center + rotation * Vector3.forward * 6, yaw, new Vector3(12, 2.6f, 1), obstacles);
        }

        private void Gantry(Vector3 center, float yaw, List<ArenaBox> obstacles)
        {
            var rotation = Quaternion.Euler(0, yaw, 0);
            for (int side = -1; side <= 1; side += 2)
            {
                Solid(column, center + rotation * Vector3.right * (side * 4), yaw, obstacles);
                Solid(crate, center + rotation * new Vector3(side * 4, 0, -4), yaw, obstacles);
            }
            Solid(cabinet, center + rotation * new Vector3(4, 0, 3), yaw + 180, obstacles);
            AddOverhead(center, yaw, 5.6f, 1);
        }

        private void Substation(Vector3 center, float yaw, List<ArenaBox> obstacles)
        {
            var rotation = Quaternion.Euler(0, yaw, 0);
            Solid(cabinet, center, yaw + 180, obstacles);
            Solid(column, center + rotation * new Vector3(-3, 0, 1.5f), yaw, obstacles);
            StackCrates(center + rotation * new Vector3(3, 0, -1), yaw, obstacles);
        }

        private void StackCrates(Vector3 position, float yaw, List<ArenaBox> obstacles)
        {
            var stack = Solid(crate, position, yaw, obstacles);
            var upper = Place(crate, stack.transform.localPosition + Vector3.up * 1.5f, yaw + 90);
            upper.name = "Contenedor apilado";
            var collider = stack.GetComponent<BoxCollider>();
            collider.size = new Vector3(1.5f, 3, 1.5f);
            collider.center = Vector3.up * 1.5f;
            obstacles[obstacles.Count - 1].size.y = 3;
            obstacles[obstacles.Count - 1].position.y = stack.transform.localPosition.y + 1.5f;
        }

        private Vector3 Partition(Vector3 position, float yaw, Vector3 size, List<ArenaBox> obstacles)
        {
            position.y = terrain.Surface(position.x, position.z) + size.y * .5f;
            var wall = Place(art.wall, position, yaw);
            wall.transform.localScale = size;
            wall.AddComponent<BoxCollider>().size = Vector3.one;
            obstacles.Add(new ArenaBox { position = position, size = Footprint(size, yaw) });
            return position;
        }

        private Vector3 AddOverhead(Vector3 position, float yaw, float height, float width)
        {
            position.y = terrain.Height(position.x, position.z) + height;
            var overhead = Place(beam, position, yaw);
            overhead.transform.localScale = new Vector3(width, 1, 1);
            var collider = overhead.AddComponent<BoxCollider>();
            collider.size = new Vector3(8, .5f, .5f);
            collider.center = Vector3.up * .25f;
            return position;
        }

        private void Lamp(Vector3 position)
        {
            if (lampCount >= 12) return;
            lampCount++;
            var light = new GameObject(IsRed ? "Luminaria roja de ensamblaje" : IsViolet ? "Luminaria violeta de ensamblaje" : "Luminaria verde de ensamblaje").AddComponent<Light>();
            light.transform.SetParent(Root, false);
            light.transform.localPosition = position;
            light.type = LightType.Point;
            light.color = Accent;
            light.intensity = 8.5f;
            light.range = 12;
            light.shadows = LightShadows.None;
            light.renderMode = LightRenderMode.ForcePixel;
        }

        private GameObject Solid(Mesh mesh, Vector3 position, float yaw, List<ArenaBox> obstacles)
        {
            position.y = terrain.Surface(position.x, position.z);
            var go = Place(mesh, position, yaw);
            Bounds bounds = mesh.bounds;
            var collider = go.AddComponent<BoxCollider>();
            collider.center = bounds.center;
            collider.size = bounds.size;
            obstacles.Add(new ArenaBox { position = position + Quaternion.Euler(0, yaw, 0) * bounds.center, size = Footprint(bounds.size, yaw) });
            return go;
        }

        private static Vector3 Footprint(Vector3 size, float yaw) =>
            Mathf.Abs(Mathf.DeltaAngle(yaw, 90)) < .1f || Mathf.Abs(Mathf.DeltaAngle(yaw, -90)) < .1f
                ? new Vector3(size.z, size.y, size.x) : size;

        private GameObject Place(Mesh mesh, Vector3 position, float yaw)
        {
            var go = art.Place(mesh.name, mesh, Root, position, 8);
            go.GetComponent<MeshRenderer>().sharedMaterial = mesh == art.wall ? panelMaterial : structureMaterial;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
            go.GetComponent<MeshRenderer>().receiveShadows = true;
            return go;
        }

        public void Dispose()
        {
            foreach (var mesh in meshes) UnityEngine.Object.Destroy(mesh);
            if (IsThemed) UnityEngine.Object.Destroy(SurfaceMaterial);
        }
    }
}
