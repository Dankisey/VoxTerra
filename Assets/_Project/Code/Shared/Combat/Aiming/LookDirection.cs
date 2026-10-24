using Unity.Mathematics;

namespace _Project.Code.Shared.Combat.Aiming
{
    public readonly struct LookDirection
    {
        public float3 Of(float yaw, float pitch)
        {
            float3 forward = new float3(0f, 0f, 1f);
            quaternion yawRotation = quaternion.RotateY(yaw);
            quaternion pitchRotation = quaternion.RotateX(pitch);

            return math.mul(yawRotation, math.mul(pitchRotation, forward));
        }
    }
}
