using UnityEngine;

namespace RobotSurvivor.Prototype
{
    public sealed class StageWorld
    {
        public sealed class Arena
        {
            public GameObject Root;
            internal GameObject Geometry;
            public StageDefinition Definition;
            public VoxelTerrain Terrain;
            public ArenaBox[] Obstacles;
            public ChaseGrid Navigation;
            public ArenaLayout Layout;
            public MapExploration Exploration;
            public FactoryEnvironment Factory;
            public FinalArenaEnvironment Final;
            public ArenaBox[] StaticObstacles;
            public Vector3 Spawn;
            public ComputerTerminal[] Computers;
            public BeaconTower[] Beacons;
            public ScrapPile[] ScrapPiles;
            public RewardPillar[] RewardPillars;
            public Transform Portal, Vortex, PortalCore, Defense;
            public GuardianPortal Gate;
            internal GuardianPortal ArrivalGate;
            internal Transform ArrivalPortal, ArrivalVortex, ArrivalCore;
            public MeshFilter DefenseRing;
            public MeshFilter[] HazardMeshes;
            public Renderer[] Hazards;
            public int[] HazardStates;
        }

        private readonly Arena[] arenas = new Arena[CampaignProgress.StageCount];
        private readonly VoxelArtSet art;
        private readonly IndustrialFloor industrialFloor;
        private readonly ScrapVoxelModels scrapModels = new ScrapVoxelModels();
        private readonly Mesh rewardPillarBody, rewardPillarCore;
        private readonly Mesh beaconStructure, beaconLights;
        private readonly Mesh proximityOrbit, pillarOrbitSegment;
        private readonly PortalVoxelModels portalModels = new PortalVoxelModels();
        private readonly Transform parent;
        private readonly Light sun;
        private readonly Color daylight;
        private readonly float daylightIntensity;
        private readonly Color originalFog;
        private Color CurrentDaylight => Current?.Factory?.IsThemed == true ? Color.Lerp(daylight,Current.Factory.Accent,.28f) : daylight;
        private readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        private float nextHazardHit;
        private System.Random placementRandom = new System.Random();
        private int runSeed;
        private bool diagnostic = true;
        public Arena Current { get; private set; }

        public StageWorld(VoxelArtSet art, Transform owner)
        {
            this.art = art;
            industrialFloor = new IndustrialFloor(art.surface);
            (rewardPillarBody, rewardPillarCore) = RewardPillar.BuildModels();
            (beaconStructure, beaconLights) = BeaconTower.BuildModels();
            proximityOrbit = ProximityOrbit.BuildMesh();
            pillarOrbitSegment = PillarOrbit.BuildMesh();
            parent = owner;
            sun = RenderSettings.sun;
            originalFog = RenderSettings.fogColor;
            if (sun != null) { daylight = sun.color; daylightIntensity = sun.intensity; }
        }

