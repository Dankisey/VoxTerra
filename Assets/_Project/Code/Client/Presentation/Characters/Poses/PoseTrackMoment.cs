namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public readonly struct PoseTrackMoment
    {
        public PoseTrackMoment(PoseTrack track, int phaseIndex, float phaseShare)
        {
            Track = track;
            PhaseIndex = phaseIndex;
            PhaseShare = phaseShare;
        }

        public PoseTrack Track { get; }

        public int PhaseIndex { get; }

        public float PhaseShare { get; }
    }
}
