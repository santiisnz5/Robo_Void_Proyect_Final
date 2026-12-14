using UnityEngine;

namespace RobotSurvivor.Prototype
{
    /// <summary>Estado visible de la puerta del sector.</summary>
    public enum PortalState
    {
        /// <summary>Apagada: se puede activar para invocar al guardián.</summary>
        Dormant,
        /// <summary>Sellada mientras el guardián sigue vivo.</summary>
        Sealed,
        /// <summary>Abierta: conduce a la siguiente fase.</summary>
        Open
    }

    /// <summary>
    /// Mallas voxel compartidas de la puerta del guardián. La estructura no se tiñe; las luces son
    /// casi blancas para que el color de la fase y del estado se aplique con un bloque de propiedades.
    /// </summary>
    public sealed class PortalVoxelModels : System.IDisposable
    {
        // Volumen de la puerta completa, en vóxeles (16 por metro).
        private const int SizeX = 112, SizeY = 94, SizeZ = 100;
        private const int CenterX = 56, CenterZ = 50, RingCenterY = 40;
        private const int PylonOffset = 45, DiscRadius = 48;
        // El arco se abre por debajo de OpeningHeight para dejar un paso libre al robot.
        private const int RingInner = 31, RingOuter = 38, RingDepth = 10, OpeningHeight = 11;

        private static readonly Color32 Steel = VoxelPalette.Wall, Trim = VoxelPalette.WallTrim, Dark = VoxelPalette.Joints;
        private static readonly Color32 Deck = VoxelPalette.Grid, Hazard = new Color32(214, 160, 28, 255);
        private static readonly Color32 Light = new Color32(236, 244, 255, 255);

        public Mesh Structure { get; }
        public Mesh Lights { get; }
        public Mesh CompactStructure { get; }
        public Mesh CompactLights { get; }

        public PortalVoxelModels()
        {
            Structure = BuildStructure(false);
            Lights = BuildLights(false);
            CompactStructure = BuildStructure(true);
            CompactLights = BuildLights(true);
        }

        private static Vector3 Pivot(bool compact) => compact
            ? new Vector3(CenterX - 16, 0, 8) * VoxelMeshBuilder.Unit
            : new Vector3(CenterX, 0, CenterZ) * VoxelMeshBuilder.Unit;

        private static (VoxelMeshBuilder builder, int offsetX, int offsetZ) Volume(bool compact) => compact
            // El portal de llegada solo conserva el arco: ancho del anillo y una profundidad mínima.
            ? (new VoxelMeshBuilder(SizeX - 32, RingCenterY + RingOuter + 2, 16), -16, -(CenterZ - 8))
            : (new VoxelMeshBuilder(SizeX, SizeY, SizeZ), 0, 0);

        private static Mesh BuildStructure(bool compact)
        {
            var (mesh, ox, oz) = Volume(compact);
            if (!compact)
            {
                BuildDisc(mesh);
                BuildPylon(mesh, CenterX - PylonOffset, -1);
                BuildPylon(mesh, CenterX + PylonOffset, 1);
                // Dintel que une las columnas y sostiene el arco.
                mesh.Box(CenterX - PylonOffset - 7, 86, CenterZ - 4, PylonOffset * 2 + 14, 5, 8, Steel);
                mesh.Box(CenterX - PylonOffset - 7, 91, CenterZ - 4, PylonOffset * 2 + 14, 1, 8, Trim);
                mesh.Box(CenterX - 3, RingCenterY + RingOuter, CenterZ - 3, 6, 86 - RingCenterY - RingOuter, 6, Dark);
            }
            BuildRing(mesh, ox, oz);
            var result = mesh.Build(compact ? "Arco de llegada" : "Puerta del guardián", Pivot(compact));
            result.UploadMeshData(true);
            return result;
        }

