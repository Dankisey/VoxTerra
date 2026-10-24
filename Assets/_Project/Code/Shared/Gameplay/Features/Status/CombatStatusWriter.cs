using _Project.Code.Shared.Combat.Effects;

namespace _Project.Code.Shared.Gameplay.Features.Status
{
    public sealed class CombatStatusWriter
    {
        public void Write(GameEntity carrier, CombatStatusBuffer statuses)
        {
            carrier.ReplaceCombatStatuses(statuses);

            if (carrier.hasCombatStatModifiers)
                carrier.isCombatStatsDirty = true;
        }
    }
}
