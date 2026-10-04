using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    /// <summary>Вертикальная скорость на тик к заданной высоте: разгон и торможение ограничены, последний шаг кончается у цели.</summary>
    /// <remarks>Общий для полёта к высоте и всплытия пловца к поверхности: оба не должны проскакивать цель.</remarks>
    public static class HeightSeeker
    {
        private const float HEIGHT_TOLERANCE = 0.0001f;
        private const float BRAKING_DISTANCE_FACTOR = 2f;

        /// <param name="distance">Сколько осталось до цели по вертикали; положительное — вверх.</param>
        public static float SpeedToward(float distance, float verticalSpeed, float maxSpeed, float acceleration)
        {
            if (math.abs(distance) <= HEIGHT_TOLERANCE)
                return 0f;

            float brakingSpeed = math.sqrt(BRAKING_DISTANCE_FACTOR * acceleration * math.abs(distance));
            float wantedSpeed = math.sign(distance) * math.min(maxSpeed, brakingSpeed);
            float accelerationStep = acceleration * SimulationTime.TICK_DELTA;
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
