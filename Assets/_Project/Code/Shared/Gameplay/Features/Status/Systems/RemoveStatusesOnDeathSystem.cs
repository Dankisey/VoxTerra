using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Status;

namespace _Project.Code.Shared.Gameplay.Features.Status.Systems
{
    public sealed class RemoveStatusesOnDeathSystem : IteratingSystem
    {
        private readonly CombatCatalog _catalog;
        private readonly CombatStatusWriter _combatStatusWriter;

        public RemoveStatusesOnDeathSystem(Contexts contexts, CombatCatalog catalog, CombatStatusWriter combatStatusWriterDependency)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.CombatStatuses, GameMatcher.Dead))
        {
            _combatStatusWriter = combatStatusWriterDependency;
            _catalog = catalog;
        }

        protected override void Execute(GameEntity entity)
        {
            CombatStatusBuffer statuses = entity.combatStatuses.Value;

            if (statuses.Count == 0)
                return;

            bool hasRemovedAny = false;

            for (int index = statuses.Count - 1; index >= 0; index--)
            {
                ushort statusId = statuses.EntryAt(index).StatusId;
                StatusDefinition definition = _catalog.Definitions.StatusById(statusId);
                bool isRemovedOnDeath = definition != null && definition.RemoveOnDeath;

                if (isRemovedOnDeath == false)
                    continue;

                statuses.RemoveAt(index);
                hasRemovedAny = true;
            }

            if (hasRemovedAny)
                _combatStatusWriter.Write(entity, statuses);
        }
    }
}
