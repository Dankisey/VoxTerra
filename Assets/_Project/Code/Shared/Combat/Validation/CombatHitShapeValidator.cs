using System.Collections.Generic;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Targeting;

namespace _Project.Code.Shared.Combat.Validation
{
    public static class CombatHitShapeValidator
    {
        private const float MAX_HALF_ANGLE_DEGREES = 180f;

        /// <remarks>
        /// Фигура удара проверяется, только если среди эффектов есть урон: фигура без урона
        /// никого не ранит, и её размеры ни на что не влияют.
        /// </remarks>
        public static void ValidateStrike(
            CombatHitShapeDefinition hitShape,
            IReadOnlyList<CombatEffectData> effects,
            string owner,
            List<string> errors
        )
        {
            bool isShapeUsedForDamage = HasDamage(effects) && hitShape != null;

            if (isShapeUsedForDamage)
                ValidateSize(hitShape, owner, errors);
        }

        /// <remarks>
        /// Без оглядки на эффекты: объём targeting выбирает цели для любых эффектов, и объём
        /// нулевого размера молча не найдёт никого — ни для урона, ни для толчка или метки.
        /// </remarks>
        public static void ValidateSize(CombatHitShapeDefinition hitShape, string owner, List<string> errors)
        {
            bool isBox = hitShape.Type == CombatHitShapeType.YawBox;
            bool hasInvalidBox = hitShape.BoxSize.x <= 0f || hitShape.BoxSize.y <= 0f || hitShape.BoxSize.z <= 0f;
            bool hasInvalidVolume = isBox ? hasInvalidBox : hitShape.Radius <= 0f || hitShape.Height < 0f;
            bool hasInvalidSize = hasInvalidVolume || hitShape.DamageMultiplier < 0f;

            if (hasInvalidSize)
                errors.Add(owner + ": неверные размеры или множитель фигуры попадания");

            bool isSector = hitShape.Type == CombatHitShapeType.YawSector;
            bool hasInvalidAngle = hitShape.HalfAngleDegrees <= 0f || hitShape.HalfAngleDegrees > MAX_HALF_ANGLE_DEGREES;

            if (isSector && hasInvalidAngle)
                errors.Add(owner + ": неверный угол сектора попадания");
        }

        private static bool HasDamage(IReadOnlyList<CombatEffectData> effects)
        {
            foreach (CombatEffectData effect in effects)
            {
                if (effect is DamageCombatEffectData)
                    return true;
            }

            return false;
        }
    }
}
