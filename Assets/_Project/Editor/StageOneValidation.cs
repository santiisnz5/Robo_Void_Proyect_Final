using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RobotSurvivor.EditorTools
{
    public static class StageOneValidation
    {
        private const string ScenePath = "Assets/_Project/Scenes/00_ProjectSetup.unity";
        [MenuItem("Robot Survivor/Etapa 1/Abrir escena de configuracion")]
        public static void OpenScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Robot Survivor/Etapa 1/Verificar configuracion")]
        public static void Validate()
        {
            var errors = new List<string>();
            if (GraphicsSettings.defaultRenderPipeline is not UniversalRenderPipelineAsset)
                errors.Add("Graphics no tiene asignado un Universal Render Pipeline Asset.");
            var active = QualitySettings.renderPipeline;
            if (active != null && active is not UniversalRenderPipelineAsset)
                errors.Add("El nivel de calidad actual tiene otro render pipeline.");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
                errors.Add("No se encontro la escena de configuracion.");
            var controls = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/_Project/Input/GameControls.inputactions");
            foreach (var action in new[] { "Move", "Look", "Jump", "Dodge", "Interact", "Pause" })
            {
                if (controls == null || controls.FindAction("Gameplay/" + action) == null)
                    errors.Add("Falta la accion: " + action);
            }
#if !ENABLE_INPUT_SYSTEM
            errors.Add("Activa Input System Package (New) en Player / Active Input Handling y reinicia el editor.");
#endif
            if (errors.Count > 0)
            {
                Debug.LogError("Etapa 1 pendiente:\n" + string.Join("\n", errors));
                EditorUtility.DisplayDialog("Etapa 1", string.Join("\n", errors), "Cerrar");
            }
            else
            {
                Debug.Log("Etapa 1: URP, escena y seis acciones encontrados. Falta probar los controles en Play.");
                EditorUtility.DisplayDialog("Etapa 1", "Configuracion encontrada. Abre la escena y pulsa Play para probar los seis controles.", "Cerrar");
            }
        }
    }
}
