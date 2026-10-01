using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Net;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Визуальная дорожка одного персонажа: какие визуальные инструкции пора показать.</summary>
    /// <remarks>
    /// Каждый тик проходится один раз, сколько бы кадров на него ни пришлось. Кадр бывает и реже тика,
    /// поэтому пропущенные тики догоняются, но недалеко: после долгого зависания догонять нечего,
    /// вспышка из прошлого показала бы то, чего на экране уже нет.
    /// </remarks>
    public sealed class ActionVisualTrack
    {
        private const uint MAX_CATCH_UP_TICKS = 4u;

        private readonly ActionVisualTimeline _timeline = new ActionVisualTimeline();

        private uint _lastShownTick;
        private bool _hasShownTick;

        /// <summary>Складывает в <paramref name="due"/> визуалы, чей момент пришёлся на тики с прошлого вызова по этот.</summary>
        public void CollectDue(
            ActionPresentation presentation,
            CombatActionDefinition definition,
            in VisibleCombatAction action,
            uint tick,
            List<ActionVisualData> due
        )
        {
            due.Clear();
            _timeline.Observe(definition, action, tick);

            bool isTickNew = _hasShownTick == false || tick > _lastShownTick;

            if (isTickNew == false)
                return;

            uint firstTick = FirstUnshownTick(tick);

            for (uint shownTick = firstTick; shownTick <= tick; shownTick++)
                CollectDueAt(presentation, shownTick, due);

            Remember(tick);
        }

        /// <summary>Действия на персонаже нет: дорожка забывает прежний запуск, а тик считается пройденным.</summary>
        public void Rest(uint tick)
        {
            _timeline.Forget();
            Remember(tick);
        }

        private uint FirstUnshownTick(uint tick)
        {
            if (_hasShownTick == false)
                return tick;

            uint nextTick = _lastShownTick + 1u;
            uint oldestCaughtUpTick = tick >= MAX_CATCH_UP_TICKS ? tick - MAX_CATCH_UP_TICKS + 1u : 0u;

            return nextTick > oldestCaughtUpTick ? nextTick : oldestCaughtUpTick;
        }

        private void CollectDueAt(ActionPresentation presentation, uint tick, List<ActionVisualData> due)
        {
            foreach (ActionVisualInstructionData instruction in presentation.Visuals)
            {
                bool firesNow = instruction != null
                    && instruction.Visual != null
                    && _timeline.FiresAt(instruction.Trigger, tick);

                if (firesNow)
                    due.Add(instruction.Visual);
            }
        }

        private void Remember(uint tick)
        {
            _lastShownTick = tick;
            _hasShownTick = true;
        }
    }
}
