using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.Status.Systems
{
    /// <summary>Снимает статусы, чей абсолютный тик окончания уже наступил.</summary>
    public sealed class ExpireStatusesSystem : IteratingSystem
    {
        private readonly GameContext _game;

        public ExpireStatusesSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.CombatStatuses)
        {
            _game = contexts.game;
        }

        protected override void Execute(GameEntity entity)
        {
            CombatStatusBuffer statuses = entity.combatStatuses.Value;

            if (statuses.Count == 0)
                return;

            if (statuses.RemoveExpired((uint)_game.simulationTick.Value) == 0)
                return;

            entity.ReplaceCombatStatuses(statuses);
        }
    }
}
