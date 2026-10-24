using _Project.Code.Shared.Combat.Content;

namespace _Project.Code.Shared.Combat.Validation
{
    public sealed class CombatTargetLimitValidator
    {
        private const int MIN_TARGETS = 1;
        public bool IsTargetLimitOutOfRange(int maxTargets)
        {
            return maxTargets < MIN_TARGETS || maxTargets > CombatRuntimeLimits.TARGET_CAPACITY;
        }
    }
}
