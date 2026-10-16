using System;
using _Project.Code.Shared.Combat.Definitions;
using UnityEngine;

namespace _Project.Code.Shared.Combat.Actions
{
    /// <summary>Один удар связки: боевое действие и окно, в котором за ним можно продолжить.</summary>
    /// <remarks>
    /// Окно живёт здесь, а не в действии: это правило связки, а не удара. Тот же удар в другой
    /// связке может ждать продолжения дольше или не ждать вовсе.
    /// </remarks>
    [Serializable]
    public sealed class ComboStrike
    {
        [Tooltip("The combat action this strike plays: its phases, its hit volume and its effects.")]
        [SerializeField] private CombatActionDefinition _action;

        [Tooltip("How many of the last hold ticks accept the next strike of the combo. Never longer than the hold itself, or the pose is never seen.")]
        [Min(0)] [SerializeField] private int _continueWindowTicks;

        public ComboStrike()
        {
        }

        public ComboStrike(CombatActionDefinition action, int continueWindowTicks)
        {
            _action = action;
            _continueWindowTicks = continueWindowTicks;
        }

        public CombatActionDefinition Action => _action;

        /// <summary>Сколько последних тиков фиксации принимают продолжение связки.</summary>
        /// <remarks>
        /// Отсчитывается от конца фиксации и не длиннее её. Разница между фиксацией и окном —
        /// обязательная пауза, ради которой финальная поза видна даже при спаме.
        /// </remarks>
        public int ContinueWindowTicks => _continueWindowTicks;
    }
}
