using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.Gameplay.Features.CombatEffects.Modules;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    public sealed class ActionProjectiles
    {
        private readonly ActionTriggerClock _actionTriggerClock;
        private readonly CombatEffectModules _combatEffectModules;

        public ActionProjectiles(ActionTriggerClock actionTriggerClockDependency, CombatEffectModules combatEffectModulesDependency)
        {
            _actionTriggerClock = actionTriggerClockDependency;
            _combatEffectModules = combatEffectModulesDependency;
        }

        public int CountIn(ActionInstructionData instruction)
        {
            if (instruction == null)
                return 0;

            int count = 0;

            foreach (CombatEffectData effect in instruction.Effects)
            {
                if (IsProjectileLaunch(effect))
                    count++;
            }

            return count;
        }

        public int CountFiringAt(CombatActionDefinition definition, CombatActionState action, uint tick)
        {
            if (definition == null)
                return 0;

            int count = 0;

            foreach (ActionInstructionData instruction in definition.Instructions)
            {
                bool firesNow = instruction != null
                    && _actionTriggerClock.FiresAt(instruction.Trigger, definition, action, tick);

                if (firesNow)
                    count += CountIn(instruction);
            }

            return count;
        }

        public bool IsProjectileLaunch(CombatEffectData effect)
        {
            if (effect == null)
                return false;

            bool hasModule = _combatEffectModules.TryGet(effect.GetType(), out CombatEffectModule module);

            return hasModule && module.TryGetProjectile(effect, out _);
        }
    }
}
