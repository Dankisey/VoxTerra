using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    /// <summary>Вертикальная скорость полёта на один тик: разгон, торможение и остановка у цели.</summary>
    public static class FlightStep
    {
        private const float HEIGHT_TOLERANCE = 0.0001f;
        private const float BRAKING_DISTANCE_FACTOR = 2f;

        public static float CalculateVerticalSpeed(float height, float verticalSpeed, FlightComponent flight)
        {
            float distance = flight.TargetHeight - height;

            if (math.abs(distance) <= HEIGHT_TOLERANCE)
                return 0f;

            float brakingSpeed = math.sqrt(BRAKING_DISTANCE_FACTOR * flight.VerticalAcceleration * math.abs(distance));
            float wantedSpeed = math.sign(distance) * math.min(flight.VerticalSpeed, brakingSpeed);
            float accelerationStep = flight.VerticalAcceleration * SimulationTime.TICK_DELTA;
            float speedChange = math.clamp(wantedSpeed - verticalSpeed, -accelerationStep, accelerationStep);
            float nextSpeed = verticalSpeed + speedChange;
            float distanceThisTick = nextSpeed * SimulationTime.TICK_DELTA;
            bool crossesTarget = distance > 0f ? distanceThisTick > distance : distanceThisTick < distance;

            // Последний шаг заканчивается у цели. Само тело по-прежнему двигает voxel collision,
            // поэтому недостижимая высота под потолком не переносит его сквозь блок.
            return crossesTarget ? distance / SimulationTime.TICK_DELTA : nextSpeed;
        }
    }
}