        public void Build(int index, StageDefinition data)
        {
            var root = new GameObject($"Fase {index + 1} · {data.title}");
            root.transform.SetParent(parent, false);
            root.SetActive(false);
            bool finalArena = index == CampaignProgress.StageCount - 1;
            Material steel = industrialFloor.StructureForStage(index);
            var arena = new Arena
            {
                Root = root, Definition = data,
                Computers = new ComputerTerminal[ArenaLayout.TerminalCapacity(finalArena)],
                Beacons = finalArena ? System.Array.Empty<BeaconTower>() : new BeaconTower[ObjectiveTracker.BeaconCount],
                ScrapPiles = new ScrapPile[ArenaLayout.ScrapCapacity(finalArena)],
                RewardPillars = new RewardPillar[ArenaLayout.RewardPillarCapacity(index)]
            };

            for (int i = 0; i < arena.Computers.Length; i++)
            {
                arena.Computers[i] = ComputerTerminal.Create(art, root.transform, steel);
                arena.Computers[i].name = $"Computadora {i + 1}";
            }
            for (int i = 0; i < arena.Beacons.Length; i++)
                arena.Beacons[i] = BeaconTower.Create(art, beaconStructure, beaconLights, proximityOrbit, root.transform, i, steel);
            for (int i = 0; i < arena.ScrapPiles.Length; i++)
                arena.ScrapPiles[i] = ScrapPile.Create(art, scrapModels, root.transform, steel);
            for (int i = 0; i < arena.RewardPillars.Length; i++)
                arena.RewardPillars[i] = RewardPillar.Create(art, rewardPillarBody, rewardPillarCore, pillarOrbitSegment,
                    root.transform, $"Pilar de recompensa {i + 1}", steel);

            Color accent = GuardianPortal.StageAccent(index);
            arena.Gate = new GuardianPortal(art, portalModels, root.transform,
                finalArena ? "Portal de escape" : "Puerta del guardián", accent, false);
            (arena.Portal, arena.Vortex, arena.PortalCore) = (arena.Gate.Root, arena.Gate.Vortex, arena.Gate.Core);
            if (index > 0)
            {
                arena.ArrivalGate = new GuardianPortal(art, portalModels, root.transform, "Portal de llegada", accent, true);
                (arena.ArrivalPortal, arena.ArrivalVortex, arena.ArrivalCore) =
                    (arena.ArrivalGate.Root, arena.ArrivalGate.Vortex, arena.ArrivalGate.Core);
                arena.ArrivalPortal.gameObject.SetActive(false);
            }
            if (!finalArena)
            {
                arena.Defense = art.Place("Generador", art.generator, root.transform, Vector3.zero, 14).transform;
                arena.DefenseRing = art.Place("Zona de defensa", null, root.transform, Vector3.zero).GetComponent<MeshFilter>();
            }
            arena.Hazards = new Renderer[data.hazardCount];
            arena.HazardStates = new int[data.hazardCount];
            arena.HazardMeshes = new MeshFilter[data.hazardCount];
            for (int i = 0; i < data.hazardCount; i++)
            {
                var plate = art.Place($"Placa eléctrica {i + 1}", null, root.transform, Vector3.zero);
                arena.Hazards[i] = plate.GetComponent<Renderer>();
                arena.HazardMeshes[i] = plate.GetComponent<MeshFilter>();
            }
            arenas[index] = arena;
        }

