using _Project.Code.Shared.Gameplay.Features.Melee;
using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.Melee.Systems
{
    /// <summary>Удаляет память попаданий, когда источник вышел из соответствующего действия.</summary>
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

            if (source == null
                || source.isEnabled == false
                || source.hasCombatActionState == false
                || source.combatActionState.ActionInstanceId != record.ActionInstanceId)
            {
                entity.Destroy();
            }
        }
    }
}
