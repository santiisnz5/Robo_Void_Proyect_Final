using UnityEngine;
using static RobotSurvivor.Prototype.VoxelPalette;
using RobotSurvivor.Prototype;

namespace RobotSurvivor.EditorTools
{
    internal static class VoxelModels
    {
        public static Mesh FloorMesh()
        {
            const int side = 64 * 16;
            var mesh = new VoxelMeshBuilder(side, 2, side);
            mesh.Box(0, 0, 0, side, 2, side, Floor);
            for (int i = 0; i < side; i += 4 * 16)
            {
                mesh.Box(i, 1, 0, 1, 1, side, VoxelPalette.Grid);
                mesh.Box(0, 1, i, side, 1, 1, VoxelPalette.Grid);
            }
            return mesh.Build("Suelo industrial", new Vector3(32, .125f, 32));
        }

        public static Mesh WallMesh()
        {
            var mesh = new VoxelMeshBuilder(16, 16, 16);
            mesh.Box(0, 0, 0, 16, 16, 16, Wall);
            mesh.Box(0, 15, 0, 16, 1, 16, WallTrim);
            return mesh.Build("Muro con remate", Vector3.one * .5f);
        }

        public static Mesh RobotBase()
        {
            var mesh = new VoxelMeshBuilder(20, 6, 14);
            mesh.Box(1, 1, 1, 18, 4, 12, Joints);
            mesh.Box(2, 5, 2, 16, 1, 10, Wall);
            mesh.Box(6, 0, 8, 8, 3, 5, Robot);
            mesh.Box(7, 2, 12, 6, 3, 2, Wall);
            mesh.Box(8, 3, 13, 4, 1, 1, Joints);
            return mesh.Build("Cintura blindada", new Vector3(10, 3, 7) * VoxelMeshBuilder.Unit);
        }

        public static Mesh RobotUpper()
        {
            var mesh = new VoxelMeshBuilder(22, 15, 20);
            mesh.Box(2, 1, 5, 18, 12, 12, Robot);
            mesh.Box(1, 3, 6, 20, 9, 10, Robot);
            mesh.Box(2, 12, 5, 18, 2, 12, Robot);
            mesh.Box(3, 14, 6, 16, 1, 10, Robot);
            mesh.Box(4, 0, 6, 14, 2, 10, Joints);
            mesh.Box(4, 13, 7, 14, 1, 8, Joints);
            // A stepped graphite bezel surrounds the cyan reactor.
            mesh.Box(7, 3, 17, 8, 8, 2, Wall);
            mesh.Box(6, 4, 17, 10, 6, 2, Joints);
            mesh.Box(8, 2, 17, 6, 10, 2, Joints);
            mesh.Box(8, 4, 19, 6, 6, 1, Visor, true);
            mesh.Box(7, 5, 19, 8, 4, 1, Visor, true);
            for (int x = 3; x <= 17; x += 14)
            {
                mesh.Box(x, 1, 16, 3, 3, 2, Joints);
                mesh.Box(x + 1, 2, 18, 1, 1, 1, WallTrim);
            }
            // The backpack remains readable from the game's rear camera.
            mesh.Box(4, 3, 1, 14, 10, 5, Joints);
            mesh.Box(5, 4, 0, 12, 8, 2, Wall);
            mesh.Box(7, 5, 0, 8, 1, 1, Visor, true);
            mesh.Box(7, 8, 0, 8, 1, 1, Visor, true);
            mesh.Box(5, 12, 1, 12, 1, 3, Joints);
            return mesh.Build("Peto y reactor", new Vector3(11, 0, 10) * VoxelMeshBuilder.Unit);
        }

        public static Mesh RobotHead()
        {
            var mesh = new VoxelMeshBuilder(16, 11, 15);
            mesh.Box(2, 1, 2, 12, 8, 11, Robot);
            mesh.Box(1, 8, 2, 14, 2, 11, Robot);
            mesh.Box(2, 10, 3, 12, 1, 9, Robot);
            mesh.Box(3, 0, 3, 10, 1, 8, Joints);
            mesh.Box(2, 4, 12, 12, 4, 2, Wall);
            mesh.Box(6, 2, 12, 4, 3, 2, Joints);
            mesh.Box(3, 5, 14, 10, 2, 1, Visor, true);
            mesh.Box(5, 4, 14, 6, 2, 1, Visor, true);
            mesh.Box(7, 3, 14, 2, 2, 1, Visor, true);
            mesh.Box(0, 3, 5, 2, 4, 5, Joints);
            mesh.Box(14, 3, 5, 2, 4, 5, Joints);
            mesh.Box(0, 4, 6, 1, 2, 3, Wall);
            mesh.Box(15, 4, 6, 1, 2, 3, Wall);
            mesh.Box(5, 4, 1, 6, 2, 1, Joints);
            return mesh.Build("Casco y visor", new Vector3(8, 0, 7) * VoxelMeshBuilder.Unit);
        }

