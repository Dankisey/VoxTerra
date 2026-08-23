using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    /// <summary>
    /// Коробка персонажа против воксельной сетки: пересечение с твёрдыми блоками
    /// и проверка опоры под ногами.
    /// </summary>
    /// <remarks>
    /// Коробка строится вверх от <c>Position</c>, потому что позиция персонажа — это ступни.
    /// По горизонтали она уже блока (0.8 при блоке 1): ровно один блок означал бы нулевой
    /// зазор в проёме шириной в блок, и дальше всё решал бы знак округления.
    ///
    /// По горизонтали коробка дополнительно сжимается на эпсилон. Без этого персонаж,
    /// стоящий вплотную к стене, каждый тик пересекает её блок нулевым объёмом, и разрешение
    /// столкновения срабатывает вхолостую — снаружи это выглядит как дрожь у стены.
    /// </remarks>
    public static class VoxelBox
    {
        /// <summary>
        /// Перекрывает ли коробка хотя бы один твёрдый блок. Отдаёт заодно диапазон
        /// блоков под коробкой — он нужен, чтобы понять, к какой грани возвращать персонажа.
        /// </summary>
        public static bool IsBlocked(
            IWorld world,
            float3 position,
            float halfWidth,
            float height,
            out int3 blockMin,
            out int3 blockMax)
        {
            RangeOf(position, halfWidth, height, out blockMin, out blockMax);

            for (int y = blockMin.y; y <= blockMax.y; y++)
            {
                for (int z = blockMin.z; z <= blockMax.z; z++)
                {
                    for (int x = blockMin.x; x <= blockMax.x; x++)
                    {
                        if (world.IsSolid(new int3(x, y, z)))
                            return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Есть ли под ногами твёрдый блок.
        /// </summary>
        /// <remarks>
        /// Опора проверяется щупом вниз, а не «упёрлись ли мы в пол на этом тике». Разница
        /// принципиальная: персонаж, который стоит на месте, никуда не двигается и ни во что
        /// не упирается, но на земле он при этом стоит. Признак, взятый из результата
        /// перемещения, у неподвижного персонажа мигал бы через тик, а вместе с ним мигали бы
        /// гравитация и прыжок.
        /// </remarks>
        public static bool IsSupported(IWorld world, float3 position, float halfWidth)
        {
            int probeY = (int)math.floor(position.y - MovementConstants.GROUND_PROBE_DEPTH);
            int minX = (int)math.floor(position.x - halfWidth + MovementConstants.COLLISION_EPSILON);
            int maxX = (int)math.ceil(position.x + halfWidth - MovementConstants.COLLISION_EPSILON) - 1;
            int minZ = (int)math.floor(position.z - halfWidth + MovementConstants.COLLISION_EPSILON);
            int maxZ = (int)math.ceil(position.z + halfWidth - MovementConstants.COLLISION_EPSILON) - 1;

            for (int z = minZ; z <= maxZ; z++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    if (world.IsSolid(new int3(x, probeY, z)))
                        return true;
                }
            }

            return false;
        }

        private static void RangeOf(float3 position, float halfWidth, float height, out int3 blockMin, out int3 blockMax)
        {
            float shrink = halfWidth - MovementConstants.COLLISION_EPSILON;
            float3 minimum = new float3(position.x - shrink, position.y, position.z - shrink);
            float3 maximum = new float3(position.x + shrink, position.y + height, position.z + shrink);

            blockMin = (int3)math.floor(minimum);
            blockMax = (int3)math.ceil(maximum) - 1;
        }
    }
}
