using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.World;
using Entitas;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Zone;

namespace _Project.Code.Shared.Gameplay.Features.Zone.Systems
{
    public sealed class EmitZoneEnterEffectsSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;

        private readonly GameContext _game;
        private readonly CombatCatalog _catalog;
        private readonly ZoneTargetFinder _targets;
        private readonly IGroup<GameEntity> _zones;
        private readonly List<GameEntity> _zoneBuffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _byFiringOrder;
        private readonly CombatHitQuery _combatHitQuery;
        private readonly CombatPoseGeometry _combatPoseGeometry;
        private readonly CombatPoseReader _combatPoseReader;
        private readonly TeamRelation _teamRelation;
        private readonly ZoneEffectEmitter _zoneEffectEmitter;
        private readonly ZoneFiringOrder _zoneFiringOrder;

        public EmitZoneEnterEffectsSystem(Contexts contexts, IWorld world, CombatCatalog catalog,
            CombatHitQuery combatHitQueryDependency,
            CombatPoseGeometry combatPoseGeometryDependency,
            CombatPoseReader combatPoseReaderDependency,
            TeamRelation teamRelationDependency,
            ZoneEffectEmitter zoneEffectEmitterDependency,
            ZoneFiringOrder zoneFiringOrderDependency
        )
        {
            _combatHitQuery = combatHitQueryDependency;
            _combatPoseGeometry = combatPoseGeometryDependency;
            _combatPoseReader = combatPoseReaderDependency;
            _teamRelation = teamRelationDependency;
            _zoneEffectEmitter = zoneEffectEmitterDependency;
            _zoneFiringOrder = zoneFiringOrderDependency;
            _byFiringOrder = _zoneFiringOrder.Compare;
            _game = contexts.game;
            _catalog = catalog;
            _targets = new ZoneTargetFinder(_game, world,
                combatHitQueryDependency: _combatHitQuery,
                combatPoseGeometryDependency: _combatPoseGeometry,
                combatPoseReaderDependency: _combatPoseReader,
                teamRelationDependency: _teamRelation
            );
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
                throw new InvalidOperationException($"Zone {state.DefinitionId} was created without a definition");

            bool greetsArrivals = definition.EnterEffects.Count > 0;

            if (greetsArrivals == false)
                return;

            AbilityTargetBuffer inside = _targets.FindInside(zone, definition);
            AbilityTargetBuffer arrivals = state.Occupants.ArrivalsAmong(inside);
            RememberOccupants(zone, inside);

            if (arrivals.Count == 0)
                return;

            _zoneEffectEmitter.Emit(_game, _catalog.Definitions, zone, definition.EnterEffects, arrivals, tick);
        }

        private void RememberOccupants(GameEntity zone, in AbilityTargetBuffer inside)
        {
            ZoneComponent state = zone.zone;
            ZoneOccupantBuffer occupants = new ZoneOccupantBuffer(inside);

            zone.ReplaceZone(state.DefinitionId, state.OwnerNetworkId, state.ExpiresAtTick, state.NextTickAt, occupants);
        }
    }
}
