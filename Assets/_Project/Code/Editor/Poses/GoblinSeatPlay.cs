using _Project.Code.Shared.Combat;

namespace _Project.Code.Editor.Poses
{
    /// <summary>Гоблина оглушает на земле: он садится, сидит и встаёт.</summary>
    public sealed class GoblinSeatPlay : GoblinTrackPlay
    {
        private const int STAGGER_TICKS = 60;

        public GoblinSeatPlay(string label) : base(label)
        {
            AddPhase(CombatActionPhase.Stagger, STAGGER_TICKS);
        }

        public override int TrackPhaseOf(CombatActionPhase phase)
        {
            return 0;
        }

        protected override void WritePhase(in PosePhaseMark phase, uint startTick, ref GoblinPoseFrame frame)
        {
            frame.IsStaggered = true;
            frame.Action = new CombatActionState { PhaseIndex = (byte)CombatActionPhase.Stagger };
        }
    }
}
