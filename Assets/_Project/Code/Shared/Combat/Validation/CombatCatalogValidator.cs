using System.Collections.Generic;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;

namespace _Project.Code.Shared.Combat.Validation
{
    public sealed class CombatCatalogValidator
    {
        private const ushort RESERVED_ID = 0;
        private readonly CombatDefinitionsValidator _definitions;
        private readonly CombatActionValidator _combatActionValidator;
        private readonly CombatReferenceValidator _combatReferenceValidator;
        private readonly CombatRuntimeCapacityValidator _combatRuntimeCapacityValidator;
        private readonly CombatStatusCycleValidator _combatStatusCycleValidator;
        private readonly CombatWeaponValidator _combatWeaponValidator;

        public CombatCatalogValidator(
            CombatDefinitionsValidator definitions,
            CombatActionValidator combatActionValidatorDependency,
            CombatReferenceValidator combatReferenceValidatorDependency,
            CombatRuntimeCapacityValidator combatRuntimeCapacityValidatorDependency,
            CombatStatusCycleValidator combatStatusCycleValidatorDependency,
            CombatWeaponValidator combatWeaponValidatorDependency
        )
        {
            _combatActionValidator = combatActionValidatorDependency;
            _combatReferenceValidator = combatReferenceValidatorDependency;
            _combatRuntimeCapacityValidator = combatRuntimeCapacityValidatorDependency;
            _combatStatusCycleValidator = combatStatusCycleValidatorDependency;
            _combatWeaponValidator = combatWeaponValidatorDependency;
            _definitions = definitions;
        }

        public bool TryValidate(CombatCatalogData data, CombatAimParams aim, List<string> errors)
        {
            int errorCountBefore = errors.Count;

            if (data == null)
            {
                errors.Add("Combat catalog is missing");

                return false;
            }

            ValidateAim(aim, errors);

            CombatCatalogKnownIds knownIds = CollectKnownIds(data, errors);
            ValidateDodge(data.Dodge, knownIds, errors);
            ValidateHealth(data.Health, knownIds, errors);
            ValidateStatDefinitions(data.Stats, errors);

            foreach (AbilityDefinition ability in data.Abilities)
                _definitions.ValidateAbility(ability, knownIds, errors);

            foreach (CombatActionDefinition action in data.Actions)
                _combatActionValidator.Validate(action, OwnerOf(action), knownIds, errors);

            foreach (StatusDefinition status in data.Statuses)
                _definitions.ValidateStatus(status, knownIds, errors);

            foreach (WeaponDefinition weapon in data.Weapons)
                _combatWeaponValidator.Validate(weapon, knownIds, errors);

            foreach (ProjectileDefinition projectile in data.Projectiles)
                _definitions.ValidateProjectile(projectile, knownIds, errors);

            foreach (ZoneDefinition zone in data.Zones)
                _definitions.ValidateZone(zone, knownIds, errors);

            foreach (EffectSetDefinition effectSet in data.EffectSets)
                _definitions.ValidateEffectSet(effectSet, knownIds, errors);
            _combatStatusCycleValidator.Validate(data.Statuses, errors);
            _combatRuntimeCapacityValidator.Validate(data, errors);

            return errors.Count == errorCountBefore;
        }

        private CombatCatalogKnownIds CollectKnownIds(CombatCatalogData data, List<string> errors)
        {
            Dictionary<ushort, CombatDefinition> statusIds = ValidateIds(data.Statuses, "Status", errors);
            Dictionary<ushort, CombatDefinition> statIds = ValidateIds(data.Stats, "Stat", errors);
            Dictionary<ushort, CombatDefinition> damageTypeIds = ValidateIds(data.DamageTypes, "Damage type", errors);
            Dictionary<ushort, CombatDefinition> projectileIds = ValidateIds(data.Projectiles, "Projectile", errors);
            Dictionary<ushort, CombatDefinition> zoneIds = ValidateIds(data.Zones, "Zone", errors);
            Dictionary<ushort, CombatDefinition> effectSetIds = ValidateIds(data.EffectSets, "Effect set", errors);
            Dictionary<ushort, CombatDefinition> actionIds = ValidateIds(data.Actions, "Combat action", errors);
            Dictionary<ushort, CombatDefinition> abilityIds = ValidateIds(data.Abilities, "Ability", errors);
            ValidateIds(data.Weapons, "Weapon", errors);
            ValidateSharedActionIds(actionIds, abilityIds, errors);

            return new CombatCatalogKnownIds(statusIds, statIds, damageTypeIds, projectileIds, zoneIds, effectSetIds, actionIds);
        }

        private void ValidateSharedActionIds(Dictionary<ushort, CombatDefinition> actionIds, Dictionary<ushort, CombatDefinition> abilityIds, List<string> errors)
        {
            foreach (ushort id in actionIds.Keys)
            {
                if (abilityIds.ContainsKey(id))
                    errors.Add("Combat action " + id + ": ID is already used by an ability");
            }
        }

