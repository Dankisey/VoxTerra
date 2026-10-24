using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Combat.Triggers;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction
{
    public static class ActionEventRules
    {
        private const uint FIRST_EVENT_BIT = 1u;

        public static bool HasLanded(ActionEventMemory memory, bool isGrounded)
        {
            return memory.HasLeftGround && isGrounded;
        }

        public static bool HasHitTarget(in AbilityTargetBuffer takenTargets, uint performerNetworkId)
        {
            for (int index = 0; index < takenTargets.Count; index++)
            {
                bool isSomeoneElse = takenTargets.NetworkIdAt(index) != performerNetworkId;

                if (isSomeoneElse)
                    return true;
            }

            return false;
        }

        public static bool IsDue(ActionEvent actionEvent, ActionEventMemory memory)
        {
            bool hasHappened = HasHappened(actionEvent, memory);
            bool isAnswered = (memory.AnsweredEvents & BitOf(actionEvent)) != 0u;

            return hasHappened && isAnswered == false;
        }

        public static bool HasHappened(ActionEvent actionEvent, ActionEventMemory memory)
        {
            return (memory.HappenedEvents & BitOf(actionEvent)) != 0u;
        }

        public static ActionEventMemory WithHappened(ActionEventMemory memory, ActionEvent actionEvent)
        {
            memory.HappenedEvents |= BitOf(actionEvent);

            return memory;
        }

        public static ActionEventMemory WithAnswered(ActionEventMemory memory, ActionEvent actionEvent)
        {
            memory.AnsweredEvents |= BitOf(actionEvent);

            return memory;
        }

        private static uint BitOf(ActionEvent actionEvent)
        {
            return FIRST_EVENT_BIT << (int)actionEvent;
        }
    }
}
