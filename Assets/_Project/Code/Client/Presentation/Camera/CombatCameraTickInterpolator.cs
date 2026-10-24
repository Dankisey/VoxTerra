using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Camera
{
    public sealed class CombatCameraTickInterpolator
    {
        public float Interpolate(float currentWeight, float nextTickWeight, float tickPercent)
        {
            return math.lerp(currentWeight, nextTickWeight, math.saturate(tickPercent));
        }
    }
}