        private void BuildGeometry(Arena arena, int index)
        {
            bool finalArena = index == CampaignProgress.StageCount - 1;
            bool expanded = !diagnostic && !finalArena;
            var data = arena.Definition;
            int baseSeed = data.terrainSeed != 0 ? data.terrainSeed : 6517 + index * 479;
            var random = new System.Random(unchecked((expanded ? runSeed : 0) ^ baseSeed ^ ((index + 1) * 73856093)));
            int terrainSeed = expanded ? random.Next() : baseSeed;
            Vector3 start = finalArena ? data.spawn : Spread(data.spawn);
            Quaternion layoutRotation = Quaternion.identity;
            if (expanded)
            {
                float angle = (float)random.NextDouble() * Mathf.PI * 2;
                float distance = 24 + (float)random.NextDouble() * 60;
                start += new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * distance;
                layoutRotation = Quaternion.Euler(0, random.Next(4) * 90, 0);
            }
            Color32? radarHue = index == 1 ? VoxelPalette.PortalVortex : index == 2 ? VoxelPalette.FactoryRed : (Color32?)null;
            int normalWidth = index switch { 0 => 300, 1 => 350, _ => VoxelTerrain.Span };
            arena.Terrain = new VoxelTerrain(terrainSeed, start, radarHue, finalArena, expanded, normalWidth);
            var terrain = arena.Terrain;
            Material floor = industrialFloor.ForStage(index);
            Material panels = industrialFloor.PanelsForStage(index);
            if (arena.Exploration == null || arena.Exploration.Width != terrain.Width)
            {
                arena.Exploration?.Dispose();
                arena.Exploration = new MapExploration(terrain.Width);
            }
            arena.Spawn = terrain.Ground(start.x, start.z) + Vector3.up * .05f;
            arena.Geometry = new GameObject("Geometría del sector");
            Transform geometry = arena.Geometry.transform;
            geometry.SetParent(arena.Root.transform, false);
            if (!finalArena)
            {
                arena.Factory = new FactoryEnvironment(art, terrain, geometry, industrialFloor, index,
                    index == 1 ? FactoryTheme.Violet : index == 2 ? FactoryTheme.Red : FactoryTheme.Steel);
                if (arena.Factory.IsThemed)
                {
                    Material steel = industrialFloor.StructureForStage(index);
                    foreach (var renderer in arena.Root.GetComponentsInChildren<MeshRenderer>(true))
                        if (renderer.sharedMaterial != steel && renderer.sharedMaterial != art.effects)
                            renderer.sharedMaterial = arena.Factory.SurfaceMaterial;
                }
            }

            float edge = terrain.Extent - 1, span = terrain.Width;
            const float boundaryHeight = 12, boundaryThickness = 2;
            Wall(geometry, "Límite norte", new Vector3(0, boundaryHeight / 2, edge), new Vector3(span, boundaryHeight, boundaryThickness), panels);
            Wall(geometry, "Límite sur", new Vector3(0, boundaryHeight / 2, -edge), new Vector3(span, boundaryHeight, boundaryThickness), panels);
            Wall(geometry, "Límite este", new Vector3(edge, boundaryHeight / 2, 0), new Vector3(boundaryThickness, boundaryHeight, span), panels);
            Wall(geometry, "Límite oeste", new Vector3(-edge, boundaryHeight / 2, 0), new Vector3(boundaryThickness, boundaryHeight, span), panels);

            var obstacles = new System.Collections.Generic.List<ArenaBox>();
            for (int i = 0; i < data.obstacles.Length; i++)
            {
                var source = data.obstacles[i];
                Vector3 point = finalArena ? source.position : Spread(source.position);
                Vector3 size = source.size;
                if (expanded)
                {
                    point = layoutRotation * (point * 2) + new Vector3(random.Next(-9, 10), 0, random.Next(-9, 10));
                    if (Mathf.Abs((layoutRotation * Vector3.forward).x) > .5f)
                        size = new Vector3(size.z, size.y, size.x);
                    if ((point - start).sqrMagnitude < 29 * 29 || Mathf.Abs(point.x) + size.x * .5f > edge - 6 ||
                        Mathf.Abs(point.z) + size.z * .5f > edge - 6) continue;
                }
                AddCover(geometry, terrain, point, size, i, obstacles, panels);
            }

            if (finalArena) arena.Final = new FinalArenaEnvironment(art, geometry, terrain, obstacles, rewardPillarCore, pillarOrbitSegment,
                industrialFloor.StructureForStage(index));
            else arena.Factory.Build(obstacles, random, start, expanded);
            arena.StaticObstacles = arena.Obstacles = obstacles.ToArray();
            terrain.Build(art, geometry, floor);
        }

        private void AddCover(Transform geometry, VoxelTerrain terrain, Vector3 point, Vector3 size, int index,
            System.Collections.Generic.List<ArenaBox> obstacles, Material panels)
        {
            float low = float.MaxValue, high = float.MinValue;
            for (int z = -1; z <= 1; z++)
            for (int x = -1; x <= 1; x++)
            {
                float ground = terrain.Surface(point.x + x * size.x * .5f, point.z + z * size.z * .5f);
                low = Mathf.Min(low, ground);
                high = Mathf.Max(high, ground);
            }
            size.y += high - low + .25f;
            point.y = low - .25f + size.y * .5f;
            obstacles.Add(new ArenaBox { position = point, size = size });
            Wall(geometry, $"Cobertura {index + 1}", point, size, panels);
        }

