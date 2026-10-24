using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.MobSteering
{
    public sealed class MobPathMath
    {
        public const float WAYPOINT_REACH = 0.35f;
        public const float GROUND_LEVEL_HEIGHT = 0.9f;

        public float3 Flat(float3 vector)
        {
            return new float3(vector.x, 0f, vector.z);
        }
    }
}
