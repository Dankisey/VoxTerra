using System;
using UnityEngine;

namespace _Project.Code.Shared.AI
{
    /// <summary>Условие перехода между состояниями: «видит врага», «ближе N метров» и подобные.</summary>
    /// <remarks>Без изменяемых полей, как и <see cref="MobActivityData"/>: отвечает только по снимку.</remarks>
    [Serializable]
    public abstract class MobConditionData
    {
        [Tooltip("Turns the answer around: the transition happens when this check fails.")]
        [SerializeField] private bool _isInverted;

        public bool IsInverted => _isInverted;

        public bool IsMet(in MobSituation situation)
        {
            if (CanAnswer(situation) == false)
                return false;

            return Check(situation) != _isInverted;
        }

        /// <summary>Переворачивает ответ. Для авторинга и тестов.</summary>
        public MobConditionData WithInvertedAnswer()
        {
            _isInverted = _isInverted == false;

            return this;
        }

        /// <summary>Есть ли о чём спрашивать. Нет — условие не выполнено, даже перевёрнутое.</summary>
        /// <remarks>«Дальше N от врага» без врага и «дальше N от дома» без дома не значат ничего.</remarks>
        protected virtual bool CanAnswer(in MobSituation situation)
        {
            return true;
        }

        protected abstract bool Check(in MobSituation situation);
    }
}