        public static Mesh RobotShoulder()
        {
            var mesh = new VoxelMeshBuilder(10, 10, 12);
            mesh.Box(0, 1, 2, 10, 7, 8, Joints);
            mesh.Box(1, 2, 1, 8, 6, 10, Robot);
            mesh.Box(1, 7, 1, 8, 2, 10, Robot);
            mesh.Box(2, 9, 2, 6, 1, 8, Robot);
            mesh.Box(3, 3, 10, 4, 4, 2, Wall);
            mesh.Box(4, 4, 11, 2, 2, 1, Joints);
            mesh.Box(0, 3, 4, 1, 4, 4, Wall);
            mesh.Box(9, 3, 4, 1, 4, 4, Wall);
            return mesh.Build("Hombrera escalonada", new Vector3(5, 7, 6) * VoxelMeshBuilder.Unit);
        }

        public static Mesh RobotUpperArm()
        {
            var mesh = new VoxelMeshBuilder(6, 9, 7);
            mesh.Box(1, 0, 1, 4, 9, 5, Joints);
            mesh.Box(0, 1, 2, 6, 2, 3, Wall);
            mesh.Box(1, 3, 0, 4, 3, 1, Wall);
            mesh.Box(2, 6, 0, 2, 2, 1, WallTrim);
            return mesh.Build("Brazo mecanico", new Vector3(3, 8, 3.5f) * VoxelMeshBuilder.Unit);
        }

        public static Mesh RobotForearm()
        {
            var mesh = new VoxelMeshBuilder(8, 8, 9);
            mesh.Box(1, 0, 1, 6, 8, 7, Joints);
            mesh.Box(0, 1, 2, 8, 5, 5, Robot);
            mesh.Box(1, 1, 1, 6, 6, 7, Robot);
            mesh.Box(2, 7, 2, 4, 1, 5, Robot);
            mesh.Box(1, 2, 7, 6, 4, 2, Robot);
            mesh.Box(2, 3, 8, 4, 2, 1, Wall);
            mesh.Box(3, 3, 8, 2, 1, 1, Joints);
            return mesh.Build("Antebrazo blindado", new Vector3(4, 8, 4) * VoxelMeshBuilder.Unit);
        }

        public static Mesh RobotHand(bool left)
        {
            var mesh = new VoxelMeshBuilder(8, 6, 8);
            mesh.Box(1, 2, 1, 6, 4, 5, Joints);
            mesh.Box(2, 4, 1, 4, 2, 5, Wall);
            for (int x = 1; x <= 5; x += 2)
            {
                mesh.Box(x, 1, 4, 1, 3, 3, Wall);
                mesh.Box(x, 0, 5, 1, 2, 2, Joints);
            }
            mesh.Box(left ? 6 : 0, 2, 3, 2, 2, 3, Wall);
            return mesh.Build(left ? "Mano izquierda" : "Mano derecha", new Vector3(4, 5, 4) * VoxelMeshBuilder.Unit);
        }

        public static Mesh RobotThigh()
        {
            var mesh = new VoxelMeshBuilder(7, 8, 9);
            mesh.Box(1, 0, 1, 5, 8, 7, Joints);
            mesh.Box(0, 1, 2, 7, 6, 5, Robot);
            mesh.Box(1, 1, 1, 5, 5, 7, Robot);
            mesh.Box(1, 3, 7, 5, 4, 2, Robot);
            mesh.Box(2, 4, 8, 3, 2, 1, Robot);
            return mesh.Build("Muslo", new Vector3(3.5f, 8, 4.5f) * VoxelMeshBuilder.Unit);
        }

