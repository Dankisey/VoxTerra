using System;
using _Project.Code.Shared.Inspector;

namespace _Project.Code.Shared.AI.Conditions
{
    /// <summary>Стая разрешила атаковать нынешнего врага; без врага нет ни разрешения, ни ожидания.</summary>
    [Serializable]
    [InspectorNameForType("Can Attack With Pack", "The pack allows attacking this enemy. Inverted: waits for a turn. Without an enemy neither holds.")]
    public sealed class HasAttackPermissionConditionData : MobConditionData
    {
        protected override bool CanAnswer(in MobSituation situation)
        {
            return situation.HasTarget;
        }

        protected override bool Check(in MobSituation situation)
        {
            return situation.HasAttackPermission;
        }
    }
}
