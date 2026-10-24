using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    public sealed class BodySeparation
    {
        public bool AreOverlappingVertically(float leftBottom, float leftHeight, float rightBottom, float rightHeight)
        {
            return leftBottom < rightBottom + rightHeight && rightBottom < leftBottom + leftHeight;
        }

        public float2 DirectionApart(float2 offset, float distance)
        {
            bool hasDirection = distance > MovementConstants.MIN_SEPARATION_DISTANCE;

            return hasDirection ? offset / distance : new float2(1f, 0f);
        }
    }
}
