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
    public static class CombatActionValidator
    {
        public static void Validate(CombatActionDefinition action, string owner, CombatCatalogKnownIds knownIds, List<string> errors)
        {
            if (action == null)
                return;

            bool hasNegativePhase = action.WindupTicks < 0
                || action.ActiveTicks < 0
                || action.RecoveryTicks < 0
                || action.FinishTicks < 0;

            if (hasNegativePhase)
                errors.Add(owner + ": phase durations cannot be negative");

            ActionInputRulesValidator.Validate(action, owner, errors);

            bool isStartedByPress = action.PressRules.Count > 0;

            if (action.Instructions.Count == 0 && isStartedByPress)
                errors.Add(owner + ": no instructions");

            for (int index = 0; index < action.Instructions.Count; index++)
                ValidateInstruction(action, action.Instructions[index], owner + ", instruction " + index, knownIds, errors);

            ValidateProjectiles(action, owner, errors);
        }

        private static void ValidateInstruction(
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

            CombatTargetingValidator.Validate(instruction.Targeting, owner, errors);

            if (ChargedShots.AreIn(instruction))
                ValidateChargedShotInstruction(action, instruction, owner, knownIds, errors);
            else
                CombatEffectsValidator.ValidateRequired(instruction.Effects, owner, knownIds, errors);

            CombatTargetingValidator.ValidateInstruction(instruction, owner, knownIds, errors);
        }

        private static void ValidateChargedShotInstruction(
            CombatActionDefinition action,
            ActionInstructionData instruction,
            string owner,
            CombatCatalogKnownIds knownIds,
            List<string> errors
        )
        {
            if (ActionInputRules.IsCharged(action) == false)
                errors.Add(owner + ": charged shot belongs to an action without charge");

            for (int index = 0; index < instruction.Effects.Count; index++)
            {
                if (instruction.Effects[index] is ChargedShotCombatEffectData shot)
                    CombatEffectsValidator.ValidateChargedShot(shot, index, owner, knownIds, errors);
                else
                    errors.Add(owner + ": charged shot is combined with effect " + index + ", which will never run");
            }
        }

        private static void ValidateTrigger(CombatActionDefinition action, ActionTriggerData trigger, string owner, List<string> errors)
        {
            if (trigger == null)
                errors.Add(owner + ": trigger is missing");
            else if (ActionTriggerModules.Default.TryGet(trigger.GetType(), out ActionTriggerModule module))
                module.Validate(trigger, action, owner, errors);
            else
                errors.Add(owner + ": unknown trigger kind");

            ValidateTriggerAfterRelease(action, trigger, owner, errors);
        }

        private static void ValidateEventInstruction(ActionInstructionData instruction, string owner, List<string> errors)
        {
            bool isOnEvent = ActionTriggerClock.TryGetEventOf(instruction.Trigger, out _);
            bool launchesProjectiles = ActionProjectiles.CountIn(instruction) > 0;

            if (isOnEvent && launchesProjectiles)
                errors.Add(owner + ": owner cannot predict an event projectile because its event tick is unknown");
        }

        private static void ValidateTriggerAfterRelease(CombatActionDefinition action, ActionTriggerData trigger, string owner, List<string> errors)
        {
            bool hasTriggerPhase = ActionTriggerClock.TryGetPhaseOf(trigger, out ActionTriggerPhase triggerPhase);
            bool hasReleasePhase = ActionInputRules.TryGetReleasePhase(action, out ActionTriggerPhase releasePhase);
            bool isChargedAction = ActionInputRules.IsCharged(action);

            if (hasTriggerPhase == false || isChargedAction == false || hasReleasePhase == false)
                return;

            if (triggerPhase < releasePhase)
                errors.Add(owner + ": phase " + triggerPhase + " occurs before release and is absent from a charged action");
        }

        private static void ValidateProjectiles(CombatActionDefinition action, string owner, List<string> errors)
        {
            int projectiles = 0;
            bool hasChargedShots = false;
            bool hasOtherProjectiles = false;
            HashSet<uint> launchOffsets = new HashSet<uint>();

            foreach (ActionInstructionData instruction in action.Instructions)
            {
                if (instruction == null)
                    continue;

                int launchesPerFiring = ActionProjectiles.CountIn(instruction);

                if (launchesPerFiring == 0)
                    continue;

                bool isChargedShot = ChargedShots.AreIn(instruction);
                hasChargedShots |= isChargedShot;
                hasOtherProjectiles |= isChargedShot == false;

                int firings = ActionTriggerClock.FiringCountOf(instruction.Trigger, action);
                projectiles += launchesPerFiring * firings;
                launchOffsets.Add(ActionTriggerClock.FirstFiringOffsetOf(instruction.Trigger, action));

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
