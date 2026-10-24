using System.Collections.Generic;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.Ability.Systems;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.Health;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction.Targeting
{
    public sealed class CombatTargetingContext
    {
        private readonly GameContext _game;
        private readonly CombatCatalog _catalog;
        private readonly ICombatHistory _history;
        private readonly CombatTargetPicker _picker;
        private readonly AbilityAimPointFinder _aimPoints;
        private readonly AimedTargetFinder _aimedTargets;
        private readonly AimedTargetRules _aimedTargetRules;
        private readonly CombatAimOrigin _combatAimOrigin;
        private readonly CombatHitQuery _combatHitQuery;
        private readonly CombatPoseGeometry _combatPoseGeometry;
        private readonly CombatPoseReader _combatPoseReader;
        private readonly LivingEntityFinder _livingEntityFinder;
        private readonly TeamRelation _teamRelation;
        private readonly VoxelRaycast _voxelRaycast;

        public CombatTargetingContext(GameContext game, IWorld world, CombatCatalog catalog, ICombatHistory history,
            AimedTargetRules aimedTargetRulesDependency,
            CombatAimOrigin combatAimOriginDependency,
            CombatHitQuery combatHitQueryDependency,
            CombatPoseGeometry combatPoseGeometryDependency,
            CombatPoseReader combatPoseReaderDependency,
            LivingEntityFinder livingEntityFinderDependency,
            TeamRelation teamRelationDependency,
            VoxelRaycast voxelRaycastDependency,
            AbilityAimCalculator aimCalculator
        )
        {
            _aimedTargetRules = aimedTargetRulesDependency;
            _combatAimOrigin = combatAimOriginDependency;
            _combatHitQuery = combatHitQueryDependency;
            _combatPoseGeometry = combatPoseGeometryDependency;
            _combatPoseReader = combatPoseReaderDependency;
            _livingEntityFinder = livingEntityFinderDependency;
            _teamRelation = teamRelationDependency;
            _voxelRaycast = voxelRaycastDependency;
            _game = game;
            _catalog = catalog;
            _history = history;
            _picker = new CombatTargetPicker(world,
                combatHitQueryDependency: _combatHitQuery,
                combatPoseGeometryDependency: _combatPoseGeometry,
                combatPoseReaderDependency: _combatPoseReader,
                teamRelationDependency: _teamRelation
            );
            _aimPoints = new AbilityAimPointFinder(world, catalog, aimCalculator);
            _aimedTargets = new AimedTargetFinder(game, world, catalog, history,
                aimedTargetRulesDependency: _aimedTargetRules,
                combatAimOriginDependency: _combatAimOrigin,
                combatPoseReaderDependency: _combatPoseReader,
                livingEntityFinderDependency: _livingEntityFinder,
                voxelRaycastDependency: _voxelRaycast,
                teamRelation: _teamRelation
            );
        }

        public GameContext Game => _game;

        public void FindAimPoint(in ActionFiring firing, float reach, ref AbilityTargetBuffer targets)
        {
            _aimPoints.Find(firing.Command, firing.SourceFeet, reach, ref targets);
        }

        public void FindAimedTarget(in ActionFiring firing, AimedTargetCombatTargetingData targeting, ref AbilityTargetBuffer targets)
        {
            _aimedTargets.Find(firing, targeting, ref targets);
        }

        public void Pick(CombatTargetQuery query, in ActionFiring firing, List<GameEntity> candidates, ref AbilityTargetBuffer targets)
        {
            float3 eye = _combatAimOrigin.EyeOf(firing.SourceFeet, firing.Action.LockedYaw, _catalog.Aim);
            CombatTargetQuery seen = query.SeenFrom(eye);
            uint serverTick = (uint)_game.simulationTick.Value;
            CombatTargetQuery historical = seen.WithPosesAt(_history, serverTick, firing.Tick);
            _picker.Pick(historical, candidates, ref targets);
        }
    }
}
