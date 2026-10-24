namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    public sealed class FlightStep
    {
        private readonly HeightSeeker _heightSeeker;

        public FlightStep(HeightSeeker heightSeekerDependency)
        {
            _heightSeeker = heightSeekerDependency;
        }

        public float CalculateVerticalSpeed(float height, float verticalSpeed, FlightComponent flight)
        {
            float distance = flight.TargetHeight - height;

            return _heightSeeker.SpeedToward(distance, verticalSpeed, flight.VerticalSpeed, flight.VerticalAcceleration);
        }
    }
}
