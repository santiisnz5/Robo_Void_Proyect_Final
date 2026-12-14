using UnityEngine;

namespace RobotSurvivor.Prototype
{
    internal sealed class IndustrialFloor : System.IDisposable
    {
        private const int Size = 256, Cell = 64;
        private static readonly int[,] Layout =
        {
            { 0, 1, 2, 3 },
            { 2, 3, 0, 1 },
            { 1, 0, 3, 2 },
            { 3, 2, 1, 0 }
        };
        private static readonly Color32[] Lights =
        {
            new Color32(41, 232, 235, 255), new Color32(185, 107, 255, 255),
            new Color32(255, 77, 81, 255), new Color32(255, 182, 64, 255)
        };
        private static readonly Vector4[] Metals =
        {
            new Vector4(.82f, .95f, 1, 1), new Vector4(.91f, .71f, 1, 1),
            new Vector4(1, .68f, .67f, 1), new Vector4(1, .86f, .65f, 1)
        };
        private readonly Texture2D atlas;
        private readonly Material[] materials = new Material[CampaignProgress.StageCount];
        private readonly Material[] structureMaterials = new Material[CampaignProgress.StageCount];
        private readonly Material[] panelMaterials = new Material[CampaignProgress.StageCount];

        internal IndustrialFloor(Material surface)
        {
            atlas = BuildAtlas();
            for (int stage = 0; stage < materials.Length; stage++)
            {
                var material = new Material(surface) { name = $"Piso industrial · Fase {stage + 1}", enableInstancing = true };
                material.SetFloat("_FactoryGrid", 1);
                material.SetTexture("_FloorAtlas", atlas);
                material.SetColor("_FloorLight", Lights[stage]);
                material.SetVector("_FloorMetalTint", Metals[stage]);
                if (stage == 1 || stage == 2) material.SetFloat("_EnvironmentTheme", 1);
                materials[stage] = material;
                var structure = new Material(surface) { name = $"Acero industrial · Fase {stage + 1}", enableInstancing = true };
                structure.SetFloat("_IndustrialMetal", 1);
                structure.SetColor("_FloorLight", Lights[stage]);
                structure.SetVector("_FloorMetalTint", Metals[stage]);
                if (stage is 1 or 2)
                {
                    structure.SetFloat("_EnvironmentTheme", 1);
                    structure.SetColor("_EnvironmentHue", stage == 1 ? VoxelPalette.PortalVortex : VoxelPalette.FactoryRed);
                }
                structureMaterials[stage] = structure;
                var panels = new Material(structure) { name = $"Paneles industriales · Fase {stage + 1}" };
                panels.SetFloat("_IndustrialMetal", 2);
                panelMaterials[stage] = panels;
            }
        }

        internal Material ForStage(int stage) => materials[stage];
        internal Material StructureForStage(int stage) => structureMaterials[stage];
        internal Material PanelsForStage(int stage) => panelMaterials[stage];
        internal static Color32 AccentForStage(int stage) => Lights[stage];

