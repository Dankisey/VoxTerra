using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.Status.Systems
{
    /// <remarks>
    /// Ключ набора — статус и его область: у <c>Global</c> источник обнуляется, у <c>PerSource</c>
    /// каждый источник занимает свой слот. Сама постановка и переполнение — в <see cref="StatusApplier"/>.
    /// </remarks>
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
