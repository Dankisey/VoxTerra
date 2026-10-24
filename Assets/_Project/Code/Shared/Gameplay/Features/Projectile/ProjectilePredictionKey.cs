namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    public static class ProjectilePredictionKey
    {
        public const int MAX_PROJECTILES_PER_ACTION = 1 << ORDINAL_BITS;

        private const int ORDINAL_BITS = 3;
        private const uint UNPREDICTED_FLAG = 1u << 31;
        private const uint PREDICTED_MASK = ~UNPREDICTED_FLAG;
        private const uint ORDINAL_MASK = MAX_PROJECTILES_PER_ACTION - 1;

        public static uint OfAction(uint actionInstanceId, int ordinal)
        {
            uint shiftedAction = actionInstanceId << ORDINAL_BITS;
            uint ordinalBits = (uint)ordinal & ORDINAL_MASK;

            return (shiftedAction | ordinalBits) & PREDICTED_MASK;
        }

        public static uint Unpredicted(int serverIndex)
        {
            return UNPREDICTED_FLAG | ((uint)serverIndex & PREDICTED_MASK);
        }
    }
}
