using System;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Inspector;
using UnityEngine;

namespace _Project.Code.Shared.AI.Conditions
{
    [Serializable]
    [InspectorNameForType("Can Start Action", "The chosen action has a ready row in this creature's attack table and can start here.")]
    public sealed class CanStartActionConditionData : MobConditionData
    {
        [SerializeField] private CombatActionDefinition _action;

        public CanStartActionConditionData()
        {
        }

        public CanStartActionConditionData(CombatActionDefinition action)
        {
            _action = action;
        }

        protected override bool Check(in MobSituation situation)
        {
            return default(MobAttackChooser).TryFindReadyAction(situation, _action, out _);
        }
    }
}
