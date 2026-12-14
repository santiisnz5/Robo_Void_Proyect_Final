using System.Collections.Generic;
using UnityEngine;
namespace RobotSurvivor.Prototype
{
    // Inventory and statistics live only for the current attempt.
    public sealed class RunStats
    {
        private readonly int[] weaponLevels = new int[GameCatalog.WeaponTypeCount], strengthLevels;
        private readonly int[] weaponSlots = { -1, -1, -1, -1 };
        public WeaponId PrimaryWeapon => chassis.StartingWeapon;
        public WeaponId? WeaponInSlot(int slot) => slot >= 0 && slot < weaponSlots.Length && weaponSlots[slot] >= 0 ? (WeaponId?)weaponSlots[slot] : null;
        public int SlotFor(WeaponId id) { for (int i = 0; i < weaponSlots.Length; i++) if (weaponSlots[i] == (int)id) return i; return -1; }
        private readonly int[] itemCounts;
        private readonly float[] itemTotals = new float[GameCatalog.ItemEffectCount];
        private float reactorHealth;
        private float absorbedExperienceRemainder;
        public int AbsorbedExperienceTotal { get; private set; }
        public const float StaticInterval = 3, StaticRadius = 5, ShieldInterval = 12;
        public const float CobaltDuration = 1.8f, CobaltMoveBonus = .35f, CobaltCriticalDamage = 2f;
        private const float MaximumCriticalChance = .75f, MaximumItemPenetration = .8f;
        public const float ScrapBoostDuration = 20f;
        public const float ScrapAttributeMultiplier = 1.5f;
        public float AttributeBoostRemaining { get; private set; }
        public float ExperienceBoostRemaining { get; private set; }
        public int ExperienceMultiplier => ExperienceBoostRemaining > 0 ? 2 : 1;
        private float AttributeMultiplier => AttributeBoostRemaining > 0 ? ScrapAttributeMultiplier : 1f;
        internal void BoostAttributes() => AttributeBoostRemaining = ScrapBoostDuration;
        internal void BoostExperience() => ExperienceBoostRemaining = ScrapBoostDuration;
        internal void TickScrapBoosts(float dt)
        {
            AttributeBoostRemaining = Mathf.Max(0, AttributeBoostRemaining - dt);
            ExperienceBoostRemaining = Mathf.Max(0, ExperienceBoostRemaining - dt);
        }
        private readonly PrototypeSettings settings;
        private readonly RobotChassis chassis;
        private readonly UserPreferences unlocks;
        public GameCatalog Catalog { get; }
        private float extraDamage, extraHealth, objectiveDamage;
        public float ObjectiveHealth { get; private set; }
        public float ObjectiveDamage => objectiveDamage;
        public void AddObjectiveHealth(float amount) { amount = Mathf.Max(0, amount); extraHealth += amount; ObjectiveHealth += amount; }
        public void AddObjectiveDamage(float amount) { objectiveDamage += Mathf.Max(0, amount); }
        public int WeaponCount { get; private set; } = 1;
        public int StrengthCount { get; private set; }
        public RunStats(PrototypeSettings settings, GameCatalog catalog, RobotChassisId chassis = RobotChassisId.Centinela,
            UserPreferences unlocks = null)
        {
            this.unlocks = unlocks;
            this.settings = settings; Catalog = catalog; itemCounts = new int[catalog.items.Length];
            strengthLevels = new int[catalog.strengths.Length];
            this.chassis = RobotChassis.Get(chassis);
            weaponSlots[0] = (int)PrimaryWeapon;
            weaponLevels[(int)PrimaryWeapon] = 1;
        }
        public int WeaponLevel(WeaponId id) => (int)id >= 0 && (int)id < weaponLevels.Length ? weaponLevels[(int)id] : 0;
        public int StrengthLevel(StrengthId id) => (uint)id < strengthLevels.Length ? strengthLevels[(int)id] : 0;
        public int ItemCount(int index) => itemCounts[index];
        private float StrengthValue(StrengthId id)
        {
            int level = StrengthLevel(id);
            return level == 0 ? 0 : level * Catalog.Strength(id).value;
        }
        public float ItemValue(ItemEffect effect) => itemTotals[(int)effect];
        public float MaxHealth => (chassis.BaseHealth(settings) + StrengthValue(StrengthId.Health) + ItemValue(ItemEffect.Health) + reactorHealth + extraHealth) * AttributeMultiplier;
        public float DamageMultiplier => (1 + StrengthValue(StrengthId.Damage) + ItemValue(ItemEffect.Damage) + ItemValue(ItemEffect.Reactor) + objectiveDamage) * AttributeMultiplier;
        public float Damage => WeaponDamage(PrimaryWeapon);
        public float Armor => (chassis.BaseArmor + StrengthValue(StrengthId.Armor) + ItemValue(ItemEffect.Armor)) * AttributeMultiplier;
        internal int ConvertAbsorbedDamage(float absorbedDamage)
        {
            absorbedExperienceRemainder += Mathf.Max(0, absorbedDamage) * RadioactivePulse.AbsorptionExperience;
            int experience = Mathf.FloorToInt(absorbedExperienceRemainder);
            absorbedExperienceRemainder -= experience;
            AbsorbedExperienceTotal += experience * ExperienceMultiplier;
            return experience;
        }
        public float Regeneration => StrengthValue(StrengthId.Regeneration) + ItemValue(ItemEffect.Regeneration);
        public float StaticDamage => ItemValue(ItemEffect.StaticShock);
        public float ShieldAbsorption => Diminishing(ItemValue(ItemEffect.Shield));
        private static float Diminishing(float value) => value / (1 + value);
        public float CriticalChance => Mathf.Min(MaximumCriticalChance,
            chassis.CriticalChance + StrengthValue(StrengthId.Precision) + ItemValue(ItemEffect.Precision));
        public float RangeMultiplier => 1 + StrengthValue(StrengthId.Range) + ItemValue(ItemEffect.Range);
        public float AreaMultiplier => 1 + StrengthValue(StrengthId.Area) + ItemValue(ItemEffect.Area);
        public float DodgeRecoveryRate => 1 + StrengthValue(StrengthId.DodgeRecovery) + ItemValue(ItemEffect.DodgeRecovery);
        public float JumpHeight => settings.jumpHeight * (1 + ItemValue(ItemEffect.JumpHeight));
        public float WeaponArmorPenetration => Mathf.Min(MaximumItemPenetration, ItemValue(ItemEffect.ArmorPenetration));
        public float ProjectileProtection => Diminishing(ItemValue(ItemEffect.ProjectileProtection));
        public float ProjectileSpeedMultiplier => 1 + ItemValue(ItemEffect.ProjectileSpeed);
        public float CobaltRemaining { get; private set; }
        private bool cobaltGuard;
        public bool CobaltGuardReady => cobaltGuard && CobaltRemaining > 0;
        internal void RenewCobaltEdge() { CobaltRemaining = CobaltDuration; cobaltGuard = true; }
        internal void ClearCobaltEdge() { CobaltRemaining = 0; cobaltGuard = false; }
        internal void TickCobaltEdge(float dt) => CobaltRemaining = Mathf.Max(0, CobaltRemaining - dt);
        internal bool TryBlockProjectile()
        {
            if (!CobaltGuardReady) return false;
            cobaltGuard = false;
            return true;
        }
        public float MoveSpeed => chassis.BaseSpeed(settings) * (1 + StrengthValue(StrengthId.Movement) + ItemValue(ItemEffect.Movement)) *
            (CobaltRemaining > 0 ? 1 + CobaltMoveBonus : 1) * AttributeMultiplier;
        public float ThermalCadenceRemaining { get; private set; }
        internal void RefreshThermalCadence() => ThermalCadenceRemaining = ThermalOvercharge.Duration;
        internal void TickThermalCadence(float dt) => ThermalCadenceRemaining = Mathf.Max(0, ThermalCadenceRemaining - dt);
        internal void ClearThermalCadence() => ThermalCadenceRemaining = 0;
        public float AttackRate => (1 + StrengthValue(StrengthId.AttackRate) + ItemValue(ItemEffect.AttackRate)) *
            (ThermalCadenceRemaining > 0 ? 1 + ThermalOvercharge.CadenceBonus : 1) * AttributeMultiplier;
        public float Lifesteal => StrengthValue(StrengthId.Lifesteal) + ItemValue(ItemEffect.Lifesteal);
        public float PickupRange => 4.5f + StrengthValue(StrengthId.Magnetism) + ItemValue(ItemEffect.PickupRange);
        public int BonusProjectiles => Mathf.RoundToInt(StrengthValue(StrengthId.Projectiles) + ItemValue(ItemEffect.Projectiles));
        public int ProjectileCount => WeaponProjectiles(PrimaryWeapon);
        public float ShotInterval => WeaponCooldown(PrimaryWeapon);
        public int WeaponProjectiles(WeaponId id) => Mathf.Clamp(Catalog.Weapon(id).projectiles + (WeaponLevel(id) - 1) / 2 + BonusProjectiles, 1, settings.maxProjectilesPerAttack);
        public float WeaponDamage(WeaponId id) => (Catalog.Weapon(id).damage * (1 + Mathf.Max(0, WeaponLevel(id) - 1) * Catalog.Weapon(id).growth) + extraDamage) * DamageMultiplier * ChassisWeaponDamageMultiplier(id);
        public float ChassisWeaponDamageMultiplier(WeaponId id) => chassis.EnergyAffinity &&
            id is WeaponId.ElectricCoil or WeaponId.IndustrialLaser or WeaponId.PlasmaRadiator or WeaponId.GravityPulse or
                WeaponId.InductionNet or WeaponId.IsotopeEmitter
            ? 1 + RobotChassis.EnergyDamageBonus : 1;
        public int CoilJumps => Mathf.Min(12, Catalog.Weapon(WeaponId.ElectricCoil).chainJumps +
            Mathf.Max(0, WeaponLevel(WeaponId.ElectricCoil) - 1) / 3 + BonusProjectiles + (chassis.EnergyAffinity ? RobotChassis.CoilJumpBonus : 0));
        public float CoilChainRange => Catalog.Weapon(WeaponId.ElectricCoil).chainRange * RangeMultiplier;
        public float WeaponAreaRadius(WeaponId id) => Catalog.Weapon(id).areaRadius * AreaMultiplier * (chassis.EnergyAffinity &&
            id is WeaponId.HomingMissiles or WeaponId.AcidMortar or WeaponId.MicroDroneBay or WeaponId.MagneticMineLayer or
                WeaponId.InductionNet or WeaponId.SlagCannon or WeaponId.IsotopeEmitter
            ? 1 + RobotChassis.AreaRadiusBonus : 1);
        public float WeaponCooldown(WeaponId id) => Mathf.Max(.08f, Catalog.Weapon(id).cooldown * (1 - .04f * Mathf.Max(0, WeaponLevel(id) - 1)) / AttackRate);
        public float WeaponRange(WeaponId id) =>
            (Catalog.Weapon(id).range + Mathf.Max(0, WeaponLevel(id) - 1) * Catalog.Weapon(id).rangeGrowth) * RangeMultiplier;
        public bool CanUpgradeWeapon(WeaponId id) =>
            (uint)id < weaponLevels.Length && WeaponLevel(id) < Catalog.Weapon(id).maxLevel &&
            (WeaponLevel(id) > 0 || (WeaponCount < GameCatalog.WeaponSlots &&
                (unlocks == null || unlocks.IsUnlocked(UnlockCategory.Weapon, (int)id))));
        public bool CanUpgradeStrength(StrengthId id) =>
            (uint)id < strengthLevels.Length &&
            (StrengthLevel(id) > 0 || (StrengthCount < GameCatalog.StrengthSlots &&
                (unlocks == null || unlocks.IsUnlocked(UnlockCategory.Strength, (int)id))));
        public void Candidates(List<UpgradeChoice> result)
        {
            result.Clear();
            for (int i = 0; i < weaponLevels.Length; i++) if (CanUpgradeWeapon((WeaponId)i)) result.Add(new UpgradeChoice(UpgradeCategory.Weapon, i));
            for (int i = 0; i < strengthLevels.Length; i++)
                if (CanUpgradeStrength((StrengthId)i)) result.Add(new UpgradeChoice(UpgradeCategory.Strength, i));
            for (int i = 0; result.Count < 3; i++)
                result.Add(new UpgradeChoice((UpgradeCategory)((int)UpgradeCategory.Repair + i)));
        }
        public bool Apply(UpgradeChoice choice)
        {
            if (choice.Category == UpgradeCategory.Weapon)
            {
                var id = (WeaponId)choice.Index; if (!CanUpgradeWeapon(id)) return false;
                if (weaponLevels[choice.Index] == 0) { weaponSlots[WeaponCount] = choice.Index; WeaponCount++; }
                weaponLevels[choice.Index]++;
            }
            else if (choice.Category == UpgradeCategory.Strength)
            {
                var id = (StrengthId)choice.Index; if (!CanUpgradeStrength(id)) return false;
                if (strengthLevels[choice.Index] == 0) StrengthCount++; strengthLevels[choice.Index]++;
            }
            else if (choice.Category == UpgradeCategory.Reinforcement) extraHealth += 5;
            else if (choice.Category == UpgradeCategory.ExtraPower) extraDamage += 2;
            return true;
        }
        public void AddItem(int index)
        {
            var item = Catalog.items[index];
            itemCounts[index]++;
            itemTotals[(int)item.effect] = item.value * itemCounts[index];
            // Separate definitions can contribute to the same stat in customized catalogs.
            for (int i = 0; i < itemCounts.Length; i++)
                if (i != index && Catalog.items[i].effect == item.effect)
                    itemTotals[(int)item.effect] += Catalog.items[i].value * itemCounts[i];
            if (item.effect == ItemEffect.Reactor) reactorHealth += item.secondary;
        }

