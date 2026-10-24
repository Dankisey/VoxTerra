using System;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.LastingEffects;

namespace _Project.Code.Shared.Gameplay.Features.Status
{
    public sealed class StatusRemover
    {
        private readonly CombatStatusWriter _combatStatusWriter;
        private readonly LastingEffectFinder _lastingEffectFinder;

        public StatusRemover(CombatStatusWriter combatStatusWriterDependency, LastingEffectFinder lastingEffectFinderDependency)
        {
            _combatStatusWriter = combatStatusWriterDependency;
            _lastingEffectFinder = lastingEffectFinderDependency;
        }

        public bool RemoveCarrying<T>(
            GameEntity carrier,
            CombatCatalogData definitions,
            Func<T, bool> isRemoved
        ) where T : LastingEffectData
        {
            if (_lastingEffectFinder.CanCarryStatuses(carrier) == false || definitions == null)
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
                _combatStatusWriter.Write(carrier, statuses);

            return hasRemovedAny;
        }

        public bool RemoveCarrying<T>(GameEntity carrier, CombatCatalogData definitions) where T : LastingEffectData
        {
            return RemoveCarrying<T>(carrier, definitions, _ => true);
        }

        public void RemoveAt(GameEntity carrier, int index)
        {
            if (_lastingEffectFinder.CanCarryStatuses(carrier) == false)
                throw new InvalidOperationException($"Entity {carrier.creationIndex} has no statuses");

            CombatStatusBuffer statuses = carrier.combatStatuses.Value;
            statuses.RemoveAt(index);
            _combatStatusWriter.Write(carrier, statuses);
        }
    }
}
