using UnityEngine;
using UnityEngine.InputSystem;

namespace RobotSurvivor.Foundation
{
    /// <summary>Stage 1 diagnostic: confirms bindings before adding movement.</summary>
    public sealed class StageOneInputCheck : MonoBehaviour
    {
        [SerializeField] private InputActionAsset controls;
        private InputActionAsset instance;
        private InputAction move, look, jump, dodge, interact, pause;
        private bool moved, looked, jumped, dodged, interacted, paused;
        private Vector2 movement, mouseDelta;
        private string error;

        private void OnEnable()
        {
            if (controls == null)
            {
                error = "Falta GameControls. Asigna el archivo de Input al componente.";
                Debug.LogError(error, this);
                return;
            }
            // Work on a private copy; leave the editable asset untouched.
            instance = Instantiate(controls);
            var map = instance.FindActionMap("Gameplay", true);
            move = map.FindAction("Move", true);
            look = map.FindAction("Look", true);
            jump = map.FindAction("Jump", true);
            dodge = map.FindAction("Dodge", true);
            interact = map.FindAction("Interact", true);
            pause = map.FindAction("Pause", true);
            map.Enable();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Update()
        {
            if (instance == null) return;
            movement = move.ReadValue<Vector2>();
            mouseDelta = look.ReadValue<Vector2>();
            moved |= movement.sqrMagnitude > 0.01f;
            looked |= mouseDelta.sqrMagnitude > 0.01f;
            jumped |= jump.WasPressedThisFrame();
            dodged |= dodge.WasPressedThisFrame();
            interacted |= interact.WasPressedThisFrame();
            paused |= pause.WasPressedThisFrame();
        }

        private void OnDisable()
        {
            if (instance == null) return;
            instance.Disable();
            Destroy(instance);
            instance = null;
        }

        private void OnGUI()
        {
            float width = Mathf.Min(700f, Screen.width - 24f);
            GUILayout.BeginArea(new Rect(12, 12, width, Screen.height - 24f), GUI.skin.box);
            var title = new GUIStyle(GUI.skin.label) { fontSize = 23, fontStyle = FontStyle.Bold, wordWrap = true };
            var text = new GUIStyle(GUI.skin.label) { fontSize = 17, wordWrap = true };
            GUILayout.Label("ROBOT SURVIVOR | ETAPA 1", title);
            GUILayout.Label("Base Universal 3D y comprobacion de controles", text);
            GUILayout.Space(12);
            if (!string.IsNullOrEmpty(error)) GUILayout.Label(error, text);
            GUILayout.Label("Haz clic en Game y prueba cada control. Se marcara como OK.", text);
            DrawRow("WASD - Movimiento", moved, text);
            DrawRow("Raton - Camara", looked, text);
            DrawRow("Espacio - Salto", jumped, text);
            DrawRow("Shift izquierdo - Esquiva", dodged, text);
            DrawRow("E - Interaccion", interacted, text);
            DrawRow("Esc - Pausa", paused, text);
            GUILayout.Space(10);
            GUILayout.Label($"Movimiento: {movement} | Raton: {mouseDelta}", text);
            GUILayout.Label("Estos controles registran entradas. El personaje y su movimiento se incorporan en la etapa 2.", text);
            GUILayout.Space(10);
            if (moved && looked && jumped && dodged && interacted && paused)
                GUILayout.Label("OK: los seis controles se han detectado.", title);
            if (GUILayout.Button("Reiniciar comprobacion", GUILayout.Height(34)))
                moved = looked = jumped = dodged = interacted = paused = false;
            GUILayout.EndArea();
        }

        private static void DrawRow(string label, bool passed, GUIStyle style)
        {
            GUILayout.Label((passed ? "[OK] " : "[pendiente] ") + label, style);
        }
    }
}
