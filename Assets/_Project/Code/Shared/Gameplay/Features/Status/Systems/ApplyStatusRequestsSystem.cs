using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Status;

namespace _Project.Code.Shared.Gameplay.Features.Status.Systems
{
    public sealed class ApplyStatusRequestsSystem : IteratingSystem
    {
        private readonly GameContext _game;
        private readonly CombatCatalog _catalog;
        private readonly StatusApplier _statusApplier;
        private readonly StatusCarrierFinder _statusCarrierFinder;

        public ApplyStatusRequestsSystem(Contexts contexts, CombatCatalog catalog,
            StatusApplier statusApplierDependency,
            StatusCarrierFinder statusCarrierFinderDependency
        )
            : base(contexts.game, GameMatcher.StatusApplyRequest)
        {
            _statusApplier = statusApplierDependency;
            _statusCarrierFinder = statusCarrierFinderDependency;
            _game = contexts.game;
            _catalog = catalog;
        }

        protected override void Execute(GameEntity entity)
        {
            StatusApplyRequestComponent request = entity.statusApplyRequest;
            StatusDefinition definition = _catalog.Definitions.StatusById(request.StatusId);
            GameEntity target = _statusCarrierFinder.Find(_game, request.TargetNetworkId);
            uint tick = (uint)_game.simulationTick.Value;
            _statusApplier.Apply(target, definition, request.SourceNetworkId, request.Potency, tick);
        }
    }
}
