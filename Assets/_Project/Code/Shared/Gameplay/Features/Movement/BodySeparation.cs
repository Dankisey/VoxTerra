using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    /// <summary>Общие формулы разведения тел: физического расталкивания капсул и мягкой личной дистанции.</summary>
    /// <remarks>Чистые формулы без состояния, общие для двух систем, — поэтому статика.</remarks>
    public static class BodySeparation
    {
        /// <summary>Пересекаются ли тела по высоте: отрезки от ступней до макушки накладываются.</summary>
        public static bool AreOverlappingVertically(float leftBottom, float leftHeight, float rightBottom, float rightHeight)
        {
            return leftBottom < rightBottom + rightHeight && rightBottom < leftBottom + leftHeight;
        }

        /// <summary>Единичное направление от левого тела к правому по XZ; тела в одной точке разводятся по оси X.</summary>
        /// <remarks>Нормализация явно через sqrt, без math.normalize.</remarks>
        public static float2 DirectionApart(float2 offset, float distance)
        {
            bool hasDirection = distance > MovementConstants.MIN_SEPARATION_DISTANCE;

            return hasDirection ? offset / distance : new float2(1f, 0f);
        }
    }
}
