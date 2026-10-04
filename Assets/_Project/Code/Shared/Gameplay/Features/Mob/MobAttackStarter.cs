using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Mob
{
    /// <summary>Начинает атаку существа через общую машину фаз и разворачивает его к цели.</summary>
    /// <remarks>
    /// Решать, когда бить, — дело того, кто зовёт: сейчас временного отладочного водителя, на шаге 7
    /// вехи — поведения. Здесь только старт: можно ли с чистого листа, номер действия и курс,
    /// по которому инструкции поставят объём укуса. Кто прерван или мёртв, не начинает ничего.
    /// </remarks>
    public static class MobAttackStarter
    {
        public static bool TryStart(GameEntity mob, CombatActionDefinition attack, uint tick, float yaw)
        {
            bool canPerformCombatActions = attack != null && mob.hasCombatActionState && mob.isCanPerformCombatActions;

            if (canPerformCombatActions == false || CombatActionStateMachine.CanStartAction(mob.combatActionState.Value) == false)
                return false;

            bool isUsableHere = attack.IsUsableInWater || mob.isCanPerformLandOnlyActions;

            if (isUsableHere == false)
                return false;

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

        private static void FaceTowards(GameEntity mob, float yaw)
        {
            if (mob.hasRotation)
                mob.ReplaceRotation(quaternion.RotateY(yaw));

            if (mob.hasBodyYaw)
                mob.ReplaceBodyYaw(yaw);
        }
    }
}