        private static Mesh BuildLights(bool compact)
        {
            var (mesh, ox, oz) = Volume(compact);
            int cz = CenterZ + oz;
            for (int y = OpeningHeight; y < RingCenterY + RingOuter; y++)
            for (int x = 0; x < SizeX; x++)
            {
                int lx = x + ox;
                if (lx < 0 || lx >= SizeX - (compact ? 32 : 0)) continue;
                float dx = x + .5f - CenterX, dy = y + .5f - RingCenterY;
                float radius = Mathf.Sqrt(dx * dx + dy * dy);
                // Borde interior luminoso del arco.
                if (radius >= RingInner - 1 && radius < RingInner)
                    mesh.Box(lx, y, cz - RingDepth / 2, 1, 1, RingDepth, Light, true);
                // Nodos entre las abrazaderas, en ambas caras.
                float angle = Mathf.Repeat(Mathf.Atan2(dy, dx) * Mathf.Rad2Deg, 30);
                if (radius >= 33.5f && radius < 35.5f && Mathf.Abs(angle - 15) > 11)
                {
                    mesh.Box(lx, y, cz - RingDepth / 2 - 1, 1, 1, 1, Light, true);
                    mesh.Box(lx, y, cz + RingDepth / 2, 1, 1, 1, Light, true);
                }
            }

            if (!compact)
            {
                foreach (int side in new[] { -1, 1 })
                {
                    int px = CenterX + side * PylonOffset;
                    mesh.Box(px - 1, 12, CenterZ - 6, 2, 68, 1, Light, true);
                    mesh.Box(px - 1, 12, CenterZ + 5, 2, 68, 1, Light, true);
                    for (int y = 16; y < 80; y += 16)
                    {
                        mesh.Box(px - 4, y, CenterZ - 6, 2, 2, 1, Light, true);
                        mesh.Box(px + 2, y, CenterZ - 6, 2, 2, 1, Light, true);
                    }
                }
                // Emblema romboidal en el dintel.
                for (int i = 0; i < 4; i++)
                    mesh.Box(CenterX - 4 + i, 87 + i % 2, CenterZ - 5, 8 - i * 2, 4 - i % 2 * 2, 1, Light, true);

                // Anillo luminoso y chevrones del suelo que conducen al arco por ambos lados.
                for (int z = 0; z < SizeZ; z++)
                for (int x = 0; x < SizeX; x++)
                {
                    float dx = x + .5f - CenterX, dz = z + .5f - CenterZ;
                    float radius = Mathf.Sqrt(dx * dx + dz * dz);
                    if (radius >= 40 && radius < 41.5f) mesh.Box(x, 1, z, 1, 1, 1, Light, true);
                }
                for (int k = 0; k < 3; k++)
                {
                    int distance = 14 + k * 8;
                    for (int i = -6; i <= 6; i++)
                    {
                        int back = Mathf.Abs(i) / 2;
                        mesh.Box(CenterX + i, 1, CenterZ - distance - back, 1, 1, 2, Light, true);
                        mesh.Box(CenterX + i, 1, CenterZ + distance + back - 1, 1, 1, 2, Light, true);
                    }
                }
            }
            var result = mesh.Build(compact ? "Luces del arco de llegada" : "Luces de la puerta", Pivot(compact));
            result.UploadMeshData(true);
            return result;
        }

        private static void BuildRing(VoxelMeshBuilder mesh, int ox, int oz)
        {
            int cz = CenterZ + oz;
            int limit = SizeX - (ox < 0 ? 32 : 0);
            for (int y = OpeningHeight; y < RingCenterY + RingOuter; y++)
            for (int x = 0; x < SizeX; x++)
            {
                int lx = x + ox;
                if (lx < 0 || lx >= limit) continue;
                float dx = x + .5f - CenterX, dy = y + .5f - RingCenterY;
                float radius = Mathf.Sqrt(dx * dx + dy * dy);
                float angle = Mathf.Repeat(Mathf.Atan2(dy, dx) * Mathf.Rad2Deg, 30);
                bool clamp = Mathf.Abs(angle - 15) < 4 && radius >= RingInner - 2 && radius < RingOuter + 2;
                if (clamp)
                {
                    mesh.Box(lx, y, cz - 7, 1, 1, 14, Dark);
                    continue;
                }
                if (radius < RingInner || radius >= RingOuter) continue;
                Color32 color = radius >= RingOuter - 1.5f ? Trim : Steel;
                mesh.Box(lx, y, cz - RingDepth / 2, 1, 1, RingDepth, color);
            }
            // Zapatas que apoyan los extremos del arco en el suelo.
            foreach (int side in new[] { -1, 1 })
            {
                // A la altura del corte, el anillo ocupa |dx| entre 12 y 25 vóxeles.
                int start = CenterX + ox + (side < 0 ? -26 : 12);
                mesh.Box(start, 1, cz - 6, 14, OpeningHeight - 1, 12, Dark);
                mesh.Box(start, OpeningHeight - 2, cz - 6, 14, 1, 12, Trim);
            }
        }

