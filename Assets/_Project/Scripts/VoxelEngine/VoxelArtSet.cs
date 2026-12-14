using UnityEngine;
using UnityEngine.Rendering;

namespace RobotSurvivor.Prototype
{
    public sealed class VoxelArtSet : ScriptableObject
    {
        public Material surface, effects, enemySurface, terminalSurface;
        public Mesh floor, wall, computer, screen, beacon, generator, plate, portalFrame, vortex, portalCore;
        public Mesh robot, robotTorso, crystal, nut, missile, blade, enemyShot;
        public Mesh robotHead, robotShoulder, robotUpperArm, robotForearm, robotLeftHand, robotRightHand, robotThigh, robotShin;
        public Mesh enemyArm, enemyLeftForearm, enemyRightForearm, enemyGunForearm, enemyThigh, enemyShin;
        public Mesh bossHull, bossTurret, bossCannons, bossTrack;
        public Mesh droneFanHousing, dronePropeller, droneExhaust;
        public Mesh[] enemies, weaponMounts;
        public Mesh[] weaponProjectiles;
        public Mesh acidPuddle;
        public Mesh[] weaponImpacts;

        public GameObject Place(string title, Mesh mesh, Transform parent, Vector3 localPosition, int layer = 0)
        {
            var go = new GameObject(title) { layer = layer };
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = surface;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return go;
        }
    }
}

