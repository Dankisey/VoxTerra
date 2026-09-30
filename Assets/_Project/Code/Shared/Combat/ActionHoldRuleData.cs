using System;
using UnityEngine;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Что делает удержание кнопки действия, пока действие идёт.</summary>
    [Serializable]
    public abstract class ActionHoldRuleData
    {
    }

    /// <summary>Удержание копит заряд: действие стоит в натяжении, пока кнопку держат.</summary>
    /// <remarks>
    /// Заряд заменяет замах: действие начинается в фазе натяжения без срока и выходит из неё
    /// только отпусканием (правила отпускания). Заряд — тики удержания, не больше полного;
    /// на полном заряде натяжение сменяется удержанием, и дальше держать можно сколько угодно.
    /// </remarks>
    [Serializable]
    public sealed class ChargeHoldRuleData : ActionHoldRuleData
    {
        private const float DEFAULT_MOVEMENT_MULTIPLIER = 0.5f;

        [Tooltip("Charge, in held ticks, of the weakest result. The result grows from here to the full charge; below it the charge counts as nothing.")]
        [Min(0)] [SerializeField] private int _minChargeTicks;

        [Tooltip("Charge, in held ticks, of the full result. Holding longer adds nothing.")]
        [Min(0)] [SerializeField] private int _maxChargeTicks;

        [Tooltip("Share of the normal running speed kept while the charge is held.")]
        [Range(0f, 1f)] [SerializeField] private float _movementMultiplier = DEFAULT_MOVEMENT_MULTIPLIER;

        public ChargeHoldRuleData()
        {
        }

        public ChargeHoldRuleData(int minChargeTicks, int maxChargeTicks, float movementMultiplier)
        {
            _minChargeTicks = minChargeTicks;
            _maxChargeTicks = maxChargeTicks;
            _movementMultiplier = movementMultiplier;
        }

        public int MinChargeTicks => _minChargeTicks;
        public int MaxChargeTicks => _maxChargeTicks;
        public float MovementMultiplier => _movementMultiplier;
    }

    /// <summary>Удержание продолжает связку: кончилось это действие — пошло следующее, пока держат.</summary>
    /// <remarks>
    /// По той же логике, что зажатый прыжок повторяется после касания земли. Начать связку
    /// удержанием нельзя: правило работает, только пока действие с ним уже идёт.
    /// </remarks>
    [Serializable]
    public sealed class ContinueComboHoldRuleData : ActionHoldRuleData
    {
    }
}
