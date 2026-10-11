namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Время одного кадра позы, общее для всех персонажей.</summary>
    public readonly struct HumanoidPoseClock
    {
        public HumanoidPoseClock(uint tick, float alpha, float deltaTime, float now)
        {
            Tick = tick;
            Alpha = alpha;
            DeltaTime = deltaTime;
            Now = now;
        }

        /// <summary>Тик общей оси сети.</summary>
        public uint Tick { get; }

        /// <summary>Доля пути от прошлого тика к следующему.</summary>
        public float Alpha { get; }

        public float DeltaTime { get; }

        /// <summary>Время без масштаба: по нему идут остановка от удара и наклон от урона.</summary>
        public float Now { get; }
    }
}
