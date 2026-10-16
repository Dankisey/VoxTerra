using _Project.Code.Shared.Combat.Effects;

namespace _Project.Code.Shared.Gameplay.Features.Status
{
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
