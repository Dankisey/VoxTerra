using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.Gameplay.Features.CombatEffects.Modules;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    public static class ActionProjectiles
    {
        public static int CountIn(ActionInstructionData instruction)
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

        public static int CountFiringAt(CombatActionDefinition definition, CombatActionState action, uint tick)
        {
            if (definition == null)
                return 0;

            int count = 0;

            foreach (ActionInstructionData instruction in definition.Instructions)
            {
                bool firesNow = instruction != null
                    && ActionTriggerClock.FiresAt(instruction.Trigger, definition, action, tick);

                if (firesNow)
                    count += CountIn(instruction);
            }

            return count;
        }

        public static bool IsProjectileLaunch(CombatEffectData effect)
        {
            if (effect == null)
                return false;

            bool hasModule = CombatEffectModules.Default.TryGet(effect.GetType(), out CombatEffectModule module);

            return hasModule && module.TryGetProjectile(effect, out _);
        }
    }
}
