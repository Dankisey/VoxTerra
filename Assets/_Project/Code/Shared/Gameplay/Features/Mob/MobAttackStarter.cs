using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Movement;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Mob
{
    /// <summary>Начинает атаку существа через общую машину фаз и фиксирует курс попадания.</summary>
    public static class MobAttackStarter
    {
        public static bool TryStart(GameEntity mob, CombatActionDefinition attack, uint tick, float yaw)
        {
            if (CanStart(mob, attack) == false)
                return false;

            bool keepsAirCourse = mob.hasRotation && MobTurnRules.CanTurn(mob) == false;

            if (keepsAirCourse)
                yaw = MovementStep.YawOf(mob.rotation.Value);

            CombatActionState started = CombatActionStateMachine.StartedAction(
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

        public static bool CanStart(GameEntity mob, CombatActionDefinition attack)
        {
            bool canPerformCombatActions = attack != null && mob.hasCombatActionState && mob.isCanPerformCombatActions;

            if (canPerformCombatActions == false || CombatActionStateMachine.CanStartAction(mob.combatActionState.Value) == false)
                return false;

            return attack.IsUsableInWater || mob.isCanPerformLandOnlyActions;
        }

        private static void FaceTowards(GameEntity mob, float yaw)
        {
            if (mob.hasRotation)
                mob.ReplaceRotation(quaternion.RotateY(yaw));

            if (mob.hasBodyYaw)
                mob.ReplaceBodyYaw(yaw);
        }
    }
}
