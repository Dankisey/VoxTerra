using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.Stats.Systems
{
    public sealed class RemoveStatModifiersOnDeathSystem : IteratingSystem
    {
        public RemoveStatModifiersOnDeathSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.CombatStatModifiers, GameMatcher.Dead))
        {
        }

        protected override void Execute(GameEntity entity)
        {
            CombatStatModifierBuffer modifiers = entity.combatStatModifiers.Value;

            if (modifiers.Count == 0)
                return;

            bool hasRemovedAny = modifiers.RemoveOnDeath();

            if (hasRemovedAny == false)
                return;

            entity.ReplaceCombatStatModifiers(modifiers);
            entity.isCombatStatsDirty = true;
        }
    }
}
