using _Project.Code.Shared.Net.Input;
using Unity.Mathematics;

namespace _Project.Code.Shared.Combat.Aiming
{
    public static class CombatAimOrigin
    {
        private const float MAX_DISTANCE = 16f;

        private const float MIN_DISTANCE = 0.0001f;

        public static float3 Of(float3 feet, CombatAimParams aim, InputCommand input)
        {
            float3 eye = EyeOf(feet, input.Yaw, aim);
            bool hasNoCamera = math.lengthsq(input.CameraPosition) <= MIN_DISTANCE;

            if (hasNoCamera)
                return eye;

            float3 offset = input.CameraPosition - eye;
            float distance = math.length(offset);
            bool isCameraInEye = distance <= MIN_DISTANCE;

            if (isCameraInEye)
                return eye;

            bool isWithinTrust = distance <= MAX_DISTANCE;

            return isWithinTrust ? input.CameraPosition : eye + offset / distance * MAX_DISTANCE;
        }

        public static float3 EyeOf(float3 feet, float yaw, CombatAimParams aim)
        {
            float3 offset = aim.PivotOffset;

            return feet + math.mul(quaternion.RotateY(yaw), offset);
        }
    }
}
