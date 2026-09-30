using _Project.Code.Shared.Combat;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction
{
    /// <summary>Случилось ли событие действия и пора ли на него отвечать — по одной функции на вопрос.</summary>
    /// <remarks>
    /// Новое событие — это новая проверка «случилось ли» здесь и место, где её спрашивают.
    /// Отвечают на событие один раз за запуск действия: после ответа оно помечается отвеченным.
    /// </remarks>
    public static class ActionEventRules
    {
        private const uint FIRST_EVENT_BIT = 1u;

        /// <summary>Коснулся ли исполнитель земли после того, как был в воздухе во время этого запуска.</summary>
        public static bool HasLanded(ActionEventMemory memory, bool isGrounded)
        {
            return memory.HasLeftGround && isGrounded;
        }

        /// <summary>Взяла ли сработавшая инструкция хоть одну цель, кроме самого исполнителя.</summary>
        /// <remarks>
        /// Себя исполнитель не «задевает»: иначе любое действие с баффом на себя считалось бы попавшим
        /// в тот же тик. Снаряд и зона инструкции целей не берут — их попадание случается потом и не здесь.
        /// </remarks>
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

        /// <summary>Случилось ли событие и ещё не получило ответа — то есть срабатывают ли на него инструкции сейчас.</summary>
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
