using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Movement;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Mob
{
    public sealed class MobAttackStarter
    {
        private readonly CombatActionStateMachine _combatActionStateMachine;
        private readonly MobTurnRules _mobTurnRules;
        private readonly MovementStep _movementStep;

        public MobAttackStarter(
            CombatActionStateMachine combatActionStateMachineDependency,
            MobTurnRules mobTurnRulesDependency,
            MovementStep movementStepDependency
        )
        {
            _combatActionStateMachine = combatActionStateMachineDependency;
            _mobTurnRules = mobTurnRulesDependency;
            _movementStep = movementStepDependency;
        }

        public bool TryStart(GameEntity mob, CombatActionDefinition attack, uint tick, float yaw)
        {
            if (CanStart(mob, attack) == false)
                return false;

            bool keepsAirCourse = mob.hasRotation && _mobTurnRules.CanTurn(mob) == false;
            bool keepsSlowCourse = mob.hasRotation && mob.hasTurnSpeedLimit;

            if (keepsAirCourse || keepsSlowCourse)
                yaw = _movementStep.YawOf(mob.rotation.Value);

            CombatActionState started = _combatActionStateMachine.StartedAction(
                mob.combatActionState.Value,
                CombatActionId.CreatureAttack,
                attack,
                tick
            )
                .WithLockedYaw(yaw);

            mob.ReplaceCombatActionState(started);
            FaceTowards(mob, yaw);

            return true;
        }

        public bool CanStart(GameEntity mob, CombatActionDefinition attack)
        {
            bool canPerformCombatActions = attack != null && mob.hasCombatActionState && mob.isCanPerformCombatActions;

            if (canPerformCombatActions == false || _combatActionStateMachine.CanStartAction(mob.combatActionState.Value) == false)
                return false;

            return attack.IsUsableInWater || mob.isCanPerformLandOnlyActions;
        }

        private void FaceTowards(GameEntity mob, float yaw)
        {
            if (mob.hasRotation)
                mob.ReplaceRotation(quaternion.RotateY(yaw));

            if (mob.hasBodyYaw)
                mob.ReplaceBodyYaw(yaw);
        }
    }
}
