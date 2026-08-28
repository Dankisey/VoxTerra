using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.Ability.Systems
{
    /// <summary>Проверяет форму запроса и право источника применить эту способность.</summary>
    /// <remarks>
    /// Проверка идёт отдельным шагом, а не внутри эмиссии: непрошедший запрос остаётся
    /// сущностью и виден отладке, а targeting и эффекты работают только с проверенным.
    /// </remarks>
    public sealed class ValidateAbilityUsageSystem : IteratingSystem
    {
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

            if (request.SourceNetworkId == 0u || request.Tick > (uint)_game.simulationTick.Value)
                return;

            if (_catalog.Definitions.AbilityById(request.AbilityId) == null)
                return;

            GameEntity source = _game.GetEntityWithNetworkId(request.SourceNetworkId);

            if (source == null || source.isEnabled == false || source.isDead || source.hasAbilityLoadout == false)
                return;

            if (HasInLoadout(source.abilityLoadout, request.AbilityId) == false)
                return;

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
