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
        [Tooltip("Animation the presentation plays for this strike.")]
        [SerializeField] private CombatAnimationDefinition _animation;
        [Min(0)] [SerializeField] private int _windupTicks;
        [Min(0)] [SerializeField] private int _activeTicks;
        [Min(0)] [SerializeField] private int _recoveryTicks;

        /// <remarks>
        /// Сколько тиков персонаж держит финальную позу удара. Это <b>часть действия</b>,
        /// а не пауза после него: пока фиксация идёт, продолжить связку можно только
        /// в её последних <see cref="ContinueWindowTicks"/> тиках. Разница между этими
        /// двумя числами и есть та обязательная пауза, ради которой поза вообще видна
        /// при спаме.
        /// </remarks>
        [Min(0)] [SerializeField] private int _finishTicks;

        /// <remarks>
        /// Окно продолжения связки, отсчитанное <b>от конца фиксации</b>. Больше самой
        /// фиксации быть не может: иначе следующий удар начинался бы раньше, чем персонаж
        /// вообще пришёл в финальную позу.
        /// </remarks>
        [Min(0)] [SerializeField] private int _continueWindowTicks;
        [SerializeField] private CombatHitShapeDefinition _hitShape;
        [SerializeReference, ReferencePicker] private List<CombatEffectData> _effects = new List<CombatEffectData>();

        /// <summary>Движение, которое отображение показывает на этот удар.</summary>
        public CombatAnimationDefinition Animation => _animation;
        public int WindupTicks => _windupTicks;
        public int ActiveTicks => _activeTicks;
        public int RecoveryTicks => _recoveryTicks;

        /// <summary>Сколько тиков держится финальная поза удара.</summary>
        public int FinishTicks => _finishTicks;

        /// <summary>Сколько последних тиков фиксации принимают продолжение связки.</summary>
        public int ContinueWindowTicks => _continueWindowTicks;

        public CombatHitShapeDefinition HitShape => _hitShape;
        public IReadOnlyList<CombatEffectData> Effects => _effects;

        public CombatActionTiming()
        {
        }

        /// <remarks>
        /// Короткие конструкторы открывают окно продолжения на всю фиксацию: они нужны там,
        /// где правило окна не проверяется вовсе, — в тестах остальных полей.
        /// </remarks>
        public CombatActionTiming(
            CombatAnimationDefinition animation,
            int windupTicks,
            int activeTicks,
            int recoveryTicks,
            int finishTicks,
            params CombatEffectData[] effects)
            : this(animation, windupTicks, activeTicks, recoveryTicks, finishTicks, finishTicks, null, effects)
        {
        }

        public CombatActionTiming(
            CombatAnimationDefinition animation,
            int windupTicks,
            int activeTicks,
            int recoveryTicks,
            int finishTicks,
            CombatHitShapeDefinition hitShape,
            params CombatEffectData[] effects)
            : this(animation, windupTicks, activeTicks, recoveryTicks, finishTicks, finishTicks, hitShape, effects)
        {
        }

        public CombatActionTiming(
            CombatAnimationDefinition animation,
            int windupTicks,
            int activeTicks,
            int recoveryTicks,
            int finishTicks,
            int continueWindowTicks,
            CombatHitShapeDefinition hitShape,
            params CombatEffectData[] effects)
        {
            _animation = animation;
            _windupTicks = windupTicks;
            _activeTicks = activeTicks;
            _recoveryTicks = recoveryTicks;
            _finishTicks = finishTicks;
            _continueWindowTicks = continueWindowTicks;
            _hitShape = hitShape;
            _effects = new List<CombatEffectData>(effects);
        }
    }
}
