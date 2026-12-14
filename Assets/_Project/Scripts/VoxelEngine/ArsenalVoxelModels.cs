using UnityEngine;

namespace RobotSurvivor.Prototype
{
    public static class ArsenalVoxelModels
    {
        public static Mesh Fragment(WeaponId id)
        {
            var b = new VoxelMeshBuilder(4,4,4);
            b.Box(0,0,0,4,4,4,ArsenalCatalog.Color(id),true);
            return b.Build("Fragmento "+id,Vector3.one*.125f);
        }
        public static Mesh Mount(WeaponId id)
        {
            var b = new VoxelMeshBuilder(24, 24, 32);
            var c = ArsenalCatalog.Color(id);
            b.Box(3, 0, 3, 18, 4, 19, VoxelPalette.Joints);
            b.Box(4, 4, 4, 16, 11, 17, VoxelPalette.Metal);
            b.Box(6, 15, 6, 12, 3, 13, VoxelPalette.WallTrim);
            b.Box(3, 7, 7, 2, 5, 10, c, true);
            b.Box(19, 7, 7, 2, 5, 10, c, true);
            switch (id)
            {
                case WeaponId.OrbitalSaw:
                case WeaponId.RicochetDisc:
                    b.Box(7, 9, 17, 10, 3, 15, VoxelPalette.Joints);
                    for (int x = 3; x < 21; x += 3) b.Box(x, 18, 4, 2, 3, 18, c, true);
                    break;
                case WeaponId.ElectricCoil:
                case WeaponId.GravityPulse:
                    for (int y = 6; y < 24; y += 4) b.Box(7, y, 8, 10, 2, 10, y == 22 ? c : VoxelPalette.Metal, y == 22);
                    b.Box(10, 15, 11, 4, 9, 4, c, true);
                    break;
                case WeaponId.HomingMissiles:
                case WeaponId.MagneticMineLayer:
                    for (int x = 5; x <= 14; x += 9)
                    { b.Box(x, 5, 18, 5, 7, 12, VoxelPalette.Joints); b.Box(x + 1, 6, 29, 3, 5, 2, c, true); }
                    break;
                case WeaponId.AcidMortar:
                    b.Box(7, 12, 12, 10, 10, 10, VoxelPalette.Joints);
                    b.Box(9, 21, 14, 6, 2, 6, c, true);
                    break;
                case WeaponId.MicroDroneBay:
                    b.Box(0, 14, 1, 24, 3, 23, VoxelPalette.WallTrim);
                    for (int x = 2; x < 22; x += 6) b.Box(x, 17, 4, 3, 1, 18, c, true);
                    break;
                case WeaponId.WindNeedler:
                    foreach (int x in new[] { 5, 15 })
                    {
                        b.Box(x, 7, 17, 4, 4, 15, VoxelPalette.Joints);
                        b.Box(x, 11, 20, 4, 1, 11, VoxelPalette.Metal);
                        b.Box(x + 1, 8, 30, 2, 2, 2, c, true);
                    }
                    b.Box(8, 16, 10, 8, 2, 8, c, true);
                    break;
                case WeaponId.InductionNet:
                    foreach (int x in new[] { 5, 15 })
                    {
                        b.Box(x, 10, 14, 4, 11, 9, VoxelPalette.Joints);
                        b.Box(x, 19, 19, 4, 4, 7, c, true);
                        b.Box(x, 13, 22, 4, 3, 4, VoxelPalette.Metal);
                    }
                    b.Box(9, 11, 21, 6, 5, 3, c, true);
                    break;
                case WeaponId.SlagCannon:
                    b.Box(5, 5, 18, 14, 12, 13, VoxelPalette.Joints);
                    b.Box(8, 7, 24, 8, 8, 8, VoxelPalette.WallTrim);
                    b.Box(9, 8, 31, 6, 6, 1, c, true);
                    for (int z = 5; z < 22; z += 4) b.Box(5, 15, z, 14, 5, 2, VoxelPalette.Metal);
                    break;
                case WeaponId.CobaltStinger:
                    b.Box(8, 8, 17, 8, 4, 15, VoxelPalette.Joints);
                    b.Box(10, 11, 17, 4, 2, 15, c, true);
                    b.Box(9, 16, 10, 6, 5, 7, VoxelPalette.WallTrim);
                    b.Box(10, 17, 16, 4, 3, 1, c, true);
                    break;
                case WeaponId.IsotopeEmitter:
                    b.Box(5, 6, 16, 14, 14, 9, VoxelPalette.Joints);
                    b.Box(7, 8, 24, 10, 10, 3, c, true);
                    b.Box(9, 10, 26, 6, 6, 2, VoxelPalette.WallTrim);
                    b.Box(10, 11, 27, 4, 4, 1, c, true);
                    break;
                default:
                    b.Box(7, 6, 18, 10, 9, 13, VoxelPalette.Joints);
                    b.Box(9, 8, 20, 6, 5, 12, VoxelPalette.Metal);
                    b.Box(10, 9, 31, 4, 3, 1, c, true);
                    if (id == WeaponId.PneumaticNailer) b.Box(10, 15, 12, 4, 5, 19, VoxelPalette.WallTrim);
                    break;
            }
            return b.Build("Módulo " + id, new Vector3(.75f, .3f, .5f));
        }

