using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.Status.Systems
{
    /// <summary>Кладёт статус в набор цели по его собственной политике стеков.</summary>
    /// <remarks>
    /// Ключ набора — статус и его область: у <c>Global</c> источник обнуляется, у
    /// <c>PerSource</c> каждый источник занимает свой слот. Набор ограничен и переполнение
    /// не молчит: validator считает достижимый максимум заранее, а runtime пишет ошибку
    /// и отбрасывает лишний статус, но не трогает уже висящие.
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

            if (definition == null || request.TargetNetworkId == 0u)
                return;

            GameEntity target = _game.GetEntityWithNetworkId(request.TargetNetworkId);

            if (target == null || target.isEnabled == false || target.isDead || target.hasCombatStatuses == false)
                return;

            CombatStatusBuffer statuses = target.combatStatuses.Value;
            CombatStatusApplyResult result = statuses.Apply(
                definition,
                request.SourceNetworkId,
                request.Potency,
                (uint)_game.simulationTick.Value);

            if (result == CombatStatusApplyResult.OverflowRejected)
            {
                Debug.LogError(
                    "Набор статусов переполнен: сущность "
                    + request.TargetNetworkId
                    + " не приняла статус "
                    + request.StatusId);

                return;
            }

            if (result == CombatStatusApplyResult.IgnoredWeaker)
                return;

            target.ReplaceCombatStatuses(statuses);
        }
    }
}
