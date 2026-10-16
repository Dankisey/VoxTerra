using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Stats;

namespace _Project.Code.Client.Presentation.Combat.Combatants
{
    /// <summary>Выбирает, какую обводку показать на бойце, по его компонентам.</summary>
    /// <remarks>
    /// Порядок — по важности для смотрящего: показать два состояния сразу можно было бы только миганием.
    /// </remarks>
    public static class CombatantOutlinePicker
    {
        public static CombatantOutline Pick(GameEntity combatant, CombatCatalogData definitions, uint tick)
        {
            if (CombatInvulnerability.IsInvulnerable(combatant, definitions, tick))
                return CombatantOutline.Invulnerable;

            bool isParrying = ParryWindowRules.IndexOfOpenWindowAt(combatant, definitions, tick) != ParryWindowRules.NO_WINDOW;

            if (isParrying)
                return CombatantOutline.Parrying;

            if (CombatMark.IsMarked(combatant, definitions, tick))
                return CombatantOutline.Marked;

            return CombatantOutline.None;
        }
    }
}
