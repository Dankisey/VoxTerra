using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.Melee.Systems
{
    /// <summary>Удаляет память попаданий, когда источник вышел из того действия.</summary>
    public sealed class DestroyExpiredMeleeHitRecordsSystem : IteratingSystem
    {
        private readonly GameContext _game;

        public DestroyExpiredMeleeHitRecordsSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.MeleeHitRecord))
        {
            _game = contexts.game;
        }

        protected override void Execute(GameEntity entity)
        {
            MeleeHitRecordComponent record = entity.meleeHitRecord;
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
