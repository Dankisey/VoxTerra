using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Triggers;

namespace _Project.Code.Shared.Combat.Actions
{
    public sealed class CombatActionPhaseReader
    {
        private const int NO_TICKS = 0;
        public bool HasPhase(CombatActionDefinition definition, ActionTriggerPhase phase)
        {
            return AuthoredTicksOf(definition, phase) > NO_TICKS;
        }

        public int AuthoredTicksOf(CombatActionDefinition definition, ActionTriggerPhase phase)
        {
            return phase switch
            {
                ActionTriggerPhase.Windup => definition.WindupTicks,
                ActionTriggerPhase.Active => definition.ActiveTicks,
                ActionTriggerPhase.Recovery => definition.RecoveryTicks,
                _ => definition.FinishTicks
            };
        }
    }
}