        public static Mesh Projectile(WeaponId id)
        {
            var c = ArsenalCatalog.Color(id);
            if (id == WeaponId.PlasmaRadiator || id == WeaponId.GravityPulse)
            {
                var cube = new VoxelMeshBuilder(4,4,4);
                cube.Box(0,0,0,4,4,4,c,true);
                return cube.Build("Partícula cúbica "+id,Vector3.one*.125f);
            }
            if (id == WeaponId.MicroDroneBay)
            {
                var drone = new VoxelMeshBuilder(24, 10, 20);
                drone.Box(7, 2, 3, 10, 6, 14, VoxelPalette.Metal);
                foreach (int x in new[] { 0, 18 })
                { drone.Box(x, 4, 1, 6, 2, 18, VoxelPalette.Joints); drone.Box(x + 1, 5, 3, 4, 1, 14, c, true); }
                drone.Box(9, 4, 17, 6, 3, 3, c, true);
                return drone.Build("Micro-drone", new Vector3(.75f, .3125f, .625f));
            }
            if (id == WeaponId.RicochetDisc || id == WeaponId.OrbitalSaw || id == WeaponId.MagneticMineLayer)
            {
                var disc = new VoxelMeshBuilder(16, 6, 16);
                for (int z = 0; z < 16; z++) for (int x = 0; x < 16; x++)
                {
                    float r = (new Vector2(x - 7.5f, z - 7.5f)).magnitude;
                    if (r > 7.8f) continue;
                    disc.Box(x, 2, z, 1, 2, 1, r > 5.5f ? VoxelPalette.Metal : c, r <= 5.5f);
                }
                disc.Box(5, 1, 5, 6, 4, 6, VoxelPalette.Joints);
                disc.Box(6, 5, 6, 4, 1, 4, c, true);
                return disc.Build("Disco / mina " + id, new Vector3(.5f, .1875f, .5f));
            }
            var b = new VoxelMeshBuilder(8, 12, 32);
            if (id == WeaponId.AcidMortar)
            {
                b.Box(1, 1, 12, 6, 10, 8, VoxelPalette.Metal);
                b.Box(0, 3, 13, 8, 5, 6, c, true);
                b.Box(2, 10, 14, 4, 2, 4, VoxelPalette.Joints);
            }
            else if (id == WeaponId.PneumaticNailer)
            {
                b.Box(3, 5, 1, 2, 2, 30, VoxelPalette.Metal);
                b.Box(2, 4, 25, 4, 4, 7, c, true);
            }
            else if (id == WeaponId.WindNeedler)
            {
                b.Box(3, 5, 3, 2, 2, 24, VoxelPalette.Metal);
                b.Box(2, 4, 5, 4, 4, 9, c, true);
                b.Box(3, 5, 27, 2, 2, 4, c, true);
            }
            else if (id == WeaponId.SlagCannon)
            {
                b.Box(1, 3, 10, 6, 6, 11, VoxelPalette.Joints);
                b.Box(2, 4, 8, 4, 4, 15, c, true);
                b.Box(0, 5, 13, 8, 2, 6, c, true);
            }
            else
            {
                b.Box(2, 3, 10, 4, 6, 12, VoxelPalette.Metal);
                b.Box(1, 4, 12, 6, 4, 8, c, true);
            }
            return b.Build("Proyectil " + id, new Vector3(.25f, .375f, 1));
        }

        public static Mesh Puddle()
        {
            var b = new VoxelMeshBuilder(32, 4, 32);
            for (int z = 0; z < 32; z++) for (int x = 0; x < 32; x++)
            {
                if ((new Vector2(x - 15.5f, z - 15.5f)).sqrMagnitude > 240) continue;
                b.Box(x, 0, z, 1, 1, 1, ArsenalCatalog.Color(WeaponId.AcidMortar), true);
                if ((x * 13 + z * 7) % 37 == 0) b.Box(x, 1, z, 1, 3, 1, ArsenalCatalog.Color(WeaponId.AcidMortar), true);
            }
            return b.Build("Charco voxel burbujeante", new Vector3(1, 0, 1));
        }
    }
}
