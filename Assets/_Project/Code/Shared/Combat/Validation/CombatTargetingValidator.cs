using System.Collections.Generic;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Targeting;

namespace _Project.Code.Shared.Combat.Validation
{
    public sealed class CombatTargetingValidator
    {
        private readonly CombatTargetingModules _combatTargetingModules;

        public CombatTargetingValidator(CombatTargetingModules combatTargetingModulesDependency)
        {
            _combatTargetingModules = combatTargetingModulesDependency;
        }

        public void Validate(CombatTargetingData targeting, string owner, List<string> errors)
        {
            if (targeting == null)
                return;

            if (_combatTargetingModules.TryGet(targeting.GetType(), out CombatTargetingModule module))
                module.Validate(targeting, owner, errors);
            else
                errors.Add(owner + ": unknown targeting type");
        }

        public void ValidateInstruction(ActionInstructionData instruction, string owner, CombatCatalogKnownIds knownIds, List<string> errors)
        {
            CombatTargetingData targeting = instruction.Targeting;
            CombatTargetingModule module = null;
            bool hasModule = targeting != null && _combatTargetingModules.TryGet(targeting.GetType(), out module);

            if (hasModule)
                module.ValidateInstruction(targeting, instruction, owner, knownIds, errors);
        }
    }
    }
