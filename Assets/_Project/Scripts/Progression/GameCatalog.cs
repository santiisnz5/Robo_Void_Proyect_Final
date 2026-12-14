using System;
using UnityEngine;
namespace RobotSurvivor.Prototype
{
    public enum WeaponId
    {
        NutGun, OrbitalSaw, ElectricCoil, HomingMissiles, RicochetDisc, PneumaticNailer, AcidMortar,
        GravityPulse, IndustrialLaser, PlasmaRadiator, MicroDroneBay, MagneticMineLayer,
        WindNeedler, InductionNet, SlagCannon, CobaltStinger, IsotopeEmitter
    }
    public enum StrengthId
    {
        Health, Damage, Armor, Movement, AttackRate, Projectiles, Lifesteal,
        Precision, Range, Area, DodgeRecovery, Regeneration, Magnetism
    }
    public enum ItemRarity { Common, Uncommon, Epic, Legendary }
    public enum ItemEffect
    {
        Health, PickupRange, Movement, AttackRate, Damage, Projectiles, Lifesteal, Reactor, Armor, Regeneration, StaticShock, Shield,
        Precision, Range, Area, DodgeRecovery, JumpHeight, ArmorPenetration, ProjectileProtection, ProjectileSpeed
    }
    public enum UpgradeCategory { Weapon, Strength, Repair, Reinforcement, ExtraPower }
    [Serializable] public sealed class WeaponDefinition
    {
        public WeaponId id; public string title; [TextArea] public string description;
        public int maxLevel = 8; public float damage = 14, growth = .2f, cooldown = .7f, range = 22, rangeGrowth = 0;
        public int projectiles = 1;
        public float projectileSpeed = 25, lifetime = 4, duration = 1.5f, tickInterval = .15f, areaRadius = 3.5f;
        public int bounces = 3, chainJumps = 2;
        public float chainRange = 6, chainFalloff = .85f, coneAngle = 70, knockback = 8, slow = .3f;
        [Range(0, 1)] public float armorPenetration;
        [TextArea] public string projectileSynergy, attackRateSynergy;
    }
    [Serializable] public sealed class StrengthDefinition
    {
        public StrengthId id; public string title; [TextArea] public string description; public float value;
    }
    [Serializable] public sealed class ItemDefinition
    {
        public string title; [TextArea] public string description; public ItemRarity rarity; public ItemEffect effect;
        public float value, secondary;
    }
    public readonly struct UpgradeChoice
    {
        public readonly UpgradeCategory Category; public readonly int Index;
        public UpgradeChoice(UpgradeCategory category, int index = 0) { Category = category; Index = index; }
    }
    [CreateAssetMenu(menuName = "Robot Survivor/Catalogo de juego")]
    public sealed class GameCatalog : ScriptableObject
    {
        public const int WeaponTypeCount = (int)WeaponId.IsotopeEmitter + 1, WeaponSlots = 4, WeaponMaxLevel = 8, StrengthSlots = 4;
        private const int OriginalStrengthCount = (int)StrengthId.Lifesteal + 1;
        private static readonly int StrengthTypeCount = Enum.GetValues(typeof(StrengthId)).Length;
        internal static readonly int ItemEffectCount = Enum.GetValues(typeof(ItemEffect)).Length;
        public WeaponDefinition[] weapons; public StrengthDefinition[] strengths; public ItemDefinition[] items;
        public float[] rarityWeights = { 38, 54, 7, 1 };
        public WeaponDefinition Weapon(WeaponId id) => weapons[(int)id];
        public StrengthDefinition Strength(StrengthId id) => strengths[(int)id];
        public string ValidateCatalog()
        {
            if (weapons == null || weapons.Length != WeaponTypeCount || strengths == null ||
                strengths.Length < OriginalStrengthCount || strengths.Length > StrengthTypeCount ||
                items == null || items.Length < 12 || rarityWeights == null || rarityWeights.Length != 4)
                return "Catálogo incompleto. Revisa las armas, fortalezas, ítems y rarezas.";
            for (int i = 0; i < weapons.Length; i++)
            {
                var w = weapons[i];
                if (w == null || (int)w.id != i || w.maxLevel != WeaponMaxLevel || w.cooldown <= 0 || w.range <= 0 ||
                    w.projectiles < 1 || w.projectileSpeed <= 0 || w.lifetime <= 0 || w.tickInterval <= 0 || w.duration <= 0 || w.areaRadius <= 0 ||
                    float.IsNaN(w.damage) || float.IsInfinity(w.damage) || w.damage < 0 || w.slow < 0 || w.slow > 1 || w.chainRange <= 0 ||
                    w.bounces < 0 || w.chainJumps < 0 || w.coneAngle <= 0 || w.coneAngle > 180 ||
                    !(w.armorPenetration >= 0 && w.armorPenetration <= 1))
                    return "Definición de arma incorrecta: " + i;
            }
            for (int i = 0; i < strengths.Length; i++)
                if (strengths[i] == null || (int)strengths[i].id != i ||
                    !ValidBonus(strengths[i].value)) return "Fortaleza incorrecta: " + i;
            var represented = new int[4];
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] == null || (uint)items[i].rarity >= represented.Length ||
                    (uint)items[i].effect >= ItemEffectCount || !ValidBonus(items[i].value)) return "Ítem incorrecto: " + i;
                represented[(int)items[i].rarity]++;
            }
            float total = 0;
            for (int i = 0; i < 4; i++) { if (float.IsNaN(rarityWeights[i]) || float.IsInfinity(rarityWeights[i]) || rarityWeights[i] < 0 || represented[i] < 3) return "Pesos de rareza incorrectos."; total += rarityWeights[i]; }
            return total > 0 ? null : "No hay probabilidades de items positivas.";
        }
        private static bool ValidBonus(float value) => value >= 0 && !float.IsInfinity(value);
        public static string RarityName(ItemRarity rarity)
        {
            switch (rarity) { case ItemRarity.Common: return "Común"; case ItemRarity.Uncommon: return "Poco común"; case ItemRarity.Epic: return "Épica"; default: return "Legendaria"; }
        }
        public static Color RarityColor(ItemRarity rarity)
        {
            switch (rarity) { case ItemRarity.Common: return VoxelPalette.Common; case ItemRarity.Uncommon: return VoxelPalette.Uncommon; case ItemRarity.Epic: return VoxelPalette.Epic; default: return VoxelPalette.Legendary; }
        }
    }
}
