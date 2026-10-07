using _Project.Code.Shared.Gameplay.Features.Health;

namespace _Project.Code.Shared.AI
{
    /// <summary>Проверяет, относится ли наблюдение врага к его нынешней жизни.</summary>
    /// <remarks>Общий чистый вопрос для личной памяти, зрения и стаи; компоненты не изменяет.</remarks>
    public static class MobTargetMemory
    {
        private const uint NEVER_DIED = 0u;

        public static bool CanRemember(GameEntity target, uint observedAtTick)
        {
            if (LivingEntityFinder.IsLiving(target) == false)
                return false;

            bool hasDied = target.hasDeathTick && target.deathTick.Value != NEVER_DIED;
            bool belongsToPreviousLife = hasDied && observedAtTick <= target.deathTick.Value;

            return belongsToPreviousLife == false;
        }
    }
}
