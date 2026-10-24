using _Project.Code.Shared.Gameplay.Features.Health;

namespace _Project.Code.Shared.AI
{
    public sealed class MobTargetMemory
    {
        private const uint NEVER_DIED = 0u;
        private readonly LivingEntityFinder _livingEntityFinder;

        public MobTargetMemory(LivingEntityFinder livingEntityFinderDependency)
        {
            _livingEntityFinder = livingEntityFinderDependency;
        }

        public bool CanRemember(GameEntity target, uint observedAtTick)
        {
            if (_livingEntityFinder.IsLiving(target) == false)
                return false;

            bool hasDied = target.hasDeathTick && target.deathTick.Value != NEVER_DIED;
            bool belongsToPreviousLife = hasDied && observedAtTick <= target.deathTick.Value;

            return belongsToPreviousLife == false;
        }
    }
}
