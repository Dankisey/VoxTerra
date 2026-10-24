using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.BodyThrow;
using _Project.Code.Shared.Gameplay.Features.Mob;
using Unity.Mathematics;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    public sealed class RotateTowardsMoveDirectionSystem : IteratingSystem
    {
        private readonly GameContext _game;
        private readonly MovementSettings _settings;
        private readonly CombatCatalogData _definitions;
        private readonly GrabHeadingFinder _grabHeadings;
        private readonly MobTurnRules _mobTurnRules;
        private readonly MovementStep _movementStep;
        private readonly WallFinder _wallFinder;
        private readonly GrabActionFinder _grabActionFinder;

        public RotateTowardsMoveDirectionSystem(Contexts contexts, MovementSettings settings, CombatCatalog catalog,
            MobTurnRules mobTurnRulesDependency,
            MovementStep movementStepDependency,
            WallFinder wallFinderDependency,
            GrabActionFinder grabActionFinderDependency
        )
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Position, GameMatcher.Direction, GameMatcher.Rotation)
                .NoneOf(GameMatcher.PredictedMovement)
            )
        {
            _grabActionFinder = grabActionFinderDependency;
            _mobTurnRules = mobTurnRulesDependency;
            _movementStep = movementStepDependency;
            _wallFinder = wallFinderDependency;
            _game = contexts.game;
            _settings = settings;
            _definitions = catalog.Definitions;
            _grabHeadings = new GrabHeadingFinder(_game, _definitions, movementStepDependency: _movementStep, grabActionFinderDependency: _grabActionFinder);
        }

        protected override void Execute(GameEntity entity)
        {
            if (TryGetSpinSpeed(entity, out float spinRadiansPerSecond))
            {
                quaternion step = quaternion.RotateY(spinRadiansPerSecond * SimulationTime.TICK_DELTA);
                entity.ReplaceRotation(math.normalize(math.mul(step, entity.rotation.Value)));

                return;
            }

            if (entity.isCanMove == false)
                return;

            bool isClimbing = entity.hasClimb && entity.climb.Value.Mode != ClimbMode.None;

            if (isClimbing)
            {
                entity.ReplaceRotation(quaternion.RotateY(_wallFinder.YawFacing(entity.climb.Value.Wall)));

                return;
            }

            bool keepsAirCourse = entity.isMob && _mobTurnRules.CanTurn(entity) == false;

            if (keepsAirCourse)
                return;

            float3 direction = entity.direction.Value;
            float3 grabHeading = float3.zero;
            bool turnsToGrab = entity.isCanTurnToLookGoal && _grabHeadings.TryGetHeading(entity, out grabHeading);
            bool followsLookGoal = entity.hasMobLookGoal && entity.isCanTurnToLookGoal
                && (entity.mobLookGoal.WhileMoving || _movementStep.HasMoveDirection(direction) == false);

            if (turnsToGrab)
            {
                direction = grabHeading;
            }
            else if (followsLookGoal)
            {
                direction = entity.mobLookGoal.Point - entity.position.Value;
                direction.y = 0f;
            }

            if (_movementStep.HasMoveDirection(direction) == false)
                return;

            quaternion turned = _movementStep.TurnedTowards(entity.rotation.Value, direction, _settings);

            if (entity.hasTurnSpeedLimit)
                turned = _movementStep.TurnedAtMost(entity.rotation.Value, turned, entity.turnSpeedLimit.Value * SimulationTime.TICK_DELTA);

            entity.ReplaceRotation(turned);
        }

        private bool TryGetSpinSpeed(GameEntity entity, out float radiansPerSecond)
        {
            radiansPerSecond = 0f;
            bool hasAction = entity.isMob && entity.hasCombatActionState && entity.combatActionState.Value.ActionId != (ushort)CombatActionId.None;

            if (hasAction == false)
                return false;

            CombatActionState action = entity.combatActionState.Value;
            CombatActionDefinition definition = _definitions.ActionById(action.DefinitionId);

            if (definition == null || definition.SpinsIn((CombatActionPhase)action.PhaseIndex) == false)
                return false;

            uint tick = (uint)_game.simulationTick.Value;
            bool hasStartedPhase = tick >= action.PhaseStartedAtTick;

            if (hasStartedPhase == false)
                return false;

            float share = definition.SlowsSpinIn((CombatActionPhase)action.PhaseIndex) ? RemainingShareOf(action, tick) : 1f;
            radiansPerSecond = math.radians(definition.SpinDegreesPerSecond) * share;

            return true;
        }

        private float RemainingShareOf(in CombatActionState action, uint tick)
        {
            uint phaseTicks = action.PhaseEndsAtTick - action.PhaseStartedAtTick;
            uint remainingTicks = action.PhaseEndsAtTick > tick ? action.PhaseEndsAtTick - tick : 0u;

            return phaseTicks == 0u ? 0f : remainingTicks / (float)phaseTicks;
        }
    }
}
