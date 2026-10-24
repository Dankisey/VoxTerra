using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;

namespace _Project.Code.Shared.Gameplay.Features.BodyThrow
{
    public sealed class GrabActionFinder
    {
        public bool TryGetGrab(CombatActionDefinition action, out GrabPackMemberCombatEffectData grab)
        {
            grab = null;
            if (action == null)
                return false;
            foreach (ActionInstructionData instruction in action.Instructions)
            {
                if (instruction == null)
                    continue;
                foreach (CombatEffectData effect in instruction.Effects)
                {
                    if (effect is GrabPackMemberCombatEffectData found)
                    {
                        grab = found;
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
