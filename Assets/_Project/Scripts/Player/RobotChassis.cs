using System.Collections.Generic;
using UnityEngine;

namespace RobotSurvivor.Prototype
{
    public enum RobotChassisId { Centinela, Espectro, Bastion, AeroX, TeslaV, Pyros, Azel, BioCore }

    internal sealed class RobotChassis
    {
        private static readonly RobotChassis[] catalog =
        {
            new RobotChassis("Centinela", "Chasis industrial", "La unidad original de la fábrica. Su blindaje naranja de alta visibilidad destaca entre la maquinaria.", VoxelPalette.Robot, 1f),
            new RobotChassis("Espectro", "Chasis de inspección", "Una unidad de acabado azul, con hombreras compactas para inspeccionar conductos y cámaras de servicio.", new Color32(71, 158, 255, 255), .78f),
            new RobotChassis("Bastión", "Chasis de seguridad", "Una unidad violeta de vigilancia, reconocible por sus hombreras anchas y su silueta más robusta.", new Color32(191, 111, 255, 255), 1.22f),
            new RobotChassis("Aero-X", "Chasis de evasión", "Un explorador compacto con aletas estabilizadoras. Su blindaje ligero le permite moverse entre hordas con más rapidez.", AeroXVoxelModels.Amber, 1f, 1.25f, .8f, startingWeapon: WeaponId.WindNeedler),
            new RobotChassis("Tesla-V", "Chasis de control", "Un especialista que canaliza energía por un reactor asimétrico. Sus bobinas extienden los rayos y las zonas de daño.", TeslaVVoxelModels.Energy, 1f, energyAffinity: true, startingWeapon: WeaponId.InductionNet),
            new RobotChassis("Pyros", "Tanque de corto alcance", "Un chasis de fundición hecho para resistir en primera línea. Su núcleo eleva la temperatura de los enemigos cercanos.", PyrosVoxelModels.Crimson, 1f, healthMultiplier: 1.25f, startingWeapon: WeaponId.SlagCannon),
            new RobotChassis("Azel", "Asesina táctica", "Placas angulares y estabilizadores de precisión. Azel aprovecha cada baja para acelerar y cruzar entre disparos.", AzelVoxelModels.Cobalt, 1f, criticalChance: .20f, startingWeapon: WeaponId.CobaltStinger),
            new RobotChassis("Bio-Core", "Tanque de absorción", "Una unidad pesada con un reactor expuesto. Sus pulsos frenan a la horda y su blindaje recupera energía de los impactos.", BioCoreVoxelModels.ReactorGreen, 1f, baseArmor: RadioactivePulse.BaseArmor, startingWeapon: WeaponId.IsotopeEmitter)
        };

        public static int Count => catalog.Length;
        public static bool Contains(RobotChassisId id) => (uint)id < catalog.Length;
        public static RobotChassis Get(RobotChassisId id) => catalog[(int)id];

        public readonly string Name, Model, Description;
        public readonly Color32 Armor;
        public readonly float ShoulderWidth;
        public readonly float MovementMultiplier, HealthMultiplier;
        public readonly bool EnergyAffinity;
        public readonly float CriticalChance, BaseArmor;
        public readonly WeaponId StartingWeapon;
        public const float EnergyDamageBonus = .20f, AreaRadiusBonus = .20f;
        public const int CoilJumpBonus = 1;

        private RobotChassis(string name, string model, string description, Color32 armor, float shoulderWidth,
            float movementMultiplier = 1, float healthMultiplier = 1, bool energyAffinity = false, float criticalChance = 0,
            float baseArmor = 0, WeaponId startingWeapon = WeaponId.NutGun)
        {
            Name = name;
            Model = model;
            Description = description;
            Armor = armor;
            ShoulderWidth = shoulderWidth;
            MovementMultiplier = movementMultiplier;
            HealthMultiplier = healthMultiplier;
            EnergyAffinity = energyAffinity;
            CriticalChance = criticalChance;
            BaseArmor = baseArmor;
            StartingWeapon = startingWeapon;
        }

        public float BaseHealth(PrototypeSettings settings) => settings.playerHealth * HealthMultiplier;
        public float BaseSpeed(PrototypeSettings settings) => settings.moveSpeed * MovementMultiplier;
    }

    internal sealed class RobotChassisMeshes : System.IDisposable
    {
        private readonly Dictionary<(Mesh, RobotChassisId, bool), Mesh> variants = new Dictionary<(Mesh, RobotChassisId, bool), Mesh>();
        private readonly Dictionary<int, Mesh> floatingRings = new Dictionary<int, Mesh>();
        private readonly HashSet<Mesh> body;
        private readonly VoxelArtSet art;
        private readonly Mesh shoulder;
        private Mesh aeroBoot;

        public RobotChassisMeshes(VoxelArtSet art)
        {
            this.art = art;
            shoulder = art.robotShoulder;
            body = new HashSet<Mesh> { art.robot, art.robotTorso, art.robotHead, shoulder,
                art.robotForearm, art.robotUpperArm, art.robotThigh, art.robotShin };
        }

        public bool IsBody(Mesh mesh) => mesh != null && body.Contains(mesh);

        internal Mesh AeroBoot
        {
            get
            {
                if (aeroBoot != null) return aeroBoot;
                aeroBoot = AeroXVoxelModels.Boot();
                aeroBoot.UploadMeshData(true);
                return aeroBoot;
            }
        }

        public Mesh FloatingRing(int radius)
        {
            if (floatingRings.TryGetValue(radius, out var mesh)) return mesh;
            mesh = TeslaVVoxelModels.FloatingRing(radius);
            mesh.UploadMeshData(true);
            floatingRings.Add(radius, mesh);
            return mesh;
        }