        public string ItemBenefit(int index, int copies)
        {
            var item = Catalog.items[index];
            float amount = item.value * copies;
            switch (item.effect)
            {
                case ItemEffect.Health: return $"+{amount:0.##} salud máxima";
                case ItemEffect.PickupRange: return $"+{amount:0.##} m de atracción de XP";
                case ItemEffect.Movement: return $"+{amount * 100:0.##}% velocidad de movimiento";
                case ItemEffect.AttackRate: return $"+{amount * 100:0.##}% cadencia y giro orbital";
                case ItemEffect.Damage: return $"+{amount * 100:0.##}% ataque";
                case ItemEffect.Projectiles: return $"+{amount:0} disparos, hojas o saltos (máximo {settings.maxProjectilesPerAttack} por ataque)";
                case ItemEffect.Lifesteal: return $"+{amount * 100:0.##}% del daño efectivo como vida";
                case ItemEffect.Reactor: return $"+{amount * 100:0.##}% ataque y +{item.secondary * copies:0.##} salud máxima";
                case ItemEffect.Armor: return $"+{amount:0.##} armadura";
                case ItemEffect.Regeneration: return $"+{amount:0.##} vida/s";
                case ItemEffect.StaticShock: return $"{amount:0.##} daño a cada enemigo visible a {StaticRadius:0} m al recibir daño, cada {StaticInterval:0} s";
                case ItemEffect.Shield: return $"absorbe {Diminishing(amount) * 100:0.##}% de un impacto, cada {ShieldInterval:0} s";
                case ItemEffect.Precision: return $"+{amount * 100:0.##} puntos de probabilidad de crítico (máx. total {MaximumCriticalChance:P0})";
                case ItemEffect.Range: return $"+{amount:P0} alcance de armas y saltos de la Bobina";
                case ItemEffect.Area: return $"+{amount:P0} radio de explosiones y charcos de armas";
                case ItemEffect.DodgeRecovery: return $"+{amount:P0} velocidad de recarga de esquiva";
                case ItemEffect.JumpHeight: return $"+{amount:P0} altura del salto normal";
                case ItemEffect.ArmorPenetration: return $"ignora {Mathf.Min(amount, MaximumItemPenetration):P0} de la armadura restante (máx. {MaximumItemPenetration:P0} por ítems)";
                case ItemEffect.ProjectileProtection: return $"{Diminishing(amount):P1} menos daño de proyectiles tras la armadura";
                case ItemEffect.ProjectileSpeed: return $"+{amount:P0} velocidad de los proyectiles del jugador";
                default: return item.description;
            }
        }
        public string Title(UpgradeChoice choice)
        {
            if (choice.Category == UpgradeCategory.Weapon) return Catalog.weapons[choice.Index].title;
            if (choice.Category == UpgradeCategory.Strength) return Catalog.strengths[choice.Index].title;
            return choice.Category == UpgradeCategory.Repair ? "Reparacion" : choice.Category == UpgradeCategory.Reinforcement ? "Refuerzo" : "Potencia adicional";
        }
        private string WeaponSynergy(StrengthId strength)
        {
            if (strength != StrengthId.Projectiles && strength != StrengthId.AttackRate &&
                strength != StrengthId.Damage && strength != StrengthId.Lifesteal) return "";
            var label = new System.Text.StringBuilder("\n\nArmas equipadas:");
            for (int i = 0; i < weaponLevels.Length; i++)
            {
                if (weaponLevels[i] == 0) continue;
                label.Append("\n• ");
                label.Append(Catalog.weapons[i].title);
                if (strength == StrengthId.Projectiles)
                    label.Append(": ").Append(Catalog.weapons[i].projectileSynergy);
                else if (strength == StrengthId.AttackRate)
                    label.Append(": ").Append(Catalog.weapons[i].attackRateSynergy);
            }
            return label.ToString();
        }

