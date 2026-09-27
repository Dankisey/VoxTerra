using System;
using System.Collections.Generic;
using SaintsField;
using UnityEngine;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Фазы базового действия оружия. Все длительности хранятся в тиках.</summary>
    [Serializable]
    public sealed class CombatActionTiming
    {
        [Tooltip("Ticks of wind up before the strike can hit anything. Reads as the intent to attack.")]
        [Min(0)] [SerializeField] private int _windupTicks;

        [Tooltip("Ticks during which the strike actually hits. Short: impact comes from the contrast of speeds, not from a long swing.")]
        [Min(0)] [SerializeField] private int _activeTicks;

        [Tooltip("Ticks of recovery that brake the blade after the cut.")]
        [Min(0)] [SerializeField] private int _recoveryTicks;

        [Tooltip("Ticks the character holds the final pose. Part of the action, not a pause after it: this is what sells the weight.")]
        [Min(0)] [SerializeField] private int _finishTicks;

        [Tooltip("How many of the last hold ticks accept the next strike of the combo. Never longer than the hold itself, or the pose is never seen.")]
        [Min(0)] [SerializeField] private int _continueWindowTicks;

        [Tooltip("Volume this strike hits through. Its reach must match how far the blade actually travels.")]
        [SerializeField] private CombatHitShapeDefinition _hitShape;

        [SerializeReference, ReferencePicker] private List<CombatEffectData> _effects = new List<CombatEffectData>();

        public CombatActionTiming()
        {
        }

        /// <remarks>
        /// Короткие конструкторы открывают окно продолжения на всю фиксацию: они нужны там,
        /// где правило окна не проверяется вовсе, — в тестах остальных полей.
        /// </remarks>
        public CombatActionTiming(
            int windupTicks,
            int activeTicks,
            int recoveryTicks,
            int finishTicks,
            params CombatEffectData[] effects
        )
            : this(windupTicks, activeTicks, recoveryTicks, finishTicks, finishTicks, null, effects)
        {
        }

        public CombatActionTiming(
            int windupTicks,
            int activeTicks,
            int recoveryTicks,
            int finishTicks,
            CombatHitShapeDefinition hitShape,
            params CombatEffectData[] effects
        )
            : this(windupTicks, activeTicks, recoveryTicks, finishTicks, finishTicks, hitShape, effects)
        {
        }

        public CombatActionTiming(
            int windupTicks,
            int activeTicks,
            int recoveryTicks,
            int finishTicks,
            int continueWindowTicks,
            CombatHitShapeDefinition hitShape,
            params CombatEffectData[] effects
        )
        {
            _windupTicks = windupTicks;
            _activeTicks = activeTicks;
            _recoveryTicks = recoveryTicks;
            _finishTicks = finishTicks;
            _continueWindowTicks = continueWindowTicks;
            _hitShape = hitShape;
            _effects = new List<CombatEffectData>(effects);
        }

        public int WindupTicks => _windupTicks;
        public int ActiveTicks => _activeTicks;
        public int RecoveryTicks => _recoveryTicks;

        /// <summary>Сколько тиков держится финальная поза удара — часть действия, а не пауза после него.</summary>
        public int FinishTicks => _finishTicks;

        /// <summary>Сколько последних тиков фиксации принимают продолжение связки.</summary>
        /// <remarks>
        /// Отсчитывается от конца фиксации и не длиннее её. Разница между фиксацией и окном —
        /// обязательная пауза, ради которой финальная поза видна даже при спаме.
        /// </remarks>
        public int ContinueWindowTicks => _continueWindowTicks;

        public CombatHitShapeDefinition HitShape => _hitShape;
        public IReadOnlyList<CombatEffectData> Effects => _effects;
    }
}