        private static Vector3 Spread(Vector3 position)
        {
            Vector3 horizontal = new Vector3(position.x, 0, position.z);
            return horizontal + horizontal.normalized * (Mathf.Max(0, horizontal.magnitude - 14) * 1.15f);
        }

        private void Wall(Transform root, string name, Vector3 position, Vector3 size, Material panels)
        {
            var wall = art.Place(name, art.wall, root, position, 8);
            var renderer = wall.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = panels;
            renderer.receiveShadows = true;
            wall.transform.localScale = size;
            wall.AddComponent<BoxCollider>().size = Vector3.one;
        }

        public void ResetRun(bool useDiagnosticLayout = false)
        {
            bool changedMode = diagnostic != useDiagnosticLayout;
            diagnostic = useDiagnosticLayout;
            runSeed = Random.Range(0, int.MaxValue);
            placementRandom = new System.Random(runSeed);
            for (int i = 0; i < arenas.Length; i++)
            {
                var arena = arenas[i];
                arena.Layout = null;
                arena.Exploration?.Reset();
                arena.Final?.ResetForRun();
                if (i < CampaignProgress.StageCount - 1 && (!diagnostic || changedMode)) ReleaseGeometry(arena);
            }
        }

        private static void ReleaseGeometry(Arena arena)
        {
            if (arena.Geometry != null)
            {
                arena.Geometry.SetActive(false);
                Object.Destroy(arena.Geometry);
                arena.Geometry = null;
            }
            arena.Terrain?.Dispose();
            arena.Terrain = null;
            arena.Factory?.Dispose();
            arena.Factory = null;
            arena.Navigation = null;
        }

        public void Activate(int index, bool reroll = true)
        {
            for (int i = 0; i < arenas.Length; i++)
                if (i != index) arenas[i].Root.SetActive(false);
            Current = arenas[index];
            if (Current.Geometry == null)
            {
                Current.Root.SetActive(false);
                BuildGeometry(Current, index);
            }
            Current.Root.SetActive(true);
            nextHazardHit = 0;
            ApplySectorLight();

            if (reroll || Current.Layout == null || Current.Navigation == null)
            {
                Current.Exploration.Reset();
                Current.Obstacles = Current.StaticObstacles;
                Current.Navigation = new ChaseGrid(Current.Obstacles, Current.Terrain.Extent);
                Current.Navigation.Rebuild(Current.Spawn);
                Current.Layout = new ArenaLayout(Current.Terrain, Current.Navigation, Current.Obstacles, Current.Spawn,
                    Current.Hazards.Length, placementRandom, Current.Final != null, Current.RewardPillars.Length);
                ApplyLayout();
            }

            for (int i = 0; i < Current.HazardStates.Length; i++) Current.HazardStates[i] = -1;
            foreach (var computer in Current.Computers) computer.ResetForRun();
            foreach (var pillar in Current.RewardPillars) pillar.ResetForRun();
            foreach (var beacon in Current.Beacons) beacon.ResetForRun();
            SetPortal(false);
            CloseArrivalPortal();
        }

        private void ApplyLayout()
        {
            var layout = Current.Layout;
            var obstacles = new System.Collections.Generic.List<ArenaBox>(Current.StaticObstacles);
            Current.Final?.ApplyLayout(layout, Current.Terrain, obstacles);
            for (int i = 0; i < layout.Beacons.Length; i++)
                obstacles.Add(Current.Beacons[i].PlaceAt(layout.Beacons[i]));
            Current.Obstacles = obstacles.ToArray();
            Current.Navigation = new ChaseGrid(Current.Obstacles, Current.Terrain.Extent);
            for (int i = 0; i < Current.Computers.Length; i++)
            {
                var computer = Current.Computers[i];
                bool placed = i < layout.Terminals.Length;
                if (placed) computer.transform.localPosition = layout.Terminals[i];
                computer.gameObject.SetActive(placed);
            }
            Current.Portal.SetLocalPositionAndRotation(layout.Portal, Quaternion.identity);
            PlaceScrap(layout.ScrapSites);
            for (int i = 0; i < Current.RewardPillars.Length; i++)
            {
                var pillar = Current.RewardPillars[i];
                bool placed = i < layout.RewardPillars.Length;
                if (placed) pillar.SetSite(Current.Terrain, layout.RewardPillars[i]);
                pillar.gameObject.SetActive(placed);
            }
            if (Current.Defense != null)
            {
                Current.Defense.localPosition = layout.Defense;
                ReplaceMesh(Current.DefenseRing, Current.Terrain.Marker("Perímetro de defensa", layout.Defense, 4, true));
            }
            for (int i = 0; i < Current.HazardMeshes.Length; i++)
                ReplaceMesh(Current.HazardMeshes[i], Current.Terrain.Marker("Superficie eléctrica", layout.Hazards[i], 3, false));
            Current.Navigation.SetTerminals(Current.Computers);
            Current.Navigation.Rebuild(Current.Spawn);
        }

