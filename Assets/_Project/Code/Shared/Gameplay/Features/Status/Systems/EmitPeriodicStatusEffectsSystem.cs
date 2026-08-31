using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using Entitas;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Status.Systems
{
    /// <summary>Выпускает эффекты статусов, у которых наступил очередной период.</summary>
    /// <remarks>
    /// Периодический эффект — обычная эмиссия: горение не знает про урон, оно просто отдаёт
    /// свой <c>Damage</c> общему pipeline. Носители обходятся в порядке <c>NetworkId</c>, а
    /// статусы — в порядке своих слотов: от этого зависит порядок созданных запросов.
    /// Сила эффекта умножается на число стеков, поэтому десять источников горения бьют
    /// в десять раз сильнее одного без единой строки специального кода.
    /// </remarks>
    public sealed class EmitPeriodicStatusEffectsSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 32;

        private readonly GameContext _game;
        private readonly CombatCatalog _catalog;
        private readonly IGroup<GameEntity> _carriers;
        private readonly List<GameEntity> _buffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _byNetworkId =
            (left, right) => left.networkId.Value.CompareTo(right.networkId.Value);

        public EmitPeriodicStatusEffectsSystem(Contexts contexts, CombatCatalog catalog)
        {
            _game = contexts.game;
            _catalog = catalog;
            _carriers = _game.GetGroup(GameMatcher.AllOf(GameMatcher.NetworkId, GameMatcher.CombatStatuses)
                .NoneOf(GameMatcher.Dead));
        }

        public void Execute()
        {
            List<GameEntity> carriers = _carriers.GetEntities(_buffer);

            if (carriers.Count == 0)
                return;

            carriers.Sort(_byNetworkId);
            uint tick = (uint)_game.simulationTick.Value;

            for (int index = 0; index < carriers.Count; index++)
                EmitDueEffects(carriers[index], tick);
        }

        private void EmitDueEffects(GameEntity carrier, uint tick)
        {
            CombatStatusBuffer statuses = carrier.combatStatuses.Value;
            bool advanced = false;

            for (int index = 0; index < statuses.Count; index++)
            {
                if (statuses.IsPeriodicDue(index, tick) == false)
                    continue;

                CombatStatusEntry entry = statuses.EntryAt(index);
                StatusDefinition definition = _catalog.Definitions.StatusById(entry.StatusId);

                if (definition == null || definition.PeriodicEffects.Count == 0)
                    continue;

                Emit(carrier, definition, entry, tick);
                statuses.AdvancePeriodic(index, definition.PeriodTicks);
                advanced = true;
            }

            if (advanced)
                carrier.ReplaceCombatStatuses(statuses);
        }

        private void Emit(GameEntity carrier, StatusDefinition definition, CombatStatusEntry entry, uint tick)
        {
            float3 origin = carrier.hasPosition ? carrier.position.Value : float3.zero;
            CombatEffectContext context = new CombatEffectContext(
                entry.SourceNetworkId,
                CombatSourceKind.Status,
                definition.Id,
                CombatEffectEmitter.NextBatchId(_game),
                tick,
                entry.Potency * entry.Stacks,
                origin,
                float3.zero);

            CombatEffectEmitter.Emit(_game, definition.PeriodicEffects, context, carrier.networkId.Value);
        }
    }
}
