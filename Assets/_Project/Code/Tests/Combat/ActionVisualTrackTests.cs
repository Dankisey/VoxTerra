using System.Collections.Generic;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.Net.Bridges;
using NUnit.Framework;
using UnityEngine;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.InputRules;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class ActionVisualTrackTests
    {
        private const ushort ACTION_ID = 301;
        private const int WINDUP_TICKS = 4;
        private const int ACTIVE_TICKS = 8;
        private const int RECOVERY_TICKS = 6;
        private const int DELAY_TICKS = 5;
        private const uint ACTION_STARTED_AT_TICK = 100u;
        private const uint INSTANCE_ID = 7u;
        private const byte FIRST_STRIKE = 0;

        private const uint EXPECTED_FIRING_TICK = ACTION_STARTED_AT_TICK + WINDUP_TICKS + DELAY_TICKS;
        private readonly ActionTriggerClock _actionTriggerClock;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public ActionVisualTrackTests()
        {
            _actionTriggerClock = _testComposition.Get<ActionTriggerClock>();
        }

        [Test]
        public void PhaseDelayVisual_FiresOnSameTickAsCombatInstruction_ForOwner()
        {
            CombatActionDefinition definition = Definition();
            PhaseDelayActionTriggerData trigger = ActiveFivePlusTrigger();
            ActionVisualTimeline timeline = new ActionVisualTimeline(
                actionInputRulesDependency: _testComposition.Get<ActionInputRules>(),
                actionTriggerClockDependency: _actionTriggerClock,
                actionVisualPhaseReaderDependency: _testComposition.Get<ActionVisualPhaseReader>(),
                combatActionTimelineDependency: _testComposition.Get<CombatActionTimeline>()
            );
            List<uint> visualTicks = new List<uint>();
            List<uint> combatTicks = new List<uint>();

            for (uint tick = ACTION_STARTED_AT_TICK; tick < ActionEndTick(definition); tick++)
            {
                timeline.Observe(definition, OwnerActionAt(definition, tick), tick);

                if (timeline.FiresAt(trigger, tick))
                    visualTicks.Add(tick);

                if (_actionTriggerClock.FiresAt(trigger, definition, ACTION_STARTED_AT_TICK, tick))
                    combatTicks.Add(tick);
            }

            Assert.That(combatTicks, Is.EqualTo(new[] { EXPECTED_FIRING_TICK }));
            Assert.That(visualTicks, Is.EqualTo(combatTicks));
        }

        [Test]
        public void PhaseDelayVisual_FiresOnSameTickAsCombatInstruction_ForViewer()
        {
            CombatActionDefinition definition = Definition();
            PhaseDelayActionTriggerData trigger = ActiveFivePlusTrigger();
            ActionVisualTimeline timeline = new ActionVisualTimeline(
                actionInputRulesDependency: _testComposition.Get<ActionInputRules>(),
                actionTriggerClockDependency: _actionTriggerClock,
                actionVisualPhaseReaderDependency: _testComposition.Get<ActionVisualPhaseReader>(),
                combatActionTimelineDependency: _testComposition.Get<CombatActionTimeline>()
            );
            List<uint> visualTicks = new List<uint>();

            for (uint tick = ACTION_STARTED_AT_TICK; tick < ActionEndTick(definition); tick++)
            {
                timeline.Observe(definition, ViewerActionAt(definition, tick), tick);

                if (timeline.FiresAt(trigger, tick))
                    visualTicks.Add(tick);
            }

            Assert.That(visualTicks, Is.EqualTo(new[] { EXPECTED_FIRING_TICK }));
        }

        [Test]
        public void SkippedPhase_IsRebuiltFromDefinition()
        {
            CombatActionDefinition definition = Definition();
            ActionVisualTimeline timeline = new ActionVisualTimeline(
                actionInputRulesDependency: _testComposition.Get<ActionInputRules>(),
                actionTriggerClockDependency: _actionTriggerClock,
                actionVisualPhaseReaderDependency: _testComposition.Get<ActionVisualPhaseReader>(),
                combatActionTimelineDependency: _testComposition.Get<CombatActionTimeline>()
            );
            uint recoveryStartTick = PhaseStartOf(definition, ActionTriggerPhase.Recovery);

            timeline.Observe(definition, ViewerActionAt(definition, ACTION_STARTED_AT_TICK), ACTION_STARTED_AT_TICK);
            timeline.Observe(definition, ViewerActionAt(definition, recoveryStartTick), recoveryStartTick);

            Assert.That(timeline.FiresAt(ActiveFivePlusTrigger(), EXPECTED_FIRING_TICK), Is.True);
        }

        [Test]
        public void Track_ShowsVisualOncePerTick()
        {
            CombatActionDefinition definition = Definition();
            ActionPresentation presentation = PresentationWithVisual(definition, out ActionVisualData _);
            ActionVisualTrack track = _testComposition.Get<ActionVisualTrack>();
            List<ActionVisualData> due = new List<ActionVisualData>();
            int shownCount = 0;

            for (uint tick = ACTION_STARTED_AT_TICK; tick < ActionEndTick(definition); tick++)
            {
                shownCount += DueCount(track, presentation, definition, tick, due);
                shownCount += DueCount(track, presentation, definition, tick, due);
            }

            Assert.That(shownCount, Is.EqualTo(1));
        }

        [Test]
        public void Track_CatchesUpSkippedTick()
        {
            CombatActionDefinition definition = Definition();
            ActionPresentation presentation = PresentationWithVisual(definition, out ActionVisualData visual);
            ActionVisualTrack track = _testComposition.Get<ActionVisualTrack>();
            List<ActionVisualData> due = new List<ActionVisualData>();

            DueCount(track, presentation, definition, EXPECTED_FIRING_TICK - 1u, due);
            track.CollectDue(presentation, definition, OwnerActionAt(definition, EXPECTED_FIRING_TICK + 1u), EXPECTED_FIRING_TICK + 1u, due);

            Assert.That(due, Is.EqualTo(new[] { visual }));
        }

        private int DueCount(
            ActionVisualTrack track,
            ActionPresentation presentation,
            CombatActionDefinition definition,
            uint tick,
            List<ActionVisualData> due
        )
        {
            track.CollectDue(presentation, definition, OwnerActionAt(definition, tick), tick, due);

            return due.Count;
        }

        private ActionPresentation PresentationWithVisual(CombatActionDefinition definition, out ActionVisualData visual)
        {
            visual = new VoxelBurstActionVisualData();
            ActionVisualInstructionData instruction = new ActionVisualInstructionData(ActiveFivePlusTrigger(), visual);
            StrikeAnimation pose = ScriptableObject.CreateInstance<StrikeAnimation>();

            return new ActionPresentation(definition, pose).WithVisuals(instruction);
        }

        private CombatActionDefinition Definition()
        {
            return _testComposition.Get<CombatActionDefinition.CombatActionDefinitionCreator>().Create(ACTION_ID)
                .WithWindupTicks(WINDUP_TICKS)
                .WithActiveTicks(ACTIVE_TICKS)
                .WithRecoveryTicks(RECOVERY_TICKS);
        }

        private PhaseDelayActionTriggerData ActiveFivePlusTrigger()
        {
            return new PhaseDelayActionTriggerData(ActionTriggerPhase.Active, DELAY_TICKS);
        }

        private VisibleCombatAction OwnerActionAt(CombatActionDefinition definition, uint tick)
        {
            ActionTriggerPhase phase = PhaseAt(definition, tick);
            uint phaseStartTick = PhaseStartOf(definition, phase);
            uint phaseEndTick = phaseStartTick + (uint)_testComposition.Get<CombatActionTimeline>().LengthOf(definition, phase);

            return new VisibleCombatAction(
                (ushort)CombatActionId.Katana,
                FIRST_STRIKE,
                INSTANCE_ID,
                ACTION_STARTED_AT_TICK,
                true,
                (byte)phase,
                phaseStartTick,
                phaseEndTick
            );
        }

        private VisibleCombatAction ViewerActionAt(CombatActionDefinition definition, uint tick)
        {
            return new VisibleCombatAction(
                (ushort)CombatActionId.Katana,
                FIRST_STRIKE,
                INSTANCE_ID,
                0u,
                false,
                (byte)PhaseAt(definition, tick)
            );
        }

        private ActionTriggerPhase PhaseAt(CombatActionDefinition definition, uint tick)
        {
            if (tick >= PhaseStartOf(definition, ActionTriggerPhase.Recovery))
                return ActionTriggerPhase.Recovery;

            if (tick >= PhaseStartOf(definition, ActionTriggerPhase.Active))
                return ActionTriggerPhase.Active;

            return ActionTriggerPhase.Windup;
        }

        private uint PhaseStartOf(CombatActionDefinition definition, ActionTriggerPhase phase)
        {
            return _testComposition.Get<CombatActionTimeline>().PhaseStartTickOf(definition, ACTION_STARTED_AT_TICK, phase);
        }

        private uint ActionEndTick(CombatActionDefinition definition)
        {
            return PhaseStartOf(definition, ActionTriggerPhase.Recovery) + (uint)RECOVERY_TICKS;
        }
    }
}