        private void PlaceScrap(Vector3[] sites)
        {
            const int rewardCount = 4;
            var rewards = new ScrapReward[sites.Length];
            for (int i = 0; i < rewards.Length; i++) rewards[i] = (ScrapReward)(i % rewardCount);
            for (int i = rewards.Length - 1; i > 0; i--)
            {
                int j = placementRandom.Next(i + 1);
                (rewards[i], rewards[j]) = (rewards[j], rewards[i]);
            }
            for (int i = 0; i < Current.ScrapPiles.Length; i++)
            {
                var pile = Current.ScrapPiles[i];
                if (i >= sites.Length) { pile.gameObject.SetActive(false); continue; }
                Vector3 point = sites[i];
                point.y = Current.Terrain.Surface(point.x, point.z);
                pile.Prepare(point, placementRandom.Next(360), rewards[i], scrapModels);
            }
        }

        private static void ReplaceMesh(MeshFilter filter, Mesh mesh)
        {
            if (filter == null) return;
            if (filter.sharedMesh != null) Object.Destroy(filter.sharedMesh);
            filter.sharedMesh = mesh;
        }

        public void SetPortal(bool open) => SetPortalState(open ? PortalState.Open : PortalState.Dormant);

        public void SetPortalState(PortalState state) => Current.Gate.SetState(state, Time.time);

        internal (Vector3 start, Vector3 heading) OpenArrivalPortal(ThirdPersonMotor player)
        {
            Vector3 end = Current.Spawn;
            var terrain = Current.Terrain;
            for (int i = 0; i < 8; i++)
            {
                Vector3 heading = Quaternion.Euler(0, 45 * i, 0) * Vector3.forward;
                Vector3 center = end - heading * 2.9f;
                Vector3 start = center - heading * .75f;
                center = terrain.Ground(center.x, center.z);
                start = terrain.Ground(start.x, start.z) + Vector3.up * .05f;
                if (!ArenaLayout.ClearsObstacles(center, 2.5f, Current.Obstacles) ||
                    terrain.Relief(center, 2.5f) > .8f || !player.CanWalkPortalPath(start, end)) continue;
                ShowArrivalPortal(center, heading);
                return (start, heading);
            }
            // The stage spawn stays usable if the surrounding paths are occupied.
            ShowArrivalPortal(end - Vector3.up * .05f, Vector3.forward);
            return (end, Vector3.forward);
        }

        private void ShowArrivalPortal(Vector3 center, Vector3 heading)
        {
            Current.ArrivalPortal.SetPositionAndRotation(center, Quaternion.LookRotation(heading));
            Current.ArrivalPortal.localScale = Vector3.one;
            Current.ArrivalPortal.gameObject.SetActive(true);
        }

        internal void CloseArrivalPortal()
        {
            if (Current?.ArrivalPortal != null) Current.ArrivalPortal.gameObject.SetActive(false);
        }

