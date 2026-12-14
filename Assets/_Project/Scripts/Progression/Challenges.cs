using System.Collections.Generic;

namespace RobotSurvivor.Prototype
{
    public enum ChallengeMetric
    {
        SectorReached, Kills, Victory, ElitesDefeated, MinibossesDefeated, ComputersUsed, ScrapSearched,
        BeaconsActivated, GeneratorsDefended, Exploration, Level, GuardiansDefeated, Count
    }

    public enum UnlockCategory { Chassis, Weapon, Strength, Item }

    public sealed class ChallengeDefinition
    {
        public string Title { get; }
        public string Objective { get; }
        public UnlockCategory Category { get; }
        public int RewardId { get; }
        public int Target { get; }
        internal ChallengeMetric Metric { get; }
        internal int Sector { get; }
        internal int PreviousIndex { get; }
        internal string SaveId => Category + "." + RewardId;
        internal int ProgressVersion { get; }

        internal ChallengeDefinition(string title, UnlockCategory category, int rewardId,
            string objective, ChallengeMetric metric, int target, int sector = 0, int previousIndex = -1,
            int progressVersion = 1)
        {
            Title = title;
            Category = category;
            RewardId = rewardId;
            Objective = objective;
            Metric = metric;
            Target = target;
            Sector = sector;
            PreviousIndex = previousIndex;
            ProgressVersion = progressVersion;
        }

        public string ProgressText(int value)
        {
            if (value < 0) return "—";
            if (Metric == ChallengeMetric.Exploration) return $"{System.Math.Min(value, Target)}% / {Target}%";
            return $"{System.Math.Min(value, Target)} / {Target}";
        }

        public string RewardName(GameCatalog catalog)
        {
            switch (Category)
            {
                case UnlockCategory.Chassis: return RobotChassis.Get((RobotChassisId)RewardId).Name;
                case UnlockCategory.Weapon: return catalog.Weapon((WeaponId)RewardId).title;
                case UnlockCategory.Strength: return catalog.Strength((StrengthId)RewardId).title;
                default:
                    foreach (var item in catalog.items)
                        if ((int)item.effect == RewardId) return item.title;
                    return ((ItemEffect)RewardId).ToString();
            }
        }
    }

    public static class Challenges
    {
        private static readonly ChallengeDefinition[] definitions =
        {
            new("Primer contacto", UnlockCategory.Chassis, (int)RobotChassisId.Espectro,
                "Elimina a 220 enemigos en la fase 1.", ChallengeMetric.Kills, 220, sector: 1, previousIndex: 0),
            new("Nuevo sector", UnlockCategory.Chassis, (int)RobotChassisId.Bastion,
                "Llega a la fase 4.", ChallengeMetric.SectorReached, 4, previousIndex: 3),
            new("Cartógrafo", UnlockCategory.Chassis, (int)RobotChassisId.AeroX,
                "Explora el 85% del mapa de la fase 1.", ChallengeMetric.Exploration, 85, sector: 1, previousIndex: 1),
            new("Acceso remoto", UnlockCategory.Chassis, (int)RobotChassisId.TeslaV,
                "Recoge ítems de 10 computadoras en la fase 2.", ChallengeMetric.ComputersUsed, 10, sector: 2, previousIndex: 0),
            new("Saturación de fuego", UnlockCategory.Strength, (int)StrengthId.Projectiles,
                "Alcanza el nivel 20 en una partida.", ChallengeMetric.Level, 20, previousIndex: 2),
            new("Cazacoronas", UnlockCategory.Chassis, (int)RobotChassisId.Pyros,
                "Derrota a 18 élites en una partida.", ChallengeMetric.ElitesDefeated, 18, previousIndex: 0),
            new("Artillería pesada", UnlockCategory.Weapon, (int)WeaponId.HomingMissiles,
                "Elimina a 650 enemigos en una partida.", ChallengeMetric.Kills, 650, previousIndex: 0),
            new("Sector carmesí", UnlockCategory.Strength, (int)StrengthId.Lifesteal,
                "Derrota a los 2 minijefes en la fase 3.", ChallengeMetric.MinibossesDefeated, 2, sector: 3, previousIndex: 1),
            new("Línea de defensa", UnlockCategory.Weapon, (int)WeaponId.IndustrialLaser,
                "Defiende 3 generadores en una partida.", ChallengeMetric.GeneratorsDefended, 3, previousIndex: 0),
            new("Señal restablecida", UnlockCategory.Weapon, (int)WeaponId.MagneticMineLayer,
                "Activa 9 balizas en una partida.", ChallengeMetric.BeaconsActivated, 9),
            new("Blindaje de emergencia", UnlockCategory.Item, (int)ItemEffect.Shield,
                "Derrota a 12 élites en la fase 3.", ChallengeMetric.ElitesDefeated, 12, sector: 3, progressVersion: 2),
            new("Piezas recuperadas", UnlockCategory.Item, (int)ItemEffect.StaticShock,
                "Registra 35 montones de chatarra en una partida.", ChallengeMetric.ScrapSearched, 35, previousIndex: 0),
            new("Rumbo al guardián", UnlockCategory.Item, (int)ItemEffect.Reactor,
                "Derrota a 6 minijefes en una partida.", ChallengeMetric.MinibossesDefeated, 6, previousIndex: 1),
            new("Precisión táctica", UnlockCategory.Chassis, (int)RobotChassisId.Azel,
                "Elimina a 1.200 enemigos en una partida.", ChallengeMetric.Kills, 1200, previousIndex: 0),
            new("Cazagigantes", UnlockCategory.Weapon, (int)WeaponId.MicroDroneBay,
                "Derrota a 4 guardianes en una partida.", ChallengeMetric.GuardiansDefeated, 4, progressVersion: 2),
            new("Escape completado", UnlockCategory.Chassis, (int)RobotChassisId.BioCore,
                "Escapa por el portal final.", ChallengeMetric.Victory, 1, previousIndex: 2)
        };

        public static IReadOnlyList<ChallengeDefinition> All { get; } = System.Array.AsReadOnly(definitions);

        public static ChallengeDefinition ForReward(UnlockCategory category, int rewardId)
        {
            foreach (var challenge in definitions)
                if (challenge.Category == category && challenge.RewardId == rewardId) return challenge;
            return null;
        }

        public static string CategoryName(UnlockCategory category) => category switch
        {
            UnlockCategory.Chassis => "Chasis",
            UnlockCategory.Weapon => "Arma",
            UnlockCategory.Strength => "Fortaleza",
            _ => "Ítem"
        };
    }
}
