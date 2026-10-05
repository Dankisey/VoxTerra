using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Creatures
{
    /// <summary>Лапа, попавшая в стену, ставится на её грань подошвой к стене.</summary>
    /// <remarks>
    /// Тело зверя длиннее капсулы движения (радиус — ради проёма в блок), поэтому у стены передний пояс
    /// уходит в неё, и поиск опоры находит «пол» в толще стены. Лапа там лежала горизонтально, как на полу
    /// за гранью (отзыв КП3 2026-10-05). Её выдвигаем назад вдоль корпуса до грани и разворачиваем носком
    /// вверх: зверь опирается на стену, как собака, вставшая на задние лапы.
    /// Чистая геометрия по блокам, без состояния — поэтому статическая.
    /// </remarks>
    public static class WallPawPlacement
    {
        /// <summary>Наклон стопы, опирающейся на стену: носком вверх, подошвой вперёд, радианы.</summary>
        public const float WALL_PITCH = -math.PI * 0.5f;

        /// <summary>Подъём точки проверки над стопой: стопа на полу стоит ровно на грани блока, и float может уронить её внутрь.</summary>
        private const float FLOOR_TOLERANCE = 0.02f;

        /// <summary>Шаг, с которым лапа выдвигается назад из стены, метры.</summary>
        private const float BACK_OFF_STEP = 0.05f;

        /// <summary>Дальше этого лапу из стены не выдвигаем: глубже в стене она не бывает — тело упёрлось бы раньше.</summary>
        private const float MAX_BACK_OFF = 1.2f;

        /// <summary>Зазор между гранью стены и серединой лапы: половина толщины лапы.</summary>
        private const float PAW_HALF_THICKNESS = 0.06f;

        /// <param name="yaw">Курс корпуса, радианы: назад вдоль него лапа выходит из стены.</param>
        public static bool TryLeanOnWall(IWorld world, float3 foot, float yaw, out float3 onWall)
        {
            onWall = foot;
            float3 probe = foot + new float3(0f, FLOOR_TOLERANCE, 0f);

            if (IsSolidAt(world, probe) == false)
                return false;

            float3 backward = -new float3(math.sin(yaw), 0f, math.cos(yaw));

            for (float distance = BACK_OFF_STEP; distance <= MAX_BACK_OFF; distance += BACK_OFF_STEP)
            {
                float3 point = probe + backward * distance;

                if (IsSolidAt(world, point))
                    continue;

                onWall = foot + backward * (distance + PAW_HALF_THICKNESS);

                return true;
            }

            return false;
        }

        private static bool IsSolidAt(IWorld world, float3 point)
        {
            return world.IsSolid((int3)math.floor(point));
        }
    }
}
