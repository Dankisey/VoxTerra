using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Status;

namespace _Project.Code.Shared.Gameplay.Features.Status.Systems
{
    public sealed class DispelStatusesSystem : IteratingSystem
    {
        private readonly GameContext _game;
        private readonly CombatStatusWriter _combatStatusWriter;
        private readonly StatusCarrierFinder _statusCarrierFinder;

        public DispelStatusesSystem(Contexts contexts,
            CombatStatusWriter combatStatusWriterDependency,
            StatusCarrierFinder statusCarrierFinderDependency
        )
            : base(contexts.game, GameMatcher.StatusDispelRequest)
        {
            _combatStatusWriter = combatStatusWriterDependency;
            _statusCarrierFinder = statusCarrierFinderDependency;
            _game = contexts.game;
        }

        protected override void Execute(GameEntity entity)
        {
            StatusDispelRequestComponent request = entity.statusDispelRequest;
            GameEntity target = _statusCarrierFinder.Find(_game, request.TargetNetworkId);

            if (target == null)
                return;

            CombatStatusBuffer statuses = target.combatStatuses.Value;
            int removedCount = statuses.RemoveStatus(request.StatusId);

            if (removedCount == 0)
                return;

            _combatStatusWriter.Write(target, statuses);
        }
    }
}
