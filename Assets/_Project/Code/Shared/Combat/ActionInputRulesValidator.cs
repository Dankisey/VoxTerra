using System.Collections.Generic;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Проверяет правила нажатия, удержания и отпускания боевого действия.</summary>
    /// <remarks>
    /// Ловит правила, которые молча ничего не сделают: отпускание у действия без заряда, заряд,
    /// из которого не выводит ни одно отпускание, удержание, означающее сразу два дела.
    /// </remarks>
    public static class ActionInputRulesValidator
    {
        private const float MAX_MOVEMENT_MULTIPLIER = 1f;

        public static void Validate(CombatActionDefinition action, string owner, List<string> errors)
        {
            ValidatePressRules(action.PressRules, owner, errors);
            ValidateHoldRules(action.HoldRules, owner, errors);
            ValidateReleaseRules(action, owner, errors);
        }

        private static void ValidatePressRules(IReadOnlyList<ActionPressRuleData> rules, string owner, List<string> errors)
        {
            for (int index = 0; index < rules.Count; index++)
            {
                switch (rules[index])
                {
                    case null:
                        errors.Add(owner + ": правило нажатия " + index + " потеряно или не задано");
                        break;

                    case StartActionPressRuleData _:
                        break;

                    default:
                        errors.Add(owner + ": правило нажатия " + index + " неизвестного вида");
                        break;
                }
            }
        }

        /// <remarks>
        /// Заряд и продолжение связки вместе означали бы, что одно и то же удержание и натягивает,
        /// и бьёт следующим ударом.
        /// </remarks>
        private static void ValidateHoldRules(IReadOnlyList<ActionHoldRuleData> rules, string owner, List<string> errors)
        {
            int charges = 0;
            int comboContinues = 0;

            for (int index = 0; index < rules.Count; index++)
            {
                switch (rules[index])
                {
                    case null:
                        errors.Add(owner + ": правило удержания " + index + " потеряно или не задано");
                        break;

                    case ChargeHoldRuleData charge:
                        charges++;
                        ValidateCharge(charge, index, owner, errors);
                        break;

                    case ContinueComboHoldRuleData _:
                        comboContinues++;
                        break;

                    default:
                        errors.Add(owner + ": правило удержания " + index + " неизвестного вида");
                        break;
                }
            }

            if (charges > 1)
                errors.Add(owner + ": заряд задан больше одного раза");

            if (charges > 0 && comboContinues > 0)
                errors.Add(owner + ": удержание не может и копить заряд, и продолжать связку");
        }

        private static void ValidateCharge(ChargeHoldRuleData charge, int index, string owner, List<string> errors)
        {
            bool hasInvalidTicks = charge.MinChargeTicks < 0 || charge.MaxChargeTicks < charge.MinChargeTicks;

            if (hasInvalidTicks)
                errors.Add(owner + ": неверные тики заряда в правиле удержания " + index);

            bool hasInvalidMovement = charge.MovementMultiplier < 0f || charge.MovementMultiplier > MAX_MOVEMENT_MULTIPLIER;

            if (hasInvalidMovement)
                errors.Add(owner + ": доля скорости при заряде вне 0..1 в правиле удержания " + index);
        }

        private static void ValidateReleaseRules(CombatActionDefinition action, string owner, List<string> errors)
        {
            IReadOnlyList<ActionReleaseRuleData> rules = action.ReleaseRules;
            bool isCharged = ActionInputRules.IsCharged(action);

            if (isCharged == false && rules.Count > 0)
                errors.Add(owner + ": правила отпускания у действия, которое заряд не копит, не сработают никогда");

            for (int index = 0; index < rules.Count; index++)
            {
                switch (rules[index])
                {
                    case null:
                        errors.Add(owner + ": правило отпускания " + index + " потеряно или не задано");
                        break;

                    case GoToPhaseReleaseRuleData goToPhase:
                        ValidateReleasePhase(action, goToPhase.Phase, owner, errors);
                        break;

                    case CancelBelowChargeReleaseRuleData cancel:
                        if (cancel.MinChargeTicks < 0)
                            errors.Add(owner + ": порог отмены по заряду не может быть отрицательным");

                        break;

                    default:
                        errors.Add(owner + ": правило отпускания " + index + " неизвестного вида");
                        break;
                }
            }

            bool hasReleasePhase = ActionInputRules.TryGetReleasePhase(action, out _);

            if (isCharged && hasReleasePhase == false)
                errors.Add(owner + ": действие с зарядом никуда не переходит по отпусканию и кончится ничем");
        }

        /// <remarks>Замах у действия с зарядом — само натяжение, вернуться в него отпусканием нельзя.</remarks>
        private static void ValidateReleasePhase(CombatActionDefinition action, ActionTriggerPhase phase, string owner, List<string> errors)
        {
            if (phase == ActionTriggerPhase.Windup)
                errors.Add(owner + ": отпускание не может вернуть действие в замах: его заменяет заряд");
            else if (CombatActionTimeline.HasPhase(action, phase) == false)
                errors.Add(owner + ": отпускание переводит в фазу " + phase + ", которой у действия нет");
        }
    }
}
