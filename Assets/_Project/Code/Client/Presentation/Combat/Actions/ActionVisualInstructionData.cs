using System;
using _Project.Code.Shared.Combat.Triggers;
using SaintsField;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Actions
{
    /// <summary>Одна инструкция визуальной дорожки действия: когда сработать и что показать.</summary>
    [Serializable]
    public sealed class ActionVisualInstructionData
    {
        [Tooltip("When the visual shows. The same triggers as the combat instructions of the action, counted the same way: a visual and a hit set to the same moment happen on the same tick. Event triggers do not show yet: the client does not learn the events of other characters.")]
        [SerializeReference, ReferencePicker] private ActionTriggerData _trigger;

        [Tooltip("What shows when the trigger fires.")]
        [SerializeReference, ReferencePicker] private ActionVisualData _visual;

        public ActionVisualInstructionData()
        {
        }

        public ActionVisualInstructionData(ActionTriggerData trigger, ActionVisualData visual)
        {
            _trigger = trigger;
            _visual = visual;
        }

        public ActionTriggerData Trigger => _trigger;
        public ActionVisualData Visual => _visual;
    }
}
