using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Визуальная дорожка боевых действий: поза и визуальные инструкции каждого. В хэш боевого контента не входит.</summary>
    /// <remarks>
    /// Связь идёт отсюда к бою: запись называет боевое действие, а симуляция про позы и визуал
    /// не знает. Удар оружия, выстрел и способность — одинаковые боевые действия, поэтому список один,
    /// а запись ищется по ссылке на определение. Выделенный сервер этот каталог не грузит вовсе.
    /// </remarks>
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

        /// <summary>Запись боевого действия. Ищется по ссылке на ассет: второй такой же объект для поиска уже чужой.</summary>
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

        /// <summary>Поза действия нужного вида: удар у ударов и способностей, выстрел у лука.</summary>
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

        /// <summary>Подменяет весь состав — для авторинга и тестов.</summary>
        public void ApplyForAuthoring(IEnumerable<ActionPresentation> actions)
        {
            _actions = actions == null ? new List<ActionPresentation>() : new List<ActionPresentation>(actions);
        }

        /// <summary>Ставит действию позу. Визуальные инструкции прежней записи остаются. Только для авторинга.</summary>
        public void ApplyPoseForAuthoring(CombatActionDefinition action, ActionAnimation pose)
        {
            ActionPresentation entry = ActionPresentation.Create(action, pose);

            if (TryGetPresentation(action, out ActionPresentation previous))
            {
                ActionVisualInstructionData[] visuals = new ActionVisualInstructionData[previous.Visuals.Count];

                for (int index = 0; index < visuals.Length; index++)
                    visuals[index] = previous.Visuals[index];

                entry.WithVisuals(visuals);
                _actions.Remove(previous);
            }

            _actions.Add(entry);
        }
    }
}
