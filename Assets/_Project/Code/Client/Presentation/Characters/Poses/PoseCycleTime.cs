namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Фазы независимых косметических часов, без связи с боевым действием.</summary>
    public readonly struct PoseCycleTime
    {
        public PoseCycleTime(float main, float secondary)
        {
            Main = main;
            Secondary = secondary;
        }

        public float Main { get; }
        public float Secondary { get; }

        public float Of(PoseCycleClock clock)
        {
            return clock == PoseCycleClock.Secondary ? Secondary : Main;
        }
    }

    public enum PoseCycleClock { Main = 0, Secondary = 1 }
    /// <remarks><c>Pulse</c> — одна синусоида на долю периода <c>PulseShare</c>, остаток периода ноль: рывок с паузой.</remarks>
    public enum PoseCycleWave { Sine = 0, Cosine = 1, Pulse = 2 }
    public enum PoseAngleChannel { Lean = 0, Twist = 1 }
    public enum PoseCycleWeight { Part = 0, Legs = 1 }
}
