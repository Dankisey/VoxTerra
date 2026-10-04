using System.Collections.Generic;
using SaintsField;
using UnityEngine;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Боевое действие: фазы и инструкции, которые срабатывают по ним.</summary>
    /// <remarks>
    /// <b>Удар оружия и способность — одно и то же.</b> У обоих есть замах, активная фаза и отход,
    /// а что действие делает, решают инструкции: когда сработать, кого взять, какие эффекты
    /// выпустить. Способность только добавляет сверху откат и заряды (<see cref="AbilityDefinition"/>),
    /// удар оружия — место в связке (<see cref="ComboStrike"/>).
    ///
    /// <b>Кнопка управляет действием тремя списками правил</b> — на нажатие, удержание и отпускание.
    /// По умолчанию нажатие начинает действие, а удержание и отпускание ничего не значат. С правилом
    /// «копить заряд» замах заменяется натяжением без срока, и выводят из него правила отпускания.
    ///
    /// <b>Ноль у фазы — «фазы нет», но замах, активная фаза и отход всё равно занимают тик:</b>
    /// фаза начинается со следующего тика после конца предыдущей, и машина фаз не умеет её пропустить.
    /// Инструкция к фазе с нулём тиков не привязывается, это ловит валидатор. Фиксации с нулём
    /// нет вовсе: действие кончается отходом.
    /// </remarks>
    [CreateAssetMenu(fileName = "CombatAction", menuName = "CubePG/Combat/Combat Action")]
    public class CombatActionDefinition : CombatDefinition
    {
        private const int DEFAULT_WINDUP_TICKS = 3;
        private const int DEFAULT_ACTIVE_TICKS = 1;
        private const int DEFAULT_RECOVERY_TICKS = 6;

        [Header("Phases")]
        [Tooltip("Ticks of wind up before the action does anything. Reads as the intent to act.")]
        [Min(0)] [SerializeField] private int _windupTicks = DEFAULT_WINDUP_TICKS;

        [Tooltip("Ticks of the active phase: the moment the action usually hits. Short: impact comes from the contrast of speeds, not from a long swing.")]
        [Min(0)] [SerializeField] private int _activeTicks = DEFAULT_ACTIVE_TICKS;

        [Tooltip("Ticks of recovery after the active phase, before the character can act again.")]
        [Min(0)] [SerializeField] private int _recoveryTicks = DEFAULT_RECOVERY_TICKS;

        [Tooltip("Ticks the character holds the final pose after recovery. Part of the action, not a pause after it: this is what sells the weight. Zero means the action ends with its recovery.")]
        [Min(0)] [SerializeField] private int _finishTicks;

        [Header("Input")]
        [Tooltip("What pressing the button does. Without Start Action a press does not start this action at all.")]
        [SerializeReference, ReferencePicker] private List<ActionPressRuleData> _pressRules = new List<ActionPressRuleData> { new StartActionPressRuleData() };

        [Tooltip("What holding the button does while the action goes on: charge it, or go on with the combo.")]
        [SerializeReference, ReferencePicker] private List<ActionHoldRuleData> _holdRules = new List<ActionHoldRuleData>();

        [Tooltip("What letting the button go does while the action charges: go to a phase, or cancel a charge that is too weak.")]
        [SerializeReference, ReferencePicker] private List<ActionReleaseRuleData> _releaseRules = new List<ActionReleaseRuleData>();

        [Header("Water")]
        [Tooltip("Whether a swimmer can start this action. Strikes and shots can; a dash and most abilities cannot.")]
        [SerializeField] private bool _isUsableInWater;

        [Header("Instructions")]
        [Tooltip("What the action does and when. Each instruction fires at its own moment, picks its own targets and applies its own effects.")]
        [SerializeField] private List<ActionInstructionData> _instructions = new List<ActionInstructionData>();

        public int WindupTicks => _windupTicks;
        public int ActiveTicks => _activeTicks;
        public int RecoveryTicks => _recoveryTicks;

        /// <summary>Сколько тиков держится финальная поза; ноль — действие кончается отходом.</summary>
        public int FinishTicks => _finishTicks;

        public IReadOnlyList<ActionPressRuleData> PressRules => _pressRules;
        public IReadOnlyList<ActionHoldRuleData> HoldRules => _holdRules;
        public IReadOnlyList<ActionReleaseRuleData> ReleaseRules => _releaseRules;

        public IReadOnlyList<ActionInstructionData> Instructions => _instructions;

        /// <summary>Может ли пловец начать это действие.</summary>
        public bool IsUsableInWater => _isUsableInWater;

        /// <summary>Собирает определение в памяти. Для авторинга ассетов и для тестов.</summary>
        /// <remarks>
        /// Фазы и правила ввода задаются цепочкой <c>With…</c> (<see cref="CombatActionDefinitionExtensions"/>);
        /// без неё нажатие начинает действие, а удержание и отпускание ничего не значат.
        /// </remarks>
        public static CombatActionDefinition Create(ushort id, params ActionInstructionData[] instructions)
        {
            CombatActionDefinition definition = CreateInstance<CombatActionDefinition>();
            definition.SetId(id);
            definition.SetInstructions(instructions);

            return definition;
        }

        internal void SetWindupTicks(int windupTicks)
        {
            _windupTicks = windupTicks;
        }

        internal void SetActiveTicks(int activeTicks)
        {
            _activeTicks = activeTicks;
        }

        internal void SetRecoveryTicks(int recoveryTicks)
        {
            _recoveryTicks = recoveryTicks;
        }

        internal void SetFinishTicks(int finishTicks)
        {
            _finishTicks = finishTicks;
        }

        internal void SetPressRules(IEnumerable<ActionPressRuleData> rules)
        {
            _pressRules = ListOf(rules);
        }

        internal void SetHoldRules(IEnumerable<ActionHoldRuleData> rules)
        {
            _holdRules = ListOf(rules);
        }

        internal void SetReleaseRules(IEnumerable<ActionReleaseRuleData> rules)
        {
            _releaseRules = ListOf(rules);
        }

        internal void SetUsableInWater(bool isUsableInWater)
        {
            _isUsableInWater = isUsableInWater;
        }

        internal void SetInstructions(IEnumerable<ActionInstructionData> instructions)
        {
            _instructions = ListOf(instructions);
        }

        private static List<T> ListOf<T>(IEnumerable<T> items)
        {
            return items == null ? new List<T>() : new List<T>(items);
        }
    }
}
