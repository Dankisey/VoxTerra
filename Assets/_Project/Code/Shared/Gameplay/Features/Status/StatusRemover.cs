using System;
using _Project.Code.Shared.Combat;

namespace _Project.Code.Shared.Gameplay.Features.Status
{
    /// <summary>Снимает статусы по событию: урон снимает невидимость, пойманный удар — окно парирования.</summary>
    /// <remarks>
    /// Снимается статус целиком, а не его эффект: длящийся эффект своей жизни не имеет, и статус
    /// с двумя эффектами после снятия одного разошёлся бы с собственным определением.
    /// </remarks>
    public static class StatusRemover
    {
        /// <summary>Снимает все статусы, в которых лежит эффект этого вида и который условие признаёт снимаемым.</summary>
        public static bool RemoveCarrying<T>(
            GameEntity carrier,
            CombatCatalogData definitions,
            Func<T, bool> isRemoved
        ) where T : LastingEffectData
        {
            if (LastingEffectFinder.CanCarryStatuses(carrier) == false || definitions == null)
                return false;

            CombatStatusBuffer statuses = carrier.combatStatuses.Value;
            bool hasRemovedAny = false;

            for (int index = statuses.Count - 1; index >= 0; index--)
            {
                StatusDefinition definition = definitions.StatusById(statuses.EntryAt(index).StatusId);
                bool isRemovable = definition != null && definition.TryGetLastingEffect(out T effect) && isRemoved(effect);

                if (isRemovable == false)
                    continue;

                statuses.RemoveAt(index);
                hasRemovedAny = true;
            }

            if (hasRemovedAny)
                CombatStatusWriter.Write(carrier, statuses);

            return hasRemovedAny;
        }

        public static bool RemoveCarrying<T>(GameEntity carrier, CombatCatalogData definitions) where T : LastingEffectData
        {
            return RemoveCarrying<T>(carrier, definitions, _ => true);
        }

        public static void RemoveAt(GameEntity carrier, int index)
        {
            if (LastingEffectFinder.CanCarryStatuses(carrier) == false)
                return;

            CombatStatusBuffer statuses = carrier.combatStatuses.Value;
            bool isStored = index >= 0 && index < statuses.Count;

            if (isStored == false)
                return;

            statuses.RemoveAt(index);
            CombatStatusWriter.Write(carrier, statuses);
        }
    }
}