        private string OwnerOf(CombatActionDefinition action)
        {
            return "Combat action " + default(CombatDefinitionIdReader).IdOf(action);
        }

        private void ValidateAim(CombatAimParams aim, List<string> errors)
        {
            bool hasInvalidZoomRange = aim.MinZoom < 0f || aim.MaxZoom < aim.MinZoom;

            if (hasInvalidZoomRange)
                errors.Add("Combat aim: invalid zoom range");

            if (aim.CollisionMargin < 0f)
                errors.Add("Combat aim: collision margin cannot be negative");

            if (aim.CollisionProbeRadius < 0f)
                errors.Add("Aim: camera probe radius cannot be negative");
        }

        private void ValidateDodge(DodgeDefinition dodge, CombatCatalogKnownIds knownIds, List<string> errors)
        {
            if (dodge.DurationTicks < 0)
                errors.Add("Dodge: duration cannot be negative");

            ValidateDodgeIframes(dodge, knownIds, errors);

            bool hasInvalidSpeedOrStamina = dodge.Speed < 0f
                || dodge.StaminaMax < 0f
                || dodge.StaminaCost < 0f
                || dodge.StaminaCost > dodge.StaminaMax;

            if (hasInvalidSpeedOrStamina)
                errors.Add("Dodge: invalid speed or stamina");

            bool hasInvalidStaminaRegen = dodge.StaminaRegenPerTick < 0f || dodge.StaminaRegenBlockTicks < 0;

            if (hasInvalidStaminaRegen)
                errors.Add("Dodge: invalid stamina regeneration");
        }

        private void ValidateDodgeIframes(DodgeDefinition dodge, CombatCatalogKnownIds knownIds, List<string> errors)
        {
            if (dodge.IframeStartTick < 0)
                errors.Add("Dodge: invulnerability frames cannot start before the dodge");

            StatusDefinition iframes = dodge.IframeStatus;

            if (iframes == null)
                return;

            _combatReferenceValidator.ValidateReference(iframes, "invulnerability frame status", "Dodge", knownIds.Statuses, errors);

            bool isEndless = iframes.DurationTicks == 0;
            bool outlivesDodge = isEndless || dodge.IframeStartTick + iframes.DurationTicks > dodge.DurationTicks;

            if (outlivesDodge)
                errors.Add("Dodge: invulnerability frames cannot outlast the dodge");
        }

        private void ValidateHealth(HealthDefinition health, CombatCatalogKnownIds knownIds, List<string> errors)
        {
            bool hasInvalidPool = health.MaxHealth <= 0f || health.RegenPerTick < 0f;

            if (hasInvalidPool)
                errors.Add("Health: invalid maximum or regeneration");

            bool hasNegativeDuration = health.RegenDelayTicks < 0 || health.RespawnTicks < 0;

            if (hasNegativeDuration)
                errors.Add("Health: durations cannot be negative");

            if (health.SpawnProtectionStatus != null)
                _combatReferenceValidator.ValidateReference(health.SpawnProtectionStatus, "spawn protection status", "Health", knownIds.Statuses, errors);
        }

        private Dictionary<ushort, CombatDefinition> ValidateIds<T>(IReadOnlyList<T> definitions, string kind, List<string> errors)
            where T : CombatDefinition
        {
            Dictionary<ushort, CombatDefinition> ids = new Dictionary<ushort, CombatDefinition>();

            for (int i = 0; i < definitions.Count; i++)
            {
                T definition = definitions[i];
                ushort id = default(CombatDefinitionIdReader).IdOf(definition);

                if (definition == null)
                {
                    errors.Add(kind + " " + i + ": null reference");

                    continue;
                }

                if (id == RESERVED_ID)
                    errors.Add(kind + " " + i + ": zero is reserved");
                else if (ids.TryAdd(id, definition) == false)
                    errors.Add(kind + " " + id + ": ID is already used");
            }

            return ids;
        }

        private void ValidateStatDefinitions(IReadOnlyList<StatDefinition> stats, List<string> errors)
        {
            if (stats.Count > CombatRuntimeLimits.STAT_CAPACITY)
                errors.Add("Stats: catalog exceeds runtime capacity " + CombatRuntimeLimits.STAT_CAPACITY);

            HashSet<CombatStatKind> kinds = new HashSet<CombatStatKind>();

            foreach (StatDefinition stat in stats)
            {
                bool hasKind = stat != null && stat.Kind != CombatStatKind.None;

                if (hasKind && kinds.Add(stat.Kind) == false)
                    errors.Add("Stats: kind " + stat.Kind + " is defined more than once");
            }
        }
    }
}
