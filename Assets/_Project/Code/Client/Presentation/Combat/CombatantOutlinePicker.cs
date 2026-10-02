using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Stats;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Выбирает, какую обводку показать на бойце, по его компонентам.</summary>
    /// <remarks>
    /// Порядок — по важности для смотрящего: неуязвим, затем парирует, затем помечен. Показать два
    /// состояния сразу можно было бы только миганием. Кто перед зрителем, игрок или существо, правило
    /// не различает: вопросы задаются тем же функциям, что режут урон на сервере, а статусы зеркала
    /// у клиента привозит репликатор.
    /// </remarks>
    public static class CombatantOutlinePicker
    {
        public static CombatantOutline Pick(GameEntity combatant, CombatCatalogData definitions, uint tick)
        {
            if (CombatInvulnerability.IsInvulnerable(combatant, definitions, tick))
                return CombatantOutline.Invulnerable;

            bool isParrying = ParryWindowRules.OpenWindowAt(combatant, definitions, tick) != ParryWindowRules.NO_WINDOW;

            if (isParrying)
                return CombatantOutline.Parrying;

            if (CombatMark.IsMarked(combatant, definitions, tick))
                return CombatantOutline.Marked;

            return CombatantOutline.None;
        }
    }
}
