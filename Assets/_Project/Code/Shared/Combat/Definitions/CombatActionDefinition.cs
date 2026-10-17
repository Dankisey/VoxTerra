using System.Collections.Generic;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.InputRules;
using SaintsField;
using UnityEngine;

namespace _Project.Code.Shared.Combat.Definitions
{
    /// <summary>Боевое действие: фазы и инструкции, которые срабатывают по ним.</summary>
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

        [Header("Creature")]
        [Tooltip("Whether a creature keeps turning after its target while winding up. Its turn speed is the one of its kind.")]
        [SerializeField] private bool _tracksTargetInWindup;

        [Tooltip("Ticks before the active phase when the course stops following the target and the blow is committed. A step to the side after it escapes the blow.")]
        [Min(0)] [SerializeField] private int _courseLockTicks;

        [Tooltip("Phases in which the performer stands still: no walking and no turning, as with a club stuck in the ground. A push still moves it. Only creatures read it.")]
        [SerializeField] private CombatActionPhaseMask _rootedPhases;

        [Header("Body")]
        [Tooltip("Hit boxes the creature uses instead of its usual ones during a phase of this action, like a head lowered after a heavy blow. Only creatures read them.")]
        [SerializeField] private List<ActionPhaseHitbox> _phaseHitboxes = new List<ActionPhaseHitbox>();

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

        public IReadOnlyList<ActionPhaseHitbox> PhaseHitboxes => _phaseHitboxes;

        /// <summary>Доворачивается ли существо за целью в замахе до фиксации курса.</summary>
        public bool TracksTargetInWindup => _tracksTargetInWindup;

        /// <summary>За сколько тиков до активной фазы курс удара фиксируется.</summary>
        public int CourseLockTicks => _courseLockTicks;
        public CombatActionPhaseMask RootedPhases => _rootedPhases;

        /// <summary>Держит ли действие исполнителя на месте в этой фазе.</summary>
        public bool IsRootedIn(CombatActionPhase phase)
        {
            return CombatActionPhases.Contains(_rootedPhases, phase);
        }

        public bool TryGetPhaseHitbox(CombatActionPhase phase, out ActionPhaseHitbox hitbox)
        {
            foreach (ActionPhaseHitbox candidate in _phaseHitboxes)
            {
                if (candidate != null && candidate.Phase == phase)
                {
                    hitbox = candidate;

                    return true;
                }
            }

            hitbox = null;

            return false;
        }

        /// <summary>Собирает определение в памяти. Для авторинга ассетов и для тестов.</summary>
        /// <remarks>Без правил ввода нажатие начинает действие, а удержание и отпускание ничего не значат.</remarks>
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

        internal void SetWindupTracking(int courseLockTicks)
        {
            _tracksTargetInWindup = true;
            _courseLockTicks = courseLockTicks;
        }

        internal void SetRootedPhases(CombatActionPhaseMask phases)
        {
            _rootedPhases = phases;
        }

        internal void SetPhaseHitboxes(IEnumerable<ActionPhaseHitbox> hitboxes)
        {
            _phaseHitboxes = ListOf(hitboxes);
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
