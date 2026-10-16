using _Project.Code.Client.Presentation.Characters.Poses;

namespace _Project.Code.Editor.Poses.Preview
{
    /// <summary>Часы реального владельца позы на записанном кадре: редактор не вычисляет путь или долю перехода заново.</summary>
    public readonly struct PoseTrackPreviewTime
    {
        public PoseTrackPreviewTime(PoseTrackPhase phase, float phaseShare, PoseCycleTime clocks)
        {
            Phase = phase;
            PhaseShare = phaseShare;
            Clocks = clocks;
        }

        public PoseTrackPhase Phase { get; }
        public float PhaseShare { get; }
        public PoseCycleTime Clocks { get; }
    }
}
