namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public readonly struct PoseClock
    {
        public PoseClock(uint tick, float alpha, float deltaTime, float unscaledTime)
        {
            Tick = tick;
            Alpha = alpha;
            DeltaTime = deltaTime;
            UnscaledTime = unscaledTime;
        }

        public uint Tick { get; }

        public float Alpha { get; }

        public float DeltaTime { get; }

        public float UnscaledTime { get; }
    }
}
