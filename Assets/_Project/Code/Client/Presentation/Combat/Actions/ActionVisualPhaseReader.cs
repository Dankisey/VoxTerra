using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.InputRules;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.Net.Bridges;

namespace _Project.Code.Client.Presentation.Combat.Actions
{
    public sealed class ActionVisualPhaseReader
    {
        public bool TryGetTriggerPhaseOf(CombatActionPhase visiblePhase, out ActionTriggerPhase phase)
        {
            switch (visiblePhase)
            {
                case CombatActionPhase.Windup:
                case CombatActionPhase.Draw:
                case CombatActionPhase.Hold:
                    phase = ActionTriggerPhase.Windup;
                    return true;
                case CombatActionPhase.Active:
                case CombatActionPhase.Release:
                    phase = ActionTriggerPhase.Active;
                    return true;
                case CombatActionPhase.Recovery:
                    phase = ActionTriggerPhase.Recovery;
                    return true;
                case CombatActionPhase.Finish:
                    phase = ActionTriggerPhase.Finish;
                    return true;
                default:
                    phase = ActionTriggerPhase.Windup;
                    return false;
            }
        }
    }
}
