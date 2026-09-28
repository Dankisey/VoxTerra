namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    /// <summary>Ключ, по которому серверный снаряд находит тот, что владелец уже показал у себя.</summary>
    /// <remarks>
    /// Ключ собирается из номера запуска действия и порядкового номера снаряда в нём: оба
    /// владелец знает сам, поэтому считает тот же ключ, что и сервер. Номер запуска общий
    /// у лука и способностей, так что стрела, нож и дротик одного игрока ключей не делят.
    /// Снаряд, которого владелец не предсказывает (его выпустил другой снаряд), получает
    /// ключ с верхним битом: пересечься с предсказанными он не может.
    /// </remarks>
    public static class ProjectilePredictionKey
    {
        /// <summary>Сколько снарядов одно действие может выпустить под своими ключами.</summary>
        /// <remarks>Девятый снаряд одного действия получил бы ключ первого — это ловит <c>CombatDefinitionsValidator</c>.</remarks>
        public const int MAX_PROJECTILES_PER_ACTION = 1 << ORDINAL_BITS;

        private const int ORDINAL_BITS = 3;
        private const uint UNPREDICTED_FLAG = 1u << 31;
        private const uint PREDICTED_MASK = ~UNPREDICTED_FLAG;
        private const uint ORDINAL_MASK = MAX_PROJECTILES_PER_ACTION - 1;
        private const int FIRST_ORDINAL = 0;

        public static uint OfBowArrow(uint actionInstanceId)
        {
            return OfAction(actionInstanceId, FIRST_ORDINAL);
        }

        /// <param name="ordinal">Который по счёту снаряд этого действия, от нуля, в порядке эффектов.</param>
        public static uint OfAction(uint actionInstanceId, int ordinal)
        {
            uint shiftedAction = actionInstanceId << ORDINAL_BITS;
            uint ordinalBits = (uint)ordinal & ORDINAL_MASK;

            return (shiftedAction | ordinalBits) & PREDICTED_MASK;
        }

        /// <param name="serverIndex">Любой номер, уникальный среди живых снарядов сервера.</param>
        public static uint Unpredicted(int serverIndex)
        {
            return UNPREDICTED_FLAG | ((uint)serverIndex & PREDICTED_MASK);
        }
    }
}
