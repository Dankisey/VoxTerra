namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    public static class FlightStep
    {
        public static float CalculateVerticalSpeed(float height, float verticalSpeed, FlightComponent flight)
        {
            float distance = flight.TargetHeight - height;

            return HeightSeeker.SpeedToward(distance, verticalSpeed, flight.VerticalSpeed, flight.VerticalAcceleration);
        }
    }
}