        private static void BuildPylon(VoxelMeshBuilder mesh, int px, int side)
        {
            mesh.Box(px - 7, 1, CenterZ - 7, 14, 6, 14, Dark);
            mesh.Box(px - 5, 7, CenterZ - 5, 10, 79, 10, Steel);
            for (int y = 16; y < 86; y += 16) mesh.Box(px - 5, y, CenterZ - 5, 10, 1, 10, Trim);
            mesh.Box(px - 7, 86, CenterZ - 7, 14, 6, 14, Trim);
            // Aleta exterior con paneles.
            int fin = side < 0 ? px - 8 : px + 5;
            mesh.Box(fin, 18, CenterZ - 3, 3, 52, 6, Dark);
            for (int y = 22; y < 66; y += 8) mesh.Box(fin, y, CenterZ - 4, 3, 4, 8, Trim);
        }

        private static void BuildDisc(VoxelMeshBuilder mesh)
        {
            for (int z = 0; z < SizeZ; z++)
            for (int x = 0; x < SizeX; x++)
            {
                float dx = x + .5f - CenterX, dz = z + .5f - CenterZ;
                float radius = Mathf.Sqrt(dx * dx + dz * dz);
                if (radius >= DiscRadius) continue;
                Color32 color = Deck;
                if (radius >= DiscRadius - 2)
                    color = (int)(Mathf.Repeat(Mathf.Atan2(dz, dx) * Mathf.Rad2Deg, 360) / 8) % 2 == 0 ? Hazard : Dark;
                else if (radius >= DiscRadius - 4) color = Trim;
                else if (radius < 26 && ((int)(radius) % 6 == 0)) color = Steel;
                mesh.Box(x, 0, z, 1, 1, 1, color);
            }
        }

        public void Dispose()
        {
            Object.Destroy(Structure);
            Object.Destroy(Lights);
            Object.Destroy(CompactStructure);
            Object.Destroy(CompactLights);
        }
    }

    /// <summary>
    /// Puerta del guardián de un sector: arco voxel con columnas, luces del color de la fase, doble
    /// vórtice, núcleo y fragmentos en órbita. Cada estado tiene su propia animación.
    /// </summary>
    public sealed class GuardianPortal
    {
        public const float CenterHeight = 2.5f;
        private const int ShardCount = 8;
        private const float ShardOrbit = 2.75f;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly Color SealColor = new Color(1f, .18f, .3f);

        public Transform Root { get; }
        public Transform Vortex { get; }
        public Transform Core { get; }
        public Color Accent { get; }
        private readonly Transform innerVortex, shardRing;
        private readonly Transform[] shards = new Transform[ShardCount];
        private readonly Renderer[] glow;
        private readonly Renderer[] vortexRenderers;
        private readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        private readonly bool compact;
        private PortalState state = (PortalState)(-1);
        private float stateStarted;

        public static Color StageAccent(int stage) => stage switch
        {
            0 => VoxelPalette.Visor,
            1 => VoxelPalette.PortalVortex,
            2 => VoxelPalette.FactoryRed,
            _ => VoxelPalette.Legendary
        };

