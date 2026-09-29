using _Project.Code.Shared.Combat;

namespace _Project.Code.Shared.Gameplay.Features.Status
{
    /// <summary>Записывает изменённый набор статусов и помечает статы на пересчёт.</summary>
    /// <remarks>
    /// Модификаторы статов выводятся из статусов, поэтому любое изменение набора обязано поднять
    /// <c>CombatStatsDirty</c>. Забытый флаг выглядит как модификатор, пропавший или застрявший
    /// после снятия статуса, — отсюда одна точка записи на всех.
    /// </remarks>
    public static class CombatStatusWriter
    {
        public static void Write(GameEntity carrier, CombatStatusBuffer statuses)
        {
            carrier.ReplaceCombatStatuses(statuses);

            if (carrier.hasCombatStatModifiers)
                carrier.isCombatStatsDirty = true;
        }
    }
}
