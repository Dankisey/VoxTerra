namespace _Project.Code.Shared.Randomness
{
    public readonly struct RandomKey
    {
        public readonly int WorldSeed;
        public readonly RandomStream Stream;
        public readonly uint Subject;
        public readonly uint Tick;
        public readonly int Roll;

        public RandomKey(RandomStream stream, int worldSeed) : this(worldSeed, stream, 0u, 0u, 0)
        {
        }

        private RandomKey(int worldSeed, RandomStream stream, uint subject, uint tick, int roll)
        {
            WorldSeed = worldSeed;
            Stream = stream;
            Subject = subject;
            Tick = tick;
            Roll = roll;
        }

        public RandomKey WithSubject(uint subject)
        {
            return new RandomKey(WorldSeed, Stream, subject, Tick, Roll);
        }

        public RandomKey WithTick(uint tick)
        {
            return new RandomKey(WorldSeed, Stream, Subject, tick, Roll);
        }

        public RandomKey WithRoll(int roll)
        {
            return new RandomKey(WorldSeed, Stream, Subject, Tick, roll);
        }
    }
}
