using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.Zone.Systems
{
    /// <summary>Ставит зону в мир по запросу эффекта.</summary>
    /// <remarks>
    /// Зона появляется ровно там, куда её положил targeting способности: точку под прицелом
    /// считает <c>ResolveAbilityTargetsSystem</c>, обрезая её первым же твёрдым блоком, —
    /// поэтому ловушка не встаёт за стеной.
    /// </remarks>
    public sealed class SpawnRequestedZonesSystem : IteratingSystem
    {
        private readonly GameContext _game;
        private readonly CombatCatalog _catalog;

        public SpawnRequestedZonesSystem(Contexts contexts, CombatCatalog catalog)
            : base(contexts.game, GameMatcher.ZoneSpawnRequest)
        {
            _game = contexts.game;
            _catalog = catalog;
        }

        protected override void Execute(GameEntity entity)
        {
            ZoneSpawnRequestComponent request = entity.zoneSpawnRequest;
            ZoneDefinition definition = _catalog.Definitions.ZoneById(request.DefinitionId);

            if (definition == null)
                return;

            uint tick = (uint)_game.simulationTick.Value;

            GameEntity zone = _game.CreateEntity();
            zone.AddPosition(request.Position);
            zone.AddZone(
                definition.Id,
                request.OwnerNetworkId,
                tick + (uint)definition.LifetimeTicks,
                definition.FiresOnSpawn ? tick : tick + (uint)definition.PeriodTicks);
        }
    }
}
