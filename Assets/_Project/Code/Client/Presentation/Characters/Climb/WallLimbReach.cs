using _Project.Code.Client.Presentation.Characters.Locomotion;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Climb
{
    public sealed class WallLimbReach
    {
        private readonly FootReach _footReach;

        public WallLimbReach(FootReach footReachDependency)
        {
            _footReach = footReachDependency;
        }

        public float3 OnWallWithinReach(float3 target, float3 joint, float reach, float3 toWall)
        {
            float3 offset = target - joint;

            if (math.lengthsq(offset) <= reach * reach)
                return target;

            float depth = math.dot(offset, toWall);

            if (math.abs(depth) >= reach)
                return _footReach.WithinJointReach(target, joint, reach);

            float3 alongWall = offset - toWall * depth;
            float alongLength = math.length(alongWall);
            float allowed = math.sqrt(reach * reach - depth * depth);

            if (alongLength <= math.EPSILON)
                return target;

            return joint + toWall * depth + alongWall * (allowed / alongLength);
        }
    }
}
