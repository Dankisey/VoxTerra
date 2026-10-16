using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Combat.Triggers;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction
{
    /// <remarks>
    /// Память привязана к номеру запуска, а не снимается в конце действия: запуск, которому она
    /// не принадлежит, видит её пустой. Пишется только изменение — компонент не меняется каждый тик.
    /// </remarks>
    public static class ActionEventRecorder
    {
        public static ActionEventMemory MemoryOf(GameEntity performer)
        {
            uint actionInstanceId = performer.combatActionState.Value.ActionInstanceId;
            bool isRememberedForThisAction = performer.hasActionEventMemory
                && performer.actionEventMemory.Value.ActionInstanceId == actionInstanceId;

            if (isRememberedForThisAction)
                return performer.actionEventMemory.Value;

            return new ActionEventMemory { ActionInstanceId = actionInstanceId };
        }

        public static void RememberGroundContact(GameEntity performer)
        {
            ActionEventMemory memory = MemoryOf(performer);
            bool isGrounded = performer.isGrounded;
            bool hasJustLeftGround = isGrounded == false && memory.HasLeftGround == false;
            bool hasJustLanded = ActionEventRules.HasLanded(memory, isGrounded)
                && ActionEventRules.HasHappened(ActionEvent.Landed, memory) == false;

            if (hasJustLeftGround)
                memory.HasLeftGround = true;

            if (hasJustLanded)
                memory = ActionEventRules.WithHappened(memory, ActionEvent.Landed);

            if (hasJustLeftGround || hasJustLanded)
                performer.ReplaceActionEventMemory(memory);
        }

        public static void RememberHitTargetIfAny(GameEntity performer, in AbilityTargetBuffer takenTargets)
        {
            uint performerNetworkId = performer.networkId.Value;
            ActionEventMemory memory = MemoryOf(performer);
            bool hasJustHitTarget = ActionEventRules.HasHitTarget(takenTargets, performerNetworkId)
                && ActionEventRules.HasHappened(ActionEvent.HitTarget, memory) == false;

            if (hasJustHitTarget)
                performer.ReplaceActionEventMemory(ActionEventRules.WithHappened(memory, ActionEvent.HitTarget));
        }

        public static void MarkAnswered(GameEntity performer, ActionEvent actionEvent)
        {
            ActionEventMemory memory = MemoryOf(performer);

            performer.ReplaceActionEventMemory(ActionEventRules.WithAnswered(memory, actionEvent));
        }
    }
}
