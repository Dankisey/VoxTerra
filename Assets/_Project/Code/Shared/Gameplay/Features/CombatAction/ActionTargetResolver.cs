using System.Collections.Generic;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Targeting;
using _Project.Code.Shared.World;
using UnityEngine;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.Ability.Systems;
using _Project.Code.Shared.Gameplay.Features.Health;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction
{
    public sealed class ActionTargetResolver
    {
        private readonly CombatTargetingContext _context;
        private readonly AimedTargetRules _aimedTargetRules;
        private readonly CombatAimOrigin _combatAimOrigin;
        private readonly CombatHitQuery _combatHitQuery;
        private readonly CombatPoseGeometry _combatPoseGeometry;
        private readonly CombatPoseReader _combatPoseReader;
        private readonly CombatTargetingModules _combatTargetingModules;
        private readonly LivingEntityFinder _livingEntityFinder;
        private readonly LookDirection _lookDirection;
        private readonly TeamRelation _teamRelation;
        private readonly VoxelRaycast _voxelRaycast;
        private readonly AbilityAimCalculator _abilityAimCalculator;

        public ActionTargetResolver(GameContext game, IWorld world, CombatCatalog catalog, ICombatHistory history,
            AimedTargetRules aimedTargetRulesDependency,
            CombatAimOrigin combatAimOriginDependency,
            CombatHitQuery combatHitQueryDependency,
            CombatPoseGeometry combatPoseGeometryDependency,
            CombatPoseReader combatPoseReaderDependency,
            CombatTargetingModules combatTargetingModulesDependency,
            LivingEntityFinder livingEntityFinderDependency,
            LookDirection lookDirectionDependency,
            TeamRelation teamRelationDependency,
            VoxelRaycast voxelRaycastDependency,
            AbilityAimCalculator abilityAimCalculatorDependency
        )
        {
            _abilityAimCalculator = abilityAimCalculatorDependency;
            _aimedTargetRules = aimedTargetRulesDependency;
            _combatAimOrigin = combatAimOriginDependency;
            _combatHitQuery = combatHitQueryDependency;
            _combatPoseGeometry = combatPoseGeometryDependency;
            _combatPoseReader = combatPoseReaderDependency;
            _combatTargetingModules = combatTargetingModulesDependency;
            _livingEntityFinder = livingEntityFinderDependency;
            _lookDirection = lookDirectionDependency;
            _teamRelation = teamRelationDependency;
            _voxelRaycast = voxelRaycastDependency;
            _context = new CombatTargetingContext(game, world, catalog, history,
                aimedTargetRulesDependency: _aimedTargetRules,
                combatAimOriginDependency: _combatAimOrigin,
                combatHitQueryDependency: _combatHitQuery,
                combatPoseGeometryDependency: _combatPoseGeometry,
                combatPoseReaderDependency: _combatPoseReader,
                livingEntityFinderDependency: _livingEntityFinder,
                teamRelationDependency: _teamRelation,
                voxelRaycastDependency: _voxelRaycast,
                aimCalculator: _abilityAimCalculator
            );
        }

        public AbilityTargetBuffer Resolve(in ActionFiring firing, List<GameEntity> candidates)
        {
            CombatTargetingData targeting = firing.Instruction.Targeting;
            CombatTargetingModule module = null;
            bool hasModule = targeting != null && _combatTargetingModules.TryGet(targeting.GetType(), out module);

            if (hasModule == false)
            {
                Debug.LogError("No supported targeting is set for target selection");

                return default;
            }

            AbilityTargetBuffer targets = default;
            targets.Point = firing.SourceFeet;
            targets.Direction = _lookDirection.Of(firing.Action.LockedYaw, firing.Command.Pitch);
            module.Resolve(targeting, firing, _context, candidates, ref targets);

            return targets;
        }
    }
}
