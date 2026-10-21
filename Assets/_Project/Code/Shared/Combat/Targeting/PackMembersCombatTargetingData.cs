using System;

namespace _Project.Code.Shared.Combat.Targeting
{
    /// <summary>Живые участники той же стаи, кроме самого исполнителя, независимо от расстояния.</summary>
    [Serializable]
    public sealed class PackMembersCombatTargetingData : CombatTargetingData
    {
    }
}
