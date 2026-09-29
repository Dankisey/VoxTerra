using System.Collections.Generic;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Проверяет оружие по его виду: связку ударов у ближнего боя, натяжение и стрелу у лука.</summary>
    public static class CombatWeaponValidator
    {
        private const float MAX_MOVEMENT_MULTIPLIER = 1f;

        public static void Validate(WeaponDefinition weapon, CombatCatalogKnownIds knownIds, List<string> errors)
        {
            if (weapon == null)
                return;

            switch (weapon)
            {
                case BowWeaponDefinition bow:
                    ValidateBow(bow, knownIds, errors);
                    break;

                case MeleeWeaponDefinition melee:
                    ValidateMelee(melee, knownIds, errors);
                    break;

                default:
                    errors.Add("Оружие " + weapon.Id + ": неизвестный вид оружия");
                    break;
            }
        }

        private static void ValidateMelee(MeleeWeaponDefinition melee, CombatCatalogKnownIds knownIds, List<string> errors)
        {
            if (melee.Actions.Count == 0)
                errors.Add("Оружие " + melee.Id + ": нет базовых действий");

            for (int i = 0; i < melee.Actions.Count; i++)
            {
                CombatActionTiming strike = melee.Actions[i];

                if (strike == null)
                {
                    errors.Add("Оружие " + melee.Id + ": пустое действие " + i);

                    continue;
                }

                ValidateStrike(strike, i, melee.Id, knownIds, errors);
            }
        }

        private static void ValidateStrike(
            CombatActionTiming strike,
            int index,
            ushort weaponId,
            CombatCatalogKnownIds knownIds,
            List<string> errors
        )
        {
            bool hasInvalidPhases = strike.WindupTicks < 0
                || strike.ActiveTicks <= 0
                || strike.RecoveryTicks < 0
                || strike.FinishTicks < 0;

            if (hasInvalidPhases)
                errors.Add("Оружие " + weaponId + ": неверные фазы действия " + index);

            // Окно шире фиксации означало бы следующий удар раньше, чем персонаж пришёл
            // в финальную позу, — то есть невидимую фиксацию, ради которой её и завели.
            bool isContinueWindowOutsideFinish = strike.ContinueWindowTicks < 0 || strike.ContinueWindowTicks > strike.FinishTicks;

            if (isContinueWindowOutsideFinish)
                errors.Add("Оружие " + weaponId + ": окно продолжения вне фиксации в действии " + index);

            string owner = "Оружие " + weaponId + ", действие " + index;

            CombatHitShapeValidator.ValidateStrike(strike.HitShape, strike.Effects, owner, errors);
            CombatEffectsValidator.ValidateRequired(strike.Effects, owner, knownIds, errors);
            CombatEffectsValidator.RejectParry(strike.Effects, owner, errors);
        }

        private static void ValidateBow(BowWeaponDefinition bow, CombatCatalogKnownIds knownIds, List<string> errors)
        {
            string owner = "Оружие " + bow.Id;

            bool hasInvalidTicks = bow.MinDrawTicks < 0
                || bow.MaxDrawTicks < bow.MinDrawTicks
                || bow.ReleaseTicks < 0
                || bow.RecoveryTicks < 0;

            if (hasInvalidTicks)
                errors.Add(owner + ": неверные тики натяжения или выпуска");

            bool hasInvalidCurves = bow.MovementMultiplier < 0f
                || bow.MovementMultiplier > MAX_MOVEMENT_MULTIPLIER
                || bow.MinSpeed < 0f
                || bow.MaxSpeed < bow.MinSpeed
                || bow.MinDamageMultiplier < 0f
                || bow.MaxDamageMultiplier < bow.MinDamageMultiplier;

            if (hasInvalidCurves)
                errors.Add(owner + ": неверные кривые скорости или урона лука");

            CombatEffectsValidator.ValidateReference(bow.Projectile, "снаряд", owner, knownIds.Projectiles, errors);
        }
    }
}
