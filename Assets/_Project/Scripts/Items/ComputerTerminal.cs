using UnityEngine;

namespace RobotSurvivor.Prototype
{
    public sealed class ComputerTerminal : MonoBehaviour
    {
        [SerializeField] private Renderer screen;
        public bool Used { get; private set; }
        private readonly int[] offers = new int[3];
        private bool generated;

        public static ComputerTerminal Create(VoxelArtSet art, Transform parent, Material cabinetMaterial = null)
        {
            var cabinet = art.Place("Computadora", art.computer, parent, Vector3.zero, 14);
            var display = art.Place("Pantalla", art.screen, cabinet.transform, Vector3.zero, 14);
            var material = art.terminalSurface != null ? art.terminalSurface : art.surface;
            cabinet.GetComponent<MeshRenderer>().sharedMaterial = cabinetMaterial != null ? cabinetMaterial : material;
            display.GetComponent<MeshRenderer>().sharedMaterial = material;
            var collider = cabinet.AddComponent<BoxCollider>();
            collider.center = art.computer.bounds.center;
            collider.size = art.computer.bounds.size;
            var terminal = cabinet.AddComponent<ComputerTerminal>();
            terminal.Configure(display.GetComponent<Renderer>());
            return terminal;
        }

        public void Configure(Renderer display)
        {
            screen = display;
            ResetForRun();
        }

        public void ResetForRun()
        {
            Used = generated = false;
            if (screen != null) screen.enabled = true;
        }

        public int[] Offers(GameCatalog catalog, UserPreferences unlocks = null)
        {
            if (!generated) { ItemOfferGenerator.Fill(catalog, offers, unlocks); generated = true; }
            return offers;
        }

        public void MarkUsed()
        {
            Used = true;
            if (screen != null) screen.enabled = false;
        }
    }
}