        private static Texture2D BuildAtlas()
        {
            var pixels = new Color32[Size * Size];
            for (int z = 0; z < Size; z++)
            for (int x = 0; x < Size; x++)
            {
                int row = z / Cell, column = x / Cell;
                int u = x % Cell, v = z % Cell;
                if ((row + column) % 2 != 0) (u, v) = (v, Cell - 1 - u);
                pixels[x + z * Size] = SurfacePixel(u, v, Layout[row, column], Noise(x, z));
            }
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, true, true)
            {
                name = "Piso industrial · acero, rejillas y canales",
                wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4
            };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        private static Color32 SurfacePixel(int x, int z, int style, uint noise)
        {
            int edge = Mathf.Min(Mathf.Min(x, 63 - x), Mathf.Min(z, 63 - z));
            int shade = (int)(noise % 7) - 3;
            int dx = Mathf.Min(Mathf.Abs(x - 8), Mathf.Abs(x - 55));
            int dz = Mathf.Min(Mathf.Abs(z - 8), Mathf.Abs(z - 55));
            if (dx <= 2 && dz <= 2)
                return Steel(dx + dz <= 1 ? 181 : 38, shade);
            if (edge <= 1) return Steel(20, shade);
            if (edge == 2) return Steel(77, shade);
            if (edge == 3) return Steel(176, shade);
            if (edge == 4) return Steel(122, shade);
            if (edge == 5) return Steel(32, shade);
            if (edge <= 8) return Steel(67, shade);

            if (style == 1 && z is >= 10 and <= 14 && x is >= 10 and <= 53)
            {
                bool safetyYellow = ((x + z) / 4) % 2 == 0;
                return safetyYellow ? new Color32(224, 171, 37, 0) : Steel(27, shade);
            }

            if (style != 1 && z is 10 or 11 && x is >= 13 and <= 50 && x is not (>= 33 and <= 35))
                return new Color32(43, 65, 70, 255);

            if (edge == 9) return Steel(103, shade);
            if (edge is 10 or 11) return Steel(34, shade);
            if (style is 1 or 3) return Plate(x, z, edge, shade, noise);

            if (style == 2)
            {
                if (x is 19 or 20 or 42 or 43) return Steel(112, shade);
                if (x is 25 or 26 or 36 or 37) return Steel(57, shade);
                if (z is 19 or 31 or 44) return Steel(87, shade);
                if (x == 30 && z is >= 34 and <= 42) return new Color32(182, 115, 36, 0);
                return Steel(23, shade);
            }

            if (x is >= 30 and <= 33 || z is >= 30 and <= 33)
                return Steel(x == 30 || z == 30 ? 91 : 65, shade);
            if (x is 13 or 14 && z is >= 18 and <= 27) return new Color32(197, 129, 42, 0);
            int holeX = x % 4, holeZ = z % 4;
            if (holeX is 1 or 2 && holeZ is 1 or 2) return Steel(16, shade);
            return Steel(holeX == 3 || holeZ == 3 ? 61 : 48, shade);
        }

        private static Color32 Plate(int x, int z, int edge, int shade, uint noise)
        {
            if (edge == 12) return Steel(137, shade);
            if (edge == 13) return Steel(85, shade);
            if (edge == 14) return Steel(38, shade);
            int cornerX = Mathf.Min(Mathf.Abs(x - 16), Mathf.Abs(x - 47));
            int cornerZ = Mathf.Min(Mathf.Abs(z - 16), Mathf.Abs(z - 47));
            if (cornerX <= 1 && cornerZ <= 1) return Steel(cornerX + cornerZ == 0 ? 173 : 29, shade);

            uint cluster = Noise(x / 3, z / 3);
            if (edge <= 20 && cluster % 13 < 3 && noise % 5 != 0)
                return new Color32((byte)(110 + shade), (byte)(91 + shade), (byte)(57 + shade), 0);
            bool scored = x + z is 60 or 64 && x >= 28 && x <= 42 && noise % 7 < 3;
            return Steel(scored ? 59 : 78, shade);
        }

        private static Color32 Steel(int value, int shade)
        {
            byte channel = (byte)(value + shade);
            return new Color32(channel, channel, channel, 0);
        }

        private static uint Noise(int x, int z)
        {
            unchecked
            {
                uint value = (uint)x * 0x8da6b343u ^ (uint)z * 0xd8163841u;
                value ^= value >> 15;
                value *= 0x85ebca6bu;
                return value ^ (value >> 13);
            }
        }

        public void Dispose()
        {
            foreach (var material in materials) Object.Destroy(material);
            foreach (var material in structureMaterials) Object.Destroy(material);
            foreach (var material in panelMaterials) Object.Destroy(material);
            Object.Destroy(atlas);
        }
    }
}
