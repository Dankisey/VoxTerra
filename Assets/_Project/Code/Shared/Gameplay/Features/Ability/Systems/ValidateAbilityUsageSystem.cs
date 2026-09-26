using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.Ability.Systems
{
    /// <summary>Проверяет форму запроса и право источника применить эту способность.</summary>
    /// <remarks>Отдельным шагом: непрошедший запрос остаётся сущностью и виден отладке.</remarks>
    public sealed class ValidateAbilityUsageSystem : IteratingSystem
    {
        private const uint NO_SOURCE = 0u;

        private readonly GameContext _game;
        private readonly CombatCatalog _catalog;

        public ValidateAbilityUsageSystem(Contexts contexts, CombatCatalog catalog)
            : base(contexts.game, GameMatcher.AbilityUsageRequest)
        {
            _game = contexts.game;
            _catalog = catalog;
        }

        protected override void Execute(GameEntity entity)
        {
            AbilityUsageRequestComponent request = entity.abilityUsageRequest;
            bool hasSource = request.SourceNetworkId != NO_SOURCE;
            bool isFromFuture = request.Tick > (uint)_game.simulationTick.Value;
            bool isKnownAbility = _catalog.Definitions.AbilityById(request.AbilityId) != null;

            if (hasSource == false || isFromFuture || isKnownAbility == false)
                return;

            GameEntity source = _game.GetEntityWithNetworkId(request.SourceNetworkId);
            bool canUse = source != null && source.isEnabled && source.isDead == false && source.hasAbilityLoadout;

            if (canUse && HasInLoadout(source.abilityLoadout, request.AbilityId))
                entity.isAbilityUsageValidated = true;
        }

        private static bool HasInLoadout(AbilityLoadoutComponent loadout, ushort abilityId)
        {
            return loadout.AbilityOneId == abilityId
                || loadout.AbilityTwoId == abilityId
                || loadout.AbilityThreeId == abilityId;
        }
    }
}
