using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.Stats.Systems
{
    /// <summary>Снимает с погибшей сущности модификаторы, которые не переживают смерть.</summary>
    public sealed class RemoveStatModifiersOnDeathSystem : IteratingSystem
    {
        public RemoveStatModifiersOnDeathSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.CombatStatModifiers, GameMatcher.Dead))
        {
        }

        protected override void Execute(GameEntity entity)
        {
            CombatStatModifierBuffer modifiers = entity.combatStatModifiers.Value;

            if (modifiers.Count == 0 || modifiers.RemoveOnDeath() == false)
                return;

            entity.ReplaceCombatStatModifiers(modifiers);
            entity.isCombatStatsDirty = true;
        }
    }
}
