using System;
using System.Collections.Generic;
using _Project.Code.Shared.Gameplay.Features.Projectile;

namespace _Project.Code.Shared.Combat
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

            if (action.Instructions.Count == 0)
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

            if (instruction.Targeting is TrackedProjectileCombatTargetingData tracked)
                ValidateTrackedProjectile(instruction, tracked, owner, knownIds, errors);

            if (ChargedShots.AreIn(instruction))
                ValidateChargedShotInstruction(action, instruction, owner, knownIds, errors);
            else
                CombatEffectsValidator.ValidateRequired(instruction.Effects, owner, knownIds, errors);

            if (instruction.Targeting is StrikeVolumeCombatTargetingData strike)
                CombatHitShapeValidator.ValidateStrike(strike.Volume, instruction.Effects, owner, errors);
        }

        private static void ValidateTrackedProjectile(ActionInstructionData instruction, TrackedProjectileCombatTargetingData tracked, string owner, CombatCatalogKnownIds knownIds, List<string> errors)
        {
            ushort projectileId = CombatDefinition.IdOf(tracked.Projectile);
            bool hasMatchingEffect = false;

            foreach (CombatEffectData effect in instruction.Effects)
            {
                if (effect is SpawnProjectileCombatEffectData spawn && spawn.Projectile == tracked.Projectile)
                    hasMatchingEffect = true;
            }

            if (knownIds.Projectiles.Contains(projectileId) == false || hasMatchingEffect == false)
                errors.Add(owner + ": упреждение должно использовать тот же снаряд каталога, что выпускает инструкция");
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
            switch (trigger)
            {
                case null:
                    errors.Add(owner + ": триггер не задан или потерян");
                    break;

                case PhaseDelayActionTriggerData atDelay:
                    if (CombatActionTimeline.HasPhase(action, atDelay.Phase) == false)
                        errors.Add(owner + ": фазы " + atDelay.Phase + " у действия нет, срабатывать не в чем");
                    else if (ActionTriggerClock.IsInsideItsPhase(atDelay, action) == false)
                        errors.Add(owner + ": задержка выводит срабатывание за конец фазы " + atDelay.Phase);

                    break;

                case WholePhaseActionTriggerData wholePhase:
                    if (CombatActionTimeline.HasPhase(action, wholePhase.Phase) == false)
                        errors.Add(owner + ": фазы " + wholePhase.Phase + " у действия нет, срабатывать не в чем");

                    break;

                case EventActionTriggerData onEvent:
                    if (Enum.IsDefined(typeof(ActionEvent), onEvent.Event) == false)
                        errors.Add(owner + ": событие " + onEvent.Event + " неизвестного вида");

                    break;

                default:
                    errors.Add(owner + ": триггер неизвестного вида");
                    break;
            }

            ValidateTriggerAfterRelease(action, trigger, owner, errors);
        }

        /// <remarks>
        /// Свои снаряды владелец показывает сразу, по моменту из definition. Когда случится событие,
        /// он не знает, поэтому снаряд по событию остался бы без предсказания — вторым путём снарядов.
        /// </remarks>
        private static void ValidateEventInstruction(ActionInstructionData instruction, string owner, List<string> errors)
        {
            bool isOnEvent = instruction.Trigger is EventActionTriggerData;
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
        /// Номер снаряда в ключе предсказания ограничен битами, и считается он внутри тика: снаряды
        /// двух разных тиков одного действия получили бы одинаковые ключи. Поэтому снаряды действия
        /// вылетают в один тик и помещаются в ключ.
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
