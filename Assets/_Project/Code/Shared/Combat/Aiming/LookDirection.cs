using Unity.Mathematics;

namespace _Project.Code.Shared.Combat.Aiming
{
    /// <summary>Направление взгляда из курса и наклона: сначала наклон, потом курс. Положительный наклон смотрит вниз.</summary>
    /// <remarks>Одна функция на всех — камеру, прицел, снаряды и толчок способности: разойдясь, они разойдутся молча.</remarks>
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