        internal void AnimatePortal(bool arriving, float seconds, float intensity)
        {
            Transform vortex = arriving ? Current.ArrivalVortex : Current.Vortex;
            Transform core = arriving ? Current.ArrivalCore : Current.PortalCore;
            vortex.localRotation = Quaternion.Euler(0, 0, seconds * (arriving ? -240 : 250));
            vortex.localScale = Vector3.one * Mathf.Lerp(.4f, 1.15f, intensity);
            core.localScale = Vector3.one * Mathf.Lerp(.4f, 1.6f, intensity);
        }

        public void Tick(GameSession session)
        {
            float time = (float)session.Campaign.StageSeconds;
            Current.Final?.Tick(session,Time.deltaTime);
            Vector3 playerPosition = session.Player.transform.position;
            foreach (var beacon in Current.Beacons) beacon.TickOrbit(playerPosition);
            foreach (var pillar in Current.RewardPillars)
            {
                pillar.TickZone(playerPosition, Time.deltaTime);
                pillar.Tick(time);
            }
            foreach (var pile in Current.ScrapPiles)
                if (pile.HasPickup) pile.Tick(session, Time.deltaTime);
            if (session.Campaign.Overloaded && sun != null)
            {
                float pulse = .5f + .5f * Mathf.Sin(time * 3.5f);
                sun.color = Color.Lerp(CurrentDaylight, VoxelPalette.Overload, .10f + .17f * pulse);
                sun.intensity = daylightIntensity * (.93f + .07f * pulse);
            }
            var campaign = session.Campaign;
            Current.Gate.SetState(campaign.PortalReady ? PortalState.Open :
                campaign.BossActive ? PortalState.Sealed : PortalState.Dormant, Time.time);
            Current.Gate.Animate(Time.time);
            for (int i = 0; i < Current.Hazards.Length; i++)
            {
                float phase = (time + i * 2.4f) % 9;
                int state = phase >= 7 ? 2 : phase >= 5 ? 1 : 0;
                if (Current.HazardStates[i] != state)
                {
                    Current.HazardStates[i] = state;
                    block.SetColor("_BaseColor", state == 2 ? (Color)VoxelPalette.Overload : state == 1 ? VoxelPalette.Elite : Color.white);
                    Current.Hazards[i].SetPropertyBlock(block);
                }
                if (state == 2 && time >= nextHazardHit && InZone(session.Player.transform.position, Current.Layout.Hazards[i], 3))
                {
                    nextHazardHit = time + .7f;
                    session.ReceiveGroundDamage(18 + session.Campaign.StageIndex * 4);
                }
            }
        }

        public static bool InZone(Vector3 point, Vector3 center, float radius)
        {
            Vector3 d = point - center;
            return d.x * d.x + d.z * d.z <= radius * radius;
        }

        private void RestoreLight()
        {
            RenderSettings.fogColor = originalFog;
            if (sun == null) return;
            sun.color = daylight;
            sun.intensity = daylightIntensity;
        }
        private void ApplySectorLight()
        {
            RestoreLight();
            if (sun != null) sun.color = CurrentDaylight;
            if (Current.Factory?.IsThemed == true)
                RenderSettings.fogColor = Color.Lerp(originalFog,Current.Factory.IsRed ? VoxelPalette.FactoryRedFog : VoxelPalette.PortalFrame,.65f);
        }

        public void Dispose()
        {
            RestoreLight();
            scrapModels.Dispose();
            portalModels.Dispose();
            industrialFloor.Dispose();
            Object.Destroy(rewardPillarBody);
            Object.Destroy(rewardPillarCore);
            Object.Destroy(beaconStructure);
            Object.Destroy(beaconLights);
            Object.Destroy(proximityOrbit);
            Object.Destroy(pillarOrbitSegment);
            foreach (var arena in arenas)
            {
                if (arena == null) continue;
                ReplaceMesh(arena.DefenseRing, null);
                foreach (var filter in arena.HazardMeshes) ReplaceMesh(filter, null);
                ReleaseGeometry(arena);
                arena.Exploration?.Dispose();
                arena.Final?.Dispose();
            }
        }
    }
}

