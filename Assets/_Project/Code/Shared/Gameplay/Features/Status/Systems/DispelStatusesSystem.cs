using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.Status.Systems
{
    /// <summary>Снимает статус явным запросом, не дожидаясь конца его длительности.</summary>
    public sealed class DispelStatusesSystem : IteratingSystem
    {
        private readonly GameContext _game;

        public DispelStatusesSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.StatusDispelRequest)
        {
            _game = contexts.game;
        }

        protected override void Execute(GameEntity entity)
        {
            StatusDispelRequestComponent request = entity.statusDispelRequest;

            if (request.TargetNetworkId == 0u)
                return;

            GameEntity target = _game.GetEntityWithNetworkId(request.TargetNetworkId);

            if (target == null || target.isEnabled == false || target.hasCombatStatuses == false)
                return;

            CombatStatusBuffer statuses = target.combatStatuses.Value;

            if (statuses.RemoveStatus(request.StatusId) == 0)
                return;

            target.ReplaceCombatStatuses(statuses);
        }
    }
}
