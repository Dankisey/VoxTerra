using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Mobs
{
    public sealed class MobAttackPoser
    {
        private const int NO_TICKS = 0;

        private readonly CombatCatalog _combat;
        private readonly ActionPresentationCatalog _presentation;
        private readonly ISimulationClock _clock;
        private readonly MobAttackPoseSettings _settings;
        private readonly ActionPoseTiming _actionPoseTiming;
        private readonly CreatureActionPoseBlender _creatureActionPoseBlender;
        private readonly CreatureBiteMotion _creatureBiteMotion;

        public MobAttackPoser(
            CombatCatalog combat,
            ActionPresentationCatalog presentation,
            ISimulationClock clock,
            MobAttackPoseSettings settings,
            ActionPoseTiming actionPoseTimingDependency,
            CreatureActionPoseBlender creatureActionPoseBlenderDependency,
            CreatureBiteMotion creatureBiteMotionDependency
        )
        {
            _actionPoseTiming = actionPoseTimingDependency;
            _creatureActionPoseBlender = creatureActionPoseBlenderDependency;
            _creatureBiteMotion = creatureBiteMotionDependency;
            _combat = combat;
            _presentation = presentation;
            _clock = clock;
            _settings = settings;
        }

        public void Advance(
            CreatureBody body,
            ushort actionDefinitionId,
            CombatActionPhase phase,
            uint phaseStartedAtTick,
            float deltaTime
        )
        {
            CreatureActionPose wanted = WantedPoseOf(actionDefinitionId, phase, phaseStartedAtTick, _clock.Tick, _clock.Alpha);

            body.ActionPose = _creatureActionPoseBlender.Smoothed(body.ActionPose, wanted, deltaTime, _settings.TimeConstant);
            body.Root.transform.localPosition = Vector3.forward * body.ActionPose.BodyForward;
        }

        public CreatureActionPose WantedPoseOf(
            ushort actionDefinitionId,
            CombatActionPhase phase,
            uint phaseStartedAtTick,
            uint tick,
            float alpha
        )
        {
            bool isShown = _combat != null && _presentation != null && _creatureBiteMotion.IsShownIn(phase);

            if (isShown == false)
                return default(CreatureActionPose);

            CombatActionDefinition action = _combat.Definitions.ActionById(actionDefinitionId);
            bool hasPose = _presentation.TryGetPose(action, out CreatureBiteAnimation bite) && bite.HasMotion;
            int phaseTicks = _actionPoseTiming.PhaseTicksOf(action, phase);

            if (hasPose == false || phaseTicks <= NO_TICKS)
                return default(CreatureActionPose);

            float progress = math.saturate(ElapsedSince(phaseStartedAtTick, tick, alpha) / phaseTicks);

            return _creatureBiteMotion.Evaluate(bite, phase, progress);
        }

        private float ElapsedSince(uint startTick, uint tick, float alpha)
        {
            return tick < startTick ? 0f : tick - startTick + math.saturate(alpha);
        }
    }
}
