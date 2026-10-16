using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using Entitas;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Status.Systems
{
    /// <remarks>
    /// Периодический эффект — обычная эмиссия в общий конвейер. Носители обходятся по <c>NetworkId</c>,
    /// статусы — по слотам: от этого зависит порядок запросов. Сила умножается на число стеков.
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

            IMatcher<GameEntity> livingCarriers = GameMatcher
                .AllOf(GameMatcher.NetworkId, GameMatcher.CombatStatuses)
                .NoneOf(GameMatcher.Dead);

            _carriers = _game.GetGroup(livingCarriers);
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
            bool hasAdvanced = false;

            for (int index = 0; index < statuses.Count; index++)
            {
                if (statuses.IsPeriodicDue(index, tick) == false)
                    continue;

                CombatStatusEntry entry = statuses.EntryAt(index);
                StatusDefinition definition = _catalog.Definitions.StatusById(entry.StatusId);
                bool hasPeriodicEffects = definition != null && definition.PeriodicEffects.Count > 0;

                if (hasPeriodicEffects == false)
                    continue;

                Emit(carrier, definition, entry, tick);
                statuses.AdvancePeriodic(index, definition.PeriodTicks);
                hasAdvanced = true;
            }

            if (hasAdvanced)
                carrier.ReplaceCombatStatuses(statuses);
        }

        private void Emit(GameEntity carrier, StatusDefinition definition, CombatStatusEntry entry, uint tick)
        {
            float3 origin = carrier.hasPosition ? carrier.position.Value : float3.zero;
            float stackedPotency = entry.Potency * entry.Stacks;
            uint batchId = CombatEffectEmitter.NextBatchId(_game);

            CombatEffectContext context = new CombatEffectContext(
                entry.SourceNetworkId,
                CombatSourceKind.Status,
                definition.Id,
                batchId,
                tick,
                stackedPotency,
                origin,
                float3.zero
            );

            CombatEffectEmitter.Emit(_game, _catalog.Definitions, definition.PeriodicEffects, context, carrier.networkId.Value);
        }
    }
}
