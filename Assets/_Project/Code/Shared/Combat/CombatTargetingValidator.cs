using System.Collections.Generic;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Проверяет числа targeting инструкции.</summary>
    /// <remarks>Размер объёма удара мерит <see cref="CombatHitShapeValidator.ValidateStrike"/>: он важен, только когда удар ранит.</remarks>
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

                case TrackedProjectileCombatTargetingData tracked:
                    bool hasValidLead = tracked.Projectile != null && tracked.LeadShare >= 0f
                        && tracked.LeadShare <= 1f && tracked.MaxLeadTicks >= 0;

                    if (hasValidLead == false)
                        errors.Add(owner + ": снаряд упреждения не задан или его доля/срок некорректны");

                    bool hasValidBodyAim = tracked.HeadAimChance >= 0f && tracked.HeadAimChance <= 1f
                        && tracked.AimOffsetShare >= 0f && tracked.AimOffsetShare <= 1f;

                    if (hasValidBodyAim == false)
                        errors.Add(owner + ": шанс выстрела в голову и доля сдвига прицела должны быть от 0 до 1");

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

                case StrikeVolumeCombatTargetingData strike:
                    if (strike.Volume == null)
                        errors.Add(owner + ": объём удара не задан");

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

        private static void ValidateVolume(TargetsInVolumeCombatTargetingData volume, string owner, List<string> errors)
        {
            bool isVolumeMissingOrOverLimit = volume.Volume == null || IsTargetLimitOutOfRange(volume.MaxTargets);

            if (isVolumeMissingOrOverLimit)
                errors.Add(owner + ": volume не задан или max targets вне предела");
            else
                CombatHitShapeValidator.ValidateSize(volume.Volume, owner + " targeting", errors);
        }
    }
}
