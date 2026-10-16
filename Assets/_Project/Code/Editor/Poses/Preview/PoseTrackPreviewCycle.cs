using _Project.Code.Client.Presentation.Characters.Poses;

namespace _Project.Code.Editor.Poses.Preview
{
    /// <summary>Выборка циклического предпросмотра: те же фазы, смесь и часы, которые сейчас играет игровой владелец.</summary>
    public readonly struct PoseTrackPreviewCycle
    {
        private readonly PoseTrackPreviewTime[] _timeline;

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
            _timeline = null;
        }

        public PoseTrackPreviewCycle(PoseTrackPreviewTime[] timeline)
        {
            _timeline = timeline;
            FirstPhase = timeline.Length > 0 ? timeline[0].Phase : null;
            SecondPhase = null;
            Blend = 0f;
            StartClocks = default;
            ClockSpan = default;
        }

        public PoseTrackPhase FirstPhase { get; }

        public PoseTrackPhase SecondPhase { get; }

        public float Blend { get; }

        public PoseCycleTime StartClocks { get; }

        public PoseCycleTime ClockSpan { get; }

        public bool IsActive => FirstPhase != null;

        public bool HasTimeline => _timeline != null && _timeline.Length > 0;

        public PoseTrackPreviewTime TimeAt(float share)
        {
            int index = UnityEngine.Mathf.RoundToInt(UnityEngine.Mathf.Clamp01(share) * (_timeline.Length - 1));

            return _timeline[index];
        }
    }
}
