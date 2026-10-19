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

        [Tooltip("Phases in which the creature keeps walking after its target while acting, like a spinning tornado. Only creatures read it.")]
        [SerializeField] private CombatActionPhaseMask _chasePhases;

        [Tooltip("Share of its usual speed the creature walks after its target in the chase phases. Above one it runs faster than it walks.")]
        [Min(0f)] [SerializeField] private float _chaseSpeedShare;

        [Tooltip("Whether the chase phases run straight along the locked course instead of after the target: no turning and no way around walls, like a charge.")]
        [SerializeField] private bool _chasesAlongCourse;

        [Tooltip("Phases in which the creature keeps running, but its speed fades evenly to a stop by the end of the phase, like skidding after a charge.")]
        [SerializeField] private CombatActionPhaseMask _chaseSlowdownPhases;

        [Tooltip("Ticks a creature that runs along its course stays stunned after running into a wall. Zero: a wall just stops it.")]
        [Min(0)] [SerializeField] private int _wallStaggerTicks;

        [Tooltip("Action the creature switches to as soon as a hit of the active phase lands, like stopping dead after a charge. Empty: the action goes on as usual.")]
        [SerializeField] private CombatActionDefinition _hitFollowUp;

        [Tooltip("Phases in which the creature spins around on the spot. Only creatures read it.")]
        [SerializeField] private CombatActionPhaseMask _spinPhases;

        [Tooltip("How fast it spins in the spin phases, in degrees per second. Plus turns clockwise seen from above, minus anticlockwise.")]
        [SerializeField] private float _spinDegreesPerSecond;

        [Tooltip("Phases in which the spin slows down evenly from full speed to a stop by the end of the phase, like a tornado braking.")]
        [SerializeField] private CombatActionPhaseMask _spinSlowdownPhases;

        [Tooltip("How far the creature leaps forward along its course during the windup, in meters; it lands as the active phase begins. Zero does not leap. Only creatures read it.")]
        [Min(0f)] [SerializeField] private float _leapDistance;

        [Tooltip("How high the leap goes, in meters. The higher, the longer the flight and the earlier the push off.")]
        [Min(0f)] [SerializeField] private float _leapHeight;

        [Tooltip("Phases in which a stagger can interrupt a creature that is staggered only in windows. Elsewhere such a creature shrugs off a kick, a parry reply or a stunning effect.")]
        [SerializeField] private CombatActionPhaseMask _interruptiblePhases;

        [Header("Defence")]
        [Tooltip("A parry window does not catch the hits of this action: they land as usual, and nothing replies.")]
        [SerializeField] private bool _isUnparryable;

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
        public CombatActionPhaseMask ChasePhases => _chasePhases;
        public float ChaseSpeedShare => _chaseSpeedShare;
        public bool ChasesAlongCourse => _chasesAlongCourse;
        public int WallStaggerTicks => _wallStaggerTicks;
        public CombatActionDefinition HitFollowUp => _hitFollowUp;
        public CombatActionPhaseMask SpinPhases => _spinPhases;
        public float SpinDegreesPerSecond => _spinDegreesPerSecond;
        public CombatActionPhaseMask SpinSlowdownPhases => _spinSlowdownPhases;
        public CombatActionPhaseMask InterruptiblePhases => _interruptiblePhases;
        public float LeapDistance => _leapDistance;
        public float LeapHeight => _leapHeight;

        /// <summary>Прыгает ли существо в замахе к месту удара.</summary>
        public bool HasLeap => _leapDistance > 0f && _leapHeight > 0f;

        /// <summary>Не ловится окном парирования.</summary>
        public bool IsUnparryable => _isUnparryable;

        /// <summary>Держит ли действие исполнителя на месте в этой фазе.</summary>
        public bool IsRootedIn(CombatActionPhase phase)
        {
            return CombatActionPhases.Contains(_rootedPhases, phase);
        }

        /// <summary>Идёт ли существо в этой фазе: полным ходом или замедляясь; ноль доли значит «нет».</summary>
        public bool ChasesIn(CombatActionPhase phase)
        {
            bool isChasePhase = CombatActionPhases.Contains(_chasePhases, phase) || SlowsChaseIn(phase);

            return _chaseSpeedShare > 0f && isChasePhase;
        }

        /// <summary>Гаснет ли ход к концу этой фазы.</summary>
        public bool SlowsChaseIn(CombatActionPhase phase)
        {
            return CombatActionPhases.Contains(_chaseSlowdownPhases, phase);
        }

        /// <summary>Крутится ли существо в этой фазе: полным ходом или замедляясь.</summary>
        public bool SpinsIn(CombatActionPhase phase)
        {
            bool isSpinPhase = CombatActionPhases.Contains(_spinPhases, phase) || SlowsSpinIn(phase);

            return _spinDegreesPerSecond != 0f && isSpinPhase;
        }

        /// <summary>Гаснет ли вращение к концу этой фазы.</summary>
        public bool SlowsSpinIn(CombatActionPhase phase)
        {
            return CombatActionPhases.Contains(_spinSlowdownPhases, phase);
        }

        /// <summary>Окно прерывания: в этой фазе оглушение достаёт и того, кто прерывается только в окнах.</summary>
        public bool IsInterruptibleIn(CombatActionPhase phase)
        {
            return CombatActionPhases.Contains(_interruptiblePhases, phase);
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

        internal void SetChase(CombatActionPhaseMask phases, float speedShare)
        {
            _chasePhases = phases;
            _chaseSpeedShare = speedShare;
        }

        internal void SetChaseAlongCourse(CombatActionPhaseMask slowdownPhases, int wallStaggerTicks)
        {
            _chasesAlongCourse = true;
            _chaseSlowdownPhases = slowdownPhases;
            _wallStaggerTicks = wallStaggerTicks;
        }

        internal void SetHitFollowUp(CombatActionDefinition followUp)
        {
            _hitFollowUp = followUp;
        }

        internal void SetSpin(CombatActionPhaseMask phases, float degreesPerSecond)
        {
            _spinPhases = phases;
            _spinDegreesPerSecond = degreesPerSecond;
        }

        internal void SetSpinSlowdownPhases(CombatActionPhaseMask phases)
        {
            _spinSlowdownPhases = phases;
        }

        internal void SetLeap(float distance, float height)
        {
            _leapDistance = distance;
            _leapHeight = height;
        }

        internal void SetInterruptiblePhases(CombatActionPhaseMask phases)
        {
            _interruptiblePhases = phases;
        }

        internal void SetUnparryable(bool isUnparryable)
        {
            _isUnparryable = isUnparryable;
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
