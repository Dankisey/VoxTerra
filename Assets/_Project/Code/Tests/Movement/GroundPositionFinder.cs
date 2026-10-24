using Unity.Mathematics;

namespace _Project.Code.Tests.Movement
{
    internal sealed class GroundPositionFinder
    {
        public float3 At(float x, float z)
        {
            return new float3(x, MovementTestWorld.GROUND_HEIGHT, z);
        }
    }
}
