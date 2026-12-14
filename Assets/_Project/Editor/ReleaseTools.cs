using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using RobotSurvivor.Prototype;

namespace RobotSurvivor.EditorTools
{
    public static class ReleaseTools
    {
        public const string ScenePath = VoxelGameBootstrapper.ScenePath;
        [MenuItem("Robot Survivor/Abrir juego completo", priority = 0)]
        public static void OpenGame()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
        }
        public static List<string> InspectProject()
        {
            var errors = new List<string>();
            foreach (string name in new[] { "PC_RPAsset", "Mobile_RPAsset" })
            {
                var pipeline = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/_Project/Settings/Rendering/"+name+".asset");
                if (pipeline == null) { errors.Add("Falta pipeline URP: "+name); continue; }
                var data = new SerializedObject(pipeline).FindProperty("m_RendererDataList");
                if (data == null || data.arraySize == 0 || data.GetArrayElementAtIndex(0).objectReferenceValue == null)
                    errors.Add("Falta Renderer de URP en "+name);
            }
            var config = AssetDatabase.LoadAssetAtPath<PrototypeSettings>("Assets/_Project/Voxel/Data/PrototypeSettings.asset");
            var catalog = AssetDatabase.LoadAssetAtPath<GameCatalog>("Assets/_Project/Voxel/Data/GameCatalog.asset");
            var stages = AssetDatabase.LoadAssetAtPath<StageCatalog>("Assets/_Project/Voxel/Data/StageCatalog.asset");
            var art = AssetDatabase.LoadAssetAtPath<VoxelArtSet>("Assets/_Project/Voxel/Resources/RobotSurvivorVoxelArt.asset");
            if (art == null || art.bossHull == null || art.bossTurret == null || art.bossCannons == null || art.bossTrack == null)
                errors.Add("Faltan las mallas del jefe tanque. Ejecuta Tools / Update Voxel Enemies.");
            if (art == null || art.droneFanHousing == null || art.dronePropeller == null || art.droneExhaust == null)
                errors.Add("Faltan las mallas del dron artillero. Ejecuta Tools / Update Voxel Enemies.");
            if (config == null) errors.Add("Faltan ajustes de juego.");
            if (catalog == null) errors.Add("Falta catalogo de armas e items."); else if (catalog.ValidateCatalog() != null) errors.Add(catalog.ValidateCatalog());
            if (stages == null) errors.Add("Faltan las cuatro fases."); else if (stages.ValidateCatalog() != null) errors.Add(stages.ValidateCatalog());
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null) errors.Add("Falta la escena de juego.");
            var playerSettings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            if (playerSettings.FindProperty("activeInputHandler").intValue != 2)
                errors.Add("Selecciona Both en Active Input Handling para activar los botones del menú y los controles de juego.");
            if (config != null && config.enemyProjectilePoolSize < 10) errors.Add("Reserva al menos diez proyectiles enemigos.");
            foreach (SoundCue cue in Enum.GetValues(typeof(SoundCue))) if (AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Resources/Audio/" + cue + ".wav") == null) errors.Add("Falta sonido: " + cue);
            foreach (string name in new[] { "HangarLoop", "NormalLoop", "OverloadLoop" }) if (AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Resources/Audio/" + name + ".wav") == null) errors.Add("Falta musica: " + name);
            foreach (var pair in new[] { (8, "Obstacle"), (9, "Ground"), (10, "Enemy"), (11, "Player"), (13, "Projectile"), (14, "Interactable") }) if (LayerMask.LayerToName(pair.Item1) != pair.Item2) errors.Add("Capa incorrecta: " + pair.Item2);
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path == ScenePath)
            {
                var session = UnityEngine.Object.FindAnyObjectByType<GameSession>();
                if (session == null) errors.Add("No hay GameSession.");
                else
                {
                    var fields = new SerializedObject(session);
                    foreach (string field in new[] { "settings", "catalog", "stageCatalog", "playerPrefab", "enemyPrefab", "projectilePrefab", "experiencePrefab", "bladePrefab", "electricMaterial", "followCamera", "voxelArt" })
                        if (fields.FindProperty(field).objectReferenceValue == null) errors.Add("Referencia vacia: " + field);
                }
                foreach (GameObject root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()) CheckMissingScripts(root, errors);
            }
#if !ENABLE_INPUT_SYSTEM
            errors.Add("Activa Input System Package (New) y reinicia el editor.");
#endif
            return errors;
        }
        private static void CheckMissingScripts(GameObject root, List<string> errors)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) > 0) errors.Add("Script ausente en: " + t.name);
        }
        [MenuItem("Robot Survivor/Verificar proyecto", priority = 1)]
        public static void Validate()
        {
            var errors = InspectProject(); string message = errors.Count == 0 ? "Referencias y catalogos correctos. Ejecuta tambien las pruebas de EditMode y PlayMode en Window / General / Test Runner." : string.Join("\n", errors);
            if (errors.Count == 0) Debug.Log(message); else Debug.LogError(message);
            EditorUtility.DisplayDialog("Verificacion del proyecto", message, "Cerrar");
        }
        public static void ValidateBatch()
        {
            EditorSceneManager.OpenScene(ScenePath); var errors = InspectProject();
            if (errors.Count > 0) throw new InvalidOperationException(string.Join("\n", errors));
            Debug.Log("ROBOT_SURVIVOR_VALIDATION_PASS");
        }
        [MenuItem("Robot Survivor/Crear ejecutable Windows", priority = 3)]
        public static void BuildWindows()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Deten Play antes de compilar.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ValidateBatch();
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
                throw new InvalidOperationException("Instala Windows Build Support en Unity Hub para 6000.5.10f1.");
            PlayerSettings.productName = "Robot Survivor"; PlayerSettings.companyName = "Robot Survivor Prototype";
            PlayerSettings.defaultScreenWidth = 1280; PlayerSettings.defaultScreenHeight = 720; PlayerSettings.resizableWindow = true;
            var scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }; EditorBuildSettings.scenes = scenes;
            string output = "Builds/Windows/RobotSurvivor.exe"; Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath }, locationPathName = output, target = BuildTarget.StandaloneWindows64, options = BuildOptions.None });
            if (report.summary.result != BuildResult.Succeeded) throw new InvalidOperationException("La compilacion fallo: " + report.summary.result + ". Revisa Console y el informe.");
            Debug.Log("Ejecutable creado: " + Path.GetFullPath(output));
        }
    }
}
