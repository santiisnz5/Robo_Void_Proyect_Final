using System;
using UnityEngine;

namespace RobotSurvivor.Prototype
{
    [Serializable] public sealed class ArenaBox
    {
        public Vector3 position;
        public Vector3 size = Vector3.one;
    }
    [Serializable] public sealed class StageDefinition
    {
        public string title;
        [TextArea] public string briefing;
        public Vector3 spawn;
        [Tooltip("0 utiliza la semilla predeterminada del sector.")] public int terrainSeed;
        public ArenaBox[] obstacles;
        [Range(0, 8)] public int hazardCount;
    }
    [CreateAssetMenu(menuName = "Robot Survivor/Cuatro fases")]
    public sealed class StageCatalog : ScriptableObject
    {
        public StageDefinition[] stages;
        public string ValidateCatalog()
        {
            if (stages == null || stages.Length != 4) return "Se necesitan cuatro fases.";
            for (int i = 0; i < stages.Length; i++)
            {
                var s = stages[i];
                if (s == null || string.IsNullOrEmpty(s.title) || s.obstacles == null || s.hazardCount < 0 || s.hazardCount > 8)
                    return "Datos incompletos de fase " + (i + 1);
                foreach (var box in s.obstacles) if (box == null || box.size.x <= 0 || box.size.y <= 0 || box.size.z <= 0) return "Obstaculo invalido en fase " + (i + 1);
            }
            return null;
        }
    }
}
