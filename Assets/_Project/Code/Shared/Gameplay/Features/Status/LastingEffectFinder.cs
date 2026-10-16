using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.LastingEffects;

namespace _Project.Code.Shared.Gameplay.Features.Status
{
    /// <summary>Ищет на носителе статусы, в которых лежит длящийся эффект нужного вида.</summary>
    /// <remarks>
    /// Срок любой защиты выводится из висящих статусов, а не хранится рядом: так у неё нет второго
    /// источника правды, который пришлось бы гасить вместе со статусом.
    /// </remarks>
    public static class LastingEffectFinder
    {
        public const uint NO_END = 0u;
        public const int NOT_FOUND = -1;

        /// <summary>Самый поздний конец статуса с эффектом этого вида; ноль — такого статуса нет.</summary>
        public static uint LatestEndOf<T>(GameEntity carrier, CombatCatalogData definitions) where T : LastingEffectData
        {
            if (CanCarryStatuses(carrier) == false || definitions == null)
                return NO_END;

            CombatStatusBuffer statuses = carrier.combatStatuses.Value;
            uint latestEnd = NO_END;

            for (int index = 0; index < statuses.Count; index++)
            {
                CombatStatusEntry status = statuses.EntryAt(index);
                bool isLater = status.ExpiresAtTick > latestEnd;

                if (isLater && IsCarrying<T>(status, definitions))
                    latestEnd = status.ExpiresAtTick;
            }

            return latestEnd;
        }

        /// <remarks>Открыт — значит <c>[AppliedAtTick, ExpiresAtTick)</c>: наложенный позже тика его ещё не покрывает.</remarks>
        public static int IndexOfOpenAt<T>(CombatStatusBuffer statuses, CombatCatalogData definitions, uint tick) where T : LastingEffectData
        {
            if (definitions == null)
                return NOT_FOUND;

            for (int index = 0; index < statuses.Count; index++)
            {
                CombatStatusEntry status = statuses.EntryAt(index);
                bool isOpen = status.AppliedAtTick <= tick && tick < status.ExpiresAtTick;

                if (isOpen && IsCarrying<T>(status, definitions))
                    return index;
            }

            return NOT_FOUND;
        }

        public static bool IsCarrying<T>(CombatStatusEntry status, CombatCatalogData definitions) where T : LastingEffectData
        {
            StatusDefinition definition = definitions.StatusById(status.StatusId);

            return definition != null && definition.Carries<T>();
        }

        public static bool CanCarryStatuses(GameEntity entity)
        {
            return entity != null && entity.isEnabled && entity.hasCombatStatuses;
        }
    }
}
