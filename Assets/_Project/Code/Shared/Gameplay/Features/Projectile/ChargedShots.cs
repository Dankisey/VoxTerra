using _Project.Code.Shared.Combat;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    /// <summary>Выстрел из заряда: насколько он быстр и силён и где он лежит в инструкциях.</summary>
    /// <remarks>Одинаково у сервера и у владельца: обе стороны считают стрелу по одной формуле.</remarks>
    public static class ChargedShots
    {
        /// <param name="charge">Сила заряда от слабейшей (0) до полной (1), см. <see cref="ActionCharge.Fraction"/>.</param>
        public static float SpeedOf(ChargedShotCombatEffectData shot, float charge)
        {
            if (shot == null)
                return 0f;

            return math.lerp(shot.MinSpeed, shot.MaxSpeed, charge);
        }

        public static float DamageMultiplierOf(ChargedShotCombatEffectData shot, float charge)
        {
            if (shot == null)
                return 0f;

            return math.lerp(shot.MinDamageMultiplier, shot.MaxDamageMultiplier, charge);
        }

        /// <summary>Сила заряда, с которым отпустили это действие.</summary>
        public static float ChargeAtRelease(CombatActionDefinition definition, CombatActionState action)
        {
            ChargeHoldRuleData charge = ActionInputRules.ChargeOf(definition);
            uint chargeTicks = ActionCharge.TicksAtRelease(charge, action);

            return ActionCharge.Fraction(charge, chargeTicks);
        }

        /// <summary>Выпускает ли инструкция выстрелы из заряда.</summary>
        /// <remarks>
        /// Такую инструкцию целиком исполняет <c>LaunchChargedShotsSystem</c>, а не общий выпуск
        /// эффектов: валидатор держит выстрел из заряда в инструкции одного, без других эффектов.
        /// </remarks>
        public static bool AreIn(ActionInstructionData instruction)
        {
            if (instruction == null)
                return false;

            foreach (CombatEffectData effect in instruction.Effects)
            {
                if (effect is ChargedShotCombatEffectData)
                    return true;
            }

            return false;
        }

        /// <remarks>Выстрел без снаряда сервер пропускает, не заводя под него номера, — владелец тоже.</remarks>
        public static bool IsLaunch(CombatEffectData effect)
        {
            return effect is ChargedShotCombatEffectData shot && shot.Projectile != null;
        }
    }
}
