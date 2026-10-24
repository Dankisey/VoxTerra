using System;
using _Project.Code.Shared.Combat.Definitions;
using UnityEngine;

namespace _Project.Code.Shared.Combat.Actions
{
    [Serializable]
    public sealed class ComboStrike
    {
        [Tooltip("The combat action this strike plays: its phases, its hit volume and its effects.")]
        [SerializeField] private CombatActionDefinition _action;

        [Tooltip("How many of the last hold ticks accept the next strike of the combo. Never longer than the hold itself, or the pose is never seen.")]
        [Min(0)] [SerializeField] private int _continueWindowTicks;

        public ComboStrike()
        {
        }

        public ComboStrike(CombatActionDefinition action, int continueWindowTicks)
        {
            _action = action;
            _continueWindowTicks = continueWindowTicks;
        }

        public CombatActionDefinition Action => _action;

        public int ContinueWindowTicks => _continueWindowTicks;
    }
}
