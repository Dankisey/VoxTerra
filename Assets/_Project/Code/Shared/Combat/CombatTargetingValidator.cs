using System;
using System.Collections.Generic;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Проверяет числа targeting способности.</summary>
    public static class CombatTargetingValidator
    {
        private const int MIN_TARGETS = 1;

        public static void Validate(CombatTargetingData targeting, string owner, List<string> errors)
        {
            switch (targeting)
            {
                case null:
                case SelfCombatTargetingData _:
                    break;

                case AimPointCombatTargetingData aimPoint:
                    if (aimPoint.MaxDistance <= 0f)
                        errors.Add(owner + ": aim distance должен быть положительным");

                    break;

                case PointFromAimCombatTargetingData pointFromAim:
                    if (pointFromAim.MaxDistance <= 0f)
                        errors.Add(owner + ": aim distance должен быть положительным");

                    break;

                case DirectionCombatTargetingData direction:
                    if (direction.Distance <= 0f)
                        errors.Add(owner + ": direction distance должен быть положительным");

                    break;

                case RadialAroundSelfCombatTargetingData radial:
                    ValidateRadial(radial, owner, errors);
                    break;

                case TargetsInVolumeCombatTargetingData volume:
                    ValidateVolume(volume, owner, errors);
                    break;

                case AimedTargetCombatTargetingData aimedTarget:
                    if (aimedTarget.MaxDistance <= 0f)
                        errors.Add(owner + ": aimed target distance должен быть положительным");

                    break;

                default:
                    errors.Add(owner + ": targeting неизвестного типа");
                    break;
            }
        }

        public static bool IsTargetLimitOutOfRange(int maxTargets)
        {
            return maxTargets < MIN_TARGETS || maxTargets > CombatRuntimeLimits.TARGET_CAPACITY;
        }

        private static void ValidateRadial(RadialAroundSelfCombatTargetingData radial, string owner, List<string> errors)
        {
            bool hasInvalidNumbers = radial.Radius <= 0f || IsTargetLimitOutOfRange(radial.MaxTargets);

            if (hasInvalidNumbers)
                errors.Add(owner + ": неверные radius или max targets");
        }

        /// <remarks>
        /// Фигуру объёма валидатор фигур на деле пропускает: он проверяет размеры, только если
        /// среди эффектов есть урон, а здесь ему отдают пустой список. Вызов оставлен как был,
        /// чтобы не менять поведение проверки молча.
        /// </remarks>
        private static void ValidateVolume(TargetsInVolumeCombatTargetingData volume, string owner, List<string> errors)
        {
            bool isVolumeMissingOrOverLimit = volume.Volume == null || IsTargetLimitOutOfRange(volume.MaxTargets);

            if (isVolumeMissingOrOverLimit)
                errors.Add(owner + ": volume не задан или max targets вне предела");
            else
                CombatHitShapeValidator.Validate(volume.Volume, Array.Empty<CombatEffectData>(), owner + " targeting", errors);
        }
    }
}
