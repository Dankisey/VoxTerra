using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    public static class BodySeparation
    {
        public static bool AreOverlappingVertically(float leftBottom, float leftHeight, float rightBottom, float rightHeight)
        {
            return leftBottom < rightBottom + rightHeight && rightBottom < leftBottom + leftHeight;
        }

        public static float2 DirectionApart(float2 offset, float distance)
        {
            bool hasDirection = distance > MovementConstants.MIN_SEPARATION_DISTANCE;

            return hasDirection ? offset / distance : new float2(1f, 0f);
        }
    }
}
