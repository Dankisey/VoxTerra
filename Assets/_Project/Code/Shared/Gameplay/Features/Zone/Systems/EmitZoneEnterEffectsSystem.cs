using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.World;
using Entitas;

namespace _Project.Code.Shared.Gameplay.Features.Zone.Systems
{
    /// <remarks>
    /// Вход проверяется каждый тик, а не по периоду пребывания: иначе вбежавший и выбежавший
    /// между двумя срабатываниями не получил бы ничего. Вышедший выпадает из списка стоящих
    /// внутри, поэтому вернувшийся получает вход снова. Выхода нет намеренно: «пока внутри»
    /// делается коротким статусом, который обновляет пребывание.
    ///
    /// Зона без эффектов входа никого не запоминает: помнить незачем, а выборка стоит
    /// просмотра вокселей на каждого кандидата каждый тик.
    /// </remarks>
    public sealed class EmitZoneEnterEffectsSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;

        private readonly GameContext _game;
        private readonly CombatCatalog _catalog;
        private readonly ZoneTargetFinder _targets;
        private readonly IGroup<GameEntity> _zones;
        private readonly List<GameEntity> _zoneBuffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _byFiringOrder = ZoneFiringOrder.Compare;

        public EmitZoneEnterEffectsSystem(Contexts contexts, IWorld world, CombatCatalog catalog)
        {
            _game = contexts.game;
            _catalog = catalog;
            _targets = new ZoneTargetFinder(_game, world);
            _zones = _game.GetGroup(GameMatcher.AllOf(GameMatcher.Zone, GameMatcher.Position));
        }

        public void Execute()
        {
            List<GameEntity> zones = _zones.GetEntities(_zoneBuffer);

            if (zones.Count == 0)
                return;

            zones.Sort(_byFiringOrder);
            uint tick = (uint)_game.simulationTick.Value;

            foreach (GameEntity zone in zones)
                GreetArrivals(zone, tick);
        }

        private void GreetArrivals(GameEntity zone, uint tick)
        {
            ZoneComponent state = zone.zone;
            bool isStanding = tick < state.ExpiresAtTick;

            if (isStanding == false)
                return;

            ZoneDefinition definition = _catalog.Definitions.ZoneById(state.DefinitionId);

            if (definition == null)
                throw new InvalidOperationException($"Зона {state.DefinitionId} создана без определения");

            bool greetsArrivals = definition.EnterEffects.Count > 0;

            if (greetsArrivals == false)
                return;

            AbilityTargetBuffer inside = _targets.FindInside(zone, definition);
            AbilityTargetBuffer arrivals = state.Occupants.ArrivalsAmong(inside);
            RememberOccupants(zone, inside);

            if (arrivals.Count == 0)
                return;

            ZoneEffectEmitter.Emit(_game, _catalog.Definitions, zone, definition.EnterEffects, arrivals, tick);
        }

        private static void RememberOccupants(GameEntity zone, in AbilityTargetBuffer inside)
        {
            ZoneComponent state = zone.zone;
            ZoneOccupantBuffer occupants = ZoneOccupantBuffer.Of(inside);

            zone.ReplaceZone(state.DefinitionId, state.OwnerNetworkId, state.ExpiresAtTick, state.NextTickAt, occupants);
        }
    }
}
