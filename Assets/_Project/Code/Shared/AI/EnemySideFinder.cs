using Unity.Mathematics;

namespace _Project.Code.Shared.AI
{
    /// <summary>Находит, с какой стороны от врага по горизонтали находится существо.</summary>
    /// <remarks>
    /// Статика — чистая формула по снимку, общая для кирпичей ожидания и подлёта: свой угол у каждого существа
    /// разводит их точки вокруг врага без случайности.
    /// </remarks>
    public static class EnemySideFinder
    {
        private const uint DIRECTION_COUNT = 4u;

        /// <summary>Единичное направление от врага к существу; строго над или под врагом — постоянная сторона по <c>NetworkId</c>.</summary>
        public static float3 DirectionOf(in MobSituation situation)
        {
            float3 away = situation.Position - situation.TargetPosition;
            away.y = 0f;
            float distanceSquared = math.lengthsq(away);

            return distanceSquared > 0f
                ? away / math.sqrt(distanceSquared)
                : FixedDirectionOf(situation.NetworkId);
        }

        /// <summary>Постоянная горизонтальная сторона существа по его сетевому номеру.</summary>
        public static float3 FixedDirectionOf(uint networkId)
        {
            switch (networkId % DIRECTION_COUNT)
            {
                case 0u:
                    return new float3(1f, 0f, 0f);

                case 1u:
                    return new float3(0f, 0f, 1f);

                case 2u:
                    return new float3(-1f, 0f, 0f);

                default:
                    return new float3(0f, 0f, -1f);
            }
        }
    }
}
