using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Validation;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Projectile;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction.Targeting
{
    public sealed class CombatTargetingModules
    {
        private readonly Dictionary<Type, CombatTargetingModule> _modules = new();
        private readonly CombatHitShapeValidator _combatHitShapeValidator;
        private readonly CombatTargetLimitValidator _combatTargetLimitValidator;
        private readonly LivingEntityFinder _livingEntityFinder;
        private readonly ProjectileLaunchPoint _projectileLaunchPoint;
        [Zenject.Inject]
        public CombatTargetingModules(
            CombatHitShapeValidator combatHitShapeValidatorDependency,
            CombatTargetLimitValidator combatTargetLimitValidatorDependency,
            LivingEntityFinder livingEntityFinderDependency,
            ProjectileLaunchPoint projectileLaunchPointDependency
        ) : this(
            new SelfTargetingModule(),
            new AimPointTargetingModule(),
            new DirectionTargetingModule(),
            new PointFromAimTargetingModule(),
            new RadialAroundSelfTargetingModule(combatTargetLimitValidatorDependency: combatTargetLimitValidatorDependency),
            new TargetsInVolumeTargetingModule(
                combatHitShapeValidatorDependency: combatHitShapeValidatorDependency,
                combatTargetLimitValidatorDependency: combatTargetLimitValidatorDependency
            ),
            new AimedTargetModule(),
            new StrikeVolumeTargetingModule(combatHitShapeValidatorDependency: combatHitShapeValidatorDependency),
            new TrackedProjectileTargetingModule(
                livingEntityFinderDependency: livingEntityFinderDependency,
                projectileLaunchPointDependency: projectileLaunchPointDependency
            ),
            new PackMembersTargetingModule(livingEntityFinderDependency: livingEntityFinderDependency)
        )
        {
            _combatHitShapeValidator = combatHitShapeValidatorDependency;
            _combatTargetLimitValidator = combatTargetLimitValidatorDependency;
            _livingEntityFinder = livingEntityFinderDependency;
            _projectileLaunchPoint = projectileLaunchPointDependency;
        }

        public CombatTargetingModules(params CombatTargetingModule[] modules)
        {
            HashSet<byte> tags = new();

            foreach (CombatTargetingModule module in modules)
            {
                if (module == null)
                    throw new ArgumentException("A targeting module is missing.", nameof(modules));

                if (_modules.TryAdd(module.DataType, module) == false)
                    throw new ArgumentException($"Duplicate targeting module: {module.DataType.Name}", nameof(modules));

                bool hasValidTag = module.HashTag != 0 && tags.Add(module.HashTag);

                if (hasValidTag == false)
                    throw new ArgumentException($"Invalid or duplicate targeting hash tag: {module.HashTag}", nameof(modules));
            }
        }

        public bool TryGet(Type dataType, out CombatTargetingModule module)
        {
            return _modules.TryGetValue(dataType, out module);
        }
    }
}
