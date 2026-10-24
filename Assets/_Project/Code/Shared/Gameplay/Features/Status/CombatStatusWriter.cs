using _Project.Code.Shared.Combat.Effects;

namespace _Project.Code.Shared.Gameplay.Features.Status
{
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
