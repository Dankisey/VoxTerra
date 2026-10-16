using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.Status.Systems
{
    /// <remarks>Спадает ли статус со смертью, решает его definition, а не система.</remarks>
    public sealed class RemoveStatusesOnDeathSystem : IteratingSystem
    {
        private readonly CombatCatalog _catalog;

        public RemoveStatusesOnDeathSystem(Contexts contexts, CombatCatalog catalog)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.CombatStatuses, GameMatcher.Dead))
        {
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
                CombatStatusWriter.Write(entity, statuses);
        }
    }
}
