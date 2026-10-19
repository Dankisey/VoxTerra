using _Project.Code.Editor.Poses.Editing;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Shared.Combat.Actions;

namespace _Project.Code.Editor.Poses.Plays
{
    /// <summary>Гуманоида-моба оглушает на земле: он садится, сидит и встаёт.</summary>
    public sealed class MobSeatPlay : MobTrackPlay
    {
        private const int STAGGER_TICKS = 60;

        public MobSeatPlay(string label, MobStandBody body) : base(label, body)
        {
            AddPhase(CombatActionPhase.Stagger, STAGGER_TICKS);
        }

        public override int TrackPhaseOf(CombatActionPhase phase)
        {
            return 0;
        }

        protected override void WritePhase(in PosePhaseMark phase, uint startTick, ref MobStandFrame frame)
        {
            frame.IsStaggered = true;
            frame.Action = new CombatActionState { PhaseIndex = (byte)CombatActionPhase.Stagger };
        }
    }
}
