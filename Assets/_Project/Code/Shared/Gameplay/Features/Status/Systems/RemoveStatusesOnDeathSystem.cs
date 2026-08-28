using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.Status.Systems
{
    /// <summary>Снимает с погибшей сущности статусы, которые не переживают смерть.</summary>
    /// <remarks>
    /// Остальные статусы остаются висеть: смерть в M5 временная, и решение «спадает ли эффект»
    /// принадлежит его definition, а не системе.
    /// </remarks>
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

            bool removed = false;

            for (int index = statuses.Count - 1; index >= 0; index--)
            {
                StatusDefinition definition = _catalog.Definitions.StatusById(statuses.EntryAt(index).StatusId);

                if (definition == null || definition.RemoveOnDeath == false)
                    continue;

                statuses.RemoveAt(index);
                removed = true;
            }

            if (removed)
                entity.ReplaceCombatStatuses(statuses);
        }
    }
}
