using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Shared.Net.Bridges
{
    internal static class SyncedFieldWriter
    {
        public static void WriteNetworkIdIfLinked(GameEntity entity, uint networkId)
        {
            if (networkId == 0u || IsAlive(entity) == false)
                return;

            if (entity.hasNetworkId == false)
            {
                entity.AddNetworkId(networkId);

                return;
            }

            if (entity.networkId.Value != networkId)
                entity.ReplaceNetworkId(networkId);
        }

        public static void WriteAbilityLoadoutIfLinked(GameEntity entity, AbilityLoadout loadout)
        {
            if (IsAlive(entity) == false)
                return;

            if (entity.hasAbilityLoadout == false)
            {
                entity.AddAbilityLoadout(loadout.FirstId, loadout.SecondId, loadout.ThirdId);

                return;
            }

            entity.ReplaceAbilityLoadout(loadout.FirstId, loadout.SecondId, loadout.ThirdId);
        }

        public static void WriteBodyIfArrived(GameEntity entity, MovementBody body)
        {
            bool isBodyMissing = body.Height <= 0f;

            if (IsAlive(entity) == false || isBodyMissing)
                return;

            entity.ReplaceCapsuleShape(body.Radius, body.Height);
            entity.ReplaceJumpSpeed(body.JumpSpeed);
            WriteBaseMoveSpeed(entity, body.Speed);
        }

        private static void WriteBaseMoveSpeed(GameEntity entity, float speed)
        {
            if (entity.hasCombatStats)
            {
                CombatStatBuffer stats = entity.combatStats.Value;
                stats.SetBaseIfPresent(CombatStatKind.MoveSpeed, speed);
                entity.ReplaceCombatStats(stats);
                entity.isCombatStatsDirty = true;
            }

            bool hasNoCurrentSpeed = entity.hasMoveSpeed == false || entity.moveSpeed.Value <= 0f;

            if (hasNoCurrentSpeed)
                entity.ReplaceMoveSpeed(speed);
        }

        private static bool IsAlive(GameEntity entity)
        {
            return entity != null && entity.isEnabled;
        }
    }
}
