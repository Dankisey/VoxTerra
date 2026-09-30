using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction.Systems
{
    /// <summary>Удаляет память попаданий, когда источник вышел из того действия.</summary>
    public sealed class DestroyExpiredActionHitRecordsSystem : IteratingSystem
    {
        private readonly GameContext _game;

        public DestroyExpiredActionHitRecordsSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.ActionHitRecord))
        {
            _game = contexts.game;
        }

        protected override void Execute(GameEntity entity)
        {
            ActionHitRecordComponent record = entity.actionHitRecord;
            GameEntity source = _game.GetEntityWithNetworkId(record.SourceNetworkId);
            bool isSameActionGoing = source != null
                && source.isEnabled
                && source.hasCombatActionState
                && source.combatActionState.Value.ActionInstanceId == record.ActionInstanceId;

            if (isSameActionGoing == false)
                entity.Destroy();
        }
    }
}
