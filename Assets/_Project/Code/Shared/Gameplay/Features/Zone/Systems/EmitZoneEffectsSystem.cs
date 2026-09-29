using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using _Project.Code.Shared.World;
using Entitas;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Zone.Systems
{
    /// <remarks>
    /// Следующее срабатывание сдвигается прибавлением периода, а не «текущий тик плюс период»:
    /// иначе зона, пропустившая тик, съезжала бы со своей сетки, и переигранный отрезок дал бы
    /// другое число срабатываний.
    /// </remarks>
    public sealed class EmitZoneEffectsSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;
        private const float FULL_POTENCY = 1f;
        private const uint NO_OWNER = 0u;
        private const byte WHOLE_VOLUME_INDEX = 0;
        private const float NEUTRAL_DAMAGE_MULTIPLIER = 1f;

        private readonly GameContext _game;
        private readonly CombatCatalog _catalog;
        private readonly CombatTargetPicker _picker;
        private readonly IGroup<GameEntity> _zones;
        private readonly IGroup<GameEntity> _candidates;
        private readonly List<GameEntity> _zoneBuffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly List<GameEntity> _candidateBuffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _byFiringOrder = ZoneFiringOrder.Compare;

        public EmitZoneEffectsSystem(Contexts contexts, IWorld world, CombatCatalog catalog)
        {
            _game = contexts.game;
            _catalog = catalog;
            _picker = new CombatTargetPicker(world);
            _zones = _game.GetGroup(GameMatcher.AllOf(GameMatcher.Zone, GameMatcher.Position));
            _candidates = _game.GetGroup(
                GameMatcher.AllOf(
                    GameMatcher.NetworkId,
                    GameMatcher.Position,
                    GameMatcher.CapsuleShape,
                    GameMatcher.Health
                ).NoneOf(GameMatcher.Dead)
            );
        }

        public void Execute()
        {
            List<GameEntity> zones = _zones.GetEntities(_zoneBuffer);

            if (zones.Count == 0)
                return;

            zones.Sort(_byFiringOrder);

            List<GameEntity> candidates = _candidates.GetEntities(_candidateBuffer);
            uint tick = (uint)_game.simulationTick.Value;

            foreach (GameEntity zone in zones)
                TryFire(zone, candidates, tick);
        }

        private void TryFire(GameEntity zone, List<GameEntity> candidates, uint tick)
        {
            ZoneComponent state = zone.zone;
            bool isDue = tick >= state.NextTickAt && tick < state.ExpiresAtTick;

            if (isDue == false)
                return;

            ZoneDefinition definition = _catalog.Definitions.ZoneById(state.DefinitionId);

            if (definition == null)
                return;

            ScheduleNextFiring(zone, state, definition);

            if (definition.Effects.Count == 0)
                return;

            AbilityTargetBuffer targets = PickTargets(zone, state, definition, candidates);

            if (targets.Count == 0)
                return;

            CombatEffectContext context = new CombatEffectContext(
                state.OwnerNetworkId,
                CombatSourceKind.Zone,
                definition.Id,
                CombatEffectEmitter.NextBatchId(_game),
                tick,
                FULL_POTENCY,
                targets.Point,
                targets.Direction
            );

            CombatEffectEmitter.Emit(_game, _catalog.Definitions, definition.Effects, context, targets);
        }

        private static void ScheduleNextFiring(GameEntity zone, ZoneComponent state, ZoneDefinition definition)
        {
            uint nextTickAt = state.NextTickAt + (uint)definition.PeriodTicks;

            zone.ReplaceZone(state.DefinitionId, state.OwnerNetworkId, state.ExpiresAtTick, nextTickAt);
        }

        private AbilityTargetBuffer PickTargets(
            GameEntity zone,
            ZoneComponent state,
            ZoneDefinition definition,
            List<GameEntity> candidates
        )
        {
            float3 position = zone.position.Value;
            GameEntity owner = OwnerOf(state);
            CombatHitShape volume = VolumeOf(definition, position);

            AbilityTargetBuffer targets = default(AbilityTargetBuffer);
            targets.Point = position;
            targets.Direction = math.up();

            _picker.Pick(
                volume,
                owner,
                state.OwnerNetworkId,
                definition.Side,
                definition.AffectsOwner,
                definition.MaxTargets,
                candidates,
                ref targets
            );

            return targets;
        }

        private GameEntity OwnerOf(ZoneComponent state)
        {
            return state.OwnerNetworkId == NO_OWNER ? null : _game.GetEntityWithNetworkId(state.OwnerNetworkId);
        }

        /// <remarks>
        /// Капсула от пола вверх, а не сфера: зона обязана доставать до головы стоящего в ней,
        /// не расширяясь вбок на его рост. Точка постановки — низ, как ступни у персонажа.
        /// </remarks>
        private static CombatHitShape VolumeOf(ZoneDefinition definition, float3 position)
        {
            return CombatHitShape.Capsule(
                position,
                definition.Radius,
                definition.Height,
                WHOLE_VOLUME_INDEX,
                NEUTRAL_DAMAGE_MULTIPLIER
            );
        }
    }
}
