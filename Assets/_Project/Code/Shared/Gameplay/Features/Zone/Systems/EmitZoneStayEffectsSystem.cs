using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.World;
using Entitas;

namespace _Project.Code.Shared.Gameplay.Features.Zone.Systems
{
    /// <remarks>
    /// Следующее срабатывание сдвигается прибавлением периода, а не «текущий тик плюс период»:
    /// иначе зона, пропустившая тик, съезжала бы со своей сетки, и переигранный отрезок дал бы
    /// другое число срабатываний.
    /// </remarks>
    public sealed class EmitZoneStayEffectsSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;

        private readonly GameContext _game;
        private readonly CombatCatalog _catalog;
        private readonly ZoneTargetFinder _targets;
        private readonly IGroup<GameEntity> _zones;
        private readonly List<GameEntity> _zoneBuffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _byFiringOrder = ZoneFiringOrder.Compare;

        public EmitZoneStayEffectsSystem(Contexts contexts, IWorld world, CombatCatalog catalog)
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
                FireIfDue(zone, tick);
        }

        private void FireIfDue(GameEntity zone, uint tick)
        {
            ZoneComponent state = zone.zone;
            bool isDue = tick >= state.NextTickAt && tick < state.ExpiresAtTick;

            if (isDue == false)
                return;

            ZoneDefinition definition = _catalog.Definitions.ZoneById(state.DefinitionId);

            if (definition == null)
                throw new InvalidOperationException($"Зона {state.DefinitionId} создана без определения");

            ScheduleNextFiring(zone, definition);

            if (definition.StayEffects.Count == 0)
                return;

            AbilityTargetBuffer inside = _targets.FindInside(zone, definition);

            if (inside.Count == 0)
                return;

            ZoneEffectEmitter.Emit(_game, _catalog.Definitions, zone, definition.StayEffects, inside, tick);
        }

        private static void ScheduleNextFiring(GameEntity zone, ZoneDefinition definition)
        {
            ZoneComponent state = zone.zone;
            uint nextTickAt = state.NextTickAt + (uint)definition.PeriodTicks;

            zone.ReplaceZone(state.DefinitionId, state.OwnerNetworkId, state.ExpiresAtTick, nextTickAt, state.Occupants);
        }
    }
}
