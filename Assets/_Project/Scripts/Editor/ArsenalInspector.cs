using UnityEditor;
using UnityEngine;
using RobotSurvivor.Prototype;
namespace RobotSurvivor.EditorTools
{
    [CustomEditor(typeof(GameSession))]
    public sealed class ArsenalInspector : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var session = (GameSession)target;
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox("Selecciona un arma y su nivel. La prueba reinicia el intento, añade esa arma junto al Lanzatuercas y desactiva los récords.",MessageType.Info);
            using (new EditorGUI.DisabledScope(!Application.isPlaying || !session.Ready))
                if (GUILayout.Button("Probar arma seleccionada")) session.PreviewSelectedWeapon();
        }
    }
}
