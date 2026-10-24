using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Shared.Combat.Actions;

namespace _Project.Code.Client.Presentation.Creatures
{
    public sealed class CreatureBiteMotion
    {
        private readonly CreatureActionPoseBlender _creatureActionPoseBlender;
        private readonly MotionCurve _motionCurve;

        public CreatureBiteMotion(CreatureActionPoseBlender creatureActionPoseBlenderDependency, MotionCurve motionCurveDependency)
        {
            _creatureActionPoseBlender = creatureActionPoseBlenderDependency;
            _motionCurve = motionCurveDependency;
        }

        public bool IsShownIn(CombatActionPhase phase)
        {
            return phase == CombatActionPhase.Windup
                || phase == CombatActionPhase.Active
                || phase == CombatActionPhase.Recovery
                || phase == CombatActionPhase.Finish;
        }

        public CreatureActionPose Evaluate(CreatureBiteAnimation bite, CombatActionPhase phase, float progress)
        {
            if (bite == null || IsShownIn(phase) == false)
                return default(CreatureActionPose);

            CreatureActionPose from = StartOf(bite, phase);
            bool isFinish = phase == CombatActionPhase.Finish;

            if (isFinish)
                return Moved(from, default(CreatureActionPose), bite.FinishEase, bite.FinishHoldShare, progress);

            CreatureBitePhase motion = PhaseOf(bite, phase);

            return Moved(from, motion.To, motion.Ease, motion.HoldShare, progress);
        }

        private CreatureActionPose Moved(CreatureActionPose from, CreatureActionPose to, float ease, float holdShare, float progress)
        {
            float share = _motionCurve.Eased(_motionCurve.MovingShare(progress, holdShare), ease);

            return _creatureActionPoseBlender.Lerp(from, to, share);
        }

        private CreatureBitePhase PhaseOf(CreatureBiteAnimation bite, CombatActionPhase phase)
        {
            switch (phase)
            {
                case CombatActionPhase.Active:
                    return bite.Active;

                case CombatActionPhase.Recovery:
                    return bite.Recovery;

                default:
                    return bite.Windup;
            }
        }

        private CreatureActionPose StartOf(CreatureBiteAnimation bite, CombatActionPhase phase)
        {
            switch (phase)
            {
                case CombatActionPhase.Active:
                    return bite.Windup.To;

                case CombatActionPhase.Recovery:
                    return bite.Active.To;

                case CombatActionPhase.Finish:
                    return bite.Recovery.To;

                default:
                    return default(CreatureActionPose);
            }
        }
    }
}
