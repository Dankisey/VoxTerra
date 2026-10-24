using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Gameplay.Features.Movement;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    public sealed class ArmReachLimiter
    {
        public float3 WithinArmReach(float3 arm, in CharacterProportions body)
        {
            float length = math.length(arm);
            if (length <= body.ArmReach || length <= math.EPSILON)
                return arm;
            return arm * (body.ArmReach / length);
        }
    }
}
