using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Creatures
{
    /// <summary>Лапа, попавшая в стену, выходит из неё к телу; поднятая — опирается на грань подошвой к стене.</summary>
    /// <remarks>
    /// Тело зверя длиннее капсулы движения (радиус — ради проёма в блок), поэтому у стены и на развороте рядом с ней
    /// передние лапы уходят в блоки. Лапа выдвигается к корню тела — он всегда вне стены — до первого свободного места.
    /// Поднятая над опорой тела лапа разворачивается носком вверх: зверь опирается на стену, как вставшая собака;
    /// стоящая внизу остаётся в обычной позе (отзыв КП3 2026-10-05: лапы «непонятно куда»).
    /// Чистая геометрия по блокам, без состояния — поэтому статическая.
    /// </remarks>
    public static class WallPawPlacement
    {
        /// <summary>Наклон стопы, опирающейся на стену: носком вверх, подошвой вперёд, радианы.</summary>
        public const float WALL_PITCH = -math.PI * 0.5f;

        /// <summary>Подъём точки проверки над стопой: стопа на полу стоит ровно на грани блока, и float может уронить её внутрь.</summary>
        private const float FLOOR_TOLERANCE = 0.02f;

        /// <summary>Шаг, с которым лапа выдвигается из стены, метры.</summary>
        private const float BACK_OFF_STEP = 0.05f;

        /// <summary>Зазор между гранью стены и серединой лапы: половина толщины лапы.</summary>
        private const float PAW_HALF_THICKNESS = 0.06f;

        /// <summary>Выше этого над ступнями тела лапа считается поднятой на стену.</summary>
        private const float RAISED_HEIGHT = 0.25f;

        /// <param name="bodyRoot">Корень тела — ступни: к нему лапа выходит из стены, по нему меряется подъём.</param>
        /// <param name="isLeaning">Поднята ли лапа — тогда она опирается на стену подошвой.</param>
        public static bool TryMoveOutOfWall(IWorld world, float3 foot, float3 bodyRoot, out float3 placed, out bool isLeaning)
        {
            placed = foot;
            isLeaning = false;
            float3 probe = foot + new float3(0f, FLOOR_TOLERANCE, 0f);

            if (IsSolidAt(world, probe) == false)
                return false;

            float3 towardsBody = new float3(bodyRoot.x - foot.x, 0f, bodyRoot.z - foot.z);
            float distanceToBody = math.length(towardsBody);

            if (distanceToBody <= BACK_OFF_STEP)
                return false;

            float3 direction = towardsBody / distanceToBody;

            for (float distance = BACK_OFF_STEP; distance <= distanceToBody; distance += BACK_OFF_STEP)
            {
                if (IsSolidAt(world, probe + direction * distance))
                    continue;

                placed = foot + direction * math.min(distance + PAW_HALF_THICKNESS, distanceToBody);
                isLeaning = foot.y - bodyRoot.y > RAISED_HEIGHT;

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
