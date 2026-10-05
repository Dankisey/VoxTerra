using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Mob
{
    /// <summary>Начинает атаку существа через общую машину фаз и разворачивает его к цели.</summary>
    /// <remarks>
    /// Решать, когда бить, — дело поведения существа. Здесь только старт: можно ли с чистого листа, номер действия и курс,
    /// по которому инструкции поставят объём укуса. Кто прерван или мёртв, не начинает ничего.
    /// </remarks>
    public static class MobAttackStarter
    {
        public static bool TryStart(GameEntity mob, CombatActionDefinition attack, uint tick, float yaw)
        {
            if (CanStart(mob, attack) == false)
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

        /// <summary>Может ли существо начать эту атаку прямо сейчас: действие свободно, не прервано, и атака годится там, где оно стоит.</summary>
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
