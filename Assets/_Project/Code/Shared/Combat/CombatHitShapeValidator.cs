using System.Collections.Generic;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Проверяет размеры фигуры попадания.</summary>
    public static class CombatHitShapeValidator
    {
        private const float MAX_HALF_ANGLE_DEGREES = 180f;

        /// <remarks>
        /// Фигура проверяется, только если среди эффектов есть урон: фигура без урона
        /// никого не ранит, и её размеры ни на что не влияют.
        /// </remarks>
        public static void Validate(
            CombatHitShapeDefinition hitShape,
            IReadOnlyList<CombatEffectData> effects,
            string owner,
            List<string> errors
        )
        {
            bool isShapeUsedForDamage = HasDamage(effects) && hitShape != null;

            if (isShapeUsedForDamage == false)
                return;

            bool hasInvalidSize = hitShape.Radius <= 0f || hitShape.Height < 0f || hitShape.DamageMultiplier < 0f;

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
