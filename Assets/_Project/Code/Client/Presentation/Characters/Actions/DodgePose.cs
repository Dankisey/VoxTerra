using _Project.Code.Client.Presentation.Characters.Locomotion;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Actions
{
    public sealed class DodgePose
    {
        private readonly FootMotionMath _footMotionMath;

        public DodgePose(FootMotionMath footMotionMathDependency)
        {
            _footMotionMath = footMotionMathDependency;
        }

        public float2 LocalDirection(float bodyYaw, float dodgeYaw)
        {
            float relativeYaw = _footMotionMath.WrappedAngle(dodgeYaw - bodyYaw);

            return new float2(math.sin(relativeYaw), math.cos(relativeYaw));
        }

        public float3 TrailingFoot(float3 foot, float dodgeYaw, float poseShare, float distance)
        {
            float3 direction = math.mul(quaternion.RotateY(dodgeYaw), math.forward());

            return foot - direction * math.max(poseShare, 0f) * math.max(distance, 0f);
        }
    }
}
