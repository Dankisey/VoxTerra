using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Status;

namespace _Project.Code.Shared.Gameplay.Features.Status.Systems
{
    public sealed class ExpireStatusesSystem : IteratingSystem
    {
        private readonly GameContext _game;
        private readonly CombatStatusWriter _combatStatusWriter;

        public ExpireStatusesSystem(Contexts contexts, CombatStatusWriter combatStatusWriterDependency)
            : base(contexts.game, GameMatcher.CombatStatuses)
        {
            _combatStatusWriter = combatStatusWriterDependency;
            _game = contexts.game;
        }

        protected override void Execute(GameEntity entity)
        {
            CombatStatusBuffer statuses = entity.combatStatuses.Value;

            if (statuses.Count == 0)
                return;

            uint tick = (uint)_game.simulationTick.Value;
            int removedCount = statuses.RemoveExpired(tick);

            if (removedCount == 0)
                return;

            _combatStatusWriter.Write(entity, statuses);
        }
    }
}
