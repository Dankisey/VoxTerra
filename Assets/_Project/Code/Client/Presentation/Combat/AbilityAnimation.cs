using System;
using _Project.Code.Shared.Combat;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Анимация одной способности.</summary>
    [Serializable]
    public sealed class AbilityAnimation
    {
        [Tooltip("Ability this animation belongs to.")]
        [SerializeField] private AbilityDefinition _ability;

        [Tooltip("Movement of the ability. Abilities are drawn by the same arcs as strikes.")]
        [SerializeField] private StrikeAnimation _animation;

        public AbilityAnimation()
        {
        }

        public AbilityAnimation(AbilityDefinition ability, StrikeAnimation animation)
        {
            _ability = ability;
            _animation = animation;
        }

        public AbilityDefinition Ability => _ability;
        public StrikeAnimation Animation => _animation;
    }
}
