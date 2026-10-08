using System;
using _Project.Code.Shared.Inspector;
using UnityEngine;

namespace _Project.Code.Shared.AI.Conditions
{
    /// <summary>Путь к врагу обрывается — ближе подойти нельзя.</summary>
    [Serializable]
    [InspectorNameForType("Enemy Out Of Reach", "The path to the enemy stops short: the creature cannot get to them.")]
    public sealed class TargetOutOfReachConditionData : MobConditionData
    {
        [Tooltip("Only search for a route when sight is lost. A ranged fighter can shoot a visible enemy across a gap.")]
        [SerializeField] private bool _onlyWhenUnseen;

        public TargetOutOfReachConditionData WithOnlyWhenUnseen()
        {
            _onlyWhenUnseen = true;

            return this;
        }

        protected override bool CanAnswer(in MobSituation situation)
        {
            return situation.HasTarget;
        }

        protected override bool Check(in MobSituation situation)
        {
            bool needsRoute = _onlyWhenUnseen == false || situation.SeesTarget == false;

            return needsRoute && situation.TargetReach == MobTargetReach.Unreachable;
        }
    }
}
