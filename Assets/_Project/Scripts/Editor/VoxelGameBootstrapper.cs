using System;
using System.Collections.Generic;
using System.IO;
using RobotSurvivor.Prototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace RobotSurvivor.EditorTools
{
    public static class VoxelGameBootstrapper
    {
        private const string Project = "Assets/_Project";
        private const string Generated = Project + "/Voxel";
        public const string ScenePath = Project + "/Scenes/02_VoxelRoguelike.unity";

        [MenuItem("Tools/Setup Complete Voxel Roguelike")]
        public static void Setup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Detén Play antes de preparar el juego.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            ConfigureLayers();
            ConfigureInput();
            ConfigureRendering();
            EnsureFolder(Generated + "/Resources");
            EnsureFolder(Generated + "/Meshes");
            EnsureFolder(Generated + "/Materials");
            EnsureFolder(Generated + "/Data");
            EnsureFolder(Generated + "/Prefabs");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            VoxelArtSet art = BuildArt();
            var settings = CopyDefaults<PrototypeSettings>("PrototypeSettings");
            var catalog = CopyDefaults<GameCatalog>("GameCatalog");
            RegisterWeapons(catalog);
            var stages = CopyDefaults<StageCatalog>("StageCatalog");
            ConfigureSecondFactory(stages);
            ConfigureThirdFactory(stages);
            ConfigureFinalArena(stages);
            string error = catalog.ValidateCatalog() ?? stages.ValidateCatalog();
            if (error != null) throw new InvalidOperationException(error);
            BuildScene(scene, art, settings, catalog, stages);
            AssetDatabase.SaveAssets();
            Debug.Log("VOXEL_ROGUELIKE_SETUP_PASS · " + ScenePath);
        }

        [MenuItem("Tools/Update Voxel Player")]
        public static void UpdatePlayer()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Deten Play antes de actualizar el personaje.");
            var art = Required<VoxelArtSet>(Generated + "/Resources/RobotSurvivorVoxelArt.asset");
            BuildPlayerArt(art);
            Player(art);
            EditorUtility.SetDirty(art);
            AssetDatabase.SaveAssets();
            Debug.Log("VOXEL_PLAYER_UPDATE_PASS");
        }
        [MenuItem("Tools/Update Violet Factory Stage")]
        public static void UpdateVioletFactory()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Detén Play antes de actualizar la fase 2.");
            foreach (string path in new[] { Project+"/Data/StageCatalog.asset",Generated+"/Data/StageCatalog.asset" })
                ConfigureSecondFactory(Required<StageCatalog>(path));
            AssetDatabase.SaveAssets();
            Debug.Log("VIOLET_FACTORY_UPDATE_PASS · Fase 2: misma fábrica y relieve, ambiente violeta");
        }
        private static void ConfigureSecondFactory(StageCatalog catalog)
        { ConfigureFactoryVariant(catalog,1,"Fábrica violeta","Explora la fábrica violeta, localiza las balizas y usa la maquinaria como cobertura."); }
        [MenuItem("Tools/Update Red Factory Stage")]
        public static void UpdateRedFactory()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Detén Play antes de actualizar la fase 3.");
            foreach (string path in new[] { Project+"/Data/StageCatalog.asset",Generated+"/Data/StageCatalog.asset" })
                ConfigureThirdFactory(Required<StageCatalog>(path));
            AssetDatabase.SaveAssets();
            Debug.Log("RED_FACTORY_UPDATE_PASS · Fase 3: misma fábrica y relieve, ambiente rojo");
        }
        private static void ConfigureThirdFactory(StageCatalog catalog)
        { ConfigureFactoryVariant(catalog,2,"Fábrica roja","Explora la fábrica roja, localiza las balizas y usa la maquinaria como cobertura."); }
        [MenuItem("Tools/Update Final Shield Arena")]
        public static void UpdateFinalArena()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Detén Play antes de actualizar la fase 4.");
            foreach (string path in new[] { Project+"/Data/StageCatalog.asset",Generated+"/Data/StageCatalog.asset" })
                ConfigureFinalArena(Required<StageCatalog>(path));
            AssetDatabase.SaveAssets();
            Debug.Log("FINAL_SHIELD_ARENA_UPDATE_PASS");
        }
        private static void ConfigureFinalArena(StageCatalog catalog)
        {
            var stage = catalog.stages[3];
            stage.title = "Ruinas del núcleo";
            stage.briefing = "Sube a las cuatro cimas y permanece 20 segundos en el círculo de cada pilar para retirar el escudo.";
            stage.spawn = new Vector3(0,.05f,-30);
            stage.obstacles = Array.Empty<ArenaBox>(); stage.hazardCount = 0;
            EditorUtility.SetDirty(catalog);
        }
        private static void ConfigureFactoryVariant(StageCatalog catalog, int index, string title, string briefing)
        {
            string error = catalog.ValidateCatalog();
            if (error != null) throw new InvalidOperationException(error);
            var first = catalog.stages[0]; var second = catalog.stages[index];
            second.title = title;
            second.briefing = briefing;
            second.spawn = first.spawn;
            second.terrainSeed = first.terrainSeed != 0 ? first.terrainSeed : 6517;
            second.hazardCount = first.hazardCount;
            second.obstacles = new ArenaBox[first.obstacles.Length];
            for (int i = 0; i < first.obstacles.Length; i++)
                second.obstacles[i] = new ArenaBox { position = first.obstacles[i].position, size = first.obstacles[i].size };
            EditorUtility.SetDirty(catalog);
        }
        [MenuItem("Tools/Update Voxel Arsenal")]
        public static void UpdateWeapons()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Detén Play antes de actualizar las armas.");
            var art = Required<VoxelArtSet>(Generated+"/Resources/RobotSurvivorVoxelArt.asset");
            BuildWeaponArt(art);
            foreach (string path in new[] { Project+"/Data/GameCatalog.asset",Generated+"/Data/GameCatalog.asset" })
                RegisterWeapons(Required<GameCatalog>(path));
            foreach (string path in new[] { Project+"/Data/PrototypeSettings.asset",Generated+"/Data/PrototypeSettings.asset" })
            {
                var config = Required<PrototypeSettings>(path);
                config.beamPoolSize = 128; config.weaponActorPoolSize = 256;
                EditorUtility.SetDirty(config);
            }
            Player(art); EditorUtility.SetDirty(art); AssetDatabase.SaveAssets();
            Debug.Log($"VOXEL_ARSENAL_UPDATE_PASS · {GameCatalog.WeaponTypeCount} armas, cuatro sockets, nivel 8");
        }
        private static void RegisterWeapons(GameCatalog catalog)
        {
            var defaults = ArsenalCatalog.Create();
            bool migratingOriginalWeapons = catalog.weapons != null && catalog.weapons.Length <= (int)WeaponId.RicochetDisc;
            if (catalog.weapons != null)
                for (int i = 0; i < Mathf.Min(catalog.weapons.Length,defaults.Length); i++)
                {
                    var existing = catalog.weapons[i];
                    if (existing == null || (int)existing.id != i) continue;
                    existing.maxLevel = 8;
                    if (string.IsNullOrWhiteSpace(existing.projectileSynergy)) existing.projectileSynergy = defaults[i].projectileSynergy;
                    if (string.IsNullOrWhiteSpace(existing.attackRateSynergy)) existing.attackRateSynergy = defaults[i].attackRateSynergy;
                    if (migratingOriginalWeapons && i == (int)WeaponId.ElectricCoil) { existing.projectiles = 1; existing.description = defaults[i].description; }
                    defaults[i] = existing;
                }
            catalog.weapons = defaults; EditorUtility.SetDirty(catalog);
        }
        private static void BuildWeaponArt(VoxelArtSet art)
        {
            art.weaponMounts = new Mesh[GameCatalog.WeaponTypeCount];
            art.weaponProjectiles = new Mesh[GameCatalog.WeaponTypeCount];
            art.weaponImpacts = new Mesh[GameCatalog.WeaponTypeCount];
            foreach (WeaponId id in Enum.GetValues(typeof(WeaponId)))
            {
                art.weaponMounts[(int)id] = MeshAsset(ArsenalVoxelModels.Mount(id),"Mount"+id);
                art.weaponImpacts[(int)id] = MeshAsset(ArsenalVoxelModels.Fragment(id),"Impact"+id);
                art.weaponProjectiles[(int)id] = id == WeaponId.NutGun ? art.nut : id == WeaponId.HomingMissiles ? art.missile :
                    id == WeaponId.OrbitalSaw ? art.blade : MeshAsset(ArsenalVoxelModels.Projectile(id),"Projectile"+id);
            }
            art.acidPuddle = MeshAsset(ArsenalVoxelModels.Puddle(),"AcidPuddle");
        }

        [MenuItem("Tools/Update Voxel Enemies")]
        public static void UpdateEnemies()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Deten Play antes de actualizar los enemigos.");
            var art = Required<VoxelArtSet>(Generated + "/Resources/RobotSurvivorVoxelArt.asset");
            BuildEnemyArt(art);
            Enemy(art);
            EditorUtility.SetDirty(art);
            AssetDatabase.SaveAssets();
            Debug.Log("VOXEL_ENEMIES_UPDATE_PASS");
        }

        [MenuItem("Tools/Update Voxel Computers")]
        public static void UpdateComputers()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Deten Play antes de actualizar las computadoras.");
            var art = Required<VoxelArtSet>(Generated + "/Resources/RobotSurvivorVoxelArt.asset");
            BuildComputerArt(art);
            EditorUtility.SetDirty(art);
            AssetDatabase.SaveAssets();
            Debug.Log("VOXEL_COMPUTERS_UPDATE_PASS");
        }

        private static void ConfigureInput()
        {
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            var input = settings.FindProperty("activeInputHandler");
            // Gameplay uses Input System actions. The runtime IMGUI menu also requires legacy events.
            input.intValue = 2;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureRendering()
        {
            if (GraphicsSettings.defaultRenderPipeline is not UniversalRenderPipelineAsset)
                throw new InvalidOperationException("El proyecto debe tener Universal Render Pipeline activo.");
            foreach (string name in new[] { "PC_RPAsset", "Mobile_RPAsset" })
            {
                var pipeline = Required<UniversalRenderPipelineAsset>($"{Project}/Settings/Rendering/{name}.asset");
                var serialized = new SerializedObject(pipeline);
                serialized.FindProperty("m_SupportsHDR").boolValue = true;
                serialized.FindProperty("m_AdditionalLightsRenderingMode").intValue = 1;
                serialized.FindProperty("m_AdditionalLightsPerObjectLimit").intValue = 4;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void ConfigureLayers()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("layers");
            foreach (var layer in new[] { (8, "Obstacle"), (9, "Ground"), (10, "Enemy"), (11, "Player"), (12, "Pickup"), (13, "Projectile"), (14, "Interactable") })
            {
                var slot = layers.GetArrayElementAtIndex(layer.Item1);
                if (!string.IsNullOrEmpty(slot.stringValue) && slot.stringValue != layer.Item2 && !(layer.Item1 == 8 && slot.stringValue == "WorldObstacle"))
                    throw new InvalidOperationException($"La capa {layer.Item1} está ocupada por {slot.stringValue}.");
                int existing = LayerMask.NameToLayer(layer.Item2);
                if (existing >= 0 && existing != layer.Item1) throw new InvalidOperationException($"La capa {layer.Item2} ya existe en {existing}.");
                slot.stringValue = layer.Item2;
            }
            tagManager.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static T Required<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new InvalidOperationException("Falta el recurso " + path);
            return asset;
        }

        private static T SaveAsset<T>(T value, string path) where T : Object
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing == null) { AssetDatabase.CreateAsset(value, path); return value; }
            EditorUtility.CopySerialized(value, existing);
            Object.DestroyImmediate(value);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        private static T CopyDefaults<T>(string name) where T : ScriptableObject
        {
            string path = $"{Generated}/Data/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            var defaults = Object.Instantiate(Required<T>($"{Project}/Data/{name}.asset"));
            defaults.name = name;
            return SaveAsset(defaults, path);
        }

        private static Mesh MeshAsset(Mesh mesh, string name) => SaveAsset(mesh, $"{Generated}/Meshes/{name}.asset");

        private static VoxelArtSet BuildArt()
        {
            var art = ScriptableObject.CreateInstance<VoxelArtSet>();
            art.name = "RobotSurvivorVoxelArt";
            art.surface = SaveAsset(new Material(Required<Shader>(Project + "/Scripts/VoxelEngine/VoxelSurface.shader"))
                { name = "Voxel · Simple Lit", enableInstancing = true }, Generated + "/Materials/VoxelSurface.mat");
            var glowShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (glowShader == null) throw new InvalidOperationException("Universal Render Pipeline no está disponible.");
            var effects = new Material(glowShader) { name = "Descargas HDR", enableInstancing = true };
            effects.SetColor("_BaseColor", (Color)VoxelPalette.Coil * 2.4f);
            art.effects = SaveAsset(effects, Generated + "/Materials/VoxelEffects.mat");
            art.floor = MeshAsset(VoxelModels.FloorMesh(), "Floor");
            art.wall = MeshAsset(VoxelModels.WallMesh(), "Wall");
            BuildPlayerArt(art);
            art.nut = MeshAsset(VoxelModels.Projectile(false), "Nut");
            art.missile = MeshAsset(VoxelModels.Projectile(true), "Missile");
            art.blade = MeshAsset(VoxelModels.Blade(), "OrbitalBlade");
            art.crystal = MeshAsset(VoxelMeshBuilder.Crystal(VoxelPalette.Experience, "Cristal de experiencia"), "XP");
            art.enemyShot = MeshAsset(VoxelMeshBuilder.Crystal(VoxelPalette.EnemyCore, "Carga hostil"), "EnemyShot");
            BuildComputerArt(art);
            art.generator = MeshAsset(VoxelModels.Generator(), "Generator");
            art.beacon = art.generator;
            art.plate = MeshAsset(VoxelModels.Plate(), "Plate");
            art.portalFrame = MeshAsset(VoxelModels.PortalRing(true), "PortalFrame");
            art.vortex = MeshAsset(VoxelModels.PortalRing(false), "PortalVortex");
            art.portalCore = MeshAsset(VoxelMeshBuilder.Crystal(VoxelPalette.PortalCore, "Centro del portal"), "PortalCore");
            BuildEnemyArt(art);
            BuildWeaponArt(art);
            return SaveAsset(art, Generated + "/Resources/RobotSurvivorVoxelArt.asset");
        }

        private static void BuildPlayerArt(VoxelArtSet art)
        {
            art.robot = MeshAsset(VoxelModels.RobotBase(), "RobotBase");
            art.robotTorso = MeshAsset(VoxelModels.RobotUpper(), "RobotTorso");
            art.robotHead = MeshAsset(VoxelModels.RobotHead(), "RobotHead");
            art.robotShoulder = MeshAsset(VoxelModels.RobotShoulder(), "RobotShoulder");
            art.robotUpperArm = MeshAsset(VoxelModels.RobotUpperArm(), "RobotUpperArm");
            art.robotForearm = MeshAsset(VoxelModels.RobotForearm(), "RobotForearm");
            art.robotLeftHand = MeshAsset(VoxelModels.RobotHand(true), "RobotLeftHand");
            art.robotRightHand = MeshAsset(VoxelModels.RobotHand(false), "RobotRightHand");
            art.robotThigh = MeshAsset(VoxelModels.RobotThigh(), "RobotThigh");
            art.robotShin = MeshAsset(VoxelModels.RobotShin(), "RobotShin");
        }

        private static void BuildComputerArt(VoxelArtSet art)
        {
            var material = new Material(art.surface) { name = "Terminal industrial", enableInstancing = true };
            material.SetColor("_EmissionTint", new Color(.04f, 1, .01f));
            material.SetFloat("_EmissionStrength", 2.8f);
            art.terminalSurface = SaveAsset(material, Generated + "/Materials/TerminalSurface.mat");
            art.computer = MeshAsset(VoxelModels.TerminalBody(), "Terminal");
            art.screen = MeshAsset(VoxelModels.TerminalDisplay(), "Screen");
            SavePrefab(ComputerTerminal.Create(art, null).gameObject, "Terminal");
        }

        private static void BuildEnemyArt(VoxelArtSet art)
        {
            var material = new Material(art.surface) { name = "Blindaje enemigo", enableInstancing = true };
            material.SetColor("_EmissionTint", new Color(1, .04f, .025f));
            material.SetFloat("_EmissionStrength", 3.5f);
            art.enemySurface = SaveAsset(material, Generated + "/Materials/EnemySurface.mat");
            art.enemies = new Mesh[(int)EnemyKind.Swarm + 1];
            for (int i = 0; i < art.enemies.Length; i++)
            {
                var kind = (EnemyKind)i;
                art.enemies[i] = MeshAsset(VoxelModels.EnemyMesh(kind), "Enemy" + kind);
            }
            art.bossHull = art.enemies[(int)EnemyKind.Boss];
            art.bossTurret = MeshAsset(BossVoxelModels.Turret(), "BossTurret");
            art.bossCannons = MeshAsset(BossVoxelModels.Cannons(), "BossCannons");
            art.bossTrack = MeshAsset(BossVoxelModels.Track(), "BossTrack");
            art.droneFanHousing = MeshAsset(GunnerDroneVoxelModels.FanHousing(), "GunnerFanHousing");
            art.dronePropeller = MeshAsset(GunnerDroneVoxelModels.Propeller(), "GunnerPropeller");
            art.droneExhaust = MeshAsset(GunnerDroneVoxelModels.Exhaust(), "GunnerExhaust");
            art.enemyArm = MeshAsset(VoxelModels.EnemyArm(), "EnemyArm");
            art.enemyLeftForearm = MeshAsset(VoxelModels.EnemyForearm(true, false), "EnemyLeftForearm");
            art.enemyRightForearm = MeshAsset(VoxelModels.EnemyForearm(false, false), "EnemyRightForearm");
            art.enemyGunForearm = MeshAsset(VoxelModels.EnemyForearm(false, true), "EnemyGunForearm");
            art.enemyThigh = MeshAsset(VoxelModels.EnemyLeg(false), "EnemyThigh");
            art.enemyShin = MeshAsset(VoxelModels.EnemyLeg(true), "EnemyShin");
        }

        private static GameObject SavePrefab(GameObject root, string name)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, Generated + "/Prefabs/" + name + ".prefab");
            Object.DestroyImmediate(root);
            if (prefab == null) throw new InvalidOperationException("No se pudo guardar el prefab " + name);
            return prefab;
        }

        private static void Character(GameObject root)
        {
            var controller = root.GetComponent<CharacterController>();
            controller.center = Vector3.up;
            controller.height = 2;
            controller.radius = .45f;
            controller.minMoveDistance = 0;
        }

        private static GameObject Player(VoxelArtSet art)
        {
            var robot = new GameObject("Robot", typeof(CharacterController), typeof(Damageable), typeof(ThirdPersonMotor),
                typeof(AutoWeapon), typeof(RobotMounts), typeof(RobotLocomotion)) { layer = 11 };
            Character(robot);
            var visual = Joint("Robot articulado", robot.transform, Vector3.zero);
            art.Place("Cintura", art.robot, visual, Vector3.up * .9375f, 11);
            var torso = Joint("Torso", visual, Vector3.up * .875f);
            art.Place("Peto", art.robotTorso, torso, Vector3.zero, 11);
            art.Place("Casco", art.robotHead, torso, Vector3.up * .75f, 11);
            var hips = new Transform[2];
            var knees = new Transform[2];
            var shoulders = new Transform[2];
            var elbows = new Transform[2];
            for (int side = 0; side < 2; side++)
            {
                bool left = side == 0;
                string label = left ? "Izquierda" : "Derecha";
                float sign = left ? -1 : 1;
                hips[side] = Joint("Cadera " + label, visual, new Vector3(sign * .28125f, .9375f, 0));
                art.Place("Muslo " + label, art.robotThigh, hips[side], Vector3.zero, 11);
                knees[side] = Joint("Rodilla " + label, hips[side], Vector3.down * .5f);
                art.Place("Pierna y bota " + label, art.robotShin, knees[side], Vector3.zero, 11);
                shoulders[side] = Joint("Hombro " + label, torso, new Vector3(sign * .6875f, .8125f, 0));
                art.Place("Hombrera " + label, art.robotShoulder, shoulders[side], Vector3.zero, 11);
                art.Place("Brazo " + label, art.robotUpperArm, shoulders[side], Vector3.zero, 11);
                elbows[side] = Joint("Codo " + label, shoulders[side], Vector3.down * .4375f);
                art.Place("Antebrazo " + label, art.robotForearm, elbows[side], Vector3.zero, 11);
                art.Place("Mano " + label, left ? art.robotLeftHand : art.robotRightHand,
                    elbows[side], Vector3.down * .4375f, 11);
            }
            robot.GetComponent<RobotLocomotion>().Configure(torso, hips, knees, shoulders, elbows);
            var anchors = new Transform[4];
            var firePoints = new Transform[4];
            var offsets = new[] { new Vector3(-.32f, 1.43f, -.65f), new Vector3(.32f, 1.43f, -.65f),
                new Vector3(.32f, 1.82f, -.42f), new Vector3(-.32f, 1.82f, -.42f) };
            for (int i = 0; i < anchors.Length; i++)
            {
                anchors[i] = art.Place("Módulo " + (WeaponId)i, art.weaponMounts[i], torso, offsets[i] - torso.localPosition, 11).transform;
                anchors[i].localScale = Vector3.one * .4f;
                var socket = new GameObject("FirePoint " + (WeaponId)i);
                socket.transform.SetParent(anchors[i], false);
                // Keep the sockets within the collision body so no barrel starts inside cover.
                socket.transform.localPosition = anchors[i].InverseTransformPoint(
                    new Vector3(Mathf.Sign(offsets[i].x) * .20f, i < 2 ? 1.35f : 1.66f, i < 2 ? .16f : -.14f));
                firePoints[i] = socket.transform;
                anchors[i].gameObject.SetActive(i == 0);
            }
            robot.GetComponent<RobotMounts>().Configure(visual, anchors, firePoints);
            return SavePrefab(robot, "Robot");
        }

        private static Transform Joint(string name, Transform parent, Vector3 position, int layer = 11)
        {
            var joint = new GameObject(name) { layer = layer };
            joint.transform.SetParent(parent, false);
            joint.transform.localPosition = position;
            return joint.transform;
        }

        private static GameObject Enemy(VoxelArtSet art)
        {
            var root = new GameObject("Robot hostil", typeof(CharacterController), typeof(Damageable), typeof(EnemyController),
                typeof(EnemyVisual)) { layer = 10 };
            Character(root);
            var rig = Joint("Robot enemigo", root.transform, Vector3.zero, 10);
            rig.localScale = Vector3.one * .86f;
            var torso = Joint("Torso", rig, Vector3.up * .875f, 10);
            var body = art.Place("Blindaje y nucleo", art.enemies[0], torso, Vector3.zero, 10).GetComponent<MeshFilter>();
            var hips = new Transform[2];
            var knees = new Transform[2];
            var shoulders = new Transform[2];
            var elbows = new Transform[2];
            var forearms = new MeshFilter[2];
            for (int side = 0; side < 2; side++)
            {
                bool left = side == 0;
                float sign = left ? -1 : 1;
                string label = left ? "Izquierda" : "Derecha";
                hips[side] = Joint("Cadera " + label, rig, new Vector3(sign * .25f, .9375f, 0), 10);
                art.Place("Muslo " + label, art.enemyThigh, hips[side], Vector3.zero, 10);
                knees[side] = Joint("Rodilla " + label, hips[side], Vector3.down * .5f, 10);
                art.Place("Pierna " + label, art.enemyShin, knees[side], Vector3.zero, 10);
                shoulders[side] = Joint("Hombro " + label, torso, new Vector3(sign * .61f, .8125f, 0), 10);
                shoulders[side].localScale = new Vector3(.8f, 1, 1);
                art.Place("Brazo " + label, art.enemyArm, shoulders[side], Vector3.zero, 10);
                elbows[side] = Joint("Codo " + label, shoulders[side], Vector3.down * .4375f, 10);
                forearms[side] = art.Place("Antebrazo " + label, left ? art.enemyLeftForearm : art.enemyRightForearm,
                    elbows[side], Vector3.zero, 10).GetComponent<MeshFilter>();
            }
            root.GetComponent<RobotLocomotion>().Configure(torso, hips, knees, shoulders, elbows);
            root.GetComponent<EnemyVisual>().Configure(rig, body, forearms[0], forearms[1], hips, shoulders);
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>()) renderer.sharedMaterial = art.enemySurface;
            return SavePrefab(root, "Enemy");
        }

        private static void BuildScene(Scene scene, VoxelArtSet art, PrototypeSettings settings, GameCatalog catalog, StageCatalog stages)
        {
            var cameraObject = new GameObject("Cámara del robot", typeof(Camera), typeof(AudioListener), typeof(OrbitFollowCamera));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetPositionAndRotation(new Vector3(0, 6, -8), Quaternion.Euler(OrbitFollowCamera.DefaultPitch, 0, 0));
            var camera = cameraObject.GetComponent<Camera>();
            var nightFog = new Color(.078f, .118f, .188f);
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.backgroundColor = nightFog;
            camera.nearClipPlane = .12f; camera.farClipPlane = 125; camera.fieldOfView = 62; camera.allowHDR = true;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;

            var key = new GameObject("Luz principal", typeof(Light)).GetComponent<Light>();
            key.type = LightType.Directional; key.intensity = 1.05f;
            key.color = new Color(.77f, .86f, 1f);
            key.transform.rotation = Quaternion.Euler(50, -35, 0);
            RenderSettings.sun = key;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.25f, .31f, .41f);
            RenderSettings.skybox = Required<Material>(Project + "/Settings/Rendering/NightSky.mat");
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = nightFog; RenderSettings.fogDensity = .012f;

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "Bloom voxel";
            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(.85f); bloom.intensity.Override(.42f); bloom.scatter.Override(.58f);
            var existingProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(Generated + "/Data/VoxelBloom.asset");
            if (existingProfile == null)
            {
                AssetDatabase.CreateAsset(profile, Generated + "/Data/VoxelBloom.asset");
                AssetDatabase.AddObjectToAsset(bloom, profile);
            }
            else
            {
                if (!existingProfile.TryGet<Bloom>(out var existingBloom))
                {
                    existingBloom = existingProfile.Add<Bloom>(true);
                    AssetDatabase.AddObjectToAsset(existingBloom, existingProfile);
                }
                EditorUtility.CopySerialized(bloom, existingBloom);
                EditorUtility.SetDirty(existingBloom);
                Object.DestroyImmediate(bloom);
                Object.DestroyImmediate(profile);
                profile = existingProfile;
            }
            var volume = new GameObject("Postproceso global", typeof(Volume)).GetComponent<Volume>();
            volume.isGlobal = true; volume.sharedProfile = profile;

            var session = new GameObject("Robot Survivor · Sesión y HUD", typeof(GameSession), typeof(PrototypeHUD));
            var input = new SerializedObject(session.GetComponent<PrototypeInput>());
            Set(input, "controls", Required<InputActionAsset>(Project + "/Input/GameControls.inputactions"));
            input.ApplyModifiedPropertiesWithoutUndo();

            var projectile = art.Place("Proyectil", art.nut, null, Vector3.zero, 13);
            projectile.AddComponent<Projectile>();
            var xp = art.Place("Cristal XP", art.crystal, null, Vector3.zero, 12);
            xp.AddComponent<ExperiencePickup>();
            var fields = new SerializedObject(session.GetComponent<GameSession>());
            Set(fields, "settings", settings);
            Set(fields, "catalog", catalog);
            Set(fields, "stageCatalog", stages);
            Set(fields, "voxelArt", art);
            Set(fields, "playerPrefab", Player(art).GetComponent<ThirdPersonMotor>());
            Set(fields, "enemyPrefab", Enemy(art).GetComponent<EnemyController>());
            Set(fields, "projectilePrefab", SavePrefab(projectile, "Projectile").GetComponent<Projectile>());
            Set(fields, "experiencePrefab", SavePrefab(xp, "XP").GetComponent<ExperiencePickup>());
            Set(fields, "bladePrefab", SavePrefab(art.Place("Hoja orbital", art.blade, null, Vector3.zero, 13), "OrbitalBlade").transform);
            Set(fields, "electricMaterial", art.effects);
            Set(fields, "followCamera", cameraObject.GetComponent<OrbitFollowCamera>());
            fields.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new InvalidOperationException("No se pudo guardar " + ScenePath);
            var scenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
            foreach (var entry in EditorBuildSettings.scenes)
                if (entry.path != ScenePath) scenes.Add(new EditorBuildSettingsScene(entry.path, false));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void Set(SerializedObject target, string field, Object value)
        {
            var property = target.FindProperty(field);
            if (property == null) throw new InvalidOperationException("Campo de escena ausente: " + field);
            if (value == null) throw new InvalidOperationException("Recurso de escena ausente: " + field);
            property.objectReferenceValue = value;
        }
    }
}

