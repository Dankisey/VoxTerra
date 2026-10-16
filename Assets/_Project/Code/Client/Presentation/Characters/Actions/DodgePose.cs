using _Project.Code.Client.Presentation.Characters.Locomotion;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Actions
{
    /// <summary>Чистая геометрия процедурной позы скользящего рывка.</summary>
    public static class DodgePose
    {
        /// <summary>Направление рывка в осях видимого корпуса.</summary>
        public static float2 LocalDirection(float bodyYaw, float dodgeYaw)
        {
            float relativeYaw = FootStepper.WrappedAngle(dodgeYaw - bodyYaw);

            return new float2(math.sin(relativeYaw), math.cos(relativeYaw));
        }

        /// <summary>Отводит стопу за телом, не меняя состояние шагателя.</summary>
        public static float3 TrailingFoot(float3 foot, float dodgeYaw, float poseShare, float distance)
        {
            float3 direction = math.mul(quaternion.RotateY(dodgeYaw), math.forward());

            return foot - direction * math.max(poseShare, 0f) * math.max(distance, 0f);
        }
    }
}
