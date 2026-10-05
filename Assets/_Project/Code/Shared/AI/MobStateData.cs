using System;
using System.Collections.Generic;
using _Project.Code.Shared.Inspector;
using UnityEngine;

namespace _Project.Code.Shared.AI
{
    /// <summary>Одно состояние поведения: что делать, как часто решать заново и куда переходить.</summary>
    [Serializable]
    public sealed class MobStateData
    {
        public const int DEFAULT_DECISION_PERIOD_TICKS = 10;

        [Tooltip("Name of the state, shown in the inspector, in transitions and in debug output.")]
        [SerializeField] private string _name;

        [HideInInspector] [SerializeField] private string _key;

        [Tooltip("How often the creature thinks again while in this state, in ticks. 30 ticks are one second. Chasing needs a short period, idling a long one.")]
        [Min(1)] [SerializeField] private int _decisionPeriodTicks = DEFAULT_DECISION_PERIOD_TICKS;

        [Tooltip("What the creature does while in this state.")]
        [SerializeReference, TypeDropdown] private MobActivityData _activity;

        [Tooltip("Checked top to bottom at every decision; the first one that holds switches the state.")]
        [SerializeField] private List<MobTransitionData> _transitions = new List<MobTransitionData>();

        public string Name => _name;

        /// <summary>Устойчивый ключ, на который ссылаются переходы. Задаётся один раз и не меняется.</summary>
        public string Key => _key;

        public int DecisionPeriodTicks => _decisionPeriodTicks;
        public MobActivityData Activity => _activity;
        public IReadOnlyList<MobTransitionData> Transitions => _transitions;

        /// <summary>Состояние, собранное кодом; ключ совпадает с именем. Для авторинга и тестов.</summary>
        public static MobStateData Create(string name, MobActivityData activity, params MobTransitionData[] transitions)
        {
            return new MobStateData
            {
                _name = name,
                _key = name,
                _activity = activity,
                _transitions = new List<MobTransitionData>(transitions)
            };
        }

        public MobStateData WithDecisionPeriodTicks(int ticks)
        {
            _decisionPeriodTicks = ticks;

            return this;
        }

        /// <summary>Выдаёт новый ключ. Только для редактора: пустой или повторившийся ключ после копирования состояния.</summary>
        public void AssignKeyForAuthoring(string key)
        {
            _key = key;
        }
    }
}
