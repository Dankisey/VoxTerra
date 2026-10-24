using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;

namespace _Project.Code.Shared.Combat.Validation
{
    public sealed class CombatDefinitionsValidator
    {
        private const int MIN_CHARGES = 1;
        private const int MIN_STACKS = 1;
        private const int MIN_PERIOD_TICKS = 1;
        private const int MIN_SOURCE_INSTANCES = 1;
        private const int GLOBAL_SCOPE_SOURCE_INSTANCES = 1;
        private readonly LastingEffectsValidator _lastingEffects;
        private readonly CombatActionValidator _combatActionValidator;
        private readonly CombatEffectsValidator _combatEffectsValidator;
        private readonly CombatTargetLimitValidator _combatTargetLimitValidator;

        public CombatDefinitionsValidator(
            LastingEffectsValidator lastingEffects,
            CombatActionValidator combatActionValidatorDependency,
            CombatEffectsValidator combatEffectsValidatorDependency,
            CombatTargetLimitValidator combatTargetLimitValidatorDependency
        )
        {
            _combatActionValidator = combatActionValidatorDependency;
            _combatEffectsValidator = combatEffectsValidatorDependency;
            _combatTargetLimitValidator = combatTargetLimitValidatorDependency;
            _lastingEffects = lastingEffects;
        }

        public void ValidateAbility(AbilityDefinition ability, CombatCatalogKnownIds knownIds, List<string> errors)
        {
            if (ability == null)
                return;

            string owner = "Ability " + ability.Id;

            if (ability.CooldownTicks < 0)
                errors.Add(owner + ": cooldown cannot be negative");

            if (ability.MaxCharges < MIN_CHARGES)
                errors.Add(owner + ": charge count must be at least one");

            bool hasUnrecoverableCharges = ability.MaxCharges > MIN_CHARGES && ability.CooldownTicks <= 0;

            if (hasUnrecoverableCharges)
                errors.Add(owner + ": charges cannot recover without a cooldown");
            _combatActionValidator.Validate(ability, owner, knownIds, errors);
        }

        public void ValidateStatus(StatusDefinition status, CombatCatalogKnownIds knownIds, List<string> errors)
        {
            if (status == null)
                return;

            string owner = "Status " + status.Id;

            if (status.DurationTicks < 0)
                errors.Add(owner + ": duration cannot be negative");

            if (status.MaxStacks < MIN_STACKS)
                errors.Add(owner + ": stack count must be at least one");

            if (status.PeriodTicks < MIN_PERIOD_TICKS)
                errors.Add(owner + ": period must be at least one tick");

            if (status.MaximumSourceInstances < MIN_SOURCE_INSTANCES)
                errors.Add(owner + ": source limit must be at least one");

            bool isGlobalWithSeveralInstances = status.StackScope == StatusStackScope.Global
                && status.MaximumSourceInstances != GLOBAL_SCOPE_SOURCE_INSTANCES;

            if (isGlobalWithSeveralInstances)
                errors.Add(owner + ": global scope allows exactly one instance");

            bool hasNoEffects = status.PeriodicEffects.Count == 0 && status.LastingEffects.Count == 0;

            if (hasNoEffects)
                errors.Add(owner + ": no periodic or lasting effects");
            _combatEffectsValidator.Validate(status.PeriodicEffects, owner, knownIds, errors);
            _lastingEffects.Validate(status.LastingEffects, owner, knownIds, errors);
        }

        public void ValidateProjectile(ProjectileDefinition projectile, CombatCatalogKnownIds knownIds, List<string> errors)
        {
            if (projectile == null)
                return;

            string owner = "Projectile " + projectile.Id;

            bool hasInvalidFlight = projectile.Speed < 0f
                || projectile.Radius < 0f
                || projectile.LifetimeTicks <= 0
                || projectile.MaxSubstep <= 0f;

            if (hasInvalidFlight)
                errors.Add(owner + ": speed and radius cannot be negative; lifetime and substep must be positive");

            bool hasInvalidRest = projectile.RestTicks < 0 || projectile.MaxRestingOnBody < 1;
            bool hasInvalidAirflow = projectile.UpdraftAcceleration < 0f || projectile.UpdraftRiseSpeed < 0f
                || float.IsFinite(projectile.UpdraftAcceleration) == false || float.IsFinite(projectile.UpdraftRiseSpeed) == false;

            if (hasInvalidRest || hasInvalidAirflow)
                errors.Add(owner + ": invalid duration, stuck projectile limit or updraft response");

            if (float.IsFinite(projectile.ParrySpeedShare) == false || projectile.ParrySpeedShare <= 0f || projectile.ParrySpeedShare > 1f)
                errors.Add(owner + ": speed share after parry must be greater than zero and no greater than one");
            _combatEffectsValidator.ValidateRequired(projectile.ImpactEffects, owner, knownIds, errors);
        }

        public void ValidateZone(ZoneDefinition zone, CombatCatalogKnownIds knownIds, List<string> errors)
        {
            if (zone == null)
                return;

            string owner = "Zone " + zone.Id;

            if (zone.Radius <= 0f)
                errors.Add(owner + ": radius must be positive");

            if (zone.Height <= 0f)
                errors.Add(owner + ": height must be positive");

            if (zone.LifetimeTicks <= 0)
                errors.Add(owner + ": lifetime must exceed zero ticks");

            if (zone.PeriodTicks <= 0)
                errors.Add(owner + ": period must exceed zero ticks");

            if (_combatTargetLimitValidator.IsTargetLimitOutOfRange(zone.MaxTargets))
                errors.Add(owner + ": max targets is out of range");
            _combatEffectsValidator.Validate(zone.EnterEffects, owner + ", enter", knownIds, errors);
            _combatEffectsValidator.Validate(zone.StayEffects, owner + ", stay", knownIds, errors);
        }

        public void ValidateEffectSet(EffectSetDefinition effectSet, CombatCatalogKnownIds knownIds, List<string> errors)
        {
            if (effectSet == null)
                return;

            string owner = "Effect set " + effectSet.Id;
            _combatEffectsValidator.Validate(effectSet.Effects, owner, knownIds, errors);
        }
    }
}
