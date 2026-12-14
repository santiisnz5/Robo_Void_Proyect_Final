using UnityEngine;
using UnityEngine.InputSystem;

namespace RobotSurvivor.Prototype
{
    public sealed class PrototypeInput : MonoBehaviour
    {
        [SerializeField] private InputActionAsset controls;
        private InputActionAsset copy;
        private InputAction move, look, jump, dodge, pause, interact, mapView, inventory;
        public bool MapHeld => mapView != null && mapView.IsPressed();
        public bool InventoryPressed => inventory != null && inventory.WasPressedThisFrame();
        public Vector2 Move => move != null ? move.ReadValue<Vector2>() : Vector2.zero;
        public Vector2 Look => look != null ? look.ReadValue<Vector2>() : Vector2.zero;
        public bool JumpPressed => jump != null && jump.WasPressedThisFrame();
        public bool DodgePressed => dodge != null && dodge.WasPressedThisFrame();
        public bool InteractPressed => interact != null && interact.WasPressedThisFrame();
        public bool PausePressed => pause != null && pause.WasPressedThisFrame();

        private void OnEnable()
        {
            if (controls == null)
            {
                Debug.LogError("Asigna GameControls al componente PrototypeInput.", this);
                enabled = false;
                return;
            }
            copy = Instantiate(controls);
            var map = copy.FindActionMap("Gameplay", true);
            move = map.FindAction("Move", true);
            look = map.FindAction("Look", true);
            jump = map.FindAction("Jump", true);
            dodge = map.FindAction("Dodge", true);
            pause = map.FindAction("Pause", true);
            interact = map.FindAction("Interact", true);
            mapView = map.FindAction("Map", true);
            inventory = map.FindAction("Inventory", true);
            map.Enable();
        }

        private void OnDisable()
        {
            if (copy != null) { copy.Disable(); Destroy(copy); copy = null; }
            move = look = jump = dodge = pause = interact = mapView = inventory = null;
        }
    }
}
