using _Project.Code.Client.Presentation.Characters.Locomotion;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Actions
{
    public static class DodgePose
    {
        public static float2 LocalDirection(float bodyYaw, float dodgeYaw)
        {
            float relativeYaw = FootMotionMath.WrappedAngle(dodgeYaw - bodyYaw);

            return new float2(math.sin(relativeYaw), math.cos(relativeYaw));
        }

        public static float3 TrailingFoot(float3 foot, float dodgeYaw, float poseShare, float distance)
        {
            float3 direction = math.mul(quaternion.RotateY(dodgeYaw), math.forward());

            return foot - direction * math.max(poseShare, 0f) * math.max(distance, 0f);
        }
    }
}
