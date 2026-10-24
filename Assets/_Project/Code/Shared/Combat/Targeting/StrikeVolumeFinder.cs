using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Targeting;

namespace _Project.Code.Shared.Combat.Targeting
{
    public sealed class StrikeVolumeFinder
    {
        private readonly CombatTargetingModules _combatTargetingModules;

        public StrikeVolumeFinder(CombatTargetingModules combatTargetingModulesDependency)
        {
            _combatTargetingModules = combatTargetingModulesDependency;
        }

        public CombatHitShapeDefinition FindFirst(CombatActionDefinition action)
        {
            if (action == null)
                return null;

            foreach (ActionInstructionData instruction in action.Instructions)
            {
                CombatTargetingData targeting = instruction?.Targeting;
                CombatTargetingModule module = null;
                bool hasModule = targeting != null && _combatTargetingModules.TryGet(targeting.GetType(), out module);

                if (hasModule && module.TryGetStrikeVolume(targeting, out CombatHitShapeDefinition volume))
                    return volume;
            }

            return null;
        }

        public CombatHitShapeDefinition FindFirstTargetVolume(CombatActionDefinition action)
        {
            if (action == null)
                return null;

            foreach (ActionInstructionData instruction in action.Instructions)
            {
                CombatTargetingData targeting = instruction?.Targeting;
                CombatTargetingModule module = null;
                bool hasModule = targeting != null && _combatTargetingModules.TryGet(targeting.GetType(), out module);

                if (hasModule && module.TryGetTargetVolume(targeting, out CombatHitShapeDefinition volume))
                    return volume;
            }

            return null;
        }
    }
}
