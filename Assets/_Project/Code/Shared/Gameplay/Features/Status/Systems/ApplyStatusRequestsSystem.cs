using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.Status.Systems
{
    /// <remarks>
    /// Ключ набора — статус и его область: у <c>Global</c> источник обнуляется, у <c>PerSource</c>
    /// каждый источник занимает свой слот. Переполнение пишет ошибку и отбрасывает только новый статус.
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

            if (definition == null)
                return;

            GameEntity target = StatusCarrierFinder.Find(_game, request.TargetNetworkId);
            bool canReceiveStatus = target != null && target.isDead == false;

            if (canReceiveStatus == false)
                return;

            CombatStatusBuffer statuses = target.combatStatuses.Value;
            uint tick = (uint)_game.simulationTick.Value;

            CombatStatusApplyResult result = statuses.Apply(
                definition,
                request.SourceNetworkId,
                request.Potency,
                tick
            );

            if (result == CombatStatusApplyResult.OverflowRejected)
            {
                Debug.LogError(
                    $"Набор статусов переполнен: сущность {request.TargetNetworkId} "
                    + $"не приняла статус {request.StatusId}"
                );

                return;
            }

            if (result == CombatStatusApplyResult.IgnoredWeaker)
                return;

            target.ReplaceCombatStatuses(statuses);
        }
    }
}
