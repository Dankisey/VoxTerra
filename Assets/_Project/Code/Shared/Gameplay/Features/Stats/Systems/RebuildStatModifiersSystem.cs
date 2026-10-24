using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.LastingEffects;
using _Project.Code.Shared.EntitasCore;
using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.Stats.Systems
{
    public sealed class RebuildStatModifiersSystem : IteratingSystem
    {
        private const ushort NO_STAT_ID = 0;

        private readonly CombatCatalog _catalog;
        private readonly LastingEffectStackScaler _lastingEffectStackScaler;

        public RebuildStatModifiersSystem(Contexts contexts, CombatCatalog catalog, LastingEffectStackScaler lastingEffectStackScaler)
            : base(
                contexts.game,
                GameMatcher.AllOf(
                    GameMatcher.CombatStatsDirty,
                    GameMatcher.CombatStatuses,
                    GameMatcher.CombatStatModifiers
                )
            )
        {
            _lastingEffectStackScaler = lastingEffectStackScaler;
            _catalog = catalog;
        }

        protected override void Execute(GameEntity entity)
        {
            CombatStatusBuffer statuses = entity.combatStatuses.Value;
            CombatStatModifierBuffer modifiers = default(CombatStatModifierBuffer);

            for (int index = 0; index < statuses.Count; index++)
            {
                CombatStatusEntry status = statuses.EntryAt(index);
                StatusDefinition definition = _catalog.Definitions.StatusById(status.StatusId);

                if (definition != null)
                    AddModifiersOf(entity, definition, status, ref modifiers);
            }

            entity.ReplaceCombatStatModifiers(modifiers);
        }

        private void AddModifiersOf(
            GameEntity entity,
            StatusDefinition definition,
            CombatStatusEntry status,
            ref CombatStatModifierBuffer modifiers
        )
        {
            for (int effectIndex = 0; effectIndex < definition.LastingEffects.Count; effectIndex++)
            {
                ModifyStatLastingEffectData modifier = definition.LastingEffects[effectIndex] as ModifyStatLastingEffectData;
                ushort statId = modifier == null ? NO_STAT_ID : default(CombatDefinitionIdReader).IdOf(modifier.Stat);

                if (statId == NO_STAT_ID)
                    continue;

                bool isAdded = modifiers.TryAdd(
                    statId,
                    status.SourceNetworkId,
                    status.StatusId,
                    (ushort)effectIndex,
                    _lastingEffectStackScaler.AddOf(modifier, status.Stacks),
                    _lastingEffectStackScaler.MultiplierOf(modifier, status.Stacks)
                );

                if (isAdded == false)
                    LogOverflow(entity, status.StatusId);
            }
        }

        private void LogOverflow(GameEntity entity, ushort statusId)
        {
            string carrier = entity.hasNetworkId ? entity.networkId.Value.ToString() : "?";

            Debug.LogError($"Modifier buffer is full: entity {carrier} could not accept modifier from status {statusId}");
        }
    }
}
