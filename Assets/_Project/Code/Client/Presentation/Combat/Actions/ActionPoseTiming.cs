using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.InputRules;

namespace _Project.Code.Client.Presentation.Combat.Actions
{
    public sealed class ActionPoseTiming
    {
        private const int BOW_HOLD_CYCLE_TICKS = 30;
        private const int NO_TICKS = 0;
        private const int WINDUP_TRACK_PHASE = 0;
        private const int ACTIVE_TRACK_PHASE = 1;
        private const int RECOVERY_TRACK_PHASE = 2;
        private const int FINISH_TRACK_PHASE = 3;
        private const int DRAW_TRACK_PHASE = 0;
        private const int HOLD_TRACK_PHASE = 1;
        private const int RELEASE_TRACK_PHASE = 2;
        private const int BOW_RECOVERY_TRACK_PHASE = 3;
        private readonly ActionInputRules _actionInputRules;

        public ActionPoseTiming(ActionInputRules actionInputRulesDependency)
        {
            _actionInputRules = actionInputRulesDependency;
        }

        public CombatActionPhase FinalPhaseOf(ushort actionId)
        {
            bool isAbility = actionId == (ushort)CombatActionId.Ability;

            return isAbility ? CombatActionPhase.Recovery : CombatActionPhase.Finish;
        }

        public int StrikeTrackPhaseOf(CombatActionPhase phase)
        {
            switch (phase)
            {
                case CombatActionPhase.Windup:
                    return WINDUP_TRACK_PHASE;

                case CombatActionPhase.Active:
                    return ACTIVE_TRACK_PHASE;

                case CombatActionPhase.Recovery:
                    return RECOVERY_TRACK_PHASE;

                default:
                    return FINISH_TRACK_PHASE;
            }
        }

        public int BowTrackPhaseOf(CombatActionPhase phase)
        {
            switch (phase)
            {
                case CombatActionPhase.Draw:
                    return DRAW_TRACK_PHASE;

                case CombatActionPhase.Hold:
                    return HOLD_TRACK_PHASE;

                case CombatActionPhase.Release:
                    return RELEASE_TRACK_PHASE;

                default:
                    return BOW_RECOVERY_TRACK_PHASE;
            }
        }

        public CombatActionPhase CreatureFinalPhaseOf(CombatActionDefinition definition)
        {
            bool hasFinish = definition != null && definition.FinishTicks > NO_TICKS;

            return hasFinish ? CombatActionPhase.Finish : CombatActionPhase.Recovery;
        }

        public int PhaseTicksOf(CombatActionDefinition combatAction, CombatActionPhase phase)
        {
            if (combatAction == null)
                return NO_TICKS;

            switch (phase)
            {
                case CombatActionPhase.Windup:
                    return combatAction.WindupTicks;

                case CombatActionPhase.Active:
                    return combatAction.ActiveTicks;

                case CombatActionPhase.Recovery:
                    return combatAction.RecoveryTicks;

                default:
                    return combatAction.FinishTicks;
            }
        }

        public int BowPhaseTicksOf(BowWeaponDefinition bow, CombatActionPhase phase)
        {
            CombatActionDefinition shot = bow.Shot;

            if (shot == null)
                return NO_TICKS;

            switch (phase)
            {
                case CombatActionPhase.Draw:
                    ChargeHoldRuleData charge = _actionInputRules.ChargeOf(shot);

                    return charge == null ? NO_TICKS : charge.MaxChargeTicks;

                case CombatActionPhase.Hold:
                    return BOW_HOLD_CYCLE_TICKS;

                case CombatActionPhase.Release:
                    return shot.ActiveTicks;

                case CombatActionPhase.Recovery:
                    return shot.RecoveryTicks;

                default:
                    return NO_TICKS;
            }
        }
    }
}
