using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using RobotSurvivor.Prototype;
namespace RobotSurvivor.EditorTools
{
    public static class PrototypeValidation
    {
        private const string ScenePath = "Assets/_Project/Scenes/01_PlayablePrototype.unity";
        [MenuItem("Robot Survivor/Etapas 5 6/Abrir prototipo")]
        public static void OpenScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
        }
        [MenuItem("Robot Survivor/Etapas 5 6/Verificar escena")]
        public static void Validate()
        {
            var errors = new List<string>();
            if (GraphicsSettings.defaultRenderPipeline is not UniversalRenderPipelineAsset) errors.Add("Falta URP en Graphics Settings.");
            var catalog = AssetDatabase.LoadAssetAtPath<GameCatalog>("Assets/_Project/Data/GameCatalog.asset");
            if (catalog == null) errors.Add("Falta GameCatalog."); else if (!string.IsNullOrEmpty(catalog.ValidateCatalog())) errors.Add(catalog.ValidateCatalog());
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != ScenePath) errors.Add("Abre 01_PlayablePrototype antes de verificar.");
            else
            {
                var session = UnityEngine.Object.FindAnyObjectByType<GameSession>();
                if (session == null) errors.Add("Falta GameSession.");
                else
                {
                    var serialized = new SerializedObject(session);
                    foreach (string field in new[] { "settings", "catalog", "playerPrefab", "enemyPrefab", "projectilePrefab", "experiencePrefab", "bladePrefab", "electricMaterial", "followCamera" })
                        if (serialized.FindProperty(field).objectReferenceValue == null) errors.Add("Referencia vacia: " + field);
                }
                if (UnityEngine.Object.FindObjectsByType<ComputerTerminal>().Length != 3) errors.Add("Se esperaban tres computadoras.");
            }
            foreach (var pair in new[] { (8, "Obstacle"), (9, "Ground"), (10, "Enemy"), (11, "Player") }) if (LayerMask.LayerToName(pair.Item1) != pair.Item2) errors.Add("Capa incorrecta: " + pair.Item2);
#if !ENABLE_INPUT_SYSTEM
            errors.Add("Activa Input System Package (New) y reinicia Unity.");
#endif
            string message = errors.Count == 0 ? "Referencias encontradas. Pulsa Play para probar armas, fortalezas y computadoras." : string.Join("\n", errors);
            if (errors.Count == 0) Debug.Log(message); else Debug.LogError(message);
            EditorUtility.DisplayDialog("Etapas 5 y 6", message, "Cerrar");
        }
        [MenuItem("Robot Survivor/Etapas 5 6/Probar reglas y reutilizacion")]
        public static void TestRules()
        {
            if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Pruebas", "Deten Play antes de ejecutar estas comprobaciones.", "Cerrar"); return; }
            var objects = new List<GameObject>(); var oldRandom = UnityEngine.Random.state;
            try
            {
                var config = AssetDatabase.LoadAssetAtPath<PrototypeSettings>("Assets/_Project/Data/PrototypeSettings.asset");
                var catalog = AssetDatabase.LoadAssetAtPath<GameCatalog>("Assets/_Project/Data/GameCatalog.asset");
                Require(config != null && catalog != null && string.IsNullOrEmpty(catalog.ValidateCatalog()), "Catalogo o ajustes invalidos.");
                var progression = new ExperienceProgression(); progression.Add(100);
                Require(progression.Level == 5 && progression.PendingChoices == 4 && progression.Experience == 17, "XP sobrante o subidas multiples incorrectas.");
                for (int i = 0; i < 4; i++) Require(progression.ConsumeChoice(), "Falta una eleccion.");
                Require(!progression.ConsumeChoice(), "Eleccion duplicada."); progression.Reset(); Require(progression.Level == 1 && progression.Experience == 0, "Reinicio de XP incompleto.");
                var stats = new RunStats(config, catalog);
                Require(stats.WeaponCount == 1 && stats.StrengthCount == 0 && stats.WeaponLevel(WeaponId.NutGun) == 1, "Inventario inicial incorrecto.");
                for (int i = 0; i < 4; i++) Require(stats.Apply(new UpgradeChoice(UpgradeCategory.Strength, i)), "Fallo al adquirir fortaleza.");
                Require(stats.StrengthCount == 4 && !stats.Apply(new UpgradeChoice(UpgradeCategory.Strength, 4)), "Se permitio una quinta fortaleza.");
                for (int i = 1; i < 20; i++)
                    Require(stats.Apply(new UpgradeChoice(UpgradeCategory.Strength, 0)) && stats.StrengthCount == 4, "Fallo al mejorar una fortaleza equipada.");
                float health = stats.MaxHealth; stats.AddItem(0); stats.AddItem(0);
                Require(stats.ItemCount(0) == 2 && stats.StrengthCount == 4, "Acumular item gasto una ranura.");
                if (catalog.items[0].effect == ItemEffect.Health) Require(Mathf.Approximately(stats.MaxHealth - health, catalog.items[0].value * 2), "Las copias no acumularon su efecto.");
                for (int i = 0; i < 4; i++) while (stats.CanUpgradeWeapon((WeaponId)i)) Require(stats.Apply(new UpgradeChoice(UpgradeCategory.Weapon, i)), "Fallo al mejorar arma.");
                Require(stats.WeaponCount == 4 && !stats.CanUpgradeWeapon(WeaponId.NutGun), "Limite de armas incorrecto.");
                var options = new List<UpgradeChoice>(); stats.Candidates(options);
                Require(options.Count == 4, "Deben ofrecerse las cuatro fortalezas equipadas.");
                foreach (var c in options) Require(c.Category == UpgradeCategory.Strength && stats.StrengthLevel((StrengthId)c.Index) > 0, "Se ofrecio un tipo nuevo sin ranura.");
                var clean = new RunStats(config, catalog); Require(clean.ItemCount(0) == 0 && clean.StrengthCount == 0 && clean.WeaponCount == 1, "Se filtro progreso entre intentos.");
                UnityEngine.Random.InitState(7123); int[] offer = new int[3];
                for (int n = 0; n < 500; n++)
                {
                    ItemOfferGenerator.Fill(catalog, offer);
                    Require(offer[0] >= 0 && offer[1] >= 0 && offer[2] >= 0 && offer[0] != offer[1] && offer[1] != offer[2] && offer[0] != offer[2], "Oferta vacia o repetida.");
                }
                var pool = new FixedPool<Transform>(2, () => { var go = new GameObject("Temporary Pool Check") { hideFlags = HideFlags.HideAndDontSave }; objects.Add(go); return go.transform; });
                Require(pool.WarmOne() && pool.WarmOne() && !pool.WarmOne(), "Capacidad de pre-carga incorrecta.");
                var first = pool.Rent(); var second = pool.Rent(); Require(first != null && second != null && pool.Rent() == null && objects.Count == 2, "El pool creo objetos al agotarse.");
                pool.Return(first); pool.Return(first); Require(pool.Rent() == first && pool.ActiveCount == 2, "Doble devolucion o reutilizacion incorrecta.");
                pool.Reset(); Require(pool.ActiveCount == 0 && pool.Rent() != null, "Reinicio del pool incorrecto.");
                Debug.Log("Reglas comprobadas: 4 armas, 4 fortalezas, mejoras, acumulacion, ofertas unicas, XP, reinicio y pool fijo.");
                EditorUtility.DisplayDialog("Pruebas de reglas", "Las comprobaciones pasaron. El rendimiento real y las colisiones deben probarse con Play y Profiler.", "Cerrar");
            }
            catch (Exception exception) { Debug.LogException(exception); EditorUtility.DisplayDialog("Fallo", exception.Message, "Cerrar"); }
            finally { UnityEngine.Random.state = oldRandom; foreach (var go in objects) if (go != null) UnityEngine.Object.DestroyImmediate(go); }
        }
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
