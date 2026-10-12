using _Project.Code.Client.Presentation.Characters.Poses;

namespace _Project.Code.Editor.Poses
{
    /// <summary>Выборка циклического предпросмотра: те же фазы, смесь и часы, которые сейчас играет игровой владелец.</summary>
    public readonly struct PoseTrackPreviewCycle
    {
        public PoseTrackPreviewCycle(
            PoseTrackPhase firstPhase,
            PoseTrackPhase secondPhase,
            float blend,
            PoseCycleTime startClocks,
            PoseCycleTime clockSpan
        )
        {
            FirstPhase = firstPhase;
            SecondPhase = secondPhase;
            Blend = blend;
            StartClocks = startClocks;
            ClockSpan = clockSpan;
        }

        public PoseTrackPhase FirstPhase { get; }

        public PoseTrackPhase SecondPhase { get; }

        public float Blend { get; }

        public PoseCycleTime StartClocks { get; }

        public PoseCycleTime ClockSpan { get; }

        public bool IsActive => FirstPhase != null;
    }
}