        public string Description(UpgradeChoice choice)
        {
            if (choice.Category == UpgradeCategory.Weapon)
            {
                var def = Catalog.weapons[choice.Index]; int rank = weaponLevels[choice.Index];
                float nextDamage = (def.damage * (1 + rank * def.growth) + extraDamage) * DamageMultiplier * ChassisWeaponDamageMultiplier(def.id);
                float nextCooldown = Mathf.Max(.08f, def.cooldown * (1 - .04f * rank) / AttackRate);
                int nextProjectiles = Mathf.Clamp(def.projectiles + rank / 2 + BonusProjectiles, 1, settings.maxProjectilesPerAttack);
                string current = rank == 0 ? "" : $"{WeaponDamage(def.id):0.#} → ";
                string countLabel = def.id == WeaponId.IsotopeEmitter
                    ? $"Objetivos por pulso: {nextProjectiles * IsotopeEmitterWeapon.TargetsPerCharge}"
                    : $"Elementos activos: {nextProjectiles}";
                return (rank == 0 ? "ARMA NUEVA" : "MEJORA DE ARMA") + $" · Nv. {rank} → {rank + 1}/{def.maxLevel}\n\nDaño: {current}{nextDamage:0.#}\nIntervalo: {nextCooldown:0.00} s\n{countLabel}\n\n" + def.description + "\nProyectiles: " + def.projectileSynergy + "\nCadencia: " + def.attackRateSynergy;
            }
            if (choice.Category == UpgradeCategory.Strength)
            {
                var def = Catalog.strengths[choice.Index]; int rank = strengthLevels[choice.Index];
                string suffix = def.id switch
                {
                    StrengthId.Damage or StrengthId.Movement or StrengthId.AttackRate or StrengthId.Lifesteal or
                    StrengthId.Range or StrengthId.Area or StrengthId.DodgeRecovery => "%",
                    StrengthId.Precision => " pp",
                    StrengthId.Regeneration => " PS/s",
                    StrengthId.Magnetism => " m",
                    _ => ""
                };
                float unit = suffix is "%" or " pp" ? 100 : 1;
                return (rank == 0 ? "FORTALEZA NUEVA" : "MEJORA DE FORTALEZA") + $" · Nv. {rank} → {rank + 1}\n\nAporte: {rank * def.value * unit:0.##}{suffix} → {(rank + 1) * def.value * unit:0.##}{suffix}\n\n" + def.description + WeaponSynergy(def.id);
            }
            return choice.Category == UpgradeCategory.Repair ? "Recupera 30 de vida." : choice.Category == UpgradeCategory.Reinforcement ? "+5 salud maxima y 5 de vida." : "+2 al danio base de todas las armas.";
        }
    }
}
