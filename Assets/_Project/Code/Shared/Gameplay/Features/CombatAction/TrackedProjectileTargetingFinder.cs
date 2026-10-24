using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Targeting;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction
{
    public sealed class TrackedProjectileTargetingFinder
    {
        public TrackedProjectileCombatTargetingData TargetingOf(CombatActionDefinition definition)
        {
            if (definition == null)
                return null;
            foreach (ActionInstructionData instruction in definition.Instructions)
            {
                if (instruction?.Targeting is TrackedProjectileCombatTargetingData tracked)
                    return tracked;
            }

            return null;
        }
    }
}
