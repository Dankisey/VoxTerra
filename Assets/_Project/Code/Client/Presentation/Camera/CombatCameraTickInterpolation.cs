using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Camera
{
    /// <summary>Сглаживает только отображение между двумя тиковыми значениями камеры.</summary>
    public static class CombatCameraTickInterpolation
    {
        public static float Interpolate(float currentWeight, float nextTickWeight, float tickPercent)
        {
            return math.lerp(currentWeight, nextTickWeight, math.saturate(tickPercent));
        }
    }
}
