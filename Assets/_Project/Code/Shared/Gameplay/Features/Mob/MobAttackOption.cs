using System;
using _Project.Code.Shared.Combat.Definitions;
using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.Mob
{
    /// <summary>Строка таблицы атак вида: чем бить, с какой дистанции, как часто.</summary>
    /// <remarks>
    /// Дистанцию меряет кирпич поведения своим способом: ближний — между ступнями в пространстве,
    /// стрелковый — по земле. Из подходящих строк одна выбирается броском по весам.
    /// </remarks>
    [Serializable]
    public sealed class MobAttackOption
    {
        public const float DEFAULT_MAX_DISTANCE = 1.8f;

        private const int DEFAULT_WEIGHT = 1;

        [Tooltip("The combat action of this attack. It must be listed in the combat catalog.")]
        [SerializeField] private CombatActionDefinition _action;

        [Tooltip("The attack starts only when the enemy is at least this far, in meters. The behaviour measures the distance.")]
        [Min(0f)] [SerializeField] private float _minDistance;

        [Tooltip("The attack starts only when the enemy is at most this far, in meters. The behaviour measures the distance.")]
        [Min(0f)] [SerializeField] private float _maxDistance = DEFAULT_MAX_DISTANCE;

        [Tooltip("How often this attack is picked among the ones that fit right now. Twice the weight, twice as often.")]
        [Min(1)] [SerializeField] private int _weight = DEFAULT_WEIGHT;

        [Tooltip("Ticks after the start of this attack before it can be picked again. Zero: right after the action ends.")]
        [Min(0)] [SerializeField] private int _cooldownTicks;

        [Tooltip("Ticks after the start of any attack of this creature before this one can be picked: an opener like a charge, which waits while the creature keeps fighting up close. Zero: other attacks do not hold it back.")]
        [Min(0)] [SerializeField] private int _ticksAfterAnyAttack;

        [Tooltip("The attack starts only when the enemy's body is inside the volume the strike searches, and a windup that follows the enemy is called off once the enemy has clearly left it. Margins are in the mob settings.")]
        [SerializeField] private bool _isReachChecked;

        [Tooltip("While the windup follows the enemy, the creature turns to where the enemy will be when the strike lands: its position plus its speed times the time left, times this share. Zero: at the enemy itself.")]
        [Range(0f, 1f)] [SerializeField] private float _leadShare;

        [Tooltip("The lead looks no further ahead than this many ticks, so early in a long windup the creature still faces the enemy.")]
        [Min(0)] [SerializeField] private int _maxLeadTicks;

        [Tooltip("First combat phase in which this row is available. Zero is the initial phase.")]
        [Min(0)] [SerializeField] private byte _minCombatPhase;

        [Tooltip("Last combat phase in which this row is available when its limit is enabled.")]
        [Min(0)] [SerializeField] private byte _maxCombatPhase;

        [Tooltip("Only a behaviour activity starts this row; the weighted attack choice never picks it.")]
        [SerializeField] private bool _onlyFromBehaviour;

        [Tooltip("Whether the last combat phase is limited. Allows a row to belong only to the initial phase.")]
        [SerializeField] private bool _hasMaxCombatPhase;

        public CombatActionDefinition Action => _action;
        public float MinDistance => _minDistance;
        public float MaxDistance => _maxDistance;
        public int Weight => _weight;
        public int CooldownTicks => _cooldownTicks;
        public int TicksAfterAnyAttack => _ticksAfterAnyAttack;
        public bool IsReachChecked => _isReachChecked;
        public float LeadShare => _leadShare;
        public int MaxLeadTicks => _maxLeadTicks;
        public byte MinCombatPhase => _minCombatPhase;
        public byte MaxCombatPhase => _maxCombatPhase;
        public bool HasMaxCombatPhase => _hasMaxCombatPhase;
        public bool IsOnlyFromBehaviour => _onlyFromBehaviour;

        public static MobAttackOption Create(CombatActionDefinition action, float maxDistance)
        {
            return new MobAttackOption
            {
                _action = action,
                _maxDistance = maxDistance
            };
        }

        public MobAttackOption WithMinDistance(float distance)
        {
            _minDistance = distance;

            return this;
        }

        public MobAttackOption WithWeight(int weight)
        {
            _weight = weight;

            return this;
        }

        public MobAttackOption WithCooldownTicks(int ticks)
        {
            _cooldownTicks = ticks;

            return this;
        }

        public MobAttackOption WithTicksAfterAnyAttack(int ticks)
        {
            _ticksAfterAnyAttack = ticks;

            return this;
        }

        public MobAttackOption WithIsReachChecked()
        {
            _isReachChecked = true;

            return this;
        }

        public MobAttackOption WithLead(float share, int maxTicks)
        {
            _leadShare = share;
            _maxLeadTicks = maxTicks;

            return this;
        }

        public bool Fits(float distance)
        {
            return distance >= _minDistance && distance <= _maxDistance;
        }

        public MobAttackOption WithCombatPhases(byte first, byte last = byte.MaxValue)
        {
            _minCombatPhase = first;
            _maxCombatPhase = last;
            _hasMaxCombatPhase = last != byte.MaxValue;

            return this;
        }

        public MobAttackOption WithOnlyFromBehaviour()
        {
            _onlyFromBehaviour = true;

            return this;
        }

        public bool FitsCombatPhase(byte phase)
        {
            return phase >= _minCombatPhase && (_hasMaxCombatPhase == false || phase <= _maxCombatPhase);
        }
    }
}
