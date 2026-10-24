using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Targeting;

namespace _Project.Code.Shared.Combat.Targeting
{
    public static class StrikeVolumeFinder
    {
        public static CombatHitShapeDefinition FindFirst(CombatActionDefinition action)
        {
            if (action == null)
                return null;

            foreach (ActionInstructionData instruction in action.Instructions)
            {
                CombatTargetingData targeting = instruction?.Targeting;
                CombatTargetingModule module = null;
                bool hasModule = targeting != null && CombatTargetingModules.Default.TryGet(targeting.GetType(), out module);

                if (hasModule && module.TryGetStrikeVolume(targeting, out CombatHitShapeDefinition volume))
                    return volume;
            }

            return null;
        }

        public static CombatHitShapeDefinition FindFirstTargetVolume(CombatActionDefinition action)
        {
            if (action == null)
                return null;

            foreach (ActionInstructionData instruction in action.Instructions)
            {
                CombatTargetingData targeting = instruction?.Targeting;
                CombatTargetingModule module = null;
                bool hasModule = targeting != null && CombatTargetingModules.Default.TryGet(targeting.GetType(), out module);

                if (hasModule && module.TryGetTargetVolume(targeting, out CombatHitShapeDefinition volume))
                    return volume;
            }

            return null;
        }
    }
}
