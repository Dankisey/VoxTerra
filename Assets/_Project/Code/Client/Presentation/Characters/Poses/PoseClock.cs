namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public readonly struct PoseClock
    {
        public PoseClock(uint tick, float alpha, float deltaTime, float now)
        {
            Tick = tick;
            Alpha = alpha;
            DeltaTime = deltaTime;
            Now = now;
        }

        public uint Tick { get; }

        public float Alpha { get; }

        public float DeltaTime { get; }

        public float Now { get; }
    }
}