        public static Mesh RobotShin()
        {
            var mesh = new VoxelMeshBuilder(8, 8, 14);
            mesh.Box(1, 1, 2, 6, 7, 7, Robot);
            mesh.Box(0, 5, 7, 8, 3, 3, Joints);
            mesh.Box(1, 6, 9, 6, 2, 1, Wall);
            mesh.Box(0, 0, 1, 8, 2, 13, Joints);
            mesh.Box(1, 2, 1, 6, 2, 12, Robot);
            mesh.Box(1, 4, 2, 6, 1, 9, Robot);
            mesh.Box(2, 3, 10, 4, 1, 3, Robot);
            mesh.Box(1, 1, 13, 6, 1, 1, Wall);
            mesh.Box(1, 2, 0, 6, 2, 2, Wall);
            return mesh.Build("Espinilla y bota", new Vector3(4, 7, 5) * VoxelMeshBuilder.Unit);
        }

public static Mesh EnemyMesh(EnemyKind kind)
        {
            if (kind == EnemyKind.Boss) return BossVoxelModels.Hull();
            if (kind == EnemyKind.Gunner) return GunnerDroneVoxelModels.Body();
            bool heavy = kind == EnemyKind.Tank || kind == EnemyKind.Boss;
            bool light = kind == EnemyKind.Runner || kind == EnemyKind.Swarm;
            float width = heavy ? 1.05f : light ? .72f : .84f;
            var parts = new System.Collections.Generic.List<CombineInstance>
            {
                EnemyPiece(RobotUpper(), Vector3.zero, new Vector3(width, 1, .85f)),
                EnemyPiece(RobotHead(), Vector3.up * .75f, new Vector3(.9f, 1, .9f)),
                EnemyPiece(RobotBase(), Vector3.up * .0625f, new Vector3(width, 1, .85f))
            };
            if (kind == EnemyKind.Elite || kind == EnemyKind.Boss)
            {
                var signal = new VoxelMeshBuilder(18, 6, 4);
                signal.Box(1, 0, 1, 16, 2, 2, Robot);
                signal.Box(2, 2, 1, 2, 4, 2, Elite, true);
                signal.Box(14, 2, 1, 2, 4, 2, Elite, true);
                parts.Add(EnemyPiece(signal.Build("Identificador elite", new Vector3(9, 0, 2) * VoxelMeshBuilder.Unit),
                    new Vector3(0, 1.25f, -.18f), Vector3.one));
            }
            if (heavy)
            {
                var armor = new VoxelMeshBuilder(24, 12, 10);
                armor.Box(0, 0, 1, 5, 12, 8, Robot);
                armor.Box(19, 0, 1, 5, 12, 8, Robot);
                armor.Box(1, 8, 0, 3, 3, 10, WallTrim);
                armor.Box(20, 8, 0, 3, 3, 10, WallTrim);
                parts.Add(EnemyPiece(armor.Build("Blindaje pesado", new Vector3(12, 0, 5) * VoxelMeshBuilder.Unit),
                    new Vector3(0, .1f, 0), Vector3.one));
            }
            return CombineEnemyMeshes("Robot hostil " + kind, parts.ToArray());
        }

        public static Mesh EnemyArm() => CombineEnemyMeshes("Brazo enemigo",
            EnemyPiece(RobotShoulder(), Vector3.zero, new Vector3(.9f, 1, .85f)),
            EnemyPiece(RobotUpperArm(), Vector3.zero, new Vector3(.8f, 1, .8f)));

        public static Mesh EnemyForearm(bool left, bool cannon)
        {
            var parts = new System.Collections.Generic.List<CombineInstance>
            {
                EnemyPiece(RobotForearm(), Vector3.zero, new Vector3(.75f, 1, .8f)),
                EnemyPiece(RobotHand(left), Vector3.down * .4375f, new Vector3(.85f, 1, .85f))
            };
            if (cannon)
                parts.Add(EnemyPiece(Mount(WeaponId.NutGun), new Vector3(0, -.25f, .36f), new Vector3(.8f, .8f, 1.1f)));
            return CombineEnemyMeshes(cannon ? "Canon de antebrazo" : left ? "Antebrazo izquierdo hostil" : "Antebrazo derecho hostil",
                parts.ToArray());
        }

        public static Mesh EnemyLeg(bool lower) => CombineEnemyMeshes(lower ? "Pierna enemiga" : "Muslo enemigo",
            EnemyPiece(lower ? RobotShin() : RobotThigh(), Vector3.zero, new Vector3(.75f, 1, .8f)));