        public GuardianPortal(VoxelArtSet art, PortalVoxelModels models, Transform parent, string name, Color accent, bool compact)
        {
            this.compact = compact;
            Accent = accent;
            Root = new GameObject(name) { layer = 14 }.transform;
            Root.SetParent(parent, false);
            art.Place("Estructura", compact ? models.CompactStructure : models.Structure, Root, Vector3.zero, 14);
            var lights = art.Place("Luces", compact ? models.CompactLights : models.Lights, Root, Vector3.zero, 14);

            Vector3 center = Vector3.up * CenterHeight;
            Vortex = art.Place("Vórtice", art.vortex, Root, center, 14).transform;
            innerVortex = art.Place("Vórtice interior", art.vortex, Vortex, Vector3.back * .02f, 14).transform;
            innerVortex.localScale = Vector3.one * .62f;
            Core = art.Place("Centro", art.portalCore, Root, center, 14).transform;
            vortexRenderers = new[] { Vortex.GetComponent<Renderer>(), innerVortex.GetComponent<Renderer>(), Core.GetComponent<Renderer>() };

            shardRing = new GameObject("Fragmentos en órbita") { layer = 14 }.transform;
            shardRing.SetParent(Root, false);
            shardRing.localPosition = center;
            glow = new Renderer[ShardCount + 1];
            glow[0] = lights.GetComponent<Renderer>();
            for (int i = 0; i < ShardCount; i++)
            {
                float angle = i * Mathf.PI * 2 / ShardCount;
                shards[i] = art.Place($"Fragmento {i + 1}", art.portalCore, shardRing,
                    new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * ShardOrbit, 14).transform;
                shards[i].localScale = Vector3.one * .38f;
                glow[i + 1] = shards[i].GetComponent<Renderer>();
            }
            shardRing.gameObject.SetActive(!compact);
            SetState(compact ? PortalState.Open : PortalState.Dormant, 0);
        }

        /// <summary>Cambia el estado. Mostrar u ocultar el vórtice solo ocurre al cambiar.</summary>
        public void SetState(PortalState next, float time)
        {
            if (state == next) return;
            state = next;
            stateStarted = time;
            bool open = next == PortalState.Open;
            Vortex.gameObject.SetActive(open || next == PortalState.Sealed);
            Core.gameObject.SetActive(open);
            Tint(vortexRenderers, next == PortalState.Sealed ? SealColor : Color.white);
            Animate(time);
        }

        public void Animate(float time)
        {
            float age = time - stateStarted;
            float wake = Mathf.SmoothStep(0, 1, Mathf.Clamp01(age / .9f));
            Color lights;
            float spin;
            switch (state)
            {
                case PortalState.Open:
                    lights = Accent * (1.05f + .25f * Mathf.Sin(time * 4)) * Mathf.Lerp(1.8f, 1, wake);
                    Vortex.localRotation = Quaternion.Euler(0, 0, time * 60);
                    innerVortex.localRotation = Quaternion.Euler(0, 0, -time * 150);
                    Vortex.localScale = Vector3.one * Mathf.Lerp(.2f, 1, wake);
                    Core.localScale = Vector3.one * (1.15f + .2f * Mathf.Sin(time * 5)) * wake;
                    spin = 55;
                    break;
                case PortalState.Sealed:
                    lights = SealColor * (.75f + .35f * Mathf.Abs(Mathf.Sin(time * 5)));
                    Vortex.localRotation = Quaternion.Euler(0, 0, time * 220);
                    innerVortex.localRotation = Quaternion.Euler(0, 0, -time * 300);
                    Vortex.localScale = Vector3.one * (.5f + .06f * Mathf.Sin(time * 9)) * wake;
                    spin = 160;
                    break;
                default:
                    lights = Accent * (.42f + .14f * Mathf.Sin(time * 1.6f));
                    spin = 14;
                    break;
            }
            lights.a = 1;
            Tint(glow, lights);
            if (compact) return;
            shardRing.localRotation = Quaternion.Euler(0, 0, time * spin);
            for (int i = 0; i < ShardCount; i++)
            {
                float bob = Mathf.Sin(time * 2.2f + i * .8f);
                shards[i].localRotation = Quaternion.Euler(time * 90 + i * 40, time * 70, 0);
                shards[i].localScale = Vector3.one * (state == PortalState.Dormant ? .3f : .4f + .06f * bob);
            }
        }

        private void Tint(Renderer[] renderers, Color color)
        {
            block.SetColor(BaseColor, color);
            foreach (var renderer in renderers) renderer.SetPropertyBlock(block);
        }
    }
}
