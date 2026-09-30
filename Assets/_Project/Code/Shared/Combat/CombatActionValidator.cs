using System.Collections.Generic;
using _Project.Code.Shared.Gameplay.Features.Projectile;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Проверяет боевое действие: фазы и инструкции. Одно правило на удары оружия и способности.</summary>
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

            if (instruction.Targeting == null)
                errors.Add(owner + ": targeting не задан или потерян");

            CombatTargetingValidator.Validate(instruction.Targeting, owner, errors);
            CombatEffectsValidator.ValidateRequired(instruction.Effects, owner, knownIds, errors);

            if (instruction.Targeting is StrikeVolumeCombatTargetingData strike)
                CombatHitShapeValidator.ValidateStrike(strike.Volume, instruction.Effects, owner, errors);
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

                default:
                    errors.Add(owner + ": триггер неизвестного вида");
                    break;
            }
        }

        /// <remarks>
        /// Номер снаряда в ключе предсказания ограничен битами, и считается он внутри тика: снаряды
        /// двух разных тиков одного действия получили бы одинаковые ключи. Поэтому снаряды действия
        /// вылетают в один тик и помещаются в ключ.
        /// </remarks>
        private static void ValidateProjectiles(CombatActionDefinition action, string owner, List<string> errors)
        {
            int projectiles = 0;
            HashSet<uint> launchOffsets = new HashSet<uint>();

            foreach (ActionInstructionData instruction in action.Instructions)
            {
                if (instruction == null)
                    continue;

                int launchesPerFiring = ActionProjectiles.CountIn(instruction);

                if (launchesPerFiring == 0)
                    continue;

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
        }
    }
}
