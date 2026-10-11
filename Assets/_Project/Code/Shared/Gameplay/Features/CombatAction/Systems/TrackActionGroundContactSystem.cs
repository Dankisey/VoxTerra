using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction.Systems
{
    /// <remarks>
    /// Опора читается после движения, поэтому инструкции на приземление срабатывают в тот же тик.
    /// «В воздухе» — хотя бы один тик действия без опоры: начатое в прыжке действие тоже приземляется.
    /// </remarks>
    public sealed class TrackActionGroundContactSystem : IteratingSystem
    {
        private const ushort NO_DEFINITION = 0;

        public TrackActionGroundContactSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.NetworkId, GameMatcher.CombatActionState, GameMatcher.CanPerformCombatActions)
            )
        {
        }

        protected override void Execute(GameEntity entity)
        {
            bool isActionGoing = entity.combatActionState.Value.DefinitionId != NO_DEFINITION;

            if (isActionGoing)
                ActionEventRecorder.RememberGroundContact(entity);
        }
    }
}
