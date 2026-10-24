using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Validation;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using _Project.Code.Shared.Gameplay.Features.Projectile;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects.Modules
{
    public sealed class CombatEffectModules
    {
        private readonly Dictionary<Type, CombatEffectModule> _modules = new();
        private readonly ChargedShots _chargedShots;
        private readonly CombatReferenceValidator _combatReferenceValidator;
        private readonly KnockbackDirectionFinder _knockbackDirectionFinder;
        private readonly ProjectileLaunchCreator _projectileLaunchCreator;
        [Zenject.Inject]
        public CombatEffectModules(
            ChargedShots chargedShotsDependency,
            CombatReferenceValidator combatReferenceValidatorDependency,
            KnockbackDirectionFinder knockbackDirectionFinderDependency,
            ProjectileLaunchCreator projectileLaunchCreatorDependency
        ) : this(
            new DamageEffectModule(combatReferenceValidatorDependency: combatReferenceValidatorDependency),
            new HealEffectModule(),
            new PercentHealEffectModule(),
            new ApplyStatusEffectModule(combatReferenceValidatorDependency: combatReferenceValidatorDependency),
            new SpawnProjectileEffectModule(
                combatReferenceValidatorDependency: combatReferenceValidatorDependency,
                projectileLaunchCreatorDependency: projectileLaunchCreatorDependency
            ),
            new SpawnZoneEffectModule(combatReferenceValidatorDependency: combatReferenceValidatorDependency),
            new KnockbackEffectModule(knockbackDirectionFinderDependency: knockbackDirectionFinderDependency),
            new StaggerEffectModule(),
            new DispelStatusEffectModule(combatReferenceValidatorDependency: combatReferenceValidatorDependency),
            new CleanseEffectModule(),
            new ChargedShotEffectModule(
                chargedShotsDependency: chargedShotsDependency,
                combatReferenceValidatorDependency: combatReferenceValidatorDependency,
                projectileLaunchCreatorDependency: projectileLaunchCreatorDependency
            ),
            new GrabPackMemberEffectModule(combatReferenceValidatorDependency: combatReferenceValidatorDependency),
            new ThrowHeldBodyEffectModule(combatReferenceValidatorDependency: combatReferenceValidatorDependency)
        )
        {
            _chargedShots = chargedShotsDependency;
            _combatReferenceValidator = combatReferenceValidatorDependency;
            _knockbackDirectionFinder = knockbackDirectionFinderDependency;
            _projectileLaunchCreator = projectileLaunchCreatorDependency;
        }

        public CombatEffectModules(params CombatEffectModule[] modules)
        {
            HashSet<byte> hashTags = new();

            foreach (CombatEffectModule module in modules)
            {
                if (module == null)
                    throw new ArgumentException("An effect module is missing.", nameof(modules));

                if (_modules.TryAdd(module.DataType, module) == false)
                    throw new ArgumentException($"Duplicate effect module: {module.DataType.Name}", nameof(modules));

                bool hasValidTag = module.HashTag != 0 && hashTags.Add(module.HashTag);

                if (hasValidTag == false)
                    throw new ArgumentException($"Invalid or duplicate effect hash tag: {module.HashTag}", nameof(modules));
            }
        }

        public bool TryGet(Type dataType, out CombatEffectModule module)
        {
            return _modules.TryGetValue(dataType, out module);
        }
    }
}
