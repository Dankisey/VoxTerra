using Unity.Mathematics;

namespace _Project.Code.Shared.Combat.Aiming
{
    public static class LookDirection
    {
        private static readonly float3 Forward = new float3(0f, 0f, 1f);

        public static float3 Of(float yaw, float pitch)
        {
            quaternion yawRotation = quaternion.RotateY(yaw);
            quaternion pitchRotation = quaternion.RotateX(pitch);

            return math.mul(yawRotation, math.mul(pitchRotation, Forward));
        }
    }
}
