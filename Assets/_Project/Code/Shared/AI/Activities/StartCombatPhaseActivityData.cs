using System;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Inspector;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Shared.AI.Activities
{
    /// <summary>Ждёт свободного действия и очереди, начинает заданную строку и переводит бой в следующую фазу.</summary>
    [Serializable]
    [InspectorNameForType("Start Combat Phase", "Stops, waits for its attack turn, starts the chosen action once and sets the combat phase.")]
    public sealed class StartCombatPhaseActivityData : MobActivityData
    {
        [SerializeField] private CombatActionDefinition _action;
        [SerializeField] private byte _phase;

        public CombatActionDefinition Action => _action;
        public byte Phase => _phase;

        public static StartCombatPhaseActivityData Create(CombatActionDefinition action, byte phase)
        {
            return new StartCombatPhaseActivityData { _action = action, _phase = phase };
        }

        public override void Act(in MobSituation situation, ref MobDecision decision)
        {
            decision.Stop();

            if (situation.HasTarget)
                decision.LookAtWhenStopped(situation.TargetPosition);

            bool canStart = situation.CombatPhase != _phase && situation.HasTarget && situation.IsActing == false
                && situation.HasAttackPermission;

            if (canStart == false || MobAttackChooser.TryFindReadyAction(situation, _action, out int index) == false)
                return;

            float3 towardsTarget = situation.TargetPosition - situation.Position;
            decision.Attack(math.atan2(towardsTarget.x, towardsTarget.z), index);
            decision.ChangeCombatPhase(_phase);
        }
    }
}
