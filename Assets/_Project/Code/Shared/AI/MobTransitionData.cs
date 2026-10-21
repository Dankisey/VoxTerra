using System;
using _Project.Code.Shared.Inspector;
using UnityEngine;

namespace _Project.Code.Shared.AI
{
    /// <summary>Переход «условие → состояние». Переходы состояния проверяются по порядку, срабатывает первый.</summary>
    [Serializable]
    public sealed class MobTransitionData
    {
        [Tooltip("When to switch.")]
        [SerializeReference, TypeDropdown] private MobConditionData _condition;

        [Tooltip("Which state of this behaviour to switch to.")]
        [MobStateLink] [SerializeField] private string _targetStateKey;

        public MobConditionData Condition => _condition;

        /// <summary>Устойчивый ключ состояния-цели; переименование состояния его не меняет.</summary>
        public string TargetStateKey => _targetStateKey;

        /// <summary>Переход в состояние с этим ключом. Для авторинга и тестов: у состояний, собранных кодом, ключ — имя.</summary>
        public static MobTransitionData To(string targetStateKey, MobConditionData condition)
        {
            return new MobTransitionData
            {
                _condition = condition,
                _targetStateKey = targetStateKey
            };
        }

        public void ApplyConditionForAuthoring(MobConditionData condition)
        {
            _condition = condition;
        }
    }
}
