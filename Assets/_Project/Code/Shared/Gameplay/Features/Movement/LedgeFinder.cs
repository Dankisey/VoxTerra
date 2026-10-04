using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    /// <summary>Ищет уступ прямо впереди: верх стены, на который тело встанет, не задев потолка.</summary>
    /// <remarks>
    /// Одна проверка на все подъёмы: моб всходит на ступень, игрок подтягивается на уступ. Верх
    /// уступа всегда целый: грань вокселя лежит на целой высоте. Проверяются те же коробки, что
    /// у движения (<see cref="VoxelBox"/>), поэтому найденный уступ движение действительно пропустит.
    /// </remarks>
    public static class LedgeFinder
    {
        private const float HEIGHT_TOLERANCE = 0.001f;

        /// <param name="feet">Ступни сейчас.</param>
        /// <param name="direction">Куда тело хочет двигаться, горизонтальный вектор единичной длины.</param>
        /// <param name="probeDistance">Насколько вперёд щупать стену, в метрах.</param>
        /// <param name="maxHeight">Наибольший подъём от ступней до верха уступа, в метрах.</param>
        /// <param name="ledgeTop">Высота верха уступа — новая высота ступней.</param>
        /// <returns><c>false</c>, если впереди свободно, стена выше предела или подняться мешает потолок.</returns>
        public static bool TryFindAhead(
            IWorld world,
            float3 feet,
            float3 direction,
            float probeDistance,
            float halfWidth,
            float height,
            float maxHeight,
            out float ledgeTop
        )
        {
            ledgeTop = feet.y;

            float3 ahead = feet + direction * probeDistance;
            bool isWallAhead = VoxelBox.IsBlocked(world, ahead, halfWidth, height, out _, out _);

            if (isWallAhead == false)
                return false;

            // Ступни, недотянувшие до целой высоты на ошибку float, стоят на ней: иначе поиск
            // пропускал верх ступени, находил следующий блок и подбрасывал тело над уступом.
            int firstTop = (int)math.ceil(feet.y - HEIGHT_TOLERANCE);

            for (int top = firstTop; top - feet.y <= maxHeight + HEIGHT_TOLERANCE; top++)
            {
                float3 raised = new float3(feet.x, top, feet.z);
                bool isCeilingAbove = VoxelBox.IsBlocked(world, raised, halfWidth, height, out _, out _);

                if (isCeilingAbove)
                    return false;

                float3 raisedAhead = new float3(ahead.x, top, ahead.z);
                bool isFreeOnTop = VoxelBox.IsBlocked(world, raisedAhead, halfWidth, height, out _, out _) == false;

                if (isFreeOnTop)
                {
                    ledgeTop = top;

                    return true;
                }
            }

            return false;
        }
    }
}
