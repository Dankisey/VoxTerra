using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Как боевое действие выглядит на экране: его поза и визуальные инструкции.</summary>
    /// <remarks>
    /// Поза — не инструкция с триггером, а поле записи: она описывает всё действие по фазам сразу,
    /// и момента, в который она «срабатывает», у неё нет. Остальное, что показывается в свой
    /// момент, — инструкции с теми же триггерами, что у боевой дорожки.
    /// </remarks>
    [Serializable]
    public sealed class ActionPresentation
    {
        [Tooltip("Combat action this entry shows: a strike of a weapon, a bow shot or an ability.")]
        [SerializeField] private CombatActionDefinition _action;

        [Tooltip("Pose of the whole action, phase by phase. Strikes and abilities take a strike animation, a bow shot takes a bow animation.")]
        [SerializeField] private ActionAnimation _pose;

        [Tooltip("What else shows during the action, each at its own moment.")]
        [SerializeField] private List<ActionVisualInstructionData> _visuals = new List<ActionVisualInstructionData>();

        public ActionPresentation()
        {
        }

        public CombatActionDefinition Action => _action;
        public ActionAnimation Pose => _pose;
        public IReadOnlyList<ActionVisualInstructionData> Visuals => _visuals;

        /// <summary>Запись без визуальных инструкций — для авторинга и тестов; инструкции добавляет <see cref="WithVisuals"/>.</summary>
        public static ActionPresentation Create(CombatActionDefinition action, ActionAnimation pose)
        {
            return new ActionPresentation
            {
                _action = action,
                _pose = pose
            };
        }

        public ActionPresentation WithVisuals(params ActionVisualInstructionData[] visuals)
        {
            _visuals = new List<ActionVisualInstructionData>(visuals ?? Array.Empty<ActionVisualInstructionData>());

            return this;
        }
    }
}