        public Mesh For(MeshFilter part, Mesh source, RobotChassisId id)
        {
            if (id == RobotChassisId.Centinela || !IsBody(source)) return source;
            bool left = id == RobotChassisId.TeslaV && part.name.EndsWith(" Izquierda", System.StringComparison.Ordinal);
            var key = (source, id, left);
            if (variants.TryGetValue(key, out var existing)) return existing;

            var chassis = RobotChassis.Get(id);
            if (id == RobotChassisId.AeroX || id == RobotChassisId.TeslaV || id == RobotChassisId.Azel || id == RobotChassisId.BioCore)
            {
                Mesh customPart = id switch
                {
                    RobotChassisId.AeroX => BuildAeroPart(source),
                    RobotChassisId.Azel => BuildAzelPart(source),
                    RobotChassisId.BioCore => BuildBioCorePart(source),
                    _ => BuildTeslaPart(source, left)
                };
                customPart.UploadMeshData(true);
                variants.Add(key, customPart);
                return customPart;
            }
            bool pyros = id == RobotChassisId.Pyros;
            if (pyros)
            {
                Mesh plate = source == art.robotTorso ? PyrosVoxelModels.Torso() : source == art.robotHead
                    ? PyrosVoxelModels.Helmet() : source == shoulder ? PyrosVoxelModels.Shoulder() : null;
                if (plate != null)
                {
                    plate.UploadMeshData(true);
                    variants.Add(key, plate);
                    return plate;
                }
            }
            if (source == art.robotUpperArm) return source;
            var colors = source.colors32;
            var armor = VoxelPalette.Robot;
            for (int i = 0; i < colors.Length; i++)
            {
                var c = colors[i];
                if (c.r == armor.r && c.g == armor.g && c.b == armor.b)
                    colors[i] = new Color32(chassis.Armor.r, chassis.Armor.g, chassis.Armor.b, c.a);
            }
            var mesh = Object.Instantiate(source);
            mesh.name = source.name + " · " + chassis.Name;
            mesh.colors32 = colors;
            if (source == shoulder)
            {
                var vertices = mesh.vertices;
                float center = source.bounds.center.x;
                for (int i = 0; i < vertices.Length; i++)
                    vertices[i].x = center + (vertices[i].x - center) * chassis.ShoulderWidth;
                mesh.vertices = vertices;
                mesh.RecalculateBounds();
            }
            mesh.UploadMeshData(true);
            variants.Add(key, mesh);
            return mesh;
        }

        private Mesh BuildBioCorePart(Mesh source)
        {
            if (source == art.robot) return BioCoreVoxelModels.Waist();
            if (source == art.robotTorso) return BioCoreVoxelModels.Torso();
            if (source == art.robotHead) return BioCoreVoxelModels.Helmet();
            if (source == shoulder) return BioCoreVoxelModels.Shoulder();
            if (source == art.robotUpperArm) return BioCoreVoxelModels.UpperArm();
            if (source == art.robotForearm) return BioCoreVoxelModels.Forearm();
            if (source == art.robotThigh) return BioCoreVoxelModels.Thigh();
            return BioCoreVoxelModels.Shin();
        }

        private Mesh BuildAzelPart(Mesh source)
        {
            if (source == art.robot) return AzelVoxelModels.Waist();
            if (source == art.robotTorso) return AzelVoxelModels.Torso();
            if (source == art.robotHead) return AzelVoxelModels.Helmet();
            if (source == shoulder) return AzelVoxelModels.Shoulder();
            if (source == art.robotUpperArm) return AzelVoxelModels.UpperArm();
            if (source == art.robotForearm) return AzelVoxelModels.Forearm();
            if (source == art.robotThigh) return AzelVoxelModels.Thigh();
            return AzelVoxelModels.Shin();
        }

        private Mesh BuildTeslaPart(Mesh source, bool left)
        {
            if (source == art.robot) return TeslaVVoxelModels.Waist();
            if (source == art.robotTorso) return TeslaVVoxelModels.Torso();
            if (source == art.robotHead) return TeslaVVoxelModels.Helmet();
            if (source == shoulder) return TeslaVVoxelModels.Shoulder(left);
            if (source == art.robotUpperArm) return TeslaVVoxelModels.UpperArm(left);
            if (source == art.robotForearm) return TeslaVVoxelModels.Forearm(left);
            if (source == art.robotThigh) return TeslaVVoxelModels.Thigh(left);
            return TeslaVVoxelModels.Shin();
        }

        private Mesh BuildAeroPart(Mesh source)
        {
            if (source == art.robot) return AeroXVoxelModels.Waist();
            if (source == art.robotTorso) return AeroXVoxelModels.Torso();
            if (source == art.robotHead) return AeroXVoxelModels.Helmet();
            if (source == shoulder) return AeroXVoxelModels.Shoulder();
            if (source == art.robotUpperArm) return AeroXVoxelModels.UpperArm();
            if (source == art.robotForearm) return AeroXVoxelModels.Forearm();
            if (source == art.robotThigh) return AeroXVoxelModels.Thigh();
            return AeroXVoxelModels.Shin();
        }

        public void Dispose()
        {
            if (aeroBoot != null) Object.Destroy(aeroBoot);
            foreach (var mesh in variants.Values) Object.Destroy(mesh);
            variants.Clear();
            foreach (var mesh in floatingRings.Values) Object.Destroy(mesh);
            floatingRings.Clear();
        }
    }
}
