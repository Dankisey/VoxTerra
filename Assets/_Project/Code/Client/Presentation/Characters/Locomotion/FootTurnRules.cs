using _Project.Code.Client.Presentation.Characters.Rig;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    public sealed class FootTurnRules
    {
        // A centered pair keeps its straight and in-place steps; only a moving turn carries it along the arc.
        public bool IsCarriedByTurn(in LegPairLayout layout, float steadyTurnRate, float headingCatchUpTurn, float3 bodyVelocity)
        {
            bool isOffsetGirdle = layout.ForwardOffset != 0f;
            bool isTurning = math.abs(steadyTurnRate) > math.EPSILON || headingCatchUpTurn != 0f;
            bool isMoving = math.lengthsq(new float2(bodyVelocity.x, bodyVelocity.z)) > math.EPSILON;

            return isOffsetGirdle || (isTurning && isMoving);
        }
    }
}
