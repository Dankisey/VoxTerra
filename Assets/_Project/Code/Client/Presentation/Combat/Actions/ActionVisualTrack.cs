using System.Collections.Generic;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Net.Bridges;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.InputRules;
using _Project.Code.Shared.Combat.Triggers;

namespace _Project.Code.Client.Presentation.Combat.Actions
{
    // Bound catch-up so a long stall does not replay stale flashes.
    public sealed class ActionVisualTrack
    {
        private const uint MAX_CATCH_UP_TICKS = 4u;

        private readonly ActionVisualTimeline _timeline;

        private uint _lastShownTick;
        private bool _hasShownTick;

        public ActionVisualTrack(
            ActionInputRules actionInputRules,
            ActionTriggerClock actionTriggerClock,
            ActionVisualPhaseReader actionVisualPhaseReader,
            CombatActionTimeline combatActionTimeline
        )
        {
            _timeline = new ActionVisualTimeline(
                actionInputRulesDependency: actionInputRules,
                actionTriggerClockDependency: actionTriggerClock,
                actionVisualPhaseReaderDependency: actionVisualPhaseReader,
                combatActionTimelineDependency: combatActionTimeline
            );
        }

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
            IReadOnlyList<ActionVisualInstructionData> visuals = presentation.Visuals;

            for (int i = 0; i < visuals.Count; i++)
            {
                ActionVisualInstructionData instruction = visuals[i];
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
