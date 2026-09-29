using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.Stats.Systems
{
    /// <summary>Собирает модификаторы статов заново из длящихся эффектов висящих статусов.</summary>
    /// <remarks>
    /// Модификатор своей жизни не имеет: он лежит в статусе и уходит вместе с ним, поэтому набор
    /// пересобирается целиком, а не правится по одному. Сила учитывает стаки статуса
    /// (<see cref="LastingEffectStackScaler"/>). Флаг пересчёта снимает резолвер ниже.
    /// </remarks>
    public sealed class RebuildStatModifiersSystem : IteratingSystem
    {
        private const ushort NO_STAT_ID = 0;

        private readonly CombatCatalog _catalog;

        public RebuildStatModifiersSystem(Contexts contexts, CombatCatalog catalog)
            : base(
                contexts.game,
                GameMatcher.AllOf(
                    GameMatcher.CombatStatsDirty,
                    GameMatcher.CombatStatuses,
                    GameMatcher.CombatStatModifiers
                )
            )
        {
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

        private static void AddModifiersOf(
            GameEntity entity,
            StatusDefinition definition,
            CombatStatusEntry status,
            ref CombatStatModifierBuffer modifiers
        )
        {
            for (int effectIndex = 0; effectIndex < definition.LastingEffects.Count; effectIndex++)
            {
                ModifyStatLastingEffectData modifier = definition.LastingEffects[effectIndex] as ModifyStatLastingEffectData;
                ushort statId = modifier == null ? NO_STAT_ID : CombatDefinition.IdOf(modifier.Stat);

                if (statId == NO_STAT_ID)
                    continue;

                bool isAdded = modifiers.TryAdd(
                    statId,
                    status.SourceNetworkId,
                    status.StatusId,
                    (ushort)effectIndex,
                    LastingEffectStackScaler.AddOf(modifier, status.Stacks),
                    LastingEffectStackScaler.MultiplierOf(modifier, status.Stacks)
                );

                if (isAdded == false)
                    LogOverflow(entity, status.StatusId);
            }
        }

        private static void LogOverflow(GameEntity entity, ushort statusId)
        {
            string carrier = entity.hasNetworkId ? entity.networkId.Value.ToString() : "?";

            Debug.LogError($"Набор модификаторов переполнен: сущность {carrier} не приняла модификатор статуса {statusId}");
        }
    }
}
