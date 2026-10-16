using System.Collections.Generic;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Targeting;

namespace _Project.Code.Shared.Combat.Validation
{
    /// <remarks>Правила каждого вида целей задаёт его модуль; неизвестный вид не допускается в каталог.</remarks>
    public static class CombatTargetingValidator
    {
        private const int MIN_TARGETS = 1;

        public static void Validate(CombatTargetingData targeting, string owner, List<string> errors)
        {
            if (targeting == null)
                return;

            if (CombatTargetingModules.Default.TryGet(targeting.GetType(), out CombatTargetingModule module))
                module.Validate(targeting, owner, errors);
            else
                errors.Add(owner + ": targeting неизвестного типа");
        }

        public static void ValidateInstruction(ActionInstructionData instruction, string owner, CombatCatalogKnownIds knownIds, List<string> errors)
        {
            CombatTargetingData targeting = instruction.Targeting;
            CombatTargetingModule module = null;
            bool hasModule = targeting != null && CombatTargetingModules.Default.TryGet(targeting.GetType(), out module);

            if (hasModule)
                module.ValidateInstruction(targeting, instruction, owner, knownIds, errors);
        }

        public static bool IsTargetLimitOutOfRange(int maxTargets)
        {
            return maxTargets < MIN_TARGETS || maxTargets > CombatRuntimeLimits.TARGET_CAPACITY;
        }
    }
}
