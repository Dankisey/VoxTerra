using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Definitions;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Actions
{
    /// <summary>Как боевое действие выглядит на экране: его поза, визуальные инструкции и метка удара на земле.</summary>
    [Serializable]
    public sealed class ActionPresentation
    {
        [Tooltip("Combat action this entry shows: a strike of a weapon, a bow shot or an ability.")]
        [SerializeField] private CombatActionDefinition _action;

        [Tooltip("Pose of the whole action, phase by phase. Strikes and abilities take a strike animation, a bow shot takes a bow animation.")]
        [SerializeField] private ActionAnimation _pose;

        [Tooltip("What else shows during the action, each at its own moment.")]
        [SerializeField] private List<ActionVisualInstructionData> _visuals = new List<ActionVisualInstructionData>();

        [Tooltip("Marks the round strike area on the ground through the windup: a ring and a fill that grows until the blow lands. Only round strike volumes can be marked.")]
        [SerializeField] private bool _showsStrikeMarker;

        public ActionPresentation()
        {
        }

        public CombatActionDefinition Action => _action;
        public ActionAnimation Pose => _pose;
        public IReadOnlyList<ActionVisualInstructionData> Visuals => _visuals;
        public bool ShowsStrikeMarker => _showsStrikeMarker;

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

        public ActionPresentation WithStrikeMarker()
        {
            _showsStrikeMarker = true;

            return this;
        }
    }
}
