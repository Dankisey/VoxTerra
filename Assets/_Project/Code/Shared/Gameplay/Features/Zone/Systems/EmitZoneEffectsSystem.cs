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
    /// <summary>Выпускает эффекты каждой зоны, когда её период дошёл до текущего тика.</summary>
    /// <remarks>
    /// Срок следующего срабатывания двигается прибавлением периода, а не присваиванием
    /// «текущий тик плюс период»: иначе зона, пропустившая тик, съезжала бы со своей сетки,
    /// и переигранный отрезок дал бы другое число срабатываний.
    ///
    /// Зоны обходятся в порядке своего срока и позиции — как и цели внутри каждой, порядок
    /// обязан быть детерминированным: от него зависит порядок созданных запросов урона.
    /// </remarks>
    public sealed class EmitZoneEffectsSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;
        private const float FULL_POTENCY = 1f;

        private readonly GameContext _game;
        private readonly CombatCatalog _catalog;
        private readonly CombatTargetPicker _picker;
        private readonly IGroup<GameEntity> _zones;
        private readonly IGroup<GameEntity> _candidates;
        private readonly List<GameEntity> _zoneBuffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly List<GameEntity> _candidateBuffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _byCreationOrder = CompareZones;

        public EmitZoneEffectsSystem(Contexts contexts, IWorld world, CombatCatalog catalog)
        {
            _game = contexts.game;
            _catalog = catalog;
            _picker = new CombatTargetPicker(world);
            _zones = _game.GetGroup(GameMatcher.AllOf(GameMatcher.Zone, GameMatcher.Position));
            _candidates = _game.GetGroup(GameMatcher.AllOf(
                GameMatcher.NetworkId,
                GameMatcher.Position,
                GameMatcher.CapsuleShape,
                GameMatcher.Health).NoneOf(GameMatcher.Dead));
        }

        public void Execute()
        {
            List<GameEntity> zones = _zones.GetEntities(_zoneBuffer);

            if (zones.Count == 0)
                return;

            zones.Sort(_byCreationOrder);

            List<GameEntity> candidates = _candidates.GetEntities(_candidateBuffer);
            uint tick = (uint)_game.simulationTick.Value;

            for (int index = 0; index < zones.Count; index++)
                Fire(zones[index], candidates, tick);
        }

        private void Fire(GameEntity zone, List<GameEntity> candidates, uint tick)
        {
            ZoneComponent state = zone.zone;

            if (tick < state.NextTickAt || tick >= state.ExpiresAtTick)
                return;

            ZoneDefinition definition = _catalog.Definitions.ZoneById(state.DefinitionId);

            if (definition == null)
                return;

            zone.ReplaceZone(
                state.DefinitionId,
                state.OwnerNetworkId,
                state.ExpiresAtTick,
                state.NextTickAt + (uint)definition.PeriodTicks);

            if (definition.Effects.Count == 0)
                return;

            GameEntity owner = state.OwnerNetworkId == 0u
                ? null
                : _game.GetEntityWithNetworkId(state.OwnerNetworkId);
            float3 position = zone.position.Value;
            AbilityTargetBuffer targets = default(AbilityTargetBuffer);
            targets.Point = position;
            targets.Direction = new float3(0f, 1f, 0f);

            _picker.Pick(
                ShapeOf(definition, position),
                owner,
                state.OwnerNetworkId,
                definition.Side,
                definition.AffectsOwner,
                definition.MaxTargets,
                candidates,
                ref targets);

            if (targets.Count == 0)
                return;

            CombatEffectContext context = new CombatEffectContext(
                state.OwnerNetworkId,
                CombatSourceKind.Zone,
                definition.Id,
                CombatEffectEmitter.NextBatchId(_game),
                tick,
                FULL_POTENCY,
                position,
                targets.Direction);

            CombatEffectEmitter.Emit(_game, definition.Effects, context, targets);
        }

        /// <summary>Объём зоны: капсула от пола вверх на её высоту.</summary>
        /// <remarks>
        /// Капсула, а не сфера: зона стоит на полу и обязана доставать до головы стоящего
        /// в ней персонажа, не расширяясь при этом вбок на его рост. Точка постановки — низ,
        /// как и у самого персонажа, у которого позиция это ступни.
        /// </remarks>
        private static CombatHitShape ShapeOf(ZoneDefinition definition, float3 position)
        {
            return CombatHitShape.Capsule(position, definition.Radius, definition.Height, 0, 1f);
        }

        /// <summary>Порядок обхода зон: сначала поставленные раньше, равные разводит позиция.</summary>
        private static int CompareZones(GameEntity left, GameEntity right)
        {
            int comparison = left.zone.ExpiresAtTick.CompareTo(right.zone.ExpiresAtTick);

            if (comparison != 0)
                return comparison;

            comparison = left.position.Value.x.CompareTo(right.position.Value.x);

            if (comparison != 0)
                return comparison;

            comparison = left.position.Value.y.CompareTo(right.position.Value.y);

            return comparison != 0 ? comparison : left.position.Value.z.CompareTo(right.position.Value.z);
        }
    }
}
