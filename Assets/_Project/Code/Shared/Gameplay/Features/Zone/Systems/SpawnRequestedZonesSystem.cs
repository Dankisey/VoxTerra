using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.EntitasCore;
using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.Zone.Systems
{
    /// <remarks>Зона встаёт ровно в точку запроса: точку уже выбрал источник.</remarks>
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
            {
                Debug.LogError($"Зоны {request.DefinitionId} нет в боевом каталоге");

                return;
            }

            uint tick = (uint)_game.simulationTick.Value;
            uint expiresAtTick = tick + (uint)definition.LifetimeTicks;
            uint firstFiringTick = definition.FiresOnSpawn ? tick : tick + (uint)definition.PeriodTicks;

            GameEntity zone = _game.CreateEntity();
            zone.AddPosition(request.Position);
            zone.AddZone(definition.Id, request.OwnerNetworkId, expiresAtTick, firstFiringTick, default(ZoneOccupantBuffer));
        }
    }
}
