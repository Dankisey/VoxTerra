using _Project.Code.Shared.Combat.Actions;

namespace _Project.Code.Editor.Poses.Editing
{
    /// <summary>Фаза действия на шкале предпросмотра: какая и в каких тиках от начала действия.</summary>
    public readonly struct PosePhaseMark
    {
        public PosePhaseMark(CombatActionPhase phase, int startTick, int ticks)
        {
            Phase = phase;
            StartTick = startTick;
            Ticks = ticks;
            TrackPhaseIndex = -1;
            Label = null;
        }

        public PosePhaseMark(string label, int trackPhaseIndex, int startTick, int ticks)
        {
            Phase = CombatActionPhase.Neutral;
            StartTick = startTick;
            Ticks = ticks;
            TrackPhaseIndex = trackPhaseIndex;
            Label = label;
        }

        public CombatActionPhase Phase { get; }

        public int StartTick { get; }

        public int Ticks { get; }

        public int TrackPhaseIndex { get; }

        public string Label { get; }

        public bool HasTrackPhase => Label != null;

        public int EndTick => StartTick + Ticks;
    }
}