        private static CombineInstance EnemyPiece(Mesh mesh, Vector3 position, Vector3 scale) =>
            new CombineInstance { mesh = mesh, transform = Matrix4x4.TRS(position, Quaternion.identity, scale) };

        private static Mesh CombineEnemyMeshes(string name, params CombineInstance[] pieces)
        {
            var mesh = new Mesh { name = name };
            mesh.CombineMeshes(pieces, true, true);
            foreach (var piece in pieces) Object.DestroyImmediate(piece.mesh);
            Color32[] colors = mesh.colors32;
            for (int i = 0; i < colors.Length; i++)
            {
                Color32 color = colors[i];
                byte emission = color.a;
                color.a = 255;
                Color32 replacement = color.Equals(Robot) ? Wall :
                    color.Equals(Visor) || color.Equals(Nut) ? EnemyCore :
                    color.Equals(Joints) ? Enemy :
                    color.Equals(Wall) ? Joints :
                    color.Equals(WallTrim) ? Wall :
                    color.Equals(Metal) || color.Equals(Panels) ? WallTrim : color;
                replacement.a = emission;
                colors[i] = replacement;
            }
            mesh.colors32 = colors;
            return mesh;
        }


        public static Mesh Mount(WeaponId weapon)
        {
            Color32 color = weapon == WeaponId.NutGun ? Nut : weapon == WeaponId.OrbitalSaw ? Saw : weapon == WeaponId.ElectricCoil ? Coil : Missile;
            var mesh = new VoxelMeshBuilder(10, 8, 14);
            mesh.Box(2, 1, 1, 6, 6, 9, Metal);
            mesh.Box(3, 2, 9, 4, 4, 4, color, true);
            mesh.Box(2, 7, 3, 6, 1, 3, color, true);
            if (weapon == WeaponId.HomingMissiles)
            {
                mesh.Box(0, 2, 2, 3, 4, 10, Metal);
                mesh.Box(7, 2, 2, 3, 4, 10, Metal);
            }
            return mesh.Build(weapon.ToString(), new Vector3(5, 4, 6) * VoxelMeshBuilder.Unit);
        }

        public static Mesh Projectile(bool missile)
        {
            var mesh = new VoxelMeshBuilder(6, 6, 12);
            mesh.Box(1, 1, 2, 4, 4, missile ? 7 : 4, Metal);
            mesh.Box(2, 2, 0, 2, 2, 2, missile ? Missile : Nut, true);
            mesh.Box(2, 2, missile ? 9 : 6, 2, 2, 2, missile ? Missile : Nut, true);
            if (missile)
            {
                mesh.Box(0, 2, 2, 6, 2, 2, Metal);
                mesh.Box(2, 0, 2, 2, 6, 2, Metal);
            }
            return mesh.Build(missile ? "Misil guiado" : "Tuerca cinética", new Vector3(3, 3, 5) * VoxelMeshBuilder.Unit);
        }

        public static Mesh Blade()
        {
            var mesh = new VoxelMeshBuilder(17, 4, 17);
            for (int z = 0; z < 17; z++)
            for (int x = 0; x < 17; x++)
            {
                int radius = (x - 8) * (x - 8) + (z - 8) * (z - 8);
                if (radius <= 52 || (radius <= 72 && (x + z) % 3 != 0))
                    mesh.Box(x, 1, z, 1, 2, 1, radius > 43 ? Saw : Metal, radius > 43);
            }
            mesh.Box(6, 0, 6, 5, 4, 5, Saw, true);
            return mesh.Build("Sierra dentada", new Vector3(8.5f, 2, 8.5f) * VoxelMeshBuilder.Unit);
        }

