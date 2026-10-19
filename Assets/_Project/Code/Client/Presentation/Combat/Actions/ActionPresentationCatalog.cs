using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Combat.Feedback;
using _Project.Code.Shared.Combat.Definitions;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Actions
{
    /// <summary>Визуальная дорожка боевых действий: поза и визуальные инструкции каждого.</summary>
    [CreateAssetMenu(fileName = "ActionPresentationCatalog", menuName = "CubePG/Combat/Action Presentation Catalog")]
    public sealed class ActionPresentationCatalog : ScriptableObject
    {
        [Tooltip("How each combat action looks: its pose and what else shows during it. One entry per action.")]
        [SerializeField] private List<ActionPresentation> _actions = new List<ActionPresentation>();

        [Tooltip("How a landed hit reads on screen: hit stop, camera kick, damage numbers and the flash.")]
        [SerializeField] private CombatFeedbackSettings _feedback = new CombatFeedbackSettings();

        public IReadOnlyList<ActionPresentation> Actions => _actions;

        public CombatFeedbackSettings Feedback
        {
            get
            {
                if (_feedback == null)
                    _feedback = new CombatFeedbackSettings();

                return _feedback;
            }
        }

        /// <remarks>Ищется по ссылке на ассет: второй такой же объект для поиска уже чужой.</remarks>
        public bool TryGetPresentation(CombatActionDefinition action, out ActionPresentation presentation)
        {
            presentation = null;

            if (action == null)
                return false;

            foreach (ActionPresentation entry in _actions)
            {
                if (entry == null || entry.Action != action)
                    continue;

                presentation = entry;

                return true;
            }

            return false;
        }

        public bool TryGetPose<TPose>(CombatActionDefinition action, out TPose pose) where TPose : ActionAnimation
        {
            pose = null;

            if (TryGetPresentation(action, out ActionPresentation presentation) == false)
                return false;

            pose = presentation.Pose as TPose;

            return pose != null;
        }

        public bool TryGetStrike(MeleeWeaponDefinition weapon, int comboIndex, out StrikeAnimation strike)
        {
            CombatActionDefinition action = weapon == null ? null : weapon.StrikeActionAt(comboIndex);

            return TryGetPose(action, out strike);
        }

        public bool TryGetBow(BowWeaponDefinition bow, out BowAnimation animation)
        {
            CombatActionDefinition shot = bow == null ? null : bow.Shot;

            return TryGetPose(shot, out animation);
        }

        public bool TryGetAbility(AbilityDefinition ability, out StrikeAnimation strike)
        {
            return TryGetPose(ability, out strike);
        }

        public void ApplyForAuthoring(IEnumerable<ActionPresentation> actions)
        {
            _actions = actions == null ? new List<ActionPresentation>() : new List<ActionPresentation>(actions);
        }

        /// <remarks>Визуальные инструкции и метка удара прежней записи остаются.</remarks>
        public void ApplyPoseForAuthoring(CombatActionDefinition action, ActionAnimation pose)
        {
            ActionPresentation entry = ActionPresentation.Create(action, pose);

            if (TryGetPresentation(action, out ActionPresentation previous))
            {
                ActionVisualInstructionData[] visuals = new ActionVisualInstructionData[previous.Visuals.Count];

                for (int index = 0; index < visuals.Length; index++)
                    visuals[index] = previous.Visuals[index];

                entry.WithVisuals(visuals);

                if (previous.ShowsStrikeMarker)
                    entry.WithStrikeMarker();

                _actions.Remove(previous);
            }

            _actions.Add(entry);
        }

        /// <summary>Включает метку удара у записи действия, уже лежащей в каталоге.</summary>
        public void ApplyStrikeMarkerForAuthoring(CombatActionDefinition action)
        {
            if (TryGetPresentation(action, out ActionPresentation entry) == false)
                throw new InvalidOperationException("Add the pose of " + action.name + " before its strike marker.");

            entry.WithStrikeMarker();
        }
    }
}
