using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatAction;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction.Systems
{
    public sealed class TrackActionGroundContactSystem : IteratingSystem
    {
        private const ushort NO_DEFINITION = 0;
        private readonly ActionEventRecorder _actionEventRecorder;

        public TrackActionGroundContactSystem(Contexts contexts, ActionEventRecorder actionEventRecorderDependency)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.NetworkId, GameMatcher.CombatActionState, GameMatcher.CanPerformCombatActions)
            )
        {
            _actionEventRecorder = actionEventRecorderDependency;
        }

        protected override void Execute(GameEntity entity)
        {
            bool isActionGoing = entity.combatActionState.Value.DefinitionId != NO_DEFINITION;

            if (isActionGoing)
                _actionEventRecorder.RememberGroundContact(entity);
        }
    }
}
