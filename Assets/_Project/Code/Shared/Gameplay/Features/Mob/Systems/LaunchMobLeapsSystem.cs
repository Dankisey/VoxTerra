using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Movement;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Mob.Systems
{
    /// <summary>Просит толчок в себя, которым существо прыгает в замахе: вверх и вперёд по курсу удара.</summary>
    /// <remarks>
    /// Тик выбран так, чтобы тело упало к началу активной фазы (<see cref="ActionLeap"/>). Толчок исполняет общая система
    /// толчков ниже по тику, движение получает его следующим тиком — поэтому запрос уходит за тик до отрыва. Вертикаль
    /// толчка отрабатывает разом, как прыжок; горизонталь в воздухе не гаснет, а действие держит существо на месте,
    /// и ходьба её не перебивает.
    /// </remarks>
    public sealed class LaunchMobLeapsSystem : IteratingSystem
    {
        private const uint REQUEST_LEAD_TICKS = 1u;

        private readonly GameContext _game;
        private readonly CombatCatalogData _definitions;
        private readonly MovementSettings _movement;

        public LaunchMobLeapsSystem(Contexts contexts, CombatCatalog catalog, MovementSettings movement)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Mob, GameMatcher.NetworkId, GameMatcher.CombatActionState, GameMatcher.Alive))
        {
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
            bool isLeapDue = definition != null && definition.HasLeap && requestTick == ActionLeap.LaunchTickOf(action.ActionStartedAtTick, definition, _movement.Gravity);

            if (isLeapDue == false)
                return;

            float upSpeed = ActionLeap.LaunchUpSpeedOf(definition.LeapHeight, _movement.Gravity);
            float forwardSpeed = ActionLeap.ForwardSpeedOf(definition.LeapDistance, definition.LeapHeight, _movement.Gravity);
            float3 forward = math.mul(quaternion.RotateY(action.LockedYaw), new float3(0f, 0f, 1f));
            float3 push = forward * forwardSpeed + new float3(0f, upSpeed, 0f);
            uint self = entity.networkId.Value;

            _game.CreateEntity().AddKnockbackRequest(self, self, math.normalize(push), math.length(push));
        }
    }
}
