using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Movement;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Mob.Systems
{
    public sealed class LaunchMobLeapsSystem : IteratingSystem
    {
        private const uint REQUEST_LEAD_TICKS = 1u;

        private readonly GameContext _game;
        private readonly CombatCatalogData _definitions;
        private readonly MovementSettings _movement;
        private readonly ActionLeap _actionLeap;

        public LaunchMobLeapsSystem(Contexts contexts, CombatCatalog catalog, MovementSettings movement, ActionLeap actionLeapDependency)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Mob, GameMatcher.NetworkId, GameMatcher.CombatActionState, GameMatcher.Alive))
        {
            _actionLeap = actionLeapDependency;
            _game = contexts.game;
            _definitions = catalog.Definitions;
            _movement = movement;
        }

        protected override void Execute(GameEntity entity)
        {
            CombatActionState action = entity.combatActionState.Value;
            bool isWindup = action.ActionId != (ushort)CombatActionId.None && (CombatActionPhase)action.PhaseIndex == CombatActionPhase.Windup;

            if (isWindup == false)
                return;

            CombatActionDefinition definition = _definitions.ActionById(action.DefinitionId);
            uint requestTick = (uint)_game.simulationTick.Value + REQUEST_LEAD_TICKS;
            bool isLeapDue = definition != null && definition.HasLeap && requestTick == _actionLeap.LaunchTickOf(action.ActionStartedAtTick, definition, _movement.Gravity);

            if (isLeapDue == false)
                return;

            float upSpeed = _actionLeap.LaunchUpSpeedOf(definition.LeapHeight, _movement.Gravity);
            float forwardSpeed = _actionLeap.ForwardSpeedOf(definition.LeapDistance, definition.LeapHeight, _movement.Gravity);
            float3 forward = math.mul(quaternion.RotateY(action.LockedYaw), new float3(0f, 0f, 1f));
            float3 push = forward * forwardSpeed + new float3(0f, upSpeed, 0f);
            uint self = entity.networkId.Value;

            _game.CreateEntity().AddKnockbackRequest(self, self, math.normalize(push), math.length(push));
        }
    }
}
