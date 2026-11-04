namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    public readonly struct StrideShape
    {
        public StrideShape(float swingShare, float longestSwingSeconds, float relativeStepLength)
        {
            SwingShare = swingShare;
            LongestSwingSeconds = longestSwingSeconds;
            RelativeStepLength = relativeStepLength;
        }

        public float SwingShare { get; }
        public float LongestSwingSeconds { get; }
        public float RelativeStepLength { get; }
    }
}
