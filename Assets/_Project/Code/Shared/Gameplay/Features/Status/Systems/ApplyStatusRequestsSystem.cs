using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.Status.Systems
{
    public sealed class ApplyStatusRequestsSystem : IteratingSystem
    {
        private readonly GameContext _game;
        private readonly CombatCatalog _catalog;

        public ApplyStatusRequestsSystem(Contexts contexts, CombatCatalog catalog)
            : base(contexts.game, GameMatcher.StatusApplyRequest)
        {
            _game = contexts.game;
            _catalog = catalog;
        }

        protected override void Execute(GameEntity entity)
        {
            StatusApplyRequestComponent request = entity.statusApplyRequest;
            StatusDefinition definition = _catalog.Definitions.StatusById(request.StatusId);
            GameEntity target = StatusCarrierFinder.Find(_game, request.TargetNetworkId);
            uint tick = (uint)_game.simulationTick.Value;

            StatusApplier.Apply(target, definition, request.SourceNetworkId, request.Potency, tick);
        }
    }
}
