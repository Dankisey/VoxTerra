using System.Collections.Generic;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Net;
using NUnit.Framework;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    /// <summary>Визуальная дорожка действия срабатывает по тем же триггерам и в те же тики, что боевая.</summary>
    /// <remarks>
    /// Ради этого дорожки и делят триггеры: искра, поставленная на «активная + 5», обязана вспыхнуть
    /// в тот тик, в котором сервер выпускает удар с тем же триггером, — и у владельца, который знает
    /// тик старта, и у зрителя, который видит только смену фаз.
    /// </remarks>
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

        [Test]
        public void PhaseDelayVisual_FiresOnSameTickAsCombatInstruction_ForOwner()
        {
            CombatActionDefinition definition = Definition();
            PhaseDelayActionTriggerData trigger = ActiveFivePlusTrigger();
            ActionVisualTimeline timeline = new ActionVisualTimeline();
            List<uint> visualTicks = new List<uint>();
            List<uint> combatTicks = new List<uint>();

            for (uint tick = ACTION_STARTED_AT_TICK; tick < ActionEndTick(definition); tick++)
            {
                timeline.Observe(definition, OwnerActionAt(definition, tick), tick);

                if (timeline.FiresAt(trigger, tick))
                    visualTicks.Add(tick);

                if (ActionTriggerClock.FiresAt(trigger, definition, ACTION_STARTED_AT_TICK, tick))
                    combatTicks.Add(tick);
            }

            Assert.That(combatTicks, Is.EqualTo(new[] { EXPECTED_FIRING_TICK }));
            Assert.That(visualTicks, Is.EqualTo(combatTicks));
        }

        /// <remarks>Зритель не знает тика старта чужого действия, и момент он выводит из смены фаз.</remarks>
        [Test]
        public void PhaseDelayVisual_FiresOnSameTickAsCombatInstruction_ForViewer()
        {
            CombatActionDefinition definition = Definition();
            PhaseDelayActionTriggerData trigger = ActiveFivePlusTrigger();
            ActionVisualTimeline timeline = new ActionVisualTimeline();
            List<uint> visualTicks = new List<uint>();

            for (uint tick = ACTION_STARTED_AT_TICK; tick < ActionEndTick(definition); tick++)
            {
                timeline.Observe(definition, ViewerActionAt(definition, tick), tick);

                if (timeline.FiresAt(trigger, tick))
                    visualTicks.Add(tick);
            }

            Assert.That(visualTicks, Is.EqualTo(new[] { EXPECTED_FIRING_TICK }));
        }

        /// <remarks>
        /// Кадр бывает реже тика: зритель увидел замах, а следующий взгляд застал уже отход. Начало
        /// пропущенной активной фазы выводится из длин definition, и её визуал не теряется.
        /// </remarks>
        [Test]
        public void SkippedPhase_IsRebuiltFromDefinition()
        {
            CombatActionDefinition definition = Definition();
            ActionVisualTimeline timeline = new ActionVisualTimeline();
            uint recoveryStartTick = PhaseStartOf(definition, ActionTriggerPhase.Recovery);

            timeline.Observe(definition, ViewerActionAt(definition, ACTION_STARTED_AT_TICK), ACTION_STARTED_AT_TICK);
            timeline.Observe(definition, ViewerActionAt(definition, recoveryStartTick), recoveryStartTick);

            Assert.That(timeline.FiresAt(ActiveFivePlusTrigger(), EXPECTED_FIRING_TICK), Is.True);
        }

        /// <remarks>На один тик приходится несколько кадров, а визуал обязан показаться один раз.</remarks>
        [Test]
        public void Track_ShowsVisualOncePerTick()
        {
            CombatActionDefinition definition = Definition();
            ActionPresentation presentation = PresentationWithVisual(definition, out ActionVisualData _);
            ActionVisualTrack track = new ActionVisualTrack();
            List<ActionVisualData> due = new List<ActionVisualData>();
            int shownCount = 0;

            for (uint tick = ACTION_STARTED_AT_TICK; tick < ActionEndTick(definition); tick++)
            {
                shownCount += DueCount(track, presentation, definition, tick, due);
                shownCount += DueCount(track, presentation, definition, tick, due);
            }

            Assert.That(shownCount, Is.EqualTo(1));
        }

        /// <remarks>Кадр пропустил тик срабатывания: дорожка догоняет пропущенные тики, а не теряет визуал.</remarks>
        [Test]
        public void Track_CatchesUpSkippedTick()
        {
            CombatActionDefinition definition = Definition();
            ActionPresentation presentation = PresentationWithVisual(definition, out ActionVisualData visual);
            ActionVisualTrack track = new ActionVisualTrack();
            List<ActionVisualData> due = new List<ActionVisualData>();

            DueCount(track, presentation, definition, EXPECTED_FIRING_TICK - 1u, due);
            track.CollectDue(presentation, definition, OwnerActionAt(definition, EXPECTED_FIRING_TICK + 1u), EXPECTED_FIRING_TICK + 1u, due);

            Assert.That(due, Is.EqualTo(new[] { visual }));
        }

        private static int DueCount(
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

        private static ActionPresentation PresentationWithVisual(CombatActionDefinition definition, out ActionVisualData visual)
        {
            visual = new VoxelBurstActionVisualData();
            ActionVisualInstructionData instruction = new ActionVisualInstructionData(ActiveFivePlusTrigger(), visual);
            StrikeAnimation pose = ScriptableObject.CreateInstance<StrikeAnimation>();

            return ActionPresentation.Create(definition, pose).WithVisuals(instruction);
        }

        private static CombatActionDefinition Definition()
        {
            return CombatActionDefinition.Create(ACTION_ID)
                .WithWindupTicks(WINDUP_TICKS)
                .WithActiveTicks(ACTIVE_TICKS)
                .WithRecoveryTicks(RECOVERY_TICKS);
        }

        private static PhaseDelayActionTriggerData ActiveFivePlusTrigger()
        {
            return new PhaseDelayActionTriggerData(ActionTriggerPhase.Active, DELAY_TICKS);
        }

        /// <summary>Владелец: тик старта и границы фазы известны из своего состояния.</summary>
        private static VisibleCombatAction OwnerActionAt(CombatActionDefinition definition, uint tick)
        {
            ActionTriggerPhase phase = PhaseAt(definition, tick);
            uint phaseStartTick = PhaseStartOf(definition, phase);
            uint phaseEndTick = phaseStartTick + (uint)CombatActionTimeline.LengthOf(definition, phase);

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

        /// <summary>Зритель: видна только фаза, а тиков старта и границ нет.</summary>
        private static VisibleCombatAction ViewerActionAt(CombatActionDefinition definition, uint tick)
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

        private static ActionTriggerPhase PhaseAt(CombatActionDefinition definition, uint tick)
        {
            if (tick >= PhaseStartOf(definition, ActionTriggerPhase.Recovery))
                return ActionTriggerPhase.Recovery;

            if (tick >= PhaseStartOf(definition, ActionTriggerPhase.Active))
                return ActionTriggerPhase.Active;

            return ActionTriggerPhase.Windup;
        }

        private static uint PhaseStartOf(CombatActionDefinition definition, ActionTriggerPhase phase)
        {
            return CombatActionTimeline.PhaseStartTickOf(definition, ACTION_STARTED_AT_TICK, phase);
        }

        private static uint ActionEndTick(CombatActionDefinition definition)
        {
            return PhaseStartOf(definition, ActionTriggerPhase.Recovery) + (uint)RECOVERY_TICKS;
        }
    }
}