        public static Mesh TerminalBody()
        {
            var mesh = new VoxelMeshBuilder(28, 40, 26);
            // Cabinet, reinforced feet and the recessed service door.
            mesh.Box(1, 0, 1, 26, 3, 24, Terminal);
            mesh.Box(3, 3, 4, 22, 14, 20, Terminal);
            mesh.Box(7, 4, 3, 14, 11, 1, Joints);
            mesh.Box(8, 5, 2, 12, 9, 2, Terminal);
            mesh.Box(18, 7, 1, 1, 4, 2, WallTrim);
            mesh.Box(8, 1, 0, 12, 3, 2, Joints);
            for (int x = 9; x < 20; x += 2) mesh.Box(x, 1, 0, 1, 3, 1, Wall);
            for (int side = 0; side < 2; side++)
            {
                int x = side == 0 ? 0 : 21;
                mesh.Box(x, 0, 0, 7, 5, 26, Terminal);
                mesh.Box(x + 1, 5, 1, 5, 1, 23, Wall);
                mesh.Box(x + 1, 6, 2, 5, 1, 21, Terminal);
                mesh.Box(x + 1, 7, 2, 5, 9, 2, Joints);
                mesh.Box(x + 2, 8, 1, 3, 7, 2, Terminal);
                mesh.Box(x + 3, 8, 0, 1, 1, 1, WallTrim);
                mesh.Box(x + 3, 14, 0, 1, 1, 1, WallTrim);
            }

            // The keyboard deck steps upward toward the monitor.
            mesh.Box(1, 17, 0, 26, 2, 13, Terminal);
            mesh.Box(2, 19, 3, 24, 1, 10, Wall);
            mesh.Box(2, 20, 7, 24, 1, 6, Wall);
            mesh.Box(2, 21, 10, 24, 1, 3, Terminal);
            mesh.Box(4, 19, 1, 20, 1, 7, Joints);
            for (int row = 0; row < 3; row++)
            for (int key = 0; key < 9; key++)
            {
                Color32 color = key < 2 || key > 6 ? Uncommon : Panels;
                mesh.Box(5 + key * 2, 20, 2 + row * 2, 1, 1, 1, color);
            }
            mesh.Box(10, 20, 1, 8, 1, 1, Panels);
            mesh.Box(2, 20, 1, 1, 2, 6, Terminal);
            mesh.Box(25, 20, 1, 1, 2, 6, Terminal);
            mesh.Box(4, 20, 7, 20, 1, 3, Joints);
            foreach (int x in new[] { 5, 10, 20 })
            {
                mesh.Box(x, 21, 5, 2, 1, 3, Wall);
                mesh.Box(x, 21, 4, 1, 1, 1, WallTrim);
            }
            mesh.Box(24, 20, 3, 2, 2, 5, Joints);

            // Monitor housing, inset bezel and layered top plates.
            mesh.Box(2, 19, 8, 24, 19, 17, Terminal);
            mesh.Box(1, 36, 8, 26, 2, 17, Wall);
            mesh.Box(2, 38, 9, 24, 1, 15, Terminal);
            mesh.Box(3, 39, 10, 6, 1, 13, Wall);
            mesh.Box(10, 39, 10, 8, 1, 13, Terminal);
            mesh.Box(19, 39, 10, 6, 1, 13, Wall);
            mesh.Box(2, 22, 3, 2, 16, 5, Wall);
            mesh.Box(24, 22, 3, 2, 16, 5, Wall);
            mesh.Box(4, 22, 3, 20, 2, 5, Wall);
            mesh.Box(4, 36, 3, 20, 2, 5, Wall);
            mesh.Box(4, 24, 4, 1, 12, 4, Joints);
            mesh.Box(23, 24, 4, 1, 12, 4, Joints);
            mesh.Box(5, 24, 6, 18, 1, 2, Joints);
            mesh.Box(5, 35, 6, 18, 1, 2, Joints);
            mesh.Box(5, 25, 7, 18, 10, 1, Joints);

            // Side grilles, external conduits and their metal clamps.
            for (int side = 0; side < 2; side++)
            {
                int x = side == 0 ? 1 : 26;
                mesh.Box(x, 26, 13, 1, 9, 10, Joints);
                mesh.Box(x, 6, 13, 1, 9, 10, Joints);
                for (int y = 0; y < 4; y++)
                {
                    mesh.Box(x, 27 + y * 2, 13, 1, 1, 10, Terminal);
                    mesh.Box(x, 7 + y * 2, 13, 1, 1, 10, Terminal);
                }
            }
            mesh.Box(26, 14, 12, 2, 14, 2, Joints);
            mesh.Box(26, 14, 21, 2, 14, 2, Joints);
            mesh.Box(26, 13, 5, 2, 2, 18, Joints);
            mesh.Box(26, 16, 5, 2, 2, 8, Joints);
            mesh.Box(25, 26, 11, 3, 2, 4, Wall);
            mesh.Box(25, 26, 20, 3, 2, 4, Wall);
            mesh.Box(25, 12, 4, 3, 4, 3, Wall);
            mesh.Box(24, 6, 2, 3, 4, 1, Joints);

            // Worn steel rails and caution paint on the service cabinet.
            mesh.Box(7, 4, 2, 14, 1, 1, WallTrim);
            mesh.Box(8, 13, 2, 12, 1, 1, WallTrim);
            mesh.Box(2, 18, 0, 24, 1, 1, Joints);
            for (int x = 4; x < 24; x += 4) mesh.Box(x, 18, 0, 2, 1, 1, Nut);
            mesh.Box(4, 37, 7, 20, 1, 1, Metal);
            foreach (int x in new[] { 1, 26 })
            {
                mesh.Box(x, 35, 12, 1, 1, 12, Metal);
                mesh.Box(x, 25, 12, 1, 1, 12, WallTrim);
                foreach (int z in new[] { 12, 23 })
                {
                    mesh.Box(x, 26, z, 1, 1, 1, WallTrim);
                    mesh.Box(x, 34, z, 1, 1, 1, WallTrim);
                }
            }
            return mesh.Build("Terminal industrial", new Vector3(14, 0, 13) * VoxelMeshBuilder.Unit);
        }

