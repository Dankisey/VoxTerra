using System.Collections.Generic;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.InputRules;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.Gameplay.Features.Projectile;

namespace _Project.Code.Shared.Combat.Validation
{
    public sealed class CombatActionValidator
    {
        private readonly ActionInputRules _actionInputRules;
        private readonly ActionInputRulesValidator _actionInputRulesValidator;
        private readonly ActionProjectiles _actionProjectiles;
        private readonly ActionTriggerClock _actionTriggerClock;
        private readonly ActionTriggerModules _actionTriggerModules;
        private readonly ChargedShots _chargedShots;
        private readonly CombatEffectsValidator _combatEffectsValidator;
        private readonly CombatTargetingValidator _combatTargetingValidator;

        public CombatActionValidator(
            ActionInputRules actionInputRulesDependency,
            ActionInputRulesValidator actionInputRulesValidatorDependency,
            ActionProjectiles actionProjectilesDependency,
            ActionTriggerClock actionTriggerClockDependency,
            ActionTriggerModules actionTriggerModulesDependency,
            ChargedShots chargedShotsDependency,
            CombatEffectsValidator combatEffectsValidatorDependency,
            CombatTargetingValidator combatTargetingValidatorDependency
        )
        {
            _actionInputRules = actionInputRulesDependency;
            _actionInputRulesValidator = actionInputRulesValidatorDependency;
            _actionProjectiles = actionProjectilesDependency;
            _actionTriggerClock = actionTriggerClockDependency;
            _actionTriggerModules = actionTriggerModulesDependency;
            _chargedShots = chargedShotsDependency;
            _combatEffectsValidator = combatEffectsValidatorDependency;
            _combatTargetingValidator = combatTargetingValidatorDependency;
        }

        public void Validate(CombatActionDefinition action, string owner, CombatCatalogKnownIds knownIds, List<string> errors)
        {
            if (action == null)
                return;

            bool hasNegativePhase = action.WindupTicks < 0
                || action.ActiveTicks < 0
                || action.RecoveryTicks < 0
                || action.FinishTicks < 0;

            if (hasNegativePhase)
                errors.Add(owner + ": phase durations cannot be negative");
            _actionInputRulesValidator.Validate(action, owner, errors);

            bool isStartedByPress = action.PressRules.Count > 0;

            if (action.Instructions.Count == 0 && isStartedByPress)
                errors.Add(owner + ": no instructions");

            for (int index = 0; index < action.Instructions.Count; index++)
                ValidateInstruction(action, action.Instructions[index], owner + ", instruction " + index, knownIds, errors);

            ValidateProjectiles(action, owner, errors);
        }

        private void ValidateInstruction(
            CombatActionDefinition action,
            ActionInstructionData instruction,
            string owner,
            CombatCatalogKnownIds knownIds,
            List<string> errors
        )
        {
            if (instruction == null)
            {
                errors.Add(owner + ": instruction is missing");

                return;
            }

            ValidateTrigger(action, instruction.Trigger, owner, errors);
            ValidateEventInstruction(instruction, owner, errors);

            if (instruction.Targeting == null)
                errors.Add(owner + ": targeting is missing");
            _combatTargetingValidator.Validate(instruction.Targeting, owner, errors);

            if (_chargedShots.AreIn(instruction))
                ValidateChargedShotInstruction(action, instruction, owner, knownIds, errors);
            else
                _combatEffectsValidator.ValidateRequired(instruction.Effects, owner, knownIds, errors);
            _combatTargetingValidator.ValidateInstruction(instruction, owner, knownIds, errors);
        }

        private void ValidateChargedShotInstruction(
            CombatActionDefinition action,
            ActionInstructionData instruction,
            string owner,
            CombatCatalogKnownIds knownIds,
            List<string> errors
        )
        {
            if (_actionInputRules.IsCharged(action) == false)
                errors.Add(owner + ": charged shot belongs to an action without charge");

            for (int index = 0; index < instruction.Effects.Count; index++)
            {
                if (instruction.Effects[index] is ChargedShotCombatEffectData shot)
                    _combatEffectsValidator.ValidateChargedShot(shot, index, owner, knownIds, errors);
                else
                    errors.Add(owner + ": charged shot is combined with effect " + index + ", which will never run");
            }
        }

        private void ValidateTrigger(CombatActionDefinition action, ActionTriggerData trigger, string owner, List<string> errors)
        {
            if (trigger == null)
                errors.Add(owner + ": trigger is missing");
            else if (_actionTriggerModules.TryGet(trigger.GetType(), out ActionTriggerModule module))
                module.Validate(trigger, action, owner, errors);
            else
                errors.Add(owner + ": unknown trigger kind");

            ValidateTriggerAfterRelease(action, trigger, owner, errors);
        }

        private void ValidateEventInstruction(ActionInstructionData instruction, string owner, List<string> errors)
        {
            bool isOnEvent = _actionTriggerClock.TryGetEventOf(instruction.Trigger, out _);
            bool launchesProjectiles = _actionProjectiles.CountIn(instruction) > 0;

            if (isOnEvent && launchesProjectiles)
                errors.Add(owner + ": owner cannot predict an event projectile because its event tick is unknown");
        }

        private void ValidateTriggerAfterRelease(CombatActionDefinition action, ActionTriggerData trigger, string owner, List<string> errors)
        {
            bool hasTriggerPhase = _actionTriggerClock.TryGetPhaseOf(trigger, out ActionTriggerPhase triggerPhase);
            bool hasReleasePhase = _actionInputRules.TryGetReleasePhase(action, out ActionTriggerPhase releasePhase);
            bool isChargedAction = _actionInputRules.IsCharged(action);

            if (hasTriggerPhase == false || isChargedAction == false || hasReleasePhase == false)
                return;

            if (triggerPhase < releasePhase)
                errors.Add(owner + ": phase " + triggerPhase + " occurs before release and is absent from a charged action");
        }

        private void ValidateProjectiles(CombatActionDefinition action, string owner, List<string> errors)
        {
            int projectiles = 0;
            bool hasChargedShots = false;
            bool hasOtherProjectiles = false;
            HashSet<uint> launchOffsets = new HashSet<uint>();

            foreach (ActionInstructionData instruction in action.Instructions)
            {
                if (instruction == null)
                    continue;

                int launchesPerFiring = _actionProjectiles.CountIn(instruction);

                if (launchesPerFiring == 0)
                    continue;

                bool isChargedShot = _chargedShots.AreIn(instruction);
                hasChargedShots |= isChargedShot;
                hasOtherProjectiles |= isChargedShot == false;

                int firings = _actionTriggerClock.FiringCountOf(instruction.Trigger, action);
                projectiles += launchesPerFiring * firings;
                launchOffsets.Add(_actionTriggerClock.FirstFiringOffsetOf(instruction.Trigger, action));

                if (firings > 1)
                    errors.Add(owner + ": projectiles are emitted on multiple ticks of one action");
            }

            if (projectiles > ProjectilePredictionKey.MAX_PROJECTILES_PER_ACTION)
                errors.Add(owner + ": projectile count exceeds prediction key capacity");

            if (launchOffsets.Count > 1)
                errors.Add(owner + ": projectiles are emitted on multiple ticks of one action");

            if (hasChargedShots && hasOtherProjectiles)
                errors.Add(owner + ": charged shots and regular projectiles share prediction keys within one action");
        }
    }
}
