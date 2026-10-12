namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Место на дорожке: какая фаза и какая её доля пройдена.</summary>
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

        /// <summary>Доля фазы от нуля до единицы.</summary>
        public float PhaseShare { get; }
    }
}
