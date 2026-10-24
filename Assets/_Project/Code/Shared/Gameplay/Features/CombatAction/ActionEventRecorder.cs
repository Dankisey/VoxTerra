using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Combat.Triggers;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction
{
    public sealed class ActionEventRecorder
    {
        private readonly ActionEventRules _actionEventRules;

        public ActionEventRecorder(ActionEventRules actionEventRulesDependency)
        {
            _actionEventRules = actionEventRulesDependency;
        }

        public ActionEventMemory MemoryOf(GameEntity performer)
        {
            uint actionInstanceId = performer.combatActionState.Value.ActionInstanceId;
            bool isRememberedForThisAction = performer.hasActionEventMemory
                && performer.actionEventMemory.Value.ActionInstanceId == actionInstanceId;

            if (isRememberedForThisAction)
                return performer.actionEventMemory.Value;

            return new ActionEventMemory { ActionInstanceId = actionInstanceId };
        }

        public void RememberGroundContact(GameEntity performer)
        {
            ActionEventMemory memory = MemoryOf(performer);
            bool isGrounded = performer.isGrounded;
            bool hasJustLeftGround = isGrounded == false && memory.HasLeftGround == false;
            bool hasJustLanded = _actionEventRules.HasLanded(memory, isGrounded)
                && _actionEventRules.HasHappened(ActionEvent.Landed, memory) == false;

            if (hasJustLeftGround)
                memory.HasLeftGround = true;

            if (hasJustLanded)
                memory = _actionEventRules.WithHappened(memory, ActionEvent.Landed);

            if (hasJustLeftGround || hasJustLanded)
                performer.ReplaceActionEventMemory(memory);
        }

        public void RememberHitTargetIfAny(GameEntity performer, in AbilityTargetBuffer takenTargets)
        {
            uint performerNetworkId = performer.networkId.Value;
            ActionEventMemory memory = MemoryOf(performer);
            bool hasJustHitTarget = _actionEventRules.HasHitTarget(takenTargets, performerNetworkId)
                && _actionEventRules.HasHappened(ActionEvent.HitTarget, memory) == false;

            if (hasJustHitTarget)
                performer.ReplaceActionEventMemory(_actionEventRules.WithHappened(memory, ActionEvent.HitTarget));
        }

        public void MarkAnswered(GameEntity performer, ActionEvent actionEvent)
        {
            ActionEventMemory memory = MemoryOf(performer);

            performer.ReplaceActionEventMemory(_actionEventRules.WithAnswered(memory, actionEvent));
        }
    }
}
