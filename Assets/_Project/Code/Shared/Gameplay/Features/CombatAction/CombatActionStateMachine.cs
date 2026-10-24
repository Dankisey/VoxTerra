using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.InputRules;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.Movement;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction
{
    public sealed class CombatActionStateMachine
    {
        private const ushort NO_DEFINITION = 0;

        private const uint OPEN_ENDED_PHASE = 0u;
        private readonly ActionCharge _actionCharge;
        private readonly ActionInputRules _actionInputRules;
        private readonly CharacterCapabilityRules _characterCapabilityRules;
        private readonly CombatActionPhaseReader _combatActionPhaseReader;
        private readonly CombatActionTimeline _combatActionTimeline;

        public CombatActionStateMachine(
            ActionCharge actionChargeDependency,
            ActionInputRules actionInputRulesDependency,
            CharacterCapabilityRules characterCapabilityRulesDependency,
            CombatActionPhaseReader combatActionPhaseReaderDependency,
            CombatActionTimeline combatActionTimelineDependency
        )
        {
            _actionCharge = actionChargeDependency;
            _actionInputRules = actionInputRulesDependency;
            _characterCapabilityRules = characterCapabilityRulesDependency;
            _combatActionPhaseReader = combatActionPhaseReaderDependency;
            _combatActionTimeline = combatActionTimelineDependency;
        }

        public CombatActionState Idle => default(CombatActionState);

        public bool CanStartAction(CombatActionState action)
        {
            bool hasNoAction = action.ActionId == (ushort)CombatActionId.None;
            CharacterCapabilityState capabilities = _characterCapabilityRules.Resolve(false, action, default(ClimbState), false, false);

            return hasNoAction && capabilities.CanPerformCombatActions;
        }

        public bool IsPhaseOver(CombatActionState action, uint tick)
        {
            return tick + 1u >= action.PhaseEndsAtTick;
        }

        public CombatActionState Started(
            CombatActionState action,
            CombatActionId actionId,
            CombatActionPhase phase,
            uint tick,
            uint phaseEndsAtTick
        )
        {
            return new CombatActionState
            {
                ActionId = (ushort)actionId,
                PhaseIndex = (byte)phase,
                PhaseStartedAtTick = tick,
                PhaseEndsAtTick = phaseEndsAtTick,
                ActionStartedAtTick = tick,
                ActionInstanceId = action.ActionInstanceId + 1u,
                ClaimedTick = tick
            };
        }

        public CombatActionState StartedAction(
            CombatActionState action,
            CombatActionId actionId,
            CombatActionDefinition definition,
            uint tick
        )
        {
            bool isCharged = _actionInputRules.IsCharged(definition);
            CombatActionState started = isCharged
                ? Started(action, actionId, CombatActionPhase.Draw, tick, OPEN_ENDED_PHASE)
                : Started(action, actionId, CombatActionPhase.Windup, tick, tick + (uint)definition.WindupTicks);

            return started.WithDefinitionId(definition.Id);
        }

        public CombatActionState WithPhase(CombatActionState action, CombatActionPhase phase, uint startedAtTick, int durationTicks)
        {
            action.PhaseIndex = (byte)phase;
            action.PhaseStartedAtTick = startedAtTick;
            action.PhaseEndsAtTick = startedAtTick + (uint)durationTicks;

            return action;
        }

        public CombatActionState AdvanceStrike(CombatActionState action, uint tick, int activeTicks, int recoveryTicks)
        {
            if (IsPhaseOver(action, tick) == false)
                return action;

            uint nextTick = tick + 1u;

            return (CombatActionPhase)action.PhaseIndex switch
            {
                CombatActionPhase.Windup => WithPhase(action, CombatActionPhase.Active, nextTick, activeTicks),

                CombatActionPhase.Active => WithPhase(action, CombatActionPhase.Recovery, nextTick, recoveryTicks),

                CombatActionPhase.Release => WithPhase(action, CombatActionPhase.Recovery, nextTick, recoveryTicks),

                _ => Ended(action)
            };
        }

        public CombatActionState AdvanceAction(CombatActionState action, uint tick, CombatActionDefinition definition)
        {
            if (definition == null)
                return Ended(action);

            bool isRecoveryOver = action.PhaseIndex == (byte)CombatActionPhase.Recovery && IsPhaseOver(action, tick);
            bool hasFinish = _combatActionPhaseReader.HasPhase(definition, ActionTriggerPhase.Finish);

            if (isRecoveryOver && hasFinish)
                return WithPhase(action, CombatActionPhase.Finish, tick + 1u, definition.FinishTicks);

            return AdvanceStrike(action, tick, definition.ActiveTicks, definition.RecoveryTicks);
        }

        public CombatActionState AdvanceCharge(CombatActionState action, uint tick, CombatActionDefinition definition, bool isHeld)
        {
            ChargeHoldRuleData charge = _actionInputRules.ChargeOf(definition);

            if (charge == null)
                return Ended(action);

            uint chargeTicks = _actionCharge.TicksAt(charge, action.ActionStartedAtTick, tick);

            if (isHeld)
            {
                if (_actionCharge.IsFull(charge, chargeTicks))
                    action.PhaseIndex = (byte)CombatActionPhase.Hold;

                return action;
            }

            return Released(action, tick, definition, chargeTicks);
        }

        public CombatActionState AdvanceStagger(CombatActionState action, uint tick)
        {
            bool isStaggerOver = _characterCapabilityRules.IsStaggered(action) && IsPhaseOver(action, tick);

            return isStaggerOver ? Ended(action) : action;
        }

        public CombatActionState Ended(CombatActionState action)
        {
            return new CombatActionState
            {
                ActionInstanceId = action.ActionInstanceId
            };
        }

        public CombatActionState EndedEarly(CombatActionState action, uint tick)
        {
            return Interrupted(action, CombatActionPhase.Neutral, tick, tick);
        }

        public CombatActionState Staggered(CombatActionState action, uint tick, int durationTicks)
        {
            uint endsAtTick = tick + (uint)durationTicks;

            if (_characterCapabilityRules.IsStaggered(action))
                endsAtTick = math.max(endsAtTick, action.PhaseEndsAtTick);

            return Interrupted(action, CombatActionPhase.Stagger, tick, endsAtTick);
        }

        public CombatActionState Died(CombatActionState action, uint tick)
        {
            return new CombatActionState
            {
                PhaseIndex = (byte)CombatActionPhase.Dead,
                PhaseStartedAtTick = tick,
                ActionInstanceId = action.ActionInstanceId
            };
        }

        private CombatActionState Released(CombatActionState action, uint tick, CombatActionDefinition definition, uint chargeTicks)
        {
            if (_actionInputRules.IsCancelledOnRelease(definition, chargeTicks))
                return Ended(action);

            if (_actionInputRules.TryGetReleasePhase(definition, out ActionTriggerPhase phase) == false)
                return Ended(action);

            CombatActionPhase releasedPhase = _actionCharge.PhaseEnteredOnRelease(phase);
            action = WithPhase(action, releasedPhase, tick, _combatActionTimeline.LengthOf(definition, phase));
            action.ReleasedAtTick = tick;

            return action;
        }

        private CombatActionState Interrupted(CombatActionState action, CombatActionPhase phase, uint tick, uint endsAtTick)
        {
            action.ActionId = (ushort)CombatActionId.None;
            action.DefinitionId = NO_DEFINITION;
            action.PhaseIndex = (byte)phase;
            action.PhaseStartedAtTick = tick;
            action.PhaseEndsAtTick = endsAtTick;
            action.ComboIndex = 0;

            return action;
        }
    }
}
