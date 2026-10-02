using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Shared.Combat;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Creatures
{
    /// <summary>Считает позу укуса по фазе и доле внутри неё. Чистая функция без Unity-объектов.</summary>
    /// <remarks>
    /// Поза — функция от тика, а не накопление по кадрам: зритель, увидевший фазу позже, видит тот же
    /// укус позже, а не другой. Фазы, которых у укуса нет, — прерывание, смерть, — дают стойку.
    /// </remarks>
    public static class CreatureBiteMotion
    {
        private const float NO_HOLD = 0f;
        private const float WHOLE_PHASE = 1f;

        /// <summary>Есть ли у фазы поза укуса. Остальные фазы действия рисуются стойкой.</summary>
        public static bool IsShownIn(CombatActionPhase phase)
        {
            return phase == CombatActionPhase.Windup
                || phase == CombatActionPhase.Active
                || phase == CombatActionPhase.Recovery
                || phase == CombatActionPhase.Finish;
        }

        /// <summary>Поза на доле <paramref name="progress"/> указанной фазы, от нуля до единицы.</summary>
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
            float share = MotionCurve.Eased(MovingShareOf(holdShare, progress), ease);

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

        /// <summary>Фаза начинается там, где кончилась предыдущая; замах — со стойки.</summary>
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

        private static float MovingShareOf(float holdShare, float progress)
        {
            if (holdShare <= NO_HOLD)
                return math.saturate(progress);

            return math.saturate((progress - holdShare) / (WHOLE_PHASE - holdShare));
        }
    }
}