        public static Mesh TerminalDisplay()
        {
            var mesh = new VoxelMeshBuilder(28, 40, 26);
            mesh.Box(5, 24, 6, 18, 12, 1, TerminalGlass);
            mesh.Box(5, 24, 5, 18, 1, 1, Panels, true);
            mesh.Box(5, 35, 5, 18, 1, 1, Panels, true);
            mesh.Box(5, 25, 5, 1, 10, 1, Uncommon, true);
            mesh.Box(22, 25, 5, 1, 10, 1, Uncommon, true);
            string[] code =
            {
                "1111111100011100", "1011000000010100", "1001111000000000", "1001110001111000",
                "1000000011010000", "1011100000011100", "1010110001110000", "1000000000010100",
                "1011111001111100", "1111000000000010"
            };
            for (int row = 0; row < code.Length; row++)
            for (int column = 0; column < code[row].Length; column++)
                if (code[row][column] == '1') mesh.Box(6 + column, 34 - row, 5, 1, 1, 1, Uncommon, true);
            mesh.Box(24, 20, 2, 1, 1, 1, Panels, true);
            mesh.Box(24, 21, 2, 1, 1, 1, Uncommon, true);
            mesh.Box(25, 7, 1, 1, 2, 1, Uncommon, true);
            return mesh.Build("Pantalla de diagnostico", new Vector3(14, 0, 13) * VoxelMeshBuilder.Unit);
        }

        public static Mesh Generator()
        {
            var mesh = new VoxelMeshBuilder(20, 24, 20);
            mesh.Box(1, 0, 1, 18, 4, 18, Terminal);
            mesh.Box(4, 4, 4, 12, 12, 12, Terminal);
            mesh.Box(6, 15, 6, 8, 8, 8, Elite, true);
            mesh.Box(4, 22, 4, 12, 2, 12, Terminal);
            return mesh.Build("Generador", new Vector3(10, 0, 10) * VoxelMeshBuilder.Unit);
        }

        public static Mesh Plate()
        {
            var mesh = new VoxelMeshBuilder(16, 1, 16);
            mesh.Box(0, 0, 0, 16, 1, 16, Wall);
            for (int i = 0; i < 16; i += 3)
            {
                mesh.Box(i, 0, 0, 1, 1, 16, WallTrim);
                mesh.Box(0, 0, i, 16, 1, 1, WallTrim);
            }
            return mesh.Build("Placa", new Vector3(8, 0, 8) * VoxelMeshBuilder.Unit);
        }

        public static Mesh PortalRing(bool frame)
        {
            const int side = 66;
            var mesh = new VoxelMeshBuilder(side, side, 8);
            for (int y = 0; y < side; y++)
            for (int x = 0; x < side; x++)
            {
                int dx = x - 33, dy = y - 33;
                int r = dx * dx + dy * dy;
                if (frame && r >= 720 && r <= 1030) mesh.Box(x, y, 0, 1, 1, 8, PortalFrame);
                if (!frame && r >= 190 && r <= 760 && ((Mathf.Atan2(dy, dx) * 5 + Mathf.Sqrt(r) * .58f) % 5 + 5) % 5 < 2.7f)
                    mesh.Box(x, y, 3, 1, 1, 2, PortalVortex, true);
            }
            return mesh.Build(frame ? "Arco dimensional" : "Vórtice", new Vector3(33, 33, 4) * VoxelMeshBuilder.Unit);
        }
    }
}

