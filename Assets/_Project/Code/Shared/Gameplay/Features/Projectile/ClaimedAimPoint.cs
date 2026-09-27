using _Project.Code.Shared.Combat;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    /// <summary>Куда целится выстрел: точка под перекрестием из команды, если она лежит на луче прицела.</summary>
    /// <remarks>
    /// <b>Точку ищет клиент тем, что видит на экране, включая чужих персонажей.</b> Своя точка
    /// у сервера развела бы траекторию стрелы у стрелка с серверной: персонажи у них стоят
    /// в разных местах. Поэтому точку из команды берут все — предсказанная стрела, серверная
    /// и снаряды способностей, — а сервер лишь проверяет, что она лежит на луче прицела этой
    /// же команды. Иначе он целится сам и только по блокам.
    /// </remarks>
    public static class ClaimedAimPoint
    {
        /// <summary>Дальше этого клиент перекрестие не щупает.</summary>
        /// <remarks>
        /// С запасом на самый дальний прицел: у ножа это 25 м от персонажа плюс до 16 м до камеры.
        /// Точку дальше предела выстрела сервер всё равно подтягивает к пределу.
        /// </remarks>
        public const float MAX_DISTANCE = 64f;

        /// <summary>Насколько точка может отойти от луча и всё ещё считаться лежащей на нём.</summary>
        /// <remarks>Это запас на округление float в далёком мире, а не на неточность игрока.</remarks>
        private const float ON_RAY_TOLERANCE = 0.05f;

        private const float MIN_DISTANCE = 0.0001f;

        public static float3 Resolve(IWorld world, CombatAimRay ray, float maxDistance, float3 claimedPoint)
        {
            float rayLength = math.max(MIN_DISTANCE, maxDistance);
            bool isClaimAccepted = TryMeasureAlongRay(ray, claimedPoint, out float claimedDistance);

            if (isClaimAccepted == false)
                return FirstBlockAlong(world, ray, rayLength);

            float distance = math.min(claimedDistance, rayLength);

            return ray.Origin + ray.Direction * distance;
        }

        /// <remarks>
        /// Точку дальше предела не отвергаем: клиент щупает дальше любого выстрела, и раз он
        /// ничего не встретил до своей точки, то и до предела ничего нет.
        /// </remarks>
        private static bool TryMeasureAlongRay(CombatAimRay ray, float3 claimedPoint, out float distance)
        {
            distance = 0f;

            bool hasClaim = math.lengthsq(claimedPoint) > MIN_DISTANCE;

            if (hasClaim == false)
                return false;

            float3 offset = claimedPoint - ray.Origin;
            distance = math.dot(offset, ray.Direction);

            float3 offRay = offset - ray.Direction * distance;
            bool isAhead = distance > MIN_DISTANCE;
            bool isOnRay = math.lengthsq(offRay) <= ON_RAY_TOLERANCE * ON_RAY_TOLERANCE;

            return isAhead && isOnRay;
        }

        private static float3 FirstBlockAlong(IWorld world, CombatAimRay ray, float rayLength)
        {
            float distance = CombatAimRayCast.DistanceToFirstBlock(world, ray, rayLength);

            return ray.Origin + ray.Direction * distance;
        }
    }
}
