namespace _Project.Code.Shared.Randomness
{
    /// <summary>Всё, от чего зависит один бросок: сид мира, поток, субъект, тик и номер броска.</summary>
    /// <remarks>
    /// Субъект — чей это бросок: <c>NetworkId</c> сущности или ключ точки спавна. Одного субъекта
    /// мало: номера выдаются по порядку, и моб номер пять без сида вёл бы себя одинаково в каждом
    /// мире. Номер броска разводит несколько бросков одного решения в одном тике.
    /// </remarks>
    public readonly struct RandomKey
    {
        public readonly int WorldSeed;
        public readonly RandomStream Stream;
        public readonly uint Subject;
        public readonly uint Tick;
        public readonly int Roll;

        private RandomKey(int worldSeed, RandomStream stream, uint subject, uint tick, int roll)
        {
            WorldSeed = worldSeed;
            Stream = stream;
            Subject = subject;
            Tick = tick;
            Roll = roll;
        }

        public static RandomKey Of(RandomStream stream, int worldSeed)
        {
            return new RandomKey(worldSeed, stream, 0u, 0u, 0);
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
