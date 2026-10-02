using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatAction;

namespace _Project.Code.Shared.Gameplay.Features.Mob.Systems
{
    /// <summary>Двигает фазы действия существ той же машиной, что у игрока: замах, удар, отход, фиксация, прерывание.</summary>
    /// <remarks>
    /// У игрока это делает шаг владельца в конце своего тика, у существа — эта система: его никто
    /// не предсказывает, и состояние лежит в компоненте. Атака, которая копит заряд, у существа
    /// кончается сразу: держать кнопку некому.
    /// </remarks>
    public sealed class AdvanceMobActionsSystem : IteratingSystem
    {
        private readonly GameContext _game;
        private readonly CombatCatalogData _definitions;

        public AdvanceMobActionsSystem(Contexts contexts, CombatCatalog catalog)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Mob, GameMatcher.CombatActionState, GameMatcher.Alive))
        {
            _game = contexts.game;
            _definitions = catalog.Definitions;
        }

        protected override void Execute(GameEntity entity)
        {
            CombatActionState action = entity.combatActionState.Value;
            uint tick = (uint)_game.simulationTick.Value;

            if (CombatActionStateMachine.IsStaggered(action))
            {
                // Поздний ИИ стартует в этом же тике; шаг игрока начинает следующее действие только в следующем.
                if (tick >= action.PhaseEndsAtTick)
                    entity.ReplaceCombatActionState(CombatActionStateMachine.AdvanceStagger(action, tick));

                return;
            }

            bool hasNoAction = action.ActionId == (ushort)CombatActionId.None;

            if (hasNoAction)
                return;

            CombatActionDefinition definition = _definitions.ActionById(action.DefinitionId);
            entity.ReplaceCombatActionState(CombatActionStateMachine.AdvanceAction(action, tick, definition));
        }
    }
}
