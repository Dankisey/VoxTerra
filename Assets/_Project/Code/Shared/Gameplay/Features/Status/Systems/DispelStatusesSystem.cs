using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.Status.Systems
{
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
            GameEntity target = StatusCarrierFinder.Find(_game, request.TargetNetworkId);

            if (target == null)
                return;

            CombatStatusBuffer statuses = target.combatStatuses.Value;
            int removedCount = statuses.RemoveStatus(request.StatusId);

            if (removedCount == 0)
                return;

            CombatStatusWriter.Write(target, statuses);
        }
    }
}
