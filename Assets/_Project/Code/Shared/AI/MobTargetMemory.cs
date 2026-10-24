using _Project.Code.Shared.Gameplay.Features.Health;

namespace _Project.Code.Shared.AI
{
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
