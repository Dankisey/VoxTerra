using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Shared.Combat.Actions;

namespace _Project.Code.Client.Presentation.Creatures
{
    public static class CreatureBiteMotion
    {
        public static bool IsShownIn(CombatActionPhase phase)
        {
            return phase == CombatActionPhase.Windup
                || phase == CombatActionPhase.Active
                || phase == CombatActionPhase.Recovery
                || phase == CombatActionPhase.Finish;
        }

        public static CreatureActionPose Evaluate(CreatureBiteAnimation bite, CombatActionPhase phase, float progress)
        {
            if (bite == null || IsShownIn(phase) == false)
                return CreatureActionPose.Stance;

            CreatureActionPose from = StartOf(bite, phase);
            bool isFinish = phase == CombatActionPhase.Finish;

            if (isFinish)
                return Moved(from, CreatureActionPose.Stance, bite.FinishEase, bite.FinishHoldShare, progress);

            CreatureBitePhase motion = PhaseOf(bite, phase);

            return Moved(from, motion.To, motion.Ease, motion.HoldShare, progress);
        }

        private static CreatureActionPose Moved(CreatureActionPose from, CreatureActionPose to, float ease, float holdShare, float progress)
        {
            float share = MotionCurve.Eased(MotionCurve.MovingShare(progress, holdShare), ease);

            return CreatureActionPose.Lerp(from, to, share);
        }

        private static CreatureBitePhase PhaseOf(CreatureBiteAnimation bite, CombatActionPhase phase)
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

        private static CreatureActionPose StartOf(CreatureBiteAnimation bite, CombatActionPhase phase)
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
                    return CreatureActionPose.Stance;
            }
        }
    }
}
