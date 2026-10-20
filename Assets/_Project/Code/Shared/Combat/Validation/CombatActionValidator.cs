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
    /// <summary>Проверяет боевое действие: фазы, правила ввода и инструкции. Одно правило на удары оружия, выстрел и способности.</summary>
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
                errors.Add(owner + ": длительности фаз не могут быть отрицательными");

            ActionInputRulesValidator.Validate(action, owner, errors);

            // Действие, которое нажатие не начинает, существо включает само: пустое оно — пауза, как растерянность с пустой рукой.
            bool isStartedByPress = action.PressRules.Count > 0;

            if (action.Instructions.Count == 0 && isStartedByPress)
                errors.Add(owner + ": нет ни одной инструкции");

            for (int index = 0; index < action.Instructions.Count; index++)
                ValidateInstruction(action, action.Instructions[index], owner + ", инструкция " + index, knownIds, errors);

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
                errors.Add(owner + ": инструкция потеряна или не задана");

                return;
            }

            ValidateTrigger(action, instruction.Trigger, owner, errors);
            ValidateEventInstruction(instruction, owner, errors);

            if (instruction.Targeting == null)
                errors.Add(owner + ": targeting не задан или потерян");

            CombatTargetingValidator.Validate(instruction.Targeting, owner, errors);

            if (ChargedShots.AreIn(instruction))
                ValidateChargedShotInstruction(action, instruction, owner, knownIds, errors);
            else
                CombatEffectsValidator.ValidateRequired(instruction.Effects, owner, knownIds, errors);

            CombatTargetingValidator.ValidateInstruction(instruction, owner, knownIds, errors);
        }

        /// <remarks>
        /// Выстрел из заряда исполняет своя система целиком, мимо общего выпуска эффектов, поэтому
        /// в его инструкции нет ничего другого: соседний эффект не сработал бы никогда.
        /// </remarks>
        private static void ValidateChargedShotInstruction(
            CombatActionDefinition action,
            ActionInstructionData instruction,
            string owner,
            CombatCatalogKnownIds knownIds,
            List<string> errors
        )
        {
            if (ActionInputRules.IsCharged(action) == false)
                errors.Add(owner + ": выстрел из заряда у действия, которое заряд не копит");

            for (int index = 0; index < instruction.Effects.Count; index++)
            {
                if (instruction.Effects[index] is ChargedShotCombatEffectData shot)
                    CombatEffectsValidator.ValidateChargedShot(shot, index, owner, knownIds, errors);
                else
                    errors.Add(owner + ": рядом с выстрелом из заряда эффект " + index + ", который не сработает никогда");
            }
        }

        /// <remarks>
        /// Момент вне своей фазы не наступит никогда: к нему действие уже в другой фазе или кончилось.
        /// Снаружи это инструкция, которая молча ничего не делает.
        /// </remarks>
        private static void ValidateTrigger(CombatActionDefinition action, ActionTriggerData trigger, string owner, List<string> errors)
        {
            if (trigger == null)
                errors.Add(owner + ": триггер не задан или потерян");
            else if (ActionTriggerModules.Default.TryGet(trigger.GetType(), out ActionTriggerModule module))
                module.Validate(trigger, action, owner, errors);
            else
                errors.Add(owner + ": триггер неизвестного вида");

            ValidateTriggerAfterRelease(action, trigger, owner, errors);
        }

        /// <remarks>
        /// Свои снаряды владелец показывает сразу, по моменту из definition. Когда случится событие,
        /// он не знает, поэтому снаряд по событию остался бы без предсказания — вторым путём снарядов.
        /// </remarks>
        private static void ValidateEventInstruction(ActionInstructionData instruction, string owner, List<string> errors)
        {
            bool isOnEvent = ActionTriggerClock.TryGetEventOf(instruction.Trigger, out _);
            bool launchesProjectiles = ActionProjectiles.CountIn(instruction) > 0;

            if (isOnEvent && launchesProjectiles)
                errors.Add(owner + ": снаряд по событию владелец не предскажет — он не знает, в какой тик событие случится");
        }

        /// <remarks>
        /// У действия с зарядом замах заменён натяжением, и фазы definition идут от отпускания:
        /// всё, что раньше фазы, в которую оно переводит, не наступит никогда.
        /// </remarks>
        private static void ValidateTriggerAfterRelease(CombatActionDefinition action, ActionTriggerData trigger, string owner, List<string> errors)
        {
            bool hasTriggerPhase = ActionTriggerClock.TryGetPhaseOf(trigger, out ActionTriggerPhase triggerPhase);
            bool hasReleasePhase = ActionInputRules.TryGetReleasePhase(action, out ActionTriggerPhase releasePhase);
            bool isChargedAction = ActionInputRules.IsCharged(action);

            if (hasTriggerPhase == false || isChargedAction == false || hasReleasePhase == false)
                return;

            if (triggerPhase < releasePhase)
                errors.Add(owner + ": фаза " + triggerPhase + " лежит до отпускания, у действия с зарядом её нет");
        }

        /// <remarks>
        /// Номер снаряда в ключе предсказания ограничен битами и считается внутри тика: снаряды двух
        /// тиков одного действия получили бы одинаковые ключи, поэтому они вылетают в один тик.
        /// </remarks>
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
                    errors.Add(owner + ": снаряды выпускаются в нескольких тиках одного действия");
            }

            if (projectiles > ProjectilePredictionKey.MAX_PROJECTILES_PER_ACTION)
                errors.Add(owner + ": снарядов больше, чем различает ключ предсказания");

            if (launchOffsets.Count > 1)
                errors.Add(owner + ": снаряды выпускаются в нескольких тиках одного действия");

            // Выстрелы из заряда и обычные снаряды выпускают разные системы, и каждая нумеровала бы
            // свои с нуля: ключи предсказания совпали бы.
            if (hasChargedShots && hasOtherProjectiles)
                errors.Add(owner + ": выстрелы из заряда и обычные снаряды в одном действии делят ключи предсказания");
        }
    }
}
