namespace _Project.Code.Tests.Characters
{
    public sealed class CreatureTestMotionSettings
    {
        public float TurnDegreesPerSecond { get; } = 180f;

        public float TurningSpeedShare { get; } = 0.1f;

        public float CircleRadius { get; private set; } = 6f;

        public float LineLength { get; private set; } = 16f;

        public float StopDistance { get; } = 2.5f;

        public float RestartMargin { get; } = 0.75f;

        public float ArrivalDistance { get; } = 2f;

        public float Acceleration { get; } = 8f;

        public float MaxStepUp { get; } = 1.05f;

        public float MaxStepDown { get; } = 3.05f;

        public float HeightTimeConstant { get; } = 0.08f;

        public float HoverHeight { get; } = 2.5f;

        public float MinClearance { get; } = 1f;

        public float FlightLookAhead { get; } = 4f;

        public float ClimbTimeConstant { get; } = 0.3f;

        public CreatureTestMotionSettings WithCircleRadius(float radius)
        {
            CircleRadius = radius;

            return this;
        }

        public CreatureTestMotionSettings WithLineLength(float length)
        {
            LineLength = length;

            return this;
        }
    }
}
